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
using System.Threading;
using System.Threading.Tasks;
using Jube.Dto.Query.EntityAnalysisModelIntegrity;
using Jube.Service.Query.EntityAnalysisModelIntegrity;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Jube.App.Endpoints.Query
{
    public static class EntityAnalysisModelEngineStateEndpoints
    {
        private const string Base = "/api/EntityAnalysisModelEngineState";

        public static void MapEntityAnalysisModelEngineStateEndpoints(this IEndpointRouteBuilder endpoints)
        {
            var group = endpoints.MapGroup(Base)
                .RequireAuthorization()
                .WithTags("EntityAnalysisModelEngineState");

            group.MapGet("{entityAnalysisModelId:int}", GetAsync)
                .RequirePermission(EntityAnalysisModelIntegrityService.RequiredPermissions)
                .Produces<EntityAnalysisModelIntegrityEngineStateDto>()
                .WithName("EntityAnalysisModelEngineStateGet");
        }

        private static Task<IResult> GetAsync(int entityAnalysisModelId, HttpContext httpContext,
            CancellationToken token)
        {
            return IntegrityEndpoints.ExecuteAsync(Base, httpContext,
                (service, t) => service.EngineStateAsync(entityAnalysisModelId, t), token);
        }
    }
}