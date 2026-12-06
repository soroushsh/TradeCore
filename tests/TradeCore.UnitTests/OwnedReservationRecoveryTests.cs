using System.Collections.Immutable;
using System.Numerics;
using TradeCore.Application.FinancialArithmetic;
using TradeCore.Application.FinancialArithmetic.Capacity;
using TradeCore.Application.FinancialArithmetic.Reservations;

namespace TradeCore.UnitTests;

public sealed class OwnedReservationRecoveryTests
{
    private sealed record Fixture(OwnedRecoveryImage Image, OwnedRecoveryExpectation Trusted, ImmutableArray<CapacityProfile> Profiles);
    private static Guid Id(int n) => new(n, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10);
    private static ReservationAmounts Amount(int n, int close = 0) => new(new(n), new(n + 1), n + 2, close);

    private static Fixture Build(int events = 2, int oracleRecords = 1, CapacityProfile? customProfile = null)
    {
        var p = customProfile ?? CapacityTestData.Profile();
        var domain = new ReservationAccountingDomain(Id(10), p.Version, p.Hash);
        var identity = new ReservationIdentity(new(Id(1), Id(2), Id(3)), Id(4), Id(5), Id(6), Id(7),
            new(Id(8), Id(9)), ExposureDirection.Long, ReservationPositionMode.OneWay, null);
        var epoch = new ReservationEpoch(Id(11), domain.ProfileId, p.Version, p.Hash);
        var origin = new ReservationAccountState(identity, epoch, 1, Id(12), Amount(1000, 40),
            Amount(1000, 40), ReservationAmounts.Zero, ReservationAmounts.Zero);
        var changes = ImmutableArray.CreateBuilder<OwnedRecoveryEvent>();
        var receipts = ImmutableArray.CreateBuilder<ReservationStageReceipt>();
        var effects = ImmutableArray.CreateBuilder<OwnedRecoveryEffect>();
        var current = origin;
        for (var i = 0; i < events; i++)
        {
            var kind = i % 2 == 0 ? ReservationChangeKind.Consume : ReservationChangeKind.ReleaseUnused;
            var a = new ReservationAmounts(new(1), new(1), 1, 0);
            var change = new ReservationChange(Id(100 + i), identity, epoch, current.Version, current.Head, kind, a);
            var snapshot = new ReservationTransactionSnapshot(current, null, Amount(2000, 80), domain,
                i, 1, true, UnusedReleaseAuthority.ConfirmedEntryRemainder, new(2000));
            var next = current with
            {
                Version = current.Version + 1,
                Head = change.OperationId,
                Remaining = current.Remaining - a,
                Consumed = kind == ReservationChangeKind.Consume ? current.Consumed + a : current.Consumed,
                Released = kind == ReservationChangeKind.ReleaseUnused ? current.Released + a : current.Released
            };
            changes.Add(new(change, snapshot, 1, AllowedDirections.Both));
            receipts.Add(new(change, next));
            effects.Add(new(change.OperationId, identity, epoch, current.Version, current.Head, next.Version,
                next.Head, current, next, kind == ReservationChangeKind.ReleaseUnused ? a : ReservationAmounts.Zero));
            current = next;
        }
        var payload = new OwnedRecoveryPayload(OwnedReservationRecovery.Grammar, p.Id, p.Version, domain, origin,
            changes.ToImmutable(), receipts.ToImmutable(), effects.ToImmutable());
        var profiles = ImmutableArray.Create(p);
        var evidence = OwnedReservationRecovery.CreateEvidence(payload, profiles);
        var envelope = CapacityTestData.Envelope(quantity: Math.Max(12, oracleRecords + 1));
        var admitted = CapacityTestData.Admit(p, envelope);
        var registry = new CapacityProfileRegistry(profiles);
        var store = new DeterministicReservationJournal(new(128));
        var coordinator = new ReservationCoordinator(store, registry);
        Assert.True(coordinator.Initialize(admitted.Certificate, envelope));
        for (var i = 0; i < oracleRecords; i++)
            Assert.Equal(ConsumptionStatus.Committed,
                coordinator.Consume(envelope.ScopeId, ReservationJournalTests.Reduce(p, "oracle-" + i, i)).Status);
        var oracle = store.Export(envelope.ScopeId, new(p));
        return new(new(payload, evidence, new(oracle)),
            new(p.Id, p.Version, domain, origin, current, events, evidence.Head, envelope,
                DeterministicReservationJournal.Head(store.Read(envelope.ScopeId))), profiles);
    }

