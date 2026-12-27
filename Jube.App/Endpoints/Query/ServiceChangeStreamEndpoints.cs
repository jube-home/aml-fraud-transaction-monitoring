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
using System.Threading;
using System.Threading.Tasks;
using Jube.App.Code;
using Jube.App.Code.ServiceChange;
using Jube.Data.Context;
using Jube.Data.Security;
using Jube.Service.Exceptions.Query.ServiceChangeStream;
using Jube.Service.Query.ServiceChangeStream;
using log4net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Localization;

namespace Jube.App.Endpoints.Query
{
    public static class ServiceChangeStreamEndpoints
    {
        private const string Base = "/api/ServiceChange";

        public static void MapServiceChangeStreamEndpoints(this IEndpointRouteBuilder endpoints)
        {
            var group = endpoints.MapGroup(Base)
                .RequireAuthorization()
                .WithTags("ServiceChange");

            group.MapGet("Stream", StreamAsync)
                .WithName("ServiceChangeStream");
        }

        private static async Task StreamAsync(HttpContext httpContext, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
            IStringLocalizerFactory stringLocalizerFactory, ServiceChangeStreamRegistry registry,
            IWebHostEnvironment webHostEnvironment, ClientAssetStore clientAssetStore,
            IHostApplicationLifetime lifetime, CancellationToken token)
        {
            var user = httpContext.User.Identity?.Name;

            if (log.IsDebugEnabled)
            {
                log.Debug($"GET {Base}/Stream: entry user={user}");
            }

            int tenantRegistryId;

            try
            {
                await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                    dynamicEnvironment.AppSettings("ConnectionString"), log);

                var authorization = await ServiceChangeStreamAuthorizationService.CreateAsync(dbContext, user, log,
                    stringLocalizerFactory, token);

                tenantRegistryId = authorization.TenantRegistryId;
            }
            catch (NotAuthenticatedException)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"GET {Base}/Stream: 403 (not authenticated) user={user}");
                }

                httpContext.Response.StatusCode = StatusCodes.Status403Forbidden;

                return;
            }

            var issuedMilliseconds = httpContext.User.FindFirst(TokenValidity.IssuedMillisecondsClaim)?.Value;
            var connectionId = Guid.NewGuid().ToString("N");
            using var cancellationTokenSource =
                CancellationTokenSource.CreateLinkedTokenSource(token, lifetime.ApplicationStopping);

            var channel = registry.Track(connectionId, user, issuedMilliseconds, tenantRegistryId,
                cancellationTokenSource);

            try
            {
                httpContext.Response.StatusCode = StatusCodes.Status200OK;
                httpContext.Response.Headers.ContentType = "text/event-stream";
                httpContext.Response.Headers.CacheControl = "no-cache";
                httpContext.Response.Headers["X-Accel-Buffering"] = "no";

                await httpContext.Response.StartAsync(cancellationTokenSource.Token);
                await httpContext.Response.WriteAsync("retry: 3000\n\n", cancellationTokenSource.Token);

                var ownBuildId = ClientBuildId.Read(webHostEnvironment.WebRootFileProvider);
                var announcedBuildId = string.Empty;

                async Task AnnounceBuildAsync()
                {
                    var target = await clientAssetStore.GetTargetAsync(ownBuildId);

                    if (target.Length == 0 || target == announcedBuildId)
                    {
                        return;
                    }

                    announcedBuildId = target;

                    await httpContext.Response.WriteAsync($"event: build\ndata: {target}\n\n",
                        // ReSharper disable once AccessToDisposedClosure
                        cancellationTokenSource.Token);
                    // ReSharper disable once AccessToDisposedClosure
                    await httpContext.Response.Body.FlushAsync(cancellationTokenSource.Token);
                }

                if (PlatformHoldStreamGuard.EndsTheStream(log, $"GET {Base}/Stream", connectionId))
                {
                    return;
                }

                await AnnounceBuildAsync();

                var heartbeatIntervalSeconds =
                    int.TryParse(dynamicEnvironment.AppSettings("ServiceChangeStreamHeartbeatIntervalSeconds"),
                        out var configuredHeartbeatSeconds) && configuredHeartbeatSeconds > 0
                        ? configuredHeartbeatSeconds
                        : 15;

                Task<bool> readTask = null;

                while (!cancellationTokenSource.IsCancellationRequested)
                {
                    readTask ??= channel.Reader.WaitToReadAsync(cancellationTokenSource.Token).AsTask();

                    var heartbeatTask = Task.Delay(TimeSpan.FromSeconds(heartbeatIntervalSeconds),
                        cancellationTokenSource.Token);

                    var completed = await Task.WhenAny(readTask, heartbeatTask);

                    if (completed == heartbeatTask)
                    {
                        if (PlatformHoldStreamGuard.EndsTheStream(log, $"GET {Base}/Stream", connectionId))
                        {
                            break;
                        }

                        await httpContext.Response.WriteAsync(": keep-alive\n\n", cancellationTokenSource.Token);
                        await httpContext.Response.Body.FlushAsync(cancellationTokenSource.Token);
                        await AnnounceBuildAsync();
                        continue;
                    }

                    if (!await readTask)
                    {
                        break;
                    }

                    readTask = null;

                    while (channel.Reader.TryRead(out var payload))
                    {
                        await httpContext.Response.WriteAsync($"event: serviceChange\ndata: {payload}\n\n",
                            cancellationTokenSource.Token);

                        await httpContext.Response.Body.FlushAsync(cancellationTokenSource.Token);
                    }
                }
            }
            catch (OperationCanceledException)
            {
                if (log.IsDebugEnabled)
                {
                    log.Debug($"GET {Base}/Stream: connection {connectionId} ended user={user}");
                }
            }
            finally
            {
                var revoked = registry.IsRevoked(connectionId);
                registry.Remove(connectionId);
                channel.Writer.TryComplete();

                if (revoked)
                {
                    try
                    {
                        await httpContext.Response.WriteAsync("event: revoked\ndata: {}\n\n", CancellationToken.None);
                        await httpContext.Response.Body.FlushAsync(CancellationToken.None);
                    }
                    catch (Exception ex) when (ex is not OutOfMemoryException)
                    {
                        if (log.IsDebugEnabled)
                        {
                            log.Debug($"GET {Base}/Stream: could not write final revoked frame: {ex}");
                        }
                    }
                }
            }
        }
    }
}