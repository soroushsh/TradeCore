using System.Numerics;
using Npgsql;

namespace TradeCore.IntegrationTests;

// Zero-amount relational fixture only: these opaque bytes are not a valid financial
// admission or PDR request. It exercises dependency FK/transaction enforcement.
internal static class G02DependencySchemaFixture
{
    internal sealed record Root(Guid Reservation, Guid Domain, Guid Unit);
    internal static async Task<Root> Insert(G02SchemaFixture f, NpgsqlConnection db, NpgsqlTransaction tx)
    {
        var reservation = Guid.NewGuid(); var domain = Guid.NewGuid(); var unit = Guid.NewGuid();
        await using var c = f.Command(db, tx, """
            INSERT INTO tc_finance."UnitDefinitions" ("UnitId","UnitVersion","Asset","Kind","Scale","QuantumNumerator","QuantumDenominator","Grammar")
              VALUES (@unit,1,'\x55534454'::bytea,1,112,1,@quantum,'\x31'::bytea);
            INSERT INTO tc_finance."AccountingDomains" ("DomainId","ProfileId","ProfileVersion","ProfileHash","Kind") VALUES (@domain,@p,1,@profileHash,1);
            INSERT INTO tc_finance."DomainDimensions" ("DomainId","DimensionCode","UnitId","UnitVersion") SELECT @domain,d,@unit,1 FROM generate_series(1,4) d;
            INSERT INTO tc_finance."ParentTradeIntents" ("UserId","AccountId","VenueAccountId","ParentId","SourceId","SignalId","InstrumentId","ConfigurationRevision","DomainId","Direction","Mode","InitialRisk","LifetimeGrantedRisk","Version","Head","ProducingOperation","GenerationId","WriterGrantId")
              VALUES (@u,@a,@v,@parent,@parent,@parent,@parent,@parent,@domain,1,1,0,0,1,@op,@op,@op,@op);
            INSERT INTO tc_finance."EntryStages" ("UserId","AccountId","VenueAccountId","ParentId","StageId","Ordinal","AllocationRevision","FilledQuantity","PendingQuantity","PlannedQuantity","ValidatedReceipt","ReceivedUtc","DeadlineUtc","Version","Head","ProducingOperation","GenerationId","WriterGrantId")
              VALUES (@u,@a,@v,@parent,@stage,0,@op,0,0,0,'\x01'::bytea,'2000-01-01Z','2000-01-01T00:30:00Z',1,@op,@op,@op,@op);
            INSERT INTO tc_finance."Reservations" ("UserId","AccountId","VenueAccountId","ReservationId","ParentId","StageId","DomainId","Purpose","ActiveEpochId","Version","Head","ProducingOperation","GenerationId","WriterGrantId")
              VALUES (@u,@a,@v,@reservation,@parent,@stage,@domain,1,@epoch,1,@op,@op,@op,@op);
            INSERT INTO tc_finance."ReservationEpochs" ("UserId","AccountId","VenueAccountId","ReservationId","EpochId","DomainId","ProfileId","ProfileVersion","ProfileHash","AdmissionOperationId","Certificate","OriginalEnvelope")
              VALUES (@u,@a,@v,@reservation,@epoch,@domain,@p,1,@profileHash,@op,'\x01'::bytea,@bytes);
            INSERT INTO tc_finance."ReservationBalances" ("UserId","AccountId","VenueAccountId","ReservationId","EpochId","DomainId","DimensionCode","UnitId","UnitVersion","Granted","Remaining","Consumed","Released","Version","Head","ProducingOperation","GenerationId","WriterGrantId")
              SELECT @u,@a,@v,@reservation,@epoch,@domain,d,@unit,1,0,0,0,0,1,@op,@op,@op,@op FROM generate_series(1,4) d;
            INSERT INTO tc_finance."DependencySnapshots" ("UserId","AccountId","VenueAccountId","ReservationId","DependencyVersion","EpochId","LifecycleHead","OperationId","Complete","BoundaryUtc","CanonicalBytes","Digest","NodeCount","EdgeCount","RecordCount","WorkBytes","DomainId")
              VALUES (@u,@a,@v,@reservation,1,@epoch,@op,@op,true,'2000-01-01Z','\x01'::bytea,pg_catalog.sha256('\x01'::bytea),0,0,0,'\x01'::bytea,@domain);
            """); c.Parameters.AddWithValue("reservation", reservation); c.Parameters.AddWithValue("domain", domain); c.Parameters.AddWithValue("unit", unit);
        c.Parameters.AddWithValue("parent", Guid.NewGuid()); c.Parameters.AddWithValue("stage", Guid.NewGuid()); c.Parameters.AddWithValue("epoch", Guid.NewGuid()); c.Parameters.AddWithValue("quantum", BigInteger.Pow(10, 112));
        await c.ExecuteNonQueryAsync(); return new(reservation, domain, unit);
    }
}
