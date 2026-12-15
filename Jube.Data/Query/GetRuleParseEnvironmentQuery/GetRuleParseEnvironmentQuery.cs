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
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Jube.Data.Context;
using Jube.Data.Helpers;
using Jube.Data.Query.Models;
using Jube.Data.Repository;

namespace Jube.Data.Query.GetRuleParseEnvironmentQuery
{
    public class GetRuleParseEnvironmentQuery(DbContext dbContext, int tenantRegistryId)
    {
        public async Task<RuleParseEnvironmentDto> ExecuteAsync(int entityAnalysisModelId, int ruleParseType,
            CancellationToken token = default)
        {
            var environment = new RuleParseEnvironmentDto
            {
                Tokens =
                [
                    .. (await new RuleScriptTokenRepository(dbContext).GetAsync(token).ConfigureAwait(false))
                    .Select(s => s.Token)
                ],
                RequestXPaths = await RequestXPathsAsync(entityAnalysisModelId, token).ConfigureAwait(false),
                InlineScriptProperties = await InlineScriptPropertiesAsync(entityAnalysisModelId, token)
                    .ConfigureAwait(false),
                InlineFunctions = await InlineFunctionsAsync(entityAnalysisModelId, token).ConfigureAwait(false),
                Lists =
                [
                    .. (await new EntityAnalysisModelListRepository(dbContext, tenantRegistryId)
                        .GetByEntityAnalysisModelIdOrderByIdAsync(entityAnalysisModelId, token).ConfigureAwait(false))
                    .Select(s => s.Name)
                ],
                Dictionaries =
                [
                    .. (await new EntityAnalysisModelDictionaryRepository(dbContext, tenantRegistryId)
                        .GetByEntityAnalysisModelIdOrderByIdAsync(entityAnalysisModelId, token).ConfigureAwait(false))
                    .Select(s => s.Name)
                ]
            };

            if (ruleParseType > 3)
            {
                environment.TtlCounters =
                [
                    .. (await new EntityAnalysisModelTtlCounterRepository(dbContext,
                            tenantRegistryId)
                        .GetByEntityAnalysisModelIdOrderByIdAsync(entityAnalysisModelId, token: token)
                        .ConfigureAwait(false))
                    .Select(s => s.Name)
                ];
                environment.AbstractionRules =
                [
                    .. (await new EntityAnalysisModelAbstractionRuleRepository(dbContext,
                            tenantRegistryId)
                        .GetByEntityAnalysisModelIdOrderByIdDescAsync(entityAnalysisModelId, token: token)
                        .ConfigureAwait(false))
                    .Select(s => s.Name)
                ];
                environment.Sanctions =
                [
                    .. (await new EntityAnalysisModelSanctionRepository(dbContext, tenantRegistryId)
                        .GetByEntityAnalysisModelIdOrderByIdAsync(entityAnalysisModelId, token: token)
                        .ConfigureAwait(false))
                    .Select(s => s.Name)
                ];
            }

            if (ruleParseType <= 4)
            {
                return environment;
            }

            environment.AbstractionCalculations =
            [
                .. (await new EntityAnalysisModelAbstractionCalculationRepository(
                        dbContext, tenantRegistryId)
                    .GetByEntityAnalysisModelIdOrderByIdDescAsync(entityAnalysisModelId, token: token)
                    .ConfigureAwait(false))
                .Select(s => s.Name)
            ];
            environment.HttpAdaptations =
            [
                .. (await new EntityAnalysisModelHttpAdaptationRepository(dbContext,
                        tenantRegistryId)
                    .GetByEntityAnalysisModelIdOrderByIdAsync(entityAnalysisModelId, token: token)
                    .ConfigureAwait(false))
                .Select(s => s.Name)
            ];
            environment.ExhaustiveAdaptations =
            [
                .. (await new ExhaustiveSearchInstanceRepository(dbContext,
                        tenantRegistryId)
                    .GetByEntityAnalysisModelIdOrderByIdAsync(entityAnalysisModelId, token: token)
                    .ConfigureAwait(false))
                .Select(s => s.Name)
            ];

            environment.AdvancedAnalyticsAdaptations =
            [
                .. (await new AskJoobyAnalyticsTrainedModelRepository(
                        dbContext, tenantRegistryId, string.Empty)
                    .GetByEntityAnalysisModelIdOrderByIdActiveOnlyAsync(entityAnalysisModelId, token)
                    .ConfigureAwait(false))
                .Select(s => s.Name)
            ];

            environment.ThresholdBreaches =
            [
                .. (await new GetModelMonitoringThresholdsQuery.GetModelMonitoringThresholdsQuery(dbContext)
                    .ExecuteAsync(tenantRegistryId, entityAnalysisModelId, token).ConfigureAwait(false))
                .Select(s => s.ScoreName).Distinct()
            ];

            environment.ActivationRules =
            [
                .. (await new EntityAnalysisModelActivationRuleRepository(dbContext,
                        tenantRegistryId)
                    .GetByEntityAnalysisModelIdOrderByIdDescAsync(entityAnalysisModelId, token)
                    .ConfigureAwait(false))
                .Select(s => s.Name)
            ];

            environment.Graph =
            [
                .. (await new EntityAnalysisModelGraphRecallRepository(dbContext, tenantRegistryId)
                    .GetByEntityAnalysisModelIdOrderByIdAsync(entityAnalysisModelId, token).ConfigureAwait(false))
                .Select(s => s.Name)
            ];

            environment.Svirfd =
            [
                .. (await new EntityAnalysisModelSvirfdRepository(dbContext, tenantRegistryId)
                    .GetByEntityAnalysisModelIdOrderByIdAsync(entityAnalysisModelId, token).ConfigureAwait(false))
                .Select(s => s.Name)
            ];

            return environment;
        }

