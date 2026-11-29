using System.Numerics;
using System.Reflection;
using TradeCore.Application.FinancialArithmetic;
using TradeCore.Application.FinancialArithmetic.Reservations;

namespace TradeCore.UnitTests;

public sealed class ReservationLifecycleTests
{
    private static readonly ReservationParticipant Participant = new();
    private static readonly ReservationAccountingDomain Domain = new(Guid.Parse("f82b1bc1-59db-4dbe-9481-f949740bb7e1"), 1, new string('C', 64));
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);
    private static ReservationAmounts Amount(long n) => new(new(n), new(n + 1), n + 2, n + 3);
    private static readonly ReservationAmounts Initial = new(new(100), new(200), 300, 400);
    private static ReservationOwner Owner() => new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
    private static OfflineReservationBacking Backing(ReservationOwner owner) =>
        new(owner, Initial, AllowedDirections.Both, new(200), Domain);
    private static ReservationChange Admission(ReservationOwner owner) => new(Guid.NewGuid(),
        new(owner, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            new(Guid.NewGuid(), Guid.NewGuid()), ExposureDirection.Long, ReservationPositionMode.OneWay, null),
        new(Guid.NewGuid(), Domain.ProfileId, Domain.ProfileVersion, Domain.ProfileHash), 0, Guid.Empty,
        ReservationChangeKind.Admit, Amount(10));

    private sealed class Capture(OfflineReservationTransaction inner) : ICallerOwnedReservationTransaction
    {
        public ReservationOwner Owner => inner.Owner;
        public BigInteger WriterFence => inner.WriterFence;
        public AllowedDirections Directions => inner.Directions;
        public PreparedReservationChange? Prepared { get; private set; }
        public ReservationTransactionSnapshot Resolve(ReservationIdentity identity, Guid operationId) => inner.Resolve(identity, operationId);
        public ReservationStageResult Stage(PreparedReservationChange change)
        { Prepared = change; return new(ReservationStageStatus.Prepared, "captured"); }
    }

    private static PreparedReservationChange Prepare(OfflineReservationTransaction tx, ReservationChange request)
    {
        var capture = new Capture(tx);
        Assert.Equal(ReservationStageStatus.Prepared, Participant.Stage(capture, request).Status);
        return Assert.IsType<PreparedReservationChange>(capture.Prepared);
    }

    private static Task<T> Worker<T>(Func<T> action) => Task.Factory.StartNew(action,
        CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);

    private static void Unchanged(OfflineReservationBacking backing)
    {
        Assert.Empty(backing.States); Assert.Empty(backing.Receipts);
        Assert.Equal(Initial, backing.Available); Assert.Equal(BigInteger.Zero, backing.Version);
        Assert.False(backing.FinancialMarker);
        Conserves(backing);
    }

    private static void Conserves(OfflineReservationBacking backing)
    {
        Assert.True(backing.Available.IsNonnegative);
        foreach (var state in backing.States.Values)
        {
            Assert.Equal(state.Granted, state.Remaining + state.Consumed + state.Released);
            Assert.True(state.Remaining.IsNonnegative && state.Consumed.IsNonnegative && state.Released.IsNonnegative);
        }
        Assert.Equal(Initial, backing.Available + backing.States.Values.Aggregate(ReservationAmounts.Zero,
            (sum, state) => sum + state.Remaining + state.Consumed));
    }

    private static void Committed(OfflineReservationBacking backing, ReservationStageReceipt receipt)
    {
        Assert.Same(receipt.Next, Assert.Single(backing.States).Value);
        Assert.Same(receipt, Assert.Single(backing.Receipts).Value);
        Assert.Equal(Initial - receipt.Next.Granted, backing.Available);
        Assert.Equal(BigInteger.One, backing.Version); Assert.True(backing.FinancialMarker);
        Conserves(backing);
    }

    private static void RetryAndReplay(OfflineReservationBacking backing, ReservationChange request)
    {
        var retry = new OfflineReservationTransaction(backing) { FinancialMarker = true };
        var result = Participant.Stage(retry, request);
        Assert.Equal(ReservationStageStatus.Prepared, result.Status); Assert.True(retry.Commit());
        Assert.Equal(OfflineTransactionLifecycle.Committed, retry.Lifecycle);
        var receipt = Assert.IsType<ReservationStageReceipt>(result.Receipt);
        Committed(backing, receipt); Replay(backing, receipt);
    }

    private static void Replay(OfflineReservationBacking backing, ReservationStageReceipt receipt)
    {
        var tx = new OfflineReservationTransaction(backing);
        var replay = Participant.Stage(tx, receipt.Request);
        Assert.Equal(ReservationStageStatus.Replay, replay.Status); Assert.Same(receipt, replay.Receipt);
        Assert.True(tx.Commit()); Committed(backing, receipt);
    }

    [Fact]
    public async Task StageWaitingForLockCannotMutateAfterCommitClosesTransaction()
    {
        var owner = Owner(); var backing = Backing(owner); var request = Admission(owner);
        using var entered = new ManualResetEventSlim(); using var resume = new ManualResetEventSlim();
        var tx = new OfflineReservationTransaction(backing) { BeforeStageLock = () => {
            entered.Set(); Assert.True(resume.Wait(Timeout)); } };
        var prepared = Prepare(tx, request);
        var stage = Worker(() => Record.Exception(() => tx.Stage(prepared)));
        try { Assert.True(entered.Wait(Timeout)); Assert.True(tx.Commit()); }
        finally { resume.Set(); await stage.WaitAsync(Timeout); }
        Unchanged(backing);
        Assert.IsType<InvalidOperationException>(await stage);
        Assert.Equal(OfflineTransactionLifecycle.Committed, tx.Lifecycle);
        RetryAndReplay(backing, request);
    }

    [Fact]
    public async Task CommitWaitingForLockCannotPublishAfterRollbackClosesTransaction()
    {
        var owner = Owner(); var backing = Backing(owner); var request = Admission(owner);
        using var entered = new ManualResetEventSlim(); using var resume = new ManualResetEventSlim();
        var tx = new OfflineReservationTransaction(backing) { FinancialMarker = true, BeforeCommitLock = () => {
            entered.Set(); Assert.True(resume.Wait(Timeout)); } };
        Assert.Equal(ReservationStageStatus.Prepared, Participant.Stage(tx, request).Status);
        var commit = Worker(() => Record.Exception(() => tx.Commit()));
        try { Assert.True(entered.Wait(Timeout)); tx.Rollback(); }
        finally { resume.Set(); await commit.WaitAsync(Timeout); }
        Unchanged(backing);
        Assert.IsType<InvalidOperationException>(await commit);
        Assert.Equal(OfflineTransactionLifecycle.RolledBack, tx.Lifecycle);
        RetryAndReplay(backing, request);
    }

    [Fact]
    public void RawPreparedConstructionIsPrivateEvenToAssemblyCallers()
    {
        var constructor = Assert.Single(typeof(PreparedReservationChange).GetConstructors(
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic));
        Assert.True(constructor.IsPrivate);
        Assert.Empty(typeof(PreparedReservationChange).GetConstructors());
        Assert.All(typeof(PreparedReservationChange).GetProperties(), p => Assert.Null(p.SetMethod));
        var factory = typeof(PreparedReservationChange).GetMethod("Prepare", BindingFlags.Static | BindingFlags.NonPublic)!;
        Assert.Equal(new[] { typeof(ReservationOwner), typeof(BigInteger), typeof(AllowedDirections),
            typeof(ReservationTransactionSnapshot), typeof(ReservationChange), typeof(PreparedReservationChange).MakeByRefType() },
            factory.GetParameters().Select(p => p.ParameterType));
    }

    [Fact]
    public async Task OverlappingCommitsPublishExactlyOnce()
    {
        var owner = Owner(); var backing = Backing(owner); var request = Admission(owner);
        using var validating = new ManualResetEventSlim(); using var resume = new ManualResetEventSlim();
        using var secondEntered = new ManualResetEventSlim(); var entries = 0;
        var tx = new OfflineReservationTransaction(backing) { FinancialMarker = true,
            BeforeCommitLock = () => { if (Interlocked.Increment(ref entries) == 2) secondEntered.Set(); } };
        var receipt = Participant.Stage(tx, request).Receipt!;
        var first = Worker(() => tx.Commit(() => { validating.Set(); Assert.True(resume.Wait(Timeout)); }));
        Task<Exception>? second = null;
        try
        {
            Assert.True(validating.Wait(Timeout));
            second = Worker(() => Record.Exception(() => tx.Commit()));
            Assert.True(secondEntered.Wait(Timeout));
        }
        finally
        {
            resume.Set(); await first.WaitAsync(Timeout);
            if (second is not null) await second.WaitAsync(Timeout);
        }
        Assert.True(await first); Assert.IsType<InvalidOperationException>(await second!);
        Assert.Equal(OfflineTransactionLifecycle.Committed, tx.Lifecycle);
        Assert.Throws<InvalidOperationException>(() => tx.Rollback());
        Committed(backing, receipt); Replay(backing, receipt);
    }

    [Fact]
    public async Task StageHoldingLockCompletesBeforeOverlappingCommitPublishes()
    {
        var owner = Owner(); var backing = Backing(owner); var request = Admission(owner);
        using var mutated = new ManualResetEventSlim(); using var resume = new ManualResetEventSlim();
        using var commitEntered = new ManualResetEventSlim();
        var tx = new OfflineReservationTransaction(backing) { FinancialMarker = true,
            BeforeCommitLock = () => commitEntered.Set(), AfterStageMutation = point => {
                if (point == OfflineStageMutation.State) { mutated.Set(); Assert.True(resume.Wait(Timeout)); } } };
        var token = Prepare(tx, request);
        var stage = Worker(() => tx.Stage(token)); Task<bool>? commit = null;
        try
        {
            Assert.True(mutated.Wait(Timeout)); commit = Worker(() => tx.Commit());
            Assert.True(commitEntered.Wait(Timeout)); Unchanged(backing);
        }
        finally
        {
            resume.Set(); await stage.WaitAsync(Timeout);
            if (commit is not null) await commit.WaitAsync(Timeout);
        }
        Assert.Equal(ReservationStageStatus.Prepared, (await stage).Status); Assert.True(await commit!);
        Assert.Equal(OfflineTransactionLifecycle.Committed, tx.Lifecycle);
        Committed(backing, (await stage).Receipt!); Replay(backing, (await stage).Receipt!);
    }

    [Theory]
    [InlineData(true)] [InlineData(false)]
    public void ClosedTransactionRejectsStageResolveAndParticipantMutation(bool commit)
    {
        var owner = Owner(); var backing = Backing(owner); var request = Admission(owner);
        var tx = new OfflineReservationTransaction(backing) { FinancialMarker = true };
        var token = Prepare(tx, request); var receipt = tx.Stage(token).Receipt!;
        if (commit) Assert.True(tx.Commit()); else tx.Rollback();
        Assert.Throws<InvalidOperationException>(() => tx.Stage(token));
        Assert.Throws<InvalidOperationException>(() => tx.Resolve(request.Identity, request.OperationId));
        Assert.Throws<InvalidOperationException>(() => tx.FinancialMarker = false);
        Assert.Throws<InvalidOperationException>(() => tx.HasDependentExposure = true);
        Assert.Throws<InvalidOperationException>(() => tx.ReleaseAuthority = UnusedReleaseAuthority.ConfirmedFlat);
        Assert.Throws<InvalidOperationException>(() => tx.Commit());
        Assert.Throws<InvalidOperationException>(() => tx.Rollback());
        Assert.Equal(commit ? OfflineTransactionLifecycle.Committed : OfflineTransactionLifecycle.RolledBack, tx.Lifecycle);
        if (commit) { Committed(backing, receipt); Replay(backing, receipt); }
        else { Unchanged(backing); RetryAndReplay(backing, request); }
    }

    [Fact]
    public async Task RollbackOnlyTransactionCannotBeRevivedByWaitingStageOrCommit()
    {
        var owner = Owner(); var backing = Backing(owner); var request = Admission(owner);
        using var entered = new ManualResetEventSlim(); using var resume = new ManualResetEventSlim(); var pause = false;
        var tx = new OfflineReservationTransaction(backing) { FinancialMarker = true, BeforeStageLock = () => {
            if (pause) { entered.Set(); Assert.True(resume.Wait(Timeout)); } },
            AfterStageMutation = _ => throw new InvalidOperationException("fault") };
        var token = Prepare(tx, request);
        Assert.Throws<InvalidOperationException>(() => tx.Stage(token));
        Assert.Equal(OfflineTransactionLifecycle.Faulted, tx.Lifecycle); Unchanged(backing);
        pause = true; var stage = Worker(() => Record.Exception(() => tx.Stage(token)));
        try { Assert.True(entered.Wait(Timeout)); Assert.False(tx.Commit()); }
        finally { resume.Set(); await stage.WaitAsync(Timeout); }
        Assert.IsType<InvalidOperationException>(await stage);
        Assert.Equal(OfflineTransactionLifecycle.Aborted, tx.Lifecycle);
        Assert.Throws<InvalidOperationException>(() => tx.FinancialMarker = false);
        Unchanged(backing); RetryAndReplay(backing, request);
    }

    [Fact]
    public async Task RollbackOfFaultedTransactionWinsOverWaitingCommit()
    {
        var owner = Owner(); var backing = Backing(owner); var request = Admission(owner);
        using var entered = new ManualResetEventSlim(); using var resume = new ManualResetEventSlim();
        var tx = new OfflineReservationTransaction(backing) { FinancialMarker = true,
            AfterStageMutation = _ => throw new InvalidOperationException("fault"),
            BeforeCommitLock = () => { entered.Set(); Assert.True(resume.Wait(Timeout)); } };
        Assert.Throws<InvalidOperationException>(() => Participant.Stage(tx, request));
        var commit = Worker(() => Record.Exception(() => tx.Commit()));
        try { Assert.True(entered.Wait(Timeout)); tx.Rollback(); }
        finally { resume.Set(); await commit.WaitAsync(Timeout); }
        Assert.IsType<InvalidOperationException>(await commit);
        Assert.Equal(OfflineTransactionLifecycle.RolledBack, tx.Lifecycle);
        Unchanged(backing); RetryAndReplay(backing, request);
    }

    private static void Attempt(OfflineReservationTransaction tx, PreparedReservationChange token, string operation)
    {
        switch (operation)
        {
            case "stage": tx.Stage(token); break;
            case "resolve": tx.Resolve(token.Request.Identity, token.Request.OperationId); break;
            case "commit": tx.Commit(); break;
            case "rollback": tx.Rollback(); break;
            case "marker": tx.FinancialMarker = false; break;
            case "exposure": tx.HasDependentExposure = true; break;
            case "release": tx.ReleaseAuthority = UnusedReleaseAuthority.ConfirmedFlat; break;
            case "observer": tx.AfterResolve = () => { }; break;
            default: throw new ArgumentOutOfRangeException(nameof(operation));
        }
    }

    [Theory]
    [InlineData("stage")] [InlineData("resolve")] [InlineData("commit")] [InlineData("rollback")]
    [InlineData("marker")] [InlineData("exposure")] [InlineData("release")] [InlineData("observer")]
    public void ValidationCallbacksCannotReenterLifecycleOrMutateStagedFacts(string operation)
    {
        var owner = Owner(); var backing = Backing(owner); var request = Admission(owner);
        var tx = new OfflineReservationTransaction(backing) { FinancialMarker = true };
        var receipt = Participant.Stage(tx, request).Receipt!;
        var token = Prepare(tx, Admission(owner));
        Assert.True(tx.Commit(() => {
            Assert.Equal(OfflineTransactionLifecycle.Validating, tx.Lifecycle); Unchanged(backing);
            Assert.Throws<InvalidOperationException>(() => Attempt(tx, token, operation));
            Assert.Equal(OfflineTransactionLifecycle.Validating, tx.Lifecycle);
        }));
        Assert.Equal(OfflineTransactionLifecycle.Committed, tx.Lifecycle);
        Committed(backing, receipt); Replay(backing, receipt);
    }

    [Theory]
    [InlineData("commit")] [InlineData("rollback")]
    public void UncaughtReentrantValidationFailureAbortsWithoutPublication(string operation)
    {
        var owner = Owner(); var backing = Backing(owner); var request = Admission(owner);
        var tx = new OfflineReservationTransaction(backing) { FinancialMarker = true };
        var token = Prepare(tx, request); tx.Stage(token);
        Assert.Throws<InvalidOperationException>(() => tx.Commit(() => Attempt(tx, token, operation)));
        Assert.Equal(OfflineTransactionLifecycle.Aborted, tx.Lifecycle);
        Assert.Throws<InvalidOperationException>(() => tx.Commit());
        Unchanged(backing); RetryAndReplay(backing, request);
    }

    [Theory]
    [InlineData("commit")] [InlineData("rollback")] [InlineData("stage")] [InlineData("marker")]
    public void StagingCallbacksCannotPublishOrClosePartiallyMutatedTransaction(string operation)
    {
        var owner = Owner(); var backing = Backing(owner); var request = Admission(owner);
        var tx = new OfflineReservationTransaction(backing) { FinancialMarker = true };
        var token = Prepare(tx, request);
        tx.AfterStageMutation = point => {
            if (point != OfflineStageMutation.State) return;
            Assert.Equal(OfflineTransactionLifecycle.Staging, tx.Lifecycle);
            Assert.Throws<InvalidOperationException>(() => Attempt(tx, token, operation));
            Unchanged(backing);
        };
        var receipt = tx.Stage(token).Receipt!;
        Assert.Equal(OfflineTransactionLifecycle.Active, tx.Lifecycle);
        Assert.True(tx.Commit()); Committed(backing, receipt); Replay(backing, receipt);
    }

    [Fact]
    public void PublicationDetachesDictionariesFromRetainedProvisionalReferences()
    {
        var owner = Owner(); var backing = Backing(owner); var request = Admission(owner);
        var tx = new OfflineReservationTransaction(backing) { FinancialMarker = true };
        var receipt = Participant.Stage(tx, request).Receipt!;
        // Reflection only inspects aliasing; it is not an authentication/security boundary.
        var states = (Dictionary<Guid, ReservationAccountState>)typeof(OfflineReservationTransaction)
            .GetField("states", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(tx)!;
        var receipts = (Dictionary<Guid, ReservationStageReceipt>)typeof(OfflineReservationTransaction)
            .GetField("receipts", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(tx)!;
        Assert.True(tx.Commit()); Assert.NotSame(states, backing.States); Assert.NotSame(receipts, backing.Receipts);
        states.Clear(); receipts.Clear();
        Assert.Equal(OfflineTransactionLifecycle.Committed, tx.Lifecycle);
        Committed(backing, receipt); Replay(backing, receipt);
    }

    [Fact]
    public async Task ResolveSnapshotTakenBeforeClosureCannotAuthorizeLaterStaging()
    {
        var owner = Owner(); var backing = Backing(owner); var request = Admission(owner);
        using var observed = new ManualResetEventSlim(); using var resume = new ManualResetEventSlim();
        var tx = new OfflineReservationTransaction(backing) { AfterResolve = () => {
            observed.Set(); Assert.True(resume.Wait(Timeout)); } };
        var stage = Worker(() => Record.Exception(() => Participant.Stage(tx, request)));
        try { Assert.True(observed.Wait(Timeout)); Assert.True(tx.Commit()); }
        finally { resume.Set(); await stage.WaitAsync(Timeout); }
        Assert.IsType<InvalidOperationException>(await stage);
        Assert.Equal(OfflineTransactionLifecycle.Committed, tx.Lifecycle);
        Unchanged(backing); RetryAndReplay(backing, request);
    }

    [Fact]
    public void FenceChangedDuringValidationCannotPublish()
    {
        var owner = Owner(); var backing = Backing(owner); var request = Admission(owner);
        var tx = new OfflineReservationTransaction(backing) { FinancialMarker = true };
        Participant.Stage(tx, request);
        Assert.False(tx.Commit(() => backing.Fence++));
        Assert.Equal(OfflineTransactionLifecycle.Aborted, tx.Lifecycle);
        Unchanged(backing); RetryAndReplay(backing, request);
    }

    [Fact]
    public void CallbackCannotOverwriteAnIndependentlyCommittedNewAccountVersion()
    {
        var owner = Owner(); var backing = Backing(owner); var original = Admission(owner); var other = Admission(owner);
        var tx = new OfflineReservationTransaction(backing) { FinancialMarker = true };
        Participant.Stage(tx, original); ReservationStageReceipt? otherReceipt = null;
        // Deliberately violate the documented side-effect-free callback rule to test the final CAS guard.
        Assert.False(tx.Commit(() => {
            var independent = new OfflineReservationTransaction(backing) { FinancialMarker = true };
            otherReceipt = Participant.Stage(independent, other).Receipt;
            Assert.True(independent.Commit());
        }));
        Assert.Equal(OfflineTransactionLifecycle.Aborted, tx.Lifecycle);
        Assert.DoesNotContain(original.OperationId, backing.Receipts.Keys);
        Committed(backing, Assert.IsType<ReservationStageReceipt>(otherReceipt));
        var retry = new OfflineReservationTransaction(backing);
        var result = Participant.Stage(retry, original);
        Assert.Equal(ReservationStageStatus.Prepared, result.Status); Assert.True(retry.Commit());
        Assert.Equal(2, backing.Version); Assert.Equal(2, backing.States.Count); Assert.Equal(2, backing.Receipts.Count);
        Assert.Equal(Initial - original.Amounts - other.Amounts, backing.Available); Assert.True(backing.FinancialMarker);
        var replay = Participant.Stage(new OfflineReservationTransaction(backing), original);
        Assert.Equal(ReservationStageStatus.Replay, replay.Status); Assert.Same(result.Receipt, replay.Receipt);
        Conserves(backing);
    }

    [Theory]
    [InlineData("request")] [InlineData("owner")] [InlineData("fence")] [InlineData("domain")]
    [InlineData("amount")] [InlineData("capacity")] [InlineData("previous")]
    [InlineData("state")] [InlineData("receipt")] [InlineData("replay")]
    public void ValidatedFactoryNeverReturnsPreparationForInvalidOrCompletedInputs(string defect)
    {
        var owner = Owner(); var backing = Backing(owner); var request = Admission(owner);
        var tx = new OfflineReservationTransaction(backing); var token = Prepare(tx, request);
        var snapshot = tx.Resolve(request.Identity, request.OperationId); var fence = tx.WriterFence;
        switch (defect)
        {
            case "request": request = request with { OperationId = Guid.Empty }; break;
            case "owner": owner = Owner(); break;
            case "fence": fence++; break;
            case "domain": snapshot = snapshot with { AccountingDomain = Domain with { ProfileVersion = 2 } }; break;
            case "amount": request = request with { Amounts = new(new(-1), new(1), 1, 1) }; break;
            case "capacity": snapshot = snapshot with { Available = ReservationAmounts.Zero }; break;
            case "previous": snapshot = snapshot with { State = token.Next }; break;
            case "state":
                snapshot = snapshot with { State = token.Next with { Remaining = ReservationAmounts.Zero } };
                request = request with { Kind = ReservationChangeKind.Consume, ExpectedVersion = 1, ExpectedHead = request.OperationId };
                break;
            case "receipt": snapshot = snapshot with { Receipt = new(request with { Amounts = Amount(9) }, token.Next) }; break;
            case "replay": snapshot = snapshot with { Receipt = new(request, token.Next) }; break;
        }
        var factory = typeof(PreparedReservationChange).GetMethod("Prepare", BindingFlags.NonPublic | BindingFlags.Static)!;
        object?[] args = [owner, fence, AllowedDirections.Both, snapshot, request, null];
        var result = Assert.IsType<ReservationStageResult>(factory.Invoke(null, args));
        Assert.Equal(defect == "replay" ? ReservationStageStatus.Replay : defect == "receipt"
            ? ReservationStageStatus.Conflict : ReservationStageStatus.Rejected, result.Status);
        Assert.Null(args[5]); Unchanged(backing);
        var valid = Prepare(tx, Admission(backing.Owner));
        Assert.True(valid.IsValidFor(tx.Resolve(valid.Request.Identity, valid.Request.OperationId), backing.Owner, tx.WriterFence, tx.Directions));
    }
}
