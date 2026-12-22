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
using Jube.App.Code;
using Jube.Test.Infrastructure;
using Xunit;

namespace Jube.Test.Code;

[Trait("Category", "Unit")]
public sealed class AllowedHostListTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ; , ")]
    public void NoValueMeansTheMachineItselfOnly(string? value)
    {
        AllowedHostList.Parse(value!).Should().Equal("localhost", "127.0.0.1", "[::1]");
    }

    [Fact]
    public void AListIsSplitOnSemicolonsAndCommasTrimmedAndDeduplicated()
    {
        AllowedHostList.Parse(" jube.example.com ;localhost,*.corp.example; JUBE.example.com")
            .Should().Equal("jube.example.com", "localhost", "*.corp.example");
    }

    [Fact]
    public void AnExplicitWildcardIsKeptAsTheOperatorsChoice()
    {
        AllowedHostList.Parse("*").Should().Equal("*");
    }

    [Fact]
    public void TheDynamicEnvironmentDefaultIsTheMachineItself()
    {
        AllowedHostList.Parse(TestDynamicEnvironment.Create(applyHostDefaults: false)
                .AppSettings(AllowedHostList.SettingName))
            .Should().Equal(AllowedHostList.LocalHosts);
    }
}