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
using System.Collections.Generic;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using FluentValidation.Results;
using Jube.Data.Helpers.Exceptions;
using Jube.Data.Context;
using Jube.Dto.EntityApproval;
using Jube.Service.Exceptions.EntityApproval;
using Jube.Dto.Repository.EntityAnalysisModelReleaseHook;
using Jube.Service.Exceptions.Repository.EntityAnalysisModelReleaseHook;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Repository.EntityAnalysisModelReleaseHook;
using log4net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Localization;

namespace Jube.App.Endpoints.Repository
{
    public static class EntityAnalysisModelReleaseHookEndpoints
    {
        private const string Base = "/api/EntityAnalysisModelReleaseHook";

        public static void MapEntityAnalysisModelReleaseHookEndpoints(this IEndpointRouteBuilder endpoints)
        {
            var group = endpoints.MapGroup(Base)
                .RequireAuthorization()
                .RequirePermission(EntityAnalysisModelReleaseHookService.RequiredPermissions)
                .WithTags("EntityAnalysisModelReleaseHook");

            group.MapGet("", ListAsync)
                .Produces<List<EntityAnalysisModelReleaseHookDto>>()
                .WithName("EntityAnalysisModelReleaseHookList");

            group.MapGet("ByEntityAnalysisModelId/{entityAnalysisModelId:int}", ListByEntityAnalysisModelIdAsync)
                .Produces<List<EntityAnalysisModelReleaseHookDto>>()
                .WithName("EntityAnalysisModelReleaseHookGetByEntityAnalysisModelId");

            group.MapGet("{id:int}", GetByIdAsync)
                .Produces<EntityAnalysisModelReleaseHookDto>()
                .WithName("EntityAnalysisModelReleaseHookGetById");

            group.MapPost("", CreateAsync)
                .Produces<EntityAnalysisModelReleaseHookDto>()
                .Produces<ValidationResult>((int)HttpStatusCode.BadRequest)
                .WithName("EntityAnalysisModelReleaseHookCreate");

            group.MapPost("Validate", ValidateAsync)
                .Produces<Jube.Dto.Validation.ValidationResultDto>()
                .WithName("EntityAnalysisModelReleaseHookValidate");

            group.MapPut("", UpdateAsync)
                .Produces<EntityAnalysisModelReleaseHookDto>()
                .Produces<ValidationResult>((int)HttpStatusCode.BadRequest)
                .Produces((int)HttpStatusCode.NoContent)
                .WithName("EntityAnalysisModelReleaseHookUpdate");

            group.MapDelete("{id:int}", DeleteAsync)
                .Produces((int)HttpStatusCode.OK)
                .Produces((int)HttpStatusCode.NoContent)
                .WithName("EntityAnalysisModelReleaseHookDelete");

            group.MapPost("{id:int}/Resubmit", ResubmitAsync)
                .Produces<EntityAnalysisModelReleaseHookDto>()
                .Produces((int)HttpStatusCode.NoContent)
                .WithName("EntityAnalysisModelReleaseHookResubmit");

            group.MapPost("{id:int}/Retract", RetractAsync)
                .Produces<EntityAnalysisModelReleaseHookDto>()
                .Produces((int)HttpStatusCode.NoContent)
                .WithName("EntityAnalysisModelReleaseHookRetract");
        }

        private static Task<IResult> ListAsync(HttpContext httpContext, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, IStringLocalizerFactory localizers,
            IServiceChangeBus bus, CancellationToken token)
        {
            return RunAsync("GET", httpContext, log, dynamicEnvironment, localizers, bus,
                async service => TypedResults.Ok(await service.GetAsync(token)), token);
        }

        private static Task<IResult> ListByEntityAnalysisModelIdAsync(int entityAnalysisModelId,
            HttpContext httpContext,
            ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, IStringLocalizerFactory localizers,
            IServiceChangeBus bus, CancellationToken token)
        {
            return RunAsync("GET ByEntityAnalysisModelId", httpContext, log, dynamicEnvironment, localizers, bus,
                async service => TypedResults.Ok(await service.GetByEntityAnalysisModelIdAsync(
                    entityAnalysisModelId, token)), token);
        }

        private static Task<IResult> GetByIdAsync(int id, HttpContext httpContext, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, IStringLocalizerFactory localizers,
            IServiceChangeBus bus, CancellationToken token)
        {
            return RunAsync("GET id", httpContext, log, dynamicEnvironment, localizers, bus,
                async service => TypedResults.Ok(await service.GetByIdAsync(id, token)), token);
        }

        private static Task<IResult> CreateAsync([FromBody] EntityAnalysisModelReleaseHookDto model,
            HttpContext httpContext,
            ILog log, DynamicEnvironment.DynamicEnvironment dynamicEnvironment, IStringLocalizerFactory localizers,
            IServiceChangeBus bus, CancellationToken token)
        {
            return RunAsync("POST", httpContext, log, dynamicEnvironment, localizers, bus,
                async service => TypedResults.Ok(await service.InsertAsync(model, token)), token);
        }

