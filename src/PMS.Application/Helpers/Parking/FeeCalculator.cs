namespace PMS.Application.Helpers.Parking;

/// <summary>
/// A pricing rule reduced to what the fee needs. Built from a PricingRule row or from a
/// configured default tariff.
/// </summary>
public sealed record Tariff
{
    /// <summary>"Block" (default; "Hourly" is the same with 60-minute blocks), "PerEntry" or "DayNight".</summary>
    public string ChargeModel { get; init; } = "Block";

    /// <summary>Free when the whole stay is at most this long; longer stays pay from the first minute.</summary>
    public int GraceMinutes { get; init; }

    /// <summary>Charged once per session ("PerEntry": once per calendar day).</summary>
    public decimal EntryFee { get; init; }

    /// <summary>Optional first block with its own length and price (first calendar day only).</summary>
    public int? FirstBlockMinutes { get; init; }

    public decimal? FirstBlockPrice { get; init; }

    public int BlockMinutes { get; init; } = 60;

    public decimal BlockPrice { get; init; }

    /// <summary>Cap per calendar day ("trần/ngày tính theo ngày lịch").</summary>
    public decimal? MaxDailyFee { get; init; }

    /// <summary>"DayNight": blocks starting in [DayStart, NightStart) cost DayPrice, the others NightPrice.</summary>
    public TimeOnly? DayStart { get; init; }

    public TimeOnly? NightStart { get; init; }

    public decimal? DayPrice { get; init; }

    public decimal? NightPrice { get; init; }

    public decimal LostTicketFee { get; init; }

    /// <summary>The PricingRule row and version this came from; null for a configured default.</summary>
    public int? RuleId { get; init; }

    public int? Version { get; init; }
}

/// <summary>One calendar day of a stay.</summary>
public sealed record FeeDay(DateOnly Date, int Minutes, int Blocks, decimal Amount, bool Capped);

/// <summary>The fee of a stay and how it was reached (shows the blocks).</summary>
public sealed record FeeBreakdown(int DurationMinutes, decimal Total, bool WithinGrace, IReadOnlyList<FeeDay> Days);

/// <summary>What is left to pay, or to give back, when the vehicle leaves.</summary>
public sealed record Settlement(
    decimal Fee,
    decimal LostTicketFee,
    decimal ExitWindowLateFee,
    decimal DepositApplied,
    decimal AlreadyPaid,
    decimal AmountDue,
    decimal DepositRefund,
    decimal PenaltyFee = 0);

/// <summary>From <paramref name="From"/> (UTC) on, one simulated pricing block lasts <paramref name="BlockSeconds"/>.</summary>
public sealed record SimulatedRate(DateTime From, int BlockSeconds);

/// <summary>
/// Parking fee rules: hourly blocks, the Exit Window and daily caps. Pure functions: every example of the
/// fee table in the requirements is a unit test.
/// </summary>
public static class FeeCalculator
{
    /// <summary>Fees are rounded up to a multiple of 1,000 VND.</summary>
    public const decimal RoundingStep = 1_000m;

