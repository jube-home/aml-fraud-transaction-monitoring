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

using System.Collections.Generic;
using System.Text;
using FluentAssertions;
using Jube.Migrations.Branches.VueVapor;
using Jube.Migrations.Branches.WatcherMap;
using Xunit;

namespace Jube.Test.Migrations
{
    [Trait("Category", "Unit")]
    public sealed class TightenContentSecurityPolicyScriptSourceMigrationTests
    {
        private static List<string> Literals(string sql)
        {
            var found = new List<string>();
            var current = new StringBuilder();
            var inside = false;

            for (var index = 0; index < sql.Length; index++)
            {
                var character = sql[index];

                if (!inside)
                {
                    inside = character == '\'';

                    continue;
                }

                if (character != '\'')
                {
                    current.Append(character);

                    continue;
                }

                if (index + 1 < sql.Length && sql[index + 1] == '\'')
                {
                    current.Append('\'');
                    index++;

                    continue;
                }

                found.Add(current.ToString());
                current.Clear();
                inside = false;
            }

            inside.Should().BeFalse("every string literal in the statement must be closed");

            return found;
        }

        [Fact]
        public void ThePreviousPolicyIsExactlyWhatTheEarlierMigrationLeftBehind()
        {
            TightenContentSecurityPolicyScriptSource.PreviousContentSecurityPolicy.Should()
                .Be(RemoveRemoteTileHostsFromContentSecurityPolicy.ContentSecurityPolicy);
        }

        [Fact]
        public void TheStatementIsValidSqlWhoseLiteralsAreTheHeaderAndBothPoliciesIntact()
        {
            Literals(TightenContentSecurityPolicyScriptSource.BuildSql()).Should().Equal(
                TightenContentSecurityPolicyScriptSource.ContentSecurityPolicy,
                "Content-Security-Policy",
                TightenContentSecurityPolicyScriptSource.PreviousContentSecurityPolicy);
        }

        [Fact]
        public void TheStatementOnlyReplacesTheStockPolicyAndNeverOneAPersonEdited()
        {
            TightenContentSecurityPolicyScriptSource.BuildSql().Should()
                .Contain("AND \"Value\" = '" + TightenContentSecurityPolicyScriptSource.PreviousContentSecurityPolicy
                    .Replace("'", "''") + "'");
        }

        [Fact]
        public void ThePolicyNoLongerAllowsInlineScriptButKeepsEvalForTheQueryBuilderAndEverythingElse()
        {
            var policy = TightenContentSecurityPolicyScriptSource.ContentSecurityPolicy;

            policy.Should().Contain("script-src 'self' 'unsafe-eval';");
            policy.Should().NotContain("script-src 'self' 'unsafe-inline'");
            policy.Should().Contain("style-src 'self' 'unsafe-inline';");
            policy.Should().Contain("default-src 'self'");
            policy.Should().Contain("connect-src 'self';");
            policy.Should().Contain("worker-src 'self' blob:");
            policy.Should().Contain("img-src 'self' data: blob:;");
            policy.Should().Contain("frame-ancestors 'none'");
            policy.Should().Contain("base-uri 'self'");
            policy.Should().Contain("form-action 'self'");
            policy.Should().NotContain("http://").And.NotContain("https://");
        }

        [Fact]
        public void TheBuiltClientShellCarriesNoInlineScript()
        {
            var directory = new System.IO.DirectoryInfo(System.AppContext.BaseDirectory);

            while (directory != null && !System.IO.File.Exists(System.IO.Path.Combine(directory.FullName, "Jube.sln")))
            {
                directory = directory.Parent;
            }

            directory.Should().NotBeNull();

            var shell = System.IO.File.ReadAllText(System.IO.Path.Combine(directory!.FullName, "Jube.App", "Vue",
                "index.html"));

            System.Text.RegularExpressions.Regex.Matches(shell, "<script(?![^>]*\\bsrc=)[^>]*>").Should().BeEmpty();
        }
    }
}
