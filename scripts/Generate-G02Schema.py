"""Deterministic local G02 relational catalog. No database or credentials are accessed.

Every field is explicit. The catalog is embedded by the isolated EF model; changing it
requires a new migration. Unimplemented transition variants receive no executable grant.
"""
import json
from pathlib import Path

O = 'UserId AccountId VenueAccountId'
H = 'Version:n Head:u ProducingOperation:u GenerationId:u WriterGrantId:u'
P = 'ProfileId:u ProfileVersion:l ProfileHash:b'
tables = []

def table(name, key, fields='', owned=False, mutable=False, unique=(), checks=(), indexes=()):
    columns = {}
    if owned:
        columns.update({x:'u' for x in O.split()})
    for spec in fields.split():
        name_, kind = spec.split(':')
        assert name_ not in columns, (name,name_)
        columns[name_] = kind
    keys = key.split()
    assert all(x in columns for x in keys), (name, keys)
    t = dict(id=len(tables)+1,name=name,key=keys,columns=columns,mutable=mutable,
             unique=[x.split() for x in unique],checks=list(checks),indexes=[x.split() for x in indexes],foreignKeys=[])
    tables.append(t)
    if owned and name != 'OwnedVenueBindings':
        fk(name,O,'OwnedVenueBindings',O)
    return t

def fk(source, columns, target, target_columns=None, deferred=False, schema='tc_finance'):
    t=next(t for t in tables if t['name']==source)
    t['foreignKeys'].append(dict(columns=columns.split(),target=target,targetColumns=(target_columns or columns).split(),schema=schema,deferred=deferred))

def scope(extra=''):
    return O + (' '+extra if extra else '')

