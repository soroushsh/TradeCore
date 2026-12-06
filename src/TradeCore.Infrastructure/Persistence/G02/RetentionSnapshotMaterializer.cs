using System.Globalization;
using System.Numerics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using TradeCore.Application.FinancialArithmetic.Envelopes;
using TradeCore.Application.FinancialArithmetic.Reservations;

namespace TradeCore.Infrastructure.Persistence.G02;

// Only the dedicated runtime loader may turn this consistency result into a locked
// invocation. Parsing detached JSON never supplies authentication or write authority.
internal static class RetentionSnapshotMaterializer
{
    internal sealed record Materialized(EntryLifecycleSnapshot Snapshot, EntryFacts<EntryLifecycleReceipt> History,
        RetentionRecordCodec.AuthorityTuple Authority, ProtectedDependencyWork Work, Guid Principal,
        Guid Deployment, Guid Writer, Guid Generation, Guid Grant);

    internal static Materialized Decode(JsonElement root, ReservationOwner owner, ProtectedDependencyWork originalWork)
    {
        if (root.GetProperty("replay").GetBoolean() || !originalWork.IsWithinLimit) throw Invalid();
        var bootBytes = Bytes(root,"bootstrap",65_536); var sealedOriginal=RetentionBootstrapSealCodec.Decode(bootBytes);var boot=sealedOriginal.Original;
        originalWork=RetentionBootstrapSealCodec.Charge(bootBytes,sealedOriginal,originalWork);
        var order = boot.InitialCommand.Order; var id = order.Receipt.Identity; var epoch = order.Epoch;
        if (id.Owner != owner || G(root,"parent")!=id.ParentTradeId || G(root,"stage")!=id.StageId ||
            G(root,"source")!=id.Signal.SourceId || G(root,"signal")!=id.Signal.SignalId || G(root,"instrument")!=id.InstrumentId ||
            root.GetProperty("direction").GetInt32()!=(int)id.Direction || G(root,"epoch")!=epoch.EpochId ||
            G(root,"profileId")!=epoch.ProfileId || root.GetProperty("profileVersion").GetInt64()!=epoch.ProfileVersion ||
            !Convert.FromHexString(root.GetProperty("profileHash").GetString()!).AsSpan().SequenceEqual(Convert.FromHexString(epoch.ProfileHash)) ||
            root.GetProperty("domainKind").GetInt32()!=1) throw Invalid();
        var profile = RetentionRecordCodec.DecodeProfile(Bytes(root,"profile",65_536));
        if (profile.Hash!=boot.Profile.Hash || profile.Id!=boot.Profile.Id || profile.Version!=boot.Profile.Version ||
            !Bytes(root,"profileTextId",256).AsSpan().SequenceEqual(Encoding.UTF8.GetBytes(profile.Id)) ||
            !Bytes(root,"profile",65_536).AsSpan().SequenceEqual(RetentionRecordCodec.EncodeProfile(boot.Profile)) ||
            !Bytes(root,"admission",65_536).AsSpan().SequenceEqual(RetentionRecordCodec.EncodeAdmission(boot.Admission)) ||
            G(root,"admissionOperation")!=boot.Admission.Request.OperationId) throw Invalid();
        // This endpoint retains the original admission. It cannot authorize changed
        // parent/stage/resource projections without a separately validated writer.
        var admissionOperation=boot.Admission.Request.OperationId;
        var initialOperation=boot.InitialCommand.OperationId;
        if(G(root,"configurationRevision")!=order.Receipt.ConfigurationRevision ||
            N(root,"parentVersion")!=1 || G(root,"parentHead")!=admissionOperation || G(root,"parentOperation")!=admissionOperation ||
            N(root,"initialRisk")!=boot.Admission.Next.Granted.Risk.Value || N(root,"lifetimeGrantedRisk")!=boot.Admission.Next.Granted.Risk.Value ||
            N(root,"reservationVersion")!=boot.Admission.Next.Version || G(root,"reservationHead")!=boot.Admission.Next.Head ||
            G(root,"reservationOperation")!=admissionOperation || N(root,"stageVersion")!=1 || G(root,"stageHead")!=initialOperation ||
            G(root,"stageOperation")!=initialOperation || root.GetProperty("stageOrdinal").GetInt32()!=0 ||
            G(root,"allocationRevision")!=initialOperation || N(root,"filledQuantity")!=0 ||
            N(root,"pendingQuantity")!=order.AcceptedQuantity.Value || N(root,"plannedQuantity")!=order.AcceptedQuantity.Value ||
            root.GetProperty("receivedUtc").GetDateTimeOffset()!=order.Receipt.ReceivedUtc ||
            root.GetProperty("deadlineUtc").GetDateTimeOffset()!=order.Receipt.DeadlineUtc) throw Invalid();
        var state=RetentionRecordCodec.DecodeState(Bytes(root,"state",RetentionRecordCodec.MaximumStateBytes));
        if(state.Order!=order || state.Version!=N(root,"lifecycleVersion") || state.Head!=G(root,"lifecycleHead") ||
            G(root,"order")!=order.OrderId || G(root,"orderGeneration")!=order.OrderGeneration) throw Invalid();
        var amounts=root.GetProperty("balances"); var units=root.GetProperty("units");
        if(amounts.GetArrayLength()!=4 || units.GetArrayLength()!=4) throw Invalid();
        var granted=new BigInteger[4];var remaining=new BigInteger[4];var consumed=new BigInteger[4];var released=new BigInteger[4];
        for(var i=0;i<4;i++)
        {
            var balance=amounts[i];var unit=units[i];var scale=i<2?112:0;
            if(balance.GetProperty("dimension").GetInt32()!=i+1 || unit.GetProperty("dimension").GetInt32()!=i+1 ||
                G(balance,"unit")!=G(unit,"unit") ||
                balance.GetProperty("unitVersion").GetInt64()!=unit.GetProperty("unitVersion").GetInt64() ||
                unit.GetProperty("unitVersion").GetInt64()<=0 || unit.GetProperty("scale").GetInt32()!=scale ||
                unit.GetProperty("kind").GetInt32()!=(i<2?1:i) || N(unit,"numerator")!=1 ||
                N(unit,"denominator")!=BigInteger.Pow(10,scale) ||
                !Bytes(unit,"asset",256).AsSpan().SequenceEqual(Encoding.UTF8.GetBytes(i<2?"USDT":profile.Id)) ||
                !Bytes(unit,"grammar",256).AsSpan().SequenceEqual("g02-unit-v1"u8)) throw Invalid();
            granted[i]=N(balance,"granted");remaining[i]=N(balance,"remaining");consumed[i]=N(balance,"consumed");released[i]=N(balance,"released");
            foreach(var n in new[]{granted[i],remaining[i],consumed[i],released[i]})
                if(n.Sign<0 || n.GetBitLength()>profile.Limits.IntegerBits) throw Invalid();
            if(granted[i]!=remaining[i]+consumed[i]+released[i]) throw Invalid();
        }
        ReservationAmounts Vector(BigInteger[] a)=>new(new(a[0]),new(a[1]),a[2],a[3]);
        var resource=new ReservationAccountState(id,epoch,N(root,"reservationVersion"),G(root,"reservationHead"),
            Vector(granted),Vector(remaining),Vector(consumed),Vector(released));
        if(resource.Granted!=boot.Admission.Next.Granted || resource.Consumed!=state.Consumed || resource.Released!=state.Released) throw Invalid();
        var dependency=ProtectedDependencyPersistenceCodec.Decode(Bytes(root,"dependency",65_536),order);
        if(dependency.Version!=root.GetProperty("dependencyVersion").GetInt64() || dependency.Head!=G(root,"dependencyHead") ||
            dependency.Complete!=root.GetProperty("dependencyComplete").GetBoolean() || dependency.History.Count!=root.GetProperty("dependencyRecords").GetInt32() ||
            dependency.IntegerBits!=profile.Limits.IntegerBits || RetentionRecordCodec.DecodeWork(Bytes(root,"dependencyWork",86))!=dependency.CaptureWork)
            throw Invalid();
        ValidateMembers(root,dependency,amounts,sealedOriginal.Obligations,bootBytes);
        // Current dependency revision creation is still the original bounded bootstrap.
        // A later dependency-observation writer needs its own authenticated plan before
        // this boundary can accept a replacement root.
        if(G(root,"dependencyOperation")!=boot.Admission.Request.OperationId ||
            !Bytes(root,"dependency",65_536).AsSpan().SequenceEqual(ProtectedDependencyPersistenceCodec.Encode(boot.Dependencies)) ||
            !Bytes(root,"dependencySeal",65_536).AsSpan().SequenceEqual(bootBytes)) throw Invalid();
        ValidateBootstrapReceipts(root,boot,bootBytes,owner);
        ValidateBootstrapFinancialMembers(root,boot,amounts);
        var auth=root.GetProperty("authority");var fence=N(auth,"fence");
        var authority=new RetentionRecordCodec.AuthorityTuple(N(auth,"recoveryVersion"),N(auth,"authorizationVersion"),G(auth,"authorizationHead"),
            G(auth,"permissionRevision"),N(auth,"accountVersion"),G(auth,"accountHead"),N(auth,"writerVersion"),state.Version,state.Head,
            N(root,"parentVersion"),G(root,"parentHead"),resource.Version,resource.Head,dependency.Version,dependency.Head);
        if(fence<=0 || new[]{authority.RecoveryVersion,authority.AuthorizationVersion,authority.AccountVersion,authority.WriterAuthorityVersion,
            authority.ParentVersion,authority.ReservationVersion}.Any(n=>n<1)) throw Invalid();
        var historyJson=root.GetProperty("history");if(historyJson.GetArrayLength()>127)throw Invalid();
        var carriers=new List<RetentionHistoryCodec.Entry>();long historyBytes=0;
        foreach(var h in historyJson.EnumerateArray())
        {
            var carrier=new RetentionHistoryCodec.Entry(Bytes(h,"command",65_536),Bytes(h,"before",1_048_576),Bytes(h,"after",1_048_576),
                Bytes(h,"work",86),Bytes(h,"result",65_536),new(h.GetProperty("dependencyVersion").GetInt64(),G(h,"dependencyHead")));
            var command=RetentionRecordCodec.DecodeCommand(carrier.Command);var before=RetentionRecordCodec.DecodeState(carrier.BeforeState);
            var after=RetentionRecordCodec.DecodeState(carrier.AfterState);var work=RetentionRecordCodec.DecodeWork(carrier.Work);
            var historicalRoot=ProtectedDependencyPersistenceCodec.Decode(Bytes(h,"dependency",65_536),order);
            var envelopeBytes=Bytes(h,"envelope",65_536);var sealBytes=Bytes(h,"seal",1_048_576);
            historyBytes+=carrier.Command.Length+carrier.BeforeState.Length+carrier.AfterState.Length+carrier.Work.Length+carrier.Result.Length+envelopeBytes.Length+sealBytes.Length;
            if(historyBytes>1_048_576 || G(h,"operation")!=command.OperationId || historicalRoot.Version!=carrier.OriginalDependency.Version ||
                historicalRoot.Head!=carrier.OriginalDependency.Head)throw Invalid();
            var envelope=DecodeEnvelope(envelopeBytes,owner);
            ValidateEnvelope(envelope,command,profile.Id,before.Version);
            var ws=RetentionRecordCodec.DecodeWriteSet(sealBytes);
            if(ws.Owner!=owner || ws.OperationId!=command.OperationId || !ws.Envelope.AsSpan().SequenceEqual(envelopeBytes) ||
                !ws.Command.AsSpan().SequenceEqual(carrier.Command) || !ws.BeforeState.AsSpan().SequenceEqual(carrier.BeforeState) ||
                !ws.AfterState.AsSpan().SequenceEqual(carrier.AfterState) || ws.Work!=work ||
                ws.BeforeAuthority.LifecycleVersion!=before.Version || ws.BeforeAuthority.LifecycleHead!=before.Head ||
                ws.AfterAuthority!=(ws.BeforeAuthority with{AccountVersion=ws.BeforeAuthority.AccountVersion+1,AccountHead=command.OperationId,
                    LifecycleVersion=after.Version,LifecycleHead=after.Head})) throw Invalid();
            var historical=new EntryLifecycleSnapshot(owner,fence,fence,ws.BeforeAuthority.AccountVersion,new(epoch.ProfileId,epoch.ProfileVersion,epoch.ProfileHash),
                resource,boot.Admission,before,null,profile,historicalRoot,carriers.Count+3);
            var prepared=EntryLifecyclePlan.Prepare(historical,command,envelope.Work.Cumulative);
            if(prepared.Plan is not {} p || p.Effects.Count!=0 || !p.IsValidFor(historical,out var checkedWork) ||
                !RetentionRecordCodec.EncodeState(p.Next).AsSpan().SequenceEqual(carrier.AfterState) ||
                !Covers(work,checkedWork) || work.StagePasses<1 || work.CommitPasses<1)throw Invalid();
            carriers.Add(carrier);
        }
        var history=RetentionHistoryCodec.DecodeWithOriginal(carriers,state,resource.Remaining,new(boot.InitialCommand,boot.InitialState,EntryLifecycleStatus.Staged));
        var validation=ProtectedDependencyEvaluator.ValidateCallerHistory(history,state,resource,originalWork,profile.Limits.IntegerBits);
        if(validation.Outcome!=ProtectedDependencyOutcome.Retain)throw Invalid();
        ValidateObligations(root,sealedOriginal.Obligations);
        var snapshot=new EntryLifecycleSnapshot(owner,fence,fence,authority.AccountVersion,new(epoch.ProfileId,epoch.ProfileVersion,epoch.ProfileHash),
            resource,boot.Admission,state,null,profile,dependency,history.Count+2);
        return new(snapshot,history,authority,validation.Work,G(auth,"principal"),G(auth,"deployment"),G(auth,"writer"),G(auth,"generation"),G(auth,"grant"));
    }

