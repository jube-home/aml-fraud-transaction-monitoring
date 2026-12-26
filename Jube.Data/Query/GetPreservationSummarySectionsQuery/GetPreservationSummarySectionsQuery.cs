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

using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Jube.Data.Context;
using LinqToDB;
using LinqToDB.Data;

namespace Jube.Data.Query.GetPreservationSummarySectionsQuery
{
    public class GetPreservationSummarySectionsQuery(DbContext dbContext, int tenantRegistryId)
    {
        public const string Statement = """
                                        WITH
                                        lm AS (
                                          SELECT t."Id", t."Guid", pg_column_size(t.*)::bigint AS "Bytes"
                                          FROM "EntityAnalysisModel" t
                                          WHERE t."TenantRegistryId" = @TenantRegistryId AND COALESCE(t."Deleted", 0) = 0
                                        ),
                                        xpath AS (
                                          SELECT t."Id", pg_column_size(t.*)::bigint AS "Bytes"
                                          FROM "EntityAnalysisModelRequestXpath" t
                                              JOIN lm ON lm."Id" = t."EntityAnalysisModelId"
                                          WHERE COALESCE(t."Deleted", 0) = 0
                                        ),
                                        inlinefunction AS (
                                          SELECT t."Id", pg_column_size(t.*)::bigint AS "Bytes"
                                          FROM "EntityAnalysisModelInlineFunction" t
                                              JOIN lm ON lm."Id" = t."EntityAnalysisModelId"
                                          WHERE COALESCE(t."Deleted", 0) = 0
                                        ),
                                        inlinescript AS (
                                          SELECT t."Id", pg_column_size(t.*)::bigint AS "Bytes"
                                          FROM "EntityAnalysisModelInlineScript" t
                                              JOIN lm ON lm."Id" = t."EntityAnalysisModelId"
                                          WHERE COALESCE(t."Deleted", 0) = 0
                                        ),
                                        gatewayrule AS (
                                          SELECT t."Id", pg_column_size(t.*)::bigint AS "Bytes"
                                          FROM "EntityAnalysisModelGatewayRule" t
                                              JOIN lm ON lm."Id" = t."EntityAnalysisModelId"
                                          WHERE COALESCE(t."Deleted", 0) = 0
                                        ),
                                        sanction AS (
                                          SELECT t."Id", pg_column_size(t.*)::bigint AS "Bytes"
                                          FROM "EntityAnalysisModelSanction" t
                                              JOIN lm ON lm."Id" = t."EntityAnalysisModelId"
                                          WHERE COALESCE(t."Deleted", 0) = 0
                                        ),
                                        tag AS (
                                          SELECT t."Id", pg_column_size(t.*)::bigint AS "Bytes"
                                          FROM "EntityAnalysisModelTag" t
                                              JOIN lm ON lm."Id" = t."EntityAnalysisModelId"
                                          WHERE COALESCE(t."Deleted", 0) = 0
                                        ),
                                        releasehook AS (
                                          SELECT t."Id", pg_column_size(t.*)::bigint AS "Bytes"
                                          FROM "EntityAnalysisModelReleaseHook" t
                                              JOIN lm ON lm."Id" = t."EntityAnalysisModelId"
                                          WHERE COALESCE(t."Deleted", 0) = 0
                                        ),
                                        elevationrange AS (
                                          SELECT t."Id", pg_column_size(t.*)::bigint AS "Bytes"
                                          FROM "EntityAnalysisModelResponseElevationRange" t
                                              JOIN lm ON lm."Id" = t."EntityAnalysisModelId"
                                          WHERE COALESCE(t."Deleted", 0) = 0
                                        ),
                                        ttlcounter AS (
                                          SELECT t."Id", pg_column_size(t.*)::bigint AS "Bytes"
                                          FROM "EntityAnalysisModelTtlCounter" t
                                              JOIN lm ON lm."Id" = t."EntityAnalysisModelId"
                                          WHERE COALESCE(t."Deleted", 0) = 0
                                        ),
                                        abstractionrule AS (
                                          SELECT t."Id", pg_column_size(t.*)::bigint AS "Bytes"
                                          FROM "EntityAnalysisModelAbstractionRule" t
                                              JOIN lm ON lm."Id" = t."EntityAnalysisModelId"
                                          WHERE COALESCE(t."Deleted", 0) = 0
                                        ),
                                        abstractioncalculation AS (
                                          SELECT t."Id", pg_column_size(t.*)::bigint AS "Bytes"
                                          FROM "EntityAnalysisModelAbstractionCalculation" t
                                              JOIN lm ON lm."Id" = t."EntityAnalysisModelId"
                                          WHERE COALESCE(t."Deleted", 0) = 0
                                        ),
                                        httpadaptation AS (
                                          SELECT t."Id", pg_column_size(t.*)::bigint AS "Bytes"
                                          FROM "EntityAnalysisModelHttpAdaptation" t
                                              JOIN lm ON lm."Id" = t."EntityAnalysisModelId"
                                          WHERE COALESCE(t."Deleted", 0) = 0
                                        ),
                                        graphrecall AS (
                                          SELECT t."Id", pg_column_size(t.*)::bigint AS "Bytes"
                                          FROM "EntityAnalysisModelGraphRecall" t
                                              JOIN lm ON lm."Id" = t."EntityAnalysisModelId"
                                          WHERE COALESCE(t."Deleted", 0) = 0
                                        ),
                                        svirfd AS (
                                          SELECT t."Id", pg_column_size(t.*)::bigint AS "Bytes"
                                          FROM "EntityAnalysisModelSvirfd" t
                                              JOIN lm ON lm."Id" = t."EntityAnalysisModelId"
                                          WHERE COALESCE(t."Deleted", 0) = 0
                                        ),
                                        activationrule AS (
                                          SELECT t."Id", pg_column_size(t.*)::bigint AS "Bytes"
                                          FROM "EntityAnalysisModelActivationRule" t
                                              JOIN lm ON lm."Id" = t."EntityAnalysisModelId"
                                          WHERE COALESCE(t."Deleted", 0) = 0
                                        ),
                                        workflow AS (
                                          SELECT t."Id", pg_column_size(t.*)::bigint AS "Bytes"
                                          FROM "CaseWorkflow" t
                                              JOIN lm ON lm."Id" = t."EntityAnalysisModelId"
                                          WHERE COALESCE(t."Deleted", 0) = 0
                                        ),
                                        workflowxpath AS (
                                          SELECT t."Id", pg_column_size(t.*)::bigint AS "Bytes"
                                          FROM "CaseWorkflowXPath" t
                                              JOIN workflow p ON p."Id" = t."CaseWorkflowId"
                                          WHERE COALESCE(t."Deleted", 0) = 0
                                        ),
                                        workflowstatus AS (
                                          SELECT t."Id", pg_column_size(t.*)::bigint AS "Bytes"
                                          FROM "CaseWorkflowStatus" t
                                              JOIN workflow p ON p."Id" = t."CaseWorkflowId"
                                          WHERE COALESCE(t."Deleted", 0) = 0
                                        ),
                                        workflowform AS (
                                          SELECT t."Id", pg_column_size(t.*)::bigint AS "Bytes"
                                          FROM "CaseWorkflowForm" t
                                              JOIN workflow p ON p."Id" = t."CaseWorkflowId"
                                          WHERE COALESCE(t."Deleted", 0) = 0
                                        ),
                                        workflowaction AS (
                                          SELECT t."Id", pg_column_size(t.*)::bigint AS "Bytes"
                                          FROM "CaseWorkflowAction" t
                                              JOIN workflow p ON p."Id" = t."CaseWorkflowId"
                                          WHERE COALESCE(t."Deleted", 0) = 0
                                        ),
                                        workflowdisplay AS (
                                          SELECT t."Id", pg_column_size(t.*)::bigint AS "Bytes"
                                          FROM "CaseWorkflowDisplay" t
                                              JOIN workflow p ON p."Id" = t."CaseWorkflowId"
                                          WHERE COALESCE(t."Deleted", 0) = 0
                                        ),
                                        workflowmacro AS (
                                          SELECT t."Id", pg_column_size(t.*)::bigint AS "Bytes"
                                          FROM "CaseWorkflowMacro" t
                                              JOIN workflow p ON p."Id" = t."CaseWorkflowId"
                                          WHERE COALESCE(t."Deleted", 0) = 0
                                        ),
                                        workflowfilter AS (
                                          SELECT t."Id", pg_column_size(t.*)::bigint AS "Bytes"
                                          FROM "CaseWorkflowFilter" t
                                              JOIN workflow p ON p."Id" = t."CaseWorkflowId"
                                          WHERE COALESCE(t."Deleted", 0) = 0
                                        ),
                                        listing AS (
                                          SELECT t."Id", pg_column_size(t.*)::bigint AS "Bytes"
                                          FROM "EntityAnalysisModelList" t
                                              JOIN lm ON lm."Guid" = t."EntityAnalysisModelGuid"
                                          WHERE COALESCE(t."Deleted", 0) = 0
                                        ),
                                        listvalue AS (
                                          SELECT t."Id", pg_column_size(t.*)::bigint AS "Bytes"
                                          FROM "EntityAnalysisModelListValue" t
                                              JOIN listing p ON p."Id" = t."EntityAnalysisModelListId"
                                          WHERE COALESCE(t."Deleted", 0) = 0
                                            AND (t."DeleteExpiryDate" IS NULL OR t."DeleteExpiryDate" > (NOW() AT TIME ZONE 'UTC'))
                                        ),
                                        dictionary AS (
                                          SELECT t."Id", pg_column_size(t.*)::bigint AS "Bytes"
                                          FROM "EntityAnalysisModelDictionary" t
                                              JOIN lm ON lm."Guid" = t."EntityAnalysisModelGuid"
                                          WHERE COALESCE(t."Deleted", 0) = 0
                                        ),
                                        dictionarykvp AS (
                                          SELECT t."Id", pg_column_size(t.*)::bigint AS "Bytes"
                                          FROM "EntityAnalysisModelDictionaryKvp" t
                                              JOIN dictionary p ON p."Id" = t."EntityAnalysisModelDictionaryId"
                                          WHERE COALESCE(t."Deleted", 0) = 0
                                            AND (t."DeleteExpiryDate" IS NULL OR t."DeleteExpiryDate" > (NOW() AT TIME ZONE 'UTC'))
                                        ),
                                        visualisation AS (
                                          SELECT t."Id", pg_column_size(t.*)::bigint AS "Bytes"
                                          FROM "VisualisationRegistry" t
                                          WHERE t."TenantRegistryId" = @TenantRegistryId AND COALESCE(t."Deleted", 0) = 0
                                        ),
                                        visualisationdatasource AS (
                                          SELECT t."Id", pg_column_size(t.*)::bigint AS "Bytes"
                                          FROM "VisualisationRegistryDatasource" t
                                              JOIN visualisation p ON p."Id" = t."VisualisationRegistryId"
                                          WHERE COALESCE(t."Deleted", 0) = 0
                                        ),
                                        visualisationparameter AS (
                                          SELECT t."Id", pg_column_size(t.*)::bigint AS "Bytes"
                                          FROM "VisualisationRegistryParameter" t
                                              JOIN visualisation p ON p."Id" = t."VisualisationRegistryId"
                                          WHERE COALESCE(t."Deleted", 0) = 0
                                        ),
                                        roleregistry AS (
                                          SELECT t."Id", pg_column_size(t.*)::bigint AS "Bytes"
                                          FROM "RoleRegistry" t
                                          WHERE t."TenantRegistryId" = @TenantRegistryId AND COALESCE(t."Deleted", 0) = 0
                                        ),
                                        rolepermission AS (
                                          SELECT t."Id", pg_column_size(t.*)::bigint AS "Bytes"
                                          FROM "RoleRegistryPermission" t
                                              JOIN roleregistry p ON p."Id" = t."RoleRegistryId"
                                          WHERE COALESCE(t."Deleted", 0) = 0
                                        ),
                                        graphregistry AS (
                                          SELECT t."Id", pg_column_size(t.*)::bigint AS "Bytes"
                                          FROM "GraphRegistry" t
                                          WHERE t."TenantRegistryId" = @TenantRegistryId AND COALESCE(t."Deleted", 0) = 0
                                        ),
                                        graphedge AS (
                                          SELECT t."Id", pg_column_size(t.*)::bigint AS "Bytes"
                                          FROM "GraphRegistryEdge" t
                                              JOIN graphregistry p ON p."Id" = t."GraphRegistryId"
                                          WHERE COALESCE(t."Deleted", 0) = 0
                                        ),
                                        instance AS (
                                          SELECT t."Id", pg_column_size(t.*)::bigint AS "Bytes"
                                          FROM "ExhaustiveSearchInstance" t
                                              JOIN lm ON lm."Id" = t."EntityAnalysisModelId"
                                          WHERE COALESCE(t."Deleted", 0) = 0
                                        ),
                                        categoricalfield AS (
                                          SELECT t."Id", pg_column_size(t.*)::bigint AS "Bytes"
                                          FROM "ExhaustiveSearchInstanceCategoricalField" t
                                              JOIN instance p ON p."Id" = t."ExhaustiveSearchInstanceId"
                                          WHERE COALESCE(t."Deleted", 0) = 0
                                        ),
                                        trialinstance AS (
                                          SELECT t."Id", pg_column_size(t.*)::bigint AS "Bytes"
                                          FROM "ExhaustiveSearchInstanceTrialInstance" t
                                              JOIN instance p ON p."Id" = t."ExhaustiveSearchInstanceId"
                                          WHERE TRUE
                                        ),
                                        instancevariable AS (
                                          SELECT t."Id", pg_column_size(t.*)::bigint AS "Bytes"
                                          FROM "ExhaustiveSearchInstanceVariable" t
                                              JOIN instance p ON p."Id" = t."ExhaustiveSearchInstanceId"
                                          WHERE TRUE
                                        ),
                                        trialinstancevariable AS (
                                          SELECT t."Id", pg_column_size(t.*)::bigint AS "Bytes"
                                          FROM "ExhaustiveSearchInstanceTrialInstanceVariable" t
                                              JOIN trialinstance p ON p."Id" = t."ExhaustiveSearchInstanceTrialInstanceId"
                                          WHERE COALESCE(t."Deleted", 0) = 0
                                        ),
                                        promotedtrialinstance AS (
                                          SELECT t."Id", pg_column_size(t.*)::bigint AS "Bytes"
                                          FROM "ExhaustiveSearchInstancePromotedTrialInstance" t
                                              JOIN trialinstance p ON p."Id" = t."ExhaustiveSearchInstanceTrialInstanceId"
                                          WHERE TRUE
                                        ),
                                        roc AS (
                                          SELECT t."Id", pg_column_size(t.*)::bigint AS "Bytes"
                                          FROM "ExhaustiveSearchInstancePromotedTrialInstanceRoc" t
                                              JOIN trialinstance p ON p."Id" = t."ExhaustiveSearchInstanceTrialInstanceId"
                                          WHERE TRUE
                                        ),
                                        topologytrial AS (
                                          SELECT t."Id", pg_column_size(t.*)::bigint AS "Bytes"
                                          FROM "ExhaustiveSearchInstanceTrialInstanceTopologyTrial" t
                                              JOIN trialinstance p ON p."Id" = t."ExhaustiveSearchInstanceTrialInstanceId"
                                          WHERE TRUE
                                        ),
                                        sensitivity AS (
                                          SELECT t."Id", pg_column_size(t.*)::bigint AS "Bytes"
                                          FROM "ExhaustiveSearchInstanceTrialInstanceSensitivity" t
                                              JOIN trialinstance p ON p."Id" = t."ExhaustiveSearchInstanceTrialInstanceId"
                                          WHERE TRUE
                                        ),
                                        activationfunctiontrial AS (
                                          SELECT t."Id", pg_column_size(t.*)::bigint AS "Bytes"
                                          FROM "ExhaustiveSearchInstanceTrialInstanceActivationFunctionTrial" t
                                              JOIN trialinstance p ON p."Id" = t."ExhaustiveSearchInstanceTrialInstanceId"
                                          WHERE TRUE
                                        ),
                                        promotedsensitivity AS (
                                          SELECT t."Id", pg_column_size(t.*)::bigint AS "Bytes"
                                          FROM "ExhaustiveSearchInstancePromotedTrialInstanceSensitivity" t
                                              JOIN trialinstancevariable p ON p."Id" = t."ExhaustiveSearchInstanceTrialInstanceVariableId"
                                          WHERE TRUE
                                        ),
                                        promotedvariable AS (
                                          SELECT t."Id", pg_column_size(t.*)::bigint AS "Bytes"
                                          FROM "ExhaustiveSearchInstancePromotedTrialInstanceVariable" t
                                              JOIN trialinstancevariable p ON p."Id" = t."ExhaustiveSearchInstanceTrialInstanceVariableId"
                                          WHERE TRUE
                                        ),
                                        prescriptionhistogram AS (
                                          SELECT t."Id", pg_column_size(t.*)::bigint AS "Bytes"
                                          FROM "ExhaustiveSearchInstancePrescriptionHistogram" t
                                              JOIN promotedvariable p ON p."Id" = t."ExhaustiveSearchInstancePromotedTrialInstanceVariableId"
                                          WHERE TRUE
                                        ),
                                        anomaly AS (
                                          SELECT t."Id", pg_column_size(t.*)::bigint AS "Bytes"
                                          FROM "ExhaustiveSearchInstanceVariableAnomaly" t
                                              JOIN instancevariable p ON p."Id" = t."ExhaustiveSearchInstanceVariableId"
                                          WHERE TRUE
                                        ),
                                        classification AS (
                                          SELECT t."Id", pg_column_size(t.*)::bigint AS "Bytes"
                                          FROM "ExhaustiveSearchInstanceVariableClassification" t
                                              JOIN instancevariable p ON p."Id" = t."ExhaustiveSearchInstanceVariableId"
                                          WHERE TRUE
                                        ),
                                        histogram AS (
                                          SELECT t."Id", pg_column_size(t.*)::bigint AS "Bytes"
                                          FROM "ExhaustiveSearchInstanceVariableHistogram" t
                                              JOIN instancevariable p ON p."Id" = t."ExhaustiveSearchInstanceVariableId"
                                          WHERE TRUE
                                        ),
                                        histogramclass AS (
                                          SELECT t."Id", pg_column_size(t.*)::bigint AS "Bytes"
                                          FROM "ExhaustiveSearchInstanceVariableHistogramClass" t
                                              JOIN instancevariable p ON p."Id" = t."ExhaustiveSearchInstanceVariableId"
                                          WHERE COALESCE(t."Deleted", 0) = 0
                                        ),
                                        histogramclassification AS (
                                          SELECT t."Id", pg_column_size(t.*)::bigint AS "Bytes"
                                          FROM "ExhaustiveSearchInstanceVariableHistogramClassification" t
                                              JOIN classification p ON p."Id" = t."ExhaustiveSearchInstanceVariableClassificationId"
                                          WHERE TRUE
                                        ),
                                        histogramanomaly AS (
                                          SELECT t."Id", pg_column_size(t.*)::bigint AS "Bytes"
                                          FROM "ExhaustiveSearchInstanceVariableHistogramAnomaly" t
                                              JOIN anomaly p ON p."Id" = t."ExhaustiveSearchInstanceVariableAnomalyId"
                                          WHERE TRUE
                                        ),
                                        multicollinearity AS (
                                          SELECT t."Id", pg_column_size(t.*)::bigint AS "Bytes"
                                          FROM "ExhaustiveSearchInstanceVariableMultiCollinearity" t
                                              JOIN instancevariable p ON p."Id" = t."ExhaustiveSearchInstanceVariableId"
                                          WHERE TRUE
                                        ),
                                        datasetcsv AS (
                                          SELECT t."Id", pg_column_size(t.*)::bigint AS "Bytes"
                                          FROM "ExhaustiveInstanceCsv" t
                                          WHERE t."TenantRegistryId" = @TenantRegistryId AND COALESCE(t."Deleted", 0) = 0 AND t."StatusId" = 1
                                        ),
                                        datasetjson AS (
                                          SELECT t."Id", pg_column_size(t.*)::bigint AS "Bytes"
                                          FROM "ExhaustiveInstanceJson" t
                                          WHERE t."TenantRegistryId" = @TenantRegistryId AND COALESCE(t."Deleted", 0) = 0 AND t."StatusId" = 1
                                        ),
                                        analyticsinstance AS (
                                          SELECT t."Id", pg_column_size(t.*)::bigint AS "Bytes"
                                          FROM "AskJoobyAnalyticsInstance" t
                                          WHERE t."TenantRegistryId" = @TenantRegistryId AND t."Deleted" = 0
                                        ),
                                        trainedmodel AS (
                                          SELECT t."Id", pg_column_size(t.*)::bigint AS "Bytes"
                                          FROM "AskJoobyAnalyticsTrainedModel" t
                                          WHERE t."TenantRegistryId" = @TenantRegistryId AND t."Deleted" = 0
                                        ),
                                        trainingrun AS (
                                          SELECT t."Id", pg_column_size(t.*)::bigint AS "Bytes"
                                          FROM "AdvancedAnalyticsTrainingRun" t
                                          WHERE t."TenantRegistryId" = @TenantRegistryId AND t."Deleted" = 0
                                        ),
                                        trainedmodelversion AS (
                                          SELECT t."Id", pg_column_size(t.*)::bigint AS "Bytes"
                                          FROM "AskJoobyAnalyticsTrainedModelVersion" t
                                              JOIN trainedmodel p ON p."Id" = t."AskJoobyAnalyticsTrainedModelId"
                                          WHERE t."TenantRegistryId" = @TenantRegistryId
                                        ),
                                        runstep AS (
                                          SELECT t."Id", pg_column_size(t.*)::bigint AS "Bytes"
                                          FROM "AdvancedAnalyticsTrainingRunStep" t
                                              JOIN trainingrun p ON p."Id" = t."AdvancedAnalyticsTrainingRunId"
                                          WHERE t."TenantRegistryId" = @TenantRegistryId
                                        ),
                                        runtrial AS (
                                          SELECT t."Id", pg_column_size(t.*)::bigint AS "Bytes"
                                          FROM "AdvancedAnalyticsTrainingRunTrial" t
                                              JOIN trainingrun p ON p."Id" = t."AdvancedAnalyticsTrainingRunId"
                                          WHERE t."TenantRegistryId" = @TenantRegistryId
                                        ),
                                        runiteration AS (
                                          SELECT t."Id", pg_column_size(t.*)::bigint AS "Bytes"
                                          FROM "AdvancedAnalyticsTrainingRunIteration" t
                                              JOIN trainingrun p ON p."Id" = t."AdvancedAnalyticsTrainingRunId"
                                          WHERE t."TenantRegistryId" = @TenantRegistryId
                                        ),
                                        runvariable AS (
                                          SELECT t."Id", pg_column_size(t.*)::bigint AS "Bytes"
                                          FROM "AdvancedAnalyticsTrainingRunVariable" t
                                              JOIN trainingrun p ON p."Id" = t."AdvancedAnalyticsTrainingRunId"
                                          WHERE t."TenantRegistryId" = @TenantRegistryId
                                        ),
                                        runmetric AS (
                                          SELECT t."Id", pg_column_size(t.*)::bigint AS "Bytes"
                                          FROM "AdvancedAnalyticsTrainingRunMetric" t
                                              JOIN trainingrun p ON p."Id" = t."AdvancedAnalyticsTrainingRunId"
                                          WHERE t."TenantRegistryId" = @TenantRegistryId
                                        ),
                                        runcurvepoint AS (
                                          SELECT t."Id", pg_column_size(t.*)::bigint AS "Bytes"
                                          FROM "AdvancedAnalyticsTrainingRunCurvePoint" t
                                              JOIN trainingrun p ON p."Id" = t."AdvancedAnalyticsTrainingRunId"
                                          WHERE t."TenantRegistryId" = @TenantRegistryId
                                        ),
                                        definition AS (
                                          SELECT t."Id", pg_column_size(t.*)::bigint AS "Bytes"
                                          FROM "ProcessDefinition" t
                                          WHERE t."TenantRegistryId" = @TenantRegistryId AND t."Deleted" = 0
                                        ),
                                        definitionversion AS (
                                          SELECT t."Id", pg_column_size(t.*)::bigint AS "Bytes"
                                          FROM "ProcessDefinitionVersion" t
                                              JOIN definition p ON p."Id" = t."ProcessDefinitionId"
                                          WHERE t."Deleted" = 0
                                        ),
                                        offer AS (
                                          SELECT t."Id", pg_column_size(t.*)::bigint AS "Bytes"
                                          FROM "ProcessOffer" t
                                          WHERE t."TenantRegistryId" = @TenantRegistryId AND t."Deleted" = 0
                                        ),
                                        binding AS (
                                          SELECT t."Id", pg_column_size(t.*)::bigint AS "Bytes"
                                          FROM "ProcessBinding" t
                                          WHERE t."TenantRegistryId" = @TenantRegistryId AND t."Deleted" = 0
                                        ),
                                        hook AS (
                                          SELECT t."Id", pg_column_size(t.*)::bigint AS "Bytes"
                                          FROM "ProcessHook" t
                                          WHERE t."TenantRegistryId" = @TenantRegistryId AND t."Deleted" = 0
                                        ),
                                        calendar AS (
                                          SELECT t."Id", pg_column_size(t.*)::bigint AS "Bytes"
                                          FROM "WorkingCalendar" t
                                          WHERE t."TenantRegistryId" = @TenantRegistryId AND t."Deleted" = 0
                                          ORDER BY t."Id"
                                          LIMIT 1
                                        ),
                                        calendarday AS (
                                          SELECT t."Id", pg_column_size(t.*)::bigint AS "Bytes"
                                          FROM "WorkingCalendarDay" t
                                              JOIN calendar p ON p."Id" = t."WorkingCalendarId"
                                          WHERE t."Deleted" = 0
                                        ),
                                        calendarholiday AS (
                                          SELECT t."Id", pg_column_size(t.*)::bigint AS "Bytes"
                                          FROM "WorkingCalendarHoliday" t
                                              JOIN calendar p ON p."Id" = t."WorkingCalendarId"
                                          WHERE t."Deleted" = 0
                                        ),
                                        approvable AS (
                                          SELECT 1 AS "KindId", "Id" FROM lm
                                          UNION ALL
                                          SELECT 2 AS "KindId", "Id" FROM listing
                                          UNION ALL
                                          SELECT 3 AS "KindId", "Id" FROM listvalue
                                          UNION ALL
                                          SELECT 4 AS "KindId", "Id" FROM dictionary
                                          UNION ALL
                                          SELECT 5 AS "KindId", "Id" FROM dictionarykvp
                                          UNION ALL
                                          SELECT 6 AS "KindId", "Id" FROM xpath
                                          UNION ALL
                                          SELECT 7 AS "KindId", "Id" FROM inlinescript
                                          UNION ALL
                                          SELECT 8 AS "KindId", "Id" FROM inlinefunction
                                          UNION ALL
                                          SELECT 9 AS "KindId", "Id" FROM gatewayrule
                                          UNION ALL
                                          SELECT 10 AS "KindId", "Id" FROM sanction
                                          UNION ALL
                                          SELECT 11 AS "KindId", "Id" FROM abstractionrule
                                          UNION ALL
                                          SELECT 12 AS "KindId", "Id" FROM abstractioncalculation
                                          UNION ALL
                                          SELECT 13 AS "KindId", "Id" FROM ttlcounter
                                          UNION ALL
                                          SELECT 14 AS "KindId", "Id" FROM httpadaptation
                                          UNION ALL
                                          SELECT 15 AS "KindId", "Id" FROM instance
                                          UNION ALL
                                          SELECT 16 AS "KindId", "Id" FROM activationrule
                                          UNION ALL
                                          SELECT 17 AS "KindId", "Id" FROM tag
                                          UNION ALL
                                          SELECT 18 AS "KindId", "Id" FROM analyticsinstance
                                          UNION ALL
                                          SELECT 19 AS "KindId", "Id" FROM elevationrange
                                          UNION ALL
                                          SELECT 20 AS "KindId", "Id" FROM graphrecall
                                          UNION ALL
                                          SELECT 21 AS "KindId", "Id" FROM svirfd
                                          UNION ALL
                                          SELECT 25 AS "KindId", "Id" FROM releasehook
                                        ),
                                        approval AS (
                                          SELECT t."Id", pg_column_size(t.*)::bigint AS "Bytes"
                                          FROM "EntityApproval" t
                                          WHERE t."TenantRegistryId" = @TenantRegistryId AND t."Deleted" = 0 AND t."EntityId" IS NOT NULL
                                            AND EXISTS (SELECT 1 FROM approvable a WHERE a."KindId" = t."EntityApprovalKindId" AND a."Id" = t."EntityId")
                                        ),
                                        parts AS (
                                          SELECT 'models' AS "Section", 1 AS "Kind", "Bytes" FROM lm
                                          UNION ALL
                                          SELECT 'models' AS "Section", 0 AS "Kind", "Bytes" FROM xpath
                                          UNION ALL
                                          SELECT 'models' AS "Section", 0 AS "Kind", "Bytes" FROM inlinefunction
                                          UNION ALL
                                          SELECT 'models' AS "Section", 0 AS "Kind", "Bytes" FROM inlinescript
                                          UNION ALL
                                          SELECT 'models' AS "Section", 0 AS "Kind", "Bytes" FROM gatewayrule
                                          UNION ALL
                                          SELECT 'models' AS "Section", 0 AS "Kind", "Bytes" FROM sanction
                                          UNION ALL
                                          SELECT 'models' AS "Section", 0 AS "Kind", "Bytes" FROM tag
                                          UNION ALL
                                          SELECT 'models' AS "Section", 0 AS "Kind", "Bytes" FROM releasehook
                                          UNION ALL
                                          SELECT 'models' AS "Section", 0 AS "Kind", "Bytes" FROM elevationrange
                                          UNION ALL
                                          SELECT 'models' AS "Section", 0 AS "Kind", "Bytes" FROM ttlcounter
                                          UNION ALL
                                          SELECT 'models' AS "Section", 0 AS "Kind", "Bytes" FROM abstractionrule
                                          UNION ALL
                                          SELECT 'models' AS "Section", 0 AS "Kind", "Bytes" FROM abstractioncalculation
                                          UNION ALL
                                          SELECT 'models' AS "Section", 0 AS "Kind", "Bytes" FROM httpadaptation
                                          UNION ALL
                                          SELECT 'models' AS "Section", 0 AS "Kind", "Bytes" FROM graphrecall
                                          UNION ALL
                                          SELECT 'models' AS "Section", 0 AS "Kind", "Bytes" FROM svirfd
                                          UNION ALL
                                          SELECT 'models' AS "Section", 0 AS "Kind", "Bytes" FROM activationrule
                                          UNION ALL
                                          SELECT 'models' AS "Section", 0 AS "Kind", "Bytes" FROM workflow
                                          UNION ALL
                                          SELECT 'models' AS "Section", 0 AS "Kind", "Bytes" FROM workflowxpath
                                          UNION ALL
                                          SELECT 'models' AS "Section", 0 AS "Kind", "Bytes" FROM workflowstatus
                                          UNION ALL
                                          SELECT 'models' AS "Section", 0 AS "Kind", "Bytes" FROM workflowform
                                          UNION ALL
                                          SELECT 'models' AS "Section", 0 AS "Kind", "Bytes" FROM workflowaction
                                          UNION ALL
                                          SELECT 'models' AS "Section", 0 AS "Kind", "Bytes" FROM workflowdisplay
                                          UNION ALL
                                          SELECT 'models' AS "Section", 0 AS "Kind", "Bytes" FROM workflowmacro
                                          UNION ALL
                                          SELECT 'models' AS "Section", 0 AS "Kind", "Bytes" FROM workflowfilter
                                          UNION ALL
                                          SELECT 'visualisations' AS "Section", 1 AS "Kind", "Bytes" FROM visualisation
                                          UNION ALL
                                          SELECT 'visualisations' AS "Section", 0 AS "Kind", "Bytes" FROM visualisationdatasource
                                          UNION ALL
                                          SELECT 'visualisations' AS "Section", 0 AS "Kind", "Bytes" FROM visualisationparameter
                                          UNION ALL
                                          SELECT 'roles' AS "Section", 1 AS "Kind", "Bytes" FROM roleregistry
                                          UNION ALL
                                          SELECT 'roles' AS "Section", 0 AS "Kind", "Bytes" FROM rolepermission
                                          UNION ALL
                                          SELECT 'lists' AS "Section", 1 AS "Kind", "Bytes" FROM listing
                                          UNION ALL
                                          SELECT 'lists' AS "Section", 0 AS "Kind", "Bytes" FROM listvalue
                                          UNION ALL
                                          SELECT 'dictionaries' AS "Section", 1 AS "Kind", "Bytes" FROM dictionary
                                          UNION ALL
                                          SELECT 'dictionaries' AS "Section", 0 AS "Kind", "Bytes" FROM dictionarykvp
                                          UNION ALL
                                          SELECT 'exhaustive' AS "Section", 1 AS "Kind", "Bytes" FROM instance
                                          UNION ALL
                                          SELECT 'exhaustive' AS "Section", 2 AS "Kind", "Bytes" FROM datasetcsv
                                          UNION ALL
                                          SELECT 'exhaustive' AS "Section", 2 AS "Kind", "Bytes" FROM datasetjson
                                          UNION ALL
                                          SELECT 'exhaustive' AS "Section", 0 AS "Kind", "Bytes" FROM categoricalfield
                                          UNION ALL
                                          SELECT 'exhaustive' AS "Section", 0 AS "Kind", "Bytes" FROM trialinstance
                                          UNION ALL
                                          SELECT 'exhaustive' AS "Section", 0 AS "Kind", "Bytes" FROM instancevariable
                                          UNION ALL
                                          SELECT 'exhaustive' AS "Section", 0 AS "Kind", "Bytes" FROM trialinstancevariable
                                          UNION ALL
                                          SELECT 'exhaustive' AS "Section", 0 AS "Kind", "Bytes" FROM promotedtrialinstance
                                          UNION ALL
                                          SELECT 'exhaustive' AS "Section", 0 AS "Kind", "Bytes" FROM roc
                                          UNION ALL
                                          SELECT 'exhaustive' AS "Section", 0 AS "Kind", "Bytes" FROM topologytrial
                                          UNION ALL
                                          SELECT 'exhaustive' AS "Section", 0 AS "Kind", "Bytes" FROM sensitivity
                                          UNION ALL
                                          SELECT 'exhaustive' AS "Section", 0 AS "Kind", "Bytes" FROM activationfunctiontrial
                                          UNION ALL
                                          SELECT 'exhaustive' AS "Section", 0 AS "Kind", "Bytes" FROM promotedsensitivity
                                          UNION ALL
                                          SELECT 'exhaustive' AS "Section", 0 AS "Kind", "Bytes" FROM promotedvariable
                                          UNION ALL
                                          SELECT 'exhaustive' AS "Section", 0 AS "Kind", "Bytes" FROM prescriptionhistogram
                                          UNION ALL
                                          SELECT 'exhaustive' AS "Section", 0 AS "Kind", "Bytes" FROM anomaly
                                          UNION ALL
                                          SELECT 'exhaustive' AS "Section", 0 AS "Kind", "Bytes" FROM classification
                                          UNION ALL
                                          SELECT 'exhaustive' AS "Section", 0 AS "Kind", "Bytes" FROM histogram
                                          UNION ALL
                                          SELECT 'exhaustive' AS "Section", 0 AS "Kind", "Bytes" FROM histogramclass
                                          UNION ALL
                                          SELECT 'exhaustive' AS "Section", 0 AS "Kind", "Bytes" FROM histogramclassification
                                          UNION ALL
                                          SELECT 'exhaustive' AS "Section", 0 AS "Kind", "Bytes" FROM histogramanomaly
                                          UNION ALL
                                          SELECT 'exhaustive' AS "Section", 0 AS "Kind", "Bytes" FROM multicollinearity
                                          UNION ALL
                                          SELECT 'advancedAnalytics' AS "Section", 0 AS "Kind", "Bytes" FROM analyticsinstance
                                          UNION ALL
                                          SELECT 'advancedAnalytics' AS "Section", 0 AS "Kind", "Bytes" FROM trainedmodel
                                          UNION ALL
                                          SELECT 'advancedAnalytics' AS "Section", 0 AS "Kind", "Bytes" FROM trainingrun
                                          UNION ALL
                                          SELECT 'advancedAnalytics' AS "Section", 0 AS "Kind", "Bytes" FROM trainedmodelversion
                                          UNION ALL
                                          SELECT 'advancedAnalytics' AS "Section", 0 AS "Kind", "Bytes" FROM runstep
                                          UNION ALL
                                          SELECT 'advancedAnalytics' AS "Section", 0 AS "Kind", "Bytes" FROM runtrial
                                          UNION ALL
                                          SELECT 'advancedAnalytics' AS "Section", 0 AS "Kind", "Bytes" FROM runiteration
                                          UNION ALL
                                          SELECT 'advancedAnalytics' AS "Section", 0 AS "Kind", "Bytes" FROM runvariable
                                          UNION ALL
                                          SELECT 'advancedAnalytics' AS "Section", 0 AS "Kind", "Bytes" FROM runmetric
                                          UNION ALL
                                          SELECT 'advancedAnalytics' AS "Section", 0 AS "Kind", "Bytes" FROM runcurvepoint
                                          UNION ALL
                                          SELECT 'approvals' AS "Section", 1 AS "Kind", "Bytes" FROM approval
                                          UNION ALL
                                          SELECT 'processes' AS "Section", 1 AS "Kind", "Bytes" FROM definition
                                          UNION ALL
                                          SELECT 'processes' AS "Section", 0 AS "Kind", "Bytes" FROM definitionversion
                                          UNION ALL
                                          SELECT 'processes' AS "Section", 0 AS "Kind", "Bytes" FROM offer
                                          UNION ALL
                                          SELECT 'processes' AS "Section", 0 AS "Kind", "Bytes" FROM binding
                                          UNION ALL
                                          SELECT 'processes' AS "Section", 0 AS "Kind", "Bytes" FROM hook
                                          UNION ALL
                                          SELECT 'processes' AS "Section", 0 AS "Kind", "Bytes" FROM calendar
                                          UNION ALL
                                          SELECT 'processes' AS "Section", 0 AS "Kind", "Bytes" FROM calendarday
                                          UNION ALL
                                          SELECT 'processes' AS "Section", 0 AS "Kind", "Bytes" FROM calendarholiday
                                          UNION ALL
                                          SELECT 'graphs' AS "Section", 1 AS "Kind", "Bytes" FROM graphregistry
                                          UNION ALL
                                          SELECT 'graphs' AS "Section", 0 AS "Kind", "Bytes" FROM graphedge
                                        )
                                        SELECT "Section",
                                            COUNT(*) FILTER (WHERE "Kind" IN (1, 2)) AS "Count",
                                            COUNT(*) FILTER (WHERE "Kind" IN (0, 2)) AS "Rows",
                                            COALESCE(SUM("Bytes"), 0)::bigint AS "Bytes"
                                        FROM parts
                                        GROUP BY "Section"
                                        """;

        public Task<List<GetPreservationSummarySectionsQueryDto>> ExecuteAsync(CancellationToken token = default)
        {
            return new CommandInfo(dbContext, Statement,
                    new DataParameter("TenantRegistryId", tenantRegistryId, DataType.Int32))
                .QueryToListAsync<GetPreservationSummarySectionsQueryDto>(token);
        }
    }
}