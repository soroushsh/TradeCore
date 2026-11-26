namespace TradeCore.Infrastructure.Persistence;

/// <summary>PostgreSQL-only ledger guards. No paper execution endpoint is enabled by this schema.</summary>
internal static class PaperLedgerSql
{
    internal const string Install = """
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
""";
}
