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
using FluentAssertions;
using Jube.Service.Query.EntityAnalysisModelInvokeExample;
using Jube.Service.Query.EntityAnalysisModelInvokeExample.Models;
using Xunit;

namespace Jube.Test.Service.Query.EntityAnalysisModelInvokeExample
{
    [Trait("Category", "Unit")]
    public sealed class InvokeExamplePathTests
    {
        [Theory]
        [InlineData("$.a.b")]
        [InlineData("a.b")]
        [InlineData("  $['a'][\"b\"]  ")]
        public void AJsonPathIsReadAsItsNamedSteps(string path)
        {
            InvokeExamplePath.ParseJson(path)!.Select(step => step.Name).Should().Equal("a", "b");
        }

        [Fact]
        public void AJsonIndexIsAStepOfItsOwn()
        {
            InvokeExamplePath.ParseJson("$.a[2]").Should().Equal(new InvokeExampleStep("a", null, false),
                new InvokeExampleStep(string.Empty, 2, false));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("$")]
        [InlineData("$[0]")]
        [InlineData("$..a")]
        [InlineData("$.a[*]")]
        [InlineData("$.a[?(@.b)]")]
        [InlineData("$.a[51]")]
        public void AJsonPathThatCannotBeWrittenIsRefused(string? path)
        {
            InvokeExamplePath.ParseJson(path).Should().BeNull();
        }

        [Fact]
        public void TheArrayIndexAndStepLimitsAreInclusive()
        {
            InvokeExamplePath.ParseJson($"$.a[{InvokeExamplePath.MaximumArrayIndex}]").Should().NotBeNull();
            InvokeExamplePath.ParseJson(string.Join('.', Enumerable.Repeat("a", 32))).Should().HaveCount(32);
            InvokeExamplePath.ParseJson(string.Join('.', Enumerable.Repeat("a", 33))).Should().BeNull();
            InvokeExamplePath.ParseXml(string.Join('/', Enumerable.Repeat("a", 33))).Should().BeNull();
        }

        [Fact]
        public void AnXPathIsReadAsElementsIndexesAndAFinalAttribute()
        {
            InvokeExamplePath.ParseXml("/a/b[2]/@c").Should().Equal(new InvokeExampleStep("a", null, false),
                new InvokeExampleStep("b", 2, false), new InvokeExampleStep("c", null, true));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("/")]
        [InlineData("//a")]
        [InlineData("/@a")]
        [InlineData("/a/@b/c")]
        [InlineData("/a[2]")]
        [InlineData("/a/b[0]")]
        [InlineData("/a/b[51]")]
        [InlineData("/a/@b[1]")]
        [InlineData("/a/*")]
        [InlineData("/a/p:b")]
        [InlineData("/a/@xmlns")]
        public void AnXPathThatCannotBeWrittenIsRefused(string? path)
        {
            InvokeExamplePath.ParseXml(path).Should().BeNull();
        }
    }
}