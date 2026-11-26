/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.
 *
 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using Jube.DynamicEnvironment.Logging;
using log4net;
using log4net.Appender;
using log4net.Config;
using log4net.Core;
using log4net.Layout;
using log4net.Repository.Hierarchy;

namespace Jube.DynamicEnvironment
{
    public class DynamicEnvironment
    {
        private readonly Dictionary<string, string> appSettings;
        private readonly HashSet<string> explicitKeys = new(StringComparer.Ordinal);
        private readonly List<string> legacySettingMessages = [];

        public DynamicEnvironment()
        {
            appSettings = new Dictionary<string, string>
            {
                {
                    "ModelSynchronisationWait", "10000"
                },
                {
                    "EnableNotification", "True"
                },
                {
                    "EnableTtlCounter", "True"
                },
                {
                    "ConnectionString", null
                },
                {
                    "ReportConnectionString", null
                },
                {
                    "MigrationConnectionString", null
                },
                {
                    "PurgeConnectionString", null
                },
                {
                    "PgPoolClearDebounceMilliseconds", "5000"
                },
                {
                    "PgMaxConnectionRetries", "10"
                },
                {
                    "EnableSearchKeyCache", "True"
                },
                {
                    "EnableCasesAutomation", "True"
                },
                {
                    "CasesAutomationWait", "60000"
                },
                {
                    "EnableCaseEscalation", "True"
                },
                {
                    "CaseEscalationWait", "30000"
                },
                {
                    "CaseEscalationBatchSize", "200"
                },
                {
                    "CaseChecklistReconcileMaxAgeSeconds", "60"
                },
                {
                    "CaseFileAllowedExtensions",
                    "pdf,doc,docx,xls,xlsx,ppt,pptx,odt,ods,odp,rtf,txt,csv,tsv,json,xml,md,log,png,jpg,jpeg,gif,webp,bmp," +
                    "tif,tiff,heic,zip,7z,gz,tgz,tar,eml,msg,mbox,mp3,wav,mp4,mov"
                },
                {
                    "CaseFileAllowedContentTypes",
                    "application/pdf,image/png,image/jpeg,image/gif,image/webp,image/bmp,image/tiff,application/zip," +
                    "application/x-ole-storage,application/x-7z-compressed,application/gzip,application/x-tar," +
                    "application/rtf,audio/mpeg,audio/wav,video/mp4,text/plain"
                },
                {
                    "EnableCaseChecklistSlaSweep", "True"
                },
                {
                    "CaseChecklistSlaSweepSeconds", "60"
                },
                {
                    "CaseChecklistSlaSweepBatchSize", "200"
                },
                {
                    "SanctionMatchDetailMaximum", "5"
                },
                {
                    "AmqpPrefetch", "50"
                },
                {
                    "AmqpInboundQueueDurable", "False"
                },
                {
                    "EnableInboundQueue", "True"
                },
                {
                    "InboundQueueBatchSize", "50"
                },
                {
                    "InboundQueueConcurrency", "8"
                },
                {
                    "InboundQueuePollMilliseconds", "250"
                },
                {
                    "InboundQueueMaximumAttempts", "5"
                },
                {
                    "InboundQueueVisibilitySeconds", "120"
                },
                {
                    "InboundQueueMaximumDepth", "100000"
                },
                {
                    "EnableGraphEntityResolution", "False"
                },
                {
                    "WaitGraphEntityResolution", "3600000"
                },
                {
                    "GraphEntityMatchMaximumCluster", "10"
                },
                {
                    "GraphEntityMatchAutoConfirmHard", "False"
                },
                {
                    "GraphEntityMatchFuzzyKeys", null
                },
                {
                    "GraphEntityMatchMinimumPosterior", "0.2"
                },
                {
                    "EnableEntityRiskReview", "False"
                },
                {
                    "WaitEntityRiskReview", "86400000"
                },
                {
                    "EnableCaseTriage", "False"
                },
                {
                    "CaseTriageQaOverrideFactor", "3"
                },
                {
                    "EnableCaseTriageReplay", "False"
                },
                {
                    "WaitCaseTriageReplay", "30000"
                },
                {
                    "CaseTriageReplayMinimumScored", "30"
                },
                {
                    "CaseTriageReplayMaximumUnusableRate", "0.1"
                },
                {
                    "CaseTriageReplayMaximumMissedRiskRate", "0"
                },
                {
                    "CaseTriageReplayMaximumOverEscalationRate", "0.2"
                },
                {
                    "CaseTriageReplayMaximumInconclusiveRate", "0.25"
                },
                {
                    "CaseTriageReplayMinimumAgreementRate", "0.8"
                },
                {
                    "WaitCaseTriage", "600000"
                },
                {
                    "CaseTriageUsers", null
                },
                {
                    "CaseTriageWorkflows", null
                },
                {
                    "CaseTriageMaximumCases", "25"
                },
                {
                    "EnableModelDriftMonitoring", "False"
                },
                {
                    "WaitModelDrift", "86400000"
                },
                {
                    "ModelDriftRecentDays", "7"
                },
                {
                    "ModelDriftBaselineDays", "28"
                },
                {
                    "ModelDriftMinimumSamples", "200"
                },
                {
                    "ModelDriftMaximumSamples", "50000"
                },
                {
                    "EnableCaseDigest", "False"
                },
                {
                    "CaseDigestHourUtc", "7"
                },
                {
                    "CaseDigestDays", "1,2,3,4,5"
                },
                {
                    "CaseDigestEmail", "False"
                },
                {
                    "EnableSanctionRescreen", "False"
                },
                {
                    "SanctionRescreenDays", "30"
                },
                {
                    "SanctionRescreenMaximumNames", "100000"
                },
                {
                    "EnableRetentionPurge", "False"
                },
                {
                    "RetentionPurgeDryRun", "True"
                },
                {
                    "RetentionArchiveDays", "0"
                },
                {
                    "RetentionPurgeDeleteLimit", "1000"
                },
                {
                    "WaitRetentionPurge", "86400000"
                },
                {
                    "EnableErasureExecution", "True"
                },
                {
                    "WaitErasureExecution", "30000"
                },
                {
                    "ErasureRetentionMinimumDays", "1825"
                },
                {
                    "EnableCaseServiceLevelSweep", "False"
                },
                {
                    "CaseServiceLevelSweepSeconds", "60"
                },
                {
                    "CaseServiceLevelSweepBatchSize", "200"
                },
                {
                    "EnableCaseRisk", "True"
                },
                {
                    "CaseRiskWait", "30000"
                },
                {
                    "CaseRiskSweepMinutes", "15"
                },
                {
                    "CaseRiskBatchSize", "200"
                },
                {
                    "CaseRiskKappa", "0.7"
                },
                {
                    "CaseRiskRho", "0.3"
                },
                {
                    "CaseRiskPriorStrength", "20"
                },
                {
                    "CaseRiskBaseRatePrior", "0.08"
                },
                {
                    "CaseRiskDeadlineLaneDays", "2"
                },
                {
                    "CaseRiskKeyHistoryHalfLifeDays", "180"
                },
                {
                    "CaseRiskImpactWeights", "1,3,10,30,100"
                },
                {
                    "CaseRiskMoneyBands", "5000,100000,1000000,10000000"
                },
                {
                    "CaseRiskQaSampleRate", "0.05"
                },
                {
                    "CaseRiskQaMaxPriority", "25"
                },
                {
                    "EnableEntityModel", "True"
                },
                {
                    "ArchiverPersistThreads", "4"
                },
                {
                    "ModelInvokeAsynchronousThreads", "1"
                },
                {
                    "BulkCopyThreshold", "1000"
                },
                {
                    "CaseCreationWarnThresholdMilliseconds", "10000"
                },
                {
                    "ArchiverWarnThresholdMilliseconds", "10000"
                },
                {
                    "ActivationWatcherBulkCopyThreshold", "100"
                },
                {
                    "ReprocessingThreads", "1"
                },
                {
                    "ThreadPoolManualControl", "False"
                },
                {
                    "MinThreadPoolThreads", "30"
                },
                {
                    "MaxThreadPoolThreads", "1000"
                },
                {
                    "MaximumModelInvokeAsyncQueue", "10000"
                },
                {
                    "SMTPHost", null
                },
                {
                    "SMTPPort", "587"
                },
                {
                    "SMTPUser", null
                },
                {
                    "SMTPPassword", null
                },
                {
                    "SMTPFrom", null
                },
                {
                    "ClickatellAPIKey", null
                },
                {
                    "HttpAdaptationUrl", "http://localhost:5001"
                },
                {
                    "HttpAdaptationTimeout", "1000"
                },
                {
                    "HttpAdaptationValidateSsl", "True"
                },
                {
                    "HttpAdaptationAllowInsecureTargets", "False"
                },
                {
                    "ResilientHttpFailureRatio", "0.5"
                },
                {
                    "ResilientHttpMinimumThroughput", "5"
                },
                {
                    "ResilientHttpSamplingDurationSeconds", "30"
                },
                {
                    "ResilientHttpBreakDurationSeconds", "30"
                },
                {
                    "ResilientHttpMaxRetries", "0"
                },
                {
                    "ResilientHttpRetryDelayMilliseconds", "100"
                },
                {
                    "ReprocessingBulkLimit", "10000"
                },
                {
                    "EnableMigration", "True"
                },
                {
                    "EnableSanction", "True"
                },
                {
                    "NegotiateAuthentication", "False"
                },
                {
                    "EnableExhaustiveTraining", "True"
                },
                {
                    "EnableAdvancedAnalyticsTraining", "True"
                },
                {
                    "AdvancedAnalyticsTrainingPollSeconds", "5"
                },
                {
                    "AdvancedAnalyticsTrainingMaxConcurrentRuns", "2"
                },
                {
                    "AdvancedAnalyticsTrainingMaxConcurrentRunsPerTenant", "1"
                },
                {
                    "AdvancedAnalyticsTrainingMaxRunSeconds", "1800"
                },
                {
                    "AdvancedAnalyticsTrainingHeartbeatSeconds", "10"
                },
                {
                    "AdvancedAnalyticsTrainingStaleSeconds", "120"
                },
                {
                    "AdvancedAnalyticsTrainingInlineMaxRows", "20000"
                },
                {
                    "AdvancedAnalyticsTrainingInlineMaxBytes", "16777216"
                },
                {
                    "AdvancedAnalyticsTrainingOnlineMaxRows", "2000"
                },
                {
                    "EnableReprocessing", "True"
                },
                {
                    "ExhaustiveDatasetUploadMaxBytes", "52428800"
                },
                {
                    "ExhaustiveDatasetUploadMaxRows", "1000000"
                },
                {
                    "ExhaustiveDatasetUploadMaxColumns", "500"
                },
                {
                    "PreservationImportMaxBytes", "104857600"
                },
                {
                    "PreservationImportMaxDecompressedBytes", "1073741824"
                },
                {
                    "PreservationSalt", null
                },
                {
                    "JempFileLegacyEncryptionFallback", "True"
                },
                {
                    "PreservationSnapshotMaxPerTenant", "200"
                },
                {
                    "PreservationSnapshotMaxAgeDays", "365"
                },
                {
                    "ExhaustiveBatchRecallMaxRows", "2000"
                },
                {
                    "SanctionLoaderWait", "3600000"
                },
                {
                    "EnableSanctionLoaderChangePoll", "True"
                },
                {
                    "SanctionLoaderChangePoll", "60000"
                },
                {
                    "EnableSanctionLoader", "False"
                },
                {
                    "EnableDynamicEval", "False"
                },
                {
                    "EnableInlineScriptExecution", "False"
                },
                {
                    "ResponseScriptTimeoutMilliseconds", "2000"
                },
                {
                    "EnableInlineScriptEvents", "True"
                },
                {
                    "ProcessOfferAnyWhenNoneConfigured", "False"
                },
                {
                    "EnableMockEndpoints", "True"
                },
                {
                    "EnableMockMfaEndpoint", "False"
                },
                {
                    "EnableVisualisationDatasourceTableAllowList", "True"
                },
                {
                    "ReportStatementTimeoutSeconds", "30"
                },
                {
                    "ReportMaximumCellBytes", "1048576"
                },
                {
                    "ReportMaximumResultBytes", "33554432"
                },
                {
                    "DynamicSqlSlowStatementSeconds", "5"
                },
                {
                    "BackgroundJobRunningWarnMinutes", "10"
                },
                {
                    "ExhaustiveTrainingMaxRunMinutes", "360"
                },
                {
                    "GraphArchiveKeyIndexCommandTimeoutSeconds", "3600"
                },
                {
                    "HostedServiceFaultStopsHost", "False"
                },
                {
                    "DynamicSqlJit", "False"
                },
                {
                    "ApprovalsRequired", "1"
                },
                {
                    "CaseSuppressionMaxDurationDays", "366"
                },
                {
                    "CaseSuppressionPendingLapseDays", "14"
                },
                {
                    "EnableBacktest", "True"
                },
                {
                    "BacktestThreads", "1"
                },
                {
                    "BacktestMaxRows", "1000000"
                },
                {
                    "BacktestOnlineMaxRows", "10000"
                },
                {
                    "BacktestOnlineMaxSeconds", "60"
                },
                {
                    "BacktestMaxPendingPerModel", "5"
                },
                {
                    "BacktestMaxPendingPerTenant", "20"
                },
                {
                    "ParseWindowSeconds", "60"
                },
                {
                    "ParseMaxPerUserPerWindow", "120"
                },
                {
                    "ParseMaxPerTenantPerWindow", "600"
                },
                {
                    "SampleMaxBytes", "33554432"
                },
                {
                    "SynchronisationScheduleWindowMinutes", "10"
                },
                {
                    "SynchronisationScheduleMaxPerTenant", "100"
                },
                {
                    "SynchronisationScheduleMaxPerModel", "30"
                },
                {
                    "BacktestPageSize", "5000"
                },
                {
                    "BacktestMaxRunInterval", "s"
                },
                {
                    "BacktestMaxRunIntervalValue", "3600"
                },
                {
                    "BacktestStaleInterval", "s"
                },
                {
                    "BacktestStaleIntervalValue", "120"
                },
                {
                    "BacktestMaxConcurrentRunsPerTenant", "1"
                },
                {
                    "ActivationWatcherAllowPersist", "True"
                },
                {
                    "ActivationWatcherPersistThreads", "1"
                },
                {
                    "AMQP", "False"
                },
                {
                    "AMQPUri", null
                },
                {
                    "JWTValidAudience", "http://localhost:5001"
                },
                {
                    "JWTValidIssuer", "http://localhost:5001"
                },
                {
                    "JWTKey", null
                },
                {
                    "PasswordHashingKey", null
                },
                {
                    "EnablePublicInvokeController", "True"
                },
                {
                    "EnableEngine", "True"
                },
                {
                    "ExhaustiveTrialsLimit", "1000"
                },
                {
                    "ExhaustiveMinVariableCount", "5"
                },
                {
                    "ExhaustiveMaxVariableCount", "30"
                },
                {
                    "ExhaustiveTrainingDataSamplePercentage", "0.6"
                },
                {
                    "ExhaustiveCrossValidationDataSamplePercentage", "0.2"
                },
                {
                    "ExhaustiveTestingDataSamplePercentage", "0.2"
                },
                {
                    "ExhaustiveValidationTestingActivationThreshold", "0.5"
                },
                {
                    "ExhaustiveTopologySinceImprovementLimit", "10"
                },
                {
                    "ExhaustiveLayerDepthLimit", "4"
                },
                {
                    "ExhaustiveLayerWidthLimitInputLayerFactor", "4"
                },
                {
                    "ExhaustiveTopologyComplexityLimit", "10000"
                },
                {
                    "ExhaustiveActivationFunctionExplorationEpochs", "3"
                },
                {
                    "ExhaustiveTopologyExplorationEpochs", "3"
                },
                {
                    "ExhaustiveTopologyFinalisationEpochs", "20"
                },
                {
                    "ExhaustiveSimulationsCount", "100"
                },
                {
                    "ExhaustiveChallengerModelBaseProbability", "0.1"
                },
                {
                    "ExhaustiveAnomalyAutoBudgetSeconds", "120"
                },
                {
                    "ExhaustiveRecallTimeout", "1000"
                },
                {
                    "ExhaustiveZScoreClipBound", "5"
                },
                {
                    "AdvancedAnalyticsStageTimeout", "1000"
                },
                {
                    "AdvancedAnalyticsCacheTtlSeconds", "3600"
                },
                {
                    "AdvancedAnalyticsCacheMaxEntryBytes", "67108864"
                },
                {
                    "AdvancedAnalyticsCacheMaxTenantBytes", "1073741824"
                },
                {
                    "CallbackTimeout", "1000"
                },
                {
                    "StreamingActivationWatcher", "True"
                },
                {
                    "WatcherStreamHeartbeatIntervalSeconds", "15"
                },
                {
                    "WaitPollFromActivationWatcherTable", "5000"
                },
                {
                    "WaitTtlCounterDecrement", "1000"
                },
                {
                    "RespConnectionString", "localhost"
                },
                {
                    "RespSentinelConnectTimeout", "2000"
                },
                {
                    "RespSentinelSyncTimeout", "2000"
                },
                {
                    "RespSentinelConnectRetry", "1"
                },
                {
                    "RespReconnectRetryBaseDelay", "100"
                },
                {
                    "RespReconnectRetryMaxDelay", "3000"
                },
                {
                    "RespBacklogFailFast", "False"
                },
                {
                    "RespCommandFlag", "0"
                },
                {
                    "CachePruneServer", "True"
                },
                {
                    "WaitCachePrune", "10000"
                },
                {
                    "WaitHashCacheAssemblyObservability", "60000"
                },
                {
                    "Landlord", "True"
                },
                {
                    "Log4NetConfigFileLocationName", null
                },
                {
                    "Log4NetLogPath", null
                },
                {
                    "Log4NetLogMaximumFileSize", "500MB"
                },
                {
                    "Log4NetLogMaxSizeRollBackups", "100"
                },
                {
                    "Log4NetLogLevel", "WARN"
                },
                {
                    "LocalCache", "True"
                },
                {
                    "LocalCacheFill", "True"
                },
                {
                    "LocalCacheBytes", "1073741824"
                },
                {
                    "RespMessagePackCompression", "True"
                },
                {
                    "WireSerialisationMode", "MessagePack"
                },
                {
                    "WireMessagePackCompression", "None"
                },
                {
                    "WireGeneratedDecoders", "True"
                },
                {
                    "WireEnvelopeEncryption", "False"
                },
                {
                    "WireEnvelopeEncryptionPrivateKey", null
                },
                {
                    "WireEnvelopeEncryptionPublicKey", null
                },
                {
                    "WireHttpCompression", "Gzip"
                },
                {
                    "WireHttpCompressionLevel", "Fastest"
                },
                {
                    "RespStorePayloadCountsAndBytes", "False"
                },
                {
                    "RespPublishSubscribeEvents", "False"
                },
                {
                    "MaxInvokeControllerRequestBytes", "4000"
                },
                {
                    "SearchKeyCacheServerIntervalType", "h"
                },
                {
                    "SearchKeyCacheServerIntervalValue", "1"
                },
                {
                    "AMQPHeartbeatInterval", "s"
                },
                {
                    "AMQPHeartbeatIntervalValue", "30"
                },
                {
                    "CaseCreationThreads", "4"
                },
                {
                    "PartialResponseMessageSerialisation", "True"
                },
                {
                    "RespBackplane", "True"
                },
                {
                    "DataProtectionRespBackplane", "True"
                },
                {
                    "SecretsPath", ""
                },
                {
                    "ApiHmacKey", null
                },
                {
                    "ApiKeyUserStateCacheSeconds", "5"
                },
                {
                    "RespHsetOffloadToPostgres", "False"
                },
                {
                    "SecureHttpCookie", "False"
                },
                {
                    "StrictCookie", "True"
                },
                {
                    "SessionAbsoluteLifetimeInterval", "n"
                },
                {
                    "SessionAbsoluteLifetimeIntervalValue", "720"
                },
                {
                    "MaxConcurrentConnections", "10000"
                },
                {
                    "RevokedSessionCheckInterval", "s"
                },
                {
                    "RevokedSessionCheckIntervalValue", "30"
                },
                {
                    "WafEnabled", "True"
                },
                {
                    "WafRefreshInterval", "s"
                },
                {
                    "WafRefreshIntervalValue", "30"
                },
                {
                    "WafFlushInterval", "s"
                },
                {
                    "WafFlushIntervalValue", "10"
                },
                {
                    "WafMaxInspectBytes", "262144"
                },
                {
                    "WafMaxRegexTimeoutMilliseconds", "100"
                },
                {
                    "WafMaxInspectionMilliseconds", "200"
                },
                {
                    "CsrfOriginCheck", "True"
                },
                {
                    "ElementSymmetricEncryptionKey", "SuperSecretEncryptionKeyGoesHere"
                },
                {
                    "MultifactorAuthenticationProvider", "Rsa"
                },
                {
                    "MfaSecretEncryptionKey", null
                },
                {
                    "MfaTotpIssuer", "Jube"
                },
                {
                    "MfaTotpEnrolmentCodeLifetimeHours", "72"
                },
                {
                    "EnableMultifactorAuthentication", "False"
                },
                {
                    "MultifactorAuthenticationEndpoint", "http://localhost:5001/api/mfa"
                },
                {
                    "MultifactorAuthenticationApplicationId", "MyApplicationGuidOrSomeSuch"
                },
                {
                    "MultifactorAuthenticationClientKey", "SomethingSecretForTheClientKeyHeader"
                },
                {
                    "PasswordAttempts", "3"
                },
                {
                    "EnablePasswordLockoutReset", "True"
                },
                {
                    "PasswordLockoutInterval", "n"
                },
                {
                    "PasswordLockoutIntervalValue", "30"
                },
                {
                    "LoginIpRateLimitAttempts", "1000"
                },
                {
                    "LoginIpRateLimitInterval", "s"
                },
                {
                    "LoginIpRateLimitIntervalValue", "60"
                },
                {
                    "EnableGlobalHttpRateLimit", "False"
                },
                {
                    "GlobalHttpRateLimitAttempts", "2000"
                },
                {
                    "GlobalHttpRateLimitInterval", "s"
                },
                {
                    "GlobalHttpRateLimitIntervalValue", "60"
                },
                {
                    "RateLimitBackplane", "True"
                },
                {
                    "CacheTtlDeleteLimit", "1000"
                },
                {
                    "TtlCounterEntryDeleteLimit", "200"
                },
                {
                    "TtlCounterAdministrationMaxConcurrency", "25"
                },
                {
                    "PasswordAsymmetricEncryption", "False"
                },
                {
                    "PasswordAsymmetricEncryptionPrivateKey", null
                },
                {
                    "PasswordAsymmetricEncryptionPublicKey", null
                },
                {
                    "SessionCookie", "True"
                },
                {
                    "AssumeLocalDateInPayloadExtraction", "True"
                },
                {
                    "ActivationRuleIdempotency", "False"
                },
                {
                    "LruJournalMaxAgeInterval", "h"
                },
                {
                    "LruJournalMaxAgeValue", "1"
                },
                {
                    "WaitLruJournalPrune", "10000"
                },
                {
                    "SMTPUseDefaultCredentials", "False"
                },
                {
                    "SMTPEnableSsl", "True"
                },
                {
                    "OutboundHttpRsaAmCertificateBypass", "False"
                },
                {
                    "OutboundHttpRsaAmCertificateThumbprint", null
                },
                {
                    "OAuthAuthentication", "False"
                },
                {
                    "OAuthAuthority", null
                },
                {
                    "OAuthClientId", null
                },
                {
                    "OAuthClientSecret", null
                },
                {
                    "OAuthForceRedirect", null
                },
                {
                    "OAuthForceGet", "False"
                },
                {
                    "OAuthSignInInterstitial", "False"
                },
                {
                    "OAuthPrompt", null
                },
                {
                    "SanctionSearchWindowSeconds", "60"
                },
                {
                    "SanctionSearchMaxPerUserPerWindow", "300"
                },
                {
                    "SanctionSearchMaxEntries", "1000"
                },
                {
                    "SanctionsLevenshteinMaxDistanceRatio", "0.3"
                },
                {
                    "SanctionsLevenshteinMaxCoverageRatio", "2.0"
                },
                {
                    "UseForwardedHeaders", "True"
                },
                {
                    "EnableOpenTelemetry", "False"
                },
                {
                    "OpenTelemetryBackendEndpoint", null
                },
                {
                    "EnableServiceChangeStream", "False"
                },
                {
                    "ServiceChangeStreamHeartbeatIntervalSeconds", "15"
                },
                {
                    "EtcdEndpoints", null
                },
                {
                    "PatroniEndpoints", null
                },
                {
                    "EtcdDiscoveryPrefix", "etcd"
                },
                {
                    "PatroniDiscoveryPrefix", "patroni"
                },
                {
                    "EtcdPatroniDiscoveryMaxNodes", "5"
                },
                {
                    "EtcdClientPort", "2379"
                },
                {
                    "EtcdClientUsername", null
                },
                {
                    "EtcdClientPassword", null
                },
                {
                    "PatroniApiPort", "8008"
                },
                {
                    "PatroniDcsNamespace", "/service/"
                },
                {
                    "EnableCaseSimilarity", "True"
                },
                {
                    "WaitCaseSimilarity", "60000"
                },
                {
                    "CaseSimilarityRefreshMinutes", "30"
                },
                {
                    "CaseSimilarityWindowDays", "90"
                },
                {
                    "CaseSimilarityMaximumRows", "500"
                },
                {
                    "CaseSimilarityMaximumCases", "500"
                },
                {
                    "CaseSimilarityHashingKey", null
                },
                {
                    "EnableCaseKeyJournalPeers", "True"
                },
                {
                    "WaitCaseKeyJournalPeers", "86400000"
                },
                {
                    "CaseKeyJournalPeerWindowDays", "90"
                },
                {
                    "CaseKeyJournalPeerMaximumRows", "200000"
                },
                {
                    "EnableCaseKeyJournalTagJobs", "True"
                },
                {
                    "WaitCaseKeyJournalTagJobs", "2000"
                },
                {
                    "EnableGraphArchiveKeyIndex", "True"
                },
                {
                    "WaitGraphArchiveKeyIndex", "3600000"
                },
                {
                    "EnableGraphBuild", "True"
                },
                {
                    "WaitGraphBuild", "60000"
                },
                {
                    "GraphBuildBatchSize", "5000"
                },
                {
                    "WaitGraphBuildQueue", "1000"
                },
                {
                    "GraphBuildQueueBatchSize", "500"
                },
                {
                    "GraphBuildMaximumBatchesPerCycle", "200"
                },
                {
                    "GraphBuildRequiresArchiveKeyIndex", "True"
                },
                {
                    "GraphRetentionDays", "365"
                },
                {
                    "GraphReferenceAmount", "1000"
                },
                {
                    "EnableGraphHubs", "True"
                },
                {
                    "WaitGraphHubs", "3600000"
                },
                {
                    "GraphHubPercentile", "0.999"
                },
                {
                    "GraphHubMinimumDegree", "50"
                },
                {
                    "EnableGraphCommunities", "True"
                },
                {
                    "WaitGraphCommunities", "60000"
                },
                {
                    "GraphCommunityResolution", "1.0"
                },
                {
                    "GraphAlgorithmsMaximumEdges", "20000000"
                },
                {
                    "EnableGraphDistance", "True"
                },
                {
                    "WaitGraphDistance", "60000"
                },
                {
                    "GraphDistanceCap", "4"
                },
                {
                    "EnableGraphPatterns", "True"
                },
                {
                    "WaitGraphPatterns", "60000"
                },
                {
                    "GraphPatternWindowDays", "30"
                },
                {
                    "GraphPatternMaximumEvents", "2000000"
                },
                {
                    "GraphPatternStructuringThreshold", "10000"
                },
                {
                    "CaseRiskNetworkHalfLifeDays", "90"
                },
                {
                    "EnableGraphRetention", "True"
                },
                {
                    "EnableGraphRecall", "False"
                },
                {
                    "GraphRecallLoaderWait", "900000"
                },
                {
                    "GraphRecallMaximumNodesPerTenant", "2000000"
                },
                {
                    "GraphRecallMaximumEdgesPerTenant", "4000000"
                },
                {
                    "GraphRecallHashKeys", "False"
                },
                {
                    "EnableSvirfd", "True"
                },
                {
                    "SvirfdApiKey", null
                },
                {
                    "SvirfdMode", "Auto"
                },
                {
                    "SvirfdBaseUrl", "https://svirfd.com"
                },
                {
                    "SvirfdDirectory", null
                },
                {
                    "SvirfdPollInterval", "3600000"
                },
                {
                    "SvirfdSite", "jube"
                },
                {
                    "EnableSvirfdRemoteEngineLookup", "True"
                },
                {
                    "SvirfdRemoteLookupTimeout", "2000"
                },
                {
                    "SvirfdRemoteCacheMinutes", "60"
                },
                {
                    "SvirfdRemoteCacheMaximumEntries", "100000"
                },
                {
                    "SvirfdWaitForReady", "False"
                },
                {
                    "SvirfdStartupWait", "60000"
                },
                {
                    "SvirfdCacheDirectory", "svirfd-cache"
                },
                {
                    "SvirfdLocalRetryPause", "30000"
                },
                {
                    "SvirfdStaleAfter", "10800000"
                },
                {
                    "WaitGraphRetention", "86400000"
                },
                {
                    "EnableCaseNarratives", "True"
                },
                {
                    "WaitCaseNarratives", "3600000"
                },
                {
                    "CaseNarrativeUsers", null
                },
                {
                    "CaseNarrativeMaximumCases", "25"
                },
                {
                    "EnableInfrastructureHealthMetricsPurge", "True"
                },
                {
                    "DockerMonitoringProxyUrl", null
                },
                {
                    "WaitInfrastructureHealthMetricsPurge", "60000"
                },
                {
                    "InfrastructureHealthMetricsPurgeIntervalType", "d"
                },
                {
                    "InfrastructureHealthMetricsPurgeIntervalValue", "7"
                },
                {
                    "InfrastructureHealthMetricsPurgeDeleteLimit", "1000"
                },
                {
                    "OperationalLogRetentionDays", "30"
                },
                {
                    "BackgroundQueueDepthWarnThreshold", "10000"
                },
                {
                    "CaseHistoryRetentionDays", "2190"
                },
                {
                    "SecurityEventRetentionDays", "2190"
                },
                {
                    "UserNotificationRetentionDays", "2190"
                },
                {
                    "ProcessRecordRetentionDays", "2190"
                },
                {
                    "AskJoobyRunRetentionDays", "365"
                },
                {
                    "AskJoobyConversationRetentionDays", "2190"
                },
                {
                    "ModelActivityHistoryRetentionDays", "2190"
                },
                {
                    "CaseKeyJournalJobRetentionDays", "90"
                },
                {
                    "WafAttackRetentionDays", "365"
                },
                {
                    "AskJoobyEvidentialRunRetentionDays", "2190"
                },
                {
                    "ActivationWatcherRetentionDays", "2190"
                },
                {
                    "RuleCounterHistoryRetentionDays", "2190"
                },
                {
                    "OpenTelemetryMetricCaptureSamplePercentage", "100"
                },
                {
                    "EnableAskJooby", "False"
                },
                {
                    "AskJoobyApiEndpoint", "https://inference.do-ai.run/v1"
                },
                {
                    "AskJoobyApiKey", null
                },
                {
                    "AskJoobyModel", "deepseek-v4.1-flash"
                },
                {
                    "AskJoobyEmbeddingModel", "bge-m3"
                },
                {
                    "AskJoobyEmbeddingApiEndpoint", "https://inference.do-ai.run/v1"
                },
                {
                    "AskJoobyEmbeddingApiKey", null
                },
                {
                    "AskJoobyRerankerModel", "bge-reranker-v2-m3"
                },
                {
                    "AskJoobyRerankerApiEndpoint", "https://inference.do-ai.run/v1"
                },
                {
                    "AskJoobyRerankerApiKey", null
                },
                {
                    "AskJoobyRagCandidateCount", "40"
                },
                {
                    "AskJoobyRagMaxCandidateCharacters", "3500"
                },
                {
                    "AskJoobyRagPromotionBudgetCharacters", "6000"
                },
                {
                    "AskJoobyRerankerMinScore", "-100"
                },
                {
                    "AskJoobyRelevanceFloor", null
                },
                {
                    "AskJoobyEnableReranking", "True"
                },
                {
                    "AskJoobyThinkingDisableExplicitly", "True"
                },
                {
                    "AskJoobyTemperature", null
                },
                {
                    "AskJoobyMaxFanOut", "8"
                },
                {
                    "AskJoobyMaxSpawnDepth", "4"
                },
                {
                    "AskJoobyMemoryDecayHalfLifeDays", "30"
                },
                {
                    "AskJoobyEnableValidation", "True"
                },
                {
                    "AskJoobyMaxToolResultCharacters", "6000"
                },
                {
                    "AskJoobyMaxSearchesPerTurn", "16"
                },
                {
                    "AskJoobyEnableSuggestions", "True"
                },
                {
                    "AskJoobyValidationModel", "deepseek-v4.1-flash"
                },
                {
                    "AskJoobyValidationApiEndpoint", null
                },
                {
                    "AskJoobyValidationApiKey", null
                },
                {
                    "AskJoobyEnableAiAnalysis", "True"
                },
                {
                    "AskJoobyAiAnalysisModel", "deepseek-v4.1-flash"
                },
                {
                    "AskJoobyAiAnalysisApiEndpoint", null
                },
                {
                    "AskJoobyAiAnalysisApiKey", null
                },
                {
                    "AskJoobyAiAnalysisTimeoutSeconds", "60"
                },
                {
                    "AskJoobyAiAnalysisEnableThinking", "False"
                },
                {
                    "AskJoobyAiAnalysisThinkingEffort", "0"
                },
                {
                    "AskJoobyAiAnalysisCodeBudgetCharacters", "16000"
                },
                {
                    "AskJoobyEnableThinking", "False"
                },
                {
                    "AskJoobyThinkingEffort", "1"
                },
                {
                    "AskJoobyValidationEnableThinking", "False"
                },
                {
                    "AskJoobyValidationThinkingEffort", "0"
                },
                {
                    "AskJoobyValidationTemperature", "0.0"
                },
                {
                    "AskJoobyRagTopK", "3"
                },
                {
                    "AskJoobyRagMinScore", "0.013"
                },
                {
                    "AskJoobyValidationRagMinScore", "0.02"
                },
                {
                    "AskJoobyEmbedAllMessages", "True"
                },
                {
                    "AskJoobyReadOnly", "False"
                },
                {
                    "AskJoobyRequireWriteApproval", "True"
                },
                {
                    "AskJoobyRateWindowSeconds", "60"
                },
                {
                    "AskJoobyMaxMessagesPerUserPerWindow", "20"
                },
                {
                    "AskJoobyMaxMessagesPerTenantPerWindow", "120"
                },
                {
                    "AskJoobyMaxConcurrentTurnsPerUser", "3"
                },
                {
                    "AskJoobyMaxConcurrentTurnsPerTenant", "20"
                },
                {
                    "AskJoobyChatInputPromptInjectionMainThreshold", "0.97"
                },
                {
                    "AskJoobyEnableChatInputTopicBoundary", "True"
                },
                {
                    "AskJoobyUtilityEnableThinking", "False"
                },
                {
                    "AskJoobyUtilityThinkingEffort", "0"
                },
                {
                    "AskJoobyMaxConcurrentToolCalls", "4"
                },
                {
                    "AskJoobyAgentIdleTimeoutSeconds", "360"
                },
                {
                    "AskJoobyMaxIterationsPerRequest", "40"
                },
                {
                    "AskJoobyMaxIterationsPerChildRequest", "25"
                },
                {
                    "AskJoobyRootWallClockSeconds", "600"
                },
                {
                    "AskJoobyRootIdleSeconds", "180"
                },
                {
                    "AskJoobyMaxModelCallsPerTurn", "150"
                },
                {
                    "AskJoobyMaxToolCallsPerTurn", "120"
                },
                {
                    "AskJoobyMaxAgentsPerTurn", "24"
                },
                {
                    "AskJoobyWrapUpSeconds", "45"
                },
                {
                    "AskJoobyStopPollSeconds", "2"
                },
                {
                    "AskJoobyMaxHandBacksPerTurn", "6"
                },
                {
                    "AskJoobyTurnSoftLimitPercent", "70"
                },
                {
                    "AskJoobyLoopRepeatThreshold", "3"
                },
                {
                    "AskJoobySteerBeforeFirstSpawn", "True"
                },
                {
                    "AskJoobyPlanMode", "1"
                },
                {
                    "AskJoobyMaxReplansPerTurn", "2"
                },
                {
                    "AskJoobyPlanMaxSteps", "8"
                },
                {
                    "AskJoobyAnchorMode", "2"
                },
                {
                    "AskJoobyMaxSpawnsPerAgent", "6"
                },
                {
                    "AskJoobyDuplicateSpawnOverlap", "0.8"
                },
                {
                    "AskJoobyAnchorEveryModelCalls", "4"
                },
                {
                    "AskJoobyAnchorMaxAskCharacters", "600"
                },
                {
                    "AskJoobyChildAskCharacters", "800"
                },
                {
                    "AskJoobyStickyRouting", "True"
                },
                {
                    "AskJoobyStickyMaxMessageCharacters", "60"
                },
                {
                    "AskJoobyStickyEmbeddingFloor", "0.6"
                },
                {
                    "AskJoobyCompactionKeepVerbatimMessages", "6"
                },
                {
                    "AskJoobyStructuredSummary", "True"
                },
                {
                    "AskJoobyCompactionTimeoutSeconds", "60"
                },
                {
                    "AskJoobyDriftMode", "1"
                },
                {
                    "AskJoobyDriftOffPlanSpawns", "1"
                },
                {
                    "AskJoobyDriftStallModelCalls", "8"
                },
                {
                    "AskJoobyDriftNoEvidenceCalls", "6"
                },
                {
                    "AskJoobyDriftSteerWindowCalls", "4"
                },
                {
                    "AskJoobyResumeEnabled", "True"
                },
                {
                    "AskJoobyResumeDigestCharacters", "2400"
                },
                {
                    "AskJoobyHealthEnabled", "True"
                },
                {
                    "AskJoobyHealthWatchPercent", "60"
                },
                {
                    "AskJoobyHealthOffTrackPercent", "90"
                },
                {
                    "AskJoobyEffortHeavyRagSearches", "4"
                },
                {
                    "AskJoobyEffortHeavyToolCalls", "10"
                },
                {
                    "AskJoobyEffortHeavyDelegations", "4"
                },
                {
                    "AskJoobyEffortHeavyWastedCalls", "4"
                },
                {
                    "AskJoobyEffortHeavyCallsAfterEvidence", "6"
                },
                {
                    "AskJoobyEffortHeavyTokensPerEvidence", "40000"
                },
                {
                    "AskJoobyEffortHeavySpawnsOverPlan", "2"
                },
                {
                    "AskJoobyEffortExtremeMultiplier", "2.0"
                },
                {
                    "AskJoobyEvidenceSufficientItems", "8"
                },
                {
                    "AskJoobyOnTaskCheck", "True"
                },
                {
                    "AskJoobyValidationWallClockSeconds", "90"
                },
                {
                    "AskJoobyReviseMaxIterations", "8"
                },
                {
                    "AskJoobyMaxRevisionsPerTurn", "1"
                },
                {
                    "AskJoobyPlanningCallThinking", "False"
                },
                {
                    "AskJoobyTurnTokenBudget", "10000000"
                },
                {
                    "AskJoobyAgentTokenBudget", "2000000"
                },
                {
                    "AskJoobyCachedTokenBudgetWeight", "0.1"
                },
                {
                    "AskJoobyMaxOutputTokens", "12288"
                },
                {
                    "AskJoobyRecordPromptPrefixHash", "False"
                },
                {
                    "AskJoobyShowPromptCacheShare", "True"
                },
                {
                    "EnableAskJoobyCostBanner", "True"
                },
                {
                    "AskJoobyNarrativeLengthSlippage", "0.2"
                },
                {
                    "RServerUrl", "http://localhost:8080"
                },
                {
                    "RServerHttpTimeout", "330000"
                },
                {
                    "RServerMaxConnections", "10"
                },
                {
                    "RServerValidateSsl", "True"
                },
                {
                    "EnableAskJoobyR", "True"
                },
                {
                    "EnableWebSearch", "False"
                },
                {
                    "AskJoobyWebSearchProvider", "1"
                },
                {
                    "AskJoobyWebSearchApiKey", null
                },
                {
                    "AskJoobyWebSearchApiEndpoint", "https://api.tavily.com/search"
                },
                {
                    "AskJoobyWebSearchMaxResults", "5"
                },
                {
                    "AskJoobyWebSearchDepth", "2"
                },
                {
                    "AskJoobyWebSearchAnswerMode", "2"
                },
                {
                    "AskJoobyWebSearchRawContentMode", "2"
                },
                {
                    "EnableOpenCorporates", "False"
                },
                {
                    "AskJoobyOpenCorporatesApiKey", null
                },
                {
                    "AskJoobyOpenCorporatesApiEndpoint", "https://api.opencorporates.com/v0.4"
                },
                {
                    "AskJoobyOpenCorporatesMaxResults", "5"
                },
                {
                    "EnableProcess", "False"
                },
                {
                    "ProcessEngineUrl", "http://localhost:8090/engine-rest"
                },
                {
                    "ProcessEngineUser", "jubesvc"
                },
                {
                    "ProcessEnginePassword", null
                },
                {
                    "ProcessEngineTimeoutSeconds", "30"
                },
                {
                    "ProcessWorkerEnabled", "True"
                },
                {
                    "ProcessLibraryInstall", "True"
                },
                {
                    "ProcessTaskIdleReleaseMinutes", "0"
                },
                {
                    "ProcessTaskEmail", "False"
                },
                {
                    "ProcessTaskEmailBaseUrl", null
                },
                {
                    "ProcessTaskEmailLanguage", "en"
                },
                {
                    "ProcessWorkerBatchSize", "10"
                },
                {
                    "ProcessWorkerLockSeconds", "120"
                },
                {
                    "ProcessWorkerMaxConcurrency", "8"
                },
                {
                    "ProcessWorkerMaxConcurrencyPerTenant", "4"
                },
                {
                    "ProcessManualMaxStartsPerMinute", "60"
                },
                {
                    "ProcessManualMaxConcurrentInstances", "200"
                },
                {
                    "ProcessActivationRuleMaxStartsPerMinute", "600"
                },
                {
                    "ProcessActivationRuleMaxConcurrentInstances", "1000"
                },
                {
                    "JUBE_HOOK_ALLOWED_HOSTS", ""
                },
                {
                    "JUBE_HOOK_ALLOWED_CIDRS", ""
                }
            };

            var secretsPath = Environment.GetEnvironmentVariable("SecretsPath") ?? string.Empty;

            if (string.IsNullOrEmpty(secretsPath))
            {
                secretsPath = appSettings["SecretsPath"] ?? string.Empty;

                Console.WriteLine(string.IsNullOrEmpty(secretsPath)
                    ? "Environment Variable SecretsPath not available.  Will resolve to working directory."
                    : $"Environment Variable SecretsPath not available.  Set to default prefix of {secretsPath}.");
            }

            foreach (var environmentVariable in from DictionaryEntry environmentVariable in
                         Environment.GetEnvironmentVariables()
                                                let name = Convert.ToString(environmentVariable.Key) ?? string.Empty
                                                let target = LegacyRespSettingAliases.CurrentName(name) ?? name
                                                where appSettings.ContainsKey(target)
                                                where Convert.ToString(environmentVariable.Value) != appSettings[target]
                                                select environmentVariable)
            {
                var variableName = Convert.ToString(environmentVariable.Key) ?? string.Empty;
                var settingName = LegacyRespSettingAliases.CurrentName(variableName) ?? variableName;
                var replaced = Convert.ToString(environmentVariable.Value);

                if (string.IsNullOrEmpty(replaced))
                {
                    continue;
                }

                if (settingName != variableName)
                {
                    if (!string.IsNullOrEmpty(Environment.GetEnvironmentVariable(settingName)))
                    {
                        legacySettingMessages.Add(
                            $"Environment Variable {variableName} is ignored because its replacement {settingName} is also set; remove {variableName}.");

                        continue;
                    }

                    legacySettingMessages.Add(
                        $"Environment Variable {variableName} is the former name of {settingName}; its value is used for {settingName} in this release, but the old name will stop working. Rename it to {settingName}.");
                }

                foreach (var token in Tokenisation.Tokenisation.ReturnTokens(replaced))
                {
                    var path = Path.Combine(secretsPath, token);

                    if (!File.Exists(path))
                    {
                        Console.WriteLine(
                            $@"For environment variable {environmentVariable.Key} could not find {path} in container.");

                        continue;
                    }

                    string secret;

                    try
                    {
                        secret = File.ReadAllText(path).Trim();
                    }
                    catch (IOException ex)
                    {
                        Console.WriteLine(
                            $@"For environment variable {environmentVariable.Key} could not read {path}: {ex.Message}");

                        continue;
                    }

                    if (string.IsNullOrEmpty(secret))
                    {
                        Console.WriteLine(
                            $@"For environment variable {environmentVariable.Key} path {path} in container but it is empty.");

                        continue;
                    }

                    replaced = replaced.Replace($"[@{token}@]", secret);
                }

                appSettings[settingName] = replaced;
                explicitKeys.Add(settingName);
            }

            InstantiateLog4Net();

            foreach (var message in legacySettingMessages)
            {
                Log?.Warn(message);
            }

            ValidateConnectionString();
            ValidateJwtKey();
            ValidatePasswordHashingKey();
            ValidatePasswordAsymmetricEncryptionKeys();
            ValidateWireMode();
            ValidateWireCompression();
            ValidateWireHttpCompression();
            ValidateWireEncryptionKeys();
        }

