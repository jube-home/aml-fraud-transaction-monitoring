/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

using System;
using System.Collections.Generic;
using System.Data;
using Jube.Data.Helpers;
using Jube.Dto.Options;
using Jube.GraphRecallProtocol;
using Jube.Migrations.Branches.VueVapor.Helpers.ExtractionSources.Models;
using Jube.Svirfd;

namespace Jube.Migrations.Branches.VueVapor.Helpers.ExtractionSources
{
    public sealed class ExtractionSourceIndexReader(IDbConnection connection, IDbTransaction transaction)
    {
        private const int VisualBasic = 2;

        public ExtractionSourceIndex Read(int entityAnalysisModelId)
        {
            var paths = new List<ExtractionSourcePath>();
            var modelGuid = Guid.Empty;
            string entryName = null;
            string referenceDateName = null;

            Each("""
                 SELECT "Guid", "EntryName", "ReferenceDateName" FROM "EntityAnalysisModel" WHERE "Id" = @model
                 """, entityAnalysisModelId, r =>
            {
                modelGuid = r.IsDBNull(0) ? Guid.Empty : r.GetGuid(0);
                entryName = r.IsDBNull(1) ? null : r.GetString(1);
                referenceDateName = r.IsDBNull(2) ? null : r.GetString(2);
            });

            if (modelGuid == Guid.Empty)
            {
                return new ExtractionSourceIndex(paths);
            }

            AddModel(paths, modelGuid, entryName);
            AddPayload(paths, entityAnalysisModelId, referenceDateName);
            AddNamed(paths, entityAnalysisModelId);
            AddThresholdBreaches(paths, entityAnalysisModelId, modelGuid);
            AddMembers(paths, entityAnalysisModelId);

            return new ExtractionSourceIndex(paths);
        }

        private static void AddModel(List<ExtractionSourcePath> paths, Guid modelGuid, string entryName)
        {
            if (!string.IsNullOrEmpty(entryName))
            {
                paths.Add(new ExtractionSourcePath("payload", entryName, [],
                    new ExtractionSource(CaseFieldSourceKind.EntityAnalysisModel, modelGuid,
                        ExtractionSourceMember.Value), false, 1));
            }

            Fact(ExtractionSourceMember.ModelName, "entityAnalysisModelName");
            Fact(ExtractionSourceMember.ResponseElevationValue, "responseElevation", "value");
            Fact(ExtractionSourceMember.ResponseElevationName, "responseElevation", "name");
            Fact(ExtractionSourceMember.ResponseElevationOutcome, "responseElevationOutcomeId");
            Fact(ExtractionSourceMember.PrevailingActivationRuleName,
                "prevailingEntityAnalysisModelActivationRuleName");
            Fact(ExtractionSourceMember.ActivationRuleCount, "entityAnalysisModelActivationRuleCount");
            Fact(ExtractionSourceMember.ReferenceDate, "referenceDate");
            Fact(ExtractionSourceMember.CreatedDate, "createdDate");
            return;

            void Fact(ExtractionSourceMember member, string facet, params string[] tail)
            {
                paths.Add(new ExtractionSourcePath(facet, null, tail,
                    new ExtractionSource(CaseFieldSourceKind.EntityAnalysisModel, modelGuid, member), false, 0));
            }
        }

        private void AddPayload(List<ExtractionSourcePath> paths, int entityAnalysisModelId, string referenceDateName)
        {
            AddSimple(paths, entityAnalysisModelId, "EntityAnalysisModelRequestXpath", "payload",
                CaseFieldSourceKind.EntityAnalysisModelRequestXPath);

            Each("""
                 SELECT "Guid", "Name", coalesce("Active", 0) FROM "EntityAnalysisModelInlineFunction"
                 WHERE "EntityAnalysisModelId" = @model AND coalesce("Deleted", 0) = 0 ORDER BY "Id"
                 """, entityAnalysisModelId, r =>
            {
                if (!r.IsDBNull(0) && !r.IsDBNull(1) && r.GetString(1) != referenceDateName)
                {
                    Add(paths, "payload", r.GetString(1), CaseFieldSourceKind.EntityAnalysisModelInlineFunction,
                        r.GetGuid(0), Convert.ToInt32(r.GetValue(2)) != 1, 2);
                }
            });

            Each("""
                 SELECT a."Guid", s."Code", s."LanguageId", coalesce(a."Active", 0)
                 FROM "EntityAnalysisModelInlineScript" a
                 JOIN "EntityAnalysisInlineScript" s ON s."Id" = a."EntityAnalysisInlineScriptId"
                 WHERE a."EntityAnalysisModelId" = @model AND coalesce(a."Deleted", 0) = 0 ORDER BY a."Id"
                 """, entityAnalysisModelId, r =>
            {
                if (r.IsDBNull(0) || r.IsDBNull(1) || string.IsNullOrWhiteSpace(r.GetString(1)))
                {
                    return;
                }

                var language = r.IsDBNull(2) ? 0 : Convert.ToInt32(r.GetValue(2));

                foreach (var (name, _) in SyntaxTreeHelpers.GetPublicProperties(r.GetString(1),
                             language == VisualBasic))
                {
                    if (name != referenceDateName)
                    {
                        Add(paths, "payload", name, CaseFieldSourceKind.EntityAnalysisModelInlineScript,
                            InlineScriptPropertyGuid.Of(r.GetGuid(0), name), Convert.ToInt32(r.GetValue(3)) != 1, 3);
                    }
                }
            });
        }

