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
    public sealed class EntityAnalysisModelResources
    {
        public const string PermissionDenied = nameof(PermissionDenied);
        public const string NotAuthenticated = nameof(NotAuthenticated);
        public const string ModelNotFound = nameof(ModelNotFound);
        public const string XPathRegexNotPermitted = nameof(XPathRegexNotPermitted);
        public const string NameRequired = nameof(NameRequired);
        public const string NameMaxLength = nameof(NameMaxLength);
        public const string NameAlreadyExists = nameof(NameAlreadyExists);
        public const string EntryXPathRequired = nameof(EntryXPathRequired);
        public const string EntryXPathMaxLength = nameof(EntryXPathMaxLength);
        public const string ReferenceDateXPathRequired = nameof(ReferenceDateXPathRequired);
        public const string ReferenceDateXPathMaxLength = nameof(ReferenceDateXPathMaxLength);
        public const string EntryNameRequired = nameof(EntryNameRequired);
        public const string EntryNameMaxLength = nameof(EntryNameMaxLength);
        public const string ReferenceDateNameRequired = nameof(ReferenceDateNameRequired);
        public const string ReferenceDateNameMaxLength = nameof(ReferenceDateNameMaxLength);

        public const string EntryPayloadLocationTypeIdInvalid = nameof(EntryPayloadLocationTypeIdInvalid);
        public const string XPathInvalid = nameof(XPathInvalid);
        public const string JsonPathInvalid = nameof(JsonPathInvalid);
        public const string PayloadFormatRequestPathsInvalid = nameof(PayloadFormatRequestPathsInvalid);
        public const string ApprovalRequirementKindInvalid = nameof(ApprovalRequirementKindInvalid);
        public const string ApprovalRequirementRange = nameof(ApprovalRequirementRange);
        public const string ApprovalRequirementDuplicate = nameof(ApprovalRequirementDuplicate);
        public const string ApprovalRequirementLoweredWhilePending = nameof(ApprovalRequirementLoweredWhilePending);

        public const string ReferenceDatePayloadLocationTypeIdInvalid =
            nameof(ReferenceDatePayloadLocationTypeIdInvalid);

        public const string CacheFetchLimitRange = nameof(CacheFetchLimitRange);
        public const string CacheTtlIntervalInvalid = nameof(CacheTtlIntervalInvalid);
        public const string CacheTtlIntervalValueRange = nameof(CacheTtlIntervalValueRange);
        public const string MaxResponseElevationRange = nameof(MaxResponseElevationRange);
        public const string MaxResponseElevationIntervalInvalid = nameof(MaxResponseElevationIntervalInvalid);
        public const string MaxResponseElevationValueRange = nameof(MaxResponseElevationValueRange);
        public const string MaxResponseElevationThresholdRange = nameof(MaxResponseElevationThresholdRange);
        public const string MaxActivationWatcherIntervalInvalid = nameof(MaxActivationWatcherIntervalInvalid);
        public const string MaxActivationWatcherValueRange = nameof(MaxActivationWatcherValueRange);
        public const string MaxActivationWatcherThresholdRange = nameof(MaxActivationWatcherThresholdRange);
        public const string ActivationWatcherSampleRange = nameof(ActivationWatcherSampleRange);
        public const string ImplicitAsyncTimeoutMillisecondsRange = nameof(ImplicitAsyncTimeoutMillisecondsRange);
        public const string LogsWarnThresholdMillisecondsRange = nameof(LogsWarnThresholdMillisecondsRange);
        public const string SamplePercentageRange = nameof(SamplePercentageRange);
        public const string DescriptionMaxLength = nameof(DescriptionMaxLength);
    }
}