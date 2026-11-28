using System.Runtime.CompilerServices;
using TradeCore.Application.FinancialArithmetic.Capacity;

namespace TradeCore.Infrastructure.Persistence.ExactNumerics;

/// <summary>A caller-owned, single operation arena shared by codecs, EF conversion and reads.
/// Missing/mismatched/disposed scopes fail closed. No implicit per-value budget is created.
/// Async continuations share the same authority; charges are serialized, not reset by workers.</summary>
public sealed class ExactProviderOperation : IDisposable
{
    private sealed class Authority { internal readonly object Gate = new(); internal bool Active; }
    private static readonly ConditionalWeakTable<CapacityOperationBudget, Authority> Authorities = new();
    private static readonly AsyncLocal<ExactProviderOperation?> Ambient = new();
    private readonly Authority authority;
    private bool disposed;
    public ExactNumericPolicy Policy { get; }
    public CapacityOperationBudget Budget { get; }
    public const string ResourceModel = "exact-provider-resources-v4";

    private ExactProviderOperation(ExactNumericPolicy policy, CapacityOperationBudget budget, Authority authority)
    {
        Policy = policy; Budget = budget; this.authority = authority;
    }

    /// <summary>Use the explicitly supplied retained profile and cumulative budget. Nested
    /// replacement and concurrent independent ownership of one arena are rejected.</summary>
    public static ExactProviderOperation Begin(ExactNumericPolicy policy, CapacityOperationBudget budget)
    {
        ArgumentNullException.ThrowIfNull(policy); ArgumentNullException.ThrowIfNull(budget);
        if (policy.Profile.Hash != budget.Profile.Hash)
            throw new InvalidOperationException("Provider budget/profile mismatch.");
        if (Ambient.Value is not null) throw new InvalidOperationException("An exact provider operation is already active.");
        var authority = Authorities.GetValue(budget, _ => new());
        lock (authority.Gate)
        {
            if (authority.Active) throw new InvalidOperationException("The provider arena already has an owner.");
            // Ownership and the opening reservation are one authority decision. A
            // rejected contender must never spend the current owner's allowance.
            // ChargeResources publishes no counters on failure; do not publish an
            // owner until that reservation and ambient installation have succeeded.
            budget.ChargeResources(new(0, 0, 1, 0, checked(4096L * policy.Profile.Limits.AllocationSafetyFactor),
                checked(4096L * policy.Profile.Limits.WorkSafetyFactor), 0, 0));
            var operation = new ExactProviderOperation(policy, budget, authority);
            Ambient.Value = operation;
            authority.Active = true;
            return operation;
        }
    }

    internal static ExactProviderOperation Current => Ambient.Value is { disposed: false } value ? value
        : throw new InvalidOperationException("An explicit exact provider operation is required.");

    internal static ExactProviderOperation Require(ExactNumericPolicy policy)
    {
        var operation = Current;
        if (operation.Policy.Profile.Hash != policy.Profile.Hash || operation.Policy.MaximumArrayElements != policy.MaximumArrayElements)
            throw new InvalidOperationException("The operation does not match the pinned provider profile.");
        return operation;
    }

    // The new public bridge adds provider costs atomically. Stage 2's existing internal
    // peak-size contract is unchanged; no snapshot/read-then-charge race is introduced here.
    internal void Reserve(ResourceRequirements cost)
    {
        lock (authority.Gate)
        {
            if (disposed) throw new ObjectDisposedException(nameof(ExactProviderOperation));
            try { Budget.ChargeResources(cost); }
            catch (OverflowException) { throw new CapacityExceededException("provider-counter-overflow"); }
        }
    }

    internal void FixedCost(long bytes = 512, long work = 512)
        => Reserve(new(0, 0, 1, 0, checked(bytes * Policy.Profile.Limits.AllocationSafetyFactor),
            checked(work * Policy.Profile.Limits.WorkSafetyFactor), 0, 0));

    public void Dispose()
    {
        lock (authority.Gate)
        {
            // Shared disposal releases this ownership once. A later owner can use
            // the same authority, so repeated disposal must never release it again.
            if (!disposed)
            {
                disposed = true; authority.Active = false;
            }
            // AsyncLocal assignments affect only the calling execution context.
            // Inheriting contexts must each be able to detach their stale reference.
            if (ReferenceEquals(Ambient.Value, this)) Ambient.Value = null;
        }
    }
}