        private void AddNamed(List<ExtractionSourcePath> paths, int entityAnalysisModelId)
        {
            AddSimple(paths, entityAnalysisModelId, "EntityAnalysisModelAbstractionRule", "abstraction",
                CaseFieldSourceKind.EntityAnalysisModelAbstractionRule);
            AddSimple(paths, entityAnalysisModelId, "EntityAnalysisModelAbstractionCalculation",
                "abstractionCalculation", CaseFieldSourceKind.EntityAnalysisModelAbstractionCalculation);
            AddSimple(paths, entityAnalysisModelId, "EntityAnalysisModelTtlCounter", "ttlCounter",
                CaseFieldSourceKind.EntityAnalysisModelTtlCounter);
            AddSimple(paths, entityAnalysisModelId, "EntityAnalysisModelSanction", "sanction",
                CaseFieldSourceKind.EntityAnalysisModelSanction);
            AddSimple(paths, entityAnalysisModelId, "ExhaustiveSearchInstance", "exhaustiveAdaptation",
                CaseFieldSourceKind.ExhaustiveSearchInstance);
            AddSimple(paths, entityAnalysisModelId, "EntityAnalysisModelTag", "tag",
                CaseFieldSourceKind.EntityAnalysisModelTag);

            Each("""
                 SELECT d."Guid", d."Name", coalesce(d."Active", 0) FROM "EntityAnalysisModelDictionary" d
                 JOIN "EntityAnalysisModel" m ON m."Guid" = d."EntityAnalysisModelGuid"
                 WHERE m."Id" = @model AND coalesce(d."Deleted", 0) = 0 ORDER BY d."Id"
                 """, entityAnalysisModelId, r => AddRow(paths, r, "dictionary",
                CaseFieldSourceKind.EntityAnalysisModelDictionary, 0));

            foreach (var (guid, name, inactive) in Entities(entityAnalysisModelId,
                         "EntityAnalysisModelHttpAdaptation"))
            {
                Add(paths, "httpAdaptation", name, CaseFieldSourceKind.EntityAnalysisModelHttpAdaptation, guid,
                    inactive, 0);
                Add(paths, "httpAdaptation", name, CaseFieldSourceKind.EntityAnalysisModelHttpAdaptation, guid,
                    inactive, 0, "value");
                Member(paths, "httpAdaptation", name, CaseFieldSourceKind.EntityAnalysisModelHttpAdaptation, guid,
                    inactive, ExtractionSourceMember.Error, "error");
                Member(paths, "httpAdaptation", name, CaseFieldSourceKind.EntityAnalysisModelHttpAdaptation, guid,
                    inactive, ExtractionSourceMember.HumanLabel, "humanLabel");
            }

            foreach (var (guid, name, inactive) in Entities(entityAnalysisModelId,
                         "EntityAnalysisModelActivationRule"))
            {
                const CaseFieldSourceKind kind = CaseFieldSourceKind.EntityAnalysisModelActivationRule;

                Add(paths, "activation", name, kind, guid, inactive, 0);
                Member(paths, "activation", name, kind, guid, inactive, ExtractionSourceMember.Visible, "visible");
                Member(paths, "activation", name, kind, guid, inactive, ExtractionSourceMember.Forced, "forced");
                paths.Add(new ExtractionSourcePath("shadowActivation", name, [],
                    new ExtractionSource(kind, guid, ExtractionSourceMember.Shadow), inactive, 0));
            }
        }

