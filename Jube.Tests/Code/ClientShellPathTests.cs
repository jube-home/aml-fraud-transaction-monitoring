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
using Xunit;

namespace Jube.Test.Code;

[Trait("Category", "Unit")]
public sealed class ClientShellPathTests
{
    [Theory]
    [InlineData("/ /api/ApplicationLogEntry /")]
    [InlineData("/\t/api/CaseWorkflow")]
    [InlineData("//api/CaseWorkflow")]
    [InlineData("/;/api/CaseWorkflow")]
    [InlineData("/./api/CaseWorkflow")]
    [InlineData("/../api/CaseWorkflow")]
    [InlineData("/x/..;/api/CaseWorkflow")]
    [InlineData("/API /CaseWorkflow")]
    [InlineData("/api;x/CaseWorkflow")]
    [InlineData("/%2e/api/CaseWorkflow")]
    [InlineData("/%252e%252e/api/CaseWorkflow")]
    [InlineData("/x%2Fapi%2FCaseWorkflow")]
    [InlineData("/x\\api\\CaseWorkflow")]
    [InlineData("/cases/api")]
    public void APathWithAnApiSegmentAfterDecodingIsRecognised(string path)
    {
        ClientShellPath.NamesApi(path).Should().BeTrue();
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/cases")]
    [InlineData("/cases/42")]
    [InlineData("/administration/api-keys")]
    [InlineData("/apiary")]
    [InlineData("/ask-jooby/rapid")]
    [InlineData("/models/90c425fd-101a-420b-91d1-cb7a24a969cc")]
    public void AClientRouteIsNotRecognised(string path)
    {
        ClientShellPath.NamesApi(path).Should().BeFalse();
    }

    [Fact]
    public void APathThatKeepsDecodingIsTreatedAsAnApiPath()
    {
        ClientShellPath.NamesApi("/%25252525252e").Should().BeTrue();
    }
}