using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using PMS.Application.Exceptions;
using PMS.Application.Helpers.Parking;
using PMS.Application.Models.DutySchedule;
using PMS.DataAccess.Persistence.Entities;

namespace PMS.Application.Services.Impl;

/// <summary>
/// Monthly pay: full-time Staff 5,800,000 and Managers 10,000,000 a month, by the days employed in the month.
/// Full-time Staff lose the value of each weekly shift missed, on unpaid leave or partly missed by coming late;
/// they earn 30,000 an hour for shifts beyond their weekly pattern and backup Staff 30,000 per hour worked.
/// An Admin pays a finished month with one action; Staff and Managers can also simulate a payday.
/// </summary>
public partial class DutyScheduleService
{
    private const string Unpaid = "Unpaid";
    private const string Paid = "Paid";
    private const int LateGraceMinutes = 30;
    private static readonly JsonSerializerOptions LineJson = new(JsonSerializerDefaults.Web);
    private static readonly TimeZoneInfo PayZone = ParkingText.FindTimeZone("SE Asia Standard Time");

    private DateOnly PayToday => DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(Now, PayZone));

    private static DateOnly MonthOf(DateOnly date) => new(date.Year, date.Month, 1);

    private static decimal Round(decimal amount) => Math.Round(amount, 0, MidpointRounding.AwayFromZero);

    private bool MonthEnded(DateOnly month) => month.AddMonths(1) <= PayToday;

    private void EnsureAdmin()
    {
        if (scope.Role != "Admin") throw new ForbiddenException("Only an Admin manages payroll.");
    }

    private sealed record Payee(Employee Employee, string Kind, int? LotId);

    /// <summary>Staff and Managers employed during the month.</summary>
    private async Task<List<Payee>> PayeesAsync(DateOnly month, int? employeeId = null)
    {
        var monthEnd = month.AddMonths(1).AddDays(-1);
        var roles = await identity.Users.AsNoTracking().Where(u => u.Role == StaffRole || u.Role == "Manager")
            .Select(u => new { u.Id, u.Role }).ToDictionaryAsync(u => u.Id, u => u.Role);
        var userIds = roles.Keys.ToList();
        var employees = await db.Employees.AsNoTracking()
            .Where(e => userIds.Contains(e.UserId) && (employeeId == null || e.Id == employeeId)
                && (e.HireDate == null || e.HireDate <= monthEnd))
            .ToListAsync();
        // Someone who left is still owed the part of the month they worked, and any adjustment
        var worked = (await db.DutyShiftAttendances.AsNoTracking().Where(a => a.WorkDate >= month && a.WorkDate <= monthEnd && a.CheckInAt != null)
            .Select(a => a.EmployeeId).Distinct().ToListAsync()).ToHashSet();
        var adjusted = (await db.PayAdjustments.AsNoTracking().Where(a => a.Month == month).Select(a => a.EmployeeId).Distinct().ToListAsync()).ToHashSet();
        employees = employees.Where(e => e.Status == ActiveStatus || e.TerminationDate >= month
            || (e.TerminationDate == null && worked.Contains(e.Id)) || adjusted.Contains(e.Id)).ToList();
        var managedLots = await db.ParkingLots.AsNoTracking().Where(l => !l.IsDeleted && l.ManagerUserId != null)
            .GroupBy(l => l.ManagerUserId).Select(g => new { g.Key, LotId = g.Min(l => l.Id) }).ToDictionaryAsync(g => g.Key, g => g.LotId);
        return employees.Select(e => roles[e.UserId] == "Manager"
                ? new Payee(e, EmploymentTypes.Manager, managedLots.TryGetValue(e.UserId, out var lotId) ? lotId : null)
                : new Payee(e, EmploymentTypes.IsValid(e.EmploymentType) ? e.EmploymentType : EmploymentTypes.FullTime, e.ParkingLotId))
            .ToList();
    }

    /// <summary>Paid minutes of a shift: check-in to check-out, inside the shift's hours.</summary>
    private static int PaidMinutes(LotInfo lot, DutyShiftAttendance a)
    {
        if (a.CheckInAt is not DateTime inAt || a.CheckOutAt is not DateTime outAt) return 0;
        var start = SlotStart(lot, a.WorkDate, a.Slot);
        var end = SlotEnd(lot, a.WorkDate, a.Slot);
        var from = inAt > start ? inAt : start;
        var to = outAt < end ? outAt : end;
        return to > from ? (int)Math.Floor((to - from).TotalMinutes) : 0;
    }


    /// <summary>
    /// What the pay of a month is calculated from, loaded once for every payee: one query per table instead of several
    /// per person, and each lot and its duty board read once however many people worked there.
    /// </summary>
    private sealed class PayMonth
    {
        public required DateOnly Month { get; init; }
        public required DateOnly MonthEnd { get; init; }
        public required ILookup<int, DutyShiftAttendance> Records { get; init; }
        public required ILookup<int, EmploymentTypeChange> TypeChanges { get; init; }
        public required ILookup<int, PayAdjustment> Adjustments { get; init; }
        public required ILookup<int, DateOnly> UnpaidLeaveDays { get; init; }
        public Dictionary<int, LotInfo> Lots { get; } = new();
        public Dictionary<int, Schedule> Schedules { get; } = new();
    }

    private async Task<PayMonth> LoadPayMonthAsync(DateOnly month, IEnumerable<Payee> payees)
    {
        var monthEnd = month.AddMonths(1).AddDays(-1);
        var ids = payees.Select(p => p.Employee.Id).Distinct().ToList();
        var records = await db.DutyShiftAttendances.AsNoTracking()
            .Where(a => ids.Contains(a.EmployeeId) && a.WorkDate >= month && a.WorkDate <= monthEnd).ToListAsync();
        var typeChanges = await db.EmploymentTypeChanges.AsNoTracking().Where(c => ids.Contains(c.EmployeeId))
            .OrderBy(c => c.EffectiveFrom).ThenBy(c => c.Id).ToListAsync();
        var adjustments = await db.PayAdjustments.AsNoTracking().Where(a => ids.Contains(a.EmployeeId) && a.Month == month)
            .OrderBy(a => a.CreatedAt).ToListAsync();
        var unpaidDays = await (from day in db.DutyLeaveDays
                                join request in db.DutyLeaveRequests on day.DutyLeaveRequestId equals request.Id
                                where ids.Contains(day.EmployeeId) && request.Status == Approved && day.HadShift && !day.IsPaid
                                    && day.LeaveDate >= month && day.LeaveDate <= monthEnd
                                select new { day.EmployeeId, day.LeaveDate }).ToListAsync();
        return new PayMonth
        {
            Month = month, MonthEnd = monthEnd,
            Records = records.ToLookup(r => r.EmployeeId),
            TypeChanges = typeChanges.ToLookup(c => c.EmployeeId),
            Adjustments = adjustments.ToLookup(a => a.EmployeeId),
            UnpaidLeaveDays = unpaidDays.ToLookup(d => d.EmployeeId, d => d.LeaveDate),
        };
    }

    private async Task<LotInfo> PayLotAsync(PayMonth data, int lotId)
    {
        if (data.Lots.TryGetValue(lotId, out var cached)) return cached;
        // A lot deleted later still has to be paid for
        var lot = await db.ParkingLots.AsNoTracking().Where(l => l.Id == lotId)
            .Select(l => new { l.Id, l.Name, l.ManagerUserId, l.TimeZoneId }).SingleAsync();
        return data.Lots[lotId] = new LotInfo(lot.Id, lot.Name, lot.ManagerUserId, ParkingText.FindTimeZone(lot.TimeZoneId));
    }

    private async Task<Schedule> PayScheduleAsync(PayMonth data, int lotId)
    {
        if (data.Schedules.TryGetValue(lotId, out var cached)) return cached;
        return data.Schedules[lotId] = await LoadScheduleAsync(lotId, data.Month, data.MonthEnd);
    }

    /// <summary>Last day of the month the person was employed; before the month when they did not work in it.</summary>
    private static DateOnly LastPaidDay(Employee e, IEnumerable<DutyShiftAttendance> records, DateOnly month, DateOnly monthEnd)
    {
        if (e.Status == ActiveStatus) return monthEnd;
        if (e.TerminationDate is DateOnly ended) return ended < monthEnd ? ended : monthEnd;
        // Deactivated before the end date was recorded: up to the last shift they worked
        return records.Where(r => r.CheckInAt != null).Select(r => (DateOnly?)r.WorkDate).Max() ?? month.AddDays(-1);
    }

    private async Task<PaySlip> CalculateAsync(Payee payee, PayMonth data)
    {
        var e = payee.Employee;
        var month = data.Month;
        var monthEnd = data.MonthEnd;
        var lines = new List<PayLineModel>();
        decimal baseAmount = 0, overtime = 0;

        var records = data.Records[e.Id].ToList();
        var lots = new Dictionary<int, LotInfo>();
        foreach (var lotId in records.Select(r => r.ParkingLotId).Distinct()) lots[lotId] = await PayLotAsync(data, lotId);

        var typeChanges = data.TypeChanges[e.Id].ToList();
        bool OnSalary(DateOnly date)
        {
            if (payee.Kind == EmploymentTypes.Manager) return true;
            var type = typeChanges.LastOrDefault(c => c.EffectiveFrom <= date)?.ToType
                ?? typeChanges.FirstOrDefault()?.FromType ?? payee.Kind;
            return type == EmploymentTypes.FullTime;
        }

        var firstDay = e.HireDate is DateOnly hired && hired > month ? hired : month;
        var salaryDays = Days(firstDay, LastPaidDay(e, records, month, monthEnd)).Where(OnSalary).ToHashSet();
        if (salaryDays.Count > 0)
        {
            var monthly = payee.Kind == EmploymentTypes.Manager ? pay.ManagerMonthly : pay.FullTimeStaffMonthly;
            var whole = salaryDays.Count == monthEnd.Day;
            baseAmount = whole ? monthly : Round(monthly * salaryDays.Count / monthEnd.Day);
            lines.Add(new PayLineModel
            {
                Kind = "Base", Label = whole ? "Base salary" : $"Base salary ({salaryDays.Count} of {monthEnd.Day} days)",
                Quantity = 1, UnitAmount = baseAmount, Amount = baseAmount,
            });
        }

        if (payee.Kind != EmploymentTypes.Manager)
        {
            if (salaryDays.Count > 0)
                overtime += await AddSalaryShiftLinesAsync(lines, e, baseAmount, salaryDays, records, lots, data);
            overtime += AddHours(lines, "Hours", "Hours worked",
                records.Where(r => r.CheckInAt != null && r.CheckOutAt != null && !salaryDays.Contains(r.WorkDate)).ToList(), lots);
        }

        var adjustments = data.Adjustments[e.Id].ToList();
        foreach (var a in adjustments)
            lines.Add(new PayLineModel { Kind = "Adjustment", Label = $"Adjustment: {a.Reason}", Quantity = 1, UnitAmount = a.Amount, Amount = a.Amount });

        var deductions = -lines.Where(l => l.Kind is "Absence" or "Late" or "UnpaidLeave").Sum(l => l.Amount);
        var adjustTotal = adjustments.Sum(a => a.Amount);
        var net = baseAmount - deductions + overtime + adjustTotal;
        if (net < 0)
        {
            lines.Add(new PayLineModel { Kind = "NetFloor", Label = "Net pay cannot go below 0", Quantity = 1, UnitAmount = -net, Amount = -net });
            net = 0;
        }
        return new PaySlip
        {
            EmployeeId = e.Id, UserId = e.UserId, ParkingLotId = payee.LotId, Month = month, Kind = payee.Kind,
            BaseAmount = baseAmount, Deductions = deductions, Overtime = overtime, Adjustments = adjustTotal,
            NetAmount = net, Status = Unpaid,
            LinesJson = JsonSerializer.Serialize(lines, LineJson),
        };
    }

    /// <summary>
    /// The salary is spread over the hours of the person's weekly shifts in the paid days. A shift missed, on unpaid leave
    /// or started more than half way through loses its whole value; more than 30 minutes late loses the minutes missed.
    /// Returns the pay for shifts beyond the weekly pattern.
    /// </summary>
    private async Task<decimal> AddSalaryShiftLinesAsync(List<PayLineModel> lines, Employee e, decimal baseAmount, HashSet<DateOnly> salaryDays,
        List<DutyShiftAttendance> records, Dictionary<int, LotInfo> lots, PayMonth data)
    {
        if (e.ParkingLotId is int currentLot && !lots.ContainsKey(currentLot)) lots[currentLot] = await PayLotAsync(data, currentLot);
        var schedules = new Dictionary<int, Schedule>();
        foreach (var lotId in lots.Keys) schedules[lotId] = await PayScheduleAsync(data, lotId);

        // After a move the old lot's pattern may still name the person: it counts only where they have a record
        var planned = (from lotId in lots.Keys
                       from date in salaryDays.OrderBy(d => d)
                       from slot in schedules[lotId].PatternSlots(e.Id, date)
                       where lotId == e.ParkingLotId || records.Any(r => r.ParkingLotId == lotId && r.WorkDate == date && r.Slot == slot)
                       select (Lot: lotId, Date: date, Slot: slot, Minutes: DutySlots.Hours(date) * 60)).ToList();
        var totalMinutes = planned.Sum(p => p.Minutes);

        var unpaidDays = data.UnpaidLeaveDays[e.Id].ToHashSet();

        var absent = new List<(int Minutes, string Detail)>();
        var late = new List<(int Minutes, string Detail)>();
        var unpaid = new List<(int Minutes, string Detail)>();
        foreach (var p in planned)
        {
            var label = $"{p.Date:yyyy-MM-dd} {DutySlots.Label(p.Date, p.Slot)}";
            var record = records.FirstOrDefault(r => r.ParkingLotId == p.Lot && r.WorkDate == p.Date && r.Slot == p.Slot);
            if (record?.Status == Absent) absent.Add((p.Minutes, label));
            else if (record?.CheckInAt is DateTime checkIn)
            {
                var start = SlotStart(lots[p.Lot], p.Date, p.Slot);
                var assigned = schedules[p.Lot].At(p.Date, p.Slot).AssignedAt;
                var from = assigned is DateTime at && at > start ? at : start;
                var minutes = (int)Math.Floor((checkIn - from).TotalMinutes);
                if (minutes > p.Minutes / 2) absent.Add((p.Minutes, $"{label} ({minutes} min late)"));
                else if (minutes > LateGraceMinutes) late.Add((minutes, $"{label} ({minutes} min)"));
            }
            else if (record == null && unpaidDays.Contains(p.Date)) unpaid.Add((p.Minutes, label));
        }

        // Rounded on the running total, so losing every shift takes exactly the whole base salary
        var done = 0;
        decimal Upto(int minutes) => totalMinutes == 0 ? 0 : Round(baseAmount * minutes / totalMinutes);
        void AddDeduction(string kind, string label, List<(int Minutes, string Detail)> items)
        {
            if (items.Count == 0) return;
            var minutes = items.Sum(i => i.Minutes);
            var amount = Upto(done + minutes) - Upto(done);
            done += minutes;
            lines.Add(new PayLineModel
            {
                Kind = kind, Label = label, Quantity = items.Count, UnitAmount = -Round(amount / items.Count), Amount = -amount,
                Details = items.Select(i => i.Detail).ToList(),
            });
        }
        AddDeduction("Absence", $"Absent {absent.Count} shift(s)", absent);
        AddDeduction("Late", $"Late {late.Count} shift(s)", late);
        AddDeduction("UnpaidLeave", $"Unpaid leave {unpaid.Count} shift(s)", unpaid);

        // Shifts beyond the person's weekly pattern on a day are extra (a second shift, or a shift on a day off)
        var extra = new List<DutyShiftAttendance>();
        foreach (var group in records.Where(r => r.CheckInAt != null && r.CheckOutAt != null && salaryDays.Contains(r.WorkDate))
                     .GroupBy(r => (r.ParkingLotId, r.WorkDate)))
        {
            var slots = schedules[group.Key.ParkingLotId].PatternSlots(e.Id, group.Key.WorkDate).ToHashSet();
            var count = Math.Max(0, group.Count() - slots.Count);
            extra.AddRange(group.OrderBy(r => slots.Contains(r.Slot)).ThenByDescending(r => r.Slot).Take(count));
        }
        return AddHours(lines, "ExtraHours", "Extra shifts", extra, lots);
    }

    private static bool IsEmpty(PaySlip slip) => slip.NetAmount == 0 && slip.BaseAmount == 0 && slip.Adjustments == 0 && slip.Overtime == 0;

    private decimal AddHours(List<PayLineModel> lines, string kind, string label, List<DutyShiftAttendance> shifts, Dictionary<int, LotInfo> lots)
    {
        // Paid in whole hours: each shift counts the full hours worked inside it
        int Hours(DutyShiftAttendance s) => PaidMinutes(lots[s.ParkingLotId], s) / 60;
        var hours = shifts.Sum(Hours);
        if (hours == 0) return 0;
        var amount = hours * pay.HourlyRate;
        lines.Add(new PayLineModel
        {
            Kind = kind, Label = $"{label} ({hours}h)", Quantity = hours, UnitAmount = pay.HourlyRate, Amount = amount,
            Details = shifts.Where(s => Hours(s) > 0).OrderBy(s => s.WorkDate).ThenBy(s => s.Slot)
                .Select(s => $"{s.WorkDate:yyyy-MM-dd} {DutySlots.Label(s.WorkDate, s.Slot)} ({Hours(s)}h)").ToList(),
        });
        return amount;
    }

    /// <summary>Creates or refreshes the unpaid payslips of a finished month (paid ones never change).</summary>
    private async Task EnsureMonthSlipsAsync(DateOnly month)
    {
        if (!MonthEnded(month)) return;
        await WriteAsync(async () =>
        {
            var existing = await db.PaySlips.Where(p => p.Month == month && !p.IsSimulated).ToDictionaryAsync(p => p.EmployeeId);
            var payees = await PayeesAsync(month);
            var data = await LoadPayMonthAsync(month, payees);
            var payeeIds = payees.Select(p => p.Employee.Id).ToHashSet();
            db.PaySlips.RemoveRange(existing.Values.Where(s => s.Status == Unpaid && !payeeIds.Contains(s.EmployeeId)));
            foreach (var payee in payees)
            {
                existing.TryGetValue(payee.Employee.Id, out var slip);
                if (slip?.Status == Paid) continue;
                var fresh = await CalculateAsync(payee, data);
                if (IsEmpty(fresh))
                {
                    // A backup with no hours (and no adjustment) has nothing to be paid
                    if (slip != null) db.PaySlips.Remove(slip);
                    continue;
                }
                if (slip == null)
                {
                    fresh.CreatedAt = fresh.UpdatedAt = Now;
                    db.PaySlips.Add(fresh);
                    continue;
                }
                if (slip.LinesJson == fresh.LinesJson && slip.NetAmount == fresh.NetAmount && slip.ParkingLotId == fresh.ParkingLotId) continue;
                slip.Kind = fresh.Kind; slip.ParkingLotId = fresh.ParkingLotId;
                slip.BaseAmount = fresh.BaseAmount; slip.Deductions = fresh.Deductions; slip.Overtime = fresh.Overtime;
                slip.Adjustments = fresh.Adjustments; slip.NetAmount = fresh.NetAmount; slip.LinesJson = fresh.LinesJson;
                slip.UpdatedAt = Now;
            }
            await db.SaveChangesAsync();
            return true;
        });
    }

    private async Task<List<PaySlipModel>> SlipModelsAsync(IEnumerable<PaySlip> slips)
    {
        var list = slips.ToList();
        var employeeIds = list.Select(s => s.EmployeeId).Distinct().ToList();
        var employees = await db.Employees.AsNoTracking().Where(e => employeeIds.Contains(e.Id))
            .ToDictionaryAsync(e => e.Id, e => new { e.FullName, e.EmployeeCode });
        var lots = await db.ParkingLots.AsNoTracking().ToDictionaryAsync(l => l.Id, l => l.Name);
        return list.Select(s => new PaySlipModel
        {
            Id = s.Id, EmployeeId = s.EmployeeId, EmployeeName = employees.TryGetValue(s.EmployeeId, out var e) ? e.FullName : null,
            EmployeeCode = e?.EmployeeCode, ParkingLotId = s.ParkingLotId,
            LotName = s.ParkingLotId is int lotId && lots.TryGetValue(lotId, out var name) ? name : null,
            Month = s.Month, Kind = s.Kind, BaseAmount = s.BaseAmount, Deductions = s.Deductions, Overtime = s.Overtime,
            Adjustments = s.Adjustments, NetAmount = s.NetAmount, Status = s.Status, IsSimulated = s.IsSimulated, PaidAt = s.PaidAt,
            Lines = string.IsNullOrEmpty(s.LinesJson) ? [] : JsonSerializer.Deserialize<List<PayLineModel>>(s.LinesJson, LineJson) ?? [],
        }).ToList();
    }

    /* Admin ------------------------------------------------------------- */

    public async Task<PayrollReportModel> PayrollReportAsync(DateOnly monthDate, int? lotId, string kind, string status, bool includeSimulated)
    {
        EnsureAdmin();
        var month = MonthOf(monthDate);
        var ended = MonthEnded(month);
        await EnsureMonthSlipsAsync(month);
        var (pendingLeave, openShifts) = await PayrollBlockersAsync(month);

        List<PaySlip> real;
        if (ended) real = await db.PaySlips.AsNoTracking().Where(p => p.Month == month && !p.IsSimulated).ToListAsync();
        else
        {
            // A month still running: what each person would get so far (nothing is saved)
            real = [];
            var payees = await PayeesAsync(month);
            var data = await LoadPayMonthAsync(month, payees);
            foreach (var payee in payees)
            {
                var s = await CalculateAsync(payee, data);
                if (IsEmpty(s)) continue;
                s.Status = "Estimate";
                real.Add(s);
            }
        }
        var simulated = includeSimulated
            ? await db.PaySlips.AsNoTracking().Where(p => p.Month == month && p.IsSimulated).ToListAsync()
            : [];

        var rows = real.Concat(simulated)
            .Where(p => lotId == null || p.ParkingLotId == lotId)
            .Where(p => string.IsNullOrEmpty(kind) || p.Kind == kind)
            .Where(p => string.IsNullOrEmpty(status) || p.Status == status)
            .ToList();
        var models = (await SlipModelsAsync(rows))
            .OrderBy(m => m.IsSimulated).ThenBy(m => m.Kind == EmploymentTypes.Manager ? 0 : m.Kind == EmploymentTypes.FullTime ? 1 : 2)
            .ThenBy(m => m.LotName).ThenBy(m => m.EmployeeName).ThenByDescending(m => m.PaidAt).ToList();
        return new PayrollReportModel
        {
            Month = month, MonthEnded = ended, PendingLeaveRequests = pendingLeave, OpenShifts = openShifts,
            UnpaidCount = models.Count(m => !m.IsSimulated && m.Status == Unpaid),
            UnpaidTotal = models.Where(m => !m.IsSimulated && m.Status == Unpaid).Sum(m => m.NetAmount),
            PaidTotal = models.Where(m => !m.IsSimulated && m.Status == Paid).Sum(m => m.NetAmount),
            SimulatedTotal = models.Where(m => m.IsSimulated).Sum(m => m.NetAmount),
            Slips = models,
        };
    }

    /// <summary>What must be settled before a month's pay is final: leave still undecided and shifts not closed yet.</summary>
    private async Task<(int PendingLeave, int OpenShifts)> PayrollBlockersAsync(DateOnly month)
    {
        var monthEnd = month.AddMonths(1).AddDays(-1);
        var leave = await db.DutyLeaveRequests.CountAsync(r => r.Status == Pending && r.FromDate <= monthEnd && r.ToDate >= month);
        var open = await db.DutyShiftAttendances.CountAsync(a => a.Status == Working && a.CheckOutAt == null && a.WorkDate >= month && a.WorkDate <= monthEnd);
        return (leave, open);
    }

    public async Task<PayAllResultModel> PayAllAsync(PayAllInput input)
    {
        EnsureAdmin();
        var month = MonthOf(input.Month);
        if (!MonthEnded(month)) throw new BadRequestException("A month can only be paid once it has ended.");
        await EnsureMonthSlipsAsync(month);
        var result = await WriteAsync(async () =>
        {
            var (pendingLeave, openShifts) = await PayrollBlockersAsync(month);
            if (pendingLeave > 0) throw new BadRequestException("Some leave requests of this month are still waiting. Decide them before paying.");
            if (openShifts > 0) throw new BadRequestException("Some shifts of this month are still open. Try again once they have closed.");
            var slips = await db.PaySlips.Where(p => p.Month == month && !p.IsSimulated && p.Status == Unpaid).ToListAsync();
            if (slips.Count == 0) throw new BadRequestException("Everyone is already paid for this month.");
            foreach (var slip in slips)
            {
                slip.Status = Paid;
                slip.PaidAt = Now;
                slip.PaidByUserId = scope.UserId;
                slip.UpdatedAt = Now;
                Notify(slip.UserId, "PayrollPaid", "Salary paid", $"Your salary for {month:MM/yyyy} is paid: {slip.NetAmount:#,0} VND.",
                    slip.ParkingLotId ?? 0, month, "PaySlip", slip.Id.ToString());
            }
            await SaveAndPublishAsync(slips.First().ParkingLotId ?? 0);
            return new PayAllResultModel(month, slips.Count, slips.Sum(s => s.NetAmount));
        });
        return result;
    }

    public async Task<PaySlipModel> SlipAsync(long id)
    {
        var slip = await db.PaySlips.AsNoTracking().SingleOrDefaultAsync(p => p.Id == id) ?? throw new NotFoundException("Payslip not found.");
        if (scope.Role != "Admin" && slip.UserId != scope.UserId) throw new NotFoundException("Payslip not found.");
        return (await SlipModelsAsync([slip]))[0];
    }

    public async Task<PayrollReportModel> AddAdjustmentAsync(PayAdjustmentInput input)
    {
        EnsureAdmin();
        var month = MonthOf(input.Month);
        var reason = input.Reason?.Trim();
        if (string.IsNullOrEmpty(reason) || reason.Length > 500) throw new BadRequestException("Give a reason of at most 500 characters.");
        if (input.Amount == 0 || Math.Abs(input.Amount) > 100_000_000) throw new BadRequestException("Enter an amount other than 0, up to 100,000,000 VND.");
        if (!await db.Employees.AnyAsync(e => e.Id == input.EmployeeId)) throw new NotFoundException("Employee not found.");
        if (await db.PaySlips.AnyAsync(p => p.EmployeeId == input.EmployeeId && p.Month == month && !p.IsSimulated && p.Status == Paid))
            throw new BadRequestException("This month is already paid for this person. Add the adjustment to a later month.");
        db.PayAdjustments.Add(new PayAdjustment
        {
            EmployeeId = input.EmployeeId, Month = month, Amount = Round(input.Amount), Reason = reason, CreatedByUserId = scope.UserId, CreatedAt = Now,
        });
        await db.SaveChangesAsync();
        return await PayrollReportAsync(month, null, null, null, true);
    }

    /* Staff and Managers ------------------------------------------------ */

    private async Task<Payee> MePayeeAsync()
    {
        if (scope.Role is not (StaffRole or "Manager")) throw new ForbiddenException("Only Staff and Managers have payslips.");
        var userId = scope.UserId;
        var employee = await db.Employees.AsNoTracking().FirstOrDefaultAsync(e => e.UserId == userId) ?? throw new NotFoundException("No employee record for this account.");
        var month = MonthOf(PayToday);
        return (await PayeesAsync(month, employee.Id)).FirstOrDefault()
            ?? new Payee(employee, scope.Role == "Manager" ? EmploymentTypes.Manager
                : EmploymentTypes.IsValid(employee.EmploymentType) ? employee.EmploymentType : EmploymentTypes.FullTime, employee.ParkingLotId);
    }

    public async Task<IReadOnlyList<PaySlipModel>> MyPayslipsAsync()
    {
        var me = await MePayeeAsync();
        var slips = await db.PaySlips.AsNoTracking().Where(p => p.EmployeeId == me.Employee.Id && p.Status == Paid)
            .OrderByDescending(p => p.PaidAt).Take(60).ToListAsync();
        return await SlipModelsAsync(slips);
    }

    public bool SimulationAllowed => pay.AllowSimulation;

    public async Task<PaySlipModel> SimulatePaydayAsync(SimulatePayInput input)
    {
        if (!pay.AllowSimulation) throw new ForbiddenException("Payday simulation is turned off.");
        var me = await MePayeeAsync();
        if (input.OvertimeHours is < 0 or > 200)
            throw new BadRequestException("Overtime hours must be a whole number between 0 and 200.");
        var lines = new List<PayLineModel>();
        var includeBase = input.IncludeBase && me.Kind != EmploymentTypes.Backup;
        if (includeBase)
        {
            var monthly = me.Kind == EmploymentTypes.Manager ? pay.ManagerMonthly : pay.FullTimeStaffMonthly;
            lines.Add(new PayLineModel { Kind = "Base", Label = "Base salary (simulated)", Quantity = 1, UnitAmount = monthly, Amount = monthly });
        }
        if (input.OvertimeHours > 0)
            lines.Add(new PayLineModel
            {
                Kind = me.Kind == EmploymentTypes.Backup ? "Hours" : "ExtraHours", Label = $"{(me.Kind == EmploymentTypes.Backup ? "Hours worked" : "Overtime")} ({input.OvertimeHours}h, simulated)",
                Quantity = input.OvertimeHours, UnitAmount = pay.HourlyRate, Amount = Round(input.OvertimeHours * pay.HourlyRate),
            });
        if (lines.Count == 0) throw new BadRequestException("Choose the base salary or enter some overtime hours.");

        var baseAmount = lines.Where(l => l.Kind == "Base").Sum(l => l.Amount);
        var extra = lines.Where(l => l.Kind != "Base").Sum(l => l.Amount);
        var slip = new PaySlip
        {
            EmployeeId = me.Employee.Id, UserId = me.Employee.UserId, ParkingLotId = me.LotId, Month = MonthOf(PayToday), Kind = me.Kind,
            BaseAmount = baseAmount, Overtime = extra, NetAmount = baseAmount + extra, Status = Paid, IsSimulated = true,
            PaidAt = Now, PaidByUserId = me.Employee.UserId, LinesJson = JsonSerializer.Serialize(lines, LineJson), CreatedAt = Now, UpdatedAt = Now,
        };
        db.PaySlips.Add(slip);
        await db.SaveChangesAsync();
        return (await SlipModelsAsync([slip]))[0];
    }

    /// <summary>Daily: on the 1st, prepares last month's payslips and tells the Admins.</summary>
    public async Task<int> PreparePayrollAsync()
    {
        var today = PayToday;
        if (today.Day != 1) return 0;
        var month = MonthOf(today).AddMonths(-1);
        await EnsureMonthSlipsAsync(month);
        var refId = month.ToString("yyyy-MM");
        var admins = await identity.Users.AsNoTracking().Where(u => u.Role == "Admin" && u.IsActive).Select(u => u.Id).ToListAsync();
        var told = await db.UserNotifications.AsNoTracking().Where(n => n.Type == "PayrollReady" && n.RefId == refId).Select(n => n.UserId).ToListAsync();
        var count = await db.PaySlips.CountAsync(p => p.Month == month && !p.IsSimulated && p.Status == Unpaid);
        if (count == 0) return 0;
        var total = await db.PaySlips.Where(p => p.Month == month && !p.IsSimulated && p.Status == Unpaid).SumAsync(p => p.NetAmount);
        foreach (var admin in admins.Except(told))
            Notify(admin, "PayrollReady", "Payroll ready", $"Payroll for {month:MM/yyyy} is ready: {count} people, {total:#,0} VND.", 0, month, "Payroll", refId);
        await SaveAndPublishAsync(0);
        PublishCommitted();
        return count;
    }
}
