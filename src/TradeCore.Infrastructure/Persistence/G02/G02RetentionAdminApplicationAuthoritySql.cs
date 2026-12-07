namespace TradeCore.Infrastructure.Persistence.G02;

// Prospective definitions only: no installation, grant, status/fact write or
// runtime registration. Inspection-purpose functions remain byte-identical.
internal static class G02RetentionAdminApplicationAuthoritySql
{
    internal static string Authority
    {
        get
        {
            var source = G02RetentionOperatorAuthoritySql.Install;
            source = ReplaceOnce(source, "CREATE FUNCTION tc_finance.retention_operator_authority_v1(",
                "CREATE FUNCTION tc_finance.retention_admin_application_authority_v1(");
            source = ReplaceOnce(source, "REVOKE ALL ON FUNCTION tc_finance.retention_operator_authority_v1(",
                "REVOKE ALL ON FUNCTION tc_finance.retention_admin_application_authority_v1(");
            return ReplaceOnce(source, "'authorityPurpose','g02.retention.operator-inspection.v1'",
                "'authorityPurpose','g02.retention.operator-application.v1'");
        }
    }

    internal static string ReceiptReader
    {
        get
        {
            var source = G02RetentionOperatorAuthoritySql.ReceiptReader;
            source = ReplaceOnce(source, "CREATE FUNCTION tc_finance.retention_operator_receipt_v1(",
                "CREATE FUNCTION tc_finance.retention_admin_application_receipt_v1(");
            source = ReplaceOnce(source, "rid uuid,envelope bytea,command bytea) RETURNS jsonb",
                "rid uuid,envelope bytea,command bytea,original_start bytea,original_attempt uuid,decision uuid) RETURNS jsonb");
            source = ReplaceOnce(source, "REVOKE ALL ON FUNCTION tc_finance.retention_operator_receipt_v1(uuid,uuid,uuid,uuid,bytea,bytea)",
                "REVOKE ALL ON FUNCTION tc_finance.retention_admin_application_receipt_v1(uuid,uuid,uuid,uuid,bytea,bytea,bytea,uuid,uuid)");
            source = ReplaceOnce(source, "DECLARE authority jsonb; original_key bytea;",
                "DECLARE control tc_finance.\"OperationControls\"%ROWTYPE; exact_start bytea; token uuid; authority jsonb; original_key bytea;");
            source = ReplaceOnce(source, "authority:=tc_finance.retention_operator_authority_v1(u,a,v);", """
                authority:=tc_finance.retention_admin_application_authority_v1(u,a,v);
                IF decision IS NULL OR decision='00000000-0000-0000-0000-000000000000'::uuid
                  OR original_attempt IS NULL OR original_attempt='00000000-0000-0000-0000-000000000000'::uuid
                  OR original_start IS NULL OR octet_length(original_start) NOT BETWEEN 6 AND 147456 THEN
                  RAISE EXCEPTION USING ERRCODE='TC001',MESSAGE='scoped administrative intent required';
                END IF;
                -- Authority locks the account before this original control lock.
                SELECT * INTO control FROM tc_finance."OperationControls" c
                  WHERE c."UserId"=u AND c."AccountId"=a AND c."VenueAccountId"=v AND c."OperationId"=operation FOR UPDATE;
                IF NOT FOUND OR control."Status" NOT IN (2,4) OR control."ChargedAttempts"<>1
                  OR control."CanonicalBytes"<>envelope OR control."Namespace"<>convert_to('g02.retain-protection.v1','UTF8')
                  OR control."OriginalKey"<>original_key OR original_key<>convert_to(replace(operation::text,'-',''),'UTF8')
                  OR control."PolicyRevision"<>convert_to('g02.local.single-attempt.no-retry.v1','UTF8') THEN
                  RAISE EXCEPTION USING ERRCODE='TC006',MESSAGE='original administrative attempt mismatch';
                END IF;
                SELECT f."Evidence",f."AttemptToken" INTO exact_start,token FROM tc_finance."OperationAttemptFacts" f
                  WHERE f."UserId"=u AND f."AccountId"=a AND f."VenueAccountId"=v AND f."OperationId"=operation
                    AND f."AttemptNumber"=1 AND f."FactOrdinal"=0 AND f."Kind"=1;
                IF NOT FOUND OR exact_start<>original_start OR token<>original_attempt THEN
                  RAISE EXCEPTION USING ERRCODE='TC002',MESSAGE='original administrative start conflict';
                END IF;
                IF NOT EXISTS(SELECT 1 FROM tc_finance."AccountAuthorityHeads" h
                  WHERE h."UserId"=u AND h."AccountId"=a AND h."VenueAccountId"=v AND h."Held") THEN
                  RAISE EXCEPTION USING ERRCODE='TC005',MESSAGE='administrative application must preserve held account';
                END IF;
                IF (authority->>'authorizationExpiresUtc')::timestamptz<=clock_timestamp() THEN
                  RAISE EXCEPTION USING ERRCODE='TC004',MESSAGE='administrative permission expired during control lock acquisition';
                END IF;
                """);
            return ReplaceOnce(source, "RETURN jsonb_build_object('authority',authority,'replay',true,", """
                RETURN jsonb_build_object('authority',authority,'decision',decision,'start',encode(exact_start,'base64'),
                  'attempt',token,'controlStatus',control."Status",'held',true,'originalDeadline',control."DeadlineUtc",
                  'originalStarted',control."StartedUtc",'originalCodec',control."CodecWork",'replay',true,
                """);
        }
    }

    private static string ReplaceOnce(string source, string expected, string replacement)
    {
        var index = source.IndexOf(expected, StringComparison.Ordinal);
        if (index < 0 || source.IndexOf(expected, index + expected.Length, StringComparison.Ordinal) >= 0)
            throw new InvalidOperationException("Original administrative evidence definition changed.");
        return source[..index] + replacement + source[(index + expected.Length)..];
    }
}
