using System.Numerics;
using TradeCore.Application.FinancialArithmetic;
using TradeCore.Application.FinancialArithmetic.Reservations;

namespace TradeCore.UnitTests;

public sealed class ReservationParticipationTests
{
    private static readonly Guid ProfileId = new("86e7c247-ab42-4631-a68b-07e1d3d67d02");
    private static readonly ReservationAccountingDomain Domain = new(ProfileId, 1, new string('A', 64));
    private static readonly ReservationParticipant Participant = new();
    private static ReservationAmounts Amount(long n) => new(new(n), new(n), n, n);
    private static ReservationOwner Owner() => new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
    private static ReservationChange Admission(ReservationOwner owner, long amount = 10) => new(Guid.NewGuid(),
        new(owner, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            new(Guid.NewGuid(), Guid.NewGuid()), ExposureDirection.Long, ReservationPositionMode.OneWay, null),
        new(Guid.NewGuid(), ProfileId, 1, new string('A', 64)), 0, Guid.Empty,
        ReservationChangeKind.Admit, Amount(amount));
    private static OfflineReservationBacking Backing(ReservationOwner owner, long ceiling = 100,
        AllowedDirections directions = AllowedDirections.Both, long parentRisk = 100) => new(owner, Amount(ceiling), directions, new(parentRisk), Domain);
    private static ReservationStageReceipt Admit(OfflineReservationBacking backing, ReservationChange c)
    {
        var tx = new OfflineReservationTransaction(backing);
        var result = Participant.Stage(tx, c);
        Assert.Equal(ReservationStageStatus.Prepared, result.Status);
        Assert.True(tx.Commit());
        return result.Receipt!;
    }
    private static ReservationChange Change(ReservationStageReceipt receipt, ReservationChangeKind kind, ReservationAmounts amount) =>
        receipt.Request with { OperationId = Guid.NewGuid(), Kind = kind, Amounts = amount,
            ExpectedVersion = receipt.Next.Version, ExpectedHead = receipt.Next.Head };

    [Theory]
    [InlineData(0)] [InlineData(1)] [InlineData(2)]
    public void CrossOwnerAccountAndVenueRejectedBeforeResolution(int field)
    {
        var owner = Owner(); var request = Admission(owner); var called = false;
        var changed = field switch { 0 => owner with { UserId = Guid.NewGuid() },
            1 => owner with { AccountId = Guid.NewGuid() }, _ => owner with { VenueAccountId = Guid.NewGuid() } };
        var tx = new OfflineReservationTransaction(Backing(owner)) { AfterResolve = () => called = true };
        var result = Participant.Stage(tx, request with { Identity = request.Identity with { Owner = changed } });
        Assert.Equal("ownership", result.Reason); Assert.False(called); tx.Rollback();
    }

    [Fact]
    public void ParticipantCannotCommitAndRollbackPublishesNeitherReceiptNorFinancialMarker()
    {
        Assert.Equal(new[] { "Stage" }, typeof(IReservationParticipant).GetMethods().Select(m => m.Name));
        Assert.DoesNotContain(typeof(ICallerOwnedReservationTransaction).GetMethods(), m =>
            m.Name.Contains("Commit") || m.Name.Contains("Save") || m.Name.Contains("Begin"));
        var owner = Owner(); var backing = Backing(owner); var request = Admission(owner);
        var tx = new OfflineReservationTransaction(backing) { FinancialMarker = true };
        Assert.Equal(ReservationStageStatus.Prepared, Participant.Stage(tx, request).Status);
        Assert.Empty(backing.States); Assert.Empty(backing.Receipts); Assert.False(backing.FinancialMarker);
        tx.Rollback();
        Assert.Empty(backing.States); Assert.Equal(Amount(100), backing.Available);
        Assert.Throws<InvalidOperationException>(() => Participant.Stage(tx, request));
        var retry = new OfflineReservationTransaction(backing) { FinancialMarker = true };
        Assert.Equal(ReservationStageStatus.Prepared, Participant.Stage(retry, request).Status);
        Assert.True(retry.Commit()); Assert.True(backing.FinancialMarker); Assert.Single(backing.Receipts);
    }

    [Fact]
    public void ReceiptFirstReplaySurvivesLaterVersionAndChangedCurrentDirectionPolicy()
    {
        var owner = Owner(); var backing = Backing(owner); var request = Admission(owner);
        var first = Admit(backing, request);
        var tx = new OfflineReservationTransaction(backing);
        Assert.Equal(ReservationStageStatus.Prepared, Participant.Stage(tx, Change(first, ReservationChangeKind.Consume, Amount(2))).Status);
        Assert.True(tx.Commit()); backing.Directions = AllowedDirections.ShortOnly;
        var replay = Participant.Stage(new OfflineReservationTransaction(backing), request);
        Assert.Equal(ReservationStageStatus.Replay, replay.Status); Assert.Same(first, replay.Receipt);
        Assert.Equal(2, backing.States[request.Identity.ReservationId].Version);
        Assert.Equal(Amount(2), backing.States[request.Identity.ReservationId].Consumed);
    }

