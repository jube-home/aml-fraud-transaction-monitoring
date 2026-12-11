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
using Jube.Dto.EntityAnalysisModelAbstractionCalculation;
using Jube.Dto.EntityAnalysisModelAbstractionRule;
using Jube.Dto.EntityAnalysisModelActivationRule;
using Jube.Dto.EntityAnalysisModelDictionary;
using Jube.Dto.EntityAnalysisModelGatewayRule;
using Jube.Dto.EntityAnalysisModelHttpAdaptation;
using Jube.Dto.EntityAnalysisModelInlineFunction;
using Jube.Dto.EntityAnalysisModelList;
using Jube.Dto.EntityAnalysisModelRequestXPath;
using Jube.Dto.EntityAnalysisModelReprocessingRule;
using Jube.Dto.EntityAnalysisModelSanction;
using Jube.Dto.EntityAnalysisModelTag;
using Jube.Dto.EntityAnalysisModelTtlCounter;
using Jube.Service.EntityAnalysisModelAbstractionCalculation;
using Jube.Service.EntityAnalysisModelAbstractionRule;
using Jube.Service.EntityAnalysisModelActivationRule;
using Jube.Service.EntityAnalysisModelDictionary;
using Jube.Service.EntityAnalysisModelGatewayRule;
using Jube.Service.EntityAnalysisModelHttpAdaptation;
using Jube.Service.EntityAnalysisModelInlineFunction;
using Jube.Service.EntityAnalysisModelList;
using Jube.Service.EntityAnalysisModelRequestXPath;
using Jube.Service.EntityAnalysisModelReprocessingRule;
using Jube.Service.EntityAnalysisModelSanction;
using Jube.Service.EntityAnalysisModelTag;
using Jube.Service.EntityAnalysisModelTtlCounter;

namespace Jube.Test.Audit.Features.Support
{
    internal static class ModelServiceRows
    {
        private const string Rule = "If (1 > 0) Then\n   Return True\nEnd If";
        private const string RuleJson = "{\"valid\":true,\"condition\":\"AND\",\"rules\":[]}";

