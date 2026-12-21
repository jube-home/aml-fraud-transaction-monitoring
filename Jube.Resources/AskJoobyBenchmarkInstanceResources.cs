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

namespace Jube.Resources
{
    public sealed class AskJoobyBenchmarkInstanceResources
    {
        public const string NotAuthenticated = nameof(NotAuthenticated);
        public const string PermissionDenied = nameof(PermissionDenied);
        public const string InstanceNotFound = nameof(InstanceNotFound);
        public const string ProfileNotFound = nameof(ProfileNotFound);
        public const string ProfileInactive = nameof(ProfileInactive);
        public const string InstanceStillActive = nameof(InstanceStillActive);
        public const string QueueFull = nameof(QueueFull);
        public const string EgressNotConfirmed = nameof(EgressNotConfirmed);
        public const string KindInvalid = nameof(KindInvalid);
        public const string LoadConcurrencyOutOfRange = nameof(LoadConcurrencyOutOfRange);
        public const string LoadPromptOutOfRange = nameof(LoadPromptOutOfRange);
        public const string RepeatsOutOfRange = nameof(RepeatsOutOfRange);
        public const string AreaUnknown = nameof(AreaUnknown);
        public const string AskUnknown = nameof(AskUnknown);
        public const string CompatibilityRequired = nameof(CompatibilityRequired);
        public const string CompatibilityBlocked = nameof(CompatibilityBlocked);
        public const string TooManyToCompare = nameof(TooManyToCompare);
        public const string NothingToCompare = nameof(NothingToCompare);
        public const string StopCauseCompleted = nameof(StopCauseCompleted);
        public const string StopCauseBudgetExhausted = nameof(StopCauseBudgetExhausted);
        public const string StopCauseCancelled = nameof(StopCauseCancelled);
        public const string StopCauseEndpointUnavailable = nameof(StopCauseEndpointUnavailable);
        public const string StopCauseStale = nameof(StopCauseStale);
        public const string StopCauseShutdown = nameof(StopCauseShutdown);
        public const string StopCauseFailed = nameof(StopCauseFailed);
        public const string ErrorEndpointUnavailable = nameof(ErrorEndpointUnavailable);
        public const string ErrorUnauthorised = nameof(ErrorUnauthorised);
        public const string ErrorHostBlocked = nameof(ErrorHostBlocked);
        public const string ErrorResolvesToBlockedAddress = nameof(ErrorResolvesToBlockedAddress);
        public const string ErrorHostNotResolved = nameof(ErrorHostNotResolved);
        public const string ErrorRedirectRefused = nameof(ErrorRedirectRefused);
        public const string ErrorKeyUnreadable = nameof(ErrorKeyUnreadable);
        public const string ErrorDemonstrationDataMissing = nameof(ErrorDemonstrationDataMissing);
        public const string ErrorStarterNotInDemonstrationTenant = nameof(ErrorStarterNotInDemonstrationTenant);
        public const string ErrorProfileDeleted = nameof(ErrorProfileDeleted);
        public const string ErrorBuildChanged = nameof(ErrorBuildChanged);
        public const string ErrorStale = nameof(ErrorStale);
        public const string ErrorUnexpected = nameof(ErrorUnexpected);
        public const string AskErrorNone = nameof(AskErrorNone);
        public const string AskErrorRateLimited = nameof(AskErrorRateLimited);
        public const string AskErrorTimeout = nameof(AskErrorTimeout);
        public const string AskErrorTransport = nameof(AskErrorTransport);
        public const string AskErrorProviderRejected = nameof(AskErrorProviderRejected);
        public const string AskErrorBudgetStop = nameof(AskErrorBudgetStop);
        public const string AskErrorCancelled = nameof(AskErrorCancelled);
        public const string FailureStopReason = nameof(FailureStopReason);
        public const string FailureExpectedToolMissing = nameof(FailureExpectedToolMissing);
        public const string FailureToolCallBudget = nameof(FailureToolCallBudget);
        public const string FailureDelegationBudget = nameof(FailureDelegationBudget);
        public const string FailureRagSearchBudget = nameof(FailureRagSearchBudget);
        public const string FailureModelCallBudget = nameof(FailureModelCallBudget);
        public const string FailureEffortTarget = nameof(FailureEffortTarget);
        public const string FailureNoRootRun = nameof(FailureNoRootRun);
    }
}