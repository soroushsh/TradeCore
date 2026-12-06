using TradeCore.Application.FinancialArithmetic.Capacity;
using static TradeCore.Application.FinancialArithmetic.Reservations.OwnedReservationRecovery;

namespace TradeCore.Application.FinancialArithmetic.Reservations;

/// <summary>Restricted same-profile Reduce-only adapter over the accepted exact coordinator.
/// No arbitrary registry/oracle callback or child budget. Rebase is outside this verifier's grammar.</summary>
internal static class BoundedOwnedRecoveryOracle
{
    internal static ReservationState Recover(ReservationJournalImage image, AdmissionEnvelope trustedRoot,
        RecoveryExpectation trustedHead, OwnedRecoveryProfiles profiles,
        CapacityOperationBudget native, OwnedRecoveryBudget budget)
    {
        budget.Visit(1); budget.Charge(calls: 1);
        Require(!image.Events.IsDefault);
        budget.Charge(records: image.Events.Length);
        var p = native.Profile;
        var f = new OwnedRecoveryFields(budget, p);
        f.Id(trustedHead.ProfileId); f.Number(trustedHead.Version); f.Number(trustedHead.TotalOperations);
        f.Text(trustedHead.HeadDigest, 64);
        Require(trustedHead.TotalOperations == image.Events.Length &&
            trustedHead.TotalOperations <= p.Limits.RecoveryOperations && trustedHead.ProfileVersion == p.Version);
        Equal(trustedHead.ProfileId, p.Id, budget);
        var root = Need(image.Origin);
        Need(root.Certificate); Need(root.Checkpoint);
        Envelope(trustedRoot);
        Certificate(root.Certificate);
        f.NativeFields(() => root.Checkpoint.Fields(true));
        f.Text(root.CanonicalCertificate, budget.Limits.CanonicalBytes); f.Reset();
        f.Text(root.CanonicalCheckpoint, budget.Limits.CanonicalBytes); f.Reset();
        Require(trustedRoot.RetainedOperations == 0 && trustedRoot.RetainedEvidenceBytes.IsZero &&
            trustedRoot.RetainedWorkUnits.IsZero);
        budget.Compare(checked(8L * budget.Limits.CanonicalBytes));
        var initial = CloseReservation.RestoreInitial(root.Certificate, trustedRoot, profiles, native);
        var snapshot = ReservationCheckpoint.Create(initial, trustedRoot.CounterHighWater, 0,
            root.Certificate.Evidence.BaseBytes, root.Certificate.CloseRequirements.WorkUnits, "ROOT", native);
        Require(snapshot == root.Checkpoint);
        var cert = root.Certificate.Encode(native); budget.Copy(checked(2L * cert.Count));
        Equal(root.CanonicalCertificate, cert.Text(), budget);
        var checkpoint = snapshot.Encode(root.Certificate, native); budget.Copy(checked(2L * checkpoint.Count));
        Equal(root.CanonicalCheckpoint, checkpoint.Text(), budget);
        budget.Visit(1);
        var state = new ReservationState(root.Certificate, snapshot);
        for (var i = 0; i < image.Events.Length; i++)
        {
            budget.Visit(8);
            var entry = Need(image.Events[i]); var command = Need(entry.Command); Need(entry.Receipt); Need(entry.Receipt.Next);
            Require(command.Action == ReservationAction.Reduce);
            f.Id(command.OperationId); f.Reset(); f.Id(command.ProfileId); f.Reset();
            Require(command.ProfileVersion == p.Version);
            Equal(command.ProfileId, p.Id, budget);
            Certificate(Need(entry.NextCertificate));
            f.NativeFields(() => command.Fields(trustedRoot.ScopeId));
            f.NativeFields(() => entry.Receipt.Next.Fields(true));
            f.Text(entry.Receipt.OperationId, budget.Limits.IdentifierBytes); f.Reset();
            f.Text(entry.Receipt.RequestHash, 64); f.Reset();
            f.Text(entry.Receipt.PreviousDigest, 64); f.Reset();
            f.Number(entry.Receipt.PreviousVersion); f.Number(entry.Receipt.PostedGross);
            f.Number(entry.Receipt.Fee); f.Number(entry.Receipt.ReleasedMargin);
            f.Number(entry.Receipt.ResidualChange.Numerator); f.Number(entry.Receipt.ResidualChange.Denominator); f.Reset();
            f.Text(entry.CanonicalEvidence, budget.Limits.CanonicalBytes); f.Reset();
            for (var j = 0; j < i; j++)
            {
                budget.Visit(1);
                var other = image.Events[j].Command.OperationId;
                budget.Compare(checked(2L * (other.Length + command.OperationId.Length)));
                Require(!string.Equals(other, command.OperationId, StringComparison.Ordinal));
            }
            budget.Compare(checked(8L * budget.Limits.CanonicalBytes));
            var (proof, evidence) = ResourceProof.Complete(p, state.Certificate.Envelope);
            native.PrepareWholeOperation(proof);
            // The same native ledger and its outer observer remain live across every event.
            native.Charge(ResourceProof.IndexCost(p));
            var hash = ReservationCoordinator.HashRequest(trustedRoot.ScopeId, command, p, proof, evidence, native);
            var expected = ReservationCoordinator.Prepare(state, trustedRoot.ScopeId, command, p, hash, profiles, native).Event;
            Require(expected == entry);
            budget.Visit(1);
            state = new(entry.NextCertificate, entry.Receipt.Next);
        }
        budget.Compare(checked(4L * budget.Limits.CanonicalBytes));
        Require(state.Checkpoint.Version == trustedHead.Version && state.Checkpoint.Digest == trustedHead.HeadDigest);
        return state;

        void Envelope(AdmissionEnvelope e)
        {
            Need(e); Need(e.Anchor); f.Id(e.ScopeId); f.Reset();
            f.NativeFields(e.Fields);
        }

        void Certificate(CapacityCertificate c)
        {
            budget.Visit(8);
            Need(c); Need(c.Economic); Need(c.CloseRequirements); Need(c.Headroom); Need(c.CreationUsage); Need(c.Evidence);
            Envelope(Need(c.Envelope));
            f.Id(c.ProfileId); f.Reset(); f.Text(c.ProfileHash, 64); f.Reset();
            Require(c.ProfileVersion == p.Version);
            Equal(c.ProfileId, p.Id, budget); Equal(c.ProfileHash, p.Hash, budget);
            f.NativeFields(() => c.Fields(true));
        }
    }
}