    internal static void ValidateEnvelope(WriterEnvelope e,EntryLifecycleCommand c,string profileId,BigInteger lifecycleVersion)
    {
        var o=c.Order;var id=o.Receipt.Identity;
        if(e.Namespace!="g02.retain-protection.v1" || e.Action!=WriterEnvelopeAction.RetainProtection || e.Target.ParentId!=id.ParentTradeId ||
            e.Target.StageId!=id.StageId || e.Target.PositionId is not null || e.Target.EpochId!=o.Epoch.EpochId || e.Origin.SourceId!=id.Signal.SourceId ||
            e.Origin.SignalId!=id.Signal.SignalId || e.Origin.OrderGeneration!=o.OrderGeneration || e.Origin.FillId is not null ||
            e.Profile.Id!=profileId || e.Profile.Version!=o.Epoch.ProfileVersion || !e.Profile.Hash.AsSpan().SequenceEqual(Convert.FromHexString(o.Epoch.ProfileHash)) ||
            e.DeadlineUtc!=o.Receipt.DeadlineUtc || e.ObservedUtc!=c.EvaluationUtc || e.PinnedFacts.Length!=0 ||
            !e.ExpectedVersions.Select(v=>v.Kind).SequenceEqual(new[]{WriterVersionKind.Account,WriterVersionKind.Parent,WriterVersionKind.Order,WriterVersionKind.Reservation}) ||
            e.ExpectedVersions[2].Version!=lifecycleVersion || c.Dependency is null || c.Fill is not null || c.Attribution is not null ||
            c.Cancellation is not null || c.Unused is not null || c.ProfileHistory is not null || c.Dependency.RequestedChange is not null ||
            c.Dependency.RequestedAmounts is not null)throw Invalid();
        // Missing Facts remains an explicit accepted Hold variant. Its exact empty
        // inner representation is selected by the participant contract, never inferred.
        if(c.Dependency.Facts is {} facts && !e.InnerPayload.AsSpan().SequenceEqual(ProtectedDependencyPersistenceCodec.Encode(facts)))throw Invalid();
    }

