namespace PMS.Application.Models.Operations;

/// <summary>
/// Configurable business rules of reservations, gates and pricing, read
/// from the "Parking" configuration section. The defaults are the documented business defaults.
/// </summary>
public class ParkingOptions
{
    public const string Section = "Parking";

    public ReservationRules Reservations { get; set; } = new();

    public GateRules Gate { get; set; } = new();

    public WalletRules Wallet { get; set; } = new();

    /// <summary>
    /// Tariffs used when a lot has no active PricingRule for the vehicle type. When empty the default fee
    /// example is used for cars plus small flat-ish tariffs for two-wheelers (see <see cref="DefaultTariffs"/>).
    /// </summary>
    public DefaultTariff[] Tariffs { get; set; } = [];

    /// <summary>
    /// Master key for signed reservation QR codes, entry tickets and Exit Passes. Each lot signs
    /// with a key derived from it. When unset a random key is used, so tokens stop working after a restart.
    /// </summary>
    public string TicketSigningKey { get; set; }

    /// <summary>Calendar days for daily caps and VNPay dates; the lot's own time zone wins when set.</summary>
    public string TimeZoneId { get; set; } = "SE Asia Standard Time";

    /// <summary>Admin demo mode (seconds instead of minutes and hours); replaced as a whole when the Admin saves it.</summary>
    public ParkingSimulationSettings Simulation { get; set; } = new();

    /// <summary>True while the parking simulation is on.</summary>
    public bool IsSimulating => Simulation is { Enabled: true };

    /// <summary>How long a booking holds the bay after its arrival time.</summary>
    public TimeSpan HoldTime(bool withDeposit) => Simulation is { Enabled: true } s
        ? TimeSpan.FromSeconds(withDeposit ? s.DepositHoldSeconds : s.HoldSeconds)
        : TimeSpan.FromMinutes(Reservations.HoldMinutesFor(withDeposit));

    /// <summary>Time to pay the deposit after booking.</summary>
    public TimeSpan DepositPaymentTime => Pick(s => s.DepositPaymentSeconds, Reservations.DepositMinutes);

    /// <summary>Check-in opens this long before the arrival time.</summary>
    public TimeSpan EarlyArrivalTime => Pick(s => s.EarlyArrivalSeconds, Reservations.EarlyArrivalMinutes);

    /// <summary>Gap between two bookings of one bay (always in real minutes).</summary>
    public TimeSpan TurnoverTime => TimeSpan.FromMinutes(Math.Max(0, Reservations.TurnoverMinutes));

    /// <summary>A vehicle still parked this long after its booking's departure is towed (always in real minutes, like the turnover).</summary>
    public TimeSpan OverstayTowTime => TimeSpan.FromMinutes(Math.Max(0, Reservations.OverstayTowMinutes));

    /// <summary>A vehicle still parked this long after its booking's departure is towed by the system, never before the Staff could act.</summary>
    public TimeSpan OverstayAutoTowTime => TimeSpan.FromMinutes(Math.Max(Math.Max(0, Reservations.OverstayTowMinutes), Reservations.OverstayAutoTowMinutes));

    /// <summary>Full refund and changes allowed until this long before arrival.</summary>
    public TimeSpan CancelRefundTime => Pick(s => s.CancelRefundSeconds, Reservations.CancelRefundMinutes);

    /// <summary>Time to leave after prepaying.</summary>
    public TimeSpan ExitWindowTime => Pick(s => s.ExitWindowSeconds, Gate.ExitWindowMinutes);

    private TimeSpan Pick(Func<ParkingSimulationSettings, int> seconds, int minutes) =>
        Simulation is { Enabled: true } s ? TimeSpan.FromSeconds(seconds(s)) : TimeSpan.FromMinutes(minutes);

    /// <summary>The tariffs in force: the configured ones, or the built-in defaults.</summary>
    public IReadOnlyList<DefaultTariff> EffectiveTariffs => Tariffs is { Length: > 0 } ? Tariffs : DefaultTariffs;

