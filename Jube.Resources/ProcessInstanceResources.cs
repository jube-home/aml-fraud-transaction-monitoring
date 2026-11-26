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
    public sealed class ProcessInstanceResources
    {
        public const string NotAuthenticated = nameof(NotAuthenticated);
        public const string PermissionDenied = nameof(PermissionDenied);
        public const string DefinitionKeyLength = nameof(DefinitionKeyLength);
        public const string BusinessKeyMaxLength = nameof(BusinessKeyMaxLength);
        public const string CancelReasonRequired = nameof(CancelReasonRequired);
        public const string InstanceNotFound = nameof(InstanceNotFound);
        public const string InstanceNotRunning = nameof(InstanceNotRunning);
        public const string InstanceNotConfirmed = nameof(InstanceNotConfirmed);
        public const string IncidentNotFound = nameof(IncidentNotFound);
        public const string IncidentNotRetryable = nameof(IncidentNotRetryable);
        public const string CaseClosed = nameof(CaseClosed);
        public const string CaseLockedToAnother = nameof(CaseLockedToAnother);
        public const string AlreadyRunning = nameof(AlreadyRunning);
        public const string StartLimitReached = nameof(StartLimitReached);
        public const string StartFormNotTaken = nameof(StartFormNotTaken);
        public const string StartFormWrongCase = nameof(StartFormWrongCase);
        public const string StartFormMismatch = nameof(StartFormMismatch);
        public const string StartFormNotSubmittable = nameof(StartFormNotSubmittable);
        public const string VariablesMaxCount = nameof(VariablesMaxCount);
        public const string VariableNameNotAllowed = nameof(VariableNameNotAllowed);
        public const string VariableValueMaxLength = nameof(VariableValueMaxLength);
    }
}
