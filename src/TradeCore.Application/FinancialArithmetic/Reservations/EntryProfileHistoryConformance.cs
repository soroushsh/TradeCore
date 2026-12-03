using System.Numerics;

namespace TradeCore.Application.FinancialArithmetic.Reservations;

/// <summary>Trusted-host evidence for a metadata-only continuation, not a certificate
/// authorizing growth or epoch replacement. The capacity ID is explicit: its canonical
/// profile hash must equal the already pinned reservation hash; no ID conversion or
/// latest-version fallback is permitted. Payload equality is retained in entry receipts.</summary>
public sealed record EntryProfileHistoryEvidence(string CapacityProfileId, EntryOrderFacts Order,
    ReservationEpoch Epoch, BigInteger LifecycleVersion, Guid LifecycleHead, ReservationAmounts Retained);

internal static class EntryProfileHistoryConformance
{
    internal static string? Validate(EntryLifecycleSnapshot snapshot, EntryLifecycleCommand command)
    {
        var evidence = command.ProfileHistory!;
        var prior = snapshot.State;
        if (prior is null) return "missing-successor-lifecycle";
        if (command.Fill is not null || command.Attribution is not null ||
            command.Cancellation is not null || command.Unused is not null)
            return "unsupported-successor-financial-input";
        if (evidence.Order != command.Order || evidence.LifecycleVersion != prior.Version ||
            evidence.LifecycleHead != prior.Head)
            return "successor-lifecycle-binding";
        if (evidence.Epoch != snapshot.Reservation.Epoch) return "successor-epoch-binding";
        if (evidence.Retained is null || !evidence.Retained.IsNonnegative ||
            evidence.Retained != snapshot.Reservation.Remaining)
            return "incomplete-retained-evidence";
        var profile = snapshot.HistoricalProfile;
        if (string.IsNullOrEmpty(evidence.CapacityProfileId) || profile is null)
            return "historical-profile-unavailable";
        if (profile.Id != evidence.CapacityProfileId || profile.Version != evidence.Epoch.ProfileVersion ||
            profile.Hash != evidence.Epoch.ProfileHash)
            return "historical-profile-binding";
        if (command.EvaluationUtc.Offset != TimeSpan.Zero ||
            command.EvaluationUtc < prior.Eligibility.LatestEvaluationUtc)
            return "successor-chronology";
        return null;
    }
}