    private static void ValidateBootstrapReceipts(JsonElement root,RetentionBootstrapCodec.Artifacts boot,byte[] bootstrap,ReservationOwner owner)
    {
        var receipts=root.GetProperty("bootstrapReceipts");if(receipts.GetArrayLength()!=2)throw Invalid();var seen=new HashSet<Guid>();
        foreach(var row in receipts.EnumerateArray())
        {
            var operation=G(row,"operation");if(!seen.Add(operation))throw Invalid();
            var initial=operation==boot.InitialCommand.OperationId;
            if(!initial && operation!=boot.Admission.Request.OperationId)throw Invalid();
            var bytes=Bytes(row,"envelope",65_536);var envelope=DecodeEnvelope(bytes,owner);
            var encoded=WriterEnvelopeCodec.Encode(envelope,new(WriterEnvelopeCodec.OperationWork));
            var order=boot.InitialCommand.Order;var id=order.Receipt.Identity;
            if(envelope.Namespace!="g02.synthetic-bootstrap.v1" || envelope.IdempotencyKey!=operation.ToString("N") ||
                envelope.Action!=WriterEnvelopeAction.RetainProtection || envelope.Origin!=new WriterOrigin(id.Signal.SourceId,id.Signal.SignalId,null,order.OrderGeneration,null) ||
                envelope.Target!=new WriterTarget(id.ParentTradeId,id.StageId,null,1,null,order.Epoch.EpochId) ||
                envelope.ExpectedVersions.Length!=0 || envelope.PinnedFacts.Length!=0 || envelope.ObservedUtc!=order.Receipt.ReceivedUtc ||
                envelope.DeadlineUtc!=order.Receipt.DeadlineUtc || envelope.InnerGrammar!="PDR-S1" || envelope.WorkGrammar!="PDR-W1" ||
                envelope.Work!=new WriterWorkFloors(boot.Dependencies.CaptureWork,new(),boot.Dependencies.CaptureWork) ||
                envelope.Profile.Id!=boot.Profile.Id || envelope.Profile.Version!=boot.Profile.Version ||
                !envelope.Profile.Hash.AsSpan().SequenceEqual(Convert.FromHexString(boot.Profile.Hash)) ||
                envelope.Target.ParentId!=boot.Admission.Request.Identity.ParentTradeId || envelope.Target.StageId!=boot.Admission.Request.Identity.StageId ||
                envelope.Target.EpochId!=boot.Admission.Request.Epoch.EpochId ||
                !envelope.InnerPayload.AsSpan().SequenceEqual(ProtectedDependencyPersistenceCodec.Encode(boot.Dependencies)) ||
                !Convert.FromHexString(row.GetProperty("digest").GetString()!).AsSpan().SequenceEqual(Convert.FromHexString(encoded.Digest)) ||
                !Bytes(row,"seal",65_536).AsSpan().SequenceEqual(bootstrap) ||
                !Convert.FromHexString(row.GetProperty("sealDigest").GetString()!).AsSpan().SequenceEqual(SHA256.HashData(bootstrap)) ||
                !Bytes(row,"result",65_536).AsSpan().SequenceEqual(initial?RetentionRecordCodec.EncodeState(boot.InitialState):RetentionRecordCodec.EncodeAdmission(boot.Admission)) ||
                row.GetProperty("effects").GetInt32()!=(initial?0:1) || row.GetProperty("sealEffects").GetInt32()!=(initial?0:1) ||
                !Bytes(row,"namespace",256).AsSpan().SequenceEqual("g02.synthetic-bootstrap.v1"u8) ||
                !Bytes(row,"key",256).AsSpan().SequenceEqual(Encoding.UTF8.GetBytes(operation.ToString("N"))) ||
                row.GetProperty("action").GetInt32()!=2 || !Bytes(row,"grammar",256).AsSpan().SequenceEqual("TCWE-v1"u8))throw Invalid();
            if(!initial && (!bytes.AsSpan().SequenceEqual(Bytes(root,"originalEnvelope",65_536)) ||
                !bytes.AsSpan().SequenceEqual(Bytes(root,"dependencyEnvelope",65_536))))throw Invalid();
        }
    }

