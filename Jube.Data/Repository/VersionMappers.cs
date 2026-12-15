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
using Jube.Data.Poco;

namespace Jube.Data.Repository
{
    internal static class VersionMappers
    {
        private static readonly Dictionary<(Type Entity, Type Version), Delegate> toVersionByPair = new()
        {
            [(typeof(AskJoobyAnalyticsInstance), typeof(AskJoobyAnalyticsInstanceVersion))] =
                (Func<AskJoobyAnalyticsInstance, AskJoobyAnalyticsInstanceVersion>)
                AskJoobyAnalyticsInstanceVersionMapper.ToVersion,
            [(typeof(EntityAnalysisModel), typeof(EntityAnalysisModelVersion))] =
                (Func<EntityAnalysisModel, EntityAnalysisModelVersion>)EntityAnalysisModelVersionMapper.ToVersion,
            [(typeof(EntityAnalysisModelAbstractionCalculation), typeof(EntityAnalysisModelAbstractionCalculationVersion))] =
                (Func<EntityAnalysisModelAbstractionCalculation, EntityAnalysisModelAbstractionCalculationVersion>)
                EntityAnalysisModelAbstractionCalculationVersionMapper.ToVersion,
            [(typeof(EntityAnalysisModelAbstractionRule), typeof(EntityAnalysisModelAbstractionRuleVersion))] =
                (Func<EntityAnalysisModelAbstractionRule, EntityAnalysisModelAbstractionRuleVersion>)
                EntityAnalysisModelAbstractionRuleVersionMapper.ToVersion,
            [(typeof(EntityAnalysisModelActivationRule), typeof(EntityAnalysisModelActivationRuleVersion))] =
                (Func<EntityAnalysisModelActivationRule, EntityAnalysisModelActivationRuleVersion>)
                EntityAnalysisModelActivationRuleVersionMapper.ToVersion,
            [(typeof(EntityAnalysisModelActivationRuleOverride), typeof(EntityAnalysisModelActivationRuleOverrideVersion))] =
                (Func<EntityAnalysisModelActivationRuleOverride, EntityAnalysisModelActivationRuleOverrideVersion>)
                EntityAnalysisModelActivationRuleOverrideVersionMapper.ToVersion,
            [(typeof(EntityAnalysisModelDictionary), typeof(EntityAnalysisModelDictionaryVersion))] =
                (Func<EntityAnalysisModelDictionary, EntityAnalysisModelDictionaryVersion>)
                EntityAnalysisModelDictionaryVersionMapper.ToVersion,
            [(typeof(EntityAnalysisModelDictionaryKvp), typeof(EntityAnalysisModelDictionaryKvpVersion))] =
                (Func<EntityAnalysisModelDictionaryKvp, EntityAnalysisModelDictionaryKvpVersion>)
                EntityAnalysisModelDictionaryKvpVersionMapper.ToVersion,
            [(typeof(EntityAnalysisModelGatewayRule), typeof(EntityAnalysisModelGatewayRuleVersion))] =
                (Func<EntityAnalysisModelGatewayRule, EntityAnalysisModelGatewayRuleVersion>)
                EntityAnalysisModelGatewayRuleVersionMapper.ToVersion,
            [(typeof(EntityAnalysisModelGraphRecall), typeof(EntityAnalysisModelGraphRecallVersion))] =
                (Func<EntityAnalysisModelGraphRecall, EntityAnalysisModelGraphRecallVersion>)
                EntityAnalysisModelGraphRecallVersionMapper.ToVersion,
            [(typeof(EntityAnalysisModelHttpAdaptation), typeof(EntityAnalysisModelHttpAdaptationVersion))] =
                (Func<EntityAnalysisModelHttpAdaptation, EntityAnalysisModelHttpAdaptationVersion>)
                EntityAnalysisModelHttpAdaptationVersionMapper.ToVersion,
            [(typeof(EntityAnalysisModelReleaseHook), typeof(EntityAnalysisModelReleaseHookVersion))] =
                (Func<EntityAnalysisModelReleaseHook, EntityAnalysisModelReleaseHookVersion>)
                EntityAnalysisModelReleaseHookVersionMapper.ToVersion,
            [(typeof(EntityAnalysisModelHoldDecision), typeof(EntityAnalysisModelHoldDecisionVersion))] =
                (Func<EntityAnalysisModelHoldDecision, EntityAnalysisModelHoldDecisionVersion>)
                EntityAnalysisModelHoldDecisionVersionMapper.ToVersion,
            [(typeof(EntityAnalysisModelInlineFunction), typeof(EntityAnalysisModelInlineFunctionVersion))] =
                (Func<EntityAnalysisModelInlineFunction, EntityAnalysisModelInlineFunctionVersion>)
                EntityAnalysisModelInlineFunctionVersionMapper.ToVersion,
            [(typeof(EntityAnalysisModelInlineScript), typeof(EntityAnalysisModelInlineScriptVersion))] =
                (Func<EntityAnalysisModelInlineScript, EntityAnalysisModelInlineScriptVersion>)
                EntityAnalysisModelInlineScriptVersionMapper.ToVersion,
            [(typeof(EntityAnalysisModelList), typeof(EntityAnalysisModelListVersion))] =
                (Func<EntityAnalysisModelList, EntityAnalysisModelListVersion>)EntityAnalysisModelListVersionMapper
                    .ToVersion,
            [(typeof(EntityAnalysisModelListValue), typeof(EntityAnalysisModelListValueVersion))] =
                (Func<EntityAnalysisModelListValue, EntityAnalysisModelListValueVersion>)
                EntityAnalysisModelListValueVersionMapper.ToVersion,
            [(typeof(EntityAnalysisModelOverride), typeof(EntityAnalysisModelOverrideVersion))] =
                (Func<EntityAnalysisModelOverride, EntityAnalysisModelOverrideVersion>)
                EntityAnalysisModelOverrideVersionMapper.ToVersion,
            [(typeof(EntityAnalysisModelRequestXpath), typeof(EntityAnalysisModelRequestXpathVersion))] =
                (Func<EntityAnalysisModelRequestXpath, EntityAnalysisModelRequestXpathVersion>)
                EntityAnalysisModelRequestXpathVersionMapper.ToVersion,
            [(typeof(EntityAnalysisModelResponseElevationRange), typeof(EntityAnalysisModelResponseElevationRangeVersion))] =
                (Func<EntityAnalysisModelResponseElevationRange, EntityAnalysisModelResponseElevationRangeVersion>)
                EntityAnalysisModelResponseElevationRangeVersionMapper.ToVersion,
            [(typeof(EntityAnalysisModelSanction), typeof(EntityAnalysisModelSanctionVersion))] =
                (Func<EntityAnalysisModelSanction, EntityAnalysisModelSanctionVersion>)
                EntityAnalysisModelSanctionVersionMapper.ToVersion,
            [(typeof(EntityAnalysisModelSvirfd), typeof(EntityAnalysisModelSvirfdVersion))] =
                (Func<EntityAnalysisModelSvirfd, EntityAnalysisModelSvirfdVersion>)
                EntityAnalysisModelSvirfdVersionMapper.ToVersion,
            [(typeof(EntityAnalysisModelTag), typeof(EntityAnalysisModelTagVersion))] =
                (Func<EntityAnalysisModelTag, EntityAnalysisModelTagVersion>)EntityAnalysisModelTagVersionMapper
                    .ToVersion,
            [(typeof(EntityAnalysisModelTtlCounter), typeof(EntityAnalysisModelTtlCounterVersion))] =
                (Func<EntityAnalysisModelTtlCounter, EntityAnalysisModelTtlCounterVersion>)
                EntityAnalysisModelTtlCounterVersionMapper.ToVersion,
            [(typeof(ExhaustiveSearchInstance), typeof(ExhaustiveSearchInstanceVersion))] =
                (Func<ExhaustiveSearchInstance, ExhaustiveSearchInstanceVersion>)ExhaustiveSearchInstanceVersionMapper
                    .ToVersion
        };

