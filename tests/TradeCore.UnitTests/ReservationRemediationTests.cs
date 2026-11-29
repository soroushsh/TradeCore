using System.Numerics;
using System.Reflection;
using TradeCore.Application.FinancialArithmetic;
using TradeCore.Application.FinancialArithmetic.Reservations;

namespace TradeCore.UnitTests;

public sealed class ReservationRemediationTests
{
    private static readonly Guid ProfileId = new("1b7e527f-ea5d-47ab-ae18-ac66b24635ac");
    private static readonly ReservationAccountingDomain Domain = new(ProfileId, 1, new string('A', 64));
    private static readonly ReservationParticipant Participant = new();
    private static ReservationAmounts Amount(long n) => new(new(n), new(n), n, n);
    private static ReservationOwner Owner() => new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
    private static ReservationChange Admission(ReservationOwner owner) => new(Guid.NewGuid(),
        new(owner, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            new(Guid.NewGuid(), Guid.NewGuid()), ExposureDirection.Long, ReservationPositionMode.OneWay, null),
        new(Guid.NewGuid(), ProfileId, 1, new string('A', 64)), 0, Guid.Empty,
        ReservationChangeKind.Admit, Amount(10));
    private static OfflineReservationBacking Backing(ReservationOwner owner) =>
        new(owner, Amount(100), AllowedDirections.Both, new(100), Domain);
    private static ReservationChange Change(ReservationStageReceipt receipt, ReservationChangeKind kind) =>
        receipt.Request with { OperationId = Guid.NewGuid(), Kind = kind, Amounts = Amount(2),
            ExpectedVersion = receipt.Next.Version, ExpectedHead = receipt.Next.Head };
    private static ReservationStageReceipt Commit(OfflineReservationBacking backing, ReservationChange request)
    {
        var tx = new OfflineReservationTransaction(backing) { ReleaseAuthority = UnusedReleaseAuthority.ConfirmedFlat };
        var result = Participant.Stage(tx, request);
        Assert.Equal(ReservationStageStatus.Prepared, result.Status); Assert.True(tx.Commit());
        return result.Receipt!;
    }

    // Only captures a genuinely evaluated preparation; the caller still controls staging/publication.
    private sealed class Capture(ICallerOwnedReservationTransaction inner) : ICallerOwnedReservationTransaction
    {
        public ReservationOwner Owner => inner.Owner;
        public BigInteger WriterFence => inner.WriterFence;
        public AllowedDirections Directions => inner.Directions;
        public PreparedReservationChange? Prepared { get; private set; }
        public ReservationTransactionSnapshot Resolve(ReservationIdentity identity, Guid operationId) => inner.Resolve(identity, operationId);
        public ReservationStageResult Stage(PreparedReservationChange change)
        { Prepared = change; return new(ReservationStageStatus.Prepared, "captured-only"); }
    }

    private static PreparedReservationChange Prepare(OfflineReservationTransaction tx, ReservationChange request)
    {
        var capture = new Capture(tx);
        Assert.Equal(ReservationStageStatus.Prepared, Participant.Stage(capture, request).Status);
        return Assert.IsType<PreparedReservationChange>(capture.Prepared);
    }

    // Deliberately bypass the PUBLIC API for defense-in-depth probes. Ordinary callers cannot do this.
    private static PreparedReservationChange Forge(ReservationChange request, ReservationTransactionSnapshot snapshot,
        ReservationAccountState next, ReservationAmounts delta) =>
        (PreparedReservationChange)typeof(PreparedReservationChange).GetConstructors(BindingFlags.Instance | BindingFlags.NonPublic)
            .Single().Invoke([request, snapshot, next, delta]);

    private static void Conserves(OfflineReservationBacking backing)
    {
        Assert.All(backing.States.Values, s => {
            Assert.Equal(s.Granted, s.Remaining + s.Consumed + s.Released);
            Assert.True(s.Remaining.IsNonnegative && s.Consumed.IsNonnegative && s.Released.IsNonnegative);
        });
        var obligated = backing.States.Values.Aggregate(ReservationAmounts.Zero, (sum, s) => sum + s.Remaining + s.Consumed);
        Assert.Equal(Amount(100), backing.Available + obligated);
        Assert.All(backing.Receipts.Values, r => {
            Assert.Equal(r.Request.Identity, r.Next.Identity); Assert.Equal(r.Request.Epoch, r.Next.Epoch);
            Assert.Equal(r.Request.OperationId, r.Next.Head);
        });
    }

