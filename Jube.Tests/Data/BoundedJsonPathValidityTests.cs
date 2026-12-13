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
using Jube.Data.Helpers;
using Xunit;

// ReSharper disable once CheckNamespace
namespace Jube.Test.JsonPathValidity
{
    [Trait("Category", "Unit")]
    public sealed class BoundedJsonPathValidityTests
    {
        [Theory]
        [InlineData("$.a")]
        [InlineData("$.a.b.c")]
        [InlineData("$.a[0]")]
        [InlineData("$.a[-1]")]
        [InlineData("$.a[*]")]
        [InlineData("$.a[0:2]")]
        [InlineData("$..a")]
        [InlineData("$['a b']")]
        [InlineData("$.a['b']")]
        [InlineData("$.a[?(@.b == 1)]")]
        [InlineData("$.a[?(@.b > 1 && @.c < 2)].d")]
        [InlineData("$.a[?(@.b =~ /x/)]")]
        [InlineData("a")]
        [InlineData("a.b")]
        [InlineData("$")]
        public void AValidJsonPathIsValid(string path)
        {
            BoundedJsonPath.IsValid(path).Should().BeTrue();
        }

        [Theory]
        [InlineData("$.a[")]
        [InlineData("$.a[?(")]
        [InlineData("$['a")]
        public void AMalformedJsonPathIsNotValid(string path)
        {
            BoundedJsonPath.IsValid(path).Should().BeFalse();
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void ABlankPathIsNotValid(string path)
        {
            BoundedJsonPath.IsValid(path).Should().BeFalse();
        }

        [Theory]
        [InlineData("$.TxnId")]
        [InlineData("$.a[?(@.b == 1)].c")]
        [InlineData("$..x")]
        public void APathThatIsValidIsAlsoSelectableAgainstADocumentWithoutThrowing(string path)
        {
            var document = Newtonsoft.Json.Linq.JObject.Parse("{\"TxnId\":\"1\",\"a\":[{\"b\":1,\"c\":2}],\"x\":3}");

            var act = () => BoundedJsonPath.Select(document, path);

            act.Should().NotThrow();
        }

        [Fact]
        public void ValidityIsDecidedWithoutNeedingADocumentAndWithoutSideEffects()
        {
            for (var i = 0; i < 1000; i++)
            {
                BoundedJsonPath.IsValid("$.a.b[" + i + "]").Should().BeTrue();
            }
        }
    }
}