        public ILog Log { get; set; }

        public IReadOnlyList<string> LegacySettingMessages => legacySettingMessages;

        private void InstantiateLog4Net()
        {
            Console.WriteLine(@"Console logging for instantiation of logging library:");
            Console.WriteLine();

            Console.WriteLine(
                $@"Log4NetConfigFileLocationName:{Environment.GetEnvironmentVariable("Log4NetConfigFileLocationName")}");
            Console.WriteLine($@"Log4NetLogPath:{Environment.GetEnvironmentVariable("Log4NetLogPath")}");
            Console.WriteLine(
                $@"Log4NetLogMaximumFileSize:{Environment.GetEnvironmentVariable("Log4NetLogMaximumFileSize")}");
            Console.WriteLine(
                $@"Log4NetLogMaxSizeRollBackups:{Environment.GetEnvironmentVariable("Log4NetLogMaxSizeRollBackups")}");
            Console.WriteLine($@"Log4NetLogLevel:{Environment.GetEnvironmentVariable("Log4NetLogLevel")}");

            try
            {
                appSettings.TryGetValue("Log4NetConfigFileLocationName", out var path);

                if (path != null)
                {
                    Console.WriteLine(
                        $@"Checking log4net XML serialisation file path {path} exists.");

                    var fileInfo = new FileInfo(path);

                    if (fileInfo.Exists)
                    {
                        try
                        {
                            Console.WriteLine(
                                $@"Configuring log4net XML serialisation from file path {path}.");

                            XmlConfigurator.Configure(fileInfo);

                            Console.WriteLine(
                                $@"Configured log4net XML serialisation from file path {path}.");
                        }
                        catch (Exception ex)
                        {
                            Console.WriteLine(
                                $@"A log4net configuration file path: {path} was provided but it failed to parse with error {ex}. Falling back to default logger configuration.");

                            ConfigureLoggerFromEnvironmentVariables();
                        }
                    }
                    else
                    {
                        Console.WriteLine(
                            $@"A log4net configuration file path: {path} was provided but no file exists. Falling back to default logger configuration.");

                        ConfigureLoggerFromEnvironmentVariables();
                    }
                }
                else
                {
                    ConfigureLoggerFromEnvironmentVariables();
                }

                AttachApplicationLogCaptureAppender();

                Log = LogManager.GetLogger(typeof(ILog));
            }
            catch (Exception ex)
            {
                Console.WriteLine();

                Console.WriteLine(
                    $@"Failed to instantiate the logger with error {ex}.  No logging exists for the instance.");
            }

            Console.WriteLine(@"Logging instantiated.  Swapping to log4net instantiation for further logs.");
            Console.WriteLine();
        }