table('OwnedVenueBindings',O,owned=True,unique=('UserId AccountId',),indexes=('UserId VenueAccountId',))
fk('OwnedVenueBindings','UserId','Users','Id',schema='public')
fk('OwnedVenueBindings','UserId AccountId','PaperAccounts','UserId Id',schema='public')
fk('OwnedVenueBindings','UserId VenueAccountId','ExchangeAccounts','UserId Id',schema='public')
table('UnitDefinitions','UnitId UnitVersion','UnitId:u UnitVersion:l Asset:t? Kind:i Scale:i QuantumNumerator:n QuantumDenominator:n Grammar:t',checks=('"UnitVersion">0','"Scale" IN (0,28,112)','"QuantumNumerator">0 AND "QuantumDenominator">0',))
table('CapacityProfileHistory','ProfileId ProfileVersion',P+' TextualId:t CanonicalBytes:b',unique=('TextualId ProfileVersion','ProfileId ProfileVersion ProfileHash'),checks=('"ProfileVersion" BETWEEN 1 AND 4294967295','octet_length("ProfileHash")=32',))
table('AccountingDomains','DomainId','DomainId:u '+P+' Kind:i',unique=('DomainId ProfileId ProfileVersion ProfileHash',))
fk('AccountingDomains','ProfileId ProfileVersion ProfileHash','CapacityProfileHistory')
table('DomainDimensions','DomainId DimensionCode','DomainId:u DimensionCode:i UnitId:u UnitVersion:l',unique=('DomainId DimensionCode UnitId UnitVersion',),checks=('"DimensionCode" BETWEEN 1 AND 4',))
fk('DomainDimensions','DomainId','AccountingDomains');fk('DomainDimensions','UnitId UnitVersion','UnitDefinitions')
table('GlobalAuthorityHeads','AuthorityKind AuthorityId','AuthorityKind:i AuthorityId:u '+H+' Held:z Cause:t',mutable=True)
table('UserAuthorityHeads','UserId AuthorityKind AuthorityId','UserId:u AuthorityKind:i AuthorityId:u '+H+' Held:z Cause:t',mutable=True)
fk('UserAuthorityHeads','UserId','Users','Id',schema='public')
table('AccountAuthorityHeads',O,H+' Held:z Cause:t',owned=True,mutable=True)
table('ReservationPools',scope('PoolId'),'PoolId:u DomainId:u Purpose:i BackingAuthorityId:u '+H,owned=True,mutable=True,unique=(scope('DomainId Purpose'),scope('PoolId DomainId')))
fk('ReservationPools','DomainId','AccountingDomains');fk('ReservationPools',O,'AccountAuthorityHeads')
table('PoolBalances',scope('PoolId DimensionCode'),'PoolId:u DomainId:u DimensionCode:i UnitId:u UnitVersion:l Available:n Encumbered:n Consumed:n '+H,owned=True,mutable=True,checks=('"Available">=0 AND "Encumbered">=0 AND "Consumed">=0',))
fk('PoolBalances',scope('PoolId DomainId'),'ReservationPools');fk('PoolBalances','DomainId DimensionCode UnitId UnitVersion','DomainDimensions')
table('ParentTradeIntents',scope('ParentId'),'ParentId:u SourceId:u SignalId:u InstrumentId:u ConfigurationRevision:u DomainId:u Direction:i Mode:i LegId:u? InitialRisk:n LifetimeGrantedRisk:n '+H,owned=True,mutable=True,unique=(scope('SourceId SignalId'),),checks=('"Mode"=1 AND "LegId" IS NULL','"Direction" IN (1,2)','"InitialRisk">=0 AND "LifetimeGrantedRisk">=0 AND "LifetimeGrantedRisk"<="InitialRisk"'))
fk('ParentTradeIntents','DomainId','AccountingDomains')
table('EntryStages',scope('ParentId StageId'),'ParentId:u StageId:u Ordinal:i AllocationRevision:u FilledQuantity:n PendingQuantity:n PlannedQuantity:n ValidatedReceipt:b ReceivedUtc:d DeadlineUtc:d '+H,owned=True,mutable=True,unique=(scope('StageId'),scope('ParentId Ordinal')),checks=('"Ordinal">=0','"FilledQuantity">=0 AND "PendingQuantity">=0 AND "PlannedQuantity">=0','"DeadlineUtc">="ReceivedUtc"'))
fk('EntryStages',scope('ParentId'),'ParentTradeIntents')
table('Reservations',scope('ReservationId'),'ReservationId:u ParentId:u StageId:u DomainId:u Purpose:i ActiveEpochId:u '+H,owned=True,mutable=True,unique=(scope('StageId Purpose'),scope('ReservationId DomainId')))
fk('Reservations',scope('ParentId StageId'),'EntryStages');fk('Reservations','DomainId','AccountingDomains')
table('ReservationEpochs',scope('ReservationId EpochId'),'ReservationId:u EpochId:u DomainId:u '+P+' AdmissionOperationId:u PredecessorEpochId:u? Certificate:b OriginalEnvelope:b',owned=True,unique=(scope('ReservationId EpochId DomainId'),))
fk('ReservationEpochs',scope('ReservationId DomainId'),'Reservations');fk('ReservationEpochs','DomainId ProfileId ProfileVersion ProfileHash','AccountingDomains')
fk('ReservationEpochs',scope('ReservationId PredecessorEpochId'),'ReservationEpochs',scope('ReservationId EpochId'))
fk('Reservations',scope('ReservationId ActiveEpochId'),'ReservationEpochs',scope('ReservationId EpochId'),True)
table('ReservationBalances',scope('ReservationId EpochId DimensionCode'),'ReservationId:u EpochId:u DomainId:u DimensionCode:i UnitId:u UnitVersion:l Granted:n Remaining:n Consumed:n Released:n '+H,owned=True,mutable=True,checks=('"Granted">=0 AND "Remaining">=0 AND "Consumed">=0 AND "Released">=0','"Granted"="Remaining"+"Consumed"+"Released"'))
fk('ReservationBalances',scope('ReservationId EpochId DomainId'),'ReservationEpochs');fk('ReservationBalances','DomainId DimensionCode UnitId UnitVersion','DomainDimensions')
table('ProtectedCloseObligations',scope('ObligationId'),'ObligationId:u ReservationId:u EpochId:u ParentId:u StageId:u PositionId:u? ProtectionId:u? DependencyId:t Certificate:b Status:i RetainedVector:b '+H,owned=True,mutable=True,unique=(scope('ReservationId DependencyId'),))
fk('ProtectedCloseObligations',scope('ReservationId EpochId'),'ReservationEpochs');fk('ProtectedCloseObligations',scope('ParentId StageId'),'EntryStages')
table('ReservationEvents',scope('ReservationId EventVersion'),'ReservationId:u EventVersion:n EventId:u EpochId:u OperationId:u EffectOrdinal:i PreviousVersion:n PreviousHead:u Head:u Grammar:t CanonicalEvidence:b',owned=True,unique=(scope('EventId'),scope('OperationId ReservationId EffectOrdinal')),checks=('"EventVersion">0 AND "PreviousVersion"="EventVersion"-1','"EffectOrdinal">=0'))
fk('ReservationEvents',scope('ReservationId EpochId'),'ReservationEpochs')
table('ReservationEventAmounts',scope('ReservationId EventVersion DimensionCode'),'ReservationId:u EventVersion:n DomainId:u DimensionCode:i UnitId:u UnitVersion:l GrantedDelta:n RemainingDelta:n ConsumedDelta:n ReleasedDelta:n',owned=True)
fk('ReservationEventAmounts',scope('ReservationId EventVersion'),'ReservationEvents');fk('ReservationEventAmounts','DomainId DimensionCode UnitId UnitVersion','DomainDimensions')
table('FinancialOperationReceipts',scope('OperationId'),'OperationId:u Namespace:t OriginalKey:t Action:i CanonicalBytes:b Digest:b Grammar:t ResultBytes:b '+P+' EffectCount:i',owned=True,unique=(scope('Namespace OriginalKey'),),checks=('"Action" IN (1,2)','octet_length("Digest")=32','"EffectCount" BETWEEN 0 AND 128'))
fk('FinancialOperationReceipts','ProfileId ProfileVersion ProfileHash','CapacityProfileHistory')
table('OperationEffects',scope('OperationId EffectOrdinal'),'OperationId:u EffectOrdinal:i Kind:i ReservationId:u EventVersion:n BeforeHead:u AfterHead:u',owned=True,checks=('"EffectOrdinal" BETWEEN 0 AND 127','"Kind"=1'))
fk('OperationEffects',scope('ReservationId EventVersion'),'ReservationEvents')
table('OperationSeals',scope('OperationId'),'OperationId:u EffectCount:i CanonicalWriteSet:b Digest:b',owned=True,checks=('"EffectCount" BETWEEN 0 AND 128','octet_length("Digest")=32'))
table('WriterGrants',scope('WriterGrantId'),'WriterGrantId:u DeploymentId:u GenerationId:u Fence:n WriterId:u Cause:t',owned=True,unique=(scope('GenerationId Fence'),),checks=('"Fence">0',))
table('WriterAuthorityHeads',O,'WriterGrantId:u Version:n',owned=True,mutable=True)
fk('WriterAuthorityHeads',scope('WriterGrantId'),'WriterGrants')
table('RecoveryGenerations','DeploymentId GenerationId','DeploymentId:u GenerationId:u PredecessorId:u? ExpectedReference:b IsolationEvidence:b AuthorizerId:u',unique=('GenerationId',))
fk('RecoveryGenerations','DeploymentId PredecessorId','RecoveryGenerations','DeploymentId GenerationId')
table('RecoveryAuthorityHead','DeploymentId','DeploymentId:u GenerationId:u Held:z Version:n',mutable=True)
fk('RecoveryAuthorityHead','DeploymentId GenerationId','RecoveryGenerations')
fk('WriterGrants','DeploymentId GenerationId','RecoveryGenerations')
table('ReservationCheckpoints',scope('ReservationId Version'),'ReservationId:u Version:n EpochId:u Head:u OperationId:u CanonicalProjection:b '+P,owned=True)
fk('ReservationCheckpoints',scope('ReservationId EpochId'),'ReservationEpochs');fk('ReservationCheckpoints','ProfileId ProfileVersion ProfileHash','CapacityProfileHistory')
table('RecoveryManifests','DeploymentId ManifestId','DeploymentId:u ManifestId:u GenerationId:u PriorManifestId:u? CanonicalHeadVector:b Inventory:b ArchiveReferences:b',unique=('ManifestId',))
fk('RecoveryManifests','DeploymentId GenerationId','RecoveryGenerations');fk('RecoveryManifests','DeploymentId PriorManifestId','RecoveryManifests','DeploymentId ManifestId')
table('RecoveryManifestMembers','ManifestId MemberOrdinal','ManifestId:u MemberOrdinal:i '+O.replace(' ',':u ')+':u ReservationId:u Version:n OperationId:u CanonicalMembership:b',checks=('"MemberOrdinal">=0',),unique=('ManifestId UserId AccountId VenueAccountId ReservationId Version',))
fk('RecoveryManifestMembers','ManifestId','RecoveryManifests');fk('RecoveryManifestMembers',scope('ReservationId Version'),'ReservationCheckpoints')
table('FinancialOutbox',scope('MessageId'),'MessageId:u OperationId:u EventKind:i EventOrdinal:i Payload:b',owned=True,unique=(scope('OperationId EventKind EventOrdinal'),),checks=('"EventOrdinal">=0',))
table('OutboxDeliveryState',scope('MessageId'),'MessageId:u Status:i Attempts:i LeaseUntilUtc:d? NextDueUtc:d Version:n',owned=True,mutable=True,checks=('"Attempts">=0',),indexes=('Status NextDueUtc UserId AccountId VenueAccountId MessageId',))
fk('OutboxDeliveryState',scope('MessageId'),'FinancialOutbox')
table('OperationControls',scope('OperationId'),'OperationId:u Namespace:t OriginalKey:t CanonicalBytes:b StartedUtc:d DeadlineUtc:d PolicyRevision:t ChargedAttempts:i Status:i CodecWork:l',owned=True,mutable=True,unique=(scope('Namespace OriginalKey'),),checks=('"ChargedAttempts"=1','"Status" IN (1,2,3,4)','"DeadlineUtc">="StartedUtc"','"CodecWork">=0'))
table('OperationAttemptFacts',scope('OperationId AttemptNumber FactOrdinal'),'OperationId:u AttemptNumber:i FactOrdinal:i AttemptToken:u Kind:i Evidence:b ObservedUtc:d',owned=True,unique=(scope('AttemptToken FactOrdinal'),),checks=('"AttemptNumber"=1','"FactOrdinal">=0'))
fk('OperationAttemptFacts',scope('OperationId'),'OperationControls')
table('DependencySnapshots',scope('ReservationId DependencyVersion'),'ReservationId:u DependencyVersion:l EpochId:u LifecycleHead:u OperationId:u Complete:z BoundaryUtc:d CanonicalBytes:b Digest:b NodeCount:i EdgeCount:i RecordCount:i WorkBytes:b',owned=True,unique=(scope('ReservationId DependencyVersion EpochId'),),checks=('"DependencyVersion">0','"NodeCount" BETWEEN 0 AND 32','"EdgeCount" BETWEEN 0 AND 64','"RecordCount" BETWEEN 0 AND 128','octet_length("Digest")=32','octet_length("CanonicalBytes")<=65536'))
fk('DependencySnapshots',scope('ReservationId EpochId'),'ReservationEpochs')
table('DependencyMembers',scope('ReservationId DependencyVersion MemberId'),'ReservationId:u DependencyVersion:l MemberId:t OrderId:u OrderGeneration:u PositionId:u? ProtectionId:u? ObligationId:u? State:i Purpose:i CanonicalContent:b',owned=True,checks=('"State" BETWEEN 0 AND 4','"Purpose" BETWEEN 0 AND 4'))
fk('DependencyMembers',scope('ReservationId DependencyVersion'),'DependencySnapshots')
table('DependencyEdges',scope('ReservationId DependencyVersion EdgeOrdinal'),'ReservationId:u DependencyVersion:l EdgeOrdinal:i FromMemberId:t ToMemberId:t',owned=True,checks=('"EdgeOrdinal" BETWEEN 0 AND 63',))
fk('DependencyEdges',scope('ReservationId DependencyVersion FromMemberId'),'DependencyMembers',scope('ReservationId DependencyVersion MemberId'));fk('DependencyEdges',scope('ReservationId DependencyVersion ToMemberId'),'DependencyMembers',scope('ReservationId DependencyVersion MemberId'))
table('DependencyBuckets',scope('ReservationId DependencyVersion BucketId DimensionCode'),'ReservationId:u DependencyVersion:l BucketId:t DimensionCode:i DomainId:u UnitId:u UnitVersion:l Amount:n',owned=True,checks=('"Amount">=0',))
fk('DependencyBuckets',scope('ReservationId DependencyVersion'),'DependencySnapshots');fk('DependencyBuckets','DomainId DimensionCode UnitId UnitVersion','DomainDimensions')
table('DependencyObservations',scope('ReservationId ObservationId'),'ReservationId:u ObservationId:u DependencyVersion:l OperationId:u PredecessorId:u? Status:i Reason:t OriginalBytes:b',owned=True,indexes=(scope('ReservationId DependencyVersion'),))
fk('DependencyObservations',scope('ReservationId DependencyVersion'),'DependencySnapshots');fk('DependencyObservations',scope('ReservationId PredecessorId'),'DependencyObservations',scope('ReservationId ObservationId'))
table('AttributionRecords',scope('AttributionId Revision'),'AttributionId:u Revision:n ReservationId:u EpochId:u ObservationId:u OperationId:u SourceFillId:u? NonUseEvidenceId:u? Canonical:z Quantity:n Vector:b PredecessorRevision:n?',owned=True,checks=('("SourceFillId" IS NULL)<>("NonUseEvidenceId" IS NULL)','"Quantity">=0 AND "Revision">0'))
fk('AttributionRecords',scope('ReservationId EpochId'),'ReservationEpochs');fk('AttributionRecords',scope('ReservationId ObservationId'),'DependencyObservations');fk('AttributionRecords',scope('AttributionId PredecessorRevision'),'AttributionRecords',scope('AttributionId Revision'))
table('OperationSourceUses','UserId VenueAccountId SourceNamespace CanonicalSourceId','UserId:u AccountId:u VenueAccountId:u SourceNamespace:t CanonicalSourceId:t OperationId:u OriginalRevision:t OriginalEvidence:b')
fk('OperationSourceUses',O,'OwnedVenueBindings')
table('AuthorityEvents','AuthorityScope AuthorityKey EventVersion','AuthorityScope:i AuthorityKey:u EventVersion:n UserId:u? AccountId:u? VenueAccountId:u? OperationId:u? ActorId:u Cause:t PreviousHead:u Head:u Evidence:b',checks=('"AuthorityScope" BETWEEN 1 AND 4','"EventVersion">0',))
table('SecurityAuditEvents','AuditEventId','AuditEventId:u ActorKind:i ActorId:u UserId:u? AccountId:u? VenueAccountId:u? OperationId:u? AttemptToken:u? Kind:i Evidence:b ObservedUtc:d',unique=('UserId AccountId VenueAccountId OperationId Kind',))
table('AuthorizationAuthorityHeads','PrincipalKind PrincipalId ScopeKind ScopeId','PrincipalKind:i PrincipalId:u ScopeKind:i ScopeId:u UserId:u AccountId:u VenueAccountId:u Status:i Version:n Head:u ExpiresUtc:d PermissionRevision:u',mutable=True)
fk('AuthorizationAuthorityHeads',O,'OwnedVenueBindings')

