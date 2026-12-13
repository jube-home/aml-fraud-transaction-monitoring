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
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Jube.Data.Poco;
using Jube.Dto.EntityAnalysisModel;
using Jube.Dto.EntityAnalysisModelAbstractionCalculation;
using Jube.Dto.EntityAnalysisModelAbstractionRule;
using Jube.Dto.EntityAnalysisModelActivationRule;
using Jube.Dto.EntityAnalysisModelActivationRuleOverride;
using Jube.Dto.EntityAnalysisModelDictionary;
using Jube.Dto.EntityAnalysisModelDictionaryKvp;
using Jube.Dto.EntityAnalysisModelGatewayRule;
using Jube.Dto.EntityAnalysisModelHttpAdaptation;
using Jube.Dto.EntityAnalysisModelInlineFunction;
using Jube.Dto.EntityAnalysisModelInlineScript;
using Jube.Dto.EntityAnalysisModelList;
using Jube.Dto.EntityAnalysisModelListValue;
using Jube.Dto.EntityAnalysisModelOverride;
using Jube.Dto.EntityAnalysisModelRequestXPath;
using Jube.Dto.EntityAnalysisModelResponseElevationRange;
using Jube.Dto.EntityAnalysisModelSanction;
using Jube.Dto.EntityAnalysisModelTag;
using Jube.Dto.EntityAnalysisModelTtlCounter;
using Jube.Dto.ExhaustiveSearchInstance;
using Jube.Dto.Repository.EntityAnalysisModelGraphRecall;
using Jube.Dto.Repository.EntityAnalysisModelReleaseHook;
using Jube.Dto.Repository.EntityAnalysisModelSvirfd;
using Jube.Data.Repository.Models;
using Jube.Service.EntityApproval;
using Jube.Service.Query.VersionHistory;
using Xunit;

namespace Jube.Test.Service.EntityApproval
{
    [Trait("Category", "Unit")]
    public sealed class EntityApprovalChangeFieldsTests
    {
        private static readonly IReadOnlyDictionary<EntityApprovalKind, (Type Dto, Type Version, string[] Unexposed)>
            reviewed = new Dictionary<EntityApprovalKind, (Type Dto, Type Version, string[] Unexposed)>
            {
                [EntityApprovalKind.EntityAnalysisModelReleaseHook] = (typeof(EntityAnalysisModelReleaseHookDto),
                    typeof(EntityAnalysisModelReleaseHookVersion), []),
                [EntityApprovalKind.EntityAnalysisModelAbstractionCalculation] = (
                    typeof(EntityAnalysisModelAbstractionCalculationDto),
                    typeof(EntityAnalysisModelAbstractionCalculationVersion), []),
                [EntityApprovalKind.EntityAnalysisModelAbstractionRule] = (
                    typeof(EntityAnalysisModelAbstractionRuleDto), typeof(EntityAnalysisModelAbstractionRuleVersion),
                    []),
                [EntityApprovalKind.EntityAnalysisModelActivationRuleOverride] = (
                    typeof(EntityAnalysisModelActivationRuleOverrideDto),
                    typeof(EntityAnalysisModelActivationRuleOverrideVersion), []),
                [EntityApprovalKind.EntityAnalysisModelActivationRule] = (typeof(EntityAnalysisModelActivationRuleDto),
                    typeof(EntityAnalysisModelActivationRuleVersion),
                    [
                        "EnableNotification", "NotificationBody", "NotificationCarriedToRangeGuid",
                        "NotificationDestination", "NotificationSubject", "NotificationTypeId"
                    ]),
                [EntityApprovalKind.EntityAnalysisModelDictionaryKvp] = (typeof(EntityAnalysisModelDictionaryKvpDto),
                    typeof(EntityAnalysisModelDictionaryKvpVersion), ["Active", "Locked"]),
                [EntityApprovalKind.EntityAnalysisModelDictionary] = (typeof(EntityAnalysisModelDictionaryDto),
                    typeof(EntityAnalysisModelDictionaryVersion), ["EntityAnalysisModelId"]),
                [EntityApprovalKind.EntityAnalysisModelGatewayRule] = (typeof(EntityAnalysisModelGatewayRuleDto),
                    typeof(EntityAnalysisModelGatewayRuleVersion), []),
                [EntityApprovalKind.EntityAnalysisModelHttpAdaptation] = (typeof(EntityAnalysisModelHttpAdaptationDto),
                    typeof(EntityAnalysisModelHttpAdaptationVersion), []),
                [EntityApprovalKind.EntityAnalysisModelGraphRecall] = (typeof(EntityAnalysisModelGraphRecallDto),
                    typeof(EntityAnalysisModelGraphRecallVersion), []),
                [EntityApprovalKind.EntityAnalysisModelSvirfd] = (typeof(EntityAnalysisModelSvirfdDto),
                    typeof(EntityAnalysisModelSvirfdVersion), []),
                [EntityApprovalKind.EntityAnalysisModelInlineFunction] = (typeof(EntityAnalysisModelInlineFunctionDto),
                    typeof(EntityAnalysisModelInlineFunctionVersion), []),
                [EntityApprovalKind.EntityAnalysisModelInlineScript] = (typeof(EntityAnalysisModelInlineScriptDto),
                    typeof(EntityAnalysisModelInlineScriptVersion), []),
                [EntityApprovalKind.EntityAnalysisModelListValue] = (typeof(EntityAnalysisModelListValueDto),
                    typeof(EntityAnalysisModelListValueVersion), []),
                [EntityApprovalKind.EntityAnalysisModelList] = (typeof(EntityAnalysisModelListDto),
                    typeof(EntityAnalysisModelListVersion), ["EntityAnalysisModelId"]),
                [EntityApprovalKind.EntityAnalysisModelOverride] = (typeof(EntityAnalysisModelOverrideDto),
                    typeof(EntityAnalysisModelOverrideVersion), []),
                [EntityApprovalKind.EntityAnalysisModelRequestXPath] = (typeof(EntityAnalysisModelRequestXPathDto),
                    typeof(EntityAnalysisModelRequestXpathVersion), ["CacheIndexId", "PayloadLocationTypeId"]),
                [EntityApprovalKind.EntityAnalysisModelSanction] = (typeof(EntityAnalysisModelSanctionDto),
                    typeof(EntityAnalysisModelSanctionVersion), []),
                [EntityApprovalKind.EntityAnalysisModelResponseElevationRange] = (
                    typeof(EntityAnalysisModelResponseElevationRangeDto),
                    typeof(EntityAnalysisModelResponseElevationRangeVersion), ["HoldPeriodHours"]),
                [EntityApprovalKind.EntityAnalysisModelTag] = (typeof(EntityAnalysisModelTagDto),
                    typeof(EntityAnalysisModelTagVersion), ["ReportTable", "ResponsePayload"]),
                [EntityApprovalKind.EntityAnalysisModelTtlCounter] = (typeof(EntityAnalysisModelTtlCounterDto),
                    typeof(EntityAnalysisModelTtlCounterVersion), []),
                [EntityApprovalKind.EntityAnalysisModel] = (typeof(EntityAnalysisModelDto),
                    typeof(EntityAnalysisModelVersion),
                    [
                        "EnableActivationArchive", "EnablePayloadJObject", "PromoteActivationArchive",
                        "TenantRegistryId"
                    ]),
                [EntityApprovalKind.ExhaustiveSearchInstance] = (typeof(ExhaustiveSearchInstanceDto),
                    typeof(ExhaustiveSearchInstanceVersion),
                    ["BootstrapMethod", "BootstrapRowsAdded", "CalibrationMethodId"])
            };