        private static readonly Dictionary<(Type Entity, Type Version), Delegate> toEntityByPair = new()
        {
            [(typeof(AskJoobyAnalyticsInstance), typeof(AskJoobyAnalyticsInstanceVersion))] =
                (Func<AskJoobyAnalyticsInstanceVersion, AskJoobyAnalyticsInstance>)
                AskJoobyAnalyticsInstanceVersionMapper.ToEntity,
            [(typeof(EntityAnalysisModel), typeof(EntityAnalysisModelVersion))] =
                (Func<EntityAnalysisModelVersion, EntityAnalysisModel>)EntityAnalysisModelVersionMapper.ToEntity,
            [(typeof(EntityAnalysisModelAbstractionCalculation), typeof(EntityAnalysisModelAbstractionCalculationVersion))] =
                (Func<EntityAnalysisModelAbstractionCalculationVersion, EntityAnalysisModelAbstractionCalculation>)
                EntityAnalysisModelAbstractionCalculationVersionMapper.ToEntity,
            [(typeof(EntityAnalysisModelAbstractionRule), typeof(EntityAnalysisModelAbstractionRuleVersion))] =
                (Func<EntityAnalysisModelAbstractionRuleVersion, EntityAnalysisModelAbstractionRule>)
                EntityAnalysisModelAbstractionRuleVersionMapper.ToEntity,
            [(typeof(EntityAnalysisModelActivationRule), typeof(EntityAnalysisModelActivationRuleVersion))] =
                (Func<EntityAnalysisModelActivationRuleVersion, EntityAnalysisModelActivationRule>)
                EntityAnalysisModelActivationRuleVersionMapper.ToEntity,
            [(typeof(EntityAnalysisModelActivationRuleOverride), typeof(EntityAnalysisModelActivationRuleOverrideVersion))] =
                (Func<EntityAnalysisModelActivationRuleOverrideVersion, EntityAnalysisModelActivationRuleOverride>)
                EntityAnalysisModelActivationRuleOverrideVersionMapper.ToEntity,
            [(typeof(EntityAnalysisModelDictionary), typeof(EntityAnalysisModelDictionaryVersion))] =
                (Func<EntityAnalysisModelDictionaryVersion, EntityAnalysisModelDictionary>)
                EntityAnalysisModelDictionaryVersionMapper.ToEntity,
            [(typeof(EntityAnalysisModelDictionaryKvp), typeof(EntityAnalysisModelDictionaryKvpVersion))] =
                (Func<EntityAnalysisModelDictionaryKvpVersion, EntityAnalysisModelDictionaryKvp>)
                EntityAnalysisModelDictionaryKvpVersionMapper.ToEntity,
            [(typeof(EntityAnalysisModelGatewayRule), typeof(EntityAnalysisModelGatewayRuleVersion))] =
                (Func<EntityAnalysisModelGatewayRuleVersion, EntityAnalysisModelGatewayRule>)
                EntityAnalysisModelGatewayRuleVersionMapper.ToEntity,
            [(typeof(EntityAnalysisModelGraphRecall), typeof(EntityAnalysisModelGraphRecallVersion))] =
                (Func<EntityAnalysisModelGraphRecallVersion, EntityAnalysisModelGraphRecall>)
                EntityAnalysisModelGraphRecallVersionMapper.ToEntity,
            [(typeof(EntityAnalysisModelHttpAdaptation), typeof(EntityAnalysisModelHttpAdaptationVersion))] =
                (Func<EntityAnalysisModelHttpAdaptationVersion, EntityAnalysisModelHttpAdaptation>)
                EntityAnalysisModelHttpAdaptationVersionMapper.ToEntity,
            [(typeof(EntityAnalysisModelReleaseHook), typeof(EntityAnalysisModelReleaseHookVersion))] =
                (Func<EntityAnalysisModelReleaseHookVersion, EntityAnalysisModelReleaseHook>)
                EntityAnalysisModelReleaseHookVersionMapper.ToEntity,
            [(typeof(EntityAnalysisModelHoldDecision), typeof(EntityAnalysisModelHoldDecisionVersion))] =
                (Func<EntityAnalysisModelHoldDecisionVersion, EntityAnalysisModelHoldDecision>)
                EntityAnalysisModelHoldDecisionVersionMapper.ToEntity,
            [(typeof(EntityAnalysisModelInlineFunction), typeof(EntityAnalysisModelInlineFunctionVersion))] =
                (Func<EntityAnalysisModelInlineFunctionVersion, EntityAnalysisModelInlineFunction>)
                EntityAnalysisModelInlineFunctionVersionMapper.ToEntity,
            [(typeof(EntityAnalysisModelInlineScript), typeof(EntityAnalysisModelInlineScriptVersion))] =
                (Func<EntityAnalysisModelInlineScriptVersion, EntityAnalysisModelInlineScript>)
                EntityAnalysisModelInlineScriptVersionMapper.ToEntity,
            [(typeof(EntityAnalysisModelList), typeof(EntityAnalysisModelListVersion))] =
                (Func<EntityAnalysisModelListVersion, EntityAnalysisModelList>)EntityAnalysisModelListVersionMapper
                    .ToEntity,
            [(typeof(EntityAnalysisModelListValue), typeof(EntityAnalysisModelListValueVersion))] =
                (Func<EntityAnalysisModelListValueVersion, EntityAnalysisModelListValue>)
                EntityAnalysisModelListValueVersionMapper.ToEntity,
            [(typeof(EntityAnalysisModelOverride), typeof(EntityAnalysisModelOverrideVersion))] =
                (Func<EntityAnalysisModelOverrideVersion, EntityAnalysisModelOverride>)
                EntityAnalysisModelOverrideVersionMapper.ToEntity,
            [(typeof(EntityAnalysisModelRequestXpath), typeof(EntityAnalysisModelRequestXpathVersion))] =
                (Func<EntityAnalysisModelRequestXpathVersion, EntityAnalysisModelRequestXpath>)
                EntityAnalysisModelRequestXpathVersionMapper.ToEntity,
            [(typeof(EntityAnalysisModelResponseElevationRange), typeof(EntityAnalysisModelResponseElevationRangeVersion))] =
                (Func<EntityAnalysisModelResponseElevationRangeVersion, EntityAnalysisModelResponseElevationRange>)
                EntityAnalysisModelResponseElevationRangeVersionMapper.ToEntity,
            [(typeof(EntityAnalysisModelSanction), typeof(EntityAnalysisModelSanctionVersion))] =
                (Func<EntityAnalysisModelSanctionVersion, EntityAnalysisModelSanction>)
                EntityAnalysisModelSanctionVersionMapper.ToEntity,
            [(typeof(EntityAnalysisModelSvirfd), typeof(EntityAnalysisModelSvirfdVersion))] =
                (Func<EntityAnalysisModelSvirfdVersion, EntityAnalysisModelSvirfd>)
                EntityAnalysisModelSvirfdVersionMapper.ToEntity,
            [(typeof(EntityAnalysisModelTag), typeof(EntityAnalysisModelTagVersion))] =
                (Func<EntityAnalysisModelTagVersion, EntityAnalysisModelTag>)EntityAnalysisModelTagVersionMapper
                    .ToEntity,
            [(typeof(EntityAnalysisModelTtlCounter), typeof(EntityAnalysisModelTtlCounterVersion))] =
                (Func<EntityAnalysisModelTtlCounterVersion, EntityAnalysisModelTtlCounter>)
                EntityAnalysisModelTtlCounterVersionMapper.ToEntity,
            [(typeof(ExhaustiveSearchInstance), typeof(ExhaustiveSearchInstanceVersion))] =
                (Func<ExhaustiveSearchInstanceVersion, ExhaustiveSearchInstance>)ExhaustiveSearchInstanceVersionMapper
                    .ToEntity
        };

        public static TVersion ToVersion<TEntity, TVersion>(TEntity entity)
        {
            return ((Func<TEntity, TVersion>)Resolve(toVersionByPair, typeof(TEntity), typeof(TVersion)))(entity);
        }

        public static TEntity ToEntity<TEntity, TVersion>(TVersion version)
        {
            return ((Func<TVersion, TEntity>)Resolve(toEntityByPair, typeof(TEntity), typeof(TVersion)))(version);
        }

        public static bool IsRegistered(Type entity, Type version)
        {
            return toVersionByPair.ContainsKey((entity, version)) && toEntityByPair.ContainsKey((entity, version));
        }

        private static Delegate Resolve(Dictionary<(Type Entity, Type Version), Delegate> pairs, Type entity,
            Type version)
        {
            return pairs.TryGetValue((entity, version), out var mapper)
                ? mapper
                : throw new InvalidOperationException(
                    string.Concat("No version mapper is registered for ", entity.Name, " and ", version.Name));
        }
    }
}