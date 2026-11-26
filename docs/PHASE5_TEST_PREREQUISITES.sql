-- REVIEW ONLY. No execution is authorized.
BEGIN;
-- pg_catalog is implicitly searched first; pg_temp is explicitly last.
-- public remains the creation schema, and cannot shadow built-in functions.
SET LOCAL search_path = public, pg_temp;
DO $$
DECLARE schema_oid oid;
BEGIN
  IF current_database() <> 'tradecore_paper_test' OR session_user <> 'tradecore_paper_test_migrator' OR current_user <> 'tradecore_paper_test_owner'
     OR NOT pg_catalog.pg_has_role(session_user, current_user, 'MEMBER')
     OR EXISTS (SELECT 1 FROM pg_catalog.pg_roles WHERE rolname IN (session_user,current_user)
        AND (rolsuper OR rolcreatedb OR rolcreaterole OR rolreplication OR rolbypassrls))
     OR EXISTS (SELECT 1 FROM pg_catalog.pg_roles WHERE rolname=current_user AND rolcanlogin)
     OR pg_catalog.current_schema() IS DISTINCT FROM 'public' THEN
    RAISE EXCEPTION 'unsafe paper test migration identity or schema';
  END IF;
  SELECT oid INTO schema_oid FROM pg_catalog.pg_namespace WHERE nspname='public'
      AND pg_catalog.pg_get_userbyid(nspowner) IN ('pg_database_owner','tradecore_paper_test_owner');
  IF schema_oid IS NULL OR
     EXISTS (SELECT 1 FROM pg_catalog.pg_namespace n,
       LATERAL pg_catalog.aclexplode(coalesce(n.nspacl,pg_catalog.acldefault('n',n.nspowner))) a
       WHERE n.oid=schema_oid AND a.grantee=0 AND a.privilege_type='CREATE') OR
     EXISTS (SELECT 1 FROM pg_catalog.pg_roles r WHERE NOT r.rolsuper AND
       r.rolname NOT IN ('pg_database_owner','tradecore_paper_test_owner','tradecore_paper_test_migrator','tradecore_paper_ledger_owner')
       AND pg_catalog.has_schema_privilege(r.oid,schema_oid,'CREATE')) THEN
    RAISE EXCEPTION 'unsafe public schema ownership or CREATE privilege';
  END IF;
  IF EXISTS (SELECT 1 FROM pg_catalog.pg_class c JOIN pg_catalog.pg_namespace n ON n.oid=c.relnamespace WHERE n.nspname='public')
   OR EXISTS (SELECT 1 FROM pg_catalog.pg_proc p JOIN pg_catalog.pg_namespace n ON n.oid=p.pronamespace WHERE n.nspname='public')
   OR EXISTS (SELECT 1 FROM pg_catalog.pg_type t JOIN pg_catalog.pg_namespace n ON n.oid=t.typnamespace WHERE n.nspname='public') THEN
    RAISE EXCEPTION 'test prerequisite target is not empty';
  END IF;
END $$;
CREATE TABLE IF NOT EXISTS "__EFMigrationsHistory" (
    "MigrationId" character varying(150) NOT NULL,
    "ProductVersion" character varying(32) NOT NULL,
    CONSTRAINT "PK___EFMigrationsHistory" PRIMARY KEY ("MigrationId")
);

CREATE TABLE "InboxMessages" (
    "Id" uuid NOT NULL,
    "Source" character varying(256) NOT NULL,
    "IdempotencyKey" character varying(256) NOT NULL,
    "Payload" jsonb NOT NULL,
    "ReceivedAtUtc" timestamp with time zone NOT NULL,
    CONSTRAINT "PK_InboxMessages" PRIMARY KEY ("Id")
);

CREATE TABLE "MessageTemplates" (
    "Id" uuid NOT NULL,
    "Name" character varying(256) NOT NULL,
    "Language" character varying(256) NOT NULL,
    "Content" text NOT NULL,
    CONSTRAINT "PK_MessageTemplates" PRIMARY KEY ("Id")
);

