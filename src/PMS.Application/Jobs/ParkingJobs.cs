using Microsoft.EntityFrameworkCore;
using PMS.Application.Models.Notifications;
using PMS.Application.Models.Operations;
using PMS.Application.Services;
using PMS.Application.Services.Impl;
using PMS.DataAccess.Persistence;
using PMS.DataAccess.Persistence.Entities;

namespace PMS.Application.Jobs;

/// <summary>What one run of the timed parking work changed (for logs and tests).</summary>
public sealed record ParkingJobRun(int ExpiredReservations, int NoShows, int Reminders, int CancelledEntries, int ReleasedPaymentRequests, int CheckedPayments, int RetriedRefunds);

/// <summary>
/// Timed parking work run by Hangfire (registered in PMS.API): deposit deadlines, no-shows,
/// reminders, vehicles that turned around at the barrier, abandoned payment requests,
/// pending gateway payments, refund retries and overdue vehicles.
/// </summary>
public class ParkingJobs(
    PmsDbContext pmsContext,
    ParkingOptions options,
    ReservationService reservations,
    GateService gates,
    LotOccupancy occupancy,
    IPaymentService payments,
    ParkingInventory inventory,
    TimeProvider clock,
    IParkingRealtimeNotifier notifier = null,
    WalkInSimulationService walkIns = null,
    BookedBayCaseService bookedBays = null,
    IUserNotificationPublisher notices = null)
{
    public const string MinutelyJobId = "parking-timeouts";
    public const string OverdueJobId = "parking-overdue-sessions";

    private DateTime Now => clock.GetUtcNow().UtcDateTime;

    /// <summary>
    /// The minutely run and the simulation tick touch the same bookings; one at a time per API process,
    /// so a booking is never ended (and its bay released) twice.
    /// </summary>
    private static readonly SemaphoreSlim DeadlineLock = new(1, 1);

    /// <summary>Everything that must happen within a minute of its deadline.</summary>
    public async Task<ParkingJobRun> RunMinutelyAsync()
    {
        if (!await HasOpenWorkAsync())
            return Idle;

        await DeadlineLock.WaitAsync();
        try
        {
            var expired = await ExpireUnpaidReservationsAsync();
            // Booked bays taken by a walk-in: settle the ones that need no Staff before any no-show is marked
            if (bookedBays != null) await bookedBays.SweepAsync();
            // Vehicles that stayed past their booking are towed before the next booking may check in
            if (bookedBays != null) await bookedBays.TowOverstaysAsync();
            var noShows = await MarkNoShowsAsync();
            // Bookings made ahead lock their bay shortly before arrival
            await reservations.ActivateDueHoldsAsync();
            var reminders = await SendRemindersAsync() + await SendDepartureNoticesAsync();
            var cancelled = await CancelUnconfirmedEntriesAsync();
            var released = await ReleaseStalePaymentRequestsAsync();
            var checkedPayments = await payments.CheckPendingPaymentsAsync();
            var refunds = await payments.RetryPendingRefundsAsync();
            // Simulated walk-ins whose stay is over pay and leave (Admin demo traffic)
            if (walkIns != null) await walkIns.CheckOutDueAsync();
            return new ParkingJobRun(expired, noShows, reminders, cancelled, released, checkedPayments, refunds);
        }
        finally
        {
            DeadlineLock.Release();
        }
    }

    /// <summary>
    /// Parking simulation: deadlines measured in seconds cannot wait for the minutely run, so the API calls
    /// this every second or so. It ends unpaid and no-show bookings and locks bays that are due; it does
    /// nothing (and returns null) while the simulation is off.
    /// </summary>
    public async Task<ParkingJobRun> RunSimulationTickAsync()
    {
        if (!options.IsSimulating)
            return null;
        if (!await HasOpenWorkAsync())
            return Idle;

        await DeadlineLock.WaitAsync();
        try
        {
            var expired = await ExpireUnpaidReservationsAsync();
            if (bookedBays != null) await bookedBays.SweepAsync();
            if (bookedBays != null) await bookedBays.TowOverstaysAsync();
            var noShows = await MarkNoShowsAsync();
            await reservations.ActivateDueHoldsAsync();
            if (walkIns != null) await walkIns.CheckOutDueAsync();
            return new ParkingJobRun(expired, noShows, 0, 0, 0, 0, 0);
        }
        finally
        {
            DeadlineLock.Release();
        }
    }

    private static readonly ParkingJobRun Idle = new(0, 0, 0, 0, 0, 0, 0);

    /// <summary>
    /// One cheap query before the timed steps: is there anything any of them could act on? Every step starts from an
    /// open booking, an open booked-bay case, a vehicle waiting at a lane or for its fee, a simulated walk-in due to
    /// leave, or a gateway payment or refund still pending. With none of those (a quiet lot, a night) the run ends
    /// here instead of sending a dozen queries every minute (or every second while the simulation is on).
    /// Keep it a superset of what the steps read: a step whose input is missing here would never run.
    /// </summary>
    public async Task<bool> HasOpenWorkAsync()
    {
        // Anchored on the lots table so the checks go out as one round trip (no lot: no bookings or sessions either)
        return await pmsContext.ParkingLots.IgnoreQueryFilters()
            .Select(_ =>
                pmsContext.Reservations.Any(r => ReservationStatus.Active.Contains(r.Status))
                || pmsContext.BookedBayCases.Any(c => c.Status == BookedBayCaseStatus.Open)
                || pmsContext.ParkingSessions.Any(s => s.Status == SessionStatus.PendingEntry || s.Status == SessionStatus.PendingPayment
                                                       || (s.IsSimulated && s.SimulatedExitAt != null
                                                           && (s.Status == SessionStatus.Active || s.Status == SessionStatus.Paid)))
                || pmsContext.Payments.Any(p => p.GatewayProvider != null
                                                && (p.Status == PaymentStatus.Pending
                                                    || (p.Purpose == PaymentPurpose.Refund && p.Status == PaymentStatus.RefundPending))))
            .FirstOrDefaultAsync();
    }

    /// <summary>The deposit was not paid in time → Expired, slot back to Available.</summary>
    public async Task<int> ExpireUnpaidReservationsAsync()
    {
        var due = await pmsContext.Reservations
            .Where(r => r.Status == ReservationStatus.PendingDeposit && r.DepositDueAt != null && r.DepositDueAt <= Now)
            .ToListAsync();
        foreach (var reservation in due)
        {
            await reservations.EndAsync(reservation, ReservationStatus.Expired, "Deposit not paid in time", "System", null);
            QueueReservation(reservation);
        }

        await SaveAndFlushAsync();
        return due.Count;
    }

    /// <summary>Not checked in before the hold ended → No-show, slot free, deposit kept.</summary>
    public async Task<int> MarkNoShowsAsync()
    {
        // A booking whose bay a walk-in took is the lot's fault, never a no-show: its case cancels and compensates it
        var due = await pmsContext.Reservations
            .Where(r => r.Status == ReservationStatus.Confirmed && r.EndTime <= Now
                        && !pmsContext.BookedBayCases.Any(c => c.ReservationId == r.Id && c.Status == BookedBayCaseStatus.Open))
            .ToListAsync();
        foreach (var reservation in due)
        {
            // A vehicle that already passed the entry lane is not a no-show
            if (await pmsContext.ParkingSessions.AnyAsync(s => s.ReservationId == reservation.Id && s.Status == SessionStatus.PendingEntry))
                continue;
            await reservations.EndAsync(reservation, ReservationStatus.NoShow, "Not checked in during the hold", "System", null);
            QueueReservation(reservation);
        }

        await SaveAndFlushAsync();
        return due.Count;
    }

    /// <summary>Before the arrival time and before the hold ends.</summary>
    public async Task<int> SendRemindersAsync()
    {
        var rules = options.Reservations;
        var arrivalSoon = Now.AddMinutes(rules.ReminderBeforeMinutes);
        var holdEndingSoon = Now.AddMinutes(rules.HoldEndReminderMinutes);
        var confirmed = await pmsContext.Reservations
            .Where(r => r.Status == ReservationStatus.Confirmed
                        && ((r.ReminderSentAt == null && r.StartTime <= arrivalSoon)
                            || (r.HoldReminderSentAt == null && r.EndTime <= holdEndingSoon)))
            .ToListAsync();

        var sent = 0;
        foreach (var reservation in confirmed)
        {
            var (userId, id) = (reservation.UserId, reservation.Id);
            if (reservation.ReminderSentAt == null && reservation.StartTime <= arrivalSoon)
            {
                reservation.ReminderSentAt = Now;
                var at = reservation.StartTime;
                inventory.Queue(() => notifier?.ReservationReminderAsync(userId, id, "Arrival", at) ?? Task.CompletedTask);
                sent++;
            }
            if (reservation.HoldReminderSentAt == null && reservation.EndTime <= holdEndingSoon && reservation.StartTime <= Now)
            {
                reservation.HoldReminderSentAt = Now;
                var at = reservation.EndTime;
                inventory.Queue(() => notifier?.ReservationReminderAsync(userId, id, "HoldEnding", at) ?? Task.CompletedTask);
                sent++;
            }
        }

        await SaveAndFlushAsync();
        return sent;
    }

    /// <summary>
    /// Scheduled bookings with the vehicle still parked: a reminder before the planned departure, then an overdue
    /// notice (customer and the lot's Staff) once it has passed by the grace time. Each goes out once per booking;
    /// a vehicle that has paid and is driving out is not told it is overdue.
    /// </summary>
    public async Task<int> SendDepartureNoticesAsync()
    {
        if (notices == null)
            return 0;

        var rules = options.Reservations;
        var parked = await pmsContext.Reservations.AsNoTracking()
            .Where(r => r.Status == ReservationStatus.CheckedIn && r.BookingMode == BookingMode.Scheduled
                        && r.DepartureTime != null && r.DepartureTime <= Now.AddMinutes(rules.DepartureReminderMinutes)
                        && r.UserId != null)
            .Select(r => new { r.Id, r.UserId, Departure = r.DepartureTime!.Value })
            .ToListAsync();

        var sent = 0;
        foreach (var booking in parked)
        {
            var refId = booking.Id.ToString(System.Globalization.CultureInfo.InvariantCulture);
            var type = Now >= booking.Departure.AddMinutes(rules.OverstayGraceMinutes) ? NotificationTypes.DepartureOverdue
                : Now < booking.Departure ? NotificationTypes.DepartureSoon
                : null;
            if (type == null
                || await pmsContext.UserNotifications.AnyAsync(n => n.UserId == booking.UserId && n.Type == type && n.RefId == refId))
                continue;
            if (type == NotificationTypes.DepartureOverdue
                && await pmsContext.ParkingSessions.AnyAsync(s => s.ReservationId == booking.Id && s.Status == SessionStatus.Paid
                                                                  && s.ExitWindowEndsAt != null && s.ExitWindowEndsAt >= Now))
                continue;

            notices.ReservationNotice(booking.Id, type);
            sent++;
        }
        return sent;
    }

    /// <summary>4.2.1: the barrier opened but no sensor signal came → the session is cancelled, counters unchanged.</summary>
    public async Task<int> CancelUnconfirmedEntriesAsync()
    {
        var cutoff = Now.AddMinutes(-options.Gate.EntryConfirmTimeoutMinutes);
        var stale = await pmsContext.ParkingSessions
            .Where(s => s.Status == SessionStatus.PendingEntry && s.EntryTime <= cutoff)
            .ToListAsync();
        foreach (var session in stale)
            await gates.CancelPendingEntryAsync(session, "No sensor signal: the vehicle turned around");

        await SaveAndFlushAsync();

        // Each of these sessions counted a vehicle in at the entry lane; none got in, so count them out
        foreach (var lot in stale.GroupBy(s => s.ParkingLotId))
            await occupancy.ReleaseAsync(lot.Key, lot.Count());
        return stale.Count;
    }

    /// <summary>4.3.2 "hủy / quá thời gian chờ": a fee request nobody paid goes back to parked.</summary>
    public async Task<int> ReleaseStalePaymentRequestsAsync()
    {
        var cutoff = Now.AddMinutes(-options.Gate.PaymentLinkMinutes);
        var stale = await pmsContext.ParkingSessions
            .Where(s => s.Status == SessionStatus.PendingPayment && s.UpdatedAt != null && s.UpdatedAt <= cutoff)
            .ToListAsync();

        var released = 0;
        foreach (var session in stale)
        {
            if (await pmsContext.Payments.AnyAsync(p => p.SessionId == session.Id && p.Status == PaymentStatus.Pending && p.ExpiresAt > Now))
                continue;
            session.Status = SessionStatus.Active;
            session.UpdatedAt = Now;
            var (lotId, id, plate) = (session.ParkingLotId, session.Id, session.EntryPlateNumber);
            inventory.Queue(() => notifier?.SessionChangedAsync(lotId, id, SessionStatus.Active, plate) ?? Task.CompletedTask);
            released++;
        }

        await SaveAndFlushAsync();
        return released;
    }

    /// <summary>
    /// Alert the lot (and the owner) once a vehicle is overdue; past the abandoned
    /// threshold open an incident (SessionViolation "Abandoned").
    /// </summary>
    public async Task<int> FlagOverdueSessionsAsync()
    {
        var overdueBefore = Now.AddHours(-options.Gate.OverdueHours);
        var abandonedBefore = Now.AddDays(-options.Gate.AbandonedDays);
        var sessions = await pmsContext.ParkingSessions
            .Where(s => SessionStatus.Inside.Contains(s.Status) && s.EntryTime <= overdueBefore
                        && (s.OverdueNotifiedAt == null || (s.AbandonedFlaggedAt == null && s.EntryTime <= abandonedBefore)))
            .ToListAsync();

        foreach (var session in sessions)
        {
            var (lotId, id, code) = (session.ParkingLotId, session.Id, session.SessionCode);
            if (session.OverdueNotifiedAt == null)
            {
                session.OverdueNotifiedAt = Now;
                inventory.Queue(() => notifier?.OpsAlertAsync(lotId, "SESSION_OVERDUE", $"Vehicle {code} has been parked for over {options.Gate.OverdueHours} hours.", id) ?? Task.CompletedTask);
            }

            if (session.AbandonedFlaggedAt == null && session.EntryTime <= abandonedBefore)
            {
                session.AbandonedFlaggedAt = Now;
                pmsContext.SessionViolations.Add(new SessionViolation
                {
                    SessionId = session.Id,
                    ViolationType = ViolationType.Abandoned,
                    Note = $"Vehicle abandoned for over {options.Gate.AbandonedDays} days",
                    ReportedBy = "System",
                    ReportedAt = Now
                });
                inventory.Queue(() => notifier?.OpsAlertAsync(lotId, "SESSION_ABANDONED", $"Vehicle {code} may be abandoned: an incident was opened.", id) ?? Task.CompletedTask);
            }
        }

        await SaveAndFlushAsync();
        return sessions.Count;
    }

    private void QueueReservation(Reservation r)
    {
        var (userId, id, lotId, status, slotId) = (r.UserId, r.Id, r.ParkingLotId, r.Status, r.SlotId);
        inventory.Queue(() => notifier?.ReservationChangedAsync(userId, id, lotId, status, slotId) ?? Task.CompletedTask);
        // A booking moves the bay's "booked later" flag on the public map
        inventory.TouchSlot(lotId, slotId);
    }

    private async Task SaveAndFlushAsync()
    {
        await pmsContext.SaveChangesAsync();
        await inventory.FlushAsync();
    }
}
