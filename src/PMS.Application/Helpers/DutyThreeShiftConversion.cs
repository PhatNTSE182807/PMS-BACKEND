using Microsoft.EntityFrameworkCore;
using PMS.Application.Models.DutySchedule;
using PMS.DataAccess.Persistence;
using PMS.DataAccess.Persistence.Entities;

namespace PMS.Application.Helpers;

/// <summary>
/// Moves the duty board from 4 six-hour shifts to 3 eight-hour shifts on <see cref="DutySlots.ThreeShiftsFrom"/>.
/// Weekly patterns from that date are rebuilt; earlier patterns, overrides and attendance keep their old meaning.
/// Repeatable: a lot that already has a three-shift pattern is skipped.
/// </summary>
public static class DutyThreeShiftConversion
{
    private const int LastSlot = 2;
    private const int OldEveningSlot = 3;

    /// <summary>
    /// A weekly pattern where each person works at most one shift a day and never two shifts in a row.
    /// Work is spread evenly; on a tie the person who had the matching old shift keeps it. A cell nobody can take stays empty.
    /// </summary>
    public static Dictionary<(int Day, int Slot), int> BuildPattern(IReadOnlyDictionary<(int Day, int Slot), int> oldCells,
        IReadOnlyCollection<int> staff, IReadOnlySet<(int Day, int Slot, int EmployeeId)> blocked = null)
    {
        var result = new Dictionary<(int Day, int Slot), int>();
        var shifts = staff.ToDictionary(id => id, _ => 0);

        bool Has(int day, int slot, int id) => result.TryGetValue((day, slot), out var e) && e == id;
        bool CanWork(int day, int slot, int id)
        {
            if (blocked?.Contains((day, slot, id)) == true) return false;
            if (Enumerable.Range(0, LastSlot + 1).Any(s => Has(day, s, id))) return false;
            if (slot == 0 && Has(day == 1 ? 7 : day - 1, LastSlot, id)) return false;
            return slot != LastSlot || !Has(day == 7 ? 1 : day + 1, 0, id);
        }

        for (var day = 1; day <= 7; day++)
            for (var slot = 0; slot <= LastSlot; slot++)
            {
                var oldSlot = slot == LastSlot ? OldEveningSlot : slot;
                oldCells.TryGetValue((day, oldSlot), out var previous);
                var (currentDay, currentSlot) = (day, slot);
                var pick = staff.Where(id => CanWork(currentDay, currentSlot, id))
                    .OrderBy(id => shifts[id]).ThenBy(id => id == previous ? 0 : 1).ThenBy(id => id)
                    .Select(id => (int?)id).FirstOrDefault();
                if (pick is not int chosen) continue;
                result[(day, slot)] = chosen;
                shifts[chosen]++;
            }
        return result;
    }

    public static async Task ConvertAsync(PmsDbContext db)
    {
        var lotIds = await db.DutyPatterns.AsNoTracking().Select(p => p.ParkingLotId).Distinct().ToListAsync();
        foreach (var lotId in lotIds)
        {
            await using var tx = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync() : null;
            if (await ConvertLotAsync(db, lotId) && tx != null) await tx.CommitAsync();
        }
    }

    private static async Task<bool> ConvertLotAsync(PmsDbContext db, int lotId)
    {
        var cutover = DutySlots.ThreeShiftsFrom;
        var patterns = await db.DutyPatterns.Where(p => p.ParkingLotId == lotId).OrderBy(p => p.EffectiveFrom).ToListAsync();
        var ids = patterns.Select(p => p.Id).ToList();
        var cells = await db.DutyPatternCells.Where(c => ids.Contains(c.DutyPatternId)).ToListAsync();
        var inForce = patterns.LastOrDefault(p => p.EffectiveFrom < cutover);
        var missing = inForce != null && patterns.All(p => p.EffectiveFrom != cutover);
        var stale = patterns.Where(p => p.EffectiveFrom >= cutover && cells.Any(c => c.DutyPatternId == p.Id && c.Slot == OldEveningSlot)).ToList();
        if (!missing && stale.Count == 0) return false;

        var staff = await db.Employees.AsNoTracking()
            .Where(e => e.ParkingLotId == lotId && e.Position != "Manager" && e.Status == "Active" && e.EmploymentType == EmploymentTypes.FullTime)
            .OrderBy(e => e.EmployeeCode).Select(e => e.Id).ToListAsync();

        // Whoever works the last old shift must not go straight into the first new one
        var blocked = new HashSet<(int Day, int Slot, int EmployeeId)>();
        var lastOldDate = cutover.AddDays(-1);
        var lastChange = await db.DutyOverrides.AsNoTracking()
            .FirstOrDefaultAsync(o => o.ParkingLotId == lotId && o.WorkDate == lastOldDate && o.Slot == OldEveningSlot);
        var lastEmployee = lastChange != null ? lastChange.EmployeeId
            : inForce == null ? null
            : cells.FirstOrDefault(c => c.DutyPatternId == inForce.Id && c.DayOfWeek == IsoDay(lastOldDate) && c.Slot == OldEveningSlot)?.EmployeeId;
        if (lastEmployee is int employee) blocked.Add((IsoDay(cutover), 0, employee));

        Dictionary<(int Day, int Slot), int> CellsOf(DutyPattern pattern) =>
            cells.Where(c => c.DutyPatternId == pattern.Id).ToDictionary(c => (c.DayOfWeek, c.Slot), c => c.EmployeeId);

        var rebuilt = new List<(DutyPattern Pattern, Dictionary<(int Day, int Slot), int> Cells)>();
        if (missing)
        {
            var created = new DutyPattern { ParkingLotId = lotId, EffectiveFrom = cutover, CreatedAt = DateTime.UtcNow };
            db.DutyPatterns.Add(created);
            await db.SaveChangesAsync();
            rebuilt.Add((created, BuildPattern(CellsOf(inForce), staff, blocked)));
        }
        foreach (var pattern in stale)
        {
            var old = CellsOf(pattern);
            db.DutyPatternCells.RemoveRange(cells.Where(c => c.DutyPatternId == pattern.Id));
            rebuilt.Add((pattern, BuildPattern(old, staff, pattern.EffectiveFrom == cutover ? blocked : null)));
        }
        await db.SaveChangesAsync();
        foreach (var (pattern, map) in rebuilt)
            db.DutyPatternCells.AddRange(map.Select(c => new DutyPatternCell
            {
                DutyPatternId = pattern.Id, DayOfWeek = c.Key.Day, Slot = c.Key.Slot, EmployeeId = c.Value,
            }));
        await db.SaveChangesAsync();

        await ConvertOverridesAsync(db, lotId, cutover);
        return true;
    }