    /// <summary>
    /// The fee for a stay from <paramref name="entryUtc"/> to <paramref name="exitUtc"/>. Days are split at
    /// local midnight in <paramref name="timeZone"/>; blocks are counted per day and rounded up; each day is
    /// capped by <see cref="Tariff.MaxDailyFee"/>.
    /// There is no free period. The first block (the first hour by default)
    /// is owed from the moment the vehicle enters, so a stay is never charged 0; <see cref="Tariff.GraceMinutes"/>
    /// is no longer used here.
    /// </summary>
    public static FeeBreakdown Calculate(Tariff tariff, DateTime entryUtc, DateTime exitUtc, TimeZoneInfo timeZone)
    {
        ArgumentNullException.ThrowIfNull(tariff);
        timeZone ??= TimeZoneInfo.Utc;

        var duration = exitUtc <= entryUtc ? 0 : (int)Math.Ceiling((exitUtc - entryUtc).TotalSeconds / 60d);

        var entryLocal = TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(entryUtc, DateTimeKind.Utc), timeZone);
        var exitLocal = TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(exitUtc, DateTimeKind.Utc), timeZone);
        // A vehicle that leaves the minute it entered still owes the first block
        if (exitLocal <= entryLocal)
            exitLocal = entryLocal.AddMinutes(1);

        var days = new List<FeeDay>();
        var dayStart = entryLocal;
        var first = true;
        while (dayStart < exitLocal)
        {
            var nextMidnight = dayStart.Date.AddDays(1);
            var dayEnd = exitLocal < nextMidnight ? exitLocal : nextMidnight;
            var minutes = (int)Math.Ceiling((dayEnd - dayStart).TotalSeconds / 60d);

            var (blocks, amount) = PriceDay(tariff, dayStart, minutes, first);
            var capped = tariff.MaxDailyFee is { } cap && amount > cap;
            if (capped) amount = tariff.MaxDailyFee!.Value;

            days.Add(new FeeDay(DateOnly.FromDateTime(dayStart), minutes, blocks, amount, capped));
            dayStart = dayEnd;
            first = false;
        }

        var total = days.Sum(d => d.Amount);
        if (!string.Equals(tariff.ChargeModel, "PerEntry", StringComparison.OrdinalIgnoreCase))
            total += tariff.EntryFee;

        return new FeeBreakdown(duration, RoundUp(total), false, days);
    }

    /// <summary>A stay that began with the simulation already on: every block lasts <paramref name="blockSeconds"/>.</summary>
    public static FeeBreakdown CalculateSimulated(Tariff tariff, DateTime entryUtc, DateTime exitUtc, TimeZoneInfo timeZone, int blockSeconds) =>
        CalculateSimulated(tariff, entryUtc, exitUtc, timeZone, [new SimulatedRate(DateTime.MinValue, blockSeconds)]);

    /// <summary>
    /// Parking simulation (Admin demo mode): from the moment it was turned on, every block of the tariff lasts the
    /// seconds of <paramref name="rates"/> (oldest first), the block prices stay the same and there is no daily cap.
    /// Time parked before that moment keeps its normal price, and each full simulated block then adds one block price.
    /// A stay that began during the simulation owes its first block from entry, as in <see cref="Calculate"/>.
    /// "DayNight" prices each block by the local time it starts at; "PerEntry" adds nothing per block.
    /// </summary>
    public static FeeBreakdown CalculateSimulated(Tariff tariff, DateTime entryUtc, DateTime exitUtc, TimeZoneInfo timeZone, IReadOnlyList<SimulatedRate> rates)
    {
        ArgumentNullException.ThrowIfNull(tariff);
        ArgumentNullException.ThrowIfNull(rates);
        if (rates.Count == 0)
            throw new ArgumentException("A simulation needs at least one rate.", nameof(rates));
        timeZone ??= TimeZoneInfo.Utc;

        var enteredBefore = entryUtc < rates[0].From;
        if (enteredBefore && exitUtc <= rates[0].From)
            return Calculate(tariff, entryUtc, exitUtc, timeZone);

        var simulatedFrom = enteredBefore ? rates[0].From : entryUtc;
        var seconds = exitUtc <= entryUtc ? 0 : (exitUtc - entryUtc).TotalSeconds;
        var duration = (int)Math.Ceiling(seconds / 60d);
        var before = enteredBefore ? Calculate(tariff, entryUtc, simulatedFrom, timeZone) : null;
        var isPerEntry = string.Equals(tariff.ChargeModel, "PerEntry", StringComparison.OrdinalIgnoreCase);
        if (before != null && isPerEntry)
            return before with { DurationMinutes = duration };

        int blocks;
        decimal amount;
        if (isPerEntry)
        {
            (blocks, amount) = (1, tariff.EntryFee);
        }
        else
        {
            var elapsedBlocks = SimulatedBlocks(rates, simulatedFrom, exitUtc);
            blocks = enteredBefore ? (int)Math.Floor(elapsedBlocks) : Math.Max(1, (int)Math.Ceiling(elapsedBlocks));
            amount = enteredBefore ? 0 : tariff.EntryFee;
            var cursor = simulatedFrom;
            var rate = 0;
            for (var i = 0; i < blocks; i++)
            {
                while (rate + 1 < rates.Count && rates[rate + 1].From <= cursor)
                    rate++;
                amount += i == 0 && !enteredBefore && tariff.FirstBlockMinutes is > 0 && tariff.FirstBlockPrice is { } firstPrice
                    ? firstPrice
                    : BlockPrice(tariff, TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(cursor, DateTimeKind.Utc), timeZone));
                cursor = cursor.AddSeconds(Math.Max(1, rates[rate].BlockSeconds));
            }
        }

        var simulatedLocal = TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(simulatedFrom, DateTimeKind.Utc), timeZone);
        var simulatedMinutes = exitUtc <= simulatedFrom ? 0 : (int)Math.Ceiling((exitUtc - simulatedFrom).TotalSeconds / 60d);
        var simulatedDay = new FeeDay(DateOnly.FromDateTime(simulatedLocal), simulatedMinutes, blocks, amount, false);
        if (before == null)
            return new FeeBreakdown(duration, RoundUp(amount), false, [simulatedDay]);

        var days = before.Days.ToList();
        if (days[^1].Date == simulatedDay.Date)
            days[^1] = days[^1] with
            {
                Minutes = days[^1].Minutes + simulatedDay.Minutes,
                Blocks = days[^1].Blocks + simulatedDay.Blocks,
                Amount = days[^1].Amount + simulatedDay.Amount
            };
        else
            days.Add(simulatedDay);
        return new FeeBreakdown(duration, RoundUp(before.Total + amount), false, days);
    }

    /// <summary>
    /// What the "first hour free" of a moved booking is worth: the first normal hour of a stay that began before the
    /// simulation, or the first simulated block of one that began during it.
    /// </summary>
    public static FeeBreakdown CalculateSimulatedFirstBlock(Tariff tariff, DateTime entryUtc, DateTime exitUtc, TimeZoneInfo timeZone, IReadOnlyList<SimulatedRate> rates)
    {
        if (entryUtc < rates[0].From)
        {
            var end = entryUtc.AddHours(1);
            if (rates[0].From < end) end = rates[0].From;
            return Calculate(tariff, entryUtc, exitUtc < end ? exitUtc : end, timeZone);
        }

        var blockSeconds = rates.Last(r => r.From <= entryUtc).BlockSeconds;
        var firstBlockEnd = entryUtc.AddSeconds(Math.Max(1, blockSeconds));
        return CalculateSimulated(tariff, entryUtc, exitUtc < firstBlockEnd ? exitUtc : firstBlockEnd, timeZone, rates);
    }

    /// <summary>How many blocks fit between the two times, each part at the block length in force then.</summary>
    private static double SimulatedBlocks(IReadOnlyList<SimulatedRate> rates, DateTime fromUtc, DateTime toUtc)
    {
        double blocks = 0;
        for (var i = 0; i < rates.Count; i++)
        {
            var from = rates[i].From > fromUtc ? rates[i].From : fromUtc;
            var to = i + 1 < rates.Count && rates[i + 1].From < toUtc ? rates[i + 1].From : toUtc;
            if (to > from)
                blocks += (to - from).TotalSeconds / Math.Max(1, rates[i].BlockSeconds);
        }
        // Parts of a block added together must not turn an exact 3 into 3.0000001
        return Math.Round(blocks, 6);
    }

    /// <summary>
    /// Settles a stay at the exit: the fee (plus a lost-ticket fine and the late charge when the Exit
    /// Window was missed) minus the deposit and what was paid already. A deposit larger than the fee leaves
    /// a residual that is refunded; money paid earlier is never refunded here.
    /// </summary>
    /// <param name="penaltyFee">Owed by a vehicle towed out of a booked bay (team rule of 2026-11-15).</param>
    public static Settlement Settle(decimal fee, decimal deposit, decimal alreadyPaid, bool exitWindowMissed, decimal exitWindowLateFee, decimal lostTicketFee = 0, decimal penaltyFee = 0)
    {
        var late = exitWindowMissed ? exitWindowLateFee : 0;
        var gross = fee + lostTicketFee + late + penaltyFee;
        var credit = deposit + alreadyPaid;
        var due = Math.Max(0, gross - credit);

        // Only the deposit part of an overpayment is a residual (BR-03)
        var depositUsed = Math.Min(deposit, Math.Max(0, gross - alreadyPaid));
        var depositRefund = deposit - depositUsed;

        return new Settlement(fee, lostTicketFee, late, depositUsed, alreadyPaid, RoundUp(due), depositRefund, penaltyFee);
    }

    public static decimal RoundUp(decimal amount) =>
        amount <= 0 ? 0 : Math.Ceiling(amount / RoundingStep) * RoundingStep;

    private static (int Blocks, decimal Amount) PriceDay(Tariff tariff, DateTime dayStartLocal, int minutes, bool firstDay)
    {
        if (string.Equals(tariff.ChargeModel, "PerEntry", StringComparison.OrdinalIgnoreCase))
            return (1, tariff.EntryFee);

        var blockMinutes = tariff.BlockMinutes > 0 ? tariff.BlockMinutes : 60;
        var blocks = 0;
        decimal amount = 0;
        var remaining = minutes;
        var cursor = dayStartLocal;

        if (firstDay && tariff.FirstBlockMinutes is > 0 && tariff.FirstBlockPrice is { } firstPrice)
        {
            blocks++;
            amount += firstPrice;
            remaining -= tariff.FirstBlockMinutes.Value;
            cursor = cursor.AddMinutes(tariff.FirstBlockMinutes.Value);
        }

        while (remaining > 0)
        {
            blocks++;
            amount += BlockPrice(tariff, cursor);
            remaining -= blockMinutes;
            cursor = cursor.AddMinutes(blockMinutes);
        }

        return (blocks, amount);
    }

    private static decimal BlockPrice(Tariff tariff, DateTime blockStartLocal)
    {
        if (!string.Equals(tariff.ChargeModel, "DayNight", StringComparison.OrdinalIgnoreCase)
            || tariff.DayStart is not { } dayStart || tariff.NightStart is not { } nightStart)
            return tariff.BlockPrice;

        var time = TimeOnly.FromDateTime(blockStartLocal);
        var isDay = dayStart <= nightStart
            ? time >= dayStart && time < nightStart
            : time >= dayStart || time < nightStart;
        return (isDay ? tariff.DayPrice : tariff.NightPrice) ?? tariff.BlockPrice;
    }
}
