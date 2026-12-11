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

using System.IO;
using System.Text.Json;
using FluentAssertions;
using Jube.App.Code;
using Jube.Test.Security.PenTest;
using Microsoft.Extensions.FileProviders;
using Xunit;

namespace Jube.Test.Code;

[Trait("Category", "Unit")]
public sealed class ClientRouteTableTests
{
    private static readonly ClientRouteTable table = ClientRouteTable.Parse(
    [
        "/",
        "/cases",
        "/cases/:caseId(\\d+)",
        "/cases/quality",
        "/visualisation/:guid",
        "/administration/hubs/askJooby"
    ]);

    [Theory]
    [InlineData("/")]
    [InlineData("/cases")]
    [InlineData("/cases/")]
    [InlineData("/CASES")]
    [InlineData("/cases/42")]
    [InlineData("/cases/quality")]
    [InlineData("/visualisation/90c425fd-101a-420b-91d1-cb7a24a969cc")]
    [InlineData("/administration/hubs/askjooby")]
    public void APathOfAClientRouteMatches(string path)
    {
        table.Matches(path).Should().BeTrue();
    }

    [Theory]
    [InlineData("")]
    [InlineData("cases")]
    [InlineData("/anything")]
    [InlineData("/cases/x")]
    [InlineData("/cases/42/notes")]
    [InlineData("/cases//")]
    [InlineData("//cases")]
    [InlineData("/visualisation")]
    [InlineData("/visualisation/")]
    [InlineData("/visualisation/a/b")]
    [InlineData("/administration/hubs")]
    public void APathThatIsNotAClientRouteDoesNotMatch(string path)
    {
        table.Matches(path).Should().BeFalse();
    }

    [Theory]
    [InlineData("/:pathMatch(.*)*")]
    [InlineData("/files/:path+")]
    [InlineData("/optional/:id?")]
    [InlineData("/a//b")]
    [InlineData("relative")]
    [InlineData("/a(b)")]
    public void ARouteTheTableCannotMatchAsSingleSegmentsIsRefused(string path)
    {
        var parse = () => ClientRouteTable.Parse([path]);

        parse.Should().Throw<InvalidDataException>();
    }

    [Fact]
    public void AWebRootWithoutAManifestAnswersNoPathAsAClientRoute()
    {
        var directory = Directory.CreateTempSubdirectory("jube-client-routes-");

        try
        {
            using var provider = new PhysicalFileProvider(directory.FullName);

            var routes = ClientRouteTable.Read(provider);

            routes.Matches("/").Should().BeFalse();
            routes.Matches("/cases").Should().BeFalse();
        }
        finally
        {
            directory.Delete(true);
        }
    }

    [Fact]
    public void AManifestInTheWebRootIsReadAsTheRouteTable()
    {
        var directory = Directory.CreateTempSubdirectory("jube-client-routes-");

        try
        {
            File.WriteAllText(System.IO.Path.Combine(directory.FullName, ClientRouteTable.FileName),
                JsonSerializer.Serialize(new[] { "/", "/cases/:caseId(\\d+)" }));

            using var provider = new PhysicalFileProvider(directory.FullName);

            var routes = ClientRouteTable.Read(provider);

            routes.Matches("/cases/7").Should().BeTrue();
            routes.Matches("/anything").Should().BeFalse();
        }
        finally
        {
            directory.Delete(true);
        }
    }

    [Fact]
    public void TheManifestOfTheRouterParsesAndServesItsDeepLinks()
    {
        var manifest = File.ReadAllText(System.IO.Path.Combine(PenTestPaths.JubeAppDirectory, "Vue", "src",
            "router", "clientRoutes.json"));

        var routes = ClientRouteTable.Parse(JsonSerializer.Deserialize<string[]>(manifest)!);

        routes.Matches("/").Should().BeTrue();
        routes.Matches("/cases/42").Should().BeTrue();
        routes.Matches("/ask-jooby").Should().BeTrue();
        routes.Matches("/visualisation/90c425fd-101a-420b-91d1-cb7a24a969cc").Should().BeTrue();
        routes.Matches("/anything").Should().BeFalse();
        routes.Matches("/cases/x").Should().BeFalse();
    }
}
