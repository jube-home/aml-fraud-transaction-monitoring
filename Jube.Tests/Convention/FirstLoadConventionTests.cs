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
using System.IO;
using System.Linq;
using FluentAssertions;
using Jube.App.Code;
using Jube.Test.Code;
using Jube.Test.Security.PenTest;
using Microsoft.Extensions.FileProviders;
using Xunit;

namespace Jube.Test.Convention;

[Trait("Category", "Convention")]
public sealed class FirstLoadConventionTests : IDisposable
{
    private readonly string webRoot =
        Path.Join(Path.GetTempPath(), "jube-first-load-" + Guid.NewGuid().ToString("N"));

    public FirstLoadConventionTests()
    {
        Directory.CreateDirectory(webRoot);
    }

    public void Dispose()
    {
        Directory.Delete(webRoot, true);
    }

    private static string Source(params string[] segments)
    {
        return File.ReadAllText(Path.Join([PenTestPaths.RepositoryRoot, .. segments]));
    }

    [Fact]
    public void TheBuildIdentifierIsReadFromDiskOnceHoweverManyRequestsAskForIt()
    {
        File.WriteAllText(Path.Join(webRoot, ClientBuildId.FileName), "777");

        using var physical = new PhysicalFileProvider(webRoot);
        var provider = new CountingFileProvider(physical);

        for (var request = 0; request < 50; request++)
        {
            ClientBuildId.Read(provider).Should().Be("777");
        }

        provider.Lookups.Should().Be(1);
    }

    [Fact]
    public void PublishingTheBuildToTheSharedStoreRunsOffTheStartupThread()
    {
        var coordinator = Source("Jube.TaskCancellation", "TaskCoordinator.cs");
        var startup = Source("Jube.App", "Startup.cs");

        coordinator.Should().Contain("var task = Task.Run(async () =>");
        startup.Should().Contain("_ = taskCoordinator.RunAsync(name, start, token);");
        startup.Should().Contain("services.GetRequiredService<ClientAssetPublisher>().StartPublishAsync, stopping");
    }

    [Fact]
    public void TheBuildAssetMiddlewareDoesNoFileWorkOfItsOwnOnTheRequestPath()
    {
        var middleware = Source("Jube.App", "Middlewares", "ClientBuildAssetMiddleware.cs");

        middleware.Should().NotContain("File.");
        middleware.Should().NotContain("GetFileInfo");
        middleware.Should().NotContain("GetDirectoryContents");
    }

    [Fact]
    public void TheBrowserBundleStaysOneFileThatIsNotPreloadedChunkByChunk()
    {
        var config = Source("Jube.App", "Vue", "vite.config.ts");

        config.Should().Contain("inlineDynamicImports: true");
        config.Should().Contain("modulePreload: false");
    }

    [Fact]
    public void TheTableAnalyserRunsOnceAfterTheMigrationsAndNeverFromARequestHandler()
    {
        var callers = Directory.EnumerateFiles(Path.Join(PenTestPaths.RepositoryRoot, "Jube.App"), "*.cs",
                SearchOption.AllDirectories)
            .Where(p => !p.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar)
                        && !p.Contains(Path.DirectorySeparatorChar + "bin" + Path.DirectorySeparatorChar))
            .Where(p => File.ReadAllText(p).Contains("UnanalysedTableAnalyser.Run("))
            .Select(Path.GetFileName)
            .ToList();

        callers.Should().Equal("Startup.cs");
    }
}