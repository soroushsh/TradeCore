using System.Collections.Immutable;
using System.Numerics;
using TradeCore.Application.FinancialArithmetic.Capacity;
using static TradeCore.Application.FinancialArithmetic.Reservations.OwnedReservationRecovery;

namespace TradeCore.Application.FinancialArithmetic.Reservations;

// Fixed flat projections; each leaf is bounded before any equality/formatting scan.
internal sealed class OwnedRecoveryFields
{
    private readonly OwnedRecoveryBudget budget;
    private readonly CapacityProfile profile;
    private readonly List<object> values;
    internal int MaximumBits { get; private set; } = 1;
    internal long EncodedBound { get; private set; }

    internal OwnedRecoveryFields(OwnedRecoveryBudget budget, CapacityProfile profile)
    {
        this.budget = budget; this.profile = profile;
        budget.Visit(BoundedCanonical.MaximumFields);
        values = new(BoundedCanonical.MaximumFields);
    }

    internal void Reset()
    {
        budget.Visit(values.Count); values.Clear(); MaximumBits = 1; EncodedBound = 0;
    }

    private void Add(object value, long bytes)
    {
        budget.Visit(1);
        Require(values.Count < BoundedCanonical.MaximumFields);
        EncodedBound = checked(EncodedBound + BoundedCanonical.FieldBytes(bytes));
        Require(EncodedBound <= budget.Limits.CanonicalBytes);
        values.Add(value);
    }

    internal void Text(string value, int maximum)
    {
        var bytes = CheckText(value, maximum);
        Add(value, bytes);
    }

    internal int CheckText(string value, int maximum)
    {
        Need(value); budget.Visit(1);
        Require(value.Length <= maximum);
        budget.Bytes(checked(2L * value.Length));
        var bytes = BoundedCanonical.Utf8.GetByteCount(value);
        Require(bytes <= maximum);
        return bytes;
    }

    internal void Id(string value)
    {
        Text(value, Math.Min(profile.Limits.IdentifierBytes, budget.Limits.IdentifierBytes));
        budget.Bytes(value.Length); CapacityEncoding.RequireId(value);
    }

    internal void GuidValue(Guid value, bool empty = false)
    {
        budget.Bytes(16); Require(empty || value != Guid.Empty);
        budget.Copy(72); Add(value.ToString("D"), 36);
    }

    internal void Number(BigInteger value)
    {
        budget.Visit(1);
        var bits = checked(value.GetBitLength() + (value.Sign < 0 ? 1L : 0L));
        Require(bits <= budget.Limits.IntegerBits && bits <= profile.Limits.IntegerBits);
        budget.Bytes(value.GetByteCount());
        MaximumBits = Math.Max(MaximumBits, checked((int)bits));
        Add(value, BoundedCanonical.DecimalDigitsUpperBound(checked((int)bits)) + 1L);
    }

    internal void Identity(ReservationIdentity i)
    {
        Need(i); Need(i.Owner); Need(i.Signal); budget.Visit(3);
        GuidValue(i.Owner.UserId); GuidValue(i.Owner.AccountId); GuidValue(i.Owner.VenueAccountId);
        GuidValue(i.ParentTradeId); GuidValue(i.StageId); GuidValue(i.ReservationId); GuidValue(i.InstrumentId);
        GuidValue(i.Signal.SourceId); GuidValue(i.Signal.SignalId);
        Number((int)i.Direction); Number((int)i.PositionMode);
        Require(Enum.IsDefined(i.Direction) && i.PositionMode == ReservationPositionMode.OneWay && i.LegId is null);
        Number(i.LegId.HasValue ? 1 : 0); GuidValue(i.LegId ?? Guid.Empty, empty: true);
    }

    internal void Epoch(ReservationEpoch e)
    {
        Need(e); GuidValue(e.EpochId); GuidValue(e.ProfileId); Number(e.ProfileVersion);
        Text(e.ProfileHash, 64); Require(e.ProfileVersion > 0 && e.ProfileHash.Length == 64);
    }

    internal void Domain(ReservationAccountingDomain d)
    {
        Need(d); GuidValue(d.ProfileId); Number(d.ProfileVersion); Text(d.ProfileHash, 64);
        Require(d.ProfileVersion > 0 && d.ProfileHash.Length == 64);
    }