CREATE TABLE "OutboxMessages" (
    "Id" uuid NOT NULL,
    "IdempotencyKey" character varying(256) NOT NULL,
    "Payload" jsonb NOT NULL,
    "CreatedAtUtc" timestamp with time zone NOT NULL,
    CONSTRAINT "PK_OutboxMessages" PRIMARY KEY ("Id")
);

CREATE TABLE "Roles" (
    "Id" uuid NOT NULL,
    "Name" character varying(256) NOT NULL,
    CONSTRAINT "PK_Roles" PRIMARY KEY ("Id")
);

CREATE TABLE "Users" (
    "Id" uuid NOT NULL,
    "CreatedAtUtc" timestamp with time zone NOT NULL,
    CONSTRAINT "PK_Users" PRIMARY KEY ("Id")
);

CREATE TABLE "AuditLogs" (
    "Id" uuid NOT NULL,
    "UserId" uuid NOT NULL,
    "Action" character varying(256) NOT NULL,
    "CreatedAtUtc" timestamp with time zone NOT NULL,
    CONSTRAINT "PK_AuditLogs" PRIMARY KEY ("Id"),
    CONSTRAINT "AK_AuditLogs_UserId_Id" UNIQUE ("UserId", "Id"),
    CONSTRAINT "FK_AuditLogs_Users_UserId" FOREIGN KEY ("UserId") REFERENCES "Users" ("Id") ON DELETE RESTRICT
);

CREATE TABLE "ExchangeAccounts" (
    "Id" uuid NOT NULL,
    "UserId" uuid NOT NULL,
    "Name" character varying(256) NOT NULL,
    "Exchange" character varying(256) NOT NULL,
    "EncryptedCredentials" bytea NOT NULL,
    "CreatedAtUtc" timestamp with time zone NOT NULL,
    CONSTRAINT "PK_ExchangeAccounts" PRIMARY KEY ("Id"),
    CONSTRAINT "AK_ExchangeAccounts_UserId_Id" UNIQUE ("UserId", "Id"),
    CONSTRAINT "FK_ExchangeAccounts_Users_UserId" FOREIGN KEY ("UserId") REFERENCES "Users" ("Id") ON DELETE RESTRICT
);

CREATE TABLE "Notifications" (
    "Id" uuid NOT NULL,
    "UserId" uuid NOT NULL,
    "Status" character varying(256) NOT NULL,
    "Content" text NOT NULL,
    "CreatedAtUtc" timestamp with time zone NOT NULL,
    CONSTRAINT "PK_Notifications" PRIMARY KEY ("Id"),
    CONSTRAINT "AK_Notifications_UserId_Id" UNIQUE ("UserId", "Id"),
    CONSTRAINT "FK_Notifications_Users_UserId" FOREIGN KEY ("UserId") REFERENCES "Users" ("Id") ON DELETE RESTRICT
);

CREATE TABLE "RiskProfiles" (
    "Id" uuid NOT NULL,
    "UserId" uuid NOT NULL,
    "Name" character varying(100) NOT NULL,
    "RiskPercent" numeric(9,4) NOT NULL,
    "CreatedAtUtc" timestamp with time zone NOT NULL,
    CONSTRAINT "PK_RiskProfiles" PRIMARY KEY ("Id"),
    CONSTRAINT "AK_RiskProfiles_UserId_Id" UNIQUE ("UserId", "Id"),
    CONSTRAINT "FK_RiskProfiles_Users_UserId" FOREIGN KEY ("UserId") REFERENCES "Users" ("Id") ON DELETE RESTRICT
);

CREATE TABLE "SignalSources" (
    "Id" uuid NOT NULL,
    "UserId" uuid NOT NULL,
    "Name" character varying(256) NOT NULL,
    "SourceType" character varying(256) NOT NULL,
    "CreatedAtUtc" timestamp with time zone NOT NULL,
    CONSTRAINT "PK_SignalSources" PRIMARY KEY ("Id"),
    CONSTRAINT "AK_SignalSources_UserId_Id" UNIQUE ("UserId", "Id"),
    CONSTRAINT "FK_SignalSources_Users_UserId" FOREIGN KEY ("UserId") REFERENCES "Users" ("Id") ON DELETE RESTRICT
);

