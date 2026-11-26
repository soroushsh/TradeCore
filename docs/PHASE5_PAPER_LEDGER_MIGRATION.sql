-- REVIEW ONLY. No execution is authorized.
BEGIN;
-- pg_catalog is implicitly searched first; pg_temp is explicitly last.
-- public remains the creation schema, and cannot shadow built-in functions.
SET LOCAL search_path = public, pg_temp;
DO $$
DECLARE schema_oid oid;
BEGIN
  IF current_database() <> 'tradecore_paper_test' OR session_user <> 'tradecore_paper_test_migrator' OR current_user <> 'tradecore_paper_ledger_owner'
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
  IF pg_catalog.to_regclass('public."__EFMigrationsHistory"') IS NULL OR
     pg_catalog.to_regclass('public."Users"') IS NULL OR
     pg_catalog.to_regclass('public."RiskDecisionRecords"') IS NULL OR
     pg_catalog.to_regclass('public."AspNetUsers"') IS NULL THEN
    RAISE EXCEPTION 'paper prerequisites are absent from public';
  END IF;
  IF EXISTS (SELECT 1 FROM pg_catalog.pg_proc p JOIN pg_catalog.pg_namespace n ON n.oid=p.pronamespace WHERE n.nspname='public') THEN
    RAISE EXCEPTION 'unexpected public function requires separate review';
  END IF;
  IF EXISTS (SELECT 1 FROM pg_catalog.pg_class c JOIN pg_catalog.pg_namespace n ON n.oid=c.relnamespace
       WHERE n.nspname='public' AND c.relname IN ('__EFMigrationsHistory','Users','RiskDecisionRecords','AspNetUsers')
       AND (c.relkind NOT IN ('r','p') OR pg_catalog.pg_get_userbyid(c.relowner) <> 'tradecore_paper_test_owner')) THEN
    RAISE EXCEPTION 'unexpected prerequisite relation type or owner';
  END IF;
  IF NOT EXISTS (SELECT 1 FROM public."__EFMigrationsHistory" WHERE "MigrationId"='20261126013707_MessagingOutbox') THEN
    RAISE EXCEPTION 'paper prerequisite migration is missing';
  END IF;
END $$;
DO $$
DECLARE name text; owner_role record;
BEGIN
  SELECT * INTO owner_role FROM pg_catalog.pg_roles WHERE rolname = 'tradecore_paper_ledger_owner';
  IF NOT FOUND OR owner_role.rolcanlogin OR owner_role.rolsuper OR owner_role.rolcreatedb OR
     owner_role.rolcreaterole OR owner_role.rolreplication OR owner_role.rolbypassrls OR
     current_user <> 'tradecore_paper_ledger_owner' THEN
    RAISE EXCEPTION 'paper migration requires the dedicated non-login ledger owner';
  END IF;
  FOREACH name IN ARRAY ARRAY['PaperAccounts','PaperOrders','PaperPositions','PaperFills',
      'PaperProtections','PaperBalanceEntries','PaperReceipts','PaperJournals',
      'PaperJournalLines','PaperJournalSeals','PaperFundingAudits'] LOOP
    IF pg_catalog.to_regclass(pg_catalog.format('public.%I', name)) IS NOT NULL THEN
      RAISE EXCEPTION 'existing paper schema requires a separately reviewed historical migration';
    END IF;
  END LOOP;
END $$;

CREATE TABLE "PaperAccounts" (
    "Id" uuid NOT NULL,
    "UserId" uuid NOT NULL,
    "Balance" numeric(28,10) NOT NULL,
    "ReservedMargin" numeric(28,10) NOT NULL,
    "Version" bigint NOT NULL,
    CONSTRAINT "PK_PaperAccounts" PRIMARY KEY ("Id"),
    CONSTRAINT "AK_PaperAccounts_UserId_Id" UNIQUE ("UserId", "Id"),
    CONSTRAINT "CK_PaperAccounts_Margin" CHECK ("Balance" >= 0 AND "ReservedMargin" >= 0 AND "ReservedMargin" <= "Balance"),
    CONSTRAINT "FK_PaperAccounts_Users_UserId" FOREIGN KEY ("UserId") REFERENCES "Users" ("Id") ON DELETE RESTRICT
);