        private static void AttachApplicationLogCaptureAppender()
        {
            var applicationLogCaptureAppender = new ApplicationLogCaptureAppender
            {
                Threshold = Level.Warn
            };
            applicationLogCaptureAppender.ActivateOptions();

            ((Hierarchy)LogManager.GetRepository()).Root.AddAppender(applicationLogCaptureAppender);
        }

        private void ConfigureLoggerFromEnvironmentVariables()
        {
            var patternLayout = PatternLayout();
            var log4NetLevel = Log4NetLogLevel();
            ConfigureConsole(patternLayout, log4NetLevel);
            ConfigureRollingFileAppender(patternLayout, log4NetLevel);
            ((Hierarchy)LogManager.GetRepository()).Root.Level = Log4NetLogLevel();
        }

        private void ConfigureRollingFileAppender(PatternLayout patternLayout, Level log4NetLevel)
        {
            var log4NetLogFile = Log4NetLogFile();

            if (log4NetLogFile != null)
            {
                Console.WriteLine(@"Configuring software instantiation of log4net RollingFileAppender:");

                var rollingFileAppender = new RollingFileAppender
                {
                    File = log4NetLogFile,
                    Encoding = Encoding.UTF8,
                    Layout = patternLayout,
                    MaximumFileSize = Log4NetMaximumFileSize(),
                    MaxSizeRollBackups = Log4NetMaxSizeRollBackupsInt(),
                    StaticLogFileName = true,
                    RollingStyle = RollingFileAppender.RollingMode.Size,
                    AppendToFile = true,
                    Threshold = log4NetLevel
                };

                rollingFileAppender.ActivateOptions();

                BasicConfigurator.Configure(rollingFileAppender);

                Console.WriteLine(@"Configured software instantiation of log4net RollingFileAppender.");
            }
            else
            {
                Console.WriteLine(@"Log4NetLogPath not specified for RollingFileAppender.");
            }
        }