        public static IEnumerable<object[]> Kinds()
        {
            return reviewed.Keys.Select(k => new object[] { k });
        }

        [Theory]
        [MemberData(nameof(Kinds))]
        public void TheFieldsTheChangesShowBeyondThePageOfTheAreaAreExactlyTheReviewedOnes(EntityApprovalKind kind)
        {
            var (dto, version, expected) = reviewed[kind];
            var exposed = VersionHistoryProjection.ExposedFields(dto, version);
            var ignored = EntityApprovalChangeSources.IgnoredFieldsFor(kind);

            var shownBeyondThePage = version.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(p => IsSimple(p.PropertyType))
                .Select(p => p.Name)
                .Where(name => !exposed.Contains(name) && !ignored.Contains(name))
                .Order(StringComparer.Ordinal)
                .ToArray();

            Assert.Equal([.. expected.Order(StringComparer.Ordinal)], shownBeyondThePage);
        }

        [Fact]
        public void EveryKindThatHasAnAreaHistoryRouteIsPinned()
        {
            var withoutPin = Enum.GetValues<EntityApprovalKind>().Where(k => !reviewed.ContainsKey(k)).ToArray();

            Assert.Equal(
                [EntityApprovalKind.AskJoobyAnalyticsInstance, EntityApprovalKind.EntityAnalysisModelHoldDecision],
                withoutPin.Order().ToArray());
        }

        private static bool IsSimple(Type type)
        {
            var underlying = Nullable.GetUnderlyingType(type) ?? type;

            return underlying.IsPrimitive || underlying.IsEnum || underlying == typeof(string)
                   || underlying == typeof(Guid) || underlying == typeof(DateTime)
                   || underlying == typeof(DateTimeOffset) || underlying == typeof(decimal)
                   || underlying == typeof(TimeSpan);
        }
    }
}