CREATE TABLE "PaperPositions" (
    "Id" uuid NOT NULL,
    "UserId" uuid NOT NULL,
    "AccountId" uuid NOT NULL,
    "Symbol" character varying(256) NOT NULL,
    "Side" character varying(256) NOT NULL,
    "IsOpen" boolean NOT NULL,
    "Quantity" numeric(28,10) NOT NULL,
    "QuantityStep" numeric(28,10) NOT NULL,
    "PriceTick" numeric(28,10) NOT NULL,
    "AverageEntryPrice" numeric(28,10) NOT NULL,
    "Leverage" numeric(28,10) NOT NULL,
    "Multiplier" numeric(28,10) NOT NULL,
    "ReservedMargin" numeric(28,10) NOT NULL,
    "RealizedPnl" numeric(28,10) NOT NULL,
    "Version" bigint NOT NULL,
    CONSTRAINT "PK_PaperPositions" PRIMARY KEY ("Id"),
    CONSTRAINT "AK_PaperPositions_UserId_AccountId_Id" UNIQUE ("UserId", "AccountId", "Id"),
    CONSTRAINT "AK_PaperPositions_UserId_Id" UNIQUE ("UserId", "Id"),
    CONSTRAINT "CK_PaperPositions_Values" CHECK ("Quantity" >= 0 AND "QuantityStep" > 0 AND "PriceTick" > 0 AND "ReservedMargin" >= 0 AND "Leverage" > 0 AND "Multiplier" > 0 AND ("IsOpen" = ("Quantity" > 0))),
    CONSTRAINT "FK_PaperPositions_PaperAccounts_UserId_AccountId" FOREIGN KEY ("UserId", "AccountId") REFERENCES "PaperAccounts" ("UserId", "Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_PaperPositions_Users_UserId" FOREIGN KEY ("UserId") REFERENCES "Users" ("Id") ON DELETE RESTRICT
);

CREATE TABLE "PaperReceipts" (
    "Id" uuid NOT NULL,
    "UserId" uuid NOT NULL,
    "AccountId" uuid NOT NULL,
    "IdempotencyKey" character varying(128) NOT NULL,
    "RequestHash" character varying(64) NOT NULL,
    "ResponseJson" jsonb NOT NULL,
    "CreatedAtUtc" timestamp with time zone NOT NULL,
    CONSTRAINT "PK_PaperReceipts" PRIMARY KEY ("Id"),
    CONSTRAINT "AK_PaperReceipts_UserId_Id" UNIQUE ("UserId", "Id"),
    CONSTRAINT "FK_PaperReceipts_PaperAccounts_UserId_AccountId" FOREIGN KEY ("UserId", "AccountId") REFERENCES "PaperAccounts" ("UserId", "Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_PaperReceipts_Users_UserId" FOREIGN KEY ("UserId") REFERENCES "Users" ("Id") ON DELETE RESTRICT
);

CREATE TABLE "PaperOrders" (
    "Id" uuid NOT NULL,
    "UserId" uuid NOT NULL,
    "AccountId" uuid NOT NULL,
    "PositionId" uuid,
    "ClientOrderId" character varying(128) NOT NULL,
    "RequestHash" character varying(64) NOT NULL,
    "Symbol" character varying(256) NOT NULL,
    "Side" character varying(256) NOT NULL,
    "Kind" character varying(256) NOT NULL,
    "Status" character varying(256) NOT NULL,
    "Quantity" numeric(28,10) NOT NULL,
    "FilledQuantity" numeric(28,10) NOT NULL,
    "ReservedMargin" numeric(28,10) NOT NULL,
    "RiskDecisionId" uuid NOT NULL,
    CONSTRAINT "PK_PaperOrders" PRIMARY KEY ("Id"),
    CONSTRAINT "AK_PaperOrders_UserId_AccountId_Id" UNIQUE ("UserId", "AccountId", "Id"),
    CONSTRAINT "AK_PaperOrders_UserId_Id" UNIQUE ("UserId", "Id"),
    CONSTRAINT "CK_PaperOrders_Values" CHECK ("Quantity" > 0 AND "FilledQuantity" >= 0 AND "FilledQuantity" <= "Quantity" AND "ReservedMargin" >= 0),
    CONSTRAINT "FK_PaperOrders_PaperAccounts_UserId_AccountId" FOREIGN KEY ("UserId", "AccountId") REFERENCES "PaperAccounts" ("UserId", "Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_PaperOrders_PaperPositions_UserId_AccountId_PositionId" FOREIGN KEY ("UserId", "AccountId", "PositionId") REFERENCES "PaperPositions" ("UserId", "AccountId", "Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_PaperOrders_RiskDecisionRecords_UserId_RiskDecisionId" FOREIGN KEY ("UserId", "RiskDecisionId") REFERENCES "RiskDecisionRecords" ("UserId", "Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_PaperOrders_Users_UserId" FOREIGN KEY ("UserId") REFERENCES "Users" ("Id") ON DELETE RESTRICT
);

CREATE TABLE "PaperProtections" (
    "Id" uuid NOT NULL,
    "UserId" uuid NOT NULL,
    "AccountId" uuid NOT NULL,
    "PositionId" uuid NOT NULL,
    "Kind" character varying(256) NOT NULL,
    "Side" character varying(256) NOT NULL,
    "Status" character varying(256) NOT NULL,
    "TriggerPrice" numeric(28,10) NOT NULL,
    "Quantity" numeric(28,10) NOT NULL,
    "Sequence" bigint NOT NULL,
    CONSTRAINT "PK_PaperProtections" PRIMARY KEY ("Id"),
    CONSTRAINT "AK_PaperProtections_UserId_Id" UNIQUE ("UserId", "Id"),
    CONSTRAINT "CK_PaperProtections_Values" CHECK ("TriggerPrice" > 0 AND "Quantity" >= 0),
    CONSTRAINT "FK_PaperProtections_PaperAccounts_UserId_AccountId" FOREIGN KEY ("UserId", "AccountId") REFERENCES "PaperAccounts" ("UserId", "Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_PaperProtections_PaperPositions_UserId_AccountId_PositionId" FOREIGN KEY ("UserId", "AccountId", "PositionId") REFERENCES "PaperPositions" ("UserId", "AccountId", "Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_PaperProtections_Users_UserId" FOREIGN KEY ("UserId") REFERENCES "Users" ("Id") ON DELETE RESTRICT
);

CREATE TABLE "PaperFills" (
    "Id" uuid NOT NULL,
    "UserId" uuid NOT NULL,
    "AccountId" uuid NOT NULL,
    "OrderId" uuid NOT NULL,
    "PositionId" uuid NOT NULL,
    "FillKey" character varying(128) NOT NULL,
    "Quantity" numeric(28,10) NOT NULL,
    "Price" numeric(28,10) NOT NULL,
    "Fee" numeric(28,10) NOT NULL,
    "RealizedPnl" numeric(28,10) NOT NULL,
    "CreatedAtUtc" timestamp with time zone NOT NULL,
    CONSTRAINT "PK_PaperFills" PRIMARY KEY ("Id"),
    CONSTRAINT "AK_PaperFills_UserId_AccountId_Id" UNIQUE ("UserId", "AccountId", "Id"),
    CONSTRAINT "AK_PaperFills_UserId_Id" UNIQUE ("UserId", "Id"),
    CONSTRAINT "CK_PaperFills_Values" CHECK ("Quantity" > 0 AND "Price" > 0 AND "Fee" >= 0),
    CONSTRAINT "FK_PaperFills_PaperAccounts_UserId_AccountId" FOREIGN KEY ("UserId", "AccountId") REFERENCES "PaperAccounts" ("UserId", "Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_PaperFills_PaperOrders_UserId_AccountId_OrderId" FOREIGN KEY ("UserId", "AccountId", "OrderId") REFERENCES "PaperOrders" ("UserId", "AccountId", "Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_PaperFills_PaperPositions_UserId_AccountId_PositionId" FOREIGN KEY ("UserId", "AccountId", "PositionId") REFERENCES "PaperPositions" ("UserId", "AccountId", "Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_PaperFills_Users_UserId" FOREIGN KEY ("UserId") REFERENCES "Users" ("Id") ON DELETE RESTRICT
);

CREATE TABLE "PaperBalanceEntries" (
    "Id" uuid NOT NULL,
    "UserId" uuid NOT NULL,
    "AccountId" uuid NOT NULL,
    "FillId" uuid,
    "OperationKey" character varying(128) NOT NULL,
    "BalanceChange" numeric(28,10) NOT NULL,
    "MarginChange" numeric(28,10) NOT NULL,
    "CreatedAtUtc" timestamp with time zone NOT NULL,
    CONSTRAINT "PK_PaperBalanceEntries" PRIMARY KEY ("Id"),
    CONSTRAINT "AK_PaperBalanceEntries_UserId_Id" UNIQUE ("UserId", "Id"),
    CONSTRAINT "FK_PaperBalanceEntries_PaperAccounts_UserId_AccountId" FOREIGN KEY ("UserId", "AccountId") REFERENCES "PaperAccounts" ("UserId", "Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_PaperBalanceEntries_PaperFills_UserId_AccountId_FillId" FOREIGN KEY ("UserId", "AccountId", "FillId") REFERENCES "PaperFills" ("UserId", "AccountId", "Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_PaperBalanceEntries_Users_UserId" FOREIGN KEY ("UserId") REFERENCES "Users" ("Id") ON DELETE RESTRICT
);

CREATE UNIQUE INDEX "IX_PaperBalanceEntries_UserId_AccountId_FillId" ON "PaperBalanceEntries" ("UserId", "AccountId", "FillId");

CREATE UNIQUE INDEX "IX_PaperBalanceEntries_UserId_AccountId_OperationKey" ON "PaperBalanceEntries" ("UserId", "AccountId", "OperationKey");

CREATE UNIQUE INDEX "IX_PaperFills_UserId_AccountId_OrderId_FillKey" ON "PaperFills" ("UserId", "AccountId", "OrderId", "FillKey");

CREATE INDEX "IX_PaperFills_UserId_AccountId_PositionId" ON "PaperFills" ("UserId", "AccountId", "PositionId");

CREATE UNIQUE INDEX "IX_PaperOrders_UserId_AccountId_ClientOrderId" ON "PaperOrders" ("UserId", "AccountId", "ClientOrderId");

CREATE INDEX "IX_PaperOrders_UserId_AccountId_PositionId" ON "PaperOrders" ("UserId", "AccountId", "PositionId");

CREATE INDEX "IX_PaperOrders_UserId_RiskDecisionId" ON "PaperOrders" ("UserId", "RiskDecisionId");

CREATE UNIQUE INDEX "IX_PaperProtections_UserId_AccountId_PositionId_Sequence" ON "PaperProtections" ("UserId", "AccountId", "PositionId", "Sequence");

CREATE UNIQUE INDEX "IX_PaperReceipts_UserId_AccountId_IdempotencyKey" ON "PaperReceipts" ("UserId", "AccountId", "IdempotencyKey");

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261126093721_PaperLedger', '10.0.15');

DO $$ BEGIN
  IF current_user <> 'tradecore_paper_ledger_owner' THEN
    RAISE EXCEPTION 'paper migration requires the dedicated non-login ledger owner';
  END IF;
  IF EXISTS (SELECT 1 FROM public."PaperAccounts" WHERE "Balance" <> 0 OR "ReservedMargin" <> 0)
     OR EXISTS (SELECT 1 FROM public."PaperBalanceEntries")
     OR EXISTS (SELECT 1 FROM public."PaperOrders") OR EXISTS (SELECT 1 FROM public."PaperFills")
     OR EXISTS (SELECT 1 FROM public."PaperPositions") OR EXISTS (SELECT 1 FROM public."PaperProtections")
     OR EXISTS (SELECT 1 FROM public."PaperReceipts") THEN
    RAISE EXCEPTION 'existing paper activity requires a separately reviewed historical migration';
  END IF;
END $$;

ALTER TABLE "PaperAccounts" ADD "Available" numeric(28,10) NOT NULL DEFAULT 0.0;

ALTER TABLE "PaperAccounts" ADD "DeficitLiability" numeric(28,10) NOT NULL DEFAULT 0.0;

ALTER TABLE "PaperAccounts" ADD "JournalSequence" bigint NOT NULL DEFAULT 0;

ALTER TABLE "PaperAccounts" ADD "OrderReserved" numeric(28,10) NOT NULL DEFAULT 0.0;

ALTER TABLE "PaperAccounts" ADD "PositionMargin" numeric(28,10) NOT NULL DEFAULT 0.0;

CREATE TABLE "PaperJournals" (
    "Id" uuid NOT NULL,
    "UserId" uuid NOT NULL,
    "AccountId" uuid NOT NULL,
    "OperationKey" character varying(128) NOT NULL,
    "Kind" character varying(32) NOT NULL,
    "Sequence" bigint NOT NULL,
    "TransactionId" bigint NOT NULL,
    "CreatedAtUtc" timestamp with time zone NOT NULL,
    CONSTRAINT "PK_PaperJournals" PRIMARY KEY ("Id"),
    CONSTRAINT "AK_PaperJournals_UserId_AccountId_Id" UNIQUE ("UserId", "AccountId", "Id"),
    CONSTRAINT "AK_PaperJournals_UserId_Id" UNIQUE ("UserId", "Id"),
    CONSTRAINT "CK_PaperJournals_Values" CHECK (length(trim("OperationKey")) > 0 AND length(trim("Kind")) > 0 AND "Sequence" > 0 AND "TransactionId" > 0),
    CONSTRAINT "FK_PaperJournals_PaperAccounts_UserId_AccountId" FOREIGN KEY ("UserId", "AccountId") REFERENCES "PaperAccounts" ("UserId", "Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_PaperJournals_Users_UserId" FOREIGN KEY ("UserId") REFERENCES "Users" ("Id") ON DELETE RESTRICT
);

CREATE TABLE "PaperFundingAudits" (
    "Id" uuid NOT NULL,
    "UserId" uuid NOT NULL,
    "AccountId" uuid NOT NULL,
    "JournalId" uuid NOT NULL,
    "ActorId" uuid NOT NULL,
    "IdempotencyKey" character varying(128) NOT NULL,
    "Action" character varying(32) NOT NULL,
    "Reason" character varying(512) NOT NULL,
    "Amount" numeric(28,10) NOT NULL,
    "CreatedAtUtc" timestamp with time zone NOT NULL,
    CONSTRAINT "PK_PaperFundingAudits" PRIMARY KEY ("Id"),
    CONSTRAINT "AK_PaperFundingAudits_UserId_Id" UNIQUE ("UserId", "Id"),
    CONSTRAINT "CK_PaperFundingAudits_Values" CHECK ("Action" IN ('Funding','DeficitSettlement') AND "Amount" > 0 AND "Amount" <= 999999999999999999 AND length(trim("Reason")) > 0 AND length(trim("IdempotencyKey")) > 0),
    CONSTRAINT "FK_PaperFundingAudits_AspNetUsers_ActorId" FOREIGN KEY ("ActorId") REFERENCES "AspNetUsers" ("Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_PaperFundingAudits_PaperAccounts_UserId_AccountId" FOREIGN KEY ("UserId", "AccountId") REFERENCES "PaperAccounts" ("UserId", "Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_PaperFundingAudits_PaperJournals_UserId_AccountId_JournalId" FOREIGN KEY ("UserId", "AccountId", "JournalId") REFERENCES "PaperJournals" ("UserId", "AccountId", "Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_PaperFundingAudits_Users_UserId" FOREIGN KEY ("UserId") REFERENCES "Users" ("Id") ON DELETE RESTRICT
);

CREATE TABLE "PaperJournalLines" (
    "Id" uuid NOT NULL,
    "UserId" uuid NOT NULL,
    "AccountId" uuid NOT NULL,
    "JournalId" uuid NOT NULL,
    "LineNumber" integer NOT NULL,
    "LedgerAccount" character varying(32) NOT NULL,
    "Side" character varying(6) NOT NULL,
    "Amount" numeric(28,10) NOT NULL,
    CONSTRAINT "PK_PaperJournalLines" PRIMARY KEY ("Id"),
    CONSTRAINT "AK_PaperJournalLines_UserId_Id" UNIQUE ("UserId", "Id"),
    CONSTRAINT "CK_PaperJournalLines_Values" CHECK ("LineNumber" > 0 AND "Amount" > 0 AND "Amount" <= 999999999999999999 AND "Side" IN ('Debit','Credit') AND "LedgerAccount" IN ('Available','OrderReserved','PositionMargin','DeficitLiability','SimulationFunding','FeeExpense','PnlClearing')),
    CONSTRAINT "FK_PaperJournalLines_PaperAccounts_UserId_AccountId" FOREIGN KEY ("UserId", "AccountId") REFERENCES "PaperAccounts" ("UserId", "Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_PaperJournalLines_PaperJournals_UserId_AccountId_JournalId" FOREIGN KEY ("UserId", "AccountId", "JournalId") REFERENCES "PaperJournals" ("UserId", "AccountId", "Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_PaperJournalLines_Users_UserId" FOREIGN KEY ("UserId") REFERENCES "Users" ("Id") ON DELETE RESTRICT
);

CREATE UNIQUE INDEX "IX_PaperPositions_UserId_AccountId_Symbol" ON "PaperPositions" ("UserId", "AccountId", "Symbol") WHERE "IsOpen" = TRUE;

ALTER TABLE "PaperAccounts" ADD CONSTRAINT "CK_PaperAccounts_Projection" CHECK ("Available" >= 0 AND "OrderReserved" >= 0 AND "PositionMargin" >= 0 AND "DeficitLiability" >= 0 AND "JournalSequence" >= 0 AND "ReservedMargin" = "OrderReserved" + "PositionMargin" AND "Balance" = "Available" + "ReservedMargin");

CREATE INDEX "IX_PaperFundingAudits_ActorId" ON "PaperFundingAudits" ("ActorId");

CREATE UNIQUE INDEX "IX_PaperFundingAudits_JournalId" ON "PaperFundingAudits" ("JournalId");

CREATE UNIQUE INDEX "IX_PaperFundingAudits_UserId_AccountId_IdempotencyKey" ON "PaperFundingAudits" ("UserId", "AccountId", "IdempotencyKey");

CREATE INDEX "IX_PaperFundingAudits_UserId_AccountId_JournalId" ON "PaperFundingAudits" ("UserId", "AccountId", "JournalId");

CREATE UNIQUE INDEX "IX_PaperJournalLines_JournalId_LineNumber" ON "PaperJournalLines" ("JournalId", "LineNumber");

CREATE INDEX "IX_PaperJournalLines_UserId_AccountId_JournalId" ON "PaperJournalLines" ("UserId", "AccountId", "JournalId");

CREATE UNIQUE INDEX "IX_PaperJournals_UserId_AccountId_OperationKey_Kind" ON "PaperJournals" ("UserId", "AccountId", "OperationKey", "Kind");

CREATE UNIQUE INDEX "IX_PaperJournals_UserId_AccountId_Sequence" ON "PaperJournals" ("UserId", "AccountId", "Sequence");

ALTER TABLE public."PaperAccounts" ADD CONSTRAINT "CK_PaperAccounts_Envelope" CHECK (
    "Balance" <= 999999999999999999 AND "ReservedMargin" <= 999999999999999999 AND
    "Available" <= 999999999999999999 AND "OrderReserved" <= 999999999999999999 AND
    "PositionMargin" <= 999999999999999999 AND "DeficitLiability" <= 999999999999999999
);
-- A seal prevents later lines even if a caller forces deferred constraints early.
CREATE TABLE public."PaperJournalSeals" (
    "JournalId" uuid PRIMARY KEY REFERENCES public."PaperJournals" ("Id") ON DELETE RESTRICT
);
CREATE FUNCTION public.paper_ledger_immutable() RETURNS trigger
LANGUAGE plpgsql SET search_path = pg_catalog, pg_temp AS $$
BEGIN
    RAISE EXCEPTION 'paper ledger history is append-only' USING ERRCODE = '42501';
END $$;
CREATE TRIGGER paper_journals_immutable BEFORE UPDATE OR DELETE ON public."PaperJournals" FOR EACH ROW EXECUTE FUNCTION public.paper_ledger_immutable();
CREATE TRIGGER paper_journals_no_truncate BEFORE TRUNCATE ON public."PaperJournals" FOR EACH STATEMENT EXECUTE FUNCTION public.paper_ledger_immutable();
CREATE TRIGGER paper_lines_immutable BEFORE UPDATE OR DELETE ON public."PaperJournalLines" FOR EACH ROW EXECUTE FUNCTION public.paper_ledger_immutable();
CREATE TRIGGER paper_lines_no_truncate BEFORE TRUNCATE ON public."PaperJournalLines" FOR EACH STATEMENT EXECUTE FUNCTION public.paper_ledger_immutable();
CREATE TRIGGER paper_audit_immutable BEFORE UPDATE OR DELETE ON public."PaperFundingAudits" FOR EACH ROW EXECUTE FUNCTION public.paper_ledger_immutable();
CREATE TRIGGER paper_audit_no_truncate BEFORE TRUNCATE ON public."PaperFundingAudits" FOR EACH STATEMENT EXECUTE FUNCTION public.paper_ledger_immutable();
CREATE TRIGGER paper_seals_immutable BEFORE UPDATE OR DELETE ON public."PaperJournalSeals" FOR EACH ROW EXECUTE FUNCTION public.paper_ledger_immutable();
CREATE TRIGGER paper_seals_no_truncate BEFORE TRUNCATE ON public."PaperJournalSeals" FOR EACH STATEMENT EXECUTE FUNCTION public.paper_ledger_immutable();
-- The earlier draft single-sided postings cannot be used as an alternative ledger.
CREATE TRIGGER paper_legacy_postings_immutable BEFORE INSERT OR UPDATE OR DELETE ON public."PaperBalanceEntries" FOR EACH ROW EXECUTE FUNCTION public.paper_ledger_immutable();
CREATE TRIGGER paper_legacy_postings_no_truncate BEFORE TRUNCATE ON public."PaperBalanceEntries" FOR EACH STATEMENT EXECUTE FUNCTION public.paper_ledger_immutable();

CREATE FUNCTION public.paper_account_zero_open() RETURNS trigger
LANGUAGE plpgsql SET search_path = pg_catalog, pg_temp AS $$
BEGIN
    IF NEW."Balance" <> 0 OR NEW."ReservedMargin" <> 0 OR NEW."Available" <> 0 OR NEW."OrderReserved" <> 0 OR NEW."PositionMargin" <> 0 OR NEW."DeficitLiability" <> 0 OR NEW."JournalSequence" <> 0 THEN
        RAISE EXCEPTION 'paper accounts must open with zero projections';
    END IF;
    RETURN NEW;
END $$;
CREATE TRIGGER paper_account_zero_open BEFORE INSERT ON public."PaperAccounts" FOR EACH ROW EXECUTE FUNCTION public.paper_account_zero_open();

CREATE FUNCTION public.paper_protect_projection() RETURNS trigger
LANGUAGE plpgsql SET search_path = pg_catalog, pg_temp AS $$
BEGIN
    IF current_user <> pg_catalog.pg_get_userbyid((SELECT relowner FROM pg_catalog.pg_class WHERE oid = 'public."PaperAccounts"'::regclass)) THEN
        RAISE EXCEPTION 'paper projection updates require the ledger owner' USING ERRCODE = '42501';
    END IF;
    RETURN NEW;
END $$;
CREATE TRIGGER paper_projection_guard BEFORE UPDATE OF "Balance", "ReservedMargin", "Available", "OrderReserved", "PositionMargin", "DeficitLiability", "JournalSequence" ON public."PaperAccounts" FOR EACH ROW EXECUTE FUNCTION public.paper_protect_projection();

CREATE FUNCTION public.paper_journal_initialize() RETURNS trigger
LANGUAGE plpgsql SECURITY DEFINER SET search_path = pg_catalog, pg_temp AS $$
BEGIN
    UPDATE public."PaperAccounts" SET "JournalSequence" = "JournalSequence" + 1, "Version" = "Version" + 1
     WHERE "Id" = NEW."AccountId" AND "UserId" = NEW."UserId"
     RETURNING "JournalSequence" INTO NEW."Sequence";
    IF NOT FOUND THEN RAISE EXCEPTION 'paper account not found'; END IF;
    NEW."TransactionId" := txid_current();
    RETURN NEW;
END $$;
CREATE TRIGGER paper_journal_initialize BEFORE INSERT ON public."PaperJournals" FOR EACH ROW EXECUTE FUNCTION public.paper_journal_initialize();

CREATE FUNCTION public.paper_line_same_transaction() RETURNS trigger
LANGUAGE plpgsql SECURITY DEFINER SET search_path = pg_catalog, pg_temp AS $$
BEGIN
    IF NOT EXISTS (SELECT 1 FROM public."PaperJournals" j WHERE j."Id" = NEW."JournalId" AND j."UserId" = NEW."UserId" AND j."AccountId" = NEW."AccountId" AND j."TransactionId" = txid_current()) THEN
        RAISE EXCEPTION 'journal lines must be created with their journal';
    END IF;
    IF EXISTS (SELECT 1 FROM public."PaperJournalSeals" s WHERE s."JournalId" = NEW."JournalId") THEN
        RAISE EXCEPTION 'sealed journal cannot accept additional lines';
    END IF;
    RETURN NEW;
END $$;
CREATE TRIGGER paper_line_same_transaction BEFORE INSERT ON public."PaperJournalLines" FOR EACH ROW EXECUTE FUNCTION public.paper_line_same_transaction();

CREATE FUNCTION public.paper_journal_finalize() RETURNS trigger
LANGUAGE plpgsql SECURITY DEFINER SET search_path = pg_catalog, pg_temp AS $$
DECLARE n bigint; debits numeric; credits numeric; available_delta numeric; order_delta numeric; position_delta numeric; deficit_delta numeric;
BEGIN
    SELECT count(*), coalesce(sum("Amount") FILTER (WHERE "Side" = 'Debit'), 0), coalesce(sum("Amount") FILTER (WHERE "Side" = 'Credit'), 0),
      coalesce(sum(CASE WHEN "LedgerAccount" = 'Available' THEN CASE WHEN "Side" = 'Debit' THEN "Amount" ELSE -"Amount" END ELSE 0 END), 0),
      coalesce(sum(CASE WHEN "LedgerAccount" = 'OrderReserved' THEN CASE WHEN "Side" = 'Debit' THEN "Amount" ELSE -"Amount" END ELSE 0 END), 0),
      coalesce(sum(CASE WHEN "LedgerAccount" = 'PositionMargin' THEN CASE WHEN "Side" = 'Debit' THEN "Amount" ELSE -"Amount" END ELSE 0 END), 0),
      coalesce(sum(CASE WHEN "LedgerAccount" = 'DeficitLiability' THEN CASE WHEN "Side" = 'Credit' THEN "Amount" ELSE -"Amount" END ELSE 0 END), 0)
      INTO n, debits, credits, available_delta, order_delta, position_delta, deficit_delta
      FROM public."PaperJournalLines" WHERE "JournalId" = NEW."Id" AND "UserId" = NEW."UserId" AND "AccountId" = NEW."AccountId";
    IF n < 2 OR debits <> credits THEN RAISE EXCEPTION 'paper journal must balance with at least two lines'; END IF;
    -- Only the two administrative templates are implemented; all trade postings stay disabled.
    IF NEW."Kind" NOT IN ('Funding','DeficitSettlement') OR n <> 2 OR
       NOT EXISTS (SELECT 1 FROM public."PaperJournalLines" l WHERE l."JournalId"=NEW."Id" AND l."Side"='Debit'
          AND l."LedgerAccount"=CASE WHEN NEW."Kind"='Funding' THEN 'Available' ELSE 'DeficitLiability' END AND l."Amount"=debits) OR
       NOT EXISTS (SELECT 1 FROM public."PaperJournalLines" l WHERE l."JournalId"=NEW."Id" AND l."Side"='Credit'
          AND l."LedgerAccount"=CASE WHEN NEW."Kind"='Funding' THEN 'SimulationFunding' ELSE 'Available' END AND l."Amount"=credits) OR
       NOT EXISTS (SELECT 1 FROM public."PaperFundingAudits" a WHERE a."JournalId"=NEW."Id" AND a."UserId"=NEW."UserId"
          AND a."AccountId"=NEW."AccountId" AND a."Action"=NEW."Kind" AND a."Amount"=debits AND a."IdempotencyKey"=NEW."OperationKey") THEN
        RAISE EXCEPTION 'unsupported or unaudited paper journal template';
    END IF;
    UPDATE public."PaperAccounts" SET
      "Available" = "Available" + available_delta,
      "OrderReserved" = "OrderReserved" + order_delta,
      "PositionMargin" = "PositionMargin" + position_delta,
      "DeficitLiability" = "DeficitLiability" + deficit_delta,
      "ReservedMargin" = "ReservedMargin" + order_delta + position_delta,
      "Balance" = "Balance" + available_delta + order_delta + position_delta
      WHERE "Id" = NEW."AccountId" AND "UserId" = NEW."UserId";
    IF NOT FOUND THEN RAISE EXCEPTION 'paper account not found'; END IF;
    INSERT INTO public."PaperJournalSeals" ("JournalId") VALUES (NEW."Id");
    RETURN NULL;
END $$;
CREATE CONSTRAINT TRIGGER paper_journal_finalize AFTER INSERT ON public."PaperJournals" DEFERRABLE INITIALLY DEFERRED FOR EACH ROW EXECUTE FUNCTION public.paper_journal_finalize();

CREATE FUNCTION public.paper_journal_line_balance() RETURNS trigger
LANGUAGE plpgsql SET search_path = pg_catalog, pg_temp AS $$
DECLARE n bigint; debits numeric; credits numeric;
BEGIN
    SELECT count(*), coalesce(sum("Amount") FILTER (WHERE "Side" = 'Debit'),0), coalesce(sum("Amount") FILTER (WHERE "Side" = 'Credit'),0)
      INTO n, debits, credits FROM public."PaperJournalLines" WHERE "JournalId"=NEW."JournalId" AND "UserId"=NEW."UserId" AND "AccountId"=NEW."AccountId";
    IF n < 2 OR debits <> credits THEN RAISE EXCEPTION 'paper journal must balance with at least two lines'; END IF;
    RETURN NULL;
END $$;
CREATE CONSTRAINT TRIGGER paper_journal_line_balance AFTER INSERT ON public."PaperJournalLines" DEFERRABLE INITIALLY DEFERRED FOR EACH ROW EXECUTE FUNCTION public.paper_journal_line_balance();

CREATE UNIQUE INDEX "IX_PaperPositions_OneWayNormalized" ON public."PaperPositions" ("UserId", "AccountId", upper("Symbol")) WHERE "IsOpen" = TRUE;

CREATE FUNCTION public.paper_reconcile_account(p_user uuid, p_account uuid)
RETURNS TABLE (matches boolean, journal_balance numeric, journal_reserved numeric, journal_available numeric, journal_deficit numeric,
    orders_reserved numeric, positions_margin numeric, fills_fee numeric, fills_pnl numeric)
LANGUAGE sql STABLE SET search_path = pg_catalog, pg_temp AS $$
    SELECT a."Available" = s.avail AND a."OrderReserved" = s.ord AND a."PositionMargin" = s.pos AND a."DeficitLiability" = s.deficit
           AND a."Balance" = s.avail + s.ord + s.pos AND a."ReservedMargin" = s.ord + s.pos
           AND a."JournalSequence" = s.journal_count AND a."JournalSequence" = s.max_sequence
           AND NOT EXISTS (SELECT 1 FROM public."PaperJournals" unsealed
               LEFT JOIN public."PaperJournalSeals" seal ON seal."JournalId"=unsealed."Id"
               WHERE unsealed."UserId"=a."UserId" AND unsealed."AccountId"=a."Id" AND seal."JournalId" IS NULL)
           AND a."OrderReserved" = o.reserved AND a."PositionMargin" = p.margin
           AND s.fees = f.fees AND s.pnl = f.pnl AND p.pnl = f.pnl
           AND NOT EXISTS (SELECT 1 FROM public."PaperOrders" ord WHERE ord."UserId"=a."UserId" AND ord."AccountId"=a."Id"
               AND ord."FilledQuantity" <> (SELECT coalesce(sum(fill."Quantity"),0) FROM public."PaperFills" fill
                   WHERE fill."UserId"=ord."UserId" AND fill."AccountId"=ord."AccountId" AND fill."OrderId"=ord."Id"))
           AND NOT EXISTS (SELECT 1 FROM public."PaperJournals" j2 LEFT JOIN public."PaperJournalLines" l2 ON l2."JournalId"=j2."Id"
               WHERE j2."UserId"=a."UserId" AND j2."AccountId"=a."Id" GROUP BY j2."Id"
               HAVING count(l2."Id") < 2 OR coalesce(sum(l2."Amount") FILTER (WHERE l2."Side"='Debit'),0) <> coalesce(sum(l2."Amount") FILTER (WHERE l2."Side"='Credit'),0)),
           s.avail + s.ord + s.pos, s.ord + s.pos, s.avail, s.deficit, o.reserved, p.margin, f.fees, f.pnl
    FROM public."PaperAccounts" a
    CROSS JOIN LATERAL (
      SELECT coalesce(sum(CASE WHEN l."LedgerAccount"='Available' THEN CASE WHEN l."Side"='Debit' THEN l."Amount" ELSE -l."Amount" END ELSE 0 END),0) AS avail,
             coalesce(sum(CASE WHEN l."LedgerAccount"='OrderReserved' THEN CASE WHEN l."Side"='Debit' THEN l."Amount" ELSE -l."Amount" END ELSE 0 END),0) AS ord,
             coalesce(sum(CASE WHEN l."LedgerAccount"='PositionMargin' THEN CASE WHEN l."Side"='Debit' THEN l."Amount" ELSE -l."Amount" END ELSE 0 END),0) AS pos,
             coalesce(sum(CASE WHEN l."LedgerAccount"='DeficitLiability' THEN CASE WHEN l."Side"='Credit' THEN l."Amount" ELSE -l."Amount" END ELSE 0 END),0) AS deficit,
             coalesce(sum(CASE WHEN l."LedgerAccount"='FeeExpense' THEN CASE WHEN l."Side"='Debit' THEN l."Amount" ELSE -l."Amount" END ELSE 0 END),0) AS fees,
             coalesce(sum(CASE WHEN l."LedgerAccount"='PnlClearing' THEN CASE WHEN l."Side"='Credit' THEN l."Amount" ELSE -l."Amount" END ELSE 0 END),0) AS pnl,
             count(DISTINCT j."Id") AS journal_count, coalesce(max(j."Sequence"),0) AS max_sequence
      FROM public."PaperJournals" j LEFT JOIN public."PaperJournalLines" l ON l."JournalId"=j."Id" AND l."UserId"=j."UserId" AND l."AccountId"=j."AccountId"
      WHERE j."UserId"=a."UserId" AND j."AccountId"=a."Id"
    ) s
    CROSS JOIN LATERAL (SELECT coalesce(sum("ReservedMargin"),0) AS reserved FROM public."PaperOrders" WHERE "UserId"=a."UserId" AND "AccountId"=a."Id") o
    CROSS JOIN LATERAL (SELECT coalesce(sum("ReservedMargin"),0) AS margin, coalesce(sum("RealizedPnl"),0) AS pnl FROM public."PaperPositions" WHERE "UserId"=a."UserId" AND "AccountId"=a."Id") p
    CROSS JOIN LATERAL (SELECT coalesce(sum("Fee"),0) AS fees, coalesce(sum("RealizedPnl"),0) AS pnl FROM public."PaperFills" WHERE "UserId"=a."UserId" AND "AccountId"=a."Id") f
    WHERE a."UserId"=p_user AND a."Id"=p_account
$$;

-- Privileged funding and settlement entry point. No runtime role is granted EXECUTE in this migration.
-- A future authenticated service must bind p_actor to the authenticated administrator.
CREATE FUNCTION public.paper_admin_adjust(p_user uuid, p_account uuid, p_actor uuid, p_key text, p_action text, p_amount numeric, p_reason text)
RETURNS uuid LANGUAGE plpgsql SECURITY DEFINER SET search_path = pg_catalog, pg_temp AS $$
DECLARE a public."PaperAccounts"%ROWTYPE; previous public."PaperFundingAudits"%ROWTYPE; journal_id uuid; receipt_hash text;
BEGIN
    IF p_user IS NULL OR p_account IS NULL OR p_actor IS NULL OR p_key IS NULL OR length(trim(p_key))=0 OR length(p_key)>128 OR
       p_action NOT IN ('Funding','DeficitSettlement') OR p_action IS NULL OR p_reason IS NULL OR length(trim(p_reason))=0 OR length(p_reason)>512 OR
       p_amount IS NULL OR p_amount <= 0 OR p_amount > 999999999999999999 OR scale(p_amount) > 10 THEN
        RAISE EXCEPTION 'invalid paper administrative action';
    END IF;
    IF NOT EXISTS (SELECT 1 FROM public."AspNetUsers" u JOIN public."AspNetUserRoles" ur ON ur."UserId"=u."Id" JOIN public."AspNetRoles" r ON r."Id"=ur."RoleId"
                   WHERE u."Id"=p_actor AND u."IsActive" AND (u."LockoutEnd" IS NULL OR u."LockoutEnd" <= now()) AND r."NormalizedName"='ADMIN') THEN
        RAISE EXCEPTION 'administrator required' USING ERRCODE='42501';
    END IF;
    SELECT * INTO a FROM public."PaperAccounts" WHERE "Id"=p_account AND "UserId"=p_user FOR UPDATE;
    IF NOT FOUND THEN RAISE EXCEPTION 'paper account not found'; END IF;
    SELECT * INTO previous FROM public."PaperFundingAudits" WHERE "UserId"=p_user AND "AccountId"=p_account AND "IdempotencyKey"=p_key;
    IF FOUND THEN
        IF previous."ActorId"=p_actor AND previous."Action"=p_action AND previous."Amount"=p_amount AND previous."Reason"=p_reason THEN RETURN previous."JournalId"; END IF;
        RAISE EXCEPTION 'idempotency conflict';
    END IF;
    IF EXISTS (SELECT 1 FROM public."PaperReceipts" WHERE "UserId"=p_user AND "AccountId"=p_account AND "IdempotencyKey"=p_key) THEN RAISE EXCEPTION 'idempotency conflict'; END IF;
    IF NOT coalesce((SELECT matches FROM public.paper_reconcile_account(p_user,p_account)),false) THEN RAISE EXCEPTION 'paper ledger reconciliation failed'; END IF;
    IF p_action='DeficitSettlement' AND (p_amount > a."Available" OR p_amount > a."DeficitLiability") THEN RAISE EXCEPTION 'insufficient funds or deficit'; END IF;
    journal_id := gen_random_uuid();
    INSERT INTO public."PaperJournals" ("Id","UserId","AccountId","OperationKey","Kind","Sequence","TransactionId","CreatedAtUtc")
      VALUES (journal_id,p_user,p_account,p_key,p_action,0,0,now());
    INSERT INTO public."PaperJournalLines" ("Id","UserId","AccountId","JournalId","LineNumber","LedgerAccount","Side","Amount") VALUES
      (gen_random_uuid(),p_user,p_account,journal_id,1,CASE WHEN p_action='Funding' THEN 'Available' ELSE 'DeficitLiability' END,'Debit',p_amount),
      (gen_random_uuid(),p_user,p_account,journal_id,2,CASE WHEN p_action='Funding' THEN 'SimulationFunding' ELSE 'Available' END,'Credit',p_amount);
    INSERT INTO public."PaperFundingAudits" ("Id","UserId","AccountId","JournalId","ActorId","IdempotencyKey","Action","Reason","Amount","CreatedAtUtc")
      VALUES (gen_random_uuid(),p_user,p_account,journal_id,p_actor,p_key,p_action,p_reason,p_amount,now());
    receipt_hash := encode(sha256(convert_to(jsonb_build_array(p_user,p_account,p_actor,p_key,p_action,p_amount,p_reason)::text,'UTF8')),'hex');
    INSERT INTO public."PaperReceipts" ("Id","UserId","AccountId","IdempotencyKey","RequestHash","ResponseJson","CreatedAtUtc")
      VALUES (gen_random_uuid(),p_user,p_account,p_key,receipt_hash,jsonb_build_object('journalId',journal_id,'action',p_action),now());
    INSERT INTO public."OutboxMessages" ("Id","IdempotencyKey","Payload","CreatedAtUtc")
      VALUES (gen_random_uuid(),'paper-admin:' || journal_id::text,
              jsonb_build_object('type','PaperAdministrativeAdjustment','userId',p_user,'accountId',p_account,'journalId',journal_id,'actorId',p_actor,'action',p_action),now());
    RETURN journal_id;
END $$;

REVOKE ALL ON TABLE public."PaperAccounts", public."PaperOrders", public."PaperPositions", public."PaperFills", public."PaperProtections",
    public."PaperReceipts", public."PaperJournals", public."PaperJournalLines", public."PaperFundingAudits", public."PaperJournalSeals", public."PaperBalanceEntries" FROM PUBLIC;
REVOKE ALL ON FUNCTION public.paper_admin_adjust(uuid,uuid,uuid,text,text,numeric,text) FROM PUBLIC;
REVOKE ALL ON FUNCTION public.paper_reconcile_account(uuid,uuid) FROM PUBLIC;
REVOKE ALL ON FUNCTION public.paper_ledger_immutable(), public.paper_account_zero_open(), public.paper_protect_projection(),
    public.paper_journal_initialize(), public.paper_line_same_transaction(), public.paper_journal_finalize(), public.paper_journal_line_balance() FROM PUBLIC;
-- A revoke from PUBLIC does not undo inherited grants. Reject unsafe test-role default ACLs.
DO $$
DECLARE role_name text; table_name text;
BEGIN
  IF current_database() = 'tradecore_paper_test' THEN
    FOREACH role_name IN ARRAY ARRAY['tradecore_paper_test_app','tradecore_paper_test_runner'] LOOP
      IF EXISTS (SELECT 1 FROM pg_catalog.pg_roles WHERE rolname=role_name) THEN
        FOREACH table_name IN ARRAY ARRAY['PaperAccounts','PaperOrders','PaperPositions','PaperFills','PaperProtections',
            'PaperReceipts','PaperJournals','PaperJournalLines','PaperFundingAudits','PaperJournalSeals','PaperBalanceEntries'] LOOP
          IF pg_catalog.has_table_privilege(role_name, pg_catalog.format('public.%I',table_name), 'INSERT,UPDATE,DELETE,TRUNCATE') THEN
            RAISE EXCEPTION 'unsafe inherited paper table privilege';
          END IF;
        END LOOP;
        IF pg_catalog.has_function_privilege(role_name, 'public.paper_admin_adjust(uuid,uuid,uuid,text,text,numeric,text)', 'EXECUTE') THEN
          RAISE EXCEPTION 'unsafe inherited paper administrative privilege';
        END IF;
      END IF;
    END LOOP;
  END IF;
END $$;

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261126104654_PaperDoubleEntryLedger', '10.0.15');

DO $$ BEGIN
  IF current_user <> 'tradecore_paper_ledger_owner' OR NOT EXISTS (
    SELECT 1 FROM pg_catalog.pg_roles WHERE rolname=current_user AND NOT rolcanlogin AND NOT rolsuper
      AND NOT rolcreatedb AND NOT rolcreaterole AND NOT rolreplication AND NOT rolbypassrls) THEN
    RAISE EXCEPTION 'paper migration requires the dedicated non-login ledger owner';
  END IF;
END $$;

ALTER TABLE "PaperProtections" ADD CONSTRAINT "CK_PaperProtections_Integrity" CHECK ("Kind" IN ('StopLoss','TakeProfit') AND "Side" IN ('Buy','Sell') AND "Status" IN ('Active','Filled','Cancelled') AND ("Status" <> 'Active' OR "Quantity" > 0) AND "Sequence" > 0);

ALTER TABLE "PaperPositions" ADD CONSTRAINT "CK_PaperPositions_Integrity" CHECK ("Side" IN ('Long','Short') AND length(trim("Symbol")) > 0 AND "AverageEntryPrice" > 0 AND CASE WHEN "QuantityStep" > 0 THEN mod("Quantity", "QuantityStep") = 0 ELSE FALSE END);

ALTER TABLE "PaperOrders" ADD CONSTRAINT "CK_PaperOrders_Integrity" CHECK ("Side" IN ('Long','Short') AND "Kind" IN ('Market','Limit') AND "Status" IN ('Pending','New','PartiallyFilled','Filled','Cancelled','Rejected','Expired') AND length(trim("Symbol")) > 0);

ALTER TABLE "PaperJournals" ADD CONSTRAINT "CK_PaperJournals_AllowedKind" CHECK ("Kind" IN ('Funding','DeficitSettlement'));

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261126112351_PaperIntegrityConstraints', '10.0.15');


DO $$ BEGIN
  IF EXISTS (SELECT 1 FROM pg_catalog.pg_constraint con
      JOIN pg_catalog.pg_class child ON child.oid=con.conrelid
      JOIN pg_catalog.pg_namespace child_ns ON child_ns.oid=child.relnamespace
      JOIN pg_catalog.pg_class parent ON parent.oid=con.confrelid
      JOIN pg_catalog.pg_namespace parent_ns ON parent_ns.oid=parent.relnamespace
      WHERE con.contype='f' AND child_ns.nspname='public' AND child.relname LIKE 'Paper%'
        AND (parent_ns.nspname <> 'public' OR NOT con.convalidated)) THEN
    RAISE EXCEPTION 'paper foreign key references an unexpected schema or is unvalidated';
  END IF;
END $$;
COMMIT;
