using CarRental.Api.Modules.Fleet.Domain;
using CarRental.Api.Modules.Reservations.Domain;
using CarRental.Api.SharedKernel.Time;

namespace CarRental.Api.Infrastructure.Persistence.Seeding;

/// <summary>
/// The demo time line: "now" plus the business day it falls in. Every slot of the scenarios is derived from it, so the
/// data looks the same whenever the application starts.
/// </summary>
internal sealed class DemoClock
{
    private static readonly TimeSpan NoonOffset = TimeSpan.FromHours(12);

    private readonly BusinessCalendar _calendar;

    public DemoClock(DateTimeOffset now, BusinessCalendar calendar)
    {
        ArgumentNullException.ThrowIfNull(calendar);

        _calendar = calendar;
        Now = now.ToUniversalTime();
        (TodayStart, TodayEnd) = calendar.GetDay(Now);
    }

    public DateTimeOffset Now { get; }

    /// <summary>Start of the current business day.</summary>
    public DateTimeOffset TodayStart { get; }

    /// <summary>Start of the next business day (exclusive end of today).</summary>
    public DateTimeOffset TodayEnd { get; }

    /// <summary>
    /// Start of the business day <paramref name="offset"/> days from today. Goes through local noon, so a 23 or 25
    /// hour day around a time change cannot shift the result into a neighbouring day.
    /// </summary>
    public DateTimeOffset Day(int offset) =>
        offset == 0
            ? TodayStart
            : _calendar.GetDay(TodayStart + NoonOffset + TimeSpan.FromDays(offset)).From;

    /// <summary>
    /// A time of day (at most 22:xx) on another day. Always before now for a negative offset and after it for a
    /// positive one; for today use <see cref="LaterToday"/>.
    /// </summary>
    public DateTimeOffset At(int dayOffset, int hour, int minute = 0)
    {
        if (dayOffset == 0)
        {
            throw new ArgumentOutOfRangeException(nameof(dayOffset), "Use LaterToday for slots in the current day.");
        }

        return Day(dayOffset) + new TimeSpan(hour, minute, 0);
    }

    /// <summary>
    /// A moment in today's business day that is still ahead of now: the preferred time when it is at least 15 minutes
    /// away, otherwise halfway between now and the end of the day. Never in the past and never in tomorrow, at any
    /// time of day.
    /// </summary>
    public DateTimeOffset LaterToday(int hour, int minute = 0)
    {
        var preferred = TodayStart + new TimeSpan(hour, minute, 0);
        if (preferred >= Now + TimeSpan.FromMinutes(15) && preferred < TodayEnd - TimeSpan.FromMinutes(5))
        {
            return preferred;
        }

        return Now + ((TodayEnd - Now) / 2);
    }
}

/// <summary>One thing that happens to a demo reservation after it is created.</summary>
internal abstract record DemoStep(DateTimeOffset At);

internal sealed record DemoPayStep(DateTimeOffset At, decimal? Amount) : DemoStep(At);

internal sealed record DemoIssueStep(DateTimeOffset At, string Staff, int Energy, string? Note) : DemoStep(At);

internal sealed record DemoLateStep(DateTimeOffset At, string Staff) : DemoStep(At);

internal sealed record DemoExtendStep(
    DateTimeOffset At,
    string Staff,
    DateTimeOffset NewEndAt,
    decimal? Penalty,
    string? PenaltyReason) : DemoStep(At);

internal sealed record DemoReplaceStep(DateTimeOffset At, string Staff, string NewCar) : DemoStep(At);

internal sealed record DemoReturnStep(DateTimeOffset At, string Staff, int Km, int Energy, string? Note) : DemoStep(At);

internal sealed record DemoCancelStep(DateTimeOffset At, string Actor) : DemoStep(At);

internal sealed record DemoNoShowStep(DateTimeOffset At, string Staff) : DemoStep(At);

