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
using System.Net;
using System.Threading;
using Jube.App.Code;
using Jube.App.Code.Authorization;
using Jube.App.Endpoints.Repository;
using Jube.Dto.Repository.AskJoobyBenchmarkInstance;
using Jube.Service.Charts;
using Jube.Service.Reactivity.Interfaces;
using log4net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Localization;

namespace Jube.App.Endpoints
{
    public static class AskJoobyBenchmarkChartEndpoints
    {
        private const string Base = "/api/Chart/AskJoobyBenchmark";
        private const long MaxJsonBodyBytes = 16 * 1024;

        public static void MapAskJoobyBenchmarkChartEndpoints(this IEndpointRouteBuilder endpoints)
        {
            var group = endpoints.MapGroup(Base)
                .RequireAuthorization()
                .RequireLandlord()
                .WithTags("AskJoobyBenchmarkChart");

            group.MapGet("PassRateByArea/{guid:guid}", (Guid guid, HttpContext c, ILog l,
                        DynamicEnvironment.DynamicEnvironment e, IStringLocalizerFactory f, IServiceChangeBus b,
                        CancellationToken t) =>
                    AskJoobyBenchmarkInstanceEndpoints.RunAsync("GET", c, l, e, f, b, async s =>
                        ChartResponse.Svg(c,
                            AskJoobyBenchmarkChartRenderer.PassRateByArea((await s.SummaryAsync(guid, t)).Areas)), t))
                .Produces<string>(StatusCodes.Status200OK, "image/svg+xml")
                .Produces((int)HttpStatusCode.NotFound)
                .Produces((int)HttpStatusCode.Forbidden)
                .WithName("AskJoobyBenchmarkChartPassRateByArea");

            group.MapPost("ComparePassRate", (AskJoobyBenchmarkInstanceCompareRequestDto model, HttpContext c, ILog l,
                        DynamicEnvironment.DynamicEnvironment e, IStringLocalizerFactory f, IServiceChangeBus b,
                        CancellationToken t) =>
                    AskJoobyBenchmarkInstanceEndpoints.RunAsync("POST", c, l, e, f, b, async s =>
                        ChartResponse.Svg(c,
                            AskJoobyBenchmarkChartRenderer.ComparePassRate((await s.CompareAsync(model, t)).Rows)), t))
                .ValidateAntiforgeryForCookieSessions()
                .WithMetadata(new RequestSizeLimitAttribute(MaxJsonBodyBytes))
                .Produces<string>(StatusCodes.Status200OK, "image/svg+xml")
                .Produces((int)HttpStatusCode.BadRequest)
                .Produces((int)HttpStatusCode.NotFound)
                .Produces((int)HttpStatusCode.Forbidden)
                .WithName("AskJoobyBenchmarkChartComparePassRate");

            group.MapPost("CompareViability", (AskJoobyBenchmarkInstanceCompareRequestDto model, HttpContext c, ILog l,
                        DynamicEnvironment.DynamicEnvironment e, IStringLocalizerFactory f, IServiceChangeBus b,
                        CancellationToken t) =>
                    AskJoobyBenchmarkInstanceEndpoints.RunAsync("POST", c, l, e, f, b, async s =>
                        ChartResponse.Svg(c,
                            AskJoobyBenchmarkChartRenderer.CompareViability((await s.CompareAsync(model, t)).Rows)), t))
                .ValidateAntiforgeryForCookieSessions()
                .WithMetadata(new RequestSizeLimitAttribute(MaxJsonBodyBytes))
                .Produces<string>(StatusCodes.Status200OK, "image/svg+xml")
                .Produces((int)HttpStatusCode.BadRequest)
                .Produces((int)HttpStatusCode.NotFound)
                .Produces((int)HttpStatusCode.Forbidden)
                .WithName("AskJoobyBenchmarkChartCompareViability");
        }
    }
}