    internal void Amount(ReservationAmounts a)
    {
        Need(a); Number(a.Margin.Value); Number(a.Risk.Value); Number(a.Logical); Number(a.ProtectedClose);
    }

    internal void State(ReservationAccountState s)
    {
        Need(s); Identity(s.Identity); Epoch(s.Epoch); Number(s.Version); GuidValue(s.Head);
        Amount(s.Granted); Amount(s.Remaining); Amount(s.Consumed); Amount(s.Released);
    }

    internal void Change(ReservationChange c)
    {
        Need(c); GuidValue(c.OperationId); Identity(c.Identity); Epoch(c.Epoch);
        Number(c.ExpectedVersion); GuidValue(c.ExpectedHead); Number((int)c.Kind); Amount(c.Amounts);
    }

    internal void Receipt(ReservationStageReceipt r) { Need(r); Change(r.Request); State(r.Next); }

    internal void Snapshot(ReservationTransactionSnapshot s)
    {
        Need(s); Require(s.Receipt is null);
        Number(1); State(Need(s.State)); Number(0);
        Amount(s.Available); Domain(s.AccountingDomain); Number(s.AggregateVersion); Number(s.CurrentFence);
        Number(s.HasDependentExposure ? 1 : 0); Number((int)s.ReleaseAuthority); Number(s.ParentRiskRemaining.Value);
    }

    internal void Event(OwnedRecoveryEvent e)
    {
        Need(e); Change(e.Change); Snapshot(e.Snapshot); Number(e.WriterFence); Number((int)e.Directions);
    }

    internal void Effect(OwnedRecoveryEffect e)
    {
        Need(e); GuidValue(e.OperationId); Identity(e.Identity); Epoch(e.Epoch);
        Number(e.PreviousVersion); GuidValue(e.PreviousHead); Number(e.NextVersion); GuidValue(e.NextHead);
        State(e.Before); State(e.After); Amount(e.AvailableDelta);
    }

    internal void Header(OwnedRecoveryPayload p)
    {
        Need(p); Text(p.Grammar, 64); Equal(p.Grammar, Grammar, budget);
        Id(p.ProfileId); Number(p.ProfileVersion); Text(profile.Hash, 64); Domain(p.Domain); State(p.Origin);
    }

    internal object[] Array()
    {
        budget.Copy(checked(16L * values.Count)); return values.ToArray();
    }

    internal void NativeFields(Func<object[]> factory)
    {
        // Only assembly-owned fixed grammar factories enter here, never caller callbacks.
        budget.Visit(BoundedCanonical.MaximumFields);
        var items = factory();
        Require(items.Length <= BoundedCanonical.MaximumFields);
        foreach (var item in items)
        {
            switch (item)
            {
                case string text: Text(text, budget.Limits.CanonicalBytes); break;
                case BigInteger number: Number(number); break;
                case int number: Number(number); break;
                case long number: Number(number); break;
                default: throw new ArgumentException("unsupported-field");
            }
        }
        Reset();
    }
}

internal sealed class OwnedRecoveryProfiles : ICapacityProfileRegistry
{
    private readonly ImmutableArray<CapacityProfile> profiles;
    private readonly OwnedRecoveryBudget budget;
    internal OwnedRecoveryProfiles(ImmutableArray<CapacityProfile> profiles, OwnedRecoveryBudget budget)
    {
        this.profiles = profiles; this.budget = budget;
        Require(!profiles.IsDefault);
        budget.Charge(profiles: profiles.Length); budget.Visit(profiles.Length);
        for (var i = 0; i < profiles.Length; i++)
        {
            var p = Need(profiles[i]);
            var fields = new OwnedRecoveryFields(budget, p);
            fields.Id(p.Id); fields.Text(p.Hash, 64);
            for (var j = 0; j < i; j++)
            {
                budget.Visit(1); budget.Compare(checked(2L * (p.Id.Length + profiles[j].Id.Length)));
                Require(p.Id != profiles[j].Id || p.Version != profiles[j].Version);
            }
        }
    }

    public CapacityProfile? Find(string id, int version)
    {
        Need(id); Require(id.Length <= budget.Limits.IdentifierBytes);
        CapacityProfile? found = null;
        foreach (var p in profiles)
        {
            budget.Visit(1); budget.Compare(checked(2L * (p.Id.Length + id.Length)));
            if (string.Equals(p.Id, id, StringComparison.Ordinal) && p.Version == version) found = p;
        }
        return found;
    }
}
