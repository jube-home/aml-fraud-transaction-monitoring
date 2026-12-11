#!/bin/bash
# psql-leader.sh — finds the Patroni leader and runs SQL

# Secrets never touch disk in plaintext: read them straight out of patroni1's own
# /run/secrets/ mount (Docker secrets are exposed there to any service that references them —
# patroni1 already references PATRONI_SUPERUSER_PASSWORD, and JUBE_APP_PASSWORD /
# JUBE_REPORTING_PASSWORD / JUBE_MIGRATION_PASSWORD are mounted there too, for exactly this).
read_secret() {
    docker exec "$(docker ps -q -f name=patroni1)" cat "/run/secrets/$1"
}

PATRONI_SUPERUSER_PASSWORD="$(read_secret PATRONI_SUPERUSER_PASSWORD)"
JUBE_APP_PASSWORD="$(read_secret JUBE_APP_PASSWORD)"
JUBE_REPORTING_PASSWORD="$(read_secret JUBE_REPORTING_PASSWORD)"
JUBE_MIGRATION_PASSWORD="$(read_secret JUBE_MIGRATION_PASSWORD)"
JUBE_PURGE_PASSWORD="$(read_secret JUBE_PURGE_PASSWORD)"
FLUXNOVA_DB_PASSWORD="$(read_secret FLUXNOVA_DB_PASSWORD)"

# Find the leader node name from patronictl

PATRONI_LIST=$(docker exec "$(docker ps -q -f name=patroni1)" \
    patronictl -c /etc/patroni.yml list 2>&1)

LEADER=$(printf '%s\n' "$PATRONI_LIST" | awk '/Leader/ {print $2}')

if [ -z "$LEADER" ]; then
    echo "ERROR: Could not determine Patroni leader — aborting. patronictl said:" >&2
    printf '%s\n' "$PATRONI_LIST" >&2
    exit 1
fi

echo "Leader is: $LEADER"
echo "Running SQL..."

docker exec -i \
    -e PGPASSWORD="$PATRONI_SUPERUSER_PASSWORD" \
    $(docker ps -q -f name=$LEADER) \
    psql -h haproxy -p 5432 -U postgres \
    -v app_user="$APP_USER" \
    -v app_db="$APP_DB" \
    -v app_password="$JUBE_APP_PASSWORD" \
    -v reporting_password="$JUBE_REPORTING_PASSWORD" \
    -v migration_password="$JUBE_MIGRATION_PASSWORD" \
    -v purge_password="$JUBE_PURGE_PASSWORD" \
    -v fluxnova_password="$FLUXNOVA_DB_PASSWORD" \
    << EOF

SELECT CASE WHEN to_regclass('public."VersionInfo"') IS NOT NULL THEN 'public' ELSE 'jube' END AS jube_schema \gset
SELECT CASE WHEN :'jube_schema' = 'public' THEN 'public' ELSE 'jube, public' END AS jube_search_path,
       :'jube_schema' = 'jube' AS jube_schema_is_own,
       length(:'fluxnova_password') > 0 AS fluxnova_wanted \gset
\echo Jube schema is :jube_schema

