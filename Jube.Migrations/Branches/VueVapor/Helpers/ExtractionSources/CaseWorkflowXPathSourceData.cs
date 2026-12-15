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
using FluentMigrator;
using Jube.Data.Seeding;
using Jube.Migrations.Announcements;
using Jube.Migrations.Branches.VueVapor.Helpers.ExtractionSources.Models;

namespace Jube.Migrations.Branches.VueVapor.Helpers.ExtractionSources
{
    public static class CaseWorkflowXPathSourceData
    {
        public static void NameTheSourceOfExistingExtractions(Migration migration)
        {
            migration.Execute.WithConnection((connection, transaction) =>
                Apply(connection, transaction, MigrationAnnouncer.Write, false));
        }

        public static void NameTheSourceOfSeededExtractions(Migration migration)
        {
            migration.Execute.WithConnection((connection, transaction) =>
            {
                using var own = transaction is null ? connection.BeginTransaction() : null;
                var current = transaction ?? own;

                Apply(connection, current, MigrationAnnouncer.Write, true);
                Execute(connection, current, SeedScript.Compose(SeedAnchors.Refresh("CaseWorkflowXPath", "Active",
                    "SourceKindId", "SourceGuid", "SourceMemberId")));

                own?.Commit();
            });
        }

        public static void Apply(IDbConnection connection, IDbTransaction transaction, Action<string> announce,
            bool deactivateUnmatched)
        {
            var reader = new ExtractionSourceIndexReader(connection, transaction);
            var indexes = new Dictionary<int, ExtractionSourceIndex>();

            foreach (var extraction in Unnamed(connection, transaction))
            {
                if (extraction.EntityAnalysisModelId is not { } modelId)
                {
                    continue;
                }

                if (!indexes.TryGetValue(modelId, out var index))
                {
                    index = indexes[modelId] = reader.Read(modelId);
                }

                var source = index.Resolve(extraction.XPath);

                if (source is not null)
                {
                    Name(connection, transaction, extraction.Id, source);
                }
            }

            if (!deactivateUnmatched)
            {
                return;
            }

            var deactivated = Execute(connection, transaction, """
                                                               UPDATE "CaseWorkflowXPath" SET "Active" = 0
                                                               WHERE "SourceGuid" IS NULL AND "CompositionKindId" = 0
                                                                 AND coalesce("Deleted", 0) = 0 AND coalesce("Active", 0) = 1
                                                               """);

            if (deactivated > 0)
            {
                announce($"CaseWorkflowXPath: {deactivated} rows whose XPath named no field of the workflow model " +
                         "were deactivated; pick a source field to reactivate them.");
            }
        }

        private static List<LegacyExtraction> Unnamed(IDbConnection connection, IDbTransaction transaction)
        {
            var extractions = new List<LegacyExtraction>();

            using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandTimeout = 0;
            command.CommandText = """
                                  SELECT x."Id", w."EntityAnalysisModelId", x."XPath"
                                  FROM "CaseWorkflowXPath" x
                                  JOIN "CaseWorkflow" w ON w."Id" = x."CaseWorkflowId"
                                  WHERE x."SourceGuid" IS NULL AND x."CompositionKindId" = 0 AND x."XPath" IS NOT NULL
                                  ORDER BY x."Id"
                                  """;

            using var reader = command.ExecuteReader();

            while (reader.Read())
            {
                extractions.Add(new LegacyExtraction(reader.GetInt32(0),
                    reader.IsDBNull(1) ? null : reader.GetInt32(1), reader.GetString(2)));
            }

            return extractions;
        }

        private static void Name(IDbConnection connection, IDbTransaction transaction, int id, ExtractionSource source)
        {
            using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = """
                                  UPDATE "CaseWorkflowXPath"
                                  SET "SourceKindId" = @kind, "SourceGuid" = @guid, "SourceMemberId" = @member
                                  WHERE "Id" = @id
                                  """;

            Parameter(command, "kind", (short)source.Kind);
            Parameter(command, "guid", source.Guid);
            Parameter(command, "member", (short)source.Member);
            Parameter(command, "id", id);

            command.ExecuteNonQuery();
        }

        private static void Parameter(IDbCommand command, string name, object value)
        {
            var parameter = command.CreateParameter();
            parameter.ParameterName = name;
            parameter.Value = value;
            command.Parameters.Add(parameter);
        }

        private static int Execute(IDbConnection connection, IDbTransaction transaction, string sql)
        {
            using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandTimeout = 0;
            command.CommandText = sql;
            return command.ExecuteNonQuery();
        }
    }
}