    private static void ValidateBootstrapFinancialMembers(JsonElement root,RetentionBootstrapCodec.Artifacts boot,JsonElement balances)
    {
        var events=root.GetProperty("bootstrapEvents");var amounts=root.GetProperty("bootstrapAmounts");var effects=root.GetProperty("bootstrapEffects");
        if(events.GetArrayLength()!=1 || amounts.GetArrayLength()!=4 || effects.GetArrayLength()!=1)throw Invalid();
        var operation=boot.Admission.Request.OperationId;var id=boot.Admission.Request.Identity;var e=events[0];var effect=effects[0];
        if(N(e,"version")!=1 || G(e,"id")!=operation || G(e,"operation")!=operation || G(e,"epoch")!=boot.Admission.Request.Epoch.EpochId ||
            e.GetProperty("ordinal").GetInt32()!=0 || N(e,"previousVersion")!=0 || G(e,"previousHead")!=id.ReservationId || G(e,"head")!=operation ||
            G(e,"domain")!=G(root,"domain") || !Bytes(e,"grammar",256).AsSpan().SequenceEqual("admit-v1"u8) ||
            !Bytes(e,"evidence",65_536).AsSpan().SequenceEqual(RetentionRecordCodec.EncodeAdmission(boot.Admission)) ||
            G(effect,"operation")!=operation || effect.GetProperty("ordinal").GetInt32()!=0 || effect.GetProperty("kind").GetInt32()!=1 ||
            G(effect,"reservation")!=id.ReservationId || N(effect,"version")!=1 || G(effect,"before")!=id.ReservationId || G(effect,"after")!=operation)throw Invalid();
        for(var i=0;i<4;i++)
        {
            var a=amounts[i];var b=balances[i];
            if(a.GetProperty("dimension").GetInt32()!=i+1 || G(a,"domain")!=G(root,"domain") || G(a,"unit")!=G(b,"unit") ||
                a.GetProperty("unitVersion").GetInt64()!=b.GetProperty("unitVersion").GetInt64() || N(a,"granted")!=N(b,"granted") ||
                N(a,"remaining")!=N(b,"granted") || N(a,"consumed")!=0 || N(a,"released")!=0)throw Invalid();
        }
    }

