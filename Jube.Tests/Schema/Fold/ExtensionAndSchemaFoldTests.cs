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

using FluentAssertions;
using Jube.Schema.Fold.Models;
using Xunit;

namespace Jube.Test.Schema.Fold
{
    [Trait("Category", "Unit")]
    public sealed class ExtensionAndSchemaFoldTests
    {
        [Fact]
        public void ExtensionsAreRecordedOnceInOrderAndDropped()
        {
            var description = FoldSql.Fold("CREATE EXTENSION IF NOT EXISTS vector",
                "CREATE EXTENSION IF NOT EXISTS pg_trgm",
                "CREATE EXTENSION IF NOT EXISTS vector");

            description.Extensions.Should().Equal("pg_trgm", "vector");

            FoldSql.Fold("CREATE EXTENSION pg_trgm", "DROP EXTENSION pg_trgm").Extensions.Should().BeEmpty();
        }

        [Fact]
        public void ASchemaIsRecordedAndDroppingItDropsItsRelations()
        {
            var created = FoldSql.Fold("CREATE SCHEMA IF NOT EXISTS other", "CREATE SCHEMA IF NOT EXISTS other");

            var dropped = FoldSql.Fold("CREATE SCHEMA other", "CREATE TABLE other.t (a int)",
                "DROP SCHEMA other CASCADE");

            created.Schemas.Should().Equal("other", "public");
            created.Unhandled.Should().BeEmpty();
            dropped.Schemas.Should().Equal("public");
            dropped.Relations.Should().BeEmpty();
        }

        [Fact]
        public void CreatingAnExistingSchemaWithoutIfNotExistsIsReported()
        {
            FoldSql.Fold("CREATE SCHEMA other", "CREATE SCHEMA other").Unhandled.Should().ContainSingle().Which.Kind
                .Should().Be(UnhandledKind.ObjectAlreadyExists);
        }
    }
}