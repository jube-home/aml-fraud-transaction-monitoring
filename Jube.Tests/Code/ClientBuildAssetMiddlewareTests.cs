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
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.App.Code;
using Jube.App.Middlewares;
using Jube.BackgroundJobs.PlatformHold;
using Jube.Cache;
using log4net;
using Microsoft.AspNetCore.Http;
using Xunit;

namespace Jube.Test.Code;

[Trait("Category", "Unit")]
[Collection("PlatformHoldGate")]
public sealed class ClientBuildAssetMiddlewareTests : IDisposable, IAsyncLifetime
{
    private readonly string oldRoot = Path.Join(Path.GetTempPath(), "jube-mw-old-" + Guid.NewGuid().ToString("N"));
    private readonly string newRoot = Path.Join(Path.GetTempPath(), "jube-mw-new-" + Guid.NewGuid().ToString("N"));
    private readonly FakeRespDatabase shared = new();

    public ClientBuildAssetMiddlewareTests()
    {
        foreach (var root in new[] { oldRoot, newRoot })
        {
            Directory.CreateDirectory(Path.Join(root, "images"));
        }

        File.WriteAllText(Path.Join(oldRoot, "build-id.txt"), "100");
        File.WriteAllText(Path.Join(oldRoot, "images/jooby.png"), "old-image");
        File.WriteAllText(Path.Join(newRoot, "build-id.txt"), "200");
        File.WriteAllText(Path.Join(newRoot, "images/jooby.png"), "new-image");
    }

    public Task InitializeAsync()
    {
        return StoreFor(oldRoot).PublishAsync();
    }

    public Task DisposeAsync()
    {
        return Task.CompletedTask;
    }

    public void Dispose()
    {
        PlatformHoldGate.Reset();
        Directory.Delete(oldRoot, true);
        Directory.Delete(newRoot, true);
    }

    private ClientAssetStore StoreFor(string root)
    {
        var cacheService = (CacheService)RuntimeHelpers.GetUninitializedObject(typeof(CacheService));

        cacheService.ResilientRespResilientRespDatabase = FakeRespDatabase.Create(shared);

        return new ClientAssetStore(cacheService, new FakeWebHostEnvironment(root),
            LogManager.GetLogger(typeof(ClientBuildAssetMiddlewareTests)));
    }

    private async Task<(DefaultHttpContext Context, bool NextCalled, string Body)> RunAsync(string path, string? cookie,
        string method = "GET")
    {
        var context = new DefaultHttpContext
        {
            Request = { Method = method, Path = path },
            Response = { Body = new MemoryStream() }
        };

        if (cookie != null)
        {
            context.Request.Headers.Cookie = $"jube-build={cookie}";
        }

        var nextCalled = false;
        var middleware = new ClientBuildAssetMiddleware(_ =>
        {
            nextCalled = true;

            return Task.CompletedTask;
        }, StoreFor(newRoot), new FakeWebHostEnvironment(newRoot));

        await middleware.InvokeAsync(context);

        context.Response.Body.Position = 0;

        using var reader = new StreamReader(context.Response.Body, Encoding.UTF8, true, -1, true);

        return (context, nextCalled, await reader.ReadToEndAsync());
    }

    [Fact]
    public async Task ATabOnAnOlderBuildGetsThatBuildsFileFromTheStoreAsync()
    {
        var result = await RunAsync("/images/jooby.png", "100");

        result.NextCalled.Should().BeFalse();
        result.Body.Should().Be("old-image");
        result.Context.Response.ContentType.Should().Be("image/png");
        result.Context.Response.Headers.CacheControl.ToString().Should().Be("no-cache");
    }

    [Fact]
    public async Task ATabOnThisReplicasOwnBuildIsLeftToTheNormalStaticFilesAsync()
    {
        (await RunAsync("/images/jooby.png", "200")).NextCalled.Should().BeTrue();
    }

    [Fact]
    public async Task ARequestWithNoBuildCookieIsLeftToTheNormalStaticFilesAsync()
    {
        (await RunAsync("/images/jooby.png", null)).NextCalled.Should().BeTrue();
    }

    [Fact]
    public async Task AFileTheOlderBuildNeverHadFallsThroughToThisReplicaAsync()
    {
        (await RunAsync("/images/new-only.png", "100")).NextCalled.Should().BeTrue();
    }

    [Theory]
    [InlineData("/api/Models")]
    [InlineData("/images/jooby.png", "POST")]
    public async Task ApiCallsAndWritesAreNeverServedFromTheStoreAsync(string path, string method = "GET")
    {
        (await RunAsync(path, "100", method)).NextCalled.Should().BeTrue();
    }

    [Fact]
    public async Task ABadCookieIsIgnoredAsync()
    {
        (await RunAsync("/images/jooby.png", "1x0")).NextCalled.Should().BeTrue();
    }

    [Fact]
    public async Task WhileThePlatformIsHeldAnOlderBuildIsLeftToTheNormalStaticFilesAndTheStoreIsNotReadAsync()
    {
        var before = Volatile.Read(ref shared.Calls[0]);

        PlatformHoldGate.Set(true);

        var result = await RunAsync("/images/jooby.png", "100");

        result.NextCalled.Should().BeTrue();
        result.Body.Should().BeEmpty();
        Volatile.Read(ref shared.Calls[0]).Should().Be(before);
    }
}