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

namespace Jube.Data.Repository
{
    using Poco;

    internal static class EntityAnalysisModelActivationRuleVersionMapper
    {
        public static EntityAnalysisModelActivationRuleVersion ToVersion(EntityAnalysisModelActivationRule source)
        {
            return new EntityAnalysisModelActivationRuleVersion
            {
                Id = source.Id,
                EntityAnalysisModelId = source.EntityAnalysisModelId,
                BuilderRuleScript = source.BuilderRuleScript,
                Json = source.Json,
                Name = source.Name,
                CreatedDate = source.CreatedDate,
                ResponseElevation = source.ResponseElevation,
                CaseWorkflowGuid = source.CaseWorkflowGuid,
                EnableCaseWorkflow = source.EnableCaseWorkflow,
                Active = source.Active,
                Version = source.Version,
                CreatedUser = source.CreatedUser,
                Deleted = source.Deleted,
                DeletedUser = source.DeletedUser,
                InheritedId = source.InheritedId,
                DeletedDate = source.DeletedDate,
                Locked = source.Locked,
                EntityAnalysisModelTtlCounterGuid = source.EntityAnalysisModelTtlCounterGuid,
                EntityAnalysisModelGuidTtlCounter = source.EntityAnalysisModelGuidTtlCounter,
                ResponsePayload = source.ResponsePayload,
                EnableTtlCounter = source.EnableTtlCounter,
                ResponseElevationContent = source.ResponseElevationContent,
                SendToActivationWatcher = source.SendToActivationWatcher,
                ResponseElevationForeColor = source.ResponseElevationForeColor,
                ResponseElevationBackColor = source.ResponseElevationBackColor,
                CaseWorkflowStatusGuid = source.CaseWorkflowStatusGuid,
                ActivationSample = source.ActivationSample,
                ActivationCounter = source.ActivationCounter,
                ActivationCounterDate = source.ActivationCounterDate,
                ResponseElevationRedirect = source.ResponseElevationRedirect,
                ReportTable = source.ReportTable,
                EnableNotification = source.EnableNotification,
                NotificationTypeId = source.NotificationTypeId,
                NotificationDestination = source.NotificationDestination,
                NotificationSubject = source.NotificationSubject,
                NotificationBody = source.NotificationBody,
                NotificationCarriedToRangeGuid = source.NotificationCarriedToRangeGuid,
                CoderRuleScript = source.CoderRuleScript,
                RuleScriptTypeId = source.RuleScriptTypeId,
                EnableResponseElevation = source.EnableResponseElevation,
                CaseKey = source.CaseKey,
                ResponseElevationKey = source.ResponseElevationKey,
                EnableBypass = source.EnableBypass,
                BypassSuspendInterval = source.BypassSuspendInterval,
                BypassSuspendValue = source.BypassSuspendValue,
                BypassSuspendSample = source.BypassSuspendSample,
                Visible = source.Visible,
                EnableReprocessing = source.EnableReprocessing,
                EnableOverride = source.EnableOverride,
                Guid = source.Guid,
                Priority = source.Priority,
                EvaluationCounter = source.EvaluationCounter,
                EnableForce = source.EnableForce,
                OverrideKey = source.OverrideKey,
                Shadow = source.Shadow,
                Description = source.Description,
                EnableProcess = source.EnableProcess,
                ProcessDefinitionKey = source.ProcessDefinitionKey,
                UpdatedDate = source.UpdatedDate,
                UpdatedUser = source.UpdatedUser
            };
        }

        public static EntityAnalysisModelActivationRule ToEntity(EntityAnalysisModelActivationRuleVersion version)
        {
            return new EntityAnalysisModelActivationRule
            {
                EntityAnalysisModelId = version.EntityAnalysisModelId,
                BuilderRuleScript = version.BuilderRuleScript,
                Json = version.Json,
                Name = version.Name,
                CreatedDate = version.CreatedDate,
                ResponseElevation = version.ResponseElevation,
                CaseWorkflowGuid = version.CaseWorkflowGuid,
                EnableCaseWorkflow = version.EnableCaseWorkflow,
                Active = version.Active,
                Version = version.Version,
                CreatedUser = version.CreatedUser,
                Deleted = version.Deleted,
                DeletedUser = version.DeletedUser,
                InheritedId = version.InheritedId,
                DeletedDate = version.DeletedDate,
                Locked = version.Locked,
                EntityAnalysisModelTtlCounterGuid = version.EntityAnalysisModelTtlCounterGuid,
                EntityAnalysisModelGuidTtlCounter = version.EntityAnalysisModelGuidTtlCounter,
                ResponsePayload = version.ResponsePayload,
                EnableTtlCounter = version.EnableTtlCounter,
                ResponseElevationContent = version.ResponseElevationContent,
                SendToActivationWatcher = version.SendToActivationWatcher,
                ResponseElevationForeColor = version.ResponseElevationForeColor,
                ResponseElevationBackColor = version.ResponseElevationBackColor,
                CaseWorkflowStatusGuid = version.CaseWorkflowStatusGuid,
                ActivationSample = version.ActivationSample,
                ActivationCounter = version.ActivationCounter,
                ActivationCounterDate = version.ActivationCounterDate,
                ResponseElevationRedirect = version.ResponseElevationRedirect,
                ReportTable = version.ReportTable,
                EnableNotification = version.EnableNotification,
                NotificationTypeId = version.NotificationTypeId,
                NotificationDestination = version.NotificationDestination,
                NotificationSubject = version.NotificationSubject,
                NotificationBody = version.NotificationBody,
                NotificationCarriedToRangeGuid = version.NotificationCarriedToRangeGuid,
                CoderRuleScript = version.CoderRuleScript,
                RuleScriptTypeId = version.RuleScriptTypeId,
                EnableResponseElevation = version.EnableResponseElevation,
                CaseKey = version.CaseKey,
                ResponseElevationKey = version.ResponseElevationKey,
                EnableBypass = version.EnableBypass,
                BypassSuspendInterval = version.BypassSuspendInterval,
                BypassSuspendValue = version.BypassSuspendValue,
                BypassSuspendSample = version.BypassSuspendSample,
                Visible = version.Visible,
                EnableReprocessing = version.EnableReprocessing,
                EnableOverride = version.EnableOverride,
                Guid = version.Guid,
                Priority = version.Priority,
                EvaluationCounter = version.EvaluationCounter,
                EnableForce = version.EnableForce,
                OverrideKey = version.OverrideKey,
                Shadow = version.Shadow,
                Description = version.Description,
                EnableProcess = version.EnableProcess,
                ProcessDefinitionKey = version.ProcessDefinitionKey,
                UpdatedDate = version.UpdatedDate,
                UpdatedUser = version.UpdatedUser
            };
        }
    }
}
