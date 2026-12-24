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
using System.Collections.Generic;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using Jube.App.Code;
using Jube.App.Code.Authorization;
using Jube.Data.Context;
using Jube.Dto.Repository.AskJoobyBenchmarkInstance;
using Jube.Service.Exceptions.Repository.AskJoobyBenchmarkInstance;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Repository.AskJoobyBenchmarkInstance;
using log4net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Localization;

namespace Jube.App.Endpoints.Repository
{
    public static class AskJoobyBenchmarkInstanceEndpoints
    {
        private const string Base = "/api/AskJoobyBenchmarkInstance";
        private const long MaxJsonBodyBytes = 16 * 1024;

        public static void MapAskJoobyBenchmarkInstanceEndpoints(this IEndpointRouteBuilder endpoints)
        {
            var group = endpoints.MapGroup(Base)
                .RequireAuthorization()
                .RequireLandlord()
                .WithTags("AskJoobyBenchmarkInstance");

            group.MapGet("", (Guid? profileGuid, HttpContext c, ILog l, DynamicEnvironment.DynamicEnvironment e,
                        IStringLocalizerFactory f, IServiceChangeBus b, CancellationToken t) =>
                    RunAsync("GET", c, l, e, f, b, async s => TypedResults.Ok(await s.ListAsync(profileGuid, token: t)),
                        t))
                .Produces<List<AskJoobyBenchmarkInstanceDto>>()
                .Produces((int)HttpStatusCode.Forbidden)
                .WithName("AskJoobyBenchmarkInstanceList");

            group.MapGet("ByGuid/{guid:guid}", (Guid guid, int? waitSeconds, HttpContext c, ILog l,
                        DynamicEnvironment.DynamicEnvironment e, IStringLocalizerFactory f, IServiceChangeBus b,
                        CancellationToken t) =>
                    RunAsync("GET", c, l, e, f, b,
                        async s => TypedResults.Ok(await s.GetAsync(guid, waitSeconds ?? 0, t)), t))
                .Produces<AskJoobyBenchmarkInstanceDto>()
                .Produces((int)HttpStatusCode.NotFound)
                .Produces((int)HttpStatusCode.Forbidden)
                .WithName("AskJoobyBenchmarkInstanceGet");

            group.MapGet("ByGuid/{guid:guid}/ProbeResults", (Guid guid, HttpContext c, ILog l,
                        DynamicEnvironment.DynamicEnvironment e, IStringLocalizerFactory f, IServiceChangeBus b,
                        CancellationToken t) =>
                    RunAsync("GET", c, l, e, f, b, async s => TypedResults.Ok(await s.ListProbeResultsAsync(guid, t)),
                        t))
                .Produces<List<AskJoobyBenchmarkInstanceProbeResultDto>>()
                .Produces((int)HttpStatusCode.NotFound)
                .Produces((int)HttpStatusCode.Forbidden)
                .WithName("AskJoobyBenchmarkInstanceListProbeResults");

            group.MapGet("ByGuid/{guid:guid}/AskResults", (Guid guid, int? areaId, bool? passed, int? take,
                        HttpContext c, ILog l, DynamicEnvironment.DynamicEnvironment e, IStringLocalizerFactory f,
                        IServiceChangeBus b, CancellationToken t) =>
                    RunAsync("GET", c, l, e, f, b,
                        async s => TypedResults.Ok(await s.ListAskResultsAsync(guid, areaId, passed, take ?? 500, t)),
                        t))
                .Produces<List<AskJoobyBenchmarkInstanceAskResultDto>>()
                .Produces((int)HttpStatusCode.NotFound)
                .Produces((int)HttpStatusCode.Forbidden)
                .WithName("AskJoobyBenchmarkInstanceListAskResults");

            group.MapGet("ByGuid/{guid:guid}/Summary", (Guid guid, HttpContext c, ILog l,
                        DynamicEnvironment.DynamicEnvironment e, IStringLocalizerFactory f, IServiceChangeBus b,
                        CancellationToken t) =>
                    RunAsync("GET", c, l, e, f, b, async s => TypedResults.Ok(await s.SummaryAsync(guid, t)), t))
                .Produces<AskJoobyBenchmarkInstanceSummaryDto>()
                .Produces((int)HttpStatusCode.NotFound)
                .Produces((int)HttpStatusCode.Forbidden)
                .WithName("AskJoobyBenchmarkInstanceSummary");

            group.MapPost("Compare", (AskJoobyBenchmarkInstanceCompareRequestDto model, HttpContext c, ILog l,
                        DynamicEnvironment.DynamicEnvironment e, IStringLocalizerFactory f, IServiceChangeBus b,
                        CancellationToken t) =>
                    RunAsync("POST", c, l, e, f, b, async s => TypedResults.Ok(await s.CompareAsync(model, t)), t))
                .ValidateAntiforgeryForCookieSessions()
                .WithMetadata(new RequestSizeLimitAttribute(MaxJsonBodyBytes))
                .Produces<AskJoobyBenchmarkInstanceComparisonDto>()
                .Produces((int)HttpStatusCode.BadRequest)
                .Produces((int)HttpStatusCode.NotFound)
                .Produces((int)HttpStatusCode.Forbidden)
                .WithName("AskJoobyBenchmarkInstanceCompare");

            group.MapPost("Compare/Export", (AskJoobyBenchmarkInstanceCompareRequestDto model, HttpContext c, ILog l,
                        DynamicEnvironment.DynamicEnvironment e, IStringLocalizerFactory f, IServiceChangeBus b,
                        CancellationToken t) =>
                    RunAsync("POST", c, l, e, f, b,
                        async s => TypedResults.File(
                            System.Text.Encoding.UTF8.GetBytes(await s.ExportCsvAsync(model, t)), "text/csv",
                            "model-benchmark.csv"), t))
                .ValidateAntiforgeryForCookieSessions()
                .WithMetadata(new RequestSizeLimitAttribute(MaxJsonBodyBytes))
                .Produces((int)HttpStatusCode.OK, contentType: "text/csv")
                .Produces((int)HttpStatusCode.BadRequest)
                .Produces((int)HttpStatusCode.Forbidden)
                .WithName("AskJoobyBenchmarkInstanceExport");

            group.MapPost("", (AskJoobyBenchmarkInstanceRequestDto model, HttpContext c, ILog l,
                        DynamicEnvironment.DynamicEnvironment e, IStringLocalizerFactory f, IServiceChangeBus b,
                        CancellationToken t) =>
                    RunAsync("POST", c, l, e, f, b, async s =>
                    {
                        var guid = await s.StartAsync(model, t);

                        return TypedResults.Ok(await s.GetAsync(guid, 0, t));
                    }, t))
                .ValidateAntiforgeryForCookieSessions()
                .WithMetadata(new RequestSizeLimitAttribute(MaxJsonBodyBytes))
                .Produces<AskJoobyBenchmarkInstanceDto>()
                .Produces((int)HttpStatusCode.BadRequest)
                .Produces((int)HttpStatusCode.NotFound)
                .Produces((int)HttpStatusCode.Conflict)
                .Produces((int)HttpStatusCode.Forbidden)
                .WithName("AskJoobyBenchmarkInstanceStart");

            group.MapPost("ByGuid/{guid:guid}/Cancel", (Guid guid, HttpContext c, ILog l,
                        DynamicEnvironment.DynamicEnvironment e, IStringLocalizerFactory f, IServiceChangeBus b,
                        CancellationToken t) =>
                    RunAsync("POST", c, l, e, f, b, async s =>
                    {
                        await s.CancelAsync(guid, t);

                        return TypedResults.Ok(await s.GetAsync(guid, 0, t));
                    }, t))
                .ValidateAntiforgeryForCookieSessions()
                .Produces<AskJoobyBenchmarkInstanceDto>()
                .Produces((int)HttpStatusCode.NotFound)
                .Produces((int)HttpStatusCode.Forbidden)
                .WithName("AskJoobyBenchmarkInstanceCancel");

            group.MapDelete("ByGuid/{guid:guid}", (Guid guid, HttpContext c, ILog l,
                        DynamicEnvironment.DynamicEnvironment e, IStringLocalizerFactory f, IServiceChangeBus b,
                        CancellationToken t) =>
                    RunAsync("DELETE", c, l, e, f, b, async s =>
                    {
                        await s.DeleteAsync(guid, t);

                        return TypedResults.NoContent();
                    }, t))
                .ValidateAntiforgeryForCookieSessions()
                .Produces((int)HttpStatusCode.NoContent)
                .Produces((int)HttpStatusCode.NotFound)
                .Produces((int)HttpStatusCode.Conflict)
                .Produces((int)HttpStatusCode.Forbidden)
                .WithName("AskJoobyBenchmarkInstanceDelete");
        }

