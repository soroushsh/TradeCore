namespace TradeCore.Infrastructure.Persistence.G02;

// Prospective inspection boundary only. This neither authenticates a human
// decision nor resolves an attempt. No persistent role or EXECUTE grant here.
internal static class G02RetentionOperatorAuthoritySql
{
    internal static string ReceiptReader
    {
        get
        {
            var source=G02RetentionAttemptSql.ReceiptReader;
            source=ReplaceOnce(source,"CREATE FUNCTION tc_finance.resolve_retention_attempt_v1(",
                "CREATE FUNCTION tc_finance.retention_operator_receipt_v1(");
            source=ReplaceOnce(source,"REVOKE ALL ON FUNCTION tc_finance.resolve_retention_attempt_v1(",
                "REVOKE ALL ON FUNCTION tc_finance.retention_operator_receipt_v1(");
            return ReplaceOnce(source,"authority:=tc_finance.retention_attempt_authority_v1(u,a,v);",
                "authority:=tc_finance.retention_operator_authority_v1(u,a,v);");
        }
    }

    internal static string Install
    {
        get
        {
            var source=G02RetentionAttemptSql.Authority;
            source=ReplaceOnce(source,"CREATE FUNCTION tc_finance.retention_attempt_authority_v1(",
                "CREATE FUNCTION tc_finance.retention_operator_authority_v1(");
            source=ReplaceOnce(source,"REVOKE ALL ON FUNCTION tc_finance.retention_attempt_authority_v1(",
                "REVOKE ALL ON FUNCTION tc_finance.retention_operator_authority_v1(");
            source=ReplaceOnce(source,"session_user<>'tradecore_financial_test_service'",
                "session_user<>'tradecore_financial_test_operator'");
            source=ReplaceOnce(source,"WHERE rolname='tradecore_financial_test_runtime'",
                "WHERE rolname='tradecore_financial_admin'");
            // The operator must have the administrative capability and must NOT
            // inherit runtime or recovery/owner/migrator authority. Replace the
            // forbidden-list entry independently of the required capability.
            source=ReplaceOnce(source,"'tradecore_paper_test_migrator','tradecore_financial_admin','tradecore_financial_recovery'",
                "'tradecore_paper_test_migrator','tradecore_financial_test_runtime','tradecore_financial_recovery'");
            source=ReplaceOnce(source,"RETURN jsonb_build_object('principal',b.\"PrincipalId\",'deployment',discovery,'writer',b.\"WriterId\",",
                "RETURN jsonb_build_object('actorDatabaseLogin',session_user::text,'authorityPurpose','g02.retention.operator-inspection.v1',"+
                "'principal',b.\"PrincipalId\",'deployment',discovery,'writer',b.\"WriterId\",");
            return source;
        }
    }

    private static string ReplaceOnce(string source,string expected,string replacement)
    {
        var index=source.IndexOf(expected,StringComparison.Ordinal);
        if(index<0 || source.IndexOf(expected,index+expected.Length,StringComparison.Ordinal)>=0)
            throw new InvalidOperationException("Original retention operator authority projection changed.");
        return source[..index]+replacement+source[(index+expected.Length)..];
    }
}