    /// <summary>Default car tariff: 20,000 VND per hour from entry (no free period), 150,000 VND per calendar day.</summary>
    public static readonly DefaultTariff[] DefaultTariffs =
    [
        new() { VehicleTypeCode = "CAR_4", GraceMinutes = 0, BlockMinutes = 60, BlockPrice = 20_000, MaxDailyFee = 150_000, LostTicketFee = 100_000 },
        new() { VehicleTypeCode = "CAR_7", GraceMinutes = 0, BlockMinutes = 60, BlockPrice = 20_000, MaxDailyFee = 150_000, LostTicketFee = 100_000 },
        new() { VehicleTypeCode = "MOTORBIKE", GraceMinutes = 0, BlockMinutes = 240, BlockPrice = 5_000, MaxDailyFee = 20_000, LostTicketFee = 50_000 }
    ];
}

/// <summary>Reservation policy: booking window, deposits, holds, cancellation and limits.</summary>
public class ReservationRules
{
    /// <summary>The arrival can be picked up to this many days ahead, never in the past.</summary>
    public int MaxLeadDays { get; set; } = 30;

    /// <summary>The bay turns Reserved (and leaves the free count) this many minutes before arrival; earlier it stays free.</summary>
    public int HoldAheadMinutes { get; set; } = 120;

    /// <summary>Shortest window of a Scheduled booking.</summary>
    public int MinStayMinutes { get; set; } = 30;

    /// <summary>Longest window of a Scheduled booking.</summary>
    public int MaxStayHours { get; set; } = 24;

    /// <summary>The deposit must be paid within this many minutes of picking the slot.</summary>
    public int DepositMinutes { get; set; } = 10;

    /// <summary>
    /// Team rule (2026-11-09): the gap a bay keeps between one scheduled booking's departure and the next booking's
    /// arrival, so a booking of 1:00 to 3:00 lets the next one start at 3:30.
    /// </summary>
    public int TurnoverMinutes { get; set; } = 30;

    /// <summary>Check-in opens this many minutes before the arrival time.</summary>
    public int EarlyArrivalMinutes { get; set; } = 15;

    /// <summary>
    /// A booking made without a deposit holds the slot this many minutes after the arrival time
    /// (then No-show).
    /// </summary>
    public int HoldMinutes { get; set; } = 15;

    /// <summary>
    /// A booking with a paid deposit holds the slot longer, this many minutes
    /// after the arrival time.
    /// </summary>
    public int DepositHoldMinutes { get; set; } = 30;

    /// <summary>How long the slot is held after arrival for a booking with or without a deposit.</summary>
    public int HoldMinutesFor(bool withDeposit) => withDeposit ? DepositHoldMinutes : HoldMinutes;

    /// <summary>Cancelling at least this many minutes before arrival refunds 100 %; later refunds nothing. Also the change deadline.</summary>
    public int CancelRefundMinutes { get; set; } = 30;

    /// <summary>Active reservations per account.</summary>
    public int MaxActivePerAccount { get; set; } = 2;

    /// <summary>Active reservations per vehicle.</summary>
    public int MaxActivePerVehicle { get; set; } = 1;

    /// <summary>Remind this many minutes before the arrival time.</summary>
    public int ReminderBeforeMinutes { get; set; } = 15;

    /// <summary>Remind this many minutes before the hold ends.</summary>
    public int HoldEndReminderMinutes { get; set; } = 5;

    /// <summary>A parked vehicle on a scheduled booking is reminded this many minutes before its planned departure.</summary>
    public int DepartureReminderMinutes { get; set; } = 15;

    /// <summary>
    /// This long after the planned departure, a vehicle still parked on its scheduled booking is overdue: the customer
    /// and the lot's Staff are told. There is no extra fee; the fee keeps running by the price list.
    /// </summary>
    public int OverstayGraceMinutes { get; set; } = 5;