# Financial receipt membership is deferred to permit atomic circular construction.
for name in ['ReservationEvents','OperationEffects','OperationSeals','ReservationCheckpoints','FinancialOutbox','DependencySnapshots','DependencyObservations','AttributionRecords','OperationSourceUses']:
    fk(name,scope('OperationId'),'FinancialOperationReceipts',deferred=True)
fk('FinancialOperationReceipts',scope('OperationId'),'OperationSeals',deferred=True)
fk('ReservationEpochs',scope('AdmissionOperationId'),'FinancialOperationReceipts',scope('OperationId'),True)

# Cross-domain joins must bind one domain at both ends, rather than independently
# referencing two valid rows. The selected initial authority-event variant is account-only.
by_name={t['name']:t for t in tables}
by_name['ParentTradeIntents']['unique'].append(scope('ParentId DomainId').split())
fk('Reservations',scope('ParentId DomainId'),'ParentTradeIntents')
by_name['ReservationEvents']['columns']['DomainId']='u'
by_name['ReservationEvents']['unique'].append(scope('ReservationId EventVersion DomainId').split())
fk('ReservationEvents',scope('ReservationId EpochId DomainId'),'ReservationEpochs')
fk('ReservationEventAmounts',scope('ReservationId EventVersion DomainId'),'ReservationEvents')
by_name['DependencySnapshots']['columns']['DomainId']='u'
by_name['DependencySnapshots']['unique'].append(scope('ReservationId DependencyVersion DomainId').split())
fk('DependencySnapshots',scope('ReservationId EpochId DomainId'),'ReservationEpochs')
fk('DependencyBuckets',scope('ReservationId DependencyVersion DomainId'),'DependencySnapshots')
for name in ['ProtectedCloseObligations','DependencyMembers']:
    fk(name,'UserId AccountId PositionId','PaperPositions','UserId AccountId Id',schema='public')
    fk(name,'UserId ProtectionId','PaperProtections','UserId Id',schema='public')
