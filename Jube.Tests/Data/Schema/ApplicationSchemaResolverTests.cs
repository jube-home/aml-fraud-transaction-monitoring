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
using FluentAssertions;
using Jube.Data.Query.GetApplicationSchemaStateQuery;
using Jube.Data.Schema;
using Jube.Data.Schema.Exceptions;
using Jube.Data.Schema.Models;
using Xunit;

// ReSharper disable once CheckNamespace
namespace Jube.Test.DataSchema
{
    [Trait("Category", "Unit")]
    public sealed class ApplicationSchemaResolverTests
    {
        [Theory]
        [InlineData("$user,public", "public", "public", "public", false)]
        [InlineData("jube,public", "jube", "jube", "jube", false)]
        [InlineData("jube,public", "public", "public", "public", false)]
        [InlineData("jube,public", "jube", "", "jube", true)]
        [InlineData("jube,public", "public", "", "jube", true)]
        [InlineData("$user,public", "public", "", "public", true)]
        [InlineData("$user", null, "", "public", true)]
        [InlineData("", null, "", "public", true)]
        public void TheSchemaIsResolvedFromTheDatabaseAndTheConnection(string path, string? current, string found,
            string expected, bool isNew)
        {
            ApplicationSchemaResolver.Resolve(State(path, current, found))
                .Should().Be(new ApplicationSchemaResolution(expected, isNew));
        }

        [Theory]
        [InlineData("$user,public", "public", "jube", "Search Path=jube,public")]
        [InlineData("jube,public", "jube", "public", "Search Path=public")]
        [InlineData("jube,public", "jube", "jube,public", "more than one schema")]
        [InlineData("$user,public", "public", "public,jube", "more than one schema")]
        [InlineData("jube", null, "public", "current schema of the connection is empty")]
        public void AStateThatWouldMigrateTheWrongSchemaIsRefused(string path, string? current, string found,
            string message)
        {
            var resolve = () => ApplicationSchemaResolver.Resolve(State(path, current, found));

            resolve.Should().Throw<ApplicationSchemaStateException>().WithMessage($"*{message}*");
        }

        [Fact]
        public void AnotherSettingThatResolvesToADifferentSchemaIsRefusedByName()
        {
            var agrees = () => ApplicationSchemaResolver.AssertAgrees("ReportConnectionString",
                new ApplicationSchemaResolution("public", false), "jube");

            agrees.Should().Throw<ApplicationSchemaStateException>().WithMessage("*ReportConnectionString*");
        }

        private static GetApplicationSchemaStateQueryDto State(string path, string? current, string found)
        {
            return new GetApplicationSchemaStateQueryDto(
                path.Split(',', StringSplitOptions.RemoveEmptyEntries), current!,
                found.Split(',', StringSplitOptions.RemoveEmptyEntries));
        }
    }
}