    /// <summary>
    /// Team rule (2026-11-17): this long after the planned departure, a vehicle still parked on its scheduled booking
    /// opens a case for the lot's Staff when another booking is waiting for the bay, so they can tow it to a penalty bay.
    /// Keep it at most TurnoverMinutes minus EarlyArrivalMinutes (30 - 15), so the bay is empty before the next booking
    /// may check in.
    /// </summary>
    public int OverstayTowMinutes { get; set; } = 15;

    /// <summary>
    /// Team rule (2026-11-23): this long after the planned departure, the system itself tows a vehicle still parked on
    /// its scheduled booking to a penalty bay, with or without a next booking. It owes the penalty at check-out.
    /// </summary>
    public int OverstayAutoTowMinutes { get; set; } = 30;

    /// <summary>Fixed deposit per vehicle type code; types not listed use <see cref="DefaultDeposit"/>.</summary>
    public Dictionary<string, decimal> DepositByVehicleType { get; set; } = new();

    public decimal DefaultDeposit { get; set; } = 30_000;

    /// <summary>Only these vehicle types may book. Cars book ahead; motorbikes only claim a bay on arrival.</summary>
    public string[] ReservableVehicleTypeCodes { get; set; } = ["CAR_4", "CAR_7", "MOTORBIKE"];

    /// <summary>
    /// Team addition: these types never book ahead. Tapping a free bay claims it now, with no deposit and
    /// no time to pick; Staff then checks the vehicle in at the gate.
    /// </summary>
    public string[] InstantVehicleTypeCodes { get; set; } = ["MOTORBIKE"];

    public bool IsInstant(string vehicleTypeCode) =>
        InstantVehicleTypeCodes.Contains(vehicleTypeCode, StringComparer.OrdinalIgnoreCase);
}

/// <summary>XXIV Wallet limits for customers.</summary>
public class WalletRules
{
    /// <summary>Smallest online top-up accepted.</summary>
    public decimal MinTopUp { get; set; } = 10_000;

    /// <summary>
    /// Most a customer can top up online in one calendar day (Vietnam time). Paid and still-open
    /// top-ups of the day both count, so parallel payment links cannot go over it.
    /// </summary>
    public decimal DailyTopUpLimit { get; set; } = 10_000_000;
}

/// <summary>Gate rules: Exit Window, payment wait, overstay alerts and the turn-around timeout.</summary>
public class GateRules
{
    /// <summary>Below this ANPR confidence (0..1) the Staff confirms the plate first.</summary>
    public decimal AnprConfidenceThreshold { get; set; } = 0.85m;

    /// <summary>No sensor signal this long after the barrier opened: the vehicle turned around and the session is cancelled.</summary>
    public int EntryConfirmTimeoutMinutes { get; set; } = 2;

    /// <summary>Minutes to leave after prepaying.</summary>
    public int ExitWindowMinutes { get; set; } = 15;

    /// <summary>Charge added when the vehicle leaves after its Exit Window.</summary>
    public decimal ExitWindowLateFee { get; set; } = 10_000;

    /// <summary>Seconds to wait for a dynamic QR callback before the Staff may switch method.</summary>
    public int PendingPaymentCallbackSeconds { get; set; } = 60;

    /// <summary>A gateway payment link is valid this long.</summary>
    public int PaymentLinkMinutes { get; set; } = 15;

    /// <summary>Overdue after this many hours parked.</summary>
    public int OverdueHours { get; set; } = 24;

    /// <summary>Abandoned after this many days parked.</summary>
    public int AbandonedDays { get; set; } = 7;
}

/// <summary>A fallback tariff for one vehicle type (block pricing).</summary>
public class DefaultTariff
{
    public string VehicleTypeCode { get; set; }

    public int GraceMinutes { get; set; }

    public int BlockMinutes { get; set; } = 60;

    public decimal BlockPrice { get; set; }

    public decimal? MaxDailyFee { get; set; }

    public decimal LostTicketFee { get; set; }
}