fk('DependencyMembers','UserId AccountId OrderId','PaperOrders','UserId AccountId Id',schema='public')
fk('DependencyMembers',scope('ObligationId'),'ProtectedCloseObligations')
for field in O.split(): by_name['AuthorityEvents']['columns'][field]='u'
by_name['AuthorityEvents']['checks'] += ['"AuthorityScope"=3','"AuthorityKey"="AccountId"']
fk('AuthorityEvents',O,'AccountAuthorityHeads')
fk('SecurityAuditEvents',scope('OperationId'),'FinancialOperationReceipts',deferred=True)
by_name['SecurityAuditEvents']['checks'].append('"OperationId" IS NULL OR ("UserId" IS NOT NULL AND "AccountId" IS NOT NULL AND "VenueAccountId" IS NOT NULL)')
by_name['UnitDefinitions']['checks'].append('pg_catalog.gcd("QuantumNumerator","QuantumDenominator")=1')
by_name['OperationSeals']['columns']['CreatingTransaction']='l'
by_name['OperationSeals']['checks'].append('"CreatingTransaction">0')
by_name['FinancialOperationReceipts']['checks'] += [
    'substring("CanonicalBytes" FROM 1 FOR 6)=decode(\'544357450001\',\'hex\')',
    '"Digest"=pg_catalog.sha256(decode(\'5472616465436f72652e577269746572456e76656c6f70652e5348413235362e763100\',\'hex\')||"CanonicalBytes")']