        private static void ConfigureConsole(PatternLayout patternLayout, Level log4NetLevel)
        {
            var consoleAppender = new ConsoleAppender
            {
                Layout = patternLayout,
                Threshold = log4NetLevel
            };
            consoleAppender.ActivateOptions();
            BasicConfigurator.Configure(consoleAppender);
        }

        private Level Log4NetLogLevel()
        {
            appSettings.TryGetValue("Log4NetLogLevel", out var log4NetLogLevel);

            return log4NetLogLevel switch
            {
                "ERROR" => Level.Error,
                "WARN" => Level.Warn,
                "INFO" => Level.Info,
                "DEBUG" => Level.Debug,
                _ => Level.Error
            };
        }

        private PatternLayout PatternLayout()
        {
            appSettings.TryGetValue("Log4NetPatternLayout", out var log4NetPatternLayout);

            var layout = new PatternLayout(log4NetPatternLayout ??
                                           "%date:%-5level:[%thread]:[%logger::%method]:%line:%message%newline");
            layout.ActivateOptions();

            return layout;
        }

        private string Log4NetMaximumFileSize()
        {
            appSettings.TryGetValue("Log4NetMaximumFileSize", out var log4NetMaximumFileSize);
            log4NetMaximumFileSize ??= "100MB";

            return log4NetMaximumFileSize;
        }

