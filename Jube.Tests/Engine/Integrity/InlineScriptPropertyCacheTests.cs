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
using Jube.Engine.Integrity;
using Xunit;

namespace Jube.Test.Engine.Integrity
{
    [Trait("Category", "Unit")]
    public sealed class InlineScriptPropertyCacheTests
    {
        private static string Code(string name)
        {
            return $$"""
                     public class Group
                     {
                         [ReportTable]
                         public string {{name}} { get; set; }
                     }
                     """;
        }

        [Fact]
        public void ASecondCaptureOfTheSameScriptReturnsTheParsedPropertiesWithoutParsingAgain()
        {
            var code = Code("Cached" + Guid.NewGuid().ToString("N"));

            var first = InlineScriptPropertyCache.PublicProperties(code, true);
            var second = InlineScriptPropertyCache.PublicProperties(new string(code.AsSpan()), true);

            second.Should().BeSameAs(first);
            first.Should().ContainSingle().Which.Value.ReportTable.Should().BeTrue();
        }

        [Fact]
        public void AChangedScriptIsParsedAgain()
        {
            var name = "Changed" + Guid.NewGuid().ToString("N");

            var before = InlineScriptPropertyCache.PublicProperties(Code(name), true);
            var after = InlineScriptPropertyCache.PublicProperties(Code(name + "Two"), true);

            after.Should().NotBeSameAs(before);
            after.Should().ContainKey(name + "Two");
            before.Should().ContainKey(name);
        }

        [Fact]
        public void TheSameTextInTheOtherLanguageIsNotMistakenForTheCachedParse()
        {
            var code = Code("Language" + Guid.NewGuid().ToString("N"));

            InlineScriptPropertyCache.PublicProperties(code, true)
                .Should().NotBeSameAs(InlineScriptPropertyCache.PublicProperties(code, false));
        }
    }
}