    [Fact]
    public void ForgedPositiveAvailabilityDeltaMustNotPublish()
    {
        var owner = Owner(); var request = Admission(owner);
        var backing = Backing(owner);
        var tx = new OfflineReservationTransaction(backing);
        Assert.True(typeof(PreparedReservationChange).IsSealed);
        Assert.Empty(typeof(PreparedReservationChange).GetConstructors());
        Assert.All(typeof(PreparedReservationChange).GetProperties(), p => Assert.Null(p.SetMethod));
        Assert.DoesNotContain(typeof(PreparedReservationChange).GetMethods(), m => m.Name.Contains("Clone"));
        var valid = Prepare(tx, request);
        var forged = Forge(request, tx.Resolve(request.Identity, request.OperationId), valid.Next, Amount(100));
        Assert.Equal("preparation-integrity", tx.Stage(forged).Reason);
        Assert.True(tx.Commit());
        Assert.Equal(Amount(100), backing.Available);
        Assert.Empty(backing.States); Assert.Empty(backing.Receipts);
    }

    [Fact]
    public void DifferentProfileCannotShareOpaqueAggregateUnits()
    {
        var owner = Owner(); var first = Admission(owner); var second = Admission(owner);
        second = second with { Epoch = second.Epoch with { ProfileId = Guid.NewGuid() } };
        var backing = Backing(owner);
        var tx = new OfflineReservationTransaction(backing);
        Assert.Equal(ReservationStageStatus.Prepared, new ReservationParticipant().Stage(tx, first).Status);
        Assert.True(tx.Commit());
        tx = new OfflineReservationTransaction(backing);
        Assert.Equal(ReservationStageStatus.Rejected, new ReservationParticipant().Stage(tx, second).Status);
        tx.Commit();
        Assert.Equal(Amount(90), backing.Available); Assert.Single(backing.States); Assert.Single(backing.Receipts);
    }

    [Theory]
    [InlineData("request")] [InlineData("identity")] [InlineData("epoch")] [InlineData("version")]
    [InlineData("head")] [InlineData("grant")] [InlineData("remaining")] [InlineData("consumed")]
    [InlineData("released")] [InlineData("margin-delta")] [InlineData("risk-delta")]
    [InlineData("logical-delta")] [InlineData("protected-delta")]
    public void StagingRecomputesRequestNextAndEachResourceDelta(string defect)
    {
        var owner = Owner(); var request = Admission(owner); var backing = Backing(owner);
        var tx = new OfflineReservationTransaction(backing); var valid = Prepare(tx, request);
        var next = valid.Next; var delta = valid.AvailableDelta; var forgedRequest = request;
        switch (defect)
        {
            case "request": forgedRequest = request with { Amounts = Amount(9) }; break;
            case "identity": next = next with { Identity = Admission(owner).Identity }; break;
            case "epoch": next = next with { Epoch = next.Epoch with { EpochId = Guid.NewGuid() } }; break;
            case "version": next = next with { Version = 2 }; break;
            case "head": next = next with { Head = Guid.NewGuid() }; break;
            case "grant": next = next with { Granted = Amount(11), Remaining = Amount(11) }; break;
            case "remaining": next = next with { Remaining = Amount(9) }; break;
            case "consumed": next = next with { Remaining = Amount(9), Consumed = Amount(1) }; break;
            case "released": next = next with { Remaining = Amount(9), Released = Amount(1) }; break;
            case "margin-delta": delta = delta with { Margin = new(100) }; break;
            case "risk-delta": delta = delta with { Risk = new(100) }; break;
            case "logical-delta": delta = delta with { Logical = 100 }; break;
            case "protected-delta": delta = delta with { ProtectedClose = 100 }; break;
        }
        var forged = Forge(forgedRequest, tx.Resolve(request.Identity, request.OperationId), next, delta);
        Assert.Equal("preparation-integrity", tx.Stage(forged).Reason);
        Assert.True(tx.Commit()); Assert.Empty(backing.States); Assert.Empty(backing.Receipts);
        Conserves(backing);
    }

