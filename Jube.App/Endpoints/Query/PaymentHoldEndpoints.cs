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
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using FluentValidation.Results;
using Jube.App.Code;
using Jube.Data.Context;
using Jube.Dto.Query.PaymentHold;
using Jube.Service.Exceptions.EntityApproval;
using Jube.Service.Exceptions.Query.CaseHold;
using Jube.Service.Exceptions.Query.PaymentHold;
using Jube.Service.Query.PaymentHold;
using Jube.Service.Reactivity.Interfaces;
using log4net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Localization;
using DtoValidationException = Jube.Service.Exceptions.Query.PaymentHold.DtoValidationException;
using ForbiddenException = Jube.Service.Exceptions.Query.PaymentHold.ForbiddenException;
using NotAuthenticatedException = Jube.Service.Exceptions.Query.PaymentHold.NotAuthenticatedException;
using NotFoundException = Jube.Service.Exceptions.Query.PaymentHold.NotFoundException;

namespace Jube.App.Endpoints.Query
{
    public static class PaymentHoldEndpoints
    {
        private const string Base = "/api/PaymentHold";
        private const long MaxJsonBodyBytes = 64 * 1024;

        public static void MapPaymentHoldEndpoints(this IEndpointRouteBuilder endpoints)
        {
            var group = endpoints.MapGroup(Base)
                .RequireAuthorization()
                .WithTags("PaymentHold");

            group.MapGet("ByEntityAnalysisModelId/{entityAnalysisModelId:int}", ListByEntityAnalysisModelIdAsync)
                .RequirePermission(PaymentHoldService.RequiredPermissions)
                .Produces<PaymentHoldPageDto>()
                .Produces<ValidationResult>((int)HttpStatusCode.BadRequest)
                .Produces((int)HttpStatusCode.NotFound)
                .WithName("PaymentHoldListByEntityAnalysisModelId");

            group.MapPost("Request", RequestAsync)
                .RequirePermission(PaymentHoldService.RequiredRequestPermissions)
                .ValidateAntiforgeryForCookieSessions()
                .WithMetadata(new RequestSizeLimitAttribute(MaxJsonBodyBytes))
                .Produces<PaymentHoldResultDto>()
                .Produces<ValidationResult>((int)HttpStatusCode.BadRequest)
                .Produces((int)HttpStatusCode.Conflict)
                .Produces((int)HttpStatusCode.BadGateway)
                .WithName("PaymentHoldRequest");

            group.MapPost("Approve", ApproveAsync)
                .RequirePermission(PaymentHoldService.RequiredApprovePermissions)
                .ValidateAntiforgeryForCookieSessions()
                .WithMetadata(new RequestSizeLimitAttribute(MaxJsonBodyBytes))
                .Produces<PaymentHoldResultDto>()
                .Produces<ValidationResult>((int)HttpStatusCode.BadRequest)
                .Produces((int)HttpStatusCode.Conflict)
                .Produces((int)HttpStatusCode.BadGateway)
                .WithName("PaymentHoldApprove");

            group.MapPost("Reject", RejectAsync)
                .RequirePermission(PaymentHoldService.RequiredApprovePermissions)
                .ValidateAntiforgeryForCookieSessions()
                .WithMetadata(new RequestSizeLimitAttribute(MaxJsonBodyBytes))
                .Produces<PaymentHoldResultDto>()
                .Produces<ValidationResult>((int)HttpStatusCode.BadRequest)
                .Produces((int)HttpStatusCode.Conflict)
                .Produces((int)HttpStatusCode.BadGateway)
                .WithName("PaymentHoldReject");

            group.MapPost("Apply", ApplyAsync)
                .RequirePermission(PaymentHoldService.RequiredApplyPermissions)
                .ValidateAntiforgeryForCookieSessions()
                .WithMetadata(new RequestSizeLimitAttribute(MaxJsonBodyBytes))
                .Produces<PaymentHoldResultDto>()
                .Produces<ValidationResult>((int)HttpStatusCode.BadRequest)
                .Produces((int)HttpStatusCode.Conflict)
                .Produces((int)HttpStatusCode.BadGateway)
                .WithName("PaymentHoldApply");

            group.MapPost("Retract", RetractAsync)
                .RequirePermission(PaymentHoldService.RequiredRequestPermissions)
                .ValidateAntiforgeryForCookieSessions()
                .WithMetadata(new RequestSizeLimitAttribute(MaxJsonBodyBytes))
                .Produces<PaymentHoldResultDto>()
                .Produces<ValidationResult>((int)HttpStatusCode.BadRequest)
                .Produces((int)HttpStatusCode.Conflict)
                .Produces((int)HttpStatusCode.BadGateway)
                .WithName("PaymentHoldRetract");

            group.MapPost("Resubmit", ResubmitAsync)
                .RequirePermission(PaymentHoldService.RequiredRequestPermissions)
                .ValidateAntiforgeryForCookieSessions()
                .WithMetadata(new RequestSizeLimitAttribute(MaxJsonBodyBytes))
                .Produces<PaymentHoldResultDto>()
                .Produces<ValidationResult>((int)HttpStatusCode.BadRequest)
                .Produces((int)HttpStatusCode.Conflict)
                .Produces((int)HttpStatusCode.BadGateway)
                .WithName("PaymentHoldResubmit");
        }