        public static readonly IReadOnlyList<ModelServiceRow> All =
        [
            new("GatewayRule", typeof(EntityAnalysisModelGatewayRuleService), "EntityAnalysisModelGatewayRule",
                (m, n) => new EntityAnalysisModelGatewayRuleDto
                {
                    EntityAnalysisModelId = m.Id, Name = n, BuilderRuleScript = Rule, Json = RuleJson,
                    CoderRuleScript = "Return True", RuleScriptTypeId = 1, GatewaySample = 1,
                    MaxResponseElevation = 10, Priority = 0
                }),
            new("ActivationRule", typeof(EntityAnalysisModelActivationRuleService),
                "EntityAnalysisModelActivationRule", (m, n) => new EntityAnalysisModelActivationRuleDto
                {
                    EntityAnalysisModelId = m.Id, Name = n, BuilderRuleScript = Rule, Json = RuleJson,
                    CoderRuleScript = "Return True", RuleScriptTypeId = 1, ActivationSample = 1, Priority = 0
                }),
            new("AbstractionRule", typeof(EntityAnalysisModelAbstractionRuleService),
                "EntityAnalysisModelAbstractionRule", (m, n) => new EntityAnalysisModelAbstractionRuleDto
                {
                    EntityAnalysisModelId = m.Id, Name = n, BuilderRuleScript = Rule, Json = RuleJson,
                    CoderRuleScript = "Return True", RuleScriptTypeId = 1, Search = true, SearchKey = "IP",
                    SearchValue = 1, SearchInterval = "h", SearchFunctionTypeId = 1, Offset = false,
                    OffsetTypeId = 1, OffsetValue = 0
                }),
            new("AbstractionCalculation", typeof(EntityAnalysisModelAbstractionCalculationService),
                "EntityAnalysisModelAbstractionCalculation", (m, n) =>
                    new EntityAnalysisModelAbstractionCalculationDto
                    {
                        EntityAnalysisModelId = m.Id, Name = n, FunctionScript = "Return 1"
                    }),
            new("Dictionary", typeof(EntityAnalysisModelDictionaryService), "EntityAnalysisModelDictionary",
                (m, n) => new EntityAnalysisModelDictionaryDto
                {
                    EntityAnalysisModelGuid = m.Guid, Name = n, DataName = "AccountId"
                }),
            new("List", typeof(EntityAnalysisModelListService), "EntityAnalysisModelList",
                (m, n) => new EntityAnalysisModelListDto { EntityAnalysisModelGuid = m.Guid, Name = n }),
            new("Sanction", typeof(EntityAnalysisModelSanctionService), "EntityAnalysisModelSanction",
                (m, n) => new EntityAnalysisModelSanctionDto
                {
                    EntityAnalysisModelId = m.Id, Name = n, MultipartStringDataName = "JoinedName", Distance = 2,
                    CacheInterval = 'h', CacheValue = 1, AggregationTypeId = 2, MaxDistanceRatio = 0.3,
                    MaxCoverageRatio = 2.0
                }),
            new("Tag", typeof(EntityAnalysisModelTagService), "EntityAnalysisModelTag",
                (m, n) => new EntityAnalysisModelTagDto { EntityAnalysisModelId = m.Id, Name = n }),
            new("TtlCounter", typeof(EntityAnalysisModelTtlCounterService), "EntityAnalysisModelTtlCounter",
                (m, n) => new EntityAnalysisModelTtlCounterDto
                {
                    EntityAnalysisModelId = m.Id, Name = n, TtlCounterDataName = "AccountId",
                    TtlCounterInterval = "h", TtlCounterValue = 1, ResolutionInterval = "n",
                    EnableLiveForever = false, EnableSum = false
                }, VersionHasGuid: false),
            new("HttpAdaptation", typeof(EntityAnalysisModelHttpAdaptationService),
                "EntityAnalysisModelHttpAdaptation", (m, n) => new EntityAnalysisModelHttpAdaptationDto
                {
                    EntityAnalysisModelId = m.Id, Name = n, HttpEndpoint = "/api/invoke/ExampleFraudScoreLocalEndpoint",
                    Priority = 0
                }),
            new("InlineFunction", typeof(EntityAnalysisModelInlineFunctionService),
                "EntityAnalysisModelInlineFunction", (m, n) => new EntityAnalysisModelInlineFunctionDto
                {
                    EntityAnalysisModelId = m.Id, Name = n, ReturnDataTypeId = 1, FunctionScript = "Return \"x\"",
                    EncryptionId = 0
                }),
            new("RequestXPath", typeof(EntityAnalysisModelRequestXPathService), "EntityAnalysisModelRequestXpath",
                (m, n) => new EntityAnalysisModelRequestXPathDto
                {
                    EntityAnalysisModelId = m.Id, Name = n, DataTypeId = 1, XPath = "$.IP", DefaultValue = "Empty",
                    EncryptionId = 0, SearchKeyTtlInterval = "h", SearchKeyTtlIntervalValue = 1,
                    SearchKeyFetchLimit = 100, SearchKeyCacheInterval = "h", SearchKeyCacheValue = 1,
                    SearchKeyCacheFetchLimit = 100000, SearchKeyCacheTtlInterval = "h", SearchKeyCacheTtlValue = 1
                }),
            new("ReprocessingRule", typeof(EntityAnalysisModelReprocessingRuleService),
                "EntityAnalysisModelReprocessingRule", (m, n) => new EntityAnalysisModelReprocessingRuleDto
                {
                    EntityAnalysisModelId = m.Id, Name = n, Priority = 1, BuilderRuleScript = Rule, Json = RuleJson,
                    CoderRuleScript = "Return True", RuleScriptTypeId = 1, ReprocessingSample = 100,
                    ReprocessingValue = 1, ReprocessingInterval = "d"
                }, Versioned: false)
        ];

        public static ModelServiceRow Of(string label)
        {
            return All.Single(s => s.Label == label);
        }

        public static IEnumerable<object[]> VersionedLabels()
        {
            return All.Where(s => s.Versioned).Select(s => new object[] { s.Label });
        }

        public static IEnumerable<object[]> GuidLabels()
        {
            return All.Where(s => s.Label != "ReprocessingRule").Select(s => new object[] { s.Label });
        }

        public static IEnumerable<object[]> LabelsThatHideDeletedRows()
        {
            return All.Where(s => s.Label != "Dictionary" && s.Label != "List")
                .Select(s => new object[] { s.Label });
        }

        public static IEnumerable<object[]> Labels()
        {
            return All.Select(s => new object[] { s.Label });
        }
    }
}