/// <summary>
/// A demo reservation: who rents which car for which term, when it was booked and everything that happened to it,
/// in order. Accounts are e-mail addresses from <see cref="DemoAccounts"/>, cars are registration numbers.
/// </summary>
/// <param name="Key">Short label of the scenario (used in errors and by tests).</param>
/// <param name="DailyRate">Frozen daily rate; <see langword="null"/> takes the price list at booking.</param>
internal sealed record DemoReservation(
    string Key,
    string Customer,
    string Car,
    DateTimeOffset StartAt,
    DateTimeOffset EndAt,
    DateTimeOffset CreatedAt,
    decimal? DailyRate,
    IReadOnlyList<DemoStep> Steps,
    string? Notes)
{
    /// <summary>The car after any replacement.</summary>
    public string FinalCar => Steps.OfType<DemoReplaceStep>().LastOrDefault()?.NewCar ?? Car;

    public DateTimeOffset LastEventAt => Steps.Count == 0 ? CreatedAt : Steps[^1].At;

    public DateTimeOffset? IssuedAt => Steps.OfType<DemoIssueStep>().SingleOrDefault()?.At;

    public DemoReturnStep? Return => Steps.OfType<DemoReturnStep>().SingleOrDefault();

    /// <summary>The status the reservation ends in when every step is applied.</summary>
    public ReservationStatus ExpectedStatus
    {
        get
        {
            var status = ReservationStatus.PendingPayment;
            foreach (var step in Steps)
            {
                status = step switch
                {
                    DemoPayStep when status == ReservationStatus.PendingPayment => ReservationStatus.Confirmed,
                    DemoIssueStep or DemoExtendStep => ReservationStatus.CarIssued,
                    DemoLateStep => ReservationStatus.LateReturn,
                    DemoReturnStep => ReservationStatus.Completed,
                    DemoCancelStep => ReservationStatus.Cancelled,
                    DemoNoShowStep => ReservationStatus.NoShow,
                    _ => status,
                };
            }

            return status;
        }
    }
}

/// <summary>A stored car status the demo sets after the reservations exist.</summary>
/// <param name="After">How long after the car's last reservation event the change happened.</param>
internal sealed record DemoCarStatus(string Car, CarStatus Status, string? Reason, string Staff, TimeSpan After);

/// <summary>Fluent helper that keeps the scenario definitions short.</summary>
internal sealed class DemoReservationBuilder
{
    private readonly string _key;
    private readonly string _customer;
    private readonly string _car;
    private readonly List<DemoStep> _steps = [];
    private DateTimeOffset _createdAt;
    private decimal? _rate;
    private string? _notes;

    public DemoReservationBuilder(string key, string customer, string car, DateTimeOffset startAt, DateTimeOffset endAt)
    {
        _key = key;
        _customer = customer;
        _car = car;
        StartAt = startAt;
        EndAt = endAt;
        _createdAt = startAt - TimeSpan.FromDays(1);
    }

    public DateTimeOffset StartAt { get; }

    public DateTimeOffset EndAt { get; }

    private DateTimeOffset Previous => _steps.Count == 0 ? _createdAt : _steps[^1].At;

    public DemoReservationBuilder Created(DateTimeOffset at)
    {
        _createdAt = at;
        return this;
    }

    public DemoReservationBuilder CreatedBeforeStart(TimeSpan lead) => Created(StartAt - lead);

    public DemoReservationBuilder Rate(decimal dailyRate)
    {
        _rate = dailyRate;
        return this;
    }

    public DemoReservationBuilder Notes(string notes)
    {
        _notes = notes;
        return this;
    }

    /// <summary>Pays the whole balance (price at that moment plus penalties minus earlier payments) or <paramref name="amount"/>.</summary>
    public DemoReservationBuilder PayAfter(TimeSpan delay, decimal? amount = null) =>
        Add(new DemoPayStep(Previous + delay, amount));

    public DemoReservationBuilder IssueAfterStart(TimeSpan delay, string staff, int energy, string? note = null) =>
        Add(new DemoIssueStep(StartAt + delay, staff, energy, note));

    public DemoReservationBuilder LateAfterEnd(TimeSpan delay, string staff) =>
        Add(new DemoLateStep(EndAt + delay, staff));

    /// <summary>Extends the term at <paramref name="delay"/> after the previous step.</summary>
    public DemoReservationBuilder ExtendAfter(
        TimeSpan delay,
        string staff,
        DateTimeOffset newEndAt,
        decimal? penalty,
        string? penaltyReason) =>
        Add(new DemoExtendStep(Previous + delay, staff, newEndAt, penalty, penaltyReason));