    [Theory]
    [InlineData("amount")] [InlineData("epoch")] [InlineData("stage")] [InlineData("parent")]
    [InlineData("signal")] [InlineData("version")] [InlineData("head")]
    public void SameKeyChangedPayloadConflicts(string field)
    {
        var owner = Owner(); var backing = Backing(owner); var request = Admission(owner); Admit(backing, request);
        var changed = field switch {
            "amount" => request with { Amounts = Amount(9) }, "epoch" => request with { Epoch = request.Epoch with { EpochId = Guid.NewGuid() } },
            "stage" => request with { Identity = request.Identity with { StageId = Guid.NewGuid() } },
            "parent" => request with { Identity = request.Identity with { ParentTradeId = Guid.NewGuid() } },
            "signal" => request with { Identity = request.Identity with { Signal = new(Guid.NewGuid(), Guid.NewGuid()) } },
            "version" => request with { ExpectedVersion = 1 }, _ => request with { ExpectedHead = Guid.NewGuid() } };
        Assert.Equal(ReservationStageStatus.Conflict, Participant.Stage(new OfflineReservationTransaction(backing), changed).Status);
        Assert.Single(backing.Receipts); Assert.Equal(Amount(90), backing.Available);
    }

    [Theory]
    [InlineData(true)] [InlineData(false)]
    public void NewKeyStaleVersionOrHeadRejectsWithoutConsumption(bool version)
    {
        var owner = Owner(); var backing = Backing(owner); var receipt = Admit(backing, Admission(owner));
        var c = Change(receipt, ReservationChangeKind.Consume, Amount(1));
        c = version ? c with { ExpectedVersion = 0 } : c with { ExpectedHead = Guid.NewGuid() };
        Assert.Equal("version-or-head", Participant.Stage(new OfflineReservationTransaction(backing), c).Reason);
        Assert.Equal(receipt.Next, backing.States[c.Identity.ReservationId]);
    }

    [Theory]
    [InlineData(0)] [InlineData(1)] [InlineData(2)] [InlineData(3)]
    public void EveryEpochComponentPinned(int component)
    {
        var owner = Owner(); var backing = Backing(owner); var r = Admit(backing, Admission(owner));
        var epoch = component switch { 0 => r.Request.Epoch with { EpochId = Guid.NewGuid() },
            1 => r.Request.Epoch with { ProfileId = Guid.NewGuid() }, 2 => r.Request.Epoch with { ProfileVersion = 2 },
            _ => r.Request.Epoch with { ProfileHash = new string('B', 64) } };
        Assert.Equal("pinned-epoch", Participant.Stage(new OfflineReservationTransaction(backing),
            Change(r, ReservationChangeKind.Consume, Amount(1)) with { Epoch = epoch }).Reason);
    }

    [Fact]
    public void LifecycleConservesEachDimensionAndNeverRefundsConsumedWork()
    {
        var owner = Owner(); var backing = Backing(owner); var r = Admit(backing, Admission(owner));
        var consume = new OfflineReservationTransaction(backing);
        r = Participant.Stage(consume, Change(r, ReservationChangeKind.Consume, new(new(1), new(2), 3, 4))).Receipt!;
        Assert.True(consume.Commit());
        var release = new OfflineReservationTransaction(backing) { ReleaseAuthority = UnusedReleaseAuthority.ConfirmedFlat };
        r = Participant.Stage(release, Change(r, ReservationChangeKind.ReleaseUnused, r.Next.Remaining)).Receipt!;
        Assert.True(release.Commit());
        Assert.Equal(ReservationAmounts.Zero, r.Next.Remaining);
        Assert.Equal(r.Next.Granted, r.Next.Consumed + r.Next.Released);
        Assert.Equal(new ReservationAmounts(new(99), new(98), 97, 96), backing.Available);
    }