        private async Task<Dictionary<string, RuleParseEnvironmentRequestXPathDto>> RequestXPathsAsync(
            int entityAnalysisModelId,
            CancellationToken token)
        {
            var values = new Dictionary<string, RuleParseEnvironmentRequestXPathDto>();

            foreach (var xPath in await new EntityAnalysisModelRequestXpathRepository(dbContext, tenantRegistryId)
                         .GetByEntityAnalysisModelIdOrderByIdAsync(entityAnalysisModelId, token: token)
                         .ConfigureAwait(false))
            {
                values.TryAdd(xPath.Name, new RuleParseEnvironmentRequestXPathDto
                {
                    DataTypeId = xPath.DataTypeId ?? 1,
                    DefaultValue = xPath.DefaultValue,
                    Cache = xPath.Cache == 1
                });
            }

            return values;
        }

        private async Task<Dictionary<string, int>> InlineScriptPropertiesAsync(int entityAnalysisModelId,
            CancellationToken token)
        {
            var values = new Dictionary<string, int>();

            var modelInlineScripts = await new EntityAnalysisModelInlineScriptRepository(dbContext, tenantRegistryId)
                .GetByEntityAnalysisModelIdOrderByIdAsync(entityAnalysisModelId, token: token).ConfigureAwait(false);

            var inlineScriptRepository = new EntityAnalysisInlineScriptRepository(dbContext);

            foreach (var modelInlineScript in modelInlineScripts)
            {
                if (!modelInlineScript.EntityAnalysisInlineScriptId.HasValue)
                {
                    continue;
                }

                var inlineScript = await inlineScriptRepository
                    .GetByIdAsync(modelInlineScript.EntityAnalysisInlineScriptId.Value, token)
                    .ConfigureAwait(false);

                foreach (var publicProperty in SyntaxTreeHelpers.GetPublicProperties(inlineScript.Code,
                             inlineScript.LanguageId == 2))
                {
                    values.TryAdd(publicProperty.Key, publicProperty.Value.DataTypeId);
                }
            }

            return values;
        }

        private async Task<Dictionary<string, int>> InlineFunctionsAsync(int entityAnalysisModelId,
            CancellationToken token)
        {
            var values = new Dictionary<string, int>();

            var functions = await new EntityAnalysisModelInlineFunctionRepository(dbContext, tenantRegistryId)
                .GetByEntityAnalysisModelIdOrderByIdAsync(entityAnalysisModelId, token: token).ConfigureAwait(false);

            foreach (var function in functions)
            {
                if (function.ReturnDataTypeId != null)
                {
                    values.TryAdd(function.Name, function.ReturnDataTypeId.Value);
                }
            }

            return values;
        }
    }
}