    public DemoReservationBuilder ReplaceCarAt(DateTimeOffset at, string staff, string newCar) =>
        Add(new DemoReplaceStep(at, staff, newCar));

    /// <summary>Returns the car at <paramref name="at"/>; <paramref name="km"/> is the distance driven.</summary>
    public DemoReservationBuilder ReturnAt(DateTimeOffset at, string staff, int km, int energy, string? note = null) =>
        Add(new DemoReturnStep(at, staff, km, energy, note));

    public DemoReservationBuilder CancelAt(DateTimeOffset at, string actor) => Add(new DemoCancelStep(at, actor));

    public DemoReservationBuilder NoShowAfterStart(TimeSpan delay, string staff) =>
        Add(new DemoNoShowStep(StartAt + delay, staff));

    public DemoReservation Build() =>
        new(_key, _customer, _car, StartAt, EndAt, _createdAt, _rate, _steps.ToArray(), _notes);

    private DemoReservationBuilder Add(DemoStep step)
    {
        _steps.Add(step);
        return this;
    }
}

/// <summary>
/// The demo reservation scenarios. <see cref="Build"/> is a pure function of the clock, so the data can be checked at
/// any time of day without a database (see <see cref="Validate"/>).
/// </summary>
internal static class DemoReservations
{
    private const string Mx5 = "DX 122AA";

    /// <summary>
    /// Demo statuses of the cars, applied after the reservations (the car statuses of the conflict scenarios).
    /// </summary>
    public static readonly IReadOnlyList<DemoCarStatus> CarStatuses =
    [
        new("DX 120AA", CarStatus.Unavailable, "Przegląd i wymiana hamulców", DemoAccounts.Staff1, TimeSpan.FromHours(30)),
        new("DX 110AA", CarStatus.Unavailable, "Naprawa blacharska po kolizji", DemoAccounts.Staff2, TimeSpan.FromMinutes(10)),
        new("DX 103AA", CarStatus.Retired, null, DemoAccounts.Staff1, TimeSpan.FromHours(20)),
    ];

    /// <summary>Every e-mail address the scenarios refer to.</summary>
    public static IReadOnlyCollection<string> RequiredAccounts =>
        DemoAccounts.All.Select(account => account.Email).ToList();