    private static void ValidateObligations(JsonElement root,EntryFacts<RetentionObligationCertificate> originals)
    {
        var rows=root.GetProperty("obligations");if(rows.GetArrayLength()!=originals.Count)throw Invalid();
        var expected=originals.ToDictionary(c=>c.ObligationId);
        foreach(var row in rows.EnumerateArray())
        {
            if(!expected.Remove(G(row,"id"),out var c) || G(row,"parent")!=c.ParentId || G(row,"stage")!=c.StageId ||
                G(row,"reservation")!=c.ReservationId || G(row,"epoch")!=c.EpochId || NG(row,"position")!=c.PositionId || NG(row,"protection")!=c.ProtectionId ||
                G(row,"generation")!=c.GenerationId || G(row,"grant")!=c.WriterGrantId || G(row,"head")!=c.Head ||
                G(row,"operation")!=c.ProducingOperation || N(row,"version")!=c.Version || row.GetProperty("status").GetInt32()!=c.Status ||
                c.GenerationId!=G(root.GetProperty("authority"),"generation") || c.WriterGrantId!=G(root.GetProperty("authority"),"grant") ||
                !Bytes(row,"dependencyId",256).AsSpan().SequenceEqual(Encoding.UTF8.GetBytes(c.MemberId)) ||
                !Bytes(row,"certificate",65_536).AsSpan().SequenceEqual(RetentionRecordCodec.EncodeObligation(c)) ||
                !Bytes(row,"retained",65_536).AsSpan().SequenceEqual(RetentionRecordCodec.EncodeObligationVector(c.Retained)))throw Invalid();
        }
        if(expected.Count!=0)throw Invalid();
    }