CREATE SCHEMA IF NOT EXISTS :"jube_schema";
CREATE EXTENSION IF NOT EXISTS pg_trgm WITH SCHEMA public;
CREATE EXTENSION IF NOT EXISTS vector WITH SCHEMA public;
CREATE USER jube_app WITH PASSWORD '$JUBE_APP_PASSWORD';
CREATE USER jube_reporting WITH PASSWORD '$JUBE_REPORTING_PASSWORD';
CREATE USER jube_migration WITH PASSWORD '$JUBE_MIGRATION_PASSWORD';
CREATE USER jube_purge WITH PASSWORD '$JUBE_PURGE_PASSWORD';
ALTER USER jube_app SET search_path = :jube_search_path;
ALTER USER jube_reporting SET search_path = :jube_search_path;
ALTER USER jube_migration SET search_path = :jube_search_path;
ALTER USER jube_purge SET search_path = :jube_search_path;
\if :jube_schema_is_own
REVOKE ALL ON SCHEMA :"jube_schema" FROM PUBLIC;
\endif
\if :fluxnova_wanted
CREATE USER fluxnova WITH PASSWORD '$FLUXNOVA_DB_PASSWORD' NOSUPERUSER NOCREATEDB NOCREATEROLE;
CREATE SCHEMA IF NOT EXISTS fluxnova AUTHORIZATION fluxnova;
ALTER SCHEMA fluxnova OWNER TO fluxnova;
ALTER USER fluxnova SET search_path = fluxnova;
REVOKE ALL ON SCHEMA fluxnova FROM PUBLIC;
\else
\echo FLUXNOVA_DB_PASSWORD secret not found, the fluxnova account and schema are not created
\endif
GRANT USAGE, CREATE ON SCHEMA :"jube_schema" TO jube_migration;
GRANT SELECT, INSERT, UPDATE, DELETE ON ALL TABLES IN SCHEMA :"jube_schema" TO jube_migration;
GRANT ALL ON ALL SEQUENCES IN SCHEMA :"jube_schema" TO jube_migration;
GRANT CREATE ON DATABASE :app_db TO jube_migration;
GRANT pg_read_all_settings TO jube_migration;
ALTER USER jube_migration NOCREATEDB NOCREATEROLE NOSUPERUSER;
GRANT USAGE ON SCHEMA :"jube_schema" TO jube_app;
GRANT SELECT, INSERT, UPDATE ON ALL TABLES IN SCHEMA :"jube_schema" TO jube_app;
GRANT USAGE, SELECT ON ALL SEQUENCES IN SCHEMA :"jube_schema" TO jube_app;
ALTER DEFAULT PRIVILEGES FOR ROLE jube_migration IN SCHEMA :"jube_schema" GRANT SELECT, INSERT, UPDATE ON TABLES TO jube_app;
ALTER DEFAULT PRIVILEGES FOR ROLE jube_migration IN SCHEMA :"jube_schema" GRANT USAGE, SELECT ON SEQUENCES TO jube_app;
REVOKE INSERT, UPDATE ON "DefaultVisualisationRegistry", "DefaultVisualisationRegistryParameter", "DefaultVisualisationRegistryDatasource", "DefaultVisualisationRegistryDatasourceSeries", "DefaultProcessDefinition", "DefaultRoleRegistry", "DefaultRoleRegistryPermission", "DefaultWorkingCalendar", "DefaultWorkingCalendarDay" FROM jube_app;
GRANT USAGE ON SCHEMA :"jube_schema" TO jube_reporting;
GRANT SELECT ON ALL TABLES IN SCHEMA :"jube_schema" TO jube_reporting;
ALTER DEFAULT PRIVILEGES FOR ROLE jube_migration IN SCHEMA :"jube_schema" GRANT SELECT ON TABLES TO jube_reporting;

