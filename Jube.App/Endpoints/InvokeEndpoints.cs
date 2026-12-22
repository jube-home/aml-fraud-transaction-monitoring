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
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Security.Claims;
using Jube.App.Code;
using Jube.App.Code.Models;
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Dto.Invoke;
using Jube.Dto.Repository.Archive;
using Jube.Engine.EntityAnalysisModelInvoke.Exceptions;
using Jube.Resources;
using Jube.Service.Exceptions.Invoke;
using Jube.Service.Invoke;
using Jube.Service.Repository.ExhaustiveInstanceDataset;
using log4net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Primitives;
using Microsoft.Net.Http.Headers;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using Jube.App.Middlewares;
using Jube.App.Middlewares.Extensions;

namespace Jube.App.Endpoints
{
    public static class InvokeEndpoints
    {
        private const string Base = "/api/Invoke";
        private const int MaxBoundaryLength = 200;
        private const string ApiKeyAuthenticationMethod = "ApiHmacKey";

        private static readonly JsonSerializerSettings fallbackSettings = new()
        {
            ContractResolver = new DefaultContractResolver { NamingStrategy = new CamelCaseNamingStrategy() },
            MissingMemberHandling = MissingMemberHandling.Ignore,
            TypeNameHandling = TypeNameHandling.None,
            MaxDepth = 32
        };

        public static void MapInvokeEndpoints(this IEndpointRouteBuilder endpoints)
        {
            var group = endpoints.MapGroup(Base)
                .RequireAuthorization()
                .AllowDuringPlatformHold()
                .WithTags("Invoke");

            group.MapGet("EntityAnalysisModel/Callback/{guid:guid}", CallbackAsync)
                .WithMetadata(new QueryParameterMetadata("timeout",
                    "The longest the request waits for the response payload, in seconds."))
                .WithName("InvokeEntityAnalysisModelCallback");

            group.MapGet("Sanction", SanctionAsync)
                .WithMetadata(
                    new QueryParameterMetadata("multiPartString", "The name to screen against the sanctions lists."),
                    new QueryParameterMetadata("distance",
                        "The Levenshtein distance allowed per token; 0 when absent."),
                    new QueryParameterMetadata("maxDistanceRatio",
                        "Scales the allowed distance down in proportion to the shorter token; the server wide default when absent."),
                    new QueryParameterMetadata("maxCoverageRatio",
                        "The coverage ratio a match may not exceed; the server wide default when absent."),
                    new QueryParameterMetadata("matchAlgorithmId", "The match algorithm; 1 when absent."),
                    new QueryParameterMetadata("minimumSimilarity",
                        "The similarity a match must reach, for the algorithms that score similarity."),
                    new QueryParameterMetadata("transliterate",
                        "true to transliterate Cyrillic and Greek to Latin before comparing."))
                .WithName("InvokeSanction");

            group.MapPut("Archive/Tag", (Func<HttpContext, Task<IResult>>)TagAsync)
                .WithMetadata(new RequestBodyMetadata(typeof(ArchiveTagDto), "application/json"))
                .WithName("InvokeArchiveTag");

            group.MapPost("EntityAnalysisModel/{guid}", (Func<HttpContext, Task<IResult>>)EntityAnalysisModelAsync)
                .WithMetadata(new RequestBodyMetadata(typeof(object), "application/json", "application/xml"))
                .WithName("InvokeEntityAnalysisModel");

            group.MapPost("Queue/EntityAnalysisModel/{guid}",
                    (Func<HttpContext, CancellationToken, Task<IResult>>)QueueAsync)
                .WithMetadata(new RequestBodyMetadata(typeof(object), "application/json"))
                .ValidateAntiforgeryForCookieSessions()
                .WithName("InvokeQueueEntityAnalysisModel");

            group.MapPost("EntityAnalysisModel/{guid}/{async}",
                    (Func<HttpContext, Task<IResult>>)EntityAnalysisModelAsync)
                .WithMetadata(new RequestBodyMetadata(typeof(object), "application/json", "application/xml"))
                .WithName("InvokeEntityAnalysisModelAsync");

            group.MapPost("ExhaustiveSearchInstance/{guid}",
                    (Func<HttpContext, Task<IResult>>)ExhaustiveSearchInstanceAsync)
                .WithMetadata(new RequestBodyMetadata(typeof(object), "application/json"))
                .WithName("InvokeExhaustiveSearchInstance");

            group.MapPost("ExhaustiveSearchInstance/{guid}/Batch",
                    (Func<HttpContext, CancellationToken, Task<IResult>>)ExhaustiveSearchInstanceBatchAsync)
                .WithMetadata(new RequestBodyMetadata(typeof(object), "multipart/form-data"))
                .ValidateAntiforgeryForCookieSessions()
                .WithName("InvokeExhaustiveSearchInstanceBatch");

            group.MapPost("AdvancedAnalytics/{guid}",
                    (Func<HttpContext, Task<IResult>>)AdvancedAnalyticsAsync)
                .WithMetadata(new RequestBodyMetadata(typeof(object), "application/json"))
                .WithName("InvokeAdvancedAnalytics");
        }

