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
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using FluentAssertions;
using Jube.Migrations.Branches.VueVapor.Helpers;
using Xunit;

namespace Jube.Test.Migrations
{
    [Trait("Category", "Unit")]
    public sealed class ContentSecurityPolicyMigrationTests
    {
        private static string ClientShell()
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);

            while (directory != null && !File.Exists(Path.Combine(directory.FullName, "Jube.sln")))
            {
                directory = directory.Parent;
            }

            directory.Should().NotBeNull();

            return File.ReadAllText(Path.Combine(directory!.FullName, "Jube.App", "Vue", "index.html"));
        }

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
        public void TheStatementIsValidSqlWhoseLiteralsAreTheHeaderAndBothPoliciesIntact()
        {
            Literals(SecurityData.BuildContentSecurityPolicySql()).Should().Equal(
                SecurityData.ContentSecurityPolicy,
                "Content-Security-Policy",
                SecurityData.StockContentSecurityPolicy);
        }

        [Fact]
        public void TheStatementOnlyReplacesTheStockPolicyAndNeverOneAPersonEdited()
        {
            SecurityData.BuildContentSecurityPolicySql().Should()
                .Contain("AND \"Value\" = '" + SecurityData.StockContentSecurityPolicy
                    .Replace("'", "''") + "'");
        }

        [Fact]
        public void ThePolicyAllowsScriptFromTheOriginOnlyWithNeitherInlineScriptNorEval()
        {
            const string policy = SecurityData.ContentSecurityPolicy;

            policy.Should().Contain("script-src 'self';");
            policy.Should().NotContain("unsafe-eval");
            policy.Should().NotContain("script-src 'self' 'unsafe-inline'");
            policy.Should().NotContain("script-src-elem").And.NotContain("script-src-attr");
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
        public void ThePolicyAllowsStyleFromTheOriginOnlyWithNoInlineStyle()
        {
            const string policy = SecurityData.ContentSecurityPolicy;

            policy.Should().Contain("style-src 'self';");
            policy.Should().NotContain("unsafe-inline");
            policy.Should().NotContain("unsafe-hashes");
            policy.Should().NotContain("nonce-");
            policy.Should().NotContain("style-src-elem").And.NotContain("style-src-attr");
        }

        [Fact]
        public void TheBuiltClientShellCarriesNoInlineScript()
        {
            var shell = ClientShell();

            Regex.Matches(shell, "<script(?![^>]*\\bsrc=)[^>]*>").Should().BeEmpty();
        }

        [Fact]
        public void TheBuiltClientShellCarriesNoInlineStyle()
        {
            var shell = ClientShell();

            Regex.Matches(shell, "<style[\\s>]").Should().BeEmpty();
            Regex.Matches(shell, "\\sstyle\\s*=").Should().BeEmpty();
        }
    }
}