# G02-M05 controlled retention companions; the original 42 table definitions are unchanged.
table('ServiceAccountBindings','DatabaseLogin '+O,'DatabaseLogin:p PrincipalId:u DeploymentId:u WriterId:u Enabled:z',owned=True,mutable=True,unique=('PrincipalId '+O,))
table('EntryLifecycleHeads',scope('ReservationId'),'ReservationId:u OrderId:u OrderGeneration:u Version:n Head:u GenerationId:u WriterGrantId:u CanonicalState:b DependencyVersion:l DependencyHead:u',owned=True,mutable=True,checks=('"Version">=0','"DependencyVersion">0','substring("CanonicalState" FROM 1 FOR 6)=decode(\'54434c533100\',\'hex\')',))
fk('EntryLifecycleHeads',scope('ReservationId'),'Reservations')
fk('EntryLifecycleHeads',scope('ReservationId DependencyVersion'),'DependencySnapshots')
table('RetainOperationEvidence',scope('OperationId'),'OperationId:u OriginalCommand:b BeforeState:b AfterState:b FinalWork:b',owned=True,checks=('octet_length("OriginalCommand") BETWEEN 7 AND 65536 AND substring("OriginalCommand" FROM 1 FOR 7)=decode(\'544c434d443100\',\'hex\')','substring("BeforeState" FROM 1 FOR 6)=decode(\'54434c533100\',\'hex\')','substring("AfterState" FROM 1 FOR 6)=decode(\'54434c533100\',\'hex\')','octet_length("FinalWork")=86 AND substring("FinalWork" FROM 1 FOR 6)=decode(\'5457524b3100\',\'hex\')',))
fk('RetainOperationEvidence',scope('OperationId'),'FinancialOperationReceipts',deferred=True)
fk('RetainOperationEvidence',scope('OperationId'),'OperationSeals',deferred=True)
assert len(tables)==45
by_name={t['name']:t for t in tables}
for t in tables:
    for f in t['foreignKeys']:
        assert all(c in t['columns'] for c in f['columns']), (t['name'],f)
        if f['schema']=='tc_finance':
            target=by_name[f['target']]
            assert f['targetColumns'] in [target['key']]+target['unique'], (t['name'],f)
            for a,b in zip(f['columns'],f['targetColumns']):
                assert t['columns'][a].rstrip('?')==target['columns'][b].rstrip('?'), (t['name'],a,b)
