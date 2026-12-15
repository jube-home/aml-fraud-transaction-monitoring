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

using Jube.Svirfd;

namespace Jube.Data.Query.GetEntityAnalysisModelFieldByEntityAnalysisModelIdParseTypeIdQuery
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Analytics.Datasets;
    using GraphRecallProtocol;
    using Context;
    using Helpers;
    using Poco;
    using Repository;

    public class GetEntityAnalysisModelFieldByEntityAnalysisModelIdParseTypeIdQuery
    {
        private readonly DbContext dbContext;
        private readonly int tenantRegistryId;

        public GetEntityAnalysisModelFieldByEntityAnalysisModelIdParseTypeIdQuery(DbContext dbContext, string userName)
        {
            this.dbContext = dbContext;

            tenantRegistryId = this.dbContext.UserInTenant.Where(w => w.User == userName)
                .Select(s => s.TenantRegistryId).FirstOrDefault();
        }

        public GetEntityAnalysisModelFieldByEntityAnalysisModelIdParseTypeIdQuery(DbContext dbContext,
            int tenantRegistryId)
        {
            this.dbContext = dbContext;
            this.tenantRegistryId = tenantRegistryId;
        }

        public async Task<IEnumerable<GetEntityAnalysisModelFieldByEntityAnalysisModelIdParseTypeIdQueryDto>>
            ExecuteAsync(int entityAnalysisModelId, int parserTypeId, bool reporting,
                CancellationToken token = default)
        {
            var getModelFieldByParserTypeIdDtoList =
                new List<GetEntityAnalysisModelFieldByEntityAnalysisModelIdParseTypeIdQueryDto>();

            if (parserTypeId > 0)
            {
                var entityAnalysisModelRequestXPathRepository =
                    new EntityAnalysisModelRequestXpathRepository(dbContext, tenantRegistryId);

                IEnumerable<EntityAnalysisModelRequestXpath> entityAnalysisModelRequestXpaths;

                if (reporting || parserTypeId != 3)
                {
                    entityAnalysisModelRequestXpaths = await entityAnalysisModelRequestXPathRepository
                        .GetByEntityAnalysisModelIdOrderByNameAsync(entityAnalysisModelId, token).ConfigureAwait(false);

                    entityAnalysisModelRequestXpaths = entityAnalysisModelRequestXpaths.Where(w => w.Active == 1);
                }
                else
                {
                    entityAnalysisModelRequestXpaths = await entityAnalysisModelRequestXPathRepository
                        .GetByEntityAnalysisModelIdOrderByNameCacheOnlyAsync(entityAnalysisModelId, token)
                        .ConfigureAwait(false);

                    entityAnalysisModelRequestXpaths = entityAnalysisModelRequestXpaths.Where(w => w.Active == 1);
                }

                foreach (var entityAnalysisModelRequestXpath in entityAnalysisModelRequestXpaths)
                {
                    var getModelFieldByParserTypeIdDto =
                        new GetEntityAnalysisModelFieldByEntityAnalysisModelIdParseTypeIdQueryDto
                        {
                            Name = $"Payload.{entityAnalysisModelRequestXpath.Name}",
                            Value = $"Payload.{entityAnalysisModelRequestXpath.Name}",
                            ValueJsonPath = $"payload.{entityAnalysisModelRequestXpath.Name}",
                            Group = "Payload",
                            ProcessingTypeId = 1
                        };

                    switch (entityAnalysisModelRequestXpath.DataTypeId)
                    {
                        case 1:
                            getModelFieldByParserTypeIdDto.ValueSqlPath
                                = $"(\"Json\"-> 'payload' ->> '{SqlLiteral(entityAnalysisModelRequestXpath.Name)}')";

                            getModelFieldByParserTypeIdDto.JQueryBuilderDataType = "string";
                            getModelFieldByParserTypeIdDto.DataTypeId = 1;

                            break;
                        case 2:
                            getModelFieldByParserTypeIdDto.ValueSqlPath
                                = $"(\"Json\"-> 'payload' ->> '{SqlLiteral(entityAnalysisModelRequestXpath.Name)}')::int";

                            getModelFieldByParserTypeIdDto.JQueryBuilderDataType = "integer";
                            getModelFieldByParserTypeIdDto.DataTypeId = 2;

                            break;
                        case 3:
                            getModelFieldByParserTypeIdDto.ValueSqlPath
                                = $"(\"Json\"-> 'payload' ->> '{SqlLiteral(entityAnalysisModelRequestXpath.Name)}')::double precision";

                            getModelFieldByParserTypeIdDto.JQueryBuilderDataType = "double";
                            getModelFieldByParserTypeIdDto.DataTypeId = 3;

                            break;
                        case 4:
                            getModelFieldByParserTypeIdDto.ValueSqlPath
                                = $"(\"Json\"-> 'payload' ->> '{SqlLiteral(entityAnalysisModelRequestXpath.Name)}')::timestamp";

                            getModelFieldByParserTypeIdDto.DataTypeId = 4;
                            getModelFieldByParserTypeIdDto.JQueryBuilderDataType = "datetime";

                            break;
                        case 5:
                            getModelFieldByParserTypeIdDto.ValueSqlPath
                                = $"(\"Json\"-> 'payload' ->> '{SqlLiteral(entityAnalysisModelRequestXpath.Name)}')::boolean";

                            getModelFieldByParserTypeIdDto.DataTypeId = 5;
                            getModelFieldByParserTypeIdDto.JQueryBuilderDataType = "boolean";

                            break;
                        case 6:
                            getModelFieldByParserTypeIdDto.ValueSqlPath
                                = $"(\"Json\"-> 'payload' ->> '{SqlLiteral(entityAnalysisModelRequestXpath.Name)}')::double precision";

                            getModelFieldByParserTypeIdDto.DataTypeId = 6;
                            getModelFieldByParserTypeIdDto.JQueryBuilderDataType = "double";

                            break;
                        case 7:
                            getModelFieldByParserTypeIdDto.ValueSqlPath
                                = $"(\"Json\"-> 'payload' ->> '{SqlLiteral(entityAnalysisModelRequestXpath.Name)}')::double precision";

                            getModelFieldByParserTypeIdDto.DataTypeId = 7;
                            getModelFieldByParserTypeIdDto.JQueryBuilderDataType = "double";

                            break;
                        case 8:
                            getModelFieldByParserTypeIdDto.ValueSqlPath
                                = $"(\"Json\"-> 'payload' ->> '{SqlLiteral(entityAnalysisModelRequestXpath.Name)}')";

                            getModelFieldByParserTypeIdDto.JQueryBuilderDataType = "string";
                            getModelFieldByParserTypeIdDto.DataTypeId = 8;

                            break;
                    }

                    if (entityAnalysisModelRequestXpath.DataTypeId != null)
                    {
                        getModelFieldByParserTypeIdDto.DataTypeId = entityAnalysisModelRequestXpath.DataTypeId.Value;
                    }

                    getModelFieldByParserTypeIdDtoList.Add(getModelFieldByParserTypeIdDto);
                }

                var entityAnalysisModelInlineScriptRepository =
                    new EntityAnalysisModelInlineScriptRepository(dbContext, tenantRegistryId);

                var entityAnalysisModelInlineScripts = await entityAnalysisModelInlineScriptRepository
                    .GetByEntityAnalysisModelIdOrderByNameAsync(entityAnalysisModelId, token).ConfigureAwait(false);

                entityAnalysisModelInlineScripts = entityAnalysisModelInlineScripts.Where(w => w.Active == 1);
                var entityAnalysisInlineScriptRepository = new EntityAnalysisInlineScriptRepository(dbContext);

                foreach (var entityAnalysisModelInlineScript in entityAnalysisModelInlineScripts)
                {
                    if (!entityAnalysisModelInlineScript.EntityAnalysisInlineScriptId.HasValue)
                    {
                        continue;
                    }

                    var entityAnalysisInlineScript =
                        await entityAnalysisInlineScriptRepository.GetByIdAsync(
                            entityAnalysisModelInlineScript.EntityAnalysisInlineScriptId.Value, token);

                    var publicPropertyDeclarations = GetPublicPropertyDeclarationSyntax(entityAnalysisInlineScript.Code,
                        entityAnalysisInlineScript.LanguageId == 2);

                    getModelFieldByParserTypeIdDtoList.AddRange(publicPropertyDeclarations);
                }

                var entityAnalysisModelInlineFunctionRepository =
                    new EntityAnalysisModelInlineFunctionRepository(dbContext, tenantRegistryId);

                var entityAnalysisModelInlineFunctions = await entityAnalysisModelInlineFunctionRepository
                    .GetByEntityAnalysisModelIdOrderByNameAsync(entityAnalysisModelId, token).ConfigureAwait(false);

                entityAnalysisModelInlineFunctions = entityAnalysisModelInlineFunctions.Where(w => w.Active == 1);

                foreach (var entityAnalysisModelInlineFunction in entityAnalysisModelInlineFunctions)
                {
                    var getModelFieldByParserTypeIdDto =
                        new GetEntityAnalysisModelFieldByEntityAnalysisModelIdParseTypeIdQueryDto
                        {
                            Name = $"Payload.{entityAnalysisModelInlineFunction.Name}",
                            Value = $"Payload.{entityAnalysisModelInlineFunction.Name}",
                            ValueJsonPath = $"payload.{entityAnalysisModelInlineFunction.Name}",
                            Group = "Payload",
                            ProcessingTypeId = 1
                        };

                    switch (entityAnalysisModelInlineFunction.ReturnDataTypeId)
                    {
                        case 1:
                            getModelFieldByParserTypeIdDto.ValueSqlPath
                                = $"(\"Json\"-> 'payload' ->> '{SqlLiteral(entityAnalysisModelInlineFunction.Name)}')";

                            getModelFieldByParserTypeIdDto.JQueryBuilderDataType = "string";
                            getModelFieldByParserTypeIdDto.DataTypeId = 1;

                            break;
                        case 2:
                            getModelFieldByParserTypeIdDto.ValueSqlPath
                                = $"(\"Json\"-> 'payload' ->> '{SqlLiteral(entityAnalysisModelInlineFunction.Name)}')::int";

                            getModelFieldByParserTypeIdDto.JQueryBuilderDataType = "integer";
                            getModelFieldByParserTypeIdDto.DataTypeId = 2;

                            break;
                        case 3:
                            getModelFieldByParserTypeIdDto.ValueSqlPath
                                = $"(\"Json\"-> 'payload' ->> '{SqlLiteral(entityAnalysisModelInlineFunction.Name)}')::double precision";

                            getModelFieldByParserTypeIdDto.JQueryBuilderDataType = "double";
                            getModelFieldByParserTypeIdDto.DataTypeId = 3;

                            break;
                        case 4:
                            getModelFieldByParserTypeIdDto.ValueSqlPath
                                = $"(\"Json\"-> 'payload' ->> '{SqlLiteral(entityAnalysisModelInlineFunction.Name)}')::timestamp";

                            getModelFieldByParserTypeIdDto.DataTypeId = 4;
                            getModelFieldByParserTypeIdDto.JQueryBuilderDataType = "datetime";

                            break;
                        case 5:
                            getModelFieldByParserTypeIdDto.ValueSqlPath
                                = $"(\"Json\"-> 'payload' ->> '{SqlLiteral(entityAnalysisModelInlineFunction.Name)}')::boolean";

                            getModelFieldByParserTypeIdDto.DataTypeId = 5;
                            getModelFieldByParserTypeIdDto.JQueryBuilderDataType = "boolean";

                            break;
                        case 6:
                            getModelFieldByParserTypeIdDto.ValueSqlPath
                                = $"(\"Json\"-> 'payload' ->> '{SqlLiteral(entityAnalysisModelInlineFunction.Name)}')::double precision";

                            getModelFieldByParserTypeIdDto.DataTypeId = 6;
                            getModelFieldByParserTypeIdDto.JQueryBuilderDataType = "double";

                            break;
                        case 7:
                            getModelFieldByParserTypeIdDto.ValueSqlPath
                                = $"(\"Json\"-> 'payload' ->> '{SqlLiteral(entityAnalysisModelInlineFunction.Name)}')::double precision";

                            getModelFieldByParserTypeIdDto.DataTypeId = 7;
                            getModelFieldByParserTypeIdDto.JQueryBuilderDataType = "double";

                            break;
                    }

                    if (entityAnalysisModelInlineFunction.ReturnDataTypeId != null)
                    {
                        getModelFieldByParserTypeIdDto.DataTypeId =
                            entityAnalysisModelInlineFunction.ReturnDataTypeId.Value;
                    }

                    getModelFieldByParserTypeIdDtoList.Add(getModelFieldByParserTypeIdDto);
                }

                var entityAnalysisModelDictionaryRepository =
                    new EntityAnalysisModelDictionaryRepository(dbContext, tenantRegistryId);

                var entityAnalysisModelDictionaries = await entityAnalysisModelDictionaryRepository
                    .GetByEntityAnalysisModelIdOrderByNameAsync(entityAnalysisModelId, token).ConfigureAwait(false);

                entityAnalysisModelDictionaries = entityAnalysisModelDictionaries.Where(w => w.Active == 1);

                getModelFieldByParserTypeIdDtoList.AddRange(entityAnalysisModelDictionaries.Select(s =>
                    new GetEntityAnalysisModelFieldByEntityAnalysisModelIdParseTypeIdQueryDto
                    {
                        Name = $"Dictionary.{s.Name}",
                        Value = $"Dictionary.{s.Name}",
                        ValueJsonPath = $"kvp.{s.Name}",
                        ValueSqlPath = $"(\"Json\" -> 'dictionary' ->> '{SqlLiteral(s.Name)}')::double precision",
                        DataTypeId = 3,
                        JQueryBuilderDataType = "double",
                        Group = "Reference",
                        ProcessingTypeId = 2
                    }));
            }

            if (parserTypeId >= 3)
            {
                var entityAnalysisModelTtlCounterRepository =
                    new EntityAnalysisModelTtlCounterRepository(dbContext, tenantRegistryId);

                var entityAnalysisModelTtlCounters = await entityAnalysisModelTtlCounterRepository
                    .GetByEntityAnalysisModelIdOrderByNameAsync(entityAnalysisModelId, token).ConfigureAwait(false);

                entityAnalysisModelTtlCounters = entityAnalysisModelTtlCounters.Where(w => w.Active == 1);

                getModelFieldByParserTypeIdDtoList.AddRange(entityAnalysisModelTtlCounters.Select(s =>
                    new GetEntityAnalysisModelFieldByEntityAnalysisModelIdParseTypeIdQueryDto
                    {
                        Name = $"TTLCounter.{s.Name}",
                        Value = $"TTLCounter.{s.Name}",
                        ValueJsonPath = $"ttlCounter.{s.Name}",
                        ValueSqlPath = $"(\"Json\"-> 'ttlCounter' ->> '{SqlLiteral(s.Name)}')::double precision",
                        DataTypeId = 2,
                        JQueryBuilderDataType = "double",
                        Group = "TTLCounter",
                        ProcessingTypeId = 3
                    }));

                var entityAnalysisModelSanctionRepository =
                    new EntityAnalysisModelSanctionRepository(dbContext, tenantRegistryId);

                var entityAnalysisModelSanctions = await entityAnalysisModelSanctionRepository
                    .GetByEntityAnalysisModelIdOrderByNameAsync(entityAnalysisModelId, token).ConfigureAwait(false);

                entityAnalysisModelSanctions = entityAnalysisModelSanctions.Where(w => w.Active == 1);

                getModelFieldByParserTypeIdDtoList.AddRange(entityAnalysisModelSanctions.Select(s =>
                    new GetEntityAnalysisModelFieldByEntityAnalysisModelIdParseTypeIdQueryDto
                    {
                        Name = $"Sanction.{s.Name}",
                        Value = $"Sanction.{s.Name}",
                        ValueJsonPath = $"sanction.{s.Name}",
                        ValueSqlPath = $"(\"Json\"-> 'sanction' ->> '{SqlLiteral(s.Name)}')::double precision",
                        DataTypeId = 3,
                        JQueryBuilderDataType = "double",
                        Group = "Sanction",
                        ProcessingTypeId = 4
                    }));
            }

            if (parserTypeId >= 4)
            {
                var entityAnalysisModelAbstractionRuleRepository =
                    new EntityAnalysisModelAbstractionRuleRepository(dbContext, tenantRegistryId);

                var entityAnalysisModelAbstractionRules = await entityAnalysisModelAbstractionRuleRepository
                    .GetByEntityAnalysisModelIdOrderByNameDescAsync(entityAnalysisModelId, token).ConfigureAwait(false);

                entityAnalysisModelAbstractionRules = entityAnalysisModelAbstractionRules.Where(w => w.Active == 1);

                getModelFieldByParserTypeIdDtoList.AddRange(entityAnalysisModelAbstractionRules.Select(s =>
                    new GetEntityAnalysisModelFieldByEntityAnalysisModelIdParseTypeIdQueryDto
                    {
                        Name = $"Abstraction.{s.Name}",
                        Value = $"Abstraction.{s.Name}",
                        ValueJsonPath = $"abstraction.{s.Name}",
                        ValueSqlPath = $"(\"Json\"-> 'abstraction' ->> '{SqlLiteral(s.Name)}')::double precision",
                        DataTypeId = 3,
                        JQueryBuilderDataType = "double",
                        Group = "Abstraction",
                        ProcessingTypeId = 5
                    }));
            }

            if (parserTypeId >= 4)
            {
                var entityAnalysisModelAbstractionCalculationRepository =
                    new EntityAnalysisModelAbstractionCalculationRepository(dbContext, tenantRegistryId);

                var entityAnalysisModelAbstractionCalculations =
                    await entityAnalysisModelAbstractionCalculationRepository
                        .GetByEntityAnalysisModelIdOrderByNameDescAsync(entityAnalysisModelId, token)
                        .ConfigureAwait(false);

                entityAnalysisModelAbstractionCalculations =
                    entityAnalysisModelAbstractionCalculations.Where(w => w.Active == 1);

                getModelFieldByParserTypeIdDtoList.AddRange(entityAnalysisModelAbstractionCalculations.Select(s =>
                    new GetEntityAnalysisModelFieldByEntityAnalysisModelIdParseTypeIdQueryDto
                    {
                        Name = $"AbstractionCalculation.{s.Name}",
                        Value = $"AbstractionCalculation.{s.Name}",
                        ValueJsonPath = $"abstractionCalculation.{s.Name}",
                        ValueSqlPath =
                            $"(\"Json\"-> 'abstractionCalculation' ->> '{SqlLiteral(s.Name)}')::double precision",
                        DataTypeId = 3,
                        JQueryBuilderDataType = "double",
                        Group = "Abstraction",
                        ProcessingTypeId = 7
                    }));
            }

            if (parserTypeId >= 5)
            {
                var entityAnalysisModelHttpAdaptationRepository =
                    new EntityAnalysisModelHttpAdaptationRepository(dbContext, tenantRegistryId);

                var entityAnalysisModelHttpAdaptations = await entityAnalysisModelHttpAdaptationRepository
                    .GetByEntityAnalysisModelIdOrderByNameAsync(entityAnalysisModelId, token).ConfigureAwait(false);

                entityAnalysisModelHttpAdaptations = entityAnalysisModelHttpAdaptations.Where(w => w.Active == 1);

                getModelFieldByParserTypeIdDtoList.AddRange(entityAnalysisModelHttpAdaptations.Select(s =>
                    new GetEntityAnalysisModelFieldByEntityAnalysisModelIdParseTypeIdQueryDto
                    {
                        Name = $"HTTPAdaptation.{s.Name}",
                        Value = $"HTTPAdaptation.{s.Name}",
                        ValueJsonPath = $"HttpAdaptation.{s.Name}",
                        ValueSqlPath =
                            $"(\"Json\" -> 'httpAdaptation' -> '{SqlLiteral(s.Name)}' ->> 'value')::double precision",
                        DataTypeId = 3,
                        JQueryBuilderDataType = "double",
                        Group = "Adaptation",
                        ProcessingTypeId = 7
                    }));

                var exhaustiveSearchInstanceRepository =
                    new ExhaustiveSearchInstanceRepository(dbContext, tenantRegistryId);

                var exhaustiveSearchInstances = await exhaustiveSearchInstanceRepository
                    .GetByEntityAnalysisModelIdOrderByNameAsync(entityAnalysisModelId, token).ConfigureAwait(false);

                exhaustiveSearchInstances = exhaustiveSearchInstances.Where(w => w.Active == 1);

                getModelFieldByParserTypeIdDtoList.AddRange(
                    exhaustiveSearchInstances.Select(s =>
                        new GetEntityAnalysisModelFieldByEntityAnalysisModelIdParseTypeIdQueryDto
                        {
                            Name = $"ExhaustiveAdaptation.{s.Name}",
                            Value = $"ExhaustiveAdaptation.{s.Name}",
                            ValueJsonPath = $"ExhaustiveAdaptation.{s.Name}",
                            ValueSqlPath =
                                $"(\"Json\"-> 'exhaustiveAdaptation' ->> '{SqlLiteral(s.Name)}')::double precision",
                            DataTypeId = 3,
                            JQueryBuilderDataType = "double",
                            Group = "Adaptation",
                            ProcessingTypeId = 7
                        })
                );

                getModelFieldByParserTypeIdDtoList.AddRange(
                    (await new GetModelMonitoringThresholdsQuery.GetModelMonitoringThresholdsQuery(dbContext)
                        .ExecuteAsync(tenantRegistryId, entityAnalysisModelId, token).ConfigureAwait(false))
                    .Select(s => s.ScoreName).Distinct().Select(name =>
                        new GetEntityAnalysisModelFieldByEntityAnalysisModelIdParseTypeIdQueryDto
                        {
                            Name = $"ThresholdBreach.{name}",
                            Value = $"ThresholdBreach.{name}",
                            ValueJsonPath = $"thresholdBreach.{name}",
                            ValueSqlPath = $"(\"Json\"-> 'thresholdBreach' ->> '{SqlLiteral(name)}')::boolean",
                            DataTypeId = 5,
                            JQueryBuilderDataType = "boolean",
                            Group = "ThresholdBreach"
                        }));
            }

            if (reporting || parserTypeId >= 5)
            {
                var entityAnalysisModelGraphRecallRepository =
                    new EntityAnalysisModelGraphRecallRepository(dbContext, tenantRegistryId);

                var entityAnalysisModelGraphRecalls = (await entityAnalysisModelGraphRecallRepository
                        .GetByEntityAnalysisModelIdOrderByIdAsync(entityAnalysisModelId, token).ConfigureAwait(false))
                    .Where(w => w.Active == 1);

                getModelFieldByParserTypeIdDtoList.AddRange(entityAnalysisModelGraphRecalls.SelectMany(entity =>
                    GraphEntityMembers.Scalars.Select(member =>
                        new GetEntityAnalysisModelFieldByEntityAnalysisModelIdParseTypeIdQueryDto
                        {
                            Name = $"Graph.{entity.Name}.{member.Name}",
                            Value = $"Graph.{entity.Name}.{member.Name}",
                            ValueJsonPath = $"graph.{entity.Name}.{member.JsonPath}",
                            ValueSqlPath = member.SqlPath(SqlLiteral(entity.Name)),
                            DataTypeId = member.DataTypeId,
                            JQueryBuilderDataType = member.JQueryBuilderDataType,
                            Group = "Graph",
                            ProcessingTypeId = DatasetProcessingTypes.Graph
                        })));
            }

            {
                var entityAnalysisModelSvirfdRepository =
                    new EntityAnalysisModelSvirfdRepository(dbContext, tenantRegistryId);

                var entityAnalysisModelSvirfds = (await entityAnalysisModelSvirfdRepository
                        .GetByEntityAnalysisModelIdOrderByIdAsync(entityAnalysisModelId, token).ConfigureAwait(false))
                    .Where(w => w.Active == 1);

                getModelFieldByParserTypeIdDtoList.AddRange(entityAnalysisModelSvirfds.SelectMany(entity =>
                    SvirfdMembers.Scalars.Select(member =>
                        new GetEntityAnalysisModelFieldByEntityAnalysisModelIdParseTypeIdQueryDto
                        {
                            Name = $"Svirfd.{entity.Name}.{member.Name}",
                            Value = $"Svirfd.{entity.Name}.{member.Name}",
                            ValueJsonPath = $"svirfd.{entity.Name}.{member.JsonPath}",
                            ValueSqlPath = member.SqlPath(SqlLiteral(entity.Name)),
                            DataTypeId = member.DataTypeId,
                            JQueryBuilderDataType = member.JQueryBuilderDataType,
                            Group = "Svirfd",
                            ProcessingTypeId = DatasetProcessingTypes.Svirfd
                        })));
            }

            if (reporting || parserTypeId >= 5)
            {
                var entityAnalysisModelActivationRuleRepository =
                    new EntityAnalysisModelActivationRuleRepository(dbContext, tenantRegistryId);

                getModelFieldByParserTypeIdDtoList.AddRange((await entityAnalysisModelActivationRuleRepository
                    .GetByEntityAnalysisModelIdOrderByNameDescAsync(entityAnalysisModelId, token)).Select(s =>
                    new GetEntityAnalysisModelFieldByEntityAnalysisModelIdParseTypeIdQueryDto
                    {
                        Name = $"Activation.{s.Name}",
                        Value = $"Activation.{s.Name}",
                        ValueJsonPath = $"activation.{s.Name}",
                        ValueSqlPath =
                            $"coalesce(jsonb_exists(\"Json\" -> 'activation', '{SqlLiteral(s.Name)}'), false)",
                        DataTypeId = 5,
                        JQueryBuilderDataType = "boolean",
                        Group = "Activation"
                    }));
            }

            if (reporting)
            {
                var entityAnalysisModelTagRepository =
                    new EntityAnalysisModelTagRepository(dbContext, tenantRegistryId);

                var entityAnalysisModelTags = await entityAnalysisModelTagRepository
                    .GetByEntityAnalysisModelIdOrderByNameAsync(entityAnalysisModelId, token).ConfigureAwait(false);

                entityAnalysisModelTags = entityAnalysisModelTags.Where(w => w.Active == 1);

                getModelFieldByParserTypeIdDtoList.AddRange(entityAnalysisModelTags.Select(s =>
                    new GetEntityAnalysisModelFieldByEntityAnalysisModelIdParseTypeIdQueryDto
                    {
                        Name = $"Tag.{s.Name}",
                        Value = $"Tag.{s.Name}",
                        ValueJsonPath = $"tag.{s.Name}",
                        ValueSqlPath =
                            $"(case when (\"Json\"-> 'tag') @> '{SqlJsonStringLiteral(s.Name)}'::jsonb then 'True' else 'False' end)",
                        DataTypeId = 7,
                        JQueryBuilderDataType = "boolean",
                        Group = "Tag"
                    }));

                return getModelFieldByParserTypeIdDtoList;
            }

            var entityAnalysisModelListRepository =
                new EntityAnalysisModelListRepository(dbContext, tenantRegistryId);

            var entityAnalysisModelLists = await entityAnalysisModelListRepository
                .GetByEntityAnalysisModelIdOrderByNameAsync(entityAnalysisModelId, token).ConfigureAwait(false);

            var activeEntityAnalysisModelLists = entityAnalysisModelLists.Where(w => w.Active == 1);

            getModelFieldByParserTypeIdDtoList.AddRange(activeEntityAnalysisModelLists.Select(s =>
                new GetEntityAnalysisModelFieldByEntityAnalysisModelIdParseTypeIdQueryDto
                {
                    Name = $"List.{s.Name}",
                    Value = $"List.{s.Name}",
                    DataTypeId = 3,
                    JQueryBuilderDataType = "list",
                    Group = "Reference",
                    ValueJsonPath = $"$.list.{s.Name}",
                    ValueSqlPath = $"(\"Json\"-> 'list' ->> '{SqlLiteral(s.Name)}')"
                }));

            return getModelFieldByParserTypeIdDtoList.OrderBy(o => o.Name, StringComparer.InvariantCulture);
        }

        public static string SqlLiteral(string value)
        {
            return value?.Replace("'", "''");
        }

        public static string SqlJsonStringLiteral(string value)
        {
            return SqlLiteral(JsonSerializer.Serialize(value ?? string.Empty));
        }

        private static List<GetEntityAnalysisModelFieldByEntityAnalysisModelIdParseTypeIdQueryDto>
            GetPublicPropertyDeclarationSyntax(string code, bool cSharp = false)
        {
            var listDto = new List<GetEntityAnalysisModelFieldByEntityAnalysisModelIdParseTypeIdQueryDto>();

            foreach (var kvp in SyntaxTreeHelpers.GetPublicProperties(code, cSharp))
            {
                var getModelFieldByParserTypeIdDto =
                    new GetEntityAnalysisModelFieldByEntityAnalysisModelIdParseTypeIdQueryDto
                    {
                        Name = $"Payload.{kvp.Key}",
                        Value = $"Payload.{kvp.Key}",
                        ValueJsonPath = $"payload.{kvp.Key}",
                        Group = "Payload",
                        ProcessingTypeId = 1
                    };

                switch (kvp.Value.DataTypeId)
                {
                    case 1:
                        getModelFieldByParserTypeIdDto.ValueSqlPath
                            = $"(\"Json\"-> 'payload' ->> '{SqlLiteral(kvp.Key)}')";

                        getModelFieldByParserTypeIdDto.JQueryBuilderDataType = "string";
                        getModelFieldByParserTypeIdDto.DataTypeId = 1;

                        break;
                    case 2:
                        getModelFieldByParserTypeIdDto.ValueSqlPath
                            = $"(\"Json\"-> 'payload' ->> '{SqlLiteral(kvp.Key)}')::int";

                        getModelFieldByParserTypeIdDto.JQueryBuilderDataType = "integer";
                        getModelFieldByParserTypeIdDto.DataTypeId = 2;

                        break;
                    case 3:
                        getModelFieldByParserTypeIdDto.ValueSqlPath
                            = $"(\"Json\"-> 'payload' ->> '{SqlLiteral(kvp.Key)}')::double precision";

                        getModelFieldByParserTypeIdDto.JQueryBuilderDataType = "double";
                        getModelFieldByParserTypeIdDto.DataTypeId = 3;

                        break;
                    case 4:
                        getModelFieldByParserTypeIdDto.ValueSqlPath
                            = $"(\"Json\"-> 'payload' ->> '{SqlLiteral(kvp.Key)}')::timestamp";

                        getModelFieldByParserTypeIdDto.DataTypeId = 4;
                        getModelFieldByParserTypeIdDto.JQueryBuilderDataType = "datetime";

                        break;
                    case 5:
                        getModelFieldByParserTypeIdDto.ValueSqlPath
                            = $"(\"Json\"-> 'payload' ->> '{SqlLiteral(kvp.Key)}')::boolean";

                        getModelFieldByParserTypeIdDto.DataTypeId = 5;
                        getModelFieldByParserTypeIdDto.JQueryBuilderDataType = "boolean";

                        break;
                    case 6:
                        getModelFieldByParserTypeIdDto.ValueSqlPath
                            = $"(\"Json\"-> 'payload' ->> '{SqlLiteral(kvp.Key)}')::double precision";

                        getModelFieldByParserTypeIdDto.DataTypeId = 6;
                        getModelFieldByParserTypeIdDto.JQueryBuilderDataType = "double";

                        break;
                    case 7:
                        getModelFieldByParserTypeIdDto.ValueSqlPath
                            = $"(\"Json\"-> 'payload' ->> '{SqlLiteral(kvp.Key)}')::double precision";

                        getModelFieldByParserTypeIdDto.DataTypeId = 7;
                        getModelFieldByParserTypeIdDto.JQueryBuilderDataType = "double";

                        break;
                }

                listDto.Add(getModelFieldByParserTypeIdDto);
            }

            return listDto;
        }
    }
}