    /// <summary>
    /// One-day changes after the switch point at the old shifts, so they are redone: approved leave keeps the person off
    /// their new shift (left empty for the Manager), and a manual change moves to the matching new shift when it still fits.
    /// </summary>
    private static async Task ConvertOverridesAsync(PmsDbContext db, int lotId, DateOnly cutover)
    {
        var oldChanges = await db.DutyOverrides.Where(o => o.ParkingLotId == lotId && o.WorkDate >= cutover).ToListAsync();
        var manual = oldChanges.Where(o => o.LeaveRequestId == null && o.Slot != 2)
            .Select(o => (o.WorkDate, Slot: o.Slot == OldEveningSlot ? LastSlot : o.Slot, o.EmployeeId, o.Reason, o.CreatedByUserId, o.CreatedAt)).ToList();
        db.DutyOverrides.RemoveRange(oldChanges);
        await db.SaveChangesAsync();

        var patterns = await db.DutyPatterns.AsNoTracking().Where(p => p.ParkingLotId == lotId && p.EffectiveFrom >= cutover)
            .OrderBy(p => p.EffectiveFrom).ToListAsync();
        var ids = patterns.Select(p => p.Id).ToList();
        var cells = await db.DutyPatternCells.AsNoTracking().Where(c => ids.Contains(c.DutyPatternId)).ToListAsync();
        int? PatternAt(DateOnly date, int slot)
        {
            var pattern = patterns.LastOrDefault(p => p.EffectiveFrom <= date);
            return pattern == null ? null : cells.FirstOrDefault(c => c.DutyPatternId == pattern.Id && c.DayOfWeek == IsoDay(date) && c.Slot == slot)?.EmployeeId;
        }

        var added = new Dictionary<(DateOnly, int), DutyOverride>();
        int? At(DateOnly date, int slot) => added.TryGetValue((date, slot), out var o) ? o.EmployeeId : PatternAt(date, slot);

        var leaves = await db.DutyLeaveRequests.AsNoTracking()
            .Where(r => r.ParkingLotId == lotId && r.Status == "Approved" && r.ToDate >= cutover).ToListAsync();
        foreach (var leave in leaves)
            for (var date = leave.FromDate < cutover ? cutover : leave.FromDate; date <= leave.ToDate; date = date.AddDays(1))
                for (var slot = 0; slot <= LastSlot; slot++)
                    if (PatternAt(date, slot) == leave.EmployeeId)
                        added[(date, slot)] = new DutyOverride
                        {
                            ParkingLotId = lotId, WorkDate = date, Slot = slot, EmployeeId = null, LeaveRequestId = leave.Id,
                            Reason = "Leave", CreatedByUserId = leave.DecidedByUserId, CreatedAt = DateTime.UtcNow,
                        };

        foreach (var change in manual)
        {
            if (added.ContainsKey((change.WorkDate, change.Slot))) continue;
            if (change.EmployeeId is int id)
            {
                var sameDay = Enumerable.Range(0, LastSlot + 1).Any(s => s != change.Slot && At(change.WorkDate, s) == id);
                var before = change.Slot == 0 && change.WorkDate > cutover && At(change.WorkDate.AddDays(-1), LastSlot) == id;
                var after = change.Slot == LastSlot && At(change.WorkDate.AddDays(1), 0) == id;
                if (sameDay || before || after) continue;
            }
            added[(change.WorkDate, change.Slot)] = new DutyOverride
            {
                ParkingLotId = lotId, WorkDate = change.WorkDate, Slot = change.Slot, EmployeeId = change.EmployeeId,
                Reason = change.Reason, CreatedByUserId = change.CreatedByUserId, CreatedAt = change.CreatedAt,
            };
        }
        db.DutyOverrides.AddRange(added.Values);
        await db.SaveChangesAsync();
    }

    private static int IsoDay(DateOnly date) => ((int)date.DayOfWeek + 6) % 7 + 1;
}
