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

using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using FluentAssertions;
using Jube.App.Code;
using Jube.Test.Migrations;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Primitives;
using Xunit;

namespace Jube.Test.Code;

[Trait("Category", "Unit")]
public sealed class LegacyPageRedirectsTests
{
    private static QueryCollection Query(params (string Key, string Value)[] values)
    {
        return new QueryCollection(values.ToDictionary(v => v.Key, v => new StringValues(v.Value)));
    }

    private static ClientRouteTable Routes()
    {
        var file = Path.Combine(SqlScriptSteps.SolutionDirectory(), "Jube.App", "wwwroot", ClientRouteTable.FileName);

        return ClientRouteTable.Parse(JsonSerializer.Deserialize<List<string>>(File.ReadAllText(file))!);
    }

    [Fact]
    public void EveryVersionOnePageHasATarget()
    {
        LegacyPageRedirects.Targets.Should().HaveCount(101);
    }

    [Fact]
    public void EveryTargetIsAClientRoute()
    {
        var routes = Routes();

        LegacyPageRedirects.Targets.Values.Distinct().Where(target => !routes.Matches(target)).Should().BeEmpty();
    }

    [Theory]
    [InlineData("/Case/Case", "CaseId", "42", "/cases/42")]
    [InlineData("/Administration/Preservation", "tab", "move", "/administration/preservation")]
    [InlineData("/case/case", "CaseId", "x", "/cases")]
    [InlineData("/Visualisation/Visualisation", "Guid", "90c425fd-101a-420b-91d1-cb7a24a969cc",
        "/visualisation/90c425fd-101a-420b-91d1-cb7a24a969cc")]
    [InlineData("/Account/Login", "RedirectUrl", "/Case/Case?CaseId=1", "/login?redirect=%2FCase%2FCase%3FCaseId%3D1")]
    [InlineData("/Account/Login", "RedirectUrl", "//evil.example", "/login")]
    [InlineData("/Account/Login", "RedirectUrl", "https://evil.example", "/login")]
    [InlineData("/Account/Login", "RedirectUrl", "/\\evil.example", "/login")]
    public void APageAddressWithItsParametersIsCarriedOver(string path, string key, string value, string expected)
    {
        LegacyPageRedirects.Resolve(path, Query((key, value))).Should().Be(expected);
    }

    [Theory]
    [InlineData("/cases")]
    [InlineData("/api/Case")]
    [InlineData("/Unknown/Page")]
        [InlineData("/administration/preservation")]
        [InlineData("/administration/preservation/")]
    public void AnAddressThatWasNotAVersionOnePageIsLeftAlone(string path)
    {
        LegacyPageRedirects.Resolve(path, Query()).Should().BeNull();
    }
}