    [Theory]
    [InlineData("previous")] [InlineData("aggregate")]
    [InlineData("fence")] [InlineData("domain")] [InlineData("owner")] [InlineData("policy")]
    public void PreparationIsBoundToCurrentCoherentFacts(string changed)
    {
        var owner = Owner(); var backing = Backing(owner); var request = Admission(owner);
        var tx = new OfflineReservationTransaction(backing); var token = Prepare(tx, request);
        var snapshot = tx.Resolve(request.Identity, request.OperationId);
        var fence = tx.WriterFence; var directions = tx.Directions;
        switch (changed)
        {
            case "previous": snapshot = snapshot with { State = token.Next }; break;
            case "aggregate": snapshot = snapshot with { AggregateVersion = snapshot.AggregateVersion + 1 }; break;
            case "fence": fence++; break;
            case "domain": snapshot = snapshot with { AccountingDomain = Domain with { ProfileVersion = 2 } }; break;
            case "owner": owner = Owner(); break;
            case "policy": directions = AllowedDirections.ShortOnly; break;
        }
        Assert.False(token.IsValidFor(snapshot, owner, fence, directions));
        Assert.Empty(backing.Receipts); Conserves(backing);
    }

    [Fact]
    public void StagingRejectsChangedPreviousEvenWithSameVersionAndHead()
    {
        var owner = Owner(); var backing = Backing(owner); var receipt = Commit(backing, Admission(owner));
        var request = Change(receipt, ReservationChangeKind.Consume);
        var captured = Prepare(new OfflineReservationTransaction(backing), request);
        backing.States[request.Identity.ReservationId] = receipt.Next with { Remaining = Amount(9), Consumed = Amount(1) };
        var tx = new OfflineReservationTransaction(backing);
        Assert.Equal("preparation-integrity", tx.Stage(captured).Reason);
        Assert.True(tx.Commit()); Assert.Single(backing.Receipts); Conserves(backing);
    }

    [Theory]
    [InlineData("id")] [InlineData("version")] [InlineData("hash")] [InlineData("all")]
    public void IncompatibleProfileAdmissionsDoNotChangeAnyCommittedFact(string component)
    {
        var owner = Owner(); var backing = Backing(owner); var receipt = Commit(backing, Admission(owner));
        var second = Admission(owner);
        second = second with { Epoch = component switch {
            "id" => second.Epoch with { ProfileId = Guid.NewGuid() },
            "version" => second.Epoch with { ProfileVersion = 2 },
            "hash" => second.Epoch with { ProfileHash = new string('B', 64) },
            _ => new(Guid.NewGuid(), Guid.NewGuid(), 2, new string('B', 64)) } };
        var version = backing.Version; var tx = new OfflineReservationTransaction(backing);
        Assert.Equal("accounting-domain", Participant.Stage(tx, second).Reason); Assert.True(tx.Commit());
        Assert.Equal(version, backing.Version); Assert.Equal(Amount(90), backing.Available);
        Assert.Same(receipt.Next, Assert.Single(backing.States).Value);
        Assert.Same(receipt, Assert.Single(backing.Receipts).Value); Conserves(backing);
    }

    [Fact]
    public void EqualProfileRevisionWithDistinctEpochsSharesOnlyCompatibleUnits()
    {
        var owner = Owner(); var backing = Backing(owner);
        var first = Commit(backing, Admission(owner)); var second = Commit(backing, Admission(owner));
        Assert.NotEqual(first.Request.Epoch.EpochId, second.Request.Epoch.EpochId);
        Assert.NotSame(first.Request.Epoch, second.Request.Epoch);
        Assert.Equal(Amount(80), backing.Available);
        var consumed = Commit(backing, Change(first, ReservationChangeKind.Consume));
        var released = Commit(backing, Change(second, ReservationChangeKind.ReleaseUnused));
        Assert.Equal(Amount(82), backing.Available);
        foreach (var r in new[] { first, second, consumed, released })
        {
            var tx = new OfflineReservationTransaction(backing);
            var replay = Participant.Stage(tx, r.Request);
            Assert.Equal(ReservationStageStatus.Replay, replay.Status); Assert.Same(r, replay.Receipt);
            Assert.True(tx.Commit());
        }
        Assert.Equal(4, backing.Receipts.Count); Conserves(backing);
    }