        private static Task<IResult> ValidateAsync([FromBody] EntityAnalysisModelReleaseHookDto model,
            HttpContext httpContext, ILog log, DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
            IStringLocalizerFactory localizers, IServiceChangeBus bus, CancellationToken token)
        {
            return RunAsync("POST Validate", httpContext, log, dynamicEnvironment, localizers, bus,
                async service => TypedResults.Ok(await service.ValidateAsync(model, token)), token);
        }

        private static Task<IResult> UpdateAsync([FromBody] EntityAnalysisModelReleaseHookDto model,
            HttpContext httpContext,
            ILog log, DynamicEnvironment.DynamicEnvironment dynamicEnvironment, IStringLocalizerFactory localizers,
            IServiceChangeBus bus, CancellationToken token)
        {
            return RunAsync("PUT", httpContext, log, dynamicEnvironment, localizers, bus,
                async service => TypedResults.Ok(await service.UpdateAsync(model, token)), token);
        }

        private static Task<IResult> DeleteAsync(int id, HttpContext httpContext, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, IStringLocalizerFactory localizers,
            IServiceChangeBus bus, CancellationToken token)
        {
            return RunAsync("DELETE", httpContext, log, dynamicEnvironment, localizers, bus, async service =>
            {
                await service.DeleteAsync(id, token);

                return TypedResults.Ok();
            }, token);
        }

        private static Task<IResult> ResubmitAsync(int id, [FromBody] EntityApprovalActionRequestDto body,
            HttpContext httpContext, ILog log, DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
            IStringLocalizerFactory localizers, IServiceChangeBus bus, CancellationToken token)
        {
            return RunAsync("POST Resubmit", httpContext, log, dynamicEnvironment, localizers, bus,
                async service => TypedResults.Ok(await service.ResubmitAsync(id, body?.Note, token)), token);
        }

        private static Task<IResult> RetractAsync(int id, [FromBody] EntityApprovalActionRequestDto body,
            HttpContext httpContext, ILog log, DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
            IStringLocalizerFactory localizers, IServiceChangeBus bus, CancellationToken token)
        {
            return RunAsync("POST Retract", httpContext, log, dynamicEnvironment, localizers, bus,
                async service => TypedResults.Ok(await service.RetractAsync(id, body?.Note, token)), token);
        }

        private static async Task<IResult> RunAsync(string what, HttpContext httpContext, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, IStringLocalizerFactory localizers,
            IServiceChangeBus bus, Func<EntityAnalysisModelReleaseHookService, Task<IResult>> run,
            CancellationToken token)
        {
            var user = httpContext.User.Identity?.Name;

            if (log.IsDebugEnabled)
            {
                log.Debug($"{what} {Base}: entry user={user}");
            }

            await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                dynamicEnvironment.AppSettings("ConnectionString"), log);

            try
            {
                var service = await EntityAnalysisModelReleaseHookService.CreateAsync(dbContext, user, log, localizers,
                    bus, dynamicEnvironment, token);

                return await run(service);
            }
            catch (NotAuthenticatedException)
            {
                return Refused(log, what, user, "403 (not authenticated)", TypedResults.Forbid());
            }
            catch (ForbiddenException)
            {
                return Refused(log, what, user, "403", TypedResults.Forbid());
            }
            catch (DtoValidationException ex)
            {
                return Refused(log, what, user, $"400 errors={ex.Result.Errors.Count}",
                    TypedResults.BadRequest(ex.Result));
            }
            catch (NotFoundException)
            {
                return Refused(log, what, user, "204 (not found)",
                    TypedResults.StatusCode((int)HttpStatusCode.NoContent));
            }
            catch (VersionConflictException ex)
            {
                return Refused(log, what, user, $"409 supplied={ex.SuppliedVersion} current={ex.CurrentVersion}",
                    TypedResults.Conflict(new
                    {
                        code = "VersionConflict",
                        message = ex.Message,
                        suppliedVersion = ex.SuppliedVersion,
                        currentVersion = ex.CurrentVersion
                    }));
            }
            catch (ApprovalRefusedException ex)
            {
                return Refused(log, what, user, "400 (approval refused)",
                    TypedResults.BadRequest(new { message = ex.Message, reasons = ex.Reasons }));
            }
            catch (OperationCanceledException)
            {
                if (log.IsDebugEnabled)
                {
                    log.Debug($"{what} {Base}: client cancelled user={user}");
                }

                throw;
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                log.Error($"{what} {Base}: 500 user={user}", e);

                return TypedResults.StatusCode((int)HttpStatusCode.InternalServerError);
            }
        }

        private static IResult Refused(ILog log, string what, string user, string outcome, IResult result)
        {
            if (log.IsWarnEnabled)
            {
                log.Warn($"{what} {Base}: {outcome} user={user}");
            }

            return result;
        }
    }
}