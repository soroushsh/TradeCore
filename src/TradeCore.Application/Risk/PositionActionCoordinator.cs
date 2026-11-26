namespace TradeCore.Application.Risk;

public sealed record PositionActionReceipt(PositionActionRequest Request, PositionActionDecision Decision);
public sealed record PositionActionRead(PositionActionState? State, PositionActionReceipt? Receipt);
public enum PositionActionCommit { Committed, Conflict }

/// <summary>
/// Implementations must scope reads by user and position. Commit must atomically compare
/// the position version, persist the complete next state and receipt, and enforce a
/// unique (user, position, idempotency key). A position mutation and its eventual fill,
/// balances and protections must share the same durable transaction. No implementation
/// may expose these decisions as permission to submit an order outside that transaction.
/// </summary>
public interface IPositionActionStore
{
    Task<PositionActionRead> ReadAsync(Guid userId, Guid positionId, string key, CancellationToken cancellationToken);
    Task<PositionActionCommit> TryCommitAsync(PositionActionRequest request, PositionActionDecision decision, CancellationToken cancellationToken);
}

/// <summary>Coordinates optimistic concurrency and durable idempotency; no execution adapter is connected.</summary>
public sealed class PositionActionCoordinator(IPositionActionValidator validator, IPositionActionStore store)
{
    public async Task<PositionActionDecision> ApplyAsync(PositionActionRequest request, CancellationToken cancellationToken)
    {
        static PositionActionDecision Reject(string code) => new(false, code, null);
        if (request is null || request.UserId == Guid.Empty || request.PositionId == Guid.Empty || string.IsNullOrWhiteSpace(request.IdempotencyKey) || request.IdempotencyKey.Length > 128)
            return Reject("invalid_input");
        var read = await store.ReadAsync(request.UserId, request.PositionId, request.IdempotencyKey, cancellationToken);
        if (read.State is null || read.State.UserId != request.UserId || read.State.PositionId != request.PositionId) return Reject("not_found");
        if (read.Receipt is not null) return read.Receipt.Request == request ? read.Receipt.Decision : Reject("idempotency_conflict");
        var decision = validator.Validate(read.State, request);
        if (!decision.Accepted) return decision;
        if (await store.TryCommitAsync(request, decision, cancellationToken) == PositionActionCommit.Committed) return decision;
        // A racing retry may already have committed this exact request.
        read = await store.ReadAsync(request.UserId, request.PositionId, request.IdempotencyKey, cancellationToken);
        if (read.State is null || read.State.UserId != request.UserId || read.State.PositionId != request.PositionId) return Reject("not_found");
        return read.Receipt is null ? Reject("version_conflict") : read.Receipt.Request == request ? read.Receipt.Decision : Reject("idempotency_conflict");
    }
}
