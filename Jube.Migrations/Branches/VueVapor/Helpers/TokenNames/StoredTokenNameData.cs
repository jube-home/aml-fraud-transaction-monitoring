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
using System.Linq;
using FluentMigrator;
using Jube.Data.Naming;
using Jube.Data.Seeding;
using Jube.Migrations.Announcements;
using Jube.Migrations.Branches.VueVapor.Helpers.TokenNames.Models;

namespace Jube.Migrations.Branches.VueVapor.Helpers.TokenNames
{
    public static class StoredTokenNameData
    {
        public const string GatewayRuleOldName = "CurrencyAmountAllGreaterThan0.";

        public const string GatewayRuleName = "CurrencyAmountAllGreaterThan0_";

        private const int BatchSize = 5000;

        private const string AsciiToken = "^[A-Za-z_][A-Za-z0-9_]*$";

        public static void EscapeStoredNames(Migration migration)
        {
            migration.Execute.WithConnection((connection, transaction) =>
                Apply(connection, transaction, MigrationAnnouncer.Write));
        }

        public static void Apply(IDbConnection connection, IDbTransaction transaction, Action<string> announce)
        {
            foreach (var column in StoredTokenNameColumns.Names)
            {
                RewriteNames(connection, transaction, column, announce);
            }

            foreach (var column in StoredTokenNameColumns.References)
            {
                RewriteReferences(connection, transaction, column, announce);
            }

            RenameTheSeededGatewayRule(connection, transaction, announce);

            ReportInlineScriptPropertyNames(connection, transaction, announce);
        }

        private static void RewriteNames(IDbConnection connection, IDbTransaction transaction,
            StoredNameColumn column, Action<string> announce)
        {
            var rows = ReadNames(connection, transaction, column);
            var plan = StoredNamePlanner.Plan(rows, column.CaseInsensitive,
                MaximumLength(connection, transaction, column.Table, "Name"));

            if (plan.Count == 0)
            {
                return;
            }

            foreach (var batch in plan.Chunk(BatchSize))
            {
                Update(connection, transaction, $"""
                                                 UPDATE "{column.Table}" t SET "Name" = u.replacement
                                                 FROM unnest(@keys, @values) AS u(original, replacement)
                                                 WHERE t."Id" = u.original
                                                 """, batch.Select(b => b.Id).ToArray(),
                    batch.Select(b => b.Name).ToArray());
            }

            var renamed = plan.Count(p => p.Renamed);

            announce($"{column.Table}.Name: {plan.Count} names stored as tokens" +
                     (renamed > 0 ? $", {renamed} of them given a duplicate suffix because another name has the same token." : "."));
        }

        private static void RewriteReferences(IDbConnection connection, IDbTransaction transaction,
            StoredReferenceColumn column, Action<string> announce)
        {
            var maximumLength = MaximumLength(connection, transaction, column.Table, column.Column);
            var olds = new List<string>();
            var news = new List<string>();

            foreach (var value in ReadRawValues(connection, transaction, column))
            {
                var token = TokenName.Escape(value);

                if (token.Length == 0 || token == value || (maximumLength is { } limit && token.Length > limit))
                {
                    continue;
                }

                olds.Add(value);
                news.Add(token);
            }

            if (olds.Count == 0)
            {
                return;
            }

            var rows = 0;

            foreach (var batch in olds.Zip(news).Chunk(BatchSize))
            {
                rows += Update(connection, transaction, $"""
                                                         UPDATE "{column.Table}" t SET "{column.Column}" = u.replacement
                                                         FROM unnest(@keys, @values) AS u(original, replacement)
                                                         WHERE t."{column.Column}" = u.original
                                                         """, batch.Select(b => b.First).ToArray(),
                    batch.Select(b => b.Second).ToArray());
            }

            announce($"{column.Table}.{column.Column}: {rows} references stored as tokens.");
        }