    private static void ValidateMembers(JsonElement root,ProtectedDependencyFacts facts,JsonElement balances,
        EntryFacts<RetentionObligationCertificate> obligations,byte[] bootstrap)
    {
        var members=root.GetProperty("members");var edges=root.GetProperty("edges");var buckets=root.GetProperty("buckets");
        if(members.GetArrayLength()!=facts.Nodes.Count || edges.GetArrayLength()!=facts.Edges.Count || buckets.GetArrayLength()!=facts.Nodes.Count*4)throw Invalid();
        var nodes=facts.Nodes.ToDictionary(n=>Convert.ToHexString(Encoding.UTF8.GetBytes(n.Id)),StringComparer.Ordinal);
        foreach(var row in members.EnumerateArray())
        {
            if(!nodes.Remove(Convert.ToHexString(Bytes(row,"id",256)),out var node))throw Invalid();
            var certificate=obligations.SingleOrDefault(c=>c.MemberId==node.Id);
            if(G(row,"order")!=node.OrderId ||
                G(row,"generation")!=node.Generation || row.GetProperty("state").GetInt32()!=(int)node.State ||
                row.GetProperty("purpose").GetInt32()!=(int)node.Purpose || NG(row,"position")!=certificate?.PositionId ||
                NG(row,"protection")!=certificate?.ProtectionId || NG(row,"obligation")!=certificate?.ObligationId ||
                !Bytes(row,"canonical",65_536).AsSpan().SequenceEqual(certificate is null?ProtectedDependencyPersistenceCodec.Encode(facts):bootstrap))throw Invalid();
        }
        for(var i=0;i<facts.Edges.Count;i++)
        {
            var row=edges[i];var edge=facts.Edges[i];
            if(row.GetProperty("ordinal").GetInt32()!=i || !Bytes(row,"from",256).AsSpan().SequenceEqual(Encoding.UTF8.GetBytes(edge.From)) ||
                !Bytes(row,"to",256).AsSpan().SequenceEqual(Encoding.UTF8.GetBytes(edge.To)))throw Invalid();
        }
        var expected=new Dictionary<(string,int),(BigInteger,Guid,long)>();
        foreach(var node in facts.Nodes)
        {
            var a=node.Retained;var vector=new[]{a.Margin.Value,a.Risk.Value,a.Logical,a.ProtectedClose};
            for(var i=0;i<4;i++)expected.Add((Convert.ToHexString(Encoding.UTF8.GetBytes(node.BucketId)),i+1),(vector[i],G(balances[i],"unit"),balances[i].GetProperty("unitVersion").GetInt64()));
        }
        foreach(var row in buckets.EnumerateArray())
            if(!expected.Remove((Convert.ToHexString(Bytes(row,"bucket",256)),row.GetProperty("dimension").GetInt32()),out var value) ||
                N(row,"amount")!=value.Item1 || G(row,"unit")!=value.Item2 || row.GetProperty("unitVersion").GetInt64()!=value.Item3)throw Invalid();
        if(expected.Count!=0)throw Invalid();
    }