    public static IReadOnlyList<DemoReservation> Build(DemoClock c)
    {
        ArgumentNullException.ThrowIfNull(c);

        const string s1 = DemoAccounts.Staff1;
        const string s2 = DemoAccounts.Staff2;
        var plans = new List<DemoReservation>();

        void Add(DemoReservationBuilder builder) => plans.Add(builder.Build());

        DemoReservationBuilder Rent(string key, string customer, string car, DateTimeOffset start, int days) =>
            new(key, customer, car, start, start + TimeSpan.FromDays(days));

        DemoReservationBuilder RentEnding(string key, string customer, string car, DateTimeOffset end, int days) =>
            new(key, customer, car, end - TimeSpan.FromDays(days), end);

        static TimeSpan Min(int minutes) => TimeSpan.FromMinutes(minutes);
        static TimeSpan Hrs(int hours) => TimeSpan.FromHours(hours);
        static TimeSpan Days(int days) => TimeSpan.FromDays(days);

        // ---- Completed rentals (history of several months) --------------------------------------------------
        var k9 = Rent("K9-completed-van", DemoAccounts.Regular, "DX 123AA", c.At(-70, 8), 4);
        Add(k9.Created(c.At(-76, 18, 20)).PayAfter(Min(6))
            .IssueAfterStart(Min(10), s1, 100, "Wydano z pełnym bakiem, bez uwag.")
            .ReturnAt(k9.EndAt - Min(30), s2, 1450, 45));

        var k3 = Rent("K3-penalty-paid", DemoAccounts.Regular, "DX 115AA", c.At(-60, 10), 3);
        Add(k3.Created(c.At(-64, 11)).PayAfter(Min(5))
            .IssueAfterStart(Min(15), s1, 100)
            .LateAfterEnd(Hrs(2), s2)
            .ExtendAfter(Hrs(2), s2, k3.EndAt + Days(2), 120m, "Przekroczenie terminu zwrotu, najem przedłużony po kontakcie z klientem.")
            .PayAfter(Min(30))
            .ReturnAt(k3.EndAt + Days(2) - Hrs(1), s1, 1180, 60, "Zwrot po przedłużeniu, bez uwag.")
            .Notes("Kara za opóźnienie opłacona razem z dopłatą za dodatkowe doby."));

        var k2 = Rent("K2-after-late-return", DemoAccounts.Regular, "DX 106AA", c.At(-45, 9), 3);
        Add(k2.Created(c.At(-48, 16)).PayAfter(Min(4))
            .IssueAfterStart(Min(20), s1, 100)
            .LateAfterEnd(Hrs(2), s1)
            .ReturnAt(k2.EndAt + Hrs(26), s2, 920, 30, "Zwrot dzień po terminie, opóźnienie zgłoszone telefonicznie.")
            .Notes("Klient spóźnił się ze zwrotem o dobę. Przeprowadzono rozmowę wyjaśniającą."));

        var k7 = Rent("K7-long", DemoAccounts.Regular, "DX 114AA", c.At(-40, 9), 14);
        Add(k7.Created(c.At(-52, 12)).PayAfter(Min(7))
            .IssueAfterStart(Min(10), s2, 100)
            .ReturnAt(k7.EndAt - Hrs(1), s1, 3200, 70, "Samochód czysty, zwrot bez uwag."));

        var k8 = Rent("K8-electric", DemoAccounts.Regular, "DX 116AA", c.At(-30, 10), 5);
        Add(k8.Created(c.At(-34, 9, 30)).PayAfter(Min(3))
            .IssueAfterStart(Min(12), s1, 95)
            .ReturnAt(k8.EndAt - Min(45), s2, 1100, 30));

        var k4 = Rent("K4-debt", DemoAccounts.Debtor, "DX 105AA", c.At(-30, 10), 2);
        Add(k4.Created(c.At(-33, 19)).PayAfter(Min(6))
            .IssueAfterStart(Min(10), s2, 100)
            .LateAfterEnd(Hrs(2), s1)
            .ExtendAfter(Hrs(3), s2, k4.EndAt + Days(3), 250m, "Brak kontaktu z klientem po upływie terminu zwrotu.")
            .ReturnAt(k4.EndAt + Days(3) - Hrs(1), s1, 1650, 20, "Zwrot z opóźnieniem. Klient nie uregulował dopłaty.")
            .Notes("Zaległość: dopłata za dodatkowe doby i kara. Klient zobowiązał się do wpłaty, ponowić kontakt."));

        var k1 = Rent("K1-completed", DemoAccounts.Regular, "DX 111AA", c.At(-20, 9), 3);
        Add(k1.Created(c.At(-25, 17)).PayAfter(Min(4))
            .IssueAfterStart(Min(10), s1, 100)
            .ReturnAt(k1.EndAt - Min(15), s2, 780, 50));

        var k6 = Rent("K6-one-day", DemoAccounts.Regular, "DX 105AA", c.At(-12, 12), 1);
        Add(k6.Created(c.At(-13, 18)).PayAfter(Min(5))
            .IssueAfterStart(Min(8), s2, 100)
            .ReturnAt(k6.EndAt - Min(20), s1, 210, 65, "Krótki wynajem na jedną dobę.")
            .Notes("Klient stały, wynajem na jedną dobę."));

        var k5 = Rent("K5-damage", DemoAccounts.Locked, "DX 110AA", c.At(-8, 9), 2);
        Add(k5.Created(c.At(-12, 12)).PayAfter(Min(5))
            .IssueAfterStart(Min(10), s1, 100)
            .ReturnAt(k5.EndAt + Min(30), s2, 640, 40, "Uszkodzony zderzak przedni i prawe lusterko, zgłoszone do ubezpieczyciela.")
            .Notes("Szkoda w pojeździe, sprawa przekazana do ubezpieczyciela. Konto zablokowane do wyjaśnienia."));

        // ---- No-shows and cancellations -----------------------------------------------------------------------
        var n2 = Rent("N2-no-show", DemoAccounts.Regular, "DX 106AA", c.At(-25, 15), 2);
        Add(n2.Created(c.At(-28, 10)).PayAfter(Min(5))
            .NoShowAfterStart(Min(70), s1)
            .Notes("Klient nie stawił się po odbiór, telefon bez odpowiedzi."));

        var n1 = Rent("N1-no-show", DemoAccounts.NoShow, "DX 105AA", c.At(-20, 9), 2);
        Add(n1.Created(c.At(-23, 15)).PayAfter(Min(5))
            .NoShowAfterStart(Min(70), s2)
            .Notes("Brak kontaktu z klientem, rezerwacja oznaczona jako niestawienie się."));

        var x1 = Rent("X1-cancelled-unpaid-by-customer", DemoAccounts.Canceller, "DX 108AA", c.At(-18, 10), 2);
        Add(x1.Created(c.At(-20, 13)).CancelAt(c.At(-20, 16), DemoAccounts.Canceller));

        var x3 = Rent("X3-cancelled-unpaid-by-staff", DemoAccounts.Regular, "DX 102AA", c.At(-9, 9), 2);
        Add(x3.Created(c.At(-11, 10)).CancelAt(c.At(-10, 16), s2)
            .Notes("Anulowano: brak płatności w ustalonym terminie."));

        var x2 = Rent("X2-cancelled-paid-by-customer", DemoAccounts.Canceller, "DX 108AA", c.At(10, 10), 3);
        Add(x2.Created(c.At(-5, 12)).PayAfter(Min(4)).CancelAt(c.At(-2, 18), DemoAccounts.Canceller));

        var x4 = Rent("X4-cancelled-paid-by-staff", DemoAccounts.NoPhone, "DX 119AA", c.At(12, 10), 2);
        Add(x4.Created(c.At(-6, 10)).PayAfter(Min(5)).CancelAt(c.At(-4, 11), s1)
            .Notes("Klient zrezygnował telefonicznie. Płatność nie podlega zwrotowi."));

        // ---- Pending payment ------------------------------------------------------------------------------------
        Add(Rent("P1-pending-pickup-today", DemoAccounts.Busy, "DX 111AA", c.LaterToday(15), 2)
            .Created(c.At(-1, 19)));

        Add(Rent("P2-pending-next-week", DemoAccounts.Regular, "DX 115AA", c.At(7, 10), 3)
            .Created(c.At(-1, 21)));

        var p3Start = c.Now - Hrs(2);
        Add(Rent("P3-pending-start-passed", DemoAccounts.NoPhone, "DX 108AA", p3Start, 3)
            .Created(p3Start - Hrs(22))
            .Notes("Termin odbioru minął, a rezerwacja nie jest opłacona. Skontaktować się z klientem."));

        Add(Rent("P4-pending-soon", DemoAccounts.Busy, "DX 119AA", c.At(2, 9), 2)
            .Created(c.At(-1, 22, 40)));

        // ---- Confirmed --------------------------------------------------------------------------------------------
        Add(Rent("C1-confirmed-pickup-today", DemoAccounts.Busy, "DX 114AA", c.LaterToday(17, 30), 3)
            .Created(c.At(-3, 14)).PayAfter(Min(4)));

        Add(Rent("C2-confirmed-pickup-today", DemoAccounts.Regular, "DX 106AA", c.LaterToday(11), 2)
            .Created(c.At(-4, 9, 15)).PayAfter(Min(6)));

        Add(Rent("C3-confirmed-future", DemoAccounts.Regular, "DX 115AA", c.At(3, 9), 3)
            .Created(c.At(-2, 12)).PayAfter(Min(5)));

        Add(Rent("C4-confirmed-future", DemoAccounts.NoPhone, "DX 119AA", c.At(5, 12), 2)
            .Created(c.At(-2, 17)).PayAfter(Min(5)));

        var c5Start = c.Now - Hrs(3);
        Add(Rent("C5-confirmed-no-show-candidate", DemoAccounts.NoShow, "DX 107AA", c5Start, 3)
            .Created(c5Start - Hrs(52)).PayAfter(Min(5))
            .Notes("Klient nie odebrał auta. Przed oznaczeniem niestawienia się zadzwonić."));

        Add(Rent("C6-confirmed-car-replaced", DemoAccounts.Busy, "DX 118AA", c.At(2, 10), 3)
            .Created(c.At(-4, 15)).PayAfter(Min(5))
            .ReplaceCarAt(c.At(-1, 11), s1, "DX 117AA")
            .Notes("Zmiana auta na Fiata 500 (Clio wymaga przeglądu). Klient poinformowany."));

        Add(Rent("C7-confirmed-frozen-rate", DemoAccounts.Regular, "DX 123AA", c.At(8, 8), 3)
            .Created(c.At(-3, 10)).Rate(379m).PayAfter(Min(5))
            .Notes("Stawka 379 zł za dobę z czasu rezerwacji, cennik zmieniono później."));

        // ---- Car issued ---------------------------------------------------------------------------------------
        var i1 = Rent("I1-issued-mid-rental", DemoAccounts.Regular, "DX 116AA", c.At(-2, 10), 4);
        Add(i1.Created(c.At(-8, 9, 30)).PayAfter(Min(5))
            .IssueAfterStart(Min(10), s1, 85));

        var i2 = RentEnding("I2-issued-return-due-today", DemoAccounts.Busy, "DX 124AA", c.LaterToday(16), 3);
        Add(i2.CreatedBeforeStart(Days(2)).PayAfter(Min(5))
            .IssueAfterStart(Min(15), s2, 100));

        var i3End = c.Now - Hrs(3);
        var i3 = RentEnding("I3-issued-overdue", DemoAccounts.NoPhone, "DX 102AA", i3End, 2);
        Add(i3.CreatedBeforeStart(Days(1)).PayAfter(Min(5))
            .IssueAfterStart(Min(10), s1, 100)
            .Notes("Termin zwrotu minął, klient nie odpowiada. Oznaczyć jako opóźniony po próbie kontaktu."));

        var i4 = Rent("I4-extended-balance-due", DemoAccounts.Debtor, "DX 109AA", c.At(-6, 10), 3);
        Add(i4.Created(c.At(-9, 14)).PayAfter(Min(5))
            .IssueAfterStart(Min(10), s2, 100)
            .LateAfterEnd(Hrs(2), s1)
            .ExtendAfter(Hrs(3), s2, c.At(2, 10), 200m, "Nieuzgodnione przetrzymanie samochodu, najem przedłużony.")
            .Notes("Do dopłaty dodatkowe doby i kara. Klient obiecał wpłatę do końca tygodnia."));

        var i5 = Rent("I5-extended-topped-up", DemoAccounts.Busy, "DX 121AA", c.At(-5, 9), 3);
        Add(i5.Created(c.At(-8, 16)).PayAfter(Min(5))
            .IssueAfterStart(Min(10), s1, 100)
            .LateAfterEnd(Hrs(2), s1)
            .ExtendAfter(Hrs(2), s2, c.At(1, 18), 100m, "Przedłużenie najmu po upływie terminu zwrotu.")
            .PayAfter(Min(45))
            .Notes("Najem przedłużony i w pełni opłacony."));

        // ---- Late return, with the reservations that wait for those cars ----------------------------------------
        var l1 = Rent("L1-late-several-days", DemoAccounts.Debtor, Mx5, c.At(-9, 9), 4);
        Add(l1.Created(c.At(-14, 11)).PayAfter(Min(5))
            .IssueAfterStart(Min(10), s1, 100, "Wydano Mazdę MX-5, skrzynia manualna.")
            .LateAfterEnd(Hrs(3), s1)
            .Notes("Klient od kilku dni nie odpowiada na telefony. Rozważyć zgłoszenie."));

        var l2 = Rent("L2-late-one-day", DemoAccounts.Canceller, "DX 101AA", c.At(-4, 10), 3);
        Add(l2.Created(c.At(-8, 13)).PayAfter(Min(5))
            .IssueAfterStart(Min(12), s2, 100)
            .LateAfterEnd(Hrs(2), s1)
            .Notes("Klient zapowiedział zwrot jutro rano."));

        // ---- Conflicts ------------------------------------------------------------------------------------------
        Add(Rent("C8-conflict-blocking-no-replacement", DemoAccounts.NoShow, Mx5, c.At(2, 10), 2)
            .Created(c.At(-2, 15)).PayAfter(Min(4))
            .Notes("Brak auta zastępczego w kategorii Premium z manualną skrzynią. Skontaktować się z klientem."));

        Add(Rent("C9-conflict-blocking-with-replacement", DemoAccounts.Busy, "DX 101AA", c.At(1, 9), 2)
            .Created(c.At(-3, 16)).PayAfter(Min(5))
            .Notes("Auto nie wróciło z poprzedniego wynajmu. Dostępne są auta zastępcze."));

        Add(Rent("C10-conflict-car-unavailable", DemoAccounts.Regular, "DX 120AA", c.At(4, 9), 3)
            .Created(c.At(-3, 11)).PayAfter(Min(4))
            .Notes("Samochód w serwisie (hamulce). Zaproponować Kię Ceed jako auto zastępcze."));

        Add(Rent("C11-conflict-car-retired", DemoAccounts.Canceller, "DX 103AA", c.At(6, 10), 3)
            .Created(c.At(-5, 15)).PayAfter(Min(5))
            .Notes("Samochód wycofany z floty. Przydzielić auto zastępcze."));

        return plans;
    }