        internal static async Task<IResult> RunAsync(string verb, HttpContext httpContext, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, IStringLocalizerFactory stringLocalizerFactory,
            IServiceChangeBus serviceChangeBus, Func<AskJoobyBenchmarkInstanceService, Task<IResult>> body,
            CancellationToken token)
        {
            var user = httpContext.User.Identity?.Name;

            await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                dynamicEnvironment.AppSettings("ConnectionString"), log);

            try
            {
                var service = await AskJoobyBenchmarkInstanceService.CreateAsync(dbContext, user, log,
                    stringLocalizerFactory, serviceChangeBus, dynamicEnvironment, token);

                return await body(service);
            }
            catch (NotAuthenticatedException)
            {
                return Refuse(log, verb, "403 (not authenticated)", user, TypedResults.Forbid());
            }
            catch (ForbiddenException)
            {
                return Refuse(log, verb, "403", user, TypedResults.Forbid());
            }
            catch (NotFoundException ex)
            {
                return Refuse(log, verb, "404", user, TypedResults.NotFound(ex.Message));
            }
            catch (DtoValidationException ex)
            {
                return Refuse(log, verb, "400 (validation)", user, TypedResults.BadRequest(ex.Result));
            }
            catch (ConflictException ex)
            {
                return Refuse(log, verb, "409", user, TypedResults.Conflict(ex.Message));
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                log.Error($"{verb} {Base}: 500 user={user}", e);

                return TypedResults.StatusCode((int)HttpStatusCode.InternalServerError);
            }
        }

        private static IResult Refuse(ILog log, string verb, string outcome, string user, IResult result)
        {
            if (log.IsWarnEnabled)
            {
                log.Warn($"{verb} {Base}: {outcome} user={user}");
            }

            return result;
        }
    }
}