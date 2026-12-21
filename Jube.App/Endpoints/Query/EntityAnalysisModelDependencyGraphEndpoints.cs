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

using Jube.App.Code.Authorization;
using System;
using System.Threading;
using System.Threading.Tasks;
using Jube.App.Code;
using Jube.Dto.Query.EntityAnalysisModelIntegrity;
using Jube.Resources;
using Jube.Service.Charts;
using Jube.Service.Query.EntityAnalysisModelIntegrity;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;

namespace Jube.App.Endpoints.Query
{
    public static class EntityAnalysisModelDependencyGraphEndpoints
    {
        private const string Base = "/api/EntityAnalysisModelDependencyGraph";

        public static void MapEntityAnalysisModelDependencyGraphEndpoints(this IEndpointRouteBuilder endpoints)
        {
            var group = endpoints.MapGroup(Base)
                .RequireAuthorization()
                .WithTags("EntityAnalysisModelDependencyGraph");

            group.MapGet("{entityAnalysisModelId:int}", GetAsync)
                .RequirePermission(EntityAnalysisModelIntegrityService.RequiredPermissions)
                .Produces<EntityAnalysisModelIntegrityGraphDto>()
                .WithName("EntityAnalysisModelDependencyGraphGet");

            group.MapGet("{entityAnalysisModelId:int}/Svg", GetSvgAsync)
                .RequirePermission(EntityAnalysisModelIntegrityService.RequiredPermissions)
                .Produces<string>(StatusCodes.Status200OK, "image/svg+xml")
                .WithName("EntityAnalysisModelDependencyGraphSvgGet");
        }

        private const int DrawingMaxNodes = 5000;
        private const string NoKinds = "-";

        private static Task<IResult> GetSvgAsync(int entityAnalysisModelId, string focusKind, int? focusId,
            int? radius, bool? dark, string expanded, HttpContext httpContext, CancellationToken token)
        {
            var kinds = expanded switch
            {
                null => null,
                NoKinds => [],
                _ => expanded.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            };

            return IntegrityEndpoints.ExecuteAsync(Base + "/Svg", httpContext,
                (service, t) => service.GraphAsync(entityAnalysisModelId, focusKind, focusId, radius ?? 2,
                    DrawingMaxNodes, t), token,
                graph => ChartResponse.Svg(httpContext,
                    ModelDependencyChartRenderer.Render(graph, dark ?? false, kinds,
                        httpContext.RequestServices.GetRequiredService<IStringLocalizerFactory>()
                            .Create(typeof(ModelDependencyChartResources)))));
        }

        private static Task<IResult> GetAsync(int entityAnalysisModelId, string focusKind, int? focusId,
            int? radius, HttpContext httpContext, CancellationToken token)
        {
            return IntegrityEndpoints.ExecuteAsync(Base, httpContext,
                (service, t) => service.GraphAsync(entityAnalysisModelId, focusKind, focusId, radius ?? 2, token: t),
                token);
        }
    }
}