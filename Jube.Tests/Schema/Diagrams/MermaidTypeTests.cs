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
using Jube.Schema.Diagrams;
using Xunit;

namespace Jube.Test.Schema.Diagrams
{
    [Trait("Category", "Unit")]
    public sealed class MermaidTypeTests
    {
        [Theory]
        [InlineData("integer", "int")]
        [InlineData("bigint", "bigint")]
        [InlineData("smallint", "smallint")]
        [InlineData("boolean", "bool")]
        [InlineData("text", "text")]
        [InlineData("uuid", "uuid")]
        [InlineData("jsonb", "jsonb")]
        [InlineData("bytea", "bytea")]
        [InlineData("character varying(64)", "varchar(64)")]
        [InlineData("character varying", "varchar")]
        [InlineData("character(3)", "char(3)")]
        [InlineData("numeric(18,2)", "numeric_18_2")]
        [InlineData("numeric(18, 2)", "numeric_18_2")]
        [InlineData("double precision", "double")]
        [InlineData("timestamp without time zone", "timestamp")]
        [InlineData("timestamp(3) without time zone", "timestamp(3)")]
        [InlineData("timestamp with time zone", "timestamptz")]
        [InlineData("vector(1024)", "vector(1024)")]
        [InlineData("text[]", "text_array")]
        [InlineData("integer[][]", "int_array_array")]
        [InlineData("INTEGER", "int")]
        [InlineData("  uuid  ", "uuid")]
        [InlineData("", "unknown")]
        [InlineData("9weird type!", "t_9weird_type")]
        public void ADatabaseTypeIsRenderedInAFormMermaidAccepts(string type, string expected)
        {
            MermaidTypes.Map(type).Should().Be(expected);
        }

        [Theory]
        [InlineData("character varying(64)")]
        [InlineData("numeric(18,2)")]
        [InlineData("timestamp(6) with time zone")]
        [InlineData("some \"odd\" type[]")]
        public void EveryMappedTypeMatchesTheShapeMermaidAcceptsForAnAttributeType(string type)
        {
            MermaidTypes.Map(type).Should().MatchRegex(@"^[A-Za-z_][A-Za-z0-9_]*(\([0-9]+\))?$");
        }
    }
}