        private static InvokeService CreateService(HttpContext httpContext)
        {
            var services = httpContext.RequestServices;
            var dynamicEnvironment = services.GetRequiredService<DynamicEnvironment.DynamicEnvironment>();
            var log = services.GetRequiredService<ILog>();

            return new InvokeService(services.GetService<Engine.Engine>(),
                dynamicEnvironment,
                log,
                httpContext.User.Identity?.Name,
                services.GetRequiredService<IStringLocalizerFactory>().Create(typeof(InvokeResources)),
                () => DataConnectionDbContext.GetResilientDbContextDataConnection(
                    dynamicEnvironment.AppSettings("ConnectionString"), log),
                httpContext.User.HasClaim(ClaimTypes.AuthenticationMethod, ApiKeyAuthenticationMethod)
                    ? services.GetService<ApiKeyUserStateCache>()
                    : null);
        }

        private static JsonSerializerSettings SettingsFor(HttpContext httpContext)
        {
            return httpContext.RequestServices.GetService<IOptions<MvcNewtonsoftJsonOptions>>()?.Value
                .SerializerSettings ?? fallbackSettings;
        }

        private static IResult Write(HttpContext httpContext, InvokeResult result)
        {
            if (result.Headers != null)
            {
                foreach (var (name, value) in result.Headers)
                {
                    httpContext.Response.Headers[name] = value;
                }
            }

            if (result.IsForbid)
            {
                return Results.Forbid();
            }

            if (result.Payload != null)
            {
                return result.StatusCode == StatusCodes.Status200OK
                    ? Results.Bytes(result.Payload, result.ContentType)
                    : Results.Content(Encoding.UTF8.GetString(result.Payload),
                        result.ContentType + "; charset=utf-8", Encoding.UTF8, result.StatusCode);
            }

            if (result.HasJsonValue)
            {
                return Results.Text(JsonConvert.SerializeObject(result.JsonValue, SettingsFor(httpContext)),
                    "application/json; charset=utf-8", statusCode: result.StatusCode);
            }

            return Results.StatusCode(result.StatusCode);
        }

        private static async Task<IResult> CallbackAsync(HttpContext httpContext, Guid guid,
            CancellationToken token)
        {
            var timeout = ParseInt(First(httpContext.Request.Query["timeout"]));
            var result = await CreateService(httpContext).CallbackAsync(guid, timeout, token).ConfigureAwait(false);

            return Write(httpContext, result);
        }

        private static async Task<IResult> SanctionAsync(HttpContext httpContext, CancellationToken token)
        {
            var query = httpContext.Request.Query;

            var request = new SanctionSearchRequestDto
            {
                MultiPartString = FirstOrNull(First(query["multiPartString"])),
                Distance = FirstOrNull(First(query["distance"])),
                MaxDistanceRatio = FirstOrNull(First(query["maxDistanceRatio"])),
                MaxCoverageRatio = FirstOrNull(First(query["maxCoverageRatio"])),
                MatchAlgorithmId = FirstOrNull(First(query["matchAlgorithmId"])),
                MinimumSimilarity = FirstOrNull(First(query["minimumSimilarity"])),
                Transliterate = FirstOrNull(First(query["transliterate"]))
            };

            try
            {
                return Write(httpContext,
                    await CreateService(httpContext).SanctionAsync(request, token).ConfigureAwait(false));
            }
            catch (DtoValidationException ex)
            {
                return TypedResults.BadRequest(ex.Result);
            }
        }

