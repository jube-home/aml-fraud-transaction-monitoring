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

namespace Jube.Data.Query.GetCaseFieldCatalogueByEntityAnalysisModelIdQuery
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using ArchiveKeyLookup;
    using Context;
    using Dto.Options;
    using GetArchiveKeyFieldsByEntityAnalysisModelIdQuery;
    using GetModelMonitoringThresholdsQuery;
    using GraphRecallProtocol;
    using Helpers;
    using LinqToDB.Async;
    using Models;
    using Repository;
    using Svirfd;

    public class GetCaseFieldCatalogueByEntityAnalysisModelIdQuery(DbContext dbContext)
    {
        private const int StringType = 1;
        private const int IntegerType = 2;
        private const int DoubleType = 3;
        private const int DateType = 4;
        private const int BooleanType = 5;

        public async Task<List<CaseField>> ExecuteAsync(int entityAnalysisModelId, CancellationToken token = default)
        {
            var model = await dbContext.EntityAnalysisModel.Where(m => m.Id == entityAnalysisModelId)
                .Select(m => new { m.Guid, m.TenantRegistryId }).FirstOrDefaultAsync(token).ConfigureAwait(false);

            if (model is null)
            {
                return [];
            }

            var tenantRegistryId = model.TenantRegistryId ?? 0;
            var fields = new List<CaseField>();

            foreach (var field in await new GetArchiveKeyFieldsByEntityAnalysisModelIdQuery(dbContext)
                         .ExecuteAsync(entityAnalysisModelId, token).ConfigureAwait(false))
            {
                AddArchiveKeyField(fields, field);
            }

            var listed = fields.Select(f => f.Id).ToHashSet(StringComparer.Ordinal);

            foreach (var x in (await new EntityAnalysisModelActivationRuleRepository(dbContext, tenantRegistryId)
                         .GetByEntityAnalysisModelIdOrderByNameDescAsync(entityAnalysisModelId, token)
                         .ConfigureAwait(false))
                     .Where(w => w.Name != null && !listed.Contains($"Activation.{w.Name}")))
            {
                AddArchiveKeyField(fields, ArchiveKeyField.Of(ArchiveKeySourceKind.EntityAnalysisModelActivationRule,
                    x.Guid, x.Name, null, false, null));
            }

            AddModelFacts(fields, model.Guid);

            fields.AddRange((await new EntityAnalysisModelDictionaryRepository(dbContext, tenantRegistryId)
                    .GetByEntityAnalysisModelIdOrderByNameAsync(entityAnalysisModelId, token).ConfigureAwait(false))
                .Where(w => w.Active == 1 && w.Name != null)
                .Select(x => Value(CaseFieldSourceKind.EntityAnalysisModelDictionary, x.Guid, $"Dictionary.{x.Name}",
                    "Reference", x.Name, DoubleType, "dictionary", x.Name)));

            fields.AddRange((await new EntityAnalysisModelSanctionRepository(dbContext, tenantRegistryId)
                    .GetByEntityAnalysisModelIdOrderByNameAsync(entityAnalysisModelId, token).ConfigureAwait(false))
                .Where(w => w.Active == 1 && w.Name != null)
                .Select(x => Value(CaseFieldSourceKind.EntityAnalysisModelSanction, x.Guid, $"Sanction.{x.Name}",
                    "Sanction", x.Name, DoubleType, "sanction", x.Name)));

            fields.AddRange((await new ExhaustiveSearchInstanceRepository(dbContext, tenantRegistryId)
                    .GetByEntityAnalysisModelIdOrderByNameAsync(entityAnalysisModelId, token).ConfigureAwait(false))
                .Where(w => w.Active == 1 && w.Name != null)
                .Select(x => Value(CaseFieldSourceKind.ExhaustiveSearchInstance, x.Guid,
                    $"ExhaustiveAdaptation.{x.Name}", "Adaptation", x.Name, DoubleType, "exhaustiveAdaptation",
                    x.Name)));

            fields.AddRange((await new EntityAnalysisModelTagRepository(dbContext, tenantRegistryId)
                    .GetByEntityAnalysisModelIdOrderByNameAsync(entityAnalysisModelId, token).ConfigureAwait(false))
                .Where(w => w.Active == 1 && w.Name != null)
                .Select(x => new CaseField(CaseFieldSourceKind.EntityAnalysisModelTag, x.Guid,
                    ExtractionSourceMember.Value, $"Tag.{x.Name}", "Tag", x.Name, BooleanType, 0, ["tag", x.Name],
                    CaseFieldExtraction.ArrayContains, false, null)));

            fields.AddRange((await new GetModelMonitoringThresholdsQuery(dbContext)
                    .ExecuteAsync(tenantRegistryId, entityAnalysisModelId, token).ConfigureAwait(false))
                .Select(s => s.ScoreName).Distinct()
                .Select(scoreName => (ScoreName: scoreName, Suffix: $"thresholdBreach.{scoreName}"))
                .Select(threshold => Value(CaseFieldSourceKind.ThresholdBreach,
                        InlineScriptPropertyGuid.Of(model.Guid, threshold.Suffix),
                        $"ThresholdBreach.{threshold.ScoreName}",
                        "ThresholdBreach", threshold.ScoreName, BooleanType, "thresholdBreach",
                        threshold.ScoreName) with
                    {
                        OwnerGuid = model.Guid, OwnerSuffix = threshold.Suffix
                    }));

            fields.AddRange((await new EntityAnalysisModelGraphRecallRepository(dbContext, tenantRegistryId)
                    .GetByEntityAnalysisModelIdOrderByIdAsync(entityAnalysisModelId, token).ConfigureAwait(false))
                .Where(w => w.Active == 1 && w.Name != null)
                .SelectMany(entity => GraphEntityMembers.Scalars.Select(member => Value(
                        CaseFieldSourceKind.EntityAnalysisModelGraphRecall,
                        InlineScriptPropertyGuid.Of(entity.Guid, member.Name), $"Graph.{entity.Name}.{member.Name}",
                        "Graph", member.Name, member.DataTypeId,
                        ["graph", entity.Name, .. member.JsonPath.Split('.')])
                    with
                    {
                        OwnerGuid = entity.Guid, OwnerSuffix = member.Name
                    })));

            fields.AddRange((await new EntityAnalysisModelSvirfdRepository(dbContext, tenantRegistryId)
                    .GetByEntityAnalysisModelIdOrderByIdAsync(entityAnalysisModelId, token).ConfigureAwait(false))
                .Where(w => w.Active == 1 && w.Name != null)
                .SelectMany(entity => SvirfdMembers.Scalars.Select(member => Value(
                        CaseFieldSourceKind.EntityAnalysisModelSvirfd,
                        InlineScriptPropertyGuid.Of(entity.Guid, member.Name), $"Svirfd.{entity.Name}.{member.Name}",
                        "Svirfd", member.Name, member.DataTypeId, ["svirfd", entity.Name, .. member.JsonSegments])
                    with
                    {
                        OwnerGuid = entity.Guid, OwnerSuffix = member.Name
                    })));

            return fields;
        }

        private static void AddArchiveKeyField(List<CaseField> fields, ArchiveKeyField field)
        {
            var kind = (CaseFieldSourceKind)(int)field.Kind;
            var (prefix, group) = field.Kind switch
            {
                ArchiveKeySourceKind.EntityAnalysisModelAbstractionRule => ("Abstraction", "Abstraction"),
                ArchiveKeySourceKind.EntityAnalysisModelAbstractionCalculation => ("AbstractionCalculation",
                    "Abstraction"),
                ArchiveKeySourceKind.EntityAnalysisModelTtlCounter => ("TTLCounter", "TTLCounter"),
                ArchiveKeySourceKind.EntityAnalysisModelHttpAdaptation => ("HTTPAdaptation", "Adaptation"),
                ArchiveKeySourceKind.EntityAnalysisModelActivationRule => ("Activation", "Activation"),
                _ => ("Payload", "Payload")
            };

            var primary = new CaseField(kind, field.Guid, ExtractionSourceMember.Value,
                $"{prefix}.{field.DisplayName}", group, field.Name, field.DataTypeId, field.ProcessingTypeId,
                field.PathSegments,
                field.Extraction == ArchiveKeyExtraction.Presence
                    ? CaseFieldExtraction.Presence
                    : CaseFieldExtraction.Value, field.IsArchiveKey, field.EncryptionId);

            fields.Add(primary);

            // ReSharper disable once SwitchStatementMissingSomeEnumCasesNoDefault, SwitchStatementHandlesSomeKnownEnumValuesWithDefault, SwitchExpressionHandlesSomeKnownEnumValuesWithExceptionInDefault
            switch (field.Kind)
            {
                case ArchiveKeySourceKind.EntityAnalysisModelActivationRule:
                    fields.Add(MemberOf(primary, ExtractionSourceMember.Visible, BooleanType,
                        ["activation", field.Name, "visible"]));
                    fields.Add(MemberOf(primary, ExtractionSourceMember.Forced, BooleanType,
                        ["activation", field.Name, "forced"]));
                    fields.Add(MemberOf(primary, ExtractionSourceMember.Shadow, BooleanType,
                            ["shadowActivation", field.Name]) with
                        {
                            Id = $"ShadowActivation.{field.DisplayName}", Extraction = CaseFieldExtraction.Presence
                        });

                    break;
                case ArchiveKeySourceKind.EntityAnalysisModelHttpAdaptation:
                    fields.Add(MemberOf(primary, ExtractionSourceMember.Error, StringType,
                        ["httpAdaptation", field.Name, "error"]));
                    fields.Add(MemberOf(primary, ExtractionSourceMember.HumanLabel, StringType,
                        ["httpAdaptation", field.Name, "humanLabel"]));

                    break;
            }
        }

        private static CaseField MemberOf(CaseField primary, ExtractionSourceMember member, int dataTypeId,
            IReadOnlyList<string> pathSegments)
        {
            return primary with
            {
                Member = member,
                Id = $"{primary.Id}.{member}",
                DataTypeId = dataTypeId,
                PathSegments = pathSegments,
                Extraction = CaseFieldExtraction.Value,
                IsArchiveKey = false
            };
        }

        private static void AddModelFacts(List<CaseField> fields, Guid modelGuid)
        {
            fields.AddRange(
            [
                Fact(modelGuid, ExtractionSourceMember.ModelName, StringType, "entityAnalysisModelName"),
                Fact(modelGuid, ExtractionSourceMember.ResponseElevationValue, DoubleType, "responseElevation",
                    "value"),
                Fact(modelGuid, ExtractionSourceMember.ResponseElevationName, StringType, "responseElevation", "name"),
                Fact(modelGuid, ExtractionSourceMember.ResponseElevationOutcome, IntegerType,
                    "responseElevationOutcomeId"),
                Fact(modelGuid, ExtractionSourceMember.PrevailingActivationRuleName, StringType,
                    "prevailingEntityAnalysisModelActivationRuleName"),
                Fact(modelGuid, ExtractionSourceMember.ActivationRuleCount, IntegerType,
                    "entityAnalysisModelActivationRuleCount"),
                Fact(modelGuid, ExtractionSourceMember.ReferenceDate, DateType, "referenceDate"),
                Fact(modelGuid, ExtractionSourceMember.CreatedDate, DateType, "createdDate")
            ]);
        }

        private static CaseField Fact(Guid modelGuid, ExtractionSourceMember member, int dataTypeId,
            params string[] pathSegments)
        {
            return new CaseField(CaseFieldSourceKind.EntityAnalysisModel, modelGuid, member, $"Model.{member}",
                "Model", member.ToString(), dataTypeId, 0, pathSegments, CaseFieldExtraction.Value, false, null);
        }

        private static CaseField Value(CaseFieldSourceKind kind, Guid guid, string id, string group, string key,
            int dataTypeId, params string[] pathSegments)
        {
            return new CaseField(kind, guid, ExtractionSourceMember.Value, id, group, key, dataTypeId, 0,
                pathSegments, CaseFieldExtraction.Value, false, null);
        }
    }
}