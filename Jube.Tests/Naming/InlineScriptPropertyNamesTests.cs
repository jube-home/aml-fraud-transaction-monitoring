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
using FluentAssertions;
using Jube.Data.Helpers;
using Jube.Data.Naming;
using Jube.Data.Query.ArchiveKeyLookup;
using Xunit;

namespace Jube.Test.Naming
{
    [Trait("Category", "Unit")]
    public sealed class InlineScriptPropertyNamesTests
    {
        public static IEnumerable<object[]> CSharpNames()
        {
            yield return ["Customer_Ref", true];
            yield return ["_Private", true];
            yield return ["Caf\u00e9", true];
            yield return ["\u0924\u093e\u0930\u0940\u0916", true];
            yield return ["Joined\u203Fname", false];
            yield return ["Roman\u2167", false];
            yield return ["Zero\u200Dwidth", false];
            yield return ["@class", false];
        }

        [Theory]
        [MemberData(nameof(CSharpNames))]
        public void ACSharpPropertyIsReportedExactlyWhenTheArchiveKeyOfItsNameWouldChange(string name, bool isToken)
        {
            var code = $"public class Script {{ public string {name} {{ get; set; }} }}";

            var found = InlineScriptPropertyNames.ThatAreNotTokens(code, true);

            found.Count.Should().Be(isToken ? 0 : 1);
            (ArchiveKeyKindDescriptor.KeyOf(name) == name).Should().Be(isToken);

            foreach (var property in SyntaxTreeHelpers.GetPublicProperties(code, true).Keys)
            {
                found.Contains(property).Should().Be(ArchiveKeyKindDescriptor.KeyOf(property) != property);
            }
        }

        [Fact]
        public void APropertyOfAVisualBasicScriptIsReportedWhenItsNameIsNotAToken()
        {
            const string code =
                "Public Class Script\n    Public Property Joined\u203Fname As String\n    Public Property Plain_Name As String\nEnd Class";

            InlineScriptPropertyNames.ThatAreNotTokens(code, false).Should().Equal("Joined\u203Fname");
        }

        [Fact]
        public void OnlyPublicPropertiesCountAndAnEmptyScriptHasNone()
        {
            InlineScriptPropertyNames.ThatAreNotTokens(
                "public class Script { private string Joined\u203Fname { get; set; } }",
                true).Should().BeEmpty();
            InlineScriptPropertyNames.ThatAreNotTokens(null, true).Should().BeEmpty();
            InlineScriptPropertyNames.ThatAreNotTokens("  ", false).Should().BeEmpty();
        }

        [Fact]
        public void TheNamesAreReportedInOrdinalOrder()
        {
            const string code =
                "public class Script { public string B\u203Fb { get; set; } public string A\u203Fa { get; set; } }";

            InlineScriptPropertyNames.ThatAreNotTokens(code, true).Should().Equal("A\u203Fa", "B\u203Fb");
        }
    }
}