        private static async Task<IResult> TagAsync(HttpContext httpContext)
        {
            if (!IsJsonMediaType(httpContext.Request.ContentType))
            {
                return Results.StatusCode(StatusCodes.Status415UnsupportedMediaType);
            }

            var maxBytes = MaxInvokeControllerRequestBytes(httpContext);
            ArchiveTagDto model;

            try
            {
                model = await ReadBodyAsModelAsync<ArchiveTagDto>(httpContext, maxBytes).ConfigureAwait(false);
            }
            catch (ExceededBytesException)
            {
                return Write(httpContext,
                    InvokeResult.Json(StatusCodes.Status400BadRequest,
                        "Exceeded the maximum allowed bytes in POST body."));
            }
            catch (ZeroBytesException)
            {
                return Write(httpContext, InvokeResult.Json(StatusCodes.Status400BadRequest, "Empty POST body."));
            }

            return Write(httpContext,
                await CreateService(httpContext).TagAsync(model, httpContext.RequestAborted).ConfigureAwait(false));
        }

        private static int MaxInvokeControllerRequestBytes(HttpContext httpContext)
        {
            var dynamicEnvironment = httpContext.RequestServices
                .GetRequiredService<DynamicEnvironment.DynamicEnvironment>();

            return int.Parse(dynamicEnvironment.AppSettings("MaxInvokeControllerRequestBytes"));
        }

        private static async Task<IResult> EntityAnalysisModelAsync(HttpContext httpContext)
        {
            var routeValues = httpContext.Request.RouteValues;
            var guid = routeValues["guid"]?.ToString();
            var async = routeValues.TryGetValue("async", out var value) ? value?.ToString() ?? string.Empty : null;

            var result = await CreateService(httpContext)
                .InvokeModelAsync(guid, async,
                    maxBytes => ReadBodyBoundedAsync(httpContext, maxBytes),
                    httpContext.Request.ContentLength != null,
                    httpContext.Request.Headers[IdempotencyKeyHeader.Name])
                .ConfigureAwait(false);

            return Write(httpContext, result);
        }

        private static async Task<IResult> QueueAsync(HttpContext httpContext, CancellationToken token)
        {
            var services = httpContext.RequestServices;
            var dynamicEnvironment = services.GetRequiredService<DynamicEnvironment.DynamicEnvironment>();
            var log = services.GetRequiredService<ILog>();

            var service = new InboundQueueService(dynamicEnvironment, log,
                httpContext.User.Identity?.Name,
                () => DataConnectionDbContext.GetResilientDbContextDataConnection(
                    dynamicEnvironment.AppSettings("ConnectionString"), log));

            var result = await service.EnqueueAsync(httpContext.Request.RouteValues["guid"]?.ToString(),
                maxBytes => ReadBodyBoundedAsync(httpContext, maxBytes), token).ConfigureAwait(false);

            return Write(httpContext, result);
        }

        private static async Task<IResult> ExhaustiveSearchInstanceAsync(HttpContext httpContext)
        {
            var guid = httpContext.Request.RouteValues["guid"]?.ToString();

            var result = await CreateService(httpContext)
                .ExhaustiveSearchInstanceAsync(guid, maxBytes => ReadBodyBoundedAsync(httpContext, maxBytes))
                .ConfigureAwait(false);

            return Write(httpContext, result);
        }

        private static async Task<IResult> AdvancedAnalyticsAsync(HttpContext httpContext)
        {
            var guid = httpContext.Request.RouteValues["guid"]?.ToString();

            var result = await CreateService(httpContext)
                .AdvancedAnalyticsAsync(guid, maxBytes => ReadBodyBoundedAsync(httpContext, maxBytes))
                .ConfigureAwait(false);

            return Write(httpContext, result);
        }

        private static async Task<IResult> ExhaustiveSearchInstanceBatchAsync(HttpContext httpContext,
            CancellationToken token)
        {
            var guid = httpContext.Request.RouteValues["guid"]?.ToString();

            var result = await CreateService(httpContext)
                .ExhaustiveSearchInstanceBatchAsync(guid,
                    recallAsync => ReadUploadAsync(httpContext, recallAsync, token),
                    token).ConfigureAwait(false);

            return Write(httpContext, result);
        }