        private static Task<IResult> ListByEntityAnalysisModelIdAsync(int entityAnalysisModelId, int? stateId,
            DateTime? from, DateTime? to, long? cursor, string entryKeyValue, int? dueId, int? requestFilterId,
            int? rangeId, int? limit, HttpContext httpContext, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, IStringLocalizerFactory localizers,
            IServiceChangeBus bus, CancellationToken token)
        {
            return RunAsync("GET ByEntityAnalysisModelId", httpContext, log, dynamicEnvironment, localizers, bus,
                async service => TypedResults.Ok(await service.ListAsync(entityAnalysisModelId, stateId, from,
                    to, cursor, entryKeyValue, dueId, requestFilterId, rangeId, limit, token)), token);
        }

        private static Task<IResult> RequestAsync([FromBody] PaymentHoldRequestCreateDto model,
            HttpContext httpContext, ILog log, DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
            IStringLocalizerFactory localizers, IServiceChangeBus bus, CancellationToken token)
        {
            return RunAsync("POST Request", httpContext, log, dynamicEnvironment, localizers, bus,
                async service => TypedResults.Ok(await service.RequestAsync(model, token)), token);
        }

        private static Task<IResult> ApproveAsync([FromBody] PaymentHoldRequestActionDto model,
            HttpContext httpContext, ILog log, DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
            IStringLocalizerFactory localizers, IServiceChangeBus bus, CancellationToken token)
        {
            return RunAsync("POST Approve", httpContext, log, dynamicEnvironment, localizers, bus,
                async service => TypedResults.Ok(await service.ApproveAsync(model, token)), token);
        }

        private static Task<IResult> RejectAsync([FromBody] PaymentHoldRequestActionDto model,
            HttpContext httpContext, ILog log, DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
            IStringLocalizerFactory localizers, IServiceChangeBus bus, CancellationToken token)
        {
            return RunAsync("POST Reject", httpContext, log, dynamicEnvironment, localizers, bus,
                async service => TypedResults.Ok(await service.RejectAsync(model, token)), token);
        }

        private static Task<IResult> ApplyAsync([FromBody] PaymentHoldRequestActionDto model,
            HttpContext httpContext, ILog log, DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
            IStringLocalizerFactory localizers, IServiceChangeBus bus, CancellationToken token)
        {
            return RunAsync("POST Apply", httpContext, log, dynamicEnvironment, localizers, bus,
                async service => TypedResults.Ok(await service.ApplyAsync(model, token)), token);
        }

        private static Task<IResult> RetractAsync([FromBody] PaymentHoldRequestActionDto model,
            HttpContext httpContext, ILog log, DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
            IStringLocalizerFactory localizers, IServiceChangeBus bus, CancellationToken token)
        {
            return RunAsync("POST Retract", httpContext, log, dynamicEnvironment, localizers, bus,
                async service => TypedResults.Ok(await service.RetractAsync(model, token)), token);
        }

        private static Task<IResult> ResubmitAsync([FromBody] PaymentHoldRequestActionDto model,
            HttpContext httpContext, ILog log, DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
            IStringLocalizerFactory localizers, IServiceChangeBus bus, CancellationToken token)
        {
            return RunAsync("POST Resubmit", httpContext, log, dynamicEnvironment, localizers, bus,
                async service => TypedResults.Ok(await service.ResubmitAsync(model, token)), token);
        }

        private static async Task<IResult> RunAsync(string what, HttpContext httpContext, ILog log,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, IStringLocalizerFactory localizers,
            IServiceChangeBus bus, Func<PaymentHoldService, Task<IResult>> run, CancellationToken token)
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
                var service = await PaymentHoldService.CreateAsync(dbContext, user, log, localizers, bus,
                    dynamicEnvironment, token);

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
            catch (EntityApprovalForbiddenException)
            {
                return Refused(log, what, user, "403 (approval)", TypedResults.Forbid());
            }
            catch (DtoValidationException ex)
            {
                return Refused(log, what, user, $"400 errors={ex.Result.Errors.Count}",
                    TypedResults.BadRequest(ex.Result));
            }
            catch (NotFoundException)
            {
                return Refused(log, what, user, "404 (not found)", TypedResults.NotFound());
            }
            catch (ApprovalRefusedException ex)
            {
                return Refused(log, what, user, "409 (approval refused)", TypedResults.Conflict(new
                {
                    code = "ApprovalRefused",
                    message = string.Join(" ", ex.Reasons)
                }));
            }
            catch (RequestConflictException ex)
            {
                return Refused(log, what, user, "409 (request)",
                    TypedResults.Conflict(new { code = ex.Code, message = ex.Message }));
            }
            catch (HoldStateException ex)
            {
                return Refused(log, what, user, "409 (not held)",
                    TypedResults.Conflict(new { code = ex.Code, message = ex.Message }));
            }
            catch (NoReleaseHookException ex)
            {
                return Refused(log, what, user, "409 (no release hook)",
                    TypedResults.Conflict(new { code = ex.Code, message = ex.Message }));
            }
            catch (HoldHookException ex)
            {
                return Refused(log, what, user, $"502 status={ex.HttpStatus}",
                    TypedResults.Json(new { code = ex.Code, message = ex.Message, httpStatus = ex.HttpStatus },
                        statusCode: (int)HttpStatusCode.BadGateway));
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