    private static WriterEnvelope DecodeEnvelope(byte[] bytes,ReservationOwner owner)=>WriterEnvelopeCodec.Decode(bytes,
        new(owner.UserId,owner.AccountId,owner.VenueAccountId),new(WriterEnvelopeCodec.OperationWork));
    internal static bool Covers(ProtectedDependencyWork total,ProtectedDependencyWork floor)=>total.IsWithinLimit && floor.IsWithinLimit &&
        total.Nodes>=floor.Nodes && total.Edges>=floor.Edges && total.Records>=floor.Records && total.Identifiers>=floor.Identifiers &&
        total.IdentifierBytes>=floor.IdentifierBytes && total.Bytes>=floor.Bytes && total.Vectors>=floor.Vectors &&
        total.StagePasses>=floor.StagePasses && total.CommitPasses>=floor.CommitPasses && total.Checks>=floor.Checks;
    private static Guid G(JsonElement e,string p){var g=e.GetProperty(p).GetGuid();return g==Guid.Empty?throw Invalid():g;}
    private static Guid? NG(JsonElement e,string p)=>e.GetProperty(p).ValueKind==JsonValueKind.Null?null:G(e,p);
    private static BigInteger N(JsonElement e,string p)
    {
        var text=e.GetProperty(p).GetString();if(text is null || text.Length is <1 or >19730 ||
            !BigInteger.TryParse(text,NumberStyles.AllowLeadingSign,CultureInfo.InvariantCulture,out var n) ||
            n.ToString(CultureInfo.InvariantCulture)!=text || n.Sign<0 || n.GetBitLength()>65536)throw Invalid();return n;
    }
    private static byte[] Bytes(JsonElement e,string p,int maximum)
    {
        var s=e.GetProperty(p).GetString();if(s is null || s.Length>maximum*2L)throw Invalid();
        var bytes=Convert.FromBase64String(s);if(bytes.Length is <1 || bytes.Length>maximum)throw Invalid();return bytes;
    }
    private static ArgumentException Invalid()=>new("Invalid locked original financial snapshot.");
}