CREATE TABLE "UserPreferences" (
    "UserId" uuid NOT NULL,
    "Language" character varying(16) NOT NULL,
    CONSTRAINT "PK_UserPreferences" PRIMARY KEY ("UserId"),
    CONSTRAINT "FK_UserPreferences_Users_UserId" FOREIGN KEY ("UserId") REFERENCES "Users" ("Id") ON DELETE RESTRICT
);

CREATE TABLE "SignalExecutionPolicies" (
    "Id" uuid NOT NULL,
    "UserId" uuid NOT NULL,
    "SignalSourceId" uuid NOT NULL,
    "RiskPolicy" character varying(256) NOT NULL,
    "LeveragePolicy" character varying(256) NOT NULL,
    "Approval" character varying(256) NOT NULL,
    CONSTRAINT "PK_SignalExecutionPolicies" PRIMARY KEY ("Id"),
    CONSTRAINT "AK_SignalExecutionPolicies_UserId_Id" UNIQUE ("UserId", "Id"),
    CONSTRAINT "FK_SignalExecutionPolicies_SignalSources_UserId_SignalSourceId" FOREIGN KEY ("UserId", "SignalSourceId") REFERENCES "SignalSources" ("UserId", "Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_SignalExecutionPolicies_Users_UserId" FOREIGN KEY ("UserId") REFERENCES "Users" ("Id") ON DELETE RESTRICT
);

CREATE TABLE "SignalMessages" (
    "Id" uuid NOT NULL,
    "UserId" uuid NOT NULL,
    "SignalSourceId" uuid NOT NULL,
    "ExternalId" character varying(256) NOT NULL,
    "OriginalContent" text NOT NULL,
    "ReceivedAtUtc" timestamp with time zone NOT NULL,
    CONSTRAINT "PK_SignalMessages" PRIMARY KEY ("Id"),
    CONSTRAINT "AK_SignalMessages_UserId_Id" UNIQUE ("UserId", "Id"),
    CONSTRAINT "FK_SignalMessages_SignalSources_UserId_SignalSourceId" FOREIGN KEY ("UserId", "SignalSourceId") REFERENCES "SignalSources" ("UserId", "Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_SignalMessages_Users_UserId" FOREIGN KEY ("UserId") REFERENCES "Users" ("Id") ON DELETE RESTRICT
);

CREATE TABLE "SignalSubscriptions" (
    "Id" uuid NOT NULL,
    "UserId" uuid NOT NULL,
    "SignalSourceId" uuid NOT NULL,
    CONSTRAINT "PK_SignalSubscriptions" PRIMARY KEY ("Id"),
    CONSTRAINT "AK_SignalSubscriptions_UserId_Id" UNIQUE ("UserId", "Id"),
    CONSTRAINT "FK_SignalSubscriptions_SignalSources_UserId_SignalSourceId" FOREIGN KEY ("UserId", "SignalSourceId") REFERENCES "SignalSources" ("UserId", "Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_SignalSubscriptions_Users_UserId" FOREIGN KEY ("UserId") REFERENCES "Users" ("Id") ON DELETE RESTRICT
);

CREATE TABLE "Signals" (
    "Id" uuid NOT NULL,
    "UserId" uuid NOT NULL,
    "SignalMessageId" uuid NOT NULL,
    "Symbol" character varying(256) NOT NULL,
    "Direction" character varying(256) NOT NULL,
    "CreatedAtUtc" timestamp with time zone NOT NULL,
    CONSTRAINT "PK_Signals" PRIMARY KEY ("Id"),
    CONSTRAINT "AK_Signals_UserId_Id" UNIQUE ("UserId", "Id"),
    CONSTRAINT "FK_Signals_SignalMessages_UserId_SignalMessageId" FOREIGN KEY ("UserId", "SignalMessageId") REFERENCES "SignalMessages" ("UserId", "Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_Signals_Users_UserId" FOREIGN KEY ("UserId") REFERENCES "Users" ("Id") ON DELETE RESTRICT
);

CREATE TABLE "TradeExecutions" (
    "Id" uuid NOT NULL,
    "UserId" uuid NOT NULL,
    "SignalId" uuid NOT NULL,
    "IdempotencyKey" character varying(256) NOT NULL,
    "Status" character varying(256) NOT NULL,
    "CreatedAtUtc" timestamp with time zone NOT NULL,
    CONSTRAINT "PK_TradeExecutions" PRIMARY KEY ("Id"),
    CONSTRAINT "AK_TradeExecutions_UserId_Id" UNIQUE ("UserId", "Id"),
    CONSTRAINT "FK_TradeExecutions_Signals_UserId_SignalId" FOREIGN KEY ("UserId", "SignalId") REFERENCES "Signals" ("UserId", "Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_TradeExecutions_Users_UserId" FOREIGN KEY ("UserId") REFERENCES "Users" ("Id") ON DELETE RESTRICT
);

CREATE TABLE "Orders" (
    "Id" uuid NOT NULL,
    "UserId" uuid NOT NULL,
    "TradeExecutionId" uuid NOT NULL,
    "ClientOrderId" character varying(256) NOT NULL,
    "Status" character varying(256) NOT NULL,
    "Quantity" numeric(28,10) NOT NULL,
    "Price" numeric(28,10),
    CONSTRAINT "PK_Orders" PRIMARY KEY ("Id"),
    CONSTRAINT "AK_Orders_UserId_Id" UNIQUE ("UserId", "Id"),
    CONSTRAINT "FK_Orders_TradeExecutions_UserId_TradeExecutionId" FOREIGN KEY ("UserId", "TradeExecutionId") REFERENCES "TradeExecutions" ("UserId", "Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_Orders_Users_UserId" FOREIGN KEY ("UserId") REFERENCES "Users" ("Id") ON DELETE RESTRICT
);

CREATE TABLE "Positions" (
    "Id" uuid NOT NULL,
    "UserId" uuid NOT NULL,
    "TradeExecutionId" uuid NOT NULL,
    "Status" character varying(256) NOT NULL,
    "Quantity" numeric(28,10) NOT NULL,
    "EntryPrice" numeric(28,10) NOT NULL,
    CONSTRAINT "PK_Positions" PRIMARY KEY ("Id"),
    CONSTRAINT "AK_Positions_UserId_Id" UNIQUE ("UserId", "Id"),
    CONSTRAINT "FK_Positions_TradeExecutions_UserId_TradeExecutionId" FOREIGN KEY ("UserId", "TradeExecutionId") REFERENCES "TradeExecutions" ("UserId", "Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_Positions_Users_UserId" FOREIGN KEY ("UserId") REFERENCES "Users" ("Id") ON DELETE RESTRICT
);

CREATE TABLE "RiskSnapshots" (
    "Id" uuid NOT NULL,
    "UserId" uuid NOT NULL,
    "TradeExecutionId" uuid NOT NULL,
    "AppliedRisk" numeric(28,10) NOT NULL,
    "AppliedLeverage" numeric(28,10) NOT NULL,
    "CreatedAtUtc" timestamp with time zone NOT NULL,
    CONSTRAINT "PK_RiskSnapshots" PRIMARY KEY ("Id"),
    CONSTRAINT "AK_RiskSnapshots_UserId_Id" UNIQUE ("UserId", "Id"),
    CONSTRAINT "FK_RiskSnapshots_TradeExecutions_UserId_TradeExecutionId" FOREIGN KEY ("UserId", "TradeExecutionId") REFERENCES "TradeExecutions" ("UserId", "Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_RiskSnapshots_Users_UserId" FOREIGN KEY ("UserId") REFERENCES "Users" ("Id") ON DELETE RESTRICT
);

CREATE TABLE "Fills" (
    "Id" uuid NOT NULL,
    "UserId" uuid NOT NULL,
    "OrderId" uuid NOT NULL,
    "ExternalId" character varying(256) NOT NULL,
    "Quantity" numeric(28,10) NOT NULL,
    "Price" numeric(28,10) NOT NULL,
    "FilledAtUtc" timestamp with time zone NOT NULL,
    CONSTRAINT "PK_Fills" PRIMARY KEY ("Id"),
    CONSTRAINT "AK_Fills_UserId_Id" UNIQUE ("UserId", "Id"),
    CONSTRAINT "FK_Fills_Orders_UserId_OrderId" FOREIGN KEY ("UserId", "OrderId") REFERENCES "Orders" ("UserId", "Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_Fills_Users_UserId" FOREIGN KEY ("UserId") REFERENCES "Users" ("Id") ON DELETE RESTRICT
);

CREATE UNIQUE INDEX "IX_Fills_UserId_OrderId_ExternalId" ON "Fills" ("UserId", "OrderId", "ExternalId");

CREATE UNIQUE INDEX "IX_InboxMessages_Source_IdempotencyKey" ON "InboxMessages" ("Source", "IdempotencyKey");

CREATE UNIQUE INDEX "IX_MessageTemplates_Name_Language" ON "MessageTemplates" ("Name", "Language");

CREATE UNIQUE INDEX "IX_Orders_UserId_ClientOrderId" ON "Orders" ("UserId", "ClientOrderId");

CREATE INDEX "IX_Orders_UserId_TradeExecutionId" ON "Orders" ("UserId", "TradeExecutionId");

CREATE UNIQUE INDEX "IX_OutboxMessages_IdempotencyKey" ON "OutboxMessages" ("IdempotencyKey");

CREATE INDEX "IX_Positions_UserId_TradeExecutionId" ON "Positions" ("UserId", "TradeExecutionId");

CREATE UNIQUE INDEX "IX_RiskProfiles_UserId_Name" ON "RiskProfiles" ("UserId", "Name");

CREATE INDEX "IX_RiskSnapshots_UserId_TradeExecutionId" ON "RiskSnapshots" ("UserId", "TradeExecutionId");

CREATE UNIQUE INDEX "IX_Roles_Name" ON "Roles" ("Name");

CREATE UNIQUE INDEX "IX_SignalExecutionPolicies_UserId_SignalSourceId" ON "SignalExecutionPolicies" ("UserId", "SignalSourceId");

CREATE UNIQUE INDEX "IX_SignalMessages_UserId_SignalSourceId_ExternalId" ON "SignalMessages" ("UserId", "SignalSourceId", "ExternalId");

CREATE INDEX "IX_Signals_UserId_SignalMessageId" ON "Signals" ("UserId", "SignalMessageId");

CREATE UNIQUE INDEX "IX_SignalSubscriptions_UserId_SignalSourceId" ON "SignalSubscriptions" ("UserId", "SignalSourceId");

CREATE UNIQUE INDEX "IX_TradeExecutions_UserId_IdempotencyKey" ON "TradeExecutions" ("UserId", "IdempotencyKey");

CREATE INDEX "IX_TradeExecutions_UserId_SignalId" ON "TradeExecutions" ("UserId", "SignalId");

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261126002458_InitialFoundation', '10.0.15');

ALTER TABLE "UserPreferences" ADD "TimeZone" character varying(256) NOT NULL DEFAULT 'UTC';

CREATE TABLE "AspNetRoles" (
    "Id" uuid NOT NULL,
    "Name" character varying(256),
    "NormalizedName" character varying(256),
    "ConcurrencyStamp" character varying(256),
    CONSTRAINT "PK_AspNetRoles" PRIMARY KEY ("Id")
);

CREATE TABLE "AspNetUsers" (
    "Id" uuid NOT NULL,
    "IsActive" boolean NOT NULL,
    "UserName" character varying(256),
    "NormalizedUserName" character varying(256),
    "Email" character varying(256),
    "NormalizedEmail" character varying(256),
    "EmailConfirmed" boolean NOT NULL,
    "PasswordHash" character varying(256),
    "SecurityStamp" character varying(256),
    "ConcurrencyStamp" character varying(256),
    "PhoneNumber" character varying(256),
    "PhoneNumberConfirmed" boolean NOT NULL,
    "TwoFactorEnabled" boolean NOT NULL,
    "LockoutEnd" timestamp with time zone,
    "LockoutEnabled" boolean NOT NULL,
    "AccessFailedCount" integer NOT NULL,
    CONSTRAINT "PK_AspNetUsers" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_AspNetUsers_Users_Id" FOREIGN KEY ("Id") REFERENCES "Users" ("Id") ON DELETE RESTRICT
);

CREATE TABLE "AspNetRoleClaims" (
    "Id" integer GENERATED BY DEFAULT AS IDENTITY,
    "RoleId" uuid NOT NULL,
    "ClaimType" character varying(256),
    "ClaimValue" character varying(256),
    CONSTRAINT "PK_AspNetRoleClaims" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_AspNetRoleClaims_AspNetRoles_RoleId" FOREIGN KEY ("RoleId") REFERENCES "AspNetRoles" ("Id") ON DELETE CASCADE
);

CREATE TABLE "AspNetUserClaims" (
    "Id" integer GENERATED BY DEFAULT AS IDENTITY,
    "UserId" uuid NOT NULL,
    "ClaimType" character varying(256),
    "ClaimValue" character varying(256),
    CONSTRAINT "PK_AspNetUserClaims" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_AspNetUserClaims_AspNetUsers_UserId" FOREIGN KEY ("UserId") REFERENCES "AspNetUsers" ("Id") ON DELETE CASCADE
);

CREATE TABLE "AspNetUserLogins" (
    "LoginProvider" character varying(256) NOT NULL,
    "ProviderKey" character varying(256) NOT NULL,
    "ProviderDisplayName" character varying(256),
    "UserId" uuid NOT NULL,
    CONSTRAINT "PK_AspNetUserLogins" PRIMARY KEY ("LoginProvider", "ProviderKey"),
    CONSTRAINT "FK_AspNetUserLogins_AspNetUsers_UserId" FOREIGN KEY ("UserId") REFERENCES "AspNetUsers" ("Id") ON DELETE CASCADE
);

CREATE TABLE "AspNetUserRoles" (
    "UserId" uuid NOT NULL,
    "RoleId" uuid NOT NULL,
    CONSTRAINT "PK_AspNetUserRoles" PRIMARY KEY ("UserId", "RoleId"),
    CONSTRAINT "FK_AspNetUserRoles_AspNetRoles_RoleId" FOREIGN KEY ("RoleId") REFERENCES "AspNetRoles" ("Id") ON DELETE CASCADE,
    CONSTRAINT "FK_AspNetUserRoles_AspNetUsers_UserId" FOREIGN KEY ("UserId") REFERENCES "AspNetUsers" ("Id") ON DELETE CASCADE
);

CREATE TABLE "AspNetUserTokens" (
    "UserId" uuid NOT NULL,
    "LoginProvider" character varying(256) NOT NULL,
    "Name" character varying(256) NOT NULL,
    "Value" character varying(256),
    CONSTRAINT "PK_AspNetUserTokens" PRIMARY KEY ("UserId", "LoginProvider", "Name"),
    CONSTRAINT "FK_AspNetUserTokens_AspNetUsers_UserId" FOREIGN KEY ("UserId") REFERENCES "AspNetUsers" ("Id") ON DELETE CASCADE
);

CREATE TABLE "RefreshTokens" (
    "Id" uuid NOT NULL,
    "UserId" uuid NOT NULL,
    "TokenHash" character varying(64) NOT NULL,
    "ExpiresAtUtc" timestamp with time zone NOT NULL,
    "RevokedAtUtc" timestamp with time zone,
    "Version" uuid NOT NULL,
    CONSTRAINT "PK_RefreshTokens" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_RefreshTokens_AspNetUsers_UserId" FOREIGN KEY ("UserId") REFERENCES "AspNetUsers" ("Id") ON DELETE CASCADE
);

INSERT INTO "AspNetRoles" ("Id", "ConcurrencyStamp", "Name", "NormalizedName")
VALUES ('2845f963-bdde-4525-94aa-a64602d021c8', 'user-role', 'User', 'USER');
INSERT INTO "AspNetRoles" ("Id", "ConcurrencyStamp", "Name", "NormalizedName")
VALUES ('82533f8d-635b-4d0d-a5f8-a6e9b0fd4057', 'admin-role', 'Admin', 'ADMIN');

CREATE INDEX "IX_AspNetRoleClaims_RoleId" ON "AspNetRoleClaims" ("RoleId");

CREATE UNIQUE INDEX "RoleNameIndex" ON "AspNetRoles" ("NormalizedName");

CREATE INDEX "IX_AspNetUserClaims_UserId" ON "AspNetUserClaims" ("UserId");

CREATE INDEX "IX_AspNetUserLogins_UserId" ON "AspNetUserLogins" ("UserId");

CREATE INDEX "IX_AspNetUserRoles_RoleId" ON "AspNetUserRoles" ("RoleId");

CREATE INDEX "EmailIndex" ON "AspNetUsers" ("NormalizedEmail");

CREATE UNIQUE INDEX "UserNameIndex" ON "AspNetUsers" ("NormalizedUserName");

CREATE UNIQUE INDEX "IX_RefreshTokens_TokenHash" ON "RefreshTokens" ("TokenHash");

CREATE INDEX "IX_RefreshTokens_UserId" ON "RefreshTokens" ("UserId");

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261126003804_IdentityAndPreferences', '10.0.15');

ALTER TABLE "SignalExecutionPolicies" ADD "ExcessLeverage" character varying(256) NOT NULL DEFAULT 'REJECT';

ALTER TABLE "SignalExecutionPolicies" ADD "ExcessRisk" character varying(256) NOT NULL DEFAULT 'REJECT';

ALTER TABLE "SignalExecutionPolicies" ADD "MissingLeverage" character varying(256) NOT NULL DEFAULT 'USER_SETTINGS';

ALTER TABLE "SignalExecutionPolicies" ADD "MissingRisk" character varying(256) NOT NULL DEFAULT 'USER_SETTINGS';

ALTER TABLE "RiskProfiles" ADD "FixedRiskUsdt" numeric(28,10) NOT NULL DEFAULT 0.0;

ALTER TABLE "RiskProfiles" ADD "Leverage" numeric(28,10) NOT NULL DEFAULT 0.0;

ALTER TABLE "RiskProfiles" ADD "MaxDailyLoss" numeric(28,10) NOT NULL DEFAULT 0.0;

ALTER TABLE "RiskProfiles" ADD "MaxExposure" numeric(28,10) NOT NULL DEFAULT 0.0;

ALTER TABLE "RiskProfiles" ADD "MaxLeverage" numeric(28,10) NOT NULL DEFAULT 0.0;

ALTER TABLE "RiskProfiles" ADD "MaxOpenRisk" numeric(28,10) NOT NULL DEFAULT 0.0;

ALTER TABLE "RiskProfiles" ADD "MaxPositionNotional" numeric(28,10) NOT NULL DEFAULT 0.0;

ALTER TABLE "RiskProfiles" ADD "MaxPositions" integer NOT NULL DEFAULT 0;

ALTER TABLE "RiskProfiles" ADD "MaxRiskPercent" numeric(28,10) NOT NULL DEFAULT 0.0;

ALTER TABLE "RiskProfiles" ADD "MaxRiskUsdt" numeric(28,10) NOT NULL DEFAULT 0.0;

ALTER TABLE "RiskProfiles" ADD "MinAvailableMargin" numeric(28,10) NOT NULL DEFAULT 0.0;

ALTER TABLE "RiskProfiles" ADD "Mode" character varying(256) NOT NULL DEFAULT '';

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261126010906_RiskProfilesAndPolicies', '10.0.15');

CREATE TABLE "RiskDecisionRecords" (
    "Id" uuid NOT NULL,
    "UserId" uuid NOT NULL,
    "RiskProfileId" uuid NOT NULL,
    "CreatedAtUtc" timestamp with time zone NOT NULL,
    "DecisionJson" jsonb NOT NULL,
    CONSTRAINT "PK_RiskDecisionRecords" PRIMARY KEY ("Id"),
    CONSTRAINT "AK_RiskDecisionRecords_UserId_Id" UNIQUE ("UserId", "Id"),
    CONSTRAINT "FK_RiskDecisionRecords_RiskProfiles_UserId_RiskProfileId" FOREIGN KEY ("UserId", "RiskProfileId") REFERENCES "RiskProfiles" ("UserId", "Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_RiskDecisionRecords_Users_UserId" FOREIGN KEY ("UserId") REFERENCES "Users" ("Id") ON DELETE RESTRICT
);

CREATE INDEX "IX_RiskDecisionRecords_UserId_CreatedAtUtc" ON "RiskDecisionRecords" ("UserId", "CreatedAtUtc");

CREATE INDEX "IX_RiskDecisionRecords_UserId_RiskProfileId" ON "RiskDecisionRecords" ("UserId", "RiskProfileId");

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261126011030_RiskDecisions', '10.0.15');

ALTER TABLE "RiskProfiles" ADD "Version" uuid NOT NULL DEFAULT '00000000-0000-0000-0000-000000000000';

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261126011711_RiskProfileConcurrency', '10.0.15');

ALTER TABLE "SignalExecutionPolicies" ADD "Version" uuid NOT NULL DEFAULT '00000000-0000-0000-0000-000000000000';

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261126012057_SignalPolicyConcurrency', '10.0.15');

ALTER TABLE "RiskProfiles" ADD "ExchangeAccountId" uuid;

CREATE INDEX "IX_RiskProfiles_UserId_ExchangeAccountId" ON "RiskProfiles" ("UserId", "ExchangeAccountId");

ALTER TABLE "RiskProfiles" ADD CONSTRAINT "FK_RiskProfiles_ExchangeAccounts_UserId_ExchangeAccountId" FOREIGN KEY ("UserId", "ExchangeAccountId") REFERENCES "ExchangeAccounts" ("UserId", "Id") ON DELETE RESTRICT;

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261126012548_RiskProfileAccountScope', '10.0.15');

ALTER TABLE "Notifications" ADD "ActionsJson" jsonb NOT NULL DEFAULT '[]';

ALTER TABLE "Notifications" ADD "Direction" character varying(256) NOT NULL DEFAULT '';

ALTER TABLE "Notifications" ADD "Locale" character varying(256) NOT NULL DEFAULT '';

CREATE TABLE "NotificationDeliveries" (
    "Id" uuid NOT NULL,
    "UserId" uuid NOT NULL,
    "Channel" character varying(32) NOT NULL,
    "IdempotencyKey" character varying(128) NOT NULL,
    "MessageJson" jsonb NOT NULL,
    "PayloadHash" character varying(64) NOT NULL,
    "Status" character varying(256) NOT NULL,
    "Attempts" integer NOT NULL,
    "CreatedAtUtc" timestamp with time zone NOT NULL,
    "NextAttemptAtUtc" timestamp with time zone NOT NULL,
    "LeaseUntilUtc" timestamp with time zone,
    "Version" uuid NOT NULL,
    "ErrorCode" character varying(256),
    CONSTRAINT "PK_NotificationDeliveries" PRIMARY KEY ("Id"),
    CONSTRAINT "AK_NotificationDeliveries_UserId_Id" UNIQUE ("UserId", "Id"),
    CONSTRAINT "FK_NotificationDeliveries_Users_UserId" FOREIGN KEY ("UserId") REFERENCES "Users" ("Id") ON DELETE RESTRICT
);

CREATE TABLE "NotificationPreferences" (
    "UserId" uuid NOT NULL,
    "Channel" character varying(32) NOT NULL,
    "Enabled" boolean NOT NULL,
    "Version" uuid NOT NULL,
    CONSTRAINT "PK_NotificationPreferences" PRIMARY KEY ("UserId", "Channel"),
    CONSTRAINT "FK_NotificationPreferences_Users_UserId" FOREIGN KEY ("UserId") REFERENCES "Users" ("Id") ON DELETE RESTRICT
);

CREATE INDEX "IX_NotificationDeliveries_Status_NextAttemptAtUtc" ON "NotificationDeliveries" ("Status", "NextAttemptAtUtc");

CREATE UNIQUE INDEX "IX_NotificationDeliveries_UserId_Channel_IdempotencyKey" ON "NotificationDeliveries" ("UserId", "Channel", "IdempotencyKey");

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261126013707_MessagingOutbox', '10.0.15');



COMMIT;
