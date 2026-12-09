namespace TradeCore.Infrastructure.Persistence.G02;

// Separately identified A4-R2 runtime syntax remediation. The independently
// accepted R1 source and frozen evidence are unchanged. This corrects only the
// PL/pgSQL IF parser's CASE delimiters; all predicate operands remain identical.
internal static class G02RetentionAdminSqlSyntaxRemediation
{
    internal static string Definitions
    {
        get
        {
            var source=G02RetentionAdminDeferredGuardSql.Definitions;
            return ReplaceOnce(ReplaceOnce(source,
                "total>CASE WHEN decision_count=1 THEN 11 ELSE 10 END",
                "total>(CASE WHEN decision_count=1 THEN 11 ELSE 10 END)"),
                "bytes>CASE WHEN decision_count=1 THEN 737575 ELSE 671830 END",
                "bytes>(CASE WHEN decision_count=1 THEN 737575 ELSE 671830 END)");
        }
    }
    private static string ReplaceOnce(string source,string expected,string replacement)
    {
        var index=source.IndexOf(expected,StringComparison.Ordinal);
        if(index<0 || source.IndexOf(expected,index+expected.Length,StringComparison.Ordinal)>=0)
            throw new InvalidOperationException("Accepted R1 completion source changed.");
        return source[..index]+replacement+source[(index+expected.Length)..];
    }
}