-- jube_purge gets SELECT/DELETE on exactly the tables InfrastructureHealthMetricsPurgeStarter chunk-deletes
-- from (Jube.Engine/BackgroundTasks/TaskStarters/InfrastructureHealthMetricsPurgeStarter.cs) and nothing else -
-- unlike jube_app/jube_reporting there is deliberately no ALTER DEFAULT PRIVILEGES here, so a table added to
-- that purge list later needs an explicit GRANT added to this script, rather than silently inheriting delete
-- rights it was never reviewed for.
GRANT USAGE ON SCHEMA :"jube_schema" TO jube_purge;
SET search_path = :jube_search_path;
GRANT SELECT, DELETE ON "ApplicationLogEntry" TO jube_purge;
GRANT SELECT, DELETE ON "ContainerLogEntry" TO jube_purge;
GRANT SELECT, DELETE ON "DockerContainerMetric" TO jube_purge;
GRANT SELECT, DELETE ON "DockerEvent" TO jube_purge;
GRANT SELECT, DELETE ON "DockerHostMetric" TO jube_purge;
GRANT SELECT, DELETE ON "DotNetRuntimeMetric" TO jube_purge;
GRANT SELECT, DELETE ON "EntityAnalysisModelResponseTimePipelineCounter" TO jube_purge;
GRANT SELECT, DELETE ON "EntityAnalysisModelStagePerformanceCounter" TO jube_purge;
GRANT SELECT, DELETE ON "EntityAnalysisModelTaskPerformanceCounter" TO jube_purge;
GRANT SELECT, DELETE ON "EtcdClusterEvent" TO jube_purge;
GRANT SELECT, DELETE ON "EtcdMemberStatus" TO jube_purge;
GRANT SELECT, DELETE ON "OpenTelemetryMetric" TO jube_purge;
GRANT SELECT, DELETE ON "OtlpDispatchCounter" TO jube_purge;
GRANT SELECT, DELETE ON "PatroniClusterEvent" TO jube_purge;
GRANT SELECT, DELETE ON "PatroniMemberStatus" TO jube_purge;
GRANT SELECT, DELETE ON "PostgresMetric" TO jube_purge;
GRANT SELECT, DELETE ON "PostgresReplicationStatus" TO jube_purge;
GRANT SELECT, DELETE ON "PostgresLogEntry" TO jube_purge;
GRANT SELECT, DELETE ON "RespConnectionEvent" TO jube_purge;
GRANT SELECT, DELETE ON "RespConnectionMultiplexerMetric" TO jube_purge;
GRANT SELECT, DELETE ON "RespCallCounter" TO jube_purge;
GRANT SELECT, DELETE ON "RespMetric" TO jube_purge;
GRANT SELECT, DELETE ON "RespSentinelEvent" TO jube_purge;
GRANT SELECT, DELETE ON "RespOrchestratorQuorum" TO jube_purge;
GRANT SELECT, DELETE ON "RespOrchestratorStatus" TO jube_purge;
GRANT SELECT, DELETE ON "RespOrchestratorEvent" TO jube_purge;
GRANT SELECT, DELETE ON "ModelInvokeWarning" TO jube_purge;
GRANT SELECT, DELETE ON "ArchiverStagePerformanceCounter" TO jube_purge;
GRANT SELECT, DELETE ON "CaseCreationStagePerformanceCounter" TO jube_purge;
GRANT SELECT, DELETE ON "BackgroundJobPerformanceCounter" TO jube_purge;
GRANT SELECT, DELETE ON "BackgroundQueuePerformanceCounter" TO jube_purge;
GRANT SELECT, DELETE ON "RespMessageQueuePerformanceCounter" TO jube_purge;
GRANT SELECT, DELETE ON "DynamicSqlPerformanceCounter" TO jube_purge;
GRANT SELECT, DELETE ON "CaseCreationWarning" TO jube_purge;
GRANT SELECT, DELETE ON "ArchiverWarning" TO jube_purge;
GRANT SELECT, DELETE ON "CaptureQueueHealth" TO jube_purge;
GRANT SELECT, DELETE ON "RespSentinelStatus" TO jube_purge;
GRANT SELECT, DELETE ON "RespSlowOperation" TO jube_purge;
GRANT SELECT, DELETE ON "HttpProcessingCounter" TO jube_purge;
GRANT SELECT, DELETE ON "EntityAnalysisAsynchronousQueueBalance" TO jube_purge;
GRANT SELECT, DELETE ON "EntityAnalysisModelAsynchronousQueueBalance" TO jube_purge;
GRANT SELECT, DELETE ON "EntityAnalysisModelProcessingCounter" TO jube_purge;
GRANT SELECT, DELETE ON "HAProxyServerStatus" TO jube_purge;
GRANT SELECT, DELETE ON "HAProxyReachabilityProbe" TO jube_purge;
GRANT SELECT, DELETE ON "OverlayNetworkTaskDrift" TO jube_purge;
GRANT SELECT, DELETE ON "Archive" TO jube_purge;
GRANT SELECT, DELETE ON "ArchiveKey" TO jube_purge;
GRANT SELECT, DELETE ON "ArchiveKeyVersion" TO jube_purge;
GRANT SELECT, DELETE ON "ArchiveTag" TO jube_purge;
GRANT SELECT, DELETE ON "ArchiveTagVersion" TO jube_purge;
GRANT SELECT, DELETE ON "ArchiveVersion" TO jube_purge;
GRANT SELECT, DELETE ON "GraphNode" TO jube_purge;
GRANT SELECT, DELETE ON "GraphEdge" TO jube_purge;
GRANT SELECT, UPDATE ON "ErasureRequest" TO jube_purge;
GRANT SELECT, UPDATE ("Json") ON "Case" TO jube_purge;
GRANT SELECT ON "EntityAnalysisModel" TO jube_purge;
GRANT SELECT ON "CaseWorkflow" TO jube_purge;
GRANT SELECT, DELETE ON "AskJoobyMemory" TO jube_purge;
GRANT SELECT, DELETE ON "AskJoobyDataCache" TO jube_purge;
GRANT SELECT, DELETE ON "TransactionInboundQueue" TO jube_purge;
GRANT SELECT, DELETE ON "CacheSetHash" TO jube_purge;
GRANT SELECT ON "Case" TO jube_purge;
GRANT SELECT, UPDATE ("EndedNote") ON "ProcessInstance" TO jube_purge;
GRANT SELECT, UPDATE ("ResultJson", "Message") ON "ProcessStepLedger" TO jube_purge;
GRANT SELECT, UPDATE ("VariablesJson", "StatusId", "ReasonCode") ON "ProcessOutbox" TO jube_purge;
GRANT SELECT, UPDATE ("EventJson") ON "ProcessEmission" TO jube_purge;
-- Added with the operational log, counter, batch and retention-configured purges (InfrastructureHealthMetricsPurgeStarter).
GRANT SELECT, DELETE ON "CachePayloadRemovalBatch" TO jube_purge;
GRANT SELECT, DELETE ON "CachePayloadRemovalBatchEntry" TO jube_purge;
GRANT SELECT, DELETE ON "CachePayloadRemovalBatchResponseTime" TO jube_purge;
GRANT SELECT, DELETE ON "CachePayloadLatestRemovalBatch" TO jube_purge;
GRANT SELECT, DELETE ON "CachePayloadLatestRemovalBatchEntry" TO jube_purge;
GRANT SELECT, DELETE ON "CachePayloadLatestRemovalBatchResponseTime" TO jube_purge;
GRANT SELECT, DELETE ON "CacheTtlCounterEntryRemovalBatch" TO jube_purge;
GRANT SELECT, DELETE ON "CacheTtlCounterEntryRemovalBatchEntry" TO jube_purge;
GRANT SELECT, DELETE ON "CacheTtlCounterEntryRemovalBatchResponseTime" TO jube_purge;
GRANT SELECT, DELETE ON "HashCacheAssemblyInstanceJournal" TO jube_purge;
GRANT SELECT, DELETE ON "LocalCacheInstanceKey" TO jube_purge;
GRANT SELECT, DELETE ON "LocalCacheInstanceLru" TO jube_purge;
GRANT SELECT, DELETE ON "DynamicSqlQueryLog" TO jube_purge;
GRANT SELECT, DELETE ON "VisualisationRegistryDatasourceExecutionLog" TO jube_purge;
GRANT SELECT, DELETE ON "VisualisationRegistryDatasourceExecutionLogParameter" TO jube_purge;
GRANT SELECT, DELETE ON "EntityAnalysisModelSampleExecutionLog" TO jube_purge;
GRANT SELECT, DELETE ON "EntityAnalysisModelSynchronisationError" TO jube_purge;
GRANT SELECT, DELETE ON "CaseEvent" TO jube_purge;
GRANT SELECT, DELETE ON "CaseStatusTransition" TO jube_purge;
GRANT SELECT, DELETE ON "CaseChecklistEvent" TO jube_purge;
GRANT SELECT, DELETE ON "CaseServiceLevelBreach" TO jube_purge;
GRANT SELECT, DELETE ON "CaseRiskAssessment" TO jube_purge;
GRANT SELECT, DELETE ON "UserLogin" TO jube_purge;
GRANT SELECT, DELETE ON "UserLogout" TO jube_purge;
GRANT SELECT, DELETE ON "UserInTenantSwitchLog" TO jube_purge;
GRANT SELECT, DELETE ON "WafAttack" TO jube_purge;
GRANT SELECT, DELETE ON "UserNotification" TO jube_purge;
GRANT SELECT, DELETE ON "AskJoobyRun" TO jube_purge;
GRANT SELECT, DELETE ON "AskJoobyToolCall" TO jube_purge;
GRANT SELECT, DELETE ON "AskJoobyModelCall" TO jube_purge;
GRANT SELECT, DELETE ON "AskJoobyWebSearchCall" TO jube_purge;
GRANT SELECT, DELETE ON "AskJoobyOpenCorporatesCall" TO jube_purge;
GRANT SELECT, DELETE ON "AskJoobyEmbeddingCall" TO jube_purge;
GRANT SELECT, DELETE ON "AskJoobyRerankCall" TO jube_purge;
GRANT SELECT, DELETE ON "AskJoobyTurnCost" TO jube_purge;
GRANT SELECT, DELETE ON "AskJoobyTurnEvent" TO jube_purge;
GRANT SELECT, DELETE ON "AskJoobyTurnCommand" TO jube_purge;
GRANT SELECT, DELETE ON "AskJoobyRouting" TO jube_purge;
GRANT SELECT, DELETE ON "AskJoobyAgentGuardRejection" TO jube_purge;
GRANT SELECT, DELETE ON "AskJoobyMessage" TO jube_purge;
GRANT SELECT, DELETE ON "ActivationWatcher" TO jube_purge;
GRANT SELECT, DELETE ON "EntityAnalysisModelActivationRuleCounterHistory" TO jube_purge;
GRANT SELECT, DELETE ON "EntityAnalysisModelEngineSnapshot" TO jube_purge;
GRANT SELECT, DELETE ON "CaseKeyJournalTagJobRow" TO jube_purge;
GRANT SELECT ON "CaseKeyJournalTagJob" TO jube_purge;
GRANT SELECT ON "CaseNote" TO jube_purge;
GRANT SELECT ON "CaseAgentRun" TO jube_purge;
GRANT DELETE ON "ProcessOutbox" TO jube_purge;
GRANT DELETE ON "ProcessEmission" TO jube_purge;
GRANT SELECT, DELETE ON "ProcessDecisionLog" TO jube_purge;
GRANT SELECT, DELETE ON "ProcessStepLedger" TO jube_purge;
GRANT SELECT, DELETE ON "ProcessTaskEmail" TO jube_purge;
GRANT SELECT, DELETE ON "ProcessTaskCompletion" TO jube_purge;
GRANT SELECT, DELETE ON "ProcessInstance" TO jube_purge;
GRANT SELECT, DELETE ON "CaseWorkflowDispatch" TO jube_purge;
GRANT SELECT, DELETE ON "SanctionRescreenRun" TO jube_purge;
GRANT SELECT, DELETE ON "SanctionRescreenHit" TO jube_purge;
GRANT SELECT, DELETE ON "ModelDriftObservation" TO jube_purge;
GRANT SELECT, UPDATE ("PayloadJson", "FingerprintJson", "DecisionReason") ON "CaseDecisionRequest" TO jube_purge;
EOF

echo "Done."