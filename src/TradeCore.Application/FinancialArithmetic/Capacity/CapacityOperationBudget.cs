namespace TradeCore.Application.FinancialArithmetic.Capacity;

/// <summary>One shared budget for a complete operation, including numeric work, encoding,
/// hashing and journal preparation. Estimates are cumulative allocation/work units, not RSS
/// or a CLR allocator guarantee. No caller may reset this object mid-operation.</summary>
public sealed class CapacityOperationBudget
{
    private readonly object gate = new();
    private readonly Action<ResourceRequirements>? observer;
    public CapacityProfile Profile { get; }
    public ResourceRequirements Usage { get; private set; } = new(0, 0, 0, 0, 0, 0, 0, 0);
    public CapacityOperationBudget(CapacityProfile profile) => Profile = profile;
    // Internal prepaid-primitive bridge. The observer must debit before the primitive runs.
    internal CapacityOperationBudget(CapacityProfile profile, Action<ResourceRequirements> observer)
        : this(profile) => this.observer = observer;
    public void Preflight(ResourceRequirements additional) => ResourceProof.Fits(Sum(Usage, additional), Profile.Limits);
    internal void PrepareWholeOperation(ResourceRequirements proof) => ResourceProof.Fits(proof, Profile.Limits);
    /// <summary>Provider implementations must charge their bounded infrastructure work before
    /// allocation. This does not certify an unverified provider's estimate.</summary>
    public void ChargeInfrastructure(long estimatedBytes, long workUnits)
    {
        if (estimatedBytes < 0 || workUnits < 0) throw new ArgumentOutOfRangeException(nameof(estimatedBytes));
        Charge(new(0, 0, 1, 0, estimatedBytes, workUnits, 0, 0));
    }
    /// <summary>Reserve a complete, nonnegative provider cost before doing its work. This is
    /// additive to the existing budget, never a reset or a change to the profile/certificate.
    /// Unlike the historical peak-size internal charge, this provider bridge consumes cumulative
    /// input/output bytes and allocation-node allowances under the same publication lock.</summary>
    public void ChargeResources(ResourceRequirements additional)
    {
        ArgumentNullException.ThrowIfNull(additional);
        if (additional.StateBits < 0 || additional.IntermediateBits < 0 || additional.Operations < 0 ||
            additional.GcdSteps < 0 || additional.EstimatedBytes < 0 || additional.WorkUnits < 0 ||
            additional.InputBytes < 0 || additional.OutputBytes < 0)
            throw new ArgumentOutOfRangeException(nameof(additional));
        lock (gate)
        {
            if (checked(Usage.Operations + additional.Operations) > Profile.Limits.AllocationSteps)
                throw new CapacityExceededException("provider-allocation-steps");
            Charge(additional with { InputBytes = checked(Usage.InputBytes + additional.InputBytes),
                OutputBytes = checked(Usage.OutputBytes + additional.OutputBytes) });
        }
    }
    internal void Charge(ResourceRequirements additional)
    {
        lock (gate)
        {
            var next = Sum(Usage, additional); ResourceProof.Fits(next, Profile.Limits);
            observer?.Invoke(additional);
            Usage = next;
        }
    }
    internal static ResourceRequirements Sum(ResourceRequirements a, ResourceRequirements b) => new(
        Math.Max(a.StateBits, b.StateBits), Math.Max(a.IntermediateBits, b.IntermediateBits),
        checked(a.Operations + b.Operations), checked(a.GcdSteps + b.GcdSteps),
        checked(a.EstimatedBytes + b.EstimatedBytes), checked(a.WorkUnits + b.WorkUnits),
        Math.Max(a.InputBytes, b.InputBytes), Math.Max(a.OutputBytes, b.OutputBytes));
}