    /// <summary>
    /// Checks a scenario set for mistakes that would otherwise surface as database errors or exceptions: step order,
    /// times in the future and overlapping rentals of one car. Throws <see cref="InvalidOperationException"/>.
    /// </summary>
    public static void Validate(IReadOnlyList<DemoReservation> plans, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(plans);

        foreach (var plan in plans)
        {
            if (plan.CreatedAt > now || plan.CreatedAt > plan.StartAt || plan.EndAt <= plan.StartAt)
            {
                throw new InvalidOperationException($"Demo reservation {plan.Key}: invalid creation time or term.");
            }

            var previous = plan.CreatedAt;
            foreach (var step in plan.Steps)
            {
                if (step.At <= previous || step.At > now)
                {
                    throw new InvalidOperationException(
                        $"Demo reservation {plan.Key}: {step.GetType().Name} at {step.At:O} is out of order or in the future.");
                }

                previous = step.At;
            }
        }

        foreach (var car in plans.GroupBy(plan => plan.FinalCar))
        {
            var active = car
                .Where(plan => plan.ExpectedStatus is ReservationStatus.PendingPayment or ReservationStatus.Confirmed
                    or ReservationStatus.CarIssued or ReservationStatus.LateReturn)
                .OrderBy(plan => plan.StartAt)
                .ToList();
            for (var i = 1; i < active.Count; i++)
            {
                if (active[i].StartAt < ActiveEnd(active[i - 1]))
                {
                    throw new InvalidOperationException(
                        $"Demo reservations {active[i - 1].Key} and {active[i].Key} overlap on {car.Key}.");
                }
            }
        }
    }

