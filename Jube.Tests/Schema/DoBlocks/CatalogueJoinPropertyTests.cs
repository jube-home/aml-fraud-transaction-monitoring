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
using System.Linq;
using FluentAssertions;
using Jube.Test.Schema.Recording;
using Xunit;

namespace Jube.Test.Schema.DoBlocks
{
    [Trait("Category", "Unit")]
    [Collection("SchemaRecording")]
    public sealed class CatalogueJoinPropertyTests(SchemaRecordingFixture fx)
    {
        private const string ColumnComments = """
                                              DECLARE r record;
                                              BEGIN
                                                  FOR r IN SELECT c.relname AS table_name, a.attname AS column_name, d.description
                                                           FROM pg_description d
                                                           JOIN pg_class c ON c.oid = d.objoid AND d.objsubid > 0
                                                           JOIN pg_attribute a ON a.attrelid = c.oid AND a.attnum = d.objsubid
                                                           JOIN pg_namespace n ON n.oid = c.relnamespace
                                                           WHERE n.nspname = 'public' AND c.relkind IN ('r', 'p') AND d.description ~ 'Deleted|Active'
                                                  LOOP
                                                      EXECUTE r.table_name || '|' || r.column_name || '|' || r.description;
                                                  END LOOP;
                                              END
                                              """;

        [Fact]
        public void TheThreeWayJoinOverTheWholeRealSchemaReturnsExactlyTheCommentedColumnsThatMatch()
        {
            var relations = fx.Description.Relations;

            var executed = DoBlockHarness.ExecutedOver(ColumnComments, relations);

            var expected = relations.Where(r => r.Schema == "public")
                .SelectMany(r => r.Columns.Where(c => c.Comment != null &&
                                                      System.Text.RegularExpressions.Regex.IsMatch(c.Comment,
                                                          "Deleted|Active"))
                    .Select(c => r.Name + "|" + c.Name + "|" + c.Comment))
                .Order(StringComparer.Ordinal).ToList();

            executed.Order(StringComparer.Ordinal).Should().Equal(expected);
            executed.Should().HaveCountGreaterThan(100);
        }

        [Fact]
        public void EveryTableThatHasAColumnIsListedByTheLoopOverTheWholeRealSchema()
        {
            var executed = DoBlockHarness.ExecutedOver("""
                                                       DECLARE r record;
                                                       BEGIN
                                                           FOR r IN SELECT table_name FROM information_schema.columns
                                                                    WHERE table_schema = 'public' AND column_name = 'Deleted' LOOP
                                                               EXECUTE r.table_name;
                                                           END LOOP;
                                                       END
                                                       """, fx.Description.Relations);

            executed.Should().Equal(fx.Description.Relations
                .Where(r => r.Schema == "public" && r.Columns.Any(c => c.Name == "Deleted"))
                .Select(r => r.Name).Order(StringComparer.Ordinal));
        }

        [Fact]
        public void TheIndexesJoinOverTheWholeRealSchemaListsEveryIndexOfEveryTableOnceByRegclass()
        {
            var table = fx.Description.Relations.First(r => r.Indexes.Length > 3 && r.Schema == "public");

            var executed = DoBlockHarness.ExecutedOver($"""
                                                        DECLARE r record;
                                                        BEGIN
                                                            FOR r IN SELECT c.relname FROM pg_index i JOIN pg_class c ON c.oid = i.indexrelid
                                                                     WHERE i.indrelid = format('public.%I', '{table.Name}')::regclass LOOP
                                                                EXECUTE r.relname;
                                                            END LOOP;
                                                        END
                                                        """, fx.Description.Relations);

            executed.Order(StringComparer.Ordinal).Should()
                .Equal(table.Indexes.Select(i => i.Name).Order(StringComparer.Ordinal));
        }

        [Fact]
        public void TheCommentsOfTheVersionTablesAreFoundThroughTheLeftTrimJoinOfTheRealCompletionBlock()
        {
            var executed = DoBlockHarness.ExecutedOver("""
                                                       DECLARE v_row record;
                                                       BEGIN
                                                           FOR v_row IN
                                                               SELECT v.relname AS version_table, a.attname AS column_name,
                                                                      col_description(l.oid, b.attnum) AS description
                                                               FROM pg_class v
                                                                        JOIN pg_namespace n ON n.oid = v.relnamespace AND n.nspname = 'public'
                                                                        JOIN pg_class l ON l.relnamespace = v.relnamespace AND l.relname = left(v.relname, -7)
                                                                        JOIN pg_attribute a ON a.attrelid = v.oid AND a.attnum > 0 AND NOT a.attisdropped
                                                                        JOIN pg_attribute b ON b.attrelid = l.oid AND b.attname = a.attname AND NOT b.attisdropped
                                                               WHERE v.relname LIKE '%Version' AND col_description(b.attrelid, b.attnum) IS NOT NULL
                                                           LOOP
                                                               EXECUTE v_row.version_table || '.' || v_row.column_name;
                                                           END LOOP;
                                                       END
                                                       """, fx.Description.Relations);

            var byName = fx.Description.Relations.Where(r => r.Schema == "public").ToDictionary(r => r.Name);

            var expected = byName.Values.Where(v =>
                    v.Name.EndsWith("Version", StringComparison.Ordinal) && v.Name.Length > 7 &&
                    byName.ContainsKey(v.Name[..^7]))
                .SelectMany(v => v.Columns.Where(a => byName[v.Name[..^7]].Columns.Any(b => b.Name == a.Name &&
                        b.Comment != null))
                    .Select(a => v.Name + "." + a.Name)).Order(StringComparer.Ordinal).ToList();

            executed.Order(StringComparer.Ordinal).Should().Equal(expected);
            executed.Should().NotBeEmpty();
        }
    }
}