    [Theory]
    [InlineData(false)] [InlineData(true)]
    public void UnknownCancellationAndLiveExposureCannotReleaseProtection(bool confirmed)
    {
        var owner = Owner(); var backing = Backing(owner); var r = Admit(backing, Admission(owner));
        var tx = new OfflineReservationTransaction(backing) { HasDependentExposure = true,
            ReleaseAuthority = confirmed ? UnusedReleaseAuthority.ConfirmedEntryRemainder : UnusedReleaseAuthority.None };
        Assert.Equal(confirmed ? "dependent-close-obligation" : "unconfirmed-release",
            Participant.Stage(tx, Change(r, ReservationChangeKind.ReleaseUnused, Amount(1))).Reason);
        Assert.Same(r.Next, backing.States[r.Request.Identity.ReservationId]);
        if (confirmed) Assert.Equal(ReservationStageStatus.Prepared,
            Participant.Stage(tx, Change(r, ReservationChangeKind.ReleaseUnused, new(new(1), new(1), 1, 0))).Status);
        tx.Rollback();
    }

    [Theory]
    [InlineData(ReservationChangeKind.Grow)] [InlineData(ReservationChangeKind.ReplaceEpoch)]
    public void UncertifiedGrowthOrReplacementPreservesOldCloseEpoch(ReservationChangeKind kind)
    {
        var owner = Owner(); var backing = Backing(owner); var r = Admit(backing, Admission(owner));
        Assert.Equal("unsupported-certified-successor", Participant.Stage(new OfflineReservationTransaction(backing),
            Change(r, kind, Amount(1))).Reason);
        Assert.Same(r.Next, backing.States[r.Request.Identity.ReservationId]); Assert.Equal(Amount(90), backing.Available);
    }

    [Theory]
    [InlineData("signal")] [InlineData("stage")] [InlineData("instrument")] [InlineData("parent")]
    public void IndependentIdentityAndOneWayConflictsCannotBeSilentlyMerged(string conflict)
    {
        var owner = Owner(); var backing = Backing(owner); var a = Admission(owner); Admit(backing, a);
        var b = Admission(owner);
        b = b with { Identity = conflict switch {
            "signal" => b.Identity with { Signal = a.Identity.Signal },
            "stage" => b.Identity with { StageId = a.Identity.StageId },
            "instrument" => b.Identity with { InstrumentId = a.Identity.InstrumentId },
            _ => b.Identity with { ParentTradeId = a.Identity.ParentTradeId } } };
        Assert.Equal(ReservationStageStatus.Rejected, Participant.Stage(new OfflineReservationTransaction(backing), b).Status);
        Assert.Single(backing.States); Assert.Equal(Amount(90), backing.Available);
    }

    [Fact]
    public void IndependentParentsAndStagesShareAccountCeilingWithoutFreshFullBudgets()
    {
        var owner = Owner(); var backing = Backing(owner, 20); var a = Admission(owner, 8); Admit(backing, a);
        var stage = Admission(owner, 7) with { Identity = a.Identity with { StageId = Guid.NewGuid(), ReservationId = Guid.NewGuid() } };
        Admit(backing, stage); Admit(backing, Admission(owner, 5));
        Assert.Equal(ReservationAmounts.Zero, backing.Available); Assert.Equal(3, backing.States.Count);
        Assert.Equal("aggregate-capacity", Participant.Stage(new OfflineReservationTransaction(backing), Admission(owner, 1)).Reason);
    }

    [Fact]
    public void ParentBudgetCountsConsumedAndPendingStagesEvenWithSpareAccountCapacity()
    {
        var owner = Owner(); var backing = Backing(owner, parentRisk: 10); var a = Admission(owner, 8);
        var r = Admit(backing, a);
        var tx = new OfflineReservationTransaction(backing);
        Assert.Equal(ReservationStageStatus.Prepared, Participant.Stage(tx, Change(r, ReservationChangeKind.Consume, Amount(3))).Status);
        Assert.True(tx.Commit());
        var second = Admission(owner, 3) with { Identity = a.Identity with { StageId = Guid.NewGuid(), ReservationId = Guid.NewGuid() } };
        Assert.Equal("parent-risk", Participant.Stage(new OfflineReservationTransaction(backing), second).Reason);
        Assert.Equal(Amount(92), backing.Available); Assert.Single(backing.States);
    }

    [Fact]
    public void ReleasedAllocationDoesNotAutomaticallyBecomeASecondStageBudget()
    {
        var owner = Owner(); var backing = Backing(owner, parentRisk: 10); var a = Admission(owner, 8);
        var r = Admit(backing, a);
        var tx = new OfflineReservationTransaction(backing) { ReleaseAuthority = UnusedReleaseAuthority.ConfirmedEntryRemainder };
        Assert.Equal(ReservationStageStatus.Prepared, Participant.Stage(tx,
            Change(r, ReservationChangeKind.ReleaseUnused, new(new(0), new(2), 0, 0))).Status);
        Assert.True(tx.Commit()); Assert.Equal(new BigInteger(94), backing.Available.Risk.Value);
        var stage = Admission(owner, 3) with { Identity = a.Identity with { StageId = Guid.NewGuid(), ReservationId = Guid.NewGuid() } };
        Assert.Equal("parent-risk", Participant.Stage(new OfflineReservationTransaction(backing), stage).Reason);
        Assert.Single(backing.States);
    }