        private int Log4NetMaxSizeRollBackupsInt()
        {
            appSettings.TryGetValue("Log4NetMaxSizeRollBackups", out var log4NetMaxSizeRollBackups);

            if (!int.TryParse(log4NetMaxSizeRollBackups, out var log4NetMaxSizeRollBackupsInt))
            {
                log4NetMaxSizeRollBackupsInt = 100;
            }

            return log4NetMaxSizeRollBackupsInt;
        }

        private string Log4NetLogFile()
        {
            appSettings.TryGetValue("Log4NetLogPath", out var log4NetLogPath);

            return log4NetLogPath == null ? null : Path.Combine(log4NetLogPath, $"{Dns.GetHostName()}.log");
        }

        private void ValidateConnectionString()
        {
            if (string.IsNullOrEmpty(appSettings["ConnectionString"]))
            {
                throw new Exception("Missing ConnectionString in Environment Variables.");
            }
        }

        private void ValidatePasswordHashingKey()
        {
            if (string.IsNullOrEmpty(appSettings["PasswordHashingKey"]))
            {
                throw new Exception("Missing PasswordHashingKey in Environment Variables.");
            }
        }

        private void ValidateJwtKey()
        {
            if (string.IsNullOrEmpty(appSettings["JWTKey"]))
            {
                throw new Exception("Missing JWTKey in Environment Variables.");
            }
        }

