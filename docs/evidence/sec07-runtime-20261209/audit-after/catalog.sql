BEGIN ISOLATION LEVEL SERIALIZABLE READ ONLY;
DO $$ BEGIN IF (SELECT system_identifier::text FROM pg_control_system()) <> '7717328244798917380' OR current_setting('data_directory') <> 'C:/Users/Tarahan/Documents/Codex/private-tc-sec07-publish-01a25b6e/data' OR inet_server_port()<>55436 OR current_database()<>'tc_sec07_r2' OR current_setting('server_version_num')<>'180007' OR session_user<>'tradecore_m06_bootstrap' OR current_user<>session_user OR (SELECT oid FROM pg_database WHERE datname=current_database())<>16388 OR NOT (SELECT ssl FROM pg_stat_ssl WHERE pid=pg_backend_pid()) OR current_setting('fsync')<>'on' OR current_setting('full_page_writes')<>'on' OR current_setting('synchronous_commit')<>'on' THEN RAISE EXCEPTION 'Disposable identity mismatch'; END IF; END $$;
SELECT json_build_object(
 'system',(SELECT system_identifier::text FROM pg_control_system()),
 'database',(SELECT row_to_json(x) FROM (SELECT oid,datname,datdba,datacl FROM pg_database WHERE datname=current_database()) x),
 'roles',(SELECT json_agg(x ORDER BY x.rolname) FROM (SELECT oid,rolname,rolsuper,rolinherit,rolcreaterole,rolcreatedb,rolcanlogin,rolreplication,rolbypassrls FROM pg_roles WHERE rolname IN ('tradecore_m06_bootstrap','tradecore_paper_test_runner','tradecore_financial_test_service','tc_sec07_privileges')) x),
 'memberships',(SELECT json_agg(x ORDER BY x.member,x.roleid) FROM (SELECT roleid,member,grantor,admin_option,inherit_option,set_option FROM pg_auth_members) x),
 'schemas',(SELECT json_agg(x ORDER BY x.oid) FROM (SELECT oid,nspname,nspowner,nspacl FROM pg_namespace) x),
 'runnerDdl',(SELECT count(*) FROM pg_namespace WHERE has_schema_privilege('tradecore_paper_test_runner',oid,'CREATE')),
 'runnerMember',(SELECT count(*) FROM pg_auth_members WHERE member=(SELECT oid FROM pg_roles WHERE rolname='tradecore_paper_test_runner')),
 'runnerDatabaseDdl',has_database_privilege('tradecore_paper_test_runner',current_database(),'CREATE,TEMP'),
 'userObjects',(SELECT count(*) FROM pg_class WHERE relnamespace IN (SELECT oid FROM pg_namespace WHERE nspname NOT LIKE 'pg_%' AND nspname<>'information_schema')),
 'activeOther',(SELECT count(*) FROM pg_stat_activity WHERE pid<>pg_backend_pid() AND datname=current_database()))::text;
COMMIT;