catalog=dict(revision='g02-dev-3',environment='local-synthetic-only',schema='tc_finance',tables=tables,
    typeRules={'p':'PostgreSQL name for an exact existing database-login identifier, 1..63 UTF8 bytes','u':'nonempty UUID; nullable only if marked ?','n':'finite integral NUMERIC, abs < 2^65536; profile may impose a tighter bound; no typmod rounding',
               't':'canonical strict UTF8 bytes in bytea, 1..256 bytes; preserves NUL and normalization distinctions, unlike PostgreSQL text','b':'opaque exact bytes, 1..1048576; typed protocol validates inner bytes',
               'l':'signed bigint; field-specific bounds','i':'signed integer; closed per-field bounds','z':'boolean','d':'UTC timestamptz; original 100ns timestamps retained in canonical bytes'},
    mutationPolicy='No runtime table DML. All future writes require reviewed operation-specific routines. No automatic retries or promotion.')
destination=Path(__file__).resolve().parents[1]/'src/TradeCore.Infrastructure/Persistence/G02/G02SchemaCatalog.json'
destination.parent.mkdir(parents=True,exist_ok=True)
destination.write_text(json.dumps(catalog,indent=2)+'\n',encoding='utf-8')
print(f'Generated {len(tables)} tables / {sum(len(t["columns"]) for t in tables)} columns.')