        private static async Task<InvokeResult> ReadUploadAsync(HttpContext httpContext,
            Func<DatasetKind, Stream, Task<InvokeResult>> recallAsync, CancellationToken token)
        {
            var request = httpContext.Request;

            if (!MediaTypeHeaderValue.TryParse(request.ContentType, out var mediaType)
                || !mediaType.MediaType.Equals("multipart/form-data", StringComparison.OrdinalIgnoreCase))
            {
                return InvokeResult.Empty(StatusCodes.Status415UnsupportedMediaType);
            }

            var boundary = HeaderUtilities.RemoveQuotes(mediaType.Boundary).Value;

            if (string.IsNullOrEmpty(boundary) || boundary.Length > MaxBoundaryLength)
            {
                return InvokeResult.Json(StatusCodes.Status400BadRequest,
                    new { code = "UploadRejected", message = "Invalid multipart boundary." });
            }

            var dynamicEnvironment = httpContext.RequestServices
                .GetRequiredService<DynamicEnvironment.DynamicEnvironment>();

            var bodyLimit = DatasetLimitsFactory.FromEnvironment(dynamicEnvironment).MaxBytes;

            if (httpContext.Features.Get<IHttpMaxRequestBodySizeFeature>() is { IsReadOnly: false } sizeFeature)
            {
                sizeFeature.MaxRequestBodySize = bodyLimit;
            }

            var reader = new MultipartReader(boundary, request.Body)
            {
                BodyLengthLimit = bodyLimit, HeadersLengthLimit = 16 * 1024
            };

            try
            {
                while (await reader.ReadNextSectionAsync(token).ConfigureAwait(false) is { } section)
                {
                    if (!ContentDispositionHeaderValue.TryParse(section.ContentDisposition, out var disposition)
                        || !disposition.DispositionType.Equals("form-data"))
                    {
                        continue;
                    }

                    var fileName = HeaderUtilities.RemoveQuotes(disposition.FileName).Value
                                   ?? HeaderUtilities.RemoveQuotes(disposition.FileNameStar).Value;

                    if (fileName == null)
                    {
                        continue;
                    }

                    var kind = fileName.EndsWith(".json", StringComparison.OrdinalIgnoreCase)
                        ? DatasetKind.Json
                        : DatasetKind.Csv;

                    return await recallAsync(kind, section.Body).ConfigureAwait(false);
                }
            }
            catch (Exception ex) when (ex is InvalidDataException or IOException or BadHttpRequestException)
            {
                return InvokeResult.Json(StatusCodes.Status400BadRequest,
                    new { code = "UploadRejected", message = "The request body is malformed." });
            }

            return InvokeResult.Json(StatusCodes.Status400BadRequest,
                new { code = "UploadRejected", message = "A CSV or JSON file is required." });
        }

        private static async Task<MemoryStream> ReadBodyBoundedAsync(HttpContext httpContext, int maxBytes)
        {
            var ms = new MemoryStream();
            var buffer = new byte[8192];

            try
            {
                int read;

                while ((read = await httpContext.Request.Body.ReadAsync(buffer).ConfigureAwait(false)) > 0)
                {
                    if (ms.Length + read > maxBytes)
                    {
                        throw new ExceededBytesException();
                    }

                    await ms.WriteAsync(buffer.AsMemory(0, read)).ConfigureAwait(false);
                }
            }
            catch (BadHttpRequestException ex)
            {
                throw new ClientRequestException(ex.StatusCode, ex.Message);
            }

            if (ms.Length == 0)
            {
                throw new ZeroBytesException();
            }

            ms.Position = 0;

            return ms;
        }

        private static async Task<T> ReadBodyAsModelAsync<T>(HttpContext httpContext, int maxBytes) where T : class
        {
            using var ms = await ReadBodyBoundedAsync(httpContext, maxBytes).ConfigureAwait(false);

            try
            {
                return JsonConvert.DeserializeObject<T>(Encoding.UTF8.GetString(ms.ToArray()),
                    SettingsFor(httpContext));
            }
            catch (JsonException)
            {
                return null;
            }
        }

        private static bool IsJsonMediaType(string contentType)
        {
            if (string.IsNullOrWhiteSpace(contentType))
            {
                return false;
            }

            var mediaType = contentType.Split(';')[0].Trim();

            return mediaType.Equals("application/json", StringComparison.OrdinalIgnoreCase)
                   || mediaType.Equals("text/json", StringComparison.OrdinalIgnoreCase)
                   || (mediaType.StartsWith("application/", StringComparison.OrdinalIgnoreCase)
                       && mediaType.EndsWith("+json", StringComparison.OrdinalIgnoreCase));
        }

        private static string First(StringValues values)
        {
            return values.Count == 0 ? string.Empty : values[0] ?? string.Empty;
        }

        private static string FirstOrNull(string value)
        {
            return string.IsNullOrEmpty(value) ? null : value;
        }

        private static int? ParseInt(string value)
        {
            return int.TryParse(value.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed)
                ? parsed
                : null;
        }
    }
}