    [Theory]
    [InlineData(ReservationChangeKind.Admit, 0)] [InlineData(ReservationChangeKind.Admit, 1)] [InlineData(ReservationChangeKind.Admit, 2)]
    [InlineData(ReservationChangeKind.Consume, 0)] [InlineData(ReservationChangeKind.Consume, 1)] [InlineData(ReservationChangeKind.Consume, 2)]
    [InlineData(ReservationChangeKind.ReleaseUnused, 0)] [InlineData(ReservationChangeKind.ReleaseUnused, 1)] [InlineData(ReservationChangeKind.ReleaseUnused, 2)]
    public void ExceptionAfterProvisionalMutationMakesEntireCallerUnpublishable(ReservationChangeKind kind, int point)
    {
        var owner = Owner(); var backing = Backing(owner); var request = Admission(owner);
        if (kind != ReservationChangeKind.Admit) request = Change(Commit(backing, request), kind);
        var version = backing.Version; var before = backing.Available;
        var states = new Dictionary<Guid, ReservationAccountState>(backing.States);
        var receipts = new Dictionary<Guid, ReservationStageReceipt>(backing.Receipts);
        var tx = new OfflineReservationTransaction(backing) { ReleaseAuthority = UnusedReleaseAuthority.ConfirmedFlat, FinancialMarker = true };
        // An earlier successful participant/stage must also be discarded with the later fault.
        var earlier = Admission(owner);
        Assert.Equal(ReservationStageStatus.Prepared, Participant.Stage(tx, earlier).Status);
        var injected = new InvalidOperationException("injected-after-" + point);
        tx.AfterStageMutation = phase => { if ((int)phase == point) throw injected; };
        Assert.Same(injected, Assert.Throws<InvalidOperationException>(() => Participant.Stage(tx, request)));
        Assert.Throws<InvalidOperationException>(() => Participant.Stage(tx, request));
        Assert.False(tx.Commit()); // Catching the exception cannot publish partial local dictionaries.
        Assert.Equal(version, backing.Version); Assert.Equal(before, backing.Available);
        Assert.Equal(states, backing.States); Assert.Equal(receipts, backing.Receipts); Assert.False(backing.FinancialMarker);
        Assert.DoesNotContain(request.OperationId, backing.Receipts.Keys);
        Assert.DoesNotContain(earlier.OperationId, backing.Receipts.Keys);
        var retried = Commit(backing, request);
        Assert.Equal(request, retried.Request);
        var replay = Participant.Stage(new OfflineReservationTransaction(backing), request);
        Assert.Equal(ReservationStageStatus.Replay, replay.Status); Assert.Same(retried, replay.Receipt);
        Assert.Equal(receipts.Count + 1, backing.Receipts.Count); Conserves(backing);
    }

    private sealed class OfflineFinancialParticipant(bool fail)
    {
        internal void Stage(OfflineReservationTransaction tx) => tx.FinancialMarker = true;
        internal void Validate() { if (fail) throw new InvalidOperationException("other-participant-failed"); }
    }

    [Theory]
    [InlineData(ReservationChangeKind.Admit)] [InlineData(ReservationChangeKind.Consume)] [InlineData(ReservationChangeKind.ReleaseUnused)]
    public void AnotherParticipantFailurePreventsAllPublicationAndAllowsFreshRetry(ReservationChangeKind kind)
    {
        var owner = Owner(); var backing = Backing(owner); var request = Admission(owner);
        if (kind != ReservationChangeKind.Admit) request = Change(Commit(backing, request), kind);
        var before = backing.Available; var version = backing.Version;
        var states = new Dictionary<Guid, ReservationAccountState>(backing.States);
        var receipts = new Dictionary<Guid, ReservationStageReceipt>(backing.Receipts);
        var tx = new OfflineReservationTransaction(backing) { ReleaseAuthority = UnusedReleaseAuthority.ConfirmedFlat };
        var provisional = Participant.Stage(tx, request);
        Assert.Equal(ReservationStageStatus.Prepared, provisional.Status); Assert.NotNull(provisional.Receipt);
        var other = new OfflineFinancialParticipant(true); other.Stage(tx);
        Assert.Equal("other-participant-failed", Assert.Throws<InvalidOperationException>(() => tx.Commit(other.Validate)).Message);
        Assert.Throws<InvalidOperationException>(() => tx.Commit());
        Assert.Equal(before, backing.Available); Assert.Equal(version, backing.Version);
        Assert.Equal(states, backing.States); Assert.Equal(receipts, backing.Receipts); Assert.False(backing.FinancialMarker);
        tx = new OfflineReservationTransaction(backing) { ReleaseAuthority = UnusedReleaseAuthority.ConfirmedFlat };
        var retried = Participant.Stage(tx, request); other = new OfflineFinancialParticipant(false); other.Stage(tx);
        Assert.Equal(ReservationStageStatus.Prepared, retried.Status); Assert.True(tx.Commit(other.Validate));
        Assert.True(backing.FinancialMarker); Assert.NotSame(provisional.Receipt, retried.Receipt);
        var replay = Participant.Stage(new OfflineReservationTransaction(backing), request);
        Assert.Equal(ReservationStageStatus.Replay, replay.Status); Assert.Same(retried.Receipt, replay.Receipt);
        Assert.Equal(receipts.Count + 1, backing.Receipts.Count); Conserves(backing);
    }
}
