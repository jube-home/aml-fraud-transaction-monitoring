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
    public sealed class CaseWorkflowStatusResources
    {
        public const string PermissionDenied = nameof(PermissionDenied);
        public const string NotAuthenticated = nameof(NotAuthenticated);
        public const string NotFound = nameof(NotFound);
        public const string CaseWorkflowIdInvalid = nameof(CaseWorkflowIdInvalid);
        public const string CaseWorkflowNotFound = nameof(CaseWorkflowNotFound);
        public const string NameRequired = nameof(NameRequired);
        public const string NameMaxLength = nameof(NameMaxLength);
        public const string NameAlreadyExists = nameof(NameAlreadyExists);
        public const string PriorityInvalid = nameof(PriorityInvalid);
        public const string ForeColorRequired = nameof(ForeColorRequired);
        public const string BackColorRequired = nameof(BackColorRequired);
        public const string HttpEndpointRequired = nameof(HttpEndpointRequired);
        public const string HttpEndpointInvalid = nameof(HttpEndpointInvalid);
        public const string HttpEndpointTypeIdInvalid = nameof(HttpEndpointTypeIdInvalid);
        public const string NotificationDestinationRequired = nameof(NotificationDestinationRequired);
        public const string NotificationTypeIdInvalid = nameof(NotificationTypeIdInvalid);
        public const string EscalationTriggerInvalid = nameof(EscalationTriggerInvalid);
        public const string EscalationTriggerRequired = nameof(EscalationTriggerRequired);
        public const string EscalationTargetRequired = nameof(EscalationTargetRequired);
        public const string EscalationThresholdInvalid = nameof(EscalationThresholdInvalid);
        public const string MaxDwellMinutesOutOfRange = nameof(MaxDwellMinutesOutOfRange);
        public const string EscalationTargetNotFound = nameof(EscalationTargetNotFound);
        public const string EscalationTargetNotStronger = nameof(EscalationTargetNotStronger);
        public const string DescriptionMaxLength = nameof(DescriptionMaxLength);
        public const string DurationIntervalInvalid = nameof(DurationIntervalInvalid);
        public const string DurationValueOutOfRange = nameof(DurationValueOutOfRange);
    }
}