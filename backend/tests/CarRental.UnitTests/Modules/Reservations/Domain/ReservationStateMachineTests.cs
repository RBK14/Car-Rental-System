using System.Reflection;

using CarRental.Api.Modules.Reservations.Domain;
using CarRental.Api.SharedKernel;
using CarRental.Api.SharedKernel.Domain;

using ErrorOr;

namespace CarRental.UnitTests.Modules.Reservations.Domain;

/// <summary>
/// The whole reservation state machine (RT-02): every operation from every status, checked against the transition table
/// of the documentation ("Statusy rezerwacji"). A new status or operation without a row here fails the coverage test.
/// </summary>
public class ReservationStateMachineTests
{
    private const long ActorId = 7;
    private const long OriginalCarId = 22;
    private const long CategoryId = 33;

    private static readonly DateTimeOffset CreatedAt = new(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset StartAt = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset EndAt = StartAt.AddDays(2);

    // Late enough for every time rule: one hour after the planned end is past the no-show grace period and past the
    // return deadline, so only the status decides whether an operation is allowed.
    private static readonly DateTimeOffset OperationTime = EndAt.AddHours(1);

    private static readonly string[] Operations =
        ["Pay", "Cancel", "Issue", "Return", "MarkLate", "MarkNoShow", "ReplaceCar", "ExtendTerm"];

    /// <summary>
    /// Allowed operations and the status they lead to. Pay after confirmation settles the balance (top-up, RB-20, RB-29)
    /// and keeps the status; a car replacement keeps it too (RB-17).
    /// </summary>
    private static readonly Dictionary<(ReservationStatus From, string Operation), ReservationStatus> Allowed = new()
    {
        [(ReservationStatus.PendingPayment, "Pay")] = ReservationStatus.Confirmed,
        [(ReservationStatus.Confirmed, "Pay")] = ReservationStatus.Confirmed,
        [(ReservationStatus.CarIssued, "Pay")] = ReservationStatus.CarIssued,
        [(ReservationStatus.LateReturn, "Pay")] = ReservationStatus.LateReturn,
        [(ReservationStatus.Completed, "Pay")] = ReservationStatus.Completed,

        [(ReservationStatus.PendingPayment, "Cancel")] = ReservationStatus.Cancelled,
        [(ReservationStatus.Confirmed, "Cancel")] = ReservationStatus.Cancelled,

        [(ReservationStatus.Confirmed, "Issue")] = ReservationStatus.CarIssued,

        [(ReservationStatus.CarIssued, "Return")] = ReservationStatus.Completed,
        [(ReservationStatus.LateReturn, "Return")] = ReservationStatus.Completed,

        [(ReservationStatus.CarIssued, "MarkLate")] = ReservationStatus.LateReturn,

        [(ReservationStatus.Confirmed, "MarkNoShow")] = ReservationStatus.NoShow,

        [(ReservationStatus.PendingPayment, "ReplaceCar")] = ReservationStatus.PendingPayment,
        [(ReservationStatus.Confirmed, "ReplaceCar")] = ReservationStatus.Confirmed,

        [(ReservationStatus.LateReturn, "ExtendTerm")] = ReservationStatus.CarIssued,
    };

    /// <summary>The error each operation returns from a status it is not allowed in.</summary>
    private static readonly Dictionary<string, Error> Refusals = new()
    {
        ["Pay"] = Errors.Reservations.CannotPay,
        ["Cancel"] = Errors.Reservations.CannotCancel,
        ["Issue"] = Errors.Reservations.CannotIssue,
        ["Return"] = Errors.Reservations.CannotReturn,
        ["MarkLate"] = Errors.Reservations.CannotMarkLate,
        ["MarkNoShow"] = Errors.Reservations.CannotMarkNoShow,
        ["ReplaceCar"] = Errors.Reservations.CannotReplaceCar,
        ["ExtendTerm"] = Errors.Reservations.CannotExtendTerm,
    };

    public static TheoryData<string, string> EveryStatusAndOperation()
    {
        var data = new TheoryData<string, string>();
        foreach (var status in Enum.GetNames<ReservationStatus>())
        {
            foreach (var operation in Operations)
            {
                data.Add(status, operation);
            }
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(EveryStatusAndOperation))]
    public void Operation_FromStatus_FollowsTheTransitionTable(string statusName, string operation)
    {
        var from = Enum.Parse<ReservationStatus>(statusName);
        var reservation = InStatus(from);
        var historyBefore = reservation.History.Count;

        var result = Apply(reservation, operation);

        if (Allowed.TryGetValue((from, operation), out var expected))
        {
            Assert.False(result.IsError, $"{operation} from {from} should be allowed: {Describe(result)}");
            Assert.Equal(expected, reservation.Status);

            // RB-19: every operation leaves exactly one history entry; a status change records both ends.
            var entry = Assert.Single(reservation.History.Skip(historyBefore));
            Assert.Equal(ActorId, entry.ChangedBy);
            if (expected != from)
            {
                Assert.Equal(from, entry.FromStatus);
                Assert.Equal(expected, entry.ToStatus);
            }
        }
        else
        {
            Assert.True(result.IsError, $"{operation} from {from} should be refused.");
            Assert.Equal(Refusals[operation].Code, result.FirstError.Code);
            Assert.Equal(from, reservation.Status);
            Assert.Equal(historyBefore, reservation.History.Count);
        }
    }

    [Fact]
    public void TransitionTable_CoversEveryStatusAndOperation()
    {
        // Every operation has a refusal code, and every status the domain knows is reachable in this test.
        Assert.Equal(Operations.Order(), Refusals.Keys.Order());
        foreach (var status in Enum.GetValues<ReservationStatus>())
        {
            Assert.Equal(status, InStatus(status).Status);
        }
    }

    [Theory]
    [InlineData(nameof(ReservationStatus.Cancelled))]
    [InlineData(nameof(ReservationStatus.NoShow))]
    [InlineData(nameof(ReservationStatus.Completed))]
    public void FinalStatus_AllowsNoStatusChange(string statusName)
    {
        var final = Enum.Parse<ReservationStatus>(statusName);

        var changesStatus = Allowed.Where(row => row.Key.From == final && row.Value != final);

        Assert.Empty(changesStatus);
    }

    [Theory]
    [InlineData(nameof(ReservationStatus.PendingPayment))]
    [InlineData(nameof(ReservationStatus.Confirmed))]
    [InlineData(nameof(ReservationStatus.CarIssued))]
    [InlineData(nameof(ReservationStatus.LateReturn))]
    public void ActiveStatus_IsLeftOnlyByTheDocumentedOperations(string statusName)
    {
        // Documentation: main path Pending -> Confirmed -> Car issued -> Completed, plus the alternative transitions.
        var documented = new Dictionary<ReservationStatus, ReservationStatus[]>
        {
            [ReservationStatus.PendingPayment] = [ReservationStatus.Confirmed, ReservationStatus.Cancelled],
            [ReservationStatus.Confirmed] =
                [ReservationStatus.CarIssued, ReservationStatus.Cancelled, ReservationStatus.NoShow],
            [ReservationStatus.CarIssued] = [ReservationStatus.Completed, ReservationStatus.LateReturn],
            [ReservationStatus.LateReturn] = [ReservationStatus.Completed, ReservationStatus.CarIssued],
        };
        var from = Enum.Parse<ReservationStatus>(statusName);

        var reachable = Allowed
            .Where(row => row.Key.From == from && row.Value != from)
            .Select(row => row.Value)
            .Distinct()
            .Order();

        Assert.Equal(documented[from].Order(), reachable);
    }

    private static ErrorOr<Success> Apply(Reservation reservation, string operation) => operation switch
    {
        "Pay" => reservation.Pay(10m, ActorId, OperationTime),
        "Cancel" => reservation.Cancel(ActorId, OperationTime),
        "Issue" => reservation.Issue(mileage: 100, energyLevel: 80, note: null, ActorId, OperationTime),
        "Return" => reservation.Return(mileage: 200, energyLevel: 60, note: null, ActorId, OperationTime),
        "MarkLate" => reservation.MarkLate(ActorId, OperationTime),
        "MarkNoShow" => reservation.MarkNoShow(ActorId, OperationTime),
        "ReplaceCar" => reservation.ReplaceCar(OriginalCarId + 1, CategoryId, Transmission.Automatic, ActorId, OperationTime),
        "ExtendTerm" => reservation.ExtendTerm(EndAt.AddDays(3), penaltyAmount: null, penaltyReason: null, ActorId, OperationTime),
        _ => throw new ArgumentOutOfRangeException(nameof(operation), operation, "Unknown operation."),
    };

    /// <summary>A reservation brought into the status through the real transitions, never by setting the status.</summary>
    private static Reservation InStatus(ReservationStatus status)
    {
        var reservation = Reservation.Create(
            "R-2026-000001",
            customerId: 11,
            OriginalCarId,
            CategoryId,
            Transmission.Automatic,
            dailyRate: 129m,
            StartAt,
            EndAt,
            CreatedAt,
            actorId: 11).Value;

        // TotalPrice is computed by the database; a value is needed for the balance.
        typeof(Reservation).GetProperty(nameof(Reservation.TotalPrice), BindingFlags.Instance | BindingFlags.Public)!
            .SetValue(reservation, 258m);

        static void Step(ErrorOr<Success> result) => Assert.False(result.IsError, Describe(result));

        switch (status)
        {
            case ReservationStatus.PendingPayment:
                break;
            case ReservationStatus.Cancelled:
                Step(reservation.Cancel(ActorId, CreatedAt));
                break;
            default:
                Step(reservation.Pay(258m, ActorId, CreatedAt));
                break;
        }

        switch (status)
        {
            case ReservationStatus.NoShow:
                Step(reservation.MarkNoShow(ActorId, StartAt.AddHours(1)));
                break;
            case ReservationStatus.CarIssued or ReservationStatus.LateReturn or ReservationStatus.Completed:
                Step(reservation.Issue(mileage: 100, energyLevel: 80, note: null, ActorId, StartAt));
                break;
        }

        if (status is ReservationStatus.LateReturn)
        {
            Step(reservation.MarkLate(ActorId, EndAt.AddMinutes(1)));
        }

        if (status is ReservationStatus.Completed)
        {
            Step(reservation.Return(mileage: 150, energyLevel: 70, note: null, ActorId, EndAt));
        }

        Assert.Equal(status, reservation.Status);
        return reservation;
    }

    private static string Describe(ErrorOr<Success> result) =>
        result.IsError ? string.Join(", ", result.Errors.Select(error => error.Code)) : "success";
}