        public static void ReportInlineScriptPropertyNames(IDbConnection connection, IDbTransaction transaction,
            Action<string> announce)
        {
            var scripts = 0;
            var properties = 0;

            using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandTimeout = 0;
            command.CommandText = """
                                  SELECT s."Code", coalesce(s."LanguageId", 0)
                                  FROM "EntityAnalysisInlineScript" s
                                  WHERE s."Code" IS NOT NULL AND EXISTS (
                                      SELECT 1 FROM "EntityAnalysisModelInlineScript" a
                                      WHERE a."EntityAnalysisInlineScriptId" = s."Id" AND coalesce(a."Deleted", 0) = 0)
                                  """;

            using (var reader = command.ExecuteReader())
            {
                while (reader.Read())
                {
                    var names = InlineScriptPropertyNames.ThatAreNotTokens(reader.GetString(0),
                        Convert.ToInt32(reader.GetValue(1)) == 2);

                    if (names.Count == 0)
                    {
                        continue;
                    }

                    scripts++;
                    properties += names.Count;
                }
            }

            if (properties > 0)
            {
                announce($"EntityAnalysisInlineScript.Code: {properties} public properties in {scripts} inline scripts attached to a model have a name that is not a token, so their archive key changes; run the Archive Keys reindex.");
            }
        }

        private static void RenameTheSeededGatewayRule(IDbConnection connection, IDbTransaction transaction,
            Action<string> announce)
        {
            using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = """
                                  UPDATE "EntityAnalysisModelGatewayRule" g SET "Name" = @name
                                  FROM "EntityAnalysisModel" m
                                  WHERE m."Id" = g."EntityAnalysisModelId" AND m."Guid" = @guid
                                    AND g."Name" = @old AND coalesce(g."Deleted", 0) = 0
                                    AND NOT EXISTS (SELECT 1 FROM "EntityAnalysisModelGatewayRule" x
                                                    WHERE x."EntityAnalysisModelId" = g."EntityAnalysisModelId"
                                                      AND x."Name" = @name AND coalesce(x."Deleted", 0) = 0)
                                  """;

            Parameter(command, "name", GatewayRuleName);
            Parameter(command, "guid", Guid.Parse(SeedAnchors.ExampleModelGuid));
            Parameter(command, "old", GatewayRuleOldName);

            var rows = command.ExecuteNonQuery();

            if (rows > 0)
            {
                announce($"EntityAnalysisModelGatewayRule.Name: {rows} seeded gateway rule of the example model stored as a token.");
            }
        }

        private static List<StoredNameRow> ReadNames(IDbConnection connection, IDbTransaction transaction,
            StoredNameColumn column)
        {
            var rows = new List<StoredNameRow>();

            using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandTimeout = 0;
            command.CommandText = $"""
                                   SELECT "Id", "{column.ScopeColumn}", "Name", coalesce("Deleted", 0) = 0
                                   FROM "{column.Table}" WHERE "Name" IS NOT NULL
                                   """;

            using var reader = command.ExecuteReader();

            while (reader.Read())
            {
                rows.Add(new StoredNameRow(reader.GetInt32(0), reader.IsDBNull(1) ? null : reader.GetValue(1),
                    reader.GetString(2), reader.GetBoolean(3)));
            }

            return rows;
        }

        private static List<string> ReadRawValues(IDbConnection connection, IDbTransaction transaction,
            StoredReferenceColumn column)
        {
            var values = new List<string>();

            using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandTimeout = 0;
            command.CommandText = $"""
                                   SELECT DISTINCT "{column.Column}"::text FROM "{column.Table}"
                                   WHERE "{column.Column}" IS NOT NULL AND "{column.Column}" <> ''
                                     AND "{column.Column}" !~ '{AsciiToken}'
                                   """;

            using var reader = command.ExecuteReader();

            while (reader.Read())
            {
                values.Add(reader.GetString(0));
            }

            return values;
        }

        private static int? MaximumLength(IDbConnection connection, IDbTransaction transaction, string table,
            string column)
        {
            using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = """
                                  SELECT character_maximum_length FROM information_schema.columns
                                  WHERE table_schema = current_schema() AND table_name = @table AND column_name = @column
                                  """;

            Parameter(command, "table", table);
            Parameter(command, "column", column);

            var length = command.ExecuteScalar();

            return length is null or DBNull ? null : Convert.ToInt32(length);
        }

        private static int Update(IDbConnection connection, IDbTransaction transaction, string sql, Array keys,
            string[] values)
        {
            using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandTimeout = 0;
            command.CommandText = sql;

            Parameter(command, "keys", keys);
            Parameter(command, "values", values);

            return command.ExecuteNonQuery();
        }

        private static void Parameter(IDbCommand command, string name, object value)
        {
            var parameter = command.CreateParameter();
            parameter.ParameterName = name;
            parameter.Value = value;
            command.Parameters.Add(parameter);
        }
    }
}