    private static OwnedRecoveryResult Verify(Fixture f, OwnedRecoveryLimits? limits = null)
        => OwnedReservationRecovery.Verify(f.Image, f.Trusted, f.Profiles, limits);
    private static Fixture Reseal(Fixture f, OwnedRecoveryPayload payload)
    {
        var evidence = OwnedReservationRecovery.CreateEvidence(payload, f.Profiles);
        return f with
        {
            Image = f.Image with { Payload = payload, Evidence = evidence },
            Trusted = f.Trusted with { Head = evidence.Head }
        };
    }
    private static void Rejected(Fixture f)
    {
        var original = f.Image;
        var result = Verify(f);
        Assert.False(result.Accepted); Assert.Null(result.Observation);
        Assert.Equal(original, f.Image);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(4)]
    [InlineData(64)]
    public void CompleteDetachedRecoveryPreservesAllFourDimensionsAndGrantsNoAuthority(int count)
    {
        var f = Build(count); var result = Verify(f);
        Assert.True(result.Accepted, result.Reason);
        Assert.Equal(f.Trusted.FinalState, result.Observation!.State);
        Assert.Equal(40, result.Observation.State.Remaining.ProtectedClose);
        Assert.False(result.Observation.AuthorizesNewExposure);
        Assert.Equal(ReservationAmounts.Zero, result.Observation.ResourcesReleased);
        Assert.Equal(ReservationAmounts.Zero, result.Observation.ResourcesConsumed);
        Assert.Equal(count, result.Usage.Events); Assert.Equal(1, result.Usage.OracleCalls);
        Assert.Equal(1, result.Usage.FinalRecords); Assert.True(result.Usage.InputBytes > 0);
        Assert.Equal(result, Verify(f));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    [InlineData(7)]
    [InlineData(8)]
    [InlineData(9)]
    [InlineData(10)]
    [InlineData(11)]
    [InlineData(12)]
    [InlineData(13)]
    [InlineData(14)]
    [InlineData(15)]
    [InlineData(16)]
    [InlineData(17)]
    [InlineData(18)]
    [InlineData(19)]
    public void ResealedContradictoryMembershipIdentityAndAuthorityRejectWithoutOutput(int mutation)
    {
        var f = Build(); var p = f.Image.Payload; var e = p.Events[0]; var c = e.Change;
        p = mutation switch
        {
            0 => p with { Receipts = p.Receipts.SetItem(0, p.Receipts[1]) },
            1 => p with { Effects = p.Effects.SetItem(0, p.Effects[1]) },
            2 => p with { Events = p.Events.SetItem(1, p.Events[1] with { Change = p.Events[1].Change with { OperationId = c.OperationId } }) },
            3 => p with { Events = p.Events.SetItem(0, e with { Change = c with { Kind = ReservationChangeKind.Admit } }) },
            4 => p with { Events = p.Events.SetItem(0, e with { Change = c with { Kind = ReservationChangeKind.Grow } }) },
            5 => p with { Events = p.Events.SetItem(0, e with { Change = c with { Kind = ReservationChangeKind.ReplaceEpoch } }) },
            6 => p with { Events = p.Events.SetItem(0, e with { Change = c with { Amounts = c.Amounts with { ProtectedClose = 1 } } }) },
            7 => p with { Events = p.Events.SetItem(1, p.Events[1] with { Snapshot = p.Events[1].Snapshot with { ReleaseAuthority = UnusedReleaseAuthority.ConfirmedFlat } }) },
            8 => p with { Events = p.Events.SetItem(0, e with { WriterFence = 2 }) },
            9 => p with { Events = p.Events.SetItem(0, e with { Snapshot = e.Snapshot with { State = f.Trusted.FinalState } }) },
            10 => p with { Events = p.Events.SetItem(0, e with { Change = c with { ExpectedVersion = 0 } }) },
            11 => p with { Events = p.Events.SetItem(0, e with { Change = c with { ExpectedHead = Id(999) } }) },
            12 => p with { Events = p.Events.SetItem(0, e with { Change = c with { Identity = c.Identity with { Owner = c.Identity.Owner with { UserId = Id(999) } } } }) },
            13 => p with { Events = p.Events.SetItem(0, e with { Change = c with { Identity = c.Identity with { Owner = c.Identity.Owner with { AccountId = Id(999) } } } }) },
            14 => p with { Events = p.Events.SetItem(0, e with { Change = c with { Identity = c.Identity with { Owner = c.Identity.Owner with { VenueAccountId = Id(999) } } } }) },
            15 => p with { Events = p.Events.SetItem(0, e with { Change = c with { Identity = c.Identity with { InstrumentId = Id(999) } } }) },
            16 => p with { Events = p.Events.SetItem(0, e with { Change = c with { Epoch = c.Epoch with { EpochId = Id(999) } } }) },
            17 => p with { Effects = p.Effects.SetItem(0, p.Effects[0] with { AvailableDelta = Amount(9) }) },
            18 => p with { Events = p.Events.SetItem(0, e with { Change = c with { Amounts = new(new(-1), new(1), 1, 0) } }) },
            _ => p with { Events = p.Events.SetItem(0, e with { Snapshot = e.Snapshot with { AccountingDomain = p.Domain with { ProfileId = Id(999) } } }) }
        };
        Rejected(Reseal(f, p));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    [InlineData(7)]
    [InlineData(8)]
    [InlineData(9)]
    [InlineData(10)]
    [InlineData(11)]
    public void MissingMalformedOrStaleEvidenceRejects(int mutation)
    {
        var f = Build(); var image = f.Image;
        f = mutation switch
        {
            0 => f with { Image = image with { Evidence = image.Evidence with { Header = image.Evidence.Header + "x" } } },
            1 => f with { Image = image with { Evidence = image.Evidence with { Events = image.Evidence.Events.SetItem(0, "\ud800") } } },
            2 => f with { Image = image with { Evidence = image.Evidence with { Head = new('0', 64) } } },
            3 => f with { Trusted = f.Trusted with { Head = new('0', 64) } },
            4 => f with { Trusted = f.Trusted with { Events = 3 } },
            5 => f with { Trusted = f.Trusted with { FinalState = f.Trusted.Origin } },
            6 => f with { Profiles = [] },
            7 => f with { Image = image with { Payload = image.Payload with { Grammar = "unknown" } } },
            8 => f with { Image = image with { Payload = image.Payload with { Events = default } } },
            9 => f with { Image = image with { Payload = image.Payload with { Receipts = [] } } },
            10 => f with { Image = image with { Payload = image.Payload with { Effects = [] } } },
            _ => f with { Image = image with { Payload = image.Payload with { Origin = null! } } }
        };
        Rejected(f);
    }

    [Fact]
    public void MissingTrustAnchorNeverPublishesLocalConsistency()
    {
        var f = Build();
        var r = OwnedReservationRecovery.Verify(f.Image, null, f.Profiles);
        Assert.False(r.Accepted); Assert.Null(r.Observation);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void EachCumulativeCounterHasExactBoundaryAndOneOver(int dimension)
    {
        var f = Build(); var success = Verify(f); Assert.True(success.Accepted, success.Reason);
        var u = success.Usage;
        var used = dimension switch
        {
            0 => u.WorkUnits,
            1 => u.InputBytes,
            2 => u.ComparedBytes,
            3 => u.CopiedBytes,
            _ => u.PeakTemporaryBytes
        };
        OwnedRecoveryLimits Limit(long maximum) => dimension switch
        {
            0 => OwnedRecoveryLimits.Maximum with { WorkUnits = maximum },
            1 => OwnedRecoveryLimits.Maximum with { InputBytes = maximum },
            2 => OwnedRecoveryLimits.Maximum with { ComparedBytes = maximum },
            3 => OwnedRecoveryLimits.Maximum with { CopiedBytes = maximum },
            _ => OwnedRecoveryLimits.Maximum with { TemporaryBytes = maximum }
        };
        Assert.True(Verify(f, Limit(used)).Accepted);
        Assert.True(Verify(f, Limit(used + 1)).Accepted);
        var rejected = Verify(f, Limit(used - 1));
        Assert.False(rejected.Accepted); Assert.Null(rejected.Observation);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    [InlineData(7)]
    [InlineData(8)]
    [InlineData(9)]
    [InlineData(10)]
    [InlineData(11)]
    public void EveryBudgetDimensionIsMonotonicAndRejectsBeforeFailedTransition(int dimension)
    {
        var l = OwnedRecoveryLimits.Maximum;
        long max = dimension switch
        {
            0 => l.WorkUnits,
            1 => l.InputBytes,
            2 => l.ComparedBytes,
            3 => l.CopiedBytes,
            4 => l.TemporaryBytes,
            5 => l.Events,
            6 => l.Receipts,
            7 => l.Effects,
            8 => l.ProfileCandidates,
            9 => l.OracleCalls,
            10 => l.OracleRecords,
            _ => l.FinalRecords
        };
        var b = new OwnedRecoveryBudget(l);
        void Spend(long n)
        {
            switch (dimension)
            {
                case 0: b.Charge(work: n); break;
                case 1: b.Charge(input: n); break;
                case 2: b.Charge(compared: n); break;
                case 3: b.Charge(copied: n); break;
                case 4: b.Charge(temporary: n); break;
                case 5: b.Charge(events: n); break;
                case 6: b.Charge(receipts: n); break;
                case 7: b.Charge(effects: n); break;
                case 8: b.Charge(profiles: n); break;
                case 9: b.Charge(calls: n); break;
                case 10: b.Charge(records: n); break;
                default: b.Charge(final: n); break;
            }
        }
        Spend(max - 1); Spend(1);
        var exact = b.Usage;
        Assert.Throws<CapacityExceededException>(() => Spend(1)); Assert.Equal(exact, b.Usage);
        Assert.Throws<ArgumentOutOfRangeException>(() => b.Charge(work: -1)); Assert.Equal(exact, b.Usage);
    }

    [Fact]
    public void OverflowIsRejectedWithoutCounterWrapOrMutation()
    {
        var b = new OwnedRecoveryBudget(OwnedRecoveryLimits.Maximum with { WorkUnits = long.MaxValue });
        b.Charge(work: long.MaxValue);
        var before = b.Usage;
        Assert.Throws<OverflowException>(() => b.Charge(work: 1)); Assert.Equal(before, b.Usage);
        var f = Build();
        Rejected(f with
        {
            Image = f.Image with
            {
                Payload = f.Image.Payload with
                {
                    Origin = f.Image.Payload.Origin with { Version = BigInteger.One << 4097 }
                }
            }
        });
        Assert.False(Verify(f, OwnedRecoveryLimits.Maximum with { WorkUnits = long.MaxValue }).Accepted);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void StructuralGuardExhaustionAndOversizedInputsReject(int which)
    {
        var f = Build();
        var l = which switch
        {
            0 => OwnedRecoveryLimits.Maximum with { Events = 1 },
            1 => OwnedRecoveryLimits.Maximum with { Receipts = 1 },
            2 => OwnedRecoveryLimits.Maximum with { Effects = 1 },
            3 => OwnedRecoveryLimits.Maximum with { ProfileCandidates = 0 },
            _ => OwnedRecoveryLimits.Maximum with { OracleRecords = 0 }
        };
        var r = Verify(f, l); Assert.False(r.Accepted); Assert.Null(r.Observation);
    }

    [Fact]
    public void RepeatedEncodingCopyingAndOracleStagesConsumeOneInvocationBudget()
    {
        var zero = Verify(Build(0, 0)); var more = Verify(Build(3, 2));
        Assert.True(zero.Accepted, zero.Reason); Assert.True(more.Accepted, more.Reason);
        Assert.True(more.Usage.InputBytes > zero.Usage.InputBytes);
        Assert.True(more.Usage.CopiedBytes > zero.Usage.CopiedBytes);
        Assert.True(more.Usage.WorkUnits > zero.Usage.WorkUnits);
        var rejected = Verify(Build(3, 2), OwnedRecoveryLimits.Maximum with { InputBytes = zero.Usage.InputBytes });
        Assert.False(rejected.Accepted); Assert.Null(rejected.Observation);
        var oracleBlocked = Verify(Build(), OwnedRecoveryLimits.Maximum with { OracleCalls = 0 });
        Assert.False(oracleBlocked.Accepted); Assert.Null(oracleBlocked.Observation);
        Assert.True(oracleBlocked.Usage.Events > 0);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void OracleTamperingMissingHistoryAndUnsupportedRebaseReject(int which)
    {
        var f = Build(); var o = f.Image.Oracle.Image; var e = o.Events[0];
        o = which switch
        {
            0 => o with { Events = default },
            1 => o with { Events = o.Events.SetItem(0, e with { CanonicalEvidence = e.CanonicalEvidence + "x" }) },
            2 => o with { Events = o.Events.SetItem(0, e with { Command = e.Command with { Action = ReservationAction.Rebase } }) },
            _ => o with { Origin = o.Origin with { CanonicalCheckpoint = "invalid" } }
        };
        Rejected(f with { Image = f.Image with { Oracle = new(o) } });
    }

    [Fact]
    public void NoPublicApiAcceptsAProviderOracleOrTransactionCallback()
    {
        Assert.DoesNotContain(typeof(OwnedReservationRecovery).GetMethods().SelectMany(m => m.GetParameters()),
            p => typeof(Delegate).IsAssignableFrom(p.ParameterType) ||
                p.ParameterType == typeof(ICapacityProfileRegistry) ||
                p.ParameterType == typeof(ICallerOwnedReservationTransaction));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void MaximumEventReceiptEffectCardinalityAndOneOverAreGuarded(int which)
    {
        var f = Build(64, 0); Assert.True(Verify(f).Accepted);
        var p = f.Image.Payload;
        p = which switch
        {
            0 => p with { Events = p.Events.Add(p.Events[0]), Receipts = p.Receipts.Add(p.Receipts[0]), Effects = p.Effects.Add(p.Effects[0]) },
            1 => p with { Receipts = p.Receipts.Add(p.Receipts[0]) },
            _ => p with { Effects = p.Effects.Add(p.Effects[0]) }
        };
        Rejected(f with { Image = f.Image with { Payload = p } });
    }

    [Fact]
    public void MaximumOracleRecordsAndOneOverAreBoundedOnTheSameLedger()
    {
        var f = Build(0, 64); var r = Verify(f); Assert.True(r.Accepted, r.Reason);
        Assert.Equal(64, r.Usage.OracleRecords);
        var o = f.Image.Oracle.Image;
        Rejected(f with { Image = f.Image with { Oracle = new(o with { Events = o.Events.Add(o.Events[0]) }) } });
    }

    [Fact]
    public void MaximumProfileCandidatesAndNoLatestVersionSubstitution()
    {
        var f = Build();
        var candidates = Enumerable.Range(1, 8).Select(v => CapacityTestData.Profile(v)).ToImmutableArray();
        var eight = Verify(f with { Profiles = candidates }); Assert.True(eight.Accepted, eight.Reason);
        Assert.Equal(8, eight.Usage.ProfileCandidates);
        Rejected(f with { Profiles = candidates.Add(CapacityTestData.Profile(9)) });
        Rejected(f with { Profiles = [CapacityTestData.Profile(2)] });
        Rejected(f with { Profiles = [f.Profiles[0], f.Profiles[0]] });
    }

    [Fact]
    public void IdentifierExactMaximumAndOneOverRejectBeforeUnboundedLookup()
    {
        var p = new CapacityProfile(new string('a', 128), 1, 256, "synthetic", "bounded fixture", CapacityTestData.Limits);
        var f = Build(customProfile: p); Assert.True(Verify(f).Accepted);
        var oversized = new CapacityProfile(new string('a', 129), 1, 256, "synthetic", "bounded fixture",
            CapacityTestData.Limits with { IdentifierBytes = 129 });
        Rejected(f with { Profiles = [oversized] });
    }

    [Fact]
    public void CanonicalAndIntegerGuardMaximumPlusOneAndFieldCountsAreExplicit()
    {
        var p = CapacityTestData.Profile(); var b = new OwnedRecoveryBudget(OwnedRecoveryLimits.Maximum);
        var fields = new OwnedRecoveryFields(b, p);
        fields.CheckText(new string('x', OwnedRecoveryLimits.Maximum.CanonicalBytes), OwnedRecoveryLimits.Maximum.CanonicalBytes);
        Assert.Throws<ArgumentException>(() => fields.CheckText(new string('x', OwnedRecoveryLimits.Maximum.CanonicalBytes + 1), OwnedRecoveryLimits.Maximum.CanonicalBytes));
        fields.Number((BigInteger.One << 4096) - 1);
        Assert.Throws<ArgumentException>(() => fields.Number(BigInteger.One << 4096));
        fields.Reset();
        for (var i = 0; i < 256; i++) fields.Number(0);
        Assert.Throws<ArgumentException>(() => fields.Number(0));
        var f = Build();
        var output = Verify(f, OwnedRecoveryLimits.Maximum with { FinalRecords = 0 });
        Assert.False(output.Accepted); Assert.Null(output.Observation); Assert.Equal(1, output.Usage.OracleCalls);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void AdditionalOriginalIdentityFieldsCannotBeSubstituted(int field)
    {
        var f = Build(); var p = f.Image.Payload; var e = p.Events[0]; var i = e.Change.Identity;
        i = field switch
        {
            0 => i with { ParentTradeId = Id(999) },
            1 => i with { StageId = Id(999) },
            2 => i with { ReservationId = Id(999) },
            3 => i with { Signal = i.Signal with { SourceId = Id(999) } },
            _ => i with { Signal = i.Signal with { SignalId = Id(999) } }
        };
        Rejected(Reseal(f, p with { Events = p.Events.SetItem(0, e with { Change = e.Change with { Identity = i } }) }));
    }

    [Fact]
    public void OriginConservationMissingOracleAndPreexistingReplayReceiptAreNotInferred()
    {
        var f = Build();
        var bad = f.Image.Payload with { Origin = f.Trusted.Origin with { Remaining = Amount(10) } };
        var changed = Reseal(f, bad);
        Rejected(changed with { Trusted = changed.Trusted with { Origin = bad.Origin } });
        Rejected(f with { Image = f.Image with { Oracle = null! } });
        var e = f.Image.Payload.Events[0];
        Rejected(f with
        {
            Image = f.Image with
            {
                Payload = f.Image.Payload with
                {
                    Events = f.Image.Payload.Events.SetItem(0,
            e with { Snapshot = e.Snapshot with { Receipt = f.Image.Payload.Receipts[0] } })
                }
            }
        });
    }

    [Fact]
    public void NativeCodecCannotRunItsFactoryBeforeTheSharedDebitSucceeds()
    {
        var b = new OwnedRecoveryBudget(OwnedRecoveryLimits.Maximum with { WorkUnits = 0 });
        var native = new CapacityOperationBudget(CapacityTestData.Profile(), b.Native);
        var called = false;
        Assert.Throws<CapacityExceededException>(() => BoundedCanonical.Encode(native, 32, 8,
            () => { called = true; return ["test"]; }, hash: true));
        Assert.False(called); Assert.Equal(0, b.Usage.WorkUnits); Assert.Equal(0, native.Usage.WorkUnits);
    }

    [Fact]
    public void FrozenGrammarHasExactlyFortyTwoHeaderAndTwoHundredThirtyFourEventFields()
    {
        var f = Build(); var b = new OwnedRecoveryBudget(OwnedRecoveryLimits.Maximum);
        var fields = new OwnedRecoveryFields(b, f.Profiles[0]);
        fields.Header(f.Image.Payload); Assert.Equal(42, fields.Array().Length);
        fields.Reset(); fields.Number(0); fields.Text(new string('A', 64), 64);
        fields.Event(f.Image.Payload.Events[0]); fields.Receipt(f.Image.Payload.Receipts[0]);
        fields.Effect(f.Image.Payload.Effects[0]); Assert.Equal(234, fields.Array().Length);
    }

    [Theory]
    [InlineData(2, 0)]
    [InlineData(3, 2)]
    [InlineData(64, 62)]
    public void ConfirmedFlatConsumeRejectsWithValidOwnershipOrderingAndMembership(int events, int index)
    {
        var f = Build(events);
        var baseline = Verify(f);
        Assert.True(baseline.Accepted, baseline.Reason);
        var payload = f.Image.Payload;
        var original = payload.Events[index];
        Assert.Equal(ReservationChangeKind.Consume, original.Change.Kind);
        Assert.Equal(payload.Origin.Identity.Owner, original.Change.Identity.Owner);
        Assert.Equal(index == 0 ? payload.Origin : payload.Receipts[index - 1].Next, original.Snapshot.State);
        Assert.Equal(original.Change, payload.Receipts[index].Request);
        Assert.Equal(original.Snapshot.State, payload.Effects[index].Before);
        Assert.Equal(payload.Receipts[index].Next, payload.Effects[index].After);

        var forbidden = original with
        {
            Snapshot = original.Snapshot with { ReleaseAuthority = UnusedReleaseAuthority.ConfirmedFlat }
        };
        var changed = Reseal(f, payload with { Events = payload.Events.SetItem(index, forbidden) });
        Assert.Equal(payload.Receipts, changed.Image.Payload.Receipts);
        Assert.Equal(payload.Effects, changed.Image.Payload.Effects);
        Assert.Equal(f.Trusted.FinalState, changed.Trusted.FinalState);
        var before = changed.Image;
        var result = Verify(changed);

        Assert.False(result.Accepted);
        Assert.Equal("invalid-evidence", result.Reason);
        Assert.Null(result.Observation);
        Assert.Equal(0, result.Usage.FinalRecords);
        Assert.Equal(0, result.Usage.OracleCalls);
        Assert.Equal(result, Verify(changed));
        Assert.Same(before, changed.Image);
        Assert.Same(payload.Origin, changed.Image.Payload.Origin);
        Assert.Same(f.Trusted.FinalState, changed.Trusted.FinalState);
        Assert.Equal(baseline, Verify(f));
        Assert.Equal(ReservationAmounts.Zero, baseline.Observation!.ResourcesReleased);
        Assert.Equal(ReservationAmounts.Zero, baseline.Observation.ResourcesConsumed);
        Assert.Equal(40, baseline.Observation.State.Remaining.ProtectedClose);
    }

    [Theory]
    [InlineData(UnusedReleaseAuthority.None)]
    [InlineData(UnusedReleaseAuthority.ConfirmedEntryRemainder)]
    public void ValidConsumeAuthorityPreservesExactRecoveryAndRepeatVerification(UnusedReleaseAuthority authority)
    {
        var f = Build(1);
        var payload = f.Image.Payload;
        var e = payload.Events[0];
        var changed = Reseal(f, payload with
        {
            Events = payload.Events.SetItem(0, e with { Snapshot = e.Snapshot with { ReleaseAuthority = authority } })
        });
        var result = Verify(changed);

        Assert.True(result.Accepted, result.Reason);
        Assert.Equal(result, Verify(changed));
        var observation = result.Observation!;
        Assert.Equal(f.Trusted.FinalState, observation.State);
        Assert.Equal(observation.State.Granted,
            observation.State.Remaining + observation.State.Consumed + observation.State.Released);
        Assert.Equal(payload.Origin.Consumed + e.Change.Amounts, observation.State.Consumed);
        Assert.Equal(payload.Origin.Released, observation.State.Released);
        Assert.Equal(payload.Origin.Remaining.ProtectedClose, observation.State.Remaining.ProtectedClose);
        Assert.False(observation.AuthorizesNewExposure);
        Assert.Equal(ReservationAmounts.Zero, observation.ResourcesReleased);
        Assert.Equal(ReservationAmounts.Zero, observation.ResourcesConsumed);
    }

    [Fact]
    public void ConsumeAppendReplayReceiptCannotPublishOrChangeValidRecovery()
    {
        var f = Build(1);
        var baseline = Verify(f);
        Assert.True(baseline.Accepted, baseline.Reason);
        var payload = f.Image.Payload;
        var e = payload.Events[0];
        foreach (var authority in new[] { UnusedReleaseAuthority.ConfirmedEntryRemainder, UnusedReleaseAuthority.ConfirmedFlat })
        {
            // An append with a preexisting receipt is outside the canonical recovery grammar.
            var replay = f with
            {
                Image = f.Image with
                {
                    Payload = payload with
                    {
                        Events = payload.Events.SetItem(0, e with
                        {
                            Snapshot = e.Snapshot with { ReleaseAuthority = authority, Receipt = payload.Receipts[0] }
                        })
                    }
                }
            };
            var rejected = Verify(replay);
            Assert.False(rejected.Accepted);
            Assert.Null(rejected.Observation);
            Assert.Equal(0, rejected.Usage.FinalRecords);
            Assert.Equal(rejected, Verify(replay));
        }
        Assert.Equal(baseline, Verify(f));
    }
}
