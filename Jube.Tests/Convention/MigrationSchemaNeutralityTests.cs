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

using System.Linq;
using System.Text.RegularExpressions;
using FluentAssertions;
using Jube.Schema.Recording.Models;
using Jube.Test.Schema.Recording;
using Xunit;

namespace Jube.Test.Convention
{
    [Trait("Category", "Unit")]
    [Collection("SchemaRecording")]
    public sealed class MigrationSchemaNeutralityTests(SchemaRecordingFixture recording)
    {
        private static readonly Regex schemaName = new("""
                                                       \bpublic\s*\.|'public'|"public"
                                                       """,
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex extension = new(@"\bCREATE\s+EXTENSION\b[^;]*",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        [Fact]
        public void NoRawMigrationStatementNamesTheApplicationSchema()
        {
            var raw = RawStatements().ToList();

            raw.Should().NotBeEmpty();

            raw.Where(w => schemaName.IsMatch(extension.Replace(w.Text, string.Empty)))
                .Select(s => $"{s.Migration}: {schemaName.Match(extension.Replace(s.Text, string.Empty)).Value}")
                .Should().BeEmpty(
                    "the application schema is chosen at start-up, so raw SQL names no schema and catalogue predicates use current_schema()");
        }

        [Fact]
        public void EveryExtensionIsCreatedInThePublicSchema()
        {
            var extensions = RawStatements()
                .SelectMany(s => extension.Matches(s.Text).Select(m => $"{s.Migration}: {m.Value}"))
                .ToList();

            extensions.Should().NotBeEmpty();
            extensions.Should().OnlyContain(c => c.EndsWith("WITH SCHEMA public"));
        }

        private System.Collections.Generic.IEnumerable<(string Migration, string Text)> RawStatements()
        {
            return recording.First.SelectMany(m => m.Statements
                .Where(w => w.Origin != StatementOrigin.FluentExpression)
                .Select(s => (m.Name, s.Text)));
        }
    }
}