    [Theory]
    [InlineData(ReservationChangeKind.Consume)]
    [InlineData(ReservationChangeKind.ReleaseUnused)]
    public void TightenedParentGateCannotBlockExistingConsumptionOrAuthorizedRelease(ReservationChangeKind kind)
    {
        var owner = Owner(); var backing = Backing(owner); var a = Admission(owner); var r = Admit(backing, a);
        backing.ParentRiskCeiling = new(1); // caller's current growth gate; pinned epoch is unchanged
        var tx = new OfflineReservationTransaction(backing) { ReleaseAuthority = UnusedReleaseAuthority.ConfirmedFlat };
        Assert.Equal(ReservationStageStatus.Prepared, Participant.Stage(tx, Change(r, kind, Amount(1))).Status);
        Assert.True(tx.Commit());
        var stage = Admission(owner, 1) with { Identity = a.Identity with { StageId = Guid.NewGuid(), ReservationId = Guid.NewGuid() } };
        Assert.Equal("parent-risk", Participant.Stage(new OfflineReservationTransaction(backing), stage).Reason);
    }

    [Fact]
    public void BothDirectionsAllowsOppositeDirectionsOnDifferentOneWayInstruments()
    {
        var owner = Owner(); var backing = Backing(owner); var a = Admission(owner); var b = Admission(owner);
        b = b with { Identity = b.Identity with { Direction = ExposureDirection.Short } };
        Admit(backing, a); Admit(backing, b);
        Assert.Equal(2, backing.States.Count); Assert.Equal(Amount(80), backing.Available);
        Assert.NotEqual(a.Identity.ParentTradeId, b.Identity.ParentTradeId);
        Assert.NotEqual(a.Identity.InstrumentId, b.Identity.InstrumentId);
    }

    [Theory]
    [InlineData(AllowedDirections.LongOnly, ExposureDirection.Short)]
    [InlineData(AllowedDirections.ShortOnly, ExposureDirection.Long)]
    public void DirectionGateOnlyAppliesToNewExposure(AllowedDirections directions, ExposureDirection disallowed)
    {
        var owner = Owner(); var backing = Backing(owner); var a = Admission(owner) with { Identity = Admission(owner).Identity with { Direction = disallowed } };
        var r = Admit(backing, a); backing.Directions = directions;
        Assert.Equal("direction", Participant.Stage(new OfflineReservationTransaction(backing), Admission(owner) with {
            Identity = Admission(owner).Identity with { Direction = disallowed } }).Reason);
        Assert.Equal(ReservationStageStatus.Prepared, Participant.Stage(new OfflineReservationTransaction(backing),
            Change(r, ReservationChangeKind.Consume, Amount(1))).Status);
    }

    [Theory]
    [InlineData(false)] [InlineData(true)]
    public void FenceChangePreventsStagingOrPublication(bool afterStage)
    {
        var owner = Owner(); var backing = Backing(owner); var tx = new OfflineReservationTransaction(backing);
        if (afterStage) Assert.Equal(ReservationStageStatus.Prepared, Participant.Stage(tx, Admission(owner)).Status);
        backing.Fence++;
        if (afterStage) Assert.False(tx.Commit());
        else Assert.Equal("stale-writer", Participant.Stage(tx, Admission(owner)).Reason);
        Assert.Empty(backing.Receipts); Assert.Equal(Amount(100), backing.Available);
    }