        private void ValidateWireEncryptionKeys()
        {
            if (!appSettings["WireEnvelopeEncryption"].Equals("True", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            if (string.IsNullOrEmpty(appSettings["WireEnvelopeEncryptionPrivateKey"]) ||
                string.IsNullOrEmpty(appSettings["WireEnvelopeEncryptionPublicKey"]))
            {
                throw new Exception(
                    "WireEnvelopeEncryption is True but WireEnvelopeEncryptionPrivateKey and/or WireEnvelopeEncryptionPublicKey are not " +
                    "set in Environment Variables. Generate a fresh RSA keypair of at least 2048 bits for this " +
                    "environment and set both - do not reuse a keypair from documentation or another environment, " +
                    "and do not reuse the PasswordAsymmetricEncryption keypair.");
            }
        }

        private void ValidateWireHttpCompression()
        {
            var kind = appSettings["WireHttpCompression"];
            var level = appSettings["WireHttpCompressionLevel"];

            if (!new[] { "None", "Gzip", "Brotli" }.Contains(kind, StringComparer.OrdinalIgnoreCase))
            {
                throw new Exception(
                    $"WireHttpCompression is '{kind}' in Environment Variables but must be one of None, Gzip or Brotli.");
            }

            if (!new[] { "Fastest", "Optimal", "SmallestSize" }.Contains(level, StringComparer.OrdinalIgnoreCase))
            {
                throw new Exception(
                    $"WireHttpCompressionLevel is '{level}' in Environment Variables but must be one of Fastest, Optimal or SmallestSize.");
            }
        }

        private void ValidateWireCompression()
        {
            var compression = appSettings["WireMessagePackCompression"];

            if (!new[] { "None", "Lz4" }.Contains(compression, StringComparer.OrdinalIgnoreCase))
            {
                throw new Exception(
                    $"WireMessagePackCompression is '{compression}' in Environment Variables but must be one of None or Lz4.");
            }
        }

        private void ValidateWireMode()
        {
            var mode = appSettings["WireSerialisationMode"];

            if (!new[] { "Json", "Mixed", "MessagePack" }.Contains(mode, StringComparer.OrdinalIgnoreCase))
            {
                throw new Exception(
                    $"WireSerialisationMode is '{mode}' in Environment Variables but must be one of Json, Mixed or MessagePack.");
            }
        }

        private void ValidatePasswordAsymmetricEncryptionKeys()
        {
            if (!appSettings["PasswordAsymmetricEncryption"].Equals("True", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            if (string.IsNullOrEmpty(appSettings["PasswordAsymmetricEncryptionPrivateKey"]) ||
                string.IsNullOrEmpty(appSettings["PasswordAsymmetricEncryptionPublicKey"]))
            {
                throw new Exception(
                    "PasswordAsymmetricEncryption is True but PasswordAsymmetricEncryptionPrivateKey and/or " +
                    "PasswordAsymmetricEncryptionPublicKey are not set in Environment Variables. Generate a " +
                    "fresh RSA keypair for this environment and set both - do not reuse a keypair from " +
                    "documentation or another environment.");
            }
        }

        public string TryGetExplicit(string key)
        {
            return explicitKeys.Contains(key) && appSettings.TryGetValue(key, out var value) ? value : null;
        }

        public string AppSettings(string[] keys)
        {
            return keys.Select(AppSettings).FirstOrDefault(value => value != null);
        }

        public string AppSettings(string key)
        {
            string value = null;

            if (appSettings.TryGetValue(LegacyRespSettingAliases.CurrentName(key) ?? key, out var setting))
            {
                value = setting;
            }

            return value;
        }
    }
}