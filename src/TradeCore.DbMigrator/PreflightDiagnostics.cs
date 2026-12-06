using Npgsql;

namespace TradeCore.DbMigrator;

public enum PreflightStage
{
    ConfigurationLoading, ConnectionResolution, ConnectionOpen, IdentityQuery, IdentityResult,
    IdentityValidation, CatalogQuery, CatalogResult, HistoryQuery, HistoryResult, Readiness,
    SchemaInventoryQuery, HistoryVisibilityQuery, OwnerRolesQuery, RolePermissionsQuery,
    RuntimeSeparationQuery, MissingRolesQuery, RoleArchitectureQuery, MembershipArchitectureQuery,
    LedgerPrivilegesQuery, ObjectPrivilegeInventoryQuery, ProvisioningAuthorityQuery, MigrationExecution
}

public static class PreflightDiagnostics
{
    public static string Format(PreflightStage stage, Exception exception)
    {
        // Provider messages, Detail, Hint, Where, SQL text, stack traces and inner messages
        // can contain credentials or data. Use a fixed message vocabulary instead.
        var postgres = FindPostgres(exception);
        var state = postgres?.SqlState;
        if (state is not { Length: 5 } || state.Any(c => !char.IsAsciiLetterUpper(c) && !char.IsAsciiDigit(c))) state = null;
        var message = state switch
        {
            "42601" => "PostgreSQL rejected the preflight SQL syntax.",
            "42883" => "A preflight PostgreSQL function or argument signature is unsupported.",
            "42703" => "A referenced PostgreSQL catalog column does not exist.",
            "42P01" => "A referenced PostgreSQL relation does not exist.",
            "42501" => "The effective role lacks permission for this preflight operation.",
            "28P01" or "28000" => "PostgreSQL authentication failed.",
            "3D000" => "The configured database does not exist.",
            "25006" => "PostgreSQL rejected an operation in the read-only session.",
            "57014" => "PostgreSQL cancelled the preflight query.",
            _ => exception switch
            {
                InvalidCastException => "A catalog result type differs from the expected .NET type.",
                TimeoutException => "The preflight operation timed out.",
                OperationCanceledException => "Preflight was cancelled.",
                _ when stage == PreflightStage.ConnectionResolution => "The dedicated migrator secret is missing or invalid; no fallback is allowed.",
                _ when stage == PreflightStage.ConfigurationLoading => "The dedicated User Secrets configuration could not be loaded.",
                _ when stage == PreflightStage.IdentityValidation => "Database identity, effective role, schema or privileges failed validation.",
                _ when stage == PreflightStage.ConnectionOpen => "The PostgreSQL connection could not be opened.",
                _ => "The preflight operation failed; inspect its stage, exception type and SQLSTATE."
            }
        };
        return $"Preflight failed; stage={stage}; exception={exception.GetType().Name}; SQLSTATE={state ?? "unavailable"}; message={message}" +
            (postgres?.Position > 0 ? $" SQL position={postgres.Position}." : string.Empty);
    }

    private static PostgresException? FindPostgres(Exception exception)
    {
        for (var depth = 0; depth < 8; depth++)
        {
            if (exception is PostgresException postgres) return postgres;
            if (exception.InnerException is not { } inner) break;
            exception = inner;
        }
        return null;
    }
}
