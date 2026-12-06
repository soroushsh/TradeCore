using System.Data;
using Npgsql;

namespace TradeCore.Infrastructure.Persistence.G02;

// Commits operational observations only. Never executes finance or mints permits.
internal static class RetentionOutcomeRepository
{
    internal sealed record Stored(RetentionAttemptStatus Status,int Ordinal,byte[] Evidence,bool SafetyStop);

    internal static async Task<Stored> ObserveAsync(NpgsqlConnection operational,TrustedRetentionResolutionIdentity current,
        RetentionOutcomeEvidence evidence,CancellationToken cancellationToken=default)
    {
        ArgumentNullException.ThrowIfNull(operational);ArgumentNullException.ThrowIfNull(current);ArgumentNullException.ThrowIfNull(evidence);
        var original=evidence.Original;var owner=current.Owner;
        if(operational.State!=ConnectionState.Open || operational.Host!="localhost" || operational.Port!=5432 ||
            operational.Database!="tradecore_paper_test" || System.Transactions.Transaction.Current is not null ||
            new NpgsqlConnectionStringBuilder(operational.ConnectionString).Multiplexing || owner!=original.Context.Owner)
            throw new InvalidOperationException("Separate owned operational development connection required.");
        await using var tx=await operational.BeginTransactionAsync(IsolationLevel.Serializable,cancellationToken);
        await using var command=new NpgsqlCommand("""
            SELECT * FROM tc_finance.observe_retention_attempt_v1(@u,@a,@v,@op,@start,@command,@observation)
            """,operational,tx);
        AddScope(command);command.Parameters.AddWithValue("command",original.Command.ToArray());command.Parameters.AddWithValue("observation",evidence.Encode());
        Stored result;
        await using(var reader=await command.ExecuteReaderAsync(cancellationToken))
        {
            if(!await reader.ReadAsync(cancellationToken))throw Integrity();
            result=new((RetentionAttemptStatus)reader.GetInt32(0),reader.GetInt32(1),reader.GetFieldValue<byte[]>(2),reader.GetBoolean(3));
            RetentionAttemptRepository.OneUsePermit.ValidateProjection(original,reader.GetFieldValue<DateTimeOffset>(7),reader.GetFieldValue<DateTimeOffset>(8),reader.GetInt64(9),reader.GetGuid(10));
            if(!Enum.IsDefined(result.Status) || result.Ordinal is <1 or >9 ||
                reader.GetGuid(4)!=current.Principal || reader.GetGuid(5)!=current.Deployment || reader.GetGuid(6)!=current.Writer ||
                await reader.ReadAsync(cancellationToken))throw Integrity();
            if(result.SafetyStop)
            {
                if(result.Ordinal!=9 || result.Evidence.Length!=86 || result.Status!=RetentionAttemptStatus.Unknown ||
                    !(result.Evidence.AsSpan(0,6).SequenceEqual("TAEX1\0"u8) || result.Evidence.AsSpan(0,6).SequenceEqual("TACN1\0"u8)) ||
                    !result.Evidence.AsSpan(6,32).SequenceEqual(System.Security.Cryptography.SHA256.HashData(original.Encode())))throw Integrity();
            }
            else if(!result.Evidence.AsSpan().SequenceEqual(evidence.Encode()))throw Integrity();
        }
        // Failure/lost ACK remains unresolved. It never authorizes financial retry.
        await tx.CommitAsync(cancellationToken);return result;

        void AddScope(NpgsqlCommand query)
        {
            foreach(var (name,value) in new (string,object)[]{("u",owner.UserId),("a",owner.AccountId),("v",owner.VenueAccountId),
                ("op",original.Context.OriginalOperationId),("start",original.Encode())})query.Parameters.AddWithValue(name,value);
        }
    }
    private static InvalidOperationException Integrity()=>new("Durable owned outcome is inconsistent; reconciliation remains required.");
}
