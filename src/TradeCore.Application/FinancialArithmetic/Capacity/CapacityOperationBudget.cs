namespace TradeCore.Application.FinancialArithmetic.Capacity;

/// <summary>One shared budget for a complete operation, including numeric work, encoding,
/// hashing and journal preparation. Estimates are cumulative allocation/work units, not RSS
/// or a CLR allocator guarantee. No caller may reset this object mid-operation.</summary>
public sealed class CapacityOperationBudget
{
    public CapacityProfile Profile { get; }
    public ResourceRequirements Usage { get; private set; } = new(0, 0, 0, 0, 0, 0, 0, 0);
    public CapacityOperationBudget(CapacityProfile profile) => Profile = profile;
    public void Preflight(ResourceRequirements additional) => ResourceProof.Fits(Sum(Usage, additional), Profile.Limits);
    internal void PrepareWholeOperation(ResourceRequirements proof) => ResourceProof.Fits(proof, Profile.Limits);
    /// <summary>Provider implementations must charge their bounded infrastructure work before
    /// allocation. This does not certify an unverified provider's estimate.</summary>
    public void ChargeInfrastructure(long estimatedBytes, long workUnits)
    {
        if (estimatedBytes < 0 || workUnits < 0) throw new ArgumentOutOfRangeException(nameof(estimatedBytes));
        Charge(new(0, 0, 1, 0, estimatedBytes, workUnits, 0, 0));
    }
    internal void Charge(ResourceRequirements additional)
    {
        var next = Sum(Usage, additional); ResourceProof.Fits(next, Profile.Limits); Usage = next;
    }
    internal static ResourceRequirements Sum(ResourceRequirements a, ResourceRequirements b) => new(
        Math.Max(a.StateBits, b.StateBits), Math.Max(a.IntermediateBits, b.IntermediateBits),
        checked(a.Operations + b.Operations), checked(a.GcdSteps + b.GcdSteps),
        checked(a.EstimatedBytes + b.EstimatedBytes), checked(a.WorkUnits + b.WorkUnits),
        Math.Max(a.InputBytes, b.InputBytes), Math.Max(a.OutputBytes, b.OutputBytes));
}
