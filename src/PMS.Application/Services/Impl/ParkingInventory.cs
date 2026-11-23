using System.Collections.Concurrent;
using Microsoft.EntityFrameworkCore;
using PMS.Application.Exceptions;
using PMS.Application.Helpers.Parking;
using PMS.Application.Models.Operations;
using PMS.DataAccess.Persistence;
using PMS.DataAccess.Persistence.Entities;

namespace PMS.Application.Services.Impl;

/// <summary>
/// Slot holds and Zone Counters shared by reservations, the gates and the jobs. Changes are staged on
/// the context and the matching pushes are queued; call <see cref="FlushAsync"/> after SaveChanges.
/// Counter rule: a held (Reserved) or parked bay is not available; Occupied counts vehicles inside.
/// </summary>
public class ParkingInventory(
    PmsDbContext pmsContext,
    ILotRealtimeNotifier lotNotifier = null,
    IParkingRealtimeNotifier notifier = null,
    IUserNotificationPublisher fillAlerts = null,
    ILayoutService layouts = null)
{
    /// <summary>One gate per slot id: holds of the same slot never interleave inside this API process.</summary>
    private static readonly ConcurrentDictionary<int, SemaphoreSlim> SlotGates = new();

    private readonly List<Func<Task>> _pushes = [];

    /// <summary>Bays and zones changed per lot since the last flush: their new state is pushed once, after the save.</summary>
    private readonly Dictionary<int, (HashSet<int> Slots, HashSet<int> Zones)> _touched = [];

    /// <summary>
    /// Runs <paramref name="action"/> while no other request of this process works on the same slots.
    /// Across processes the Slot RowVersion and the unique index IX_Reservations_SlotId_Held keep the
    /// first holder the winner; losers get a <see cref="ConflictException"/>.
    /// </summary>
    public static async Task<T> WithSlotLockAsync<T>(IEnumerable<int> slotIds, Func<Task<T>> action)
    {
        // Fixed order so two requests never wait on each other
        var gates = slotIds.Distinct().Order().Select(id => SlotGates.GetOrAdd(id, _ => new SemaphoreSlim(1, 1))).ToList();
        foreach (var gate in gates)
            await gate.WaitAsync();
        try
        {
            return await action();
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConflictException("This slot was just taken by someone else.");
        }
        catch (DbUpdateException e) when (e.InnerException?.Message.Contains("IX_Reservations_SlotId_Held") == true)
        {
            throw new ConflictException("This slot was just taken by someone else.");
        }
        finally
        {
            foreach (var gate in gates)
                gate.Release();
        }
    }

    /// <summary>A bay a walk-in may park in, and the arrival of the next booking of that bay (null: none).</summary>
    public sealed record WalkInBay(Slot Slot, DateTime? NextBookingAt);

    /// <summary>
    /// The one rule for where a walk-in may park (lane, simulation, map): an active, free bay of the lot that no
    /// vehicle stands in and whose next booking is more than <paramref name="holdAhead"/> away (bays booked sooner are
    /// held or about to be). Best first: bays with no booking at all, then those booked furthest ahead, so a booking
    /// keeps its bay whenever the lot can manage. <paramref name="vehicleTypeId"/> keeps the bays that fit it.
    /// </summary>
    public async Task<List<WalkInBay>> WalkInBaysAsync(int lotId, int? vehicleTypeId, DateTime nowUtc, TimeSpan holdAhead)
    {
        var occupied = pmsContext.ParkingSessions.Where(s => s.SlotId != null && SessionStatus.Open.Contains(s.Status)).Select(s => s.SlotId);
        var free = await pmsContext.Slots.AsNoTracking()
            .Where(s => s.Zone.ParkingLotId == lotId && s.Zone.IsActive && s.IsActive && s.Status == SlotStatus.Available
                        && s.Kind != SlotKind.Penalty && !occupied.Contains(s.Id))
            .ToListAsync();
        if (vehicleTypeId is { } typeId)
        {
            var types = await VehicleTypesAsync();
            free = free.Where(s => Compatible(types, s.VehicleTypeId, typeId)).ToList();
        }

        var ids = free.Select(s => s.Id).ToList();
        var nextBooking = (await pmsContext.Reservations.AsNoTracking()
                .Where(r => r.SlotId != null && ids.Contains(r.SlotId.Value)
                            && (r.Status == ReservationStatus.PendingDeposit || r.Status == ReservationStatus.Confirmed))
                .Select(r => new { SlotId = r.SlotId!.Value, r.StartTime })
                .ToListAsync())
            .GroupBy(r => r.SlotId)
            .ToDictionary(g => g.Key, g => g.Min(r => r.StartTime));

        var soon = nowUtc + holdAhead;
        return free
            .Select(s => new WalkInBay(s, nextBooking.TryGetValue(s.Id, out var at) ? at : null))
            .Where(b => b.NextBookingAt == null || b.NextBookingAt > soon)
            .OrderBy(b => b.NextBookingAt == null ? 0 : 1)
            .ThenByDescending(b => b.NextBookingAt)
            .ThenBy(b => b.Slot.Code, StringComparer.Ordinal)
            .ToList();
    }

    /// <summary>Vehicle family for slot / lane matching: all cars share bays; motorbikes use motorbike floors.</summary>
    public static string Family(string vehicleTypeCode) =>
        vehicleTypeCode?.StartsWith("CAR", StringComparison.OrdinalIgnoreCase) == true ? "car"
        : vehicleTypeCode is "MOTORBIKE" ? "two-wheel"
        : vehicleTypeCode ?? string.Empty;

    public async Task<Dictionary<int, VehicleType>> VehicleTypesAsync() =>
        await pmsContext.VehicleTypes.AsNoTracking().ToDictionaryAsync(v => v.Id);

    public static bool Compatible(IReadOnlyDictionary<int, VehicleType> types, int slotTypeId, int vehicleTypeId) =>
        slotTypeId == vehicleTypeId
        || (types.TryGetValue(slotTypeId, out var a) && types.TryGetValue(vehicleTypeId, out var b) && Family(a.Code) == Family(b.Code));

    /// <summary>Marks an Available slot as Reserved and takes one space off its zone counter.</summary>
    public async Task HoldAsync(Slot slot, int lotId)
    {
        if (!slot.IsActive || slot.Status != SlotStatus.Available)
            throw new ConflictException("This slot is no longer available.");

        slot.Status = SlotStatus.Reserved;
        await AdjustCounterAsync(slot.ZoneId, lotId, available: -1, occupied: 0);
        QueueSlot(lotId, slot);
    }

    /// <summary>
    /// Gives a held slot back (expired, cancelled, no-show, lot cancelled, slot change). The held space always returns
    /// to the zone; a bay another vehicle parked in meanwhile keeps its status, for that vehicle is counted on its own.
    /// </summary>
    public async Task ReleaseHoldAsync(int? slotId, int lotId)
    {
        if (slotId == null) return;
        var slot = await pmsContext.Slots.FirstOrDefaultAsync(s => s.Id == slotId);
        if (slot == null) return;

        await AdjustCounterAsync(slot.ZoneId, lotId, available: +1, occupied: 0);
        if (slot.Status != SlotStatus.Reserved) return;
        slot.Status = SlotStatus.Available;
        QueueSlot(lotId, slot);
    }

    /// <summary>
    /// The sensor confirmed the vehicle is in: its held slot (reservation) or chosen bay becomes Occupied;
    /// the counter loses a space only when none was held for it.
    /// </summary>
    public async Task ParkAsync(int? zoneId, int? slotId, int lotId)
    {
        var heldBefore = false;
        if (slotId != null)
        {
            var slot = await pmsContext.Slots.FirstOrDefaultAsync(s => s.Id == slotId);
            if (slot != null && slot.Status != SlotStatus.Occupied)
            {
                heldBefore = slot.Status == SlotStatus.Reserved;
                slot.Status = SlotStatus.Occupied;
                zoneId ??= slot.ZoneId;
                QueueSlot(lotId, slot);
            }
        }

        if (zoneId != null)
            await AdjustCounterAsync(zoneId.Value, lotId, available: heldBefore ? 0 : -1, occupied: +1);
    }

    /// <summary>
    /// The vehicle left (or a ghost session was closed): the bay and the space come back. A vehicle in a penalty bay
    /// gave its space back to the zone when it was towed there, so only the bay comes back.
    /// </summary>
    public async Task LeaveAsync(int? zoneId, int? slotId, int lotId)
    {
        if (slotId != null)
        {
            var slot = await pmsContext.Slots.FirstOrDefaultAsync(s => s.Id == slotId);
            if (slot is { Status: SlotStatus.Occupied })
            {
                slot.Status = SlotStatus.Available;
                zoneId ??= slot.ZoneId;
                QueueSlot(lotId, slot);
            }
            if (slot?.Kind == SlotKind.Penalty)
                return;
        }

        if (zoneId != null)
            await AdjustCounterAsync(zoneId.Value, lotId, available: +1, occupied: -1);
    }

    /// <summary>Moves a zone counter, kept within 0..capacity (a forced entry may leave it off by one).</summary>
    public async Task AdjustCounterAsync(int zoneId, int lotId, int available, int occupied)
    {
        var counter = pmsContext.ZoneCounters.Local.FirstOrDefault(c => c.ZoneId == zoneId)
                      ?? await pmsContext.ZoneCounters.FirstOrDefaultAsync(c => c.ZoneId == zoneId);
        if (counter == null) return;

        counter.AvailableSpaces = Math.Clamp(counter.AvailableSpaces + available, 0, Math.Max(counter.TotalCapacity, 0));
        counter.OccupiedSpaces = Math.Clamp(counter.OccupiedSpaces + occupied, 0, Math.Max(counter.TotalCapacity, 0));
        counter.LastUpdatedAt = DateTime.UtcNow;

        var (a, o, t) = (counter.AvailableSpaces, counter.OccupiedSpaces, counter.TotalCapacity);
        if (notifier != null)
            _pushes.Add(() => notifier.ZoneCounterChangedAsync(lotId, zoneId, a, o, t));
        Touch(lotId, null, zoneId);

        TrackFillLevel(counter);
    }

    /// <summary>
    /// Moves the zone's saved fill alert level along with its counter and, when the zone just became almost full,
    /// full, or has space again, queues the Staff / Manager notice (sent after SaveChanges, by <see cref="FlushAsync"/>).
    /// The level is saved with the counter, so the same alert is never sent twice.
    /// </summary>
    private void TrackFillLevel(ZoneCounter counter)
    {
        var previous = ZoneFillLevel.Normalize(counter.AlertLevel);
        var next = ZoneFillLevel.NextAlertLevel(previous, counter.TotalCapacity, counter.AvailableSpaces);
        if (next == previous) return;

        var changedAt = DateTime.UtcNow;
        counter.AlertLevel = next;
        counter.AlertChangedAt = changedAt;

        var notice = ZoneFillLevel.NoticeFor(previous, next);
        var zoneId = counter.ZoneId;
        if (notice != null && fillAlerts != null)
            _pushes.Add(() =>
            {
                fillAlerts.ZoneFillChanged(zoneId, notice, changedAt);
                return Task.CompletedTask;
            });
    }

    /// <summary>Zones of the lot with their counter and the vehicle type of their bays.</summary>
    public async Task<List<ZoneCounterModel>> CountersAsync(int lotId)
    {
        var zones = await pmsContext.Zones.AsNoTracking()
            .Where(z => z.ParkingLotId == lotId && z.IsActive)
            .Select(z => new
            {
                z.Id,
                z.Code,
                z.Name,
                z.FloorNo,
                Counter = z.ZoneCounter,
                VehicleTypeId = z.Slots.Select(s => (int?)s.VehicleTypeId).FirstOrDefault()
            })
            .ToListAsync();

        return zones.OrderBy(z => z.FloorNo).ThenBy(z => z.Code).Select(z => new ZoneCounterModel
        {
            ZoneId = z.Id,
            ZoneCode = z.Code,
            ZoneName = z.Name,
            VehicleTypeId = z.VehicleTypeId,
            TotalCapacity = z.Counter?.TotalCapacity ?? 0,
            OccupiedSpaces = z.Counter?.OccupiedSpaces ?? 0,
            AvailableSpaces = z.Counter?.AvailableSpaces ?? 0
        }).ToList();
    }

    /// <summary>Queues a push to run after SaveChanges.</summary>
    public void Queue(Func<Task> push) => _pushes.Add(push);

    /// <summary>The bay's live state (e.g. its "booked later" flag) changed without a status change: push it on flush.</summary>
    public void TouchSlot(int lotId, int? slotId)
    {
        if (slotId != null) Touch(lotId, slotId, null);
    }

    private void Touch(int lotId, int? slotId, int? zoneId)
    {
        if (!_touched.TryGetValue(lotId, out var touched))
            _touched[lotId] = touched = ([], []);
        if (slotId is { } slot) touched.Slots.Add(slot);
        if (zoneId is { } zone) touched.Zones.Add(zone);
    }

    /// <summary>Sends the queued pushes (after a successful save). Failures never break the request.</summary>
    public async Task FlushAsync()
    {
        var pushes = _pushes.ToList();
        _pushes.Clear();
        var touched = _touched.ToList();
        _touched.Clear();
        foreach (var push in pushes)
        {
            try
            {
                await push();
            }
            catch
            {
                // Real-time is best effort; clients poll as a fallback
            }
        }

        if (lotNotifier == null || layouts == null) return;
        // One patch per lot and save, read after the save: a burst of changes reaches the maps as one message
        foreach (var (lotId, (slots, zones)) in touched)
        {
            try
            {
                var changes = await layouts.GetLiveChangesAsync(lotId, slots, zones);
                if (changes.Cells.Count > 0 || changes.ZoneCounters.Count > 0)
                    await lotNotifier.LotLiveChangedAsync(changes);
            }
            catch
            {
                // Best effort as above: the map reloads the plan on its next sync
            }
        }
    }

    /// <summary>Sets a bay's status without touching its zone counter (the caller accounts for the space) and pushes it.</summary>
    public void MarkSlot(int lotId, Slot slot, string status)
    {
        if (slot.Status == status) return;
        slot.Status = status;
        QueueSlot(lotId, slot);
    }

    private void QueueSlot(int lotId, Slot slot)
    {
        var (id, status) = (slot.Id, slot.Status);
        if (lotNotifier != null)
            _pushes.Add(() => lotNotifier.SlotStatusChangedAsync(lotId, id, status));
        Touch(lotId, id, slot.ZoneId);
    }
}