    /// <summary>
    /// Mileage of the issue and return protocols, increasing per car in the order of the rentals and starting from the
    /// mileage the car has now. Also rejects rentals of one car that overlap physically.
    /// </summary>
    public static IReadOnlyDictionary<string, DemoMileage> PlanMileage(
        IReadOnlyList<DemoReservation> plans,
        Func<string, int> currentMileage)
    {
        ArgumentNullException.ThrowIfNull(plans);
        ArgumentNullException.ThrowIfNull(currentMileage);

        var result = new Dictionary<string, DemoMileage>();
        foreach (var car in plans.Where(plan => plan.IssuedAt is not null).GroupBy(plan => plan.FinalCar))
        {
            var cursor = currentMileage(car.Key);
            DateTimeOffset? freeFrom = DateTimeOffset.MinValue;
            var index = 0;
            foreach (var plan in car.OrderBy(plan => plan.IssuedAt))
            {
                if (freeFrom is null || plan.IssuedAt < freeFrom)
                {
                    throw new InvalidOperationException($"Demo reservation {plan.Key}: {car.Key} is still rented out.");
                }

                var issue = cursor + 4 + (index % 5 * 3);
                var returned = plan.Return is { } step ? issue + step.Km : (int?)null;
                result[plan.Key] = new DemoMileage(issue, returned);
                cursor = returned ?? issue;
                freeFrom = plan.Return?.At;
                index++;
            }
        }

        return result;
    }

    private static DateTimeOffset ActiveEnd(DemoReservation plan)
    {
        var end = plan.EndAt;
        foreach (var extend in plan.Steps.OfType<DemoExtendStep>())
        {
            end = extend.NewEndAt;
        }

        return end;
    }
}

/// <summary>Mileage of the protocols of one reservation; <see cref="Return"/> is null while the car is out.</summary>
internal sealed record DemoMileage(int Issue, int? Return);