    [Fact]
    public async Task ConcurrentIndependentSignalsCannotPledgeSameRemainingCapacity()
    {
        var owner = Owner(); var backing = Backing(owner, 10);
        var a = new OfflineReservationTransaction(backing); var b = new OfflineReservationTransaction(backing);
        Assert.Equal(ReservationStageStatus.Prepared, Participant.Stage(a, Admission(owner, 8)).Status);
        Assert.Equal(ReservationStageStatus.Prepared, Participant.Stage(b, Admission(owner, 8)).Status);
        using var barrier = new Barrier(2);
        Task<bool> Publish(OfflineReservationTransaction tx) => Task.Factory.StartNew(() => {
            Assert.True(barrier.SignalAndWait(TimeSpan.FromSeconds(10))); return tx.Commit();
        }, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
        var outcomes = await Task.WhenAll(Publish(a), Publish(b)).WaitAsync(TimeSpan.FromSeconds(20));
        Assert.Single(outcomes, won => won); Assert.Single(backing.States); Assert.Equal(Amount(2), backing.Available);
        Assert.Equal("aggregate-capacity", Participant.Stage(new OfflineReservationTransaction(backing), Admission(owner, 8)).Reason);
    }

    [Fact]
    public void CommitConflictRetryWithOriginalKeyReturnsOneCommittedReceipt()
    {
        var owner = Owner(); var backing = Backing(owner); var c = Admission(owner);
        var a = new OfflineReservationTransaction(backing); var b = new OfflineReservationTransaction(backing);
        Participant.Stage(a, c); Participant.Stage(b, c);
        Assert.True(a.Commit()); Assert.False(b.Commit());
        Assert.Equal(ReservationStageStatus.Replay, Participant.Stage(new OfflineReservationTransaction(backing), c).Status);
        Assert.Single(backing.Receipts); Assert.Equal(Amount(90), backing.Available);
    }

    [Theory]
    [InlineData(false)] [InlineData(true)]
    public void StageRechecksReceiptBeforeCasWhenSnapshotBecomesStale(bool changedPayload)
    {
        var owner = Owner(); var backing = Backing(owner); var request = Admission(owner);
        var tx = new OfflineReservationTransaction(backing);
        tx.AfterResolve = () => {
            tx.AfterResolve = null;
            Assert.Equal(ReservationStageStatus.Prepared, Participant.Stage(tx,
                changedPayload ? request with { Amounts = Amount(9) } : request).Status);
        };
        var result = Participant.Stage(tx, request);
        Assert.Equal(changedPayload ? ReservationStageStatus.Conflict : ReservationStageStatus.Replay, result.Status);
        Assert.True(tx.Commit()); Assert.Single(backing.Receipts);
        Assert.Equal(Amount(changedPayload ? 91 : 90), backing.Available);
    }

    [Theory]
    [InlineData(false)] [InlineData(true)]
    public void HedgeOrImplicitLegCannotEnterOneWaySlice(bool hedge)
    {
        var owner = Owner(); var backing = Backing(owner); var c = Admission(owner);
        c = c with { Identity = hedge ? c.Identity with { PositionMode = ReservationPositionMode.Hedge, LegId = Guid.NewGuid() }
            : c.Identity with { LegId = Guid.NewGuid() } };
        Assert.Equal("unsupported-position-mode", Participant.Stage(new OfflineReservationTransaction(backing), c).Reason);
        Assert.Empty(backing.States);
    }

    [Fact]
    public void BeyondDecimalAmountsConserveExactlyWithoutDimensionConversion()
    {
        var owner = Owner(); var wide = BigInteger.Pow(10, 60) + 7;
        var amounts = new ReservationAmounts(new(wide), new(wide + 1), wide + 2, wide + 3);
        var backing = new OfflineReservationBacking(owner, amounts, AllowedDirections.Both, new(wide + 1), Domain);
        var c = Admission(owner) with { Amounts = amounts };
        var r = Admit(backing, c);
        Assert.Equal(ReservationAmounts.Zero, backing.Available);
        var tx = new OfflineReservationTransaction(backing) { ReleaseAuthority = UnusedReleaseAuthority.ConfirmedFlat };
        r = Participant.Stage(tx, Change(r, ReservationChangeKind.ReleaseUnused, amounts)).Receipt!;
        Assert.True(tx.Commit()); Assert.Equal(amounts, backing.Available);
        Assert.Equal(r.Next.Granted, r.Next.Consumed + r.Next.Released + r.Next.Remaining);
    }

    [Theory]
    [InlineData("negative")] [InlineData("zero")] [InlineData("id")] [InlineData("profile")]
    [InlineData("action")] [InlineData("excess")]
    public void MalformedOrExcessObligationsCannotMutateState(string defect)
    {
        var owner = Owner(); var backing = Backing(owner); var c = Admission(owner);
        c = defect switch { "negative" => c with { Amounts = new(new(-1), new(1), 1, 1) },
            "zero" => c with { Amounts = ReservationAmounts.Zero }, "id" => c with { OperationId = Guid.Empty },
            "profile" => c with { Epoch = c.Epoch with { ProfileHash = "not-a-profile" } },
            "action" => c with { Kind = (ReservationChangeKind)99 }, _ => c with { Amounts = Amount(101) } };
        Assert.Equal(ReservationStageStatus.Rejected, Participant.Stage(new OfflineReservationTransaction(backing), c).Status);
        Assert.Empty(backing.Receipts); Assert.Equal(Amount(100), backing.Available);
    }
}