        private void AddThresholdBreaches(List<ExtractionSourcePath> paths, int entityAnalysisModelId,
            Guid modelGuid)
        {
            Each("""
                 SELECT coalesce(replace(e."Name", ' ', '_'), 'Exhaustive_' || e."Id")
                 FROM "ExhaustiveSearchInstance" e
                 WHERE e."EntityAnalysisModelId" = @model AND coalesce(e."Deleted", 0) = 0 AND e."Guid" IS NOT NULL
                 UNION
                 SELECT coalesce(replace(t."Name", ' ', '_'), 'AdvancedAnalytics_' || t."Id")
                 FROM "AskJoobyAnalyticsTrainedModel" t
                 JOIN "AskJoobyAnalyticsInstance" i ON i."Id" = t."AskJoobyAnalyticsInstanceId" AND i."Deleted" = 0
                 JOIN "EntityAnalysisModel" m ON m."Id" = i."EntityAnalysisModelId"
                 WHERE m."Id" = @model AND t."TenantRegistryId" = m."TenantRegistryId" AND t."Deleted" = 0
                 UNION
                 SELECT coalesce(replace(h."Name", ' ', '_'), 'Adaptation_' || h."Id")
                 FROM "EntityAnalysisModelHttpAdaptation" h
                 WHERE h."EntityAnalysisModelId" = @model AND coalesce(h."Deleted", 0) = 0
                 """, entityAnalysisModelId, r =>
            {
                var name = r.GetString(0);

                Add(paths, "thresholdBreach", name, CaseFieldSourceKind.ThresholdBreach,
                    InlineScriptPropertyGuid.Of(modelGuid, $"thresholdBreach.{name}"), false, 0);
            });
        }

        private void AddMembers(List<ExtractionSourcePath> paths, int entityAnalysisModelId)
        {
            foreach (var (guid, name, inactive) in Entities(entityAnalysisModelId, "EntityAnalysisModelGraphRecall"))
            {
                foreach (var member in GraphEntityMembers.Scalars)
                {
                    Add(paths, "graph", name, CaseFieldSourceKind.EntityAnalysisModelGraphRecall,
                        InlineScriptPropertyGuid.Of(guid, member.Name), inactive, 0, member.JsonPath.Split('.'));
                }
            }

            foreach (var (guid, name, inactive) in Entities(entityAnalysisModelId, "EntityAnalysisModelSvirfd"))
            {
                foreach (var member in SvirfdMembers.Scalars)
                {
                    Add(paths, "svirfd", name, CaseFieldSourceKind.EntityAnalysisModelSvirfd,
                        InlineScriptPropertyGuid.Of(guid, member.Name), inactive, 0, [.. member.JsonSegments]);
                }
            }
        }

        private void AddSimple(List<ExtractionSourcePath> paths, int entityAnalysisModelId, string table,
            string facet, CaseFieldSourceKind kind, int precedence = 0)
        {
            foreach (var (guid, name, inactive) in Entities(entityAnalysisModelId, table))
            {
                Add(paths, facet, name, kind, guid, inactive, precedence);
            }
        }

        private static void AddRow(List<ExtractionSourcePath> paths, IDataRecord row, string facet,
            CaseFieldSourceKind kind, int precedence)
        {
            if (!row.IsDBNull(0) && !row.IsDBNull(1))
            {
                Add(paths, facet, row.GetString(1), kind, row.GetGuid(0), Convert.ToInt32(row.GetValue(2)) != 1,
                    precedence);
            }
        }

        private static void Add(List<ExtractionSourcePath> paths, string facet, string name, CaseFieldSourceKind kind,
            Guid guid, bool inactive, int precedence, params string[] tail)
        {
            paths.Add(new ExtractionSourcePath(facet, name, tail,
                new ExtractionSource(kind, guid, ExtractionSourceMember.Value), inactive, precedence));
        }

        private static void Member(List<ExtractionSourcePath> paths, string facet, string name,
            CaseFieldSourceKind kind, Guid guid, bool inactive, ExtractionSourceMember member, string tail)
        {
            paths.Add(new ExtractionSourcePath(facet, name, [tail], new ExtractionSource(kind, guid, member),
                inactive, 0));
        }

        private List<(Guid Guid, string Name, bool Inactive)> Entities(int entityAnalysisModelId, string table)
        {
            var entities = new List<(Guid, string, bool)>();

            Each($"""
                  SELECT "Guid", "Name", coalesce("Active", 0) FROM "{table}"
                  WHERE "EntityAnalysisModelId" = @model AND coalesce("Deleted", 0) = 0 ORDER BY "Id"
                  """, entityAnalysisModelId, r =>
            {
                if (!r.IsDBNull(0) && !r.IsDBNull(1))
                {
                    entities.Add((r.GetGuid(0), r.GetString(1), Convert.ToInt32(r.GetValue(2)) != 1));
                }
            });

            return entities;
        }

        private void Each(string sql, int entityAnalysisModelId, Action<IDataRecord> row)
        {
            using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandTimeout = 0;
            command.CommandText = sql;

            var parameter = command.CreateParameter();
            parameter.ParameterName = "model";
            parameter.Value = entityAnalysisModelId;
            command.Parameters.Add(parameter);

            using var reader = command.ExecuteReader();

            while (reader.Read())
            {
                row(reader);
            }
        }
    }
}
