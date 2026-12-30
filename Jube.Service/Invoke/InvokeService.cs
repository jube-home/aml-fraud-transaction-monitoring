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

using System.Diagnostics;
using System.Globalization;
using System.Text;
using Jube.Analytics.Datasets;
using Jube.Analytics.Datasets.Models;
using Jube.Cache.Resp.Callback;
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Data.Query.GetExhaustiveSearchInstancePromotedTrialInstanceVariableQuery;
using Jube.Data.Repository;
using Jube.Data.Security;
using Jube.Dto.Invoke;
using Jube.Dto.Repository.Archive;
using Jube.Engine.AdvancedAnalytics.Extensions;
using Jube.Engine.AdvancedAnalytics.Models;
using Jube.Engine.BackgroundTasks.TaskStarters.Models;
using Jube.Engine.EntityAnalysisModelInvoke;
using Jube.Dto.Options;
using Jube.Engine.EntityAnalysisModelInvoke.Exceptions;
using Jube.Engine.EntityAnalysisModelInvoke.Response;
using System.Xml;
using Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Context.Extensions;
using Jube.Engine.Exhaustive.Extensions;
using Jube.Engine.Sanctions;
using Jube.Engine.Sanctions.Models;
using Jube.RespMessageQueue.Models;
using Jube.Service.Exceptions.Invoke;
using Jube.Service.Invoke.Interfaces;
using Jube.Service.Invoke.Models;
using Jube.Service.Query.Parser;
using Jube.Service.Repository.ExhaustiveInstanceDataset;
using Jube.Validations.Invoke;
using LinqToDB.Async;
using log4net;
using Microsoft.Extensions.Localization;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using ExhaustiveSearchInstance = Jube.Engine.Exhaustive.Models.ExhaustiveSearchInstance;

namespace Jube.Service.Invoke
{
    public sealed class InvokeService
    {
        private const string RetryAfterHeader = "Retry-After";
        private const string RetryAfterSeconds = "1";
        internal const int ExhaustivePermissionSpecificationId = 16;
        internal const int AdvancedAnalyticsRecallPermissionSpecificationId = 46;
        private readonly Func<DbContext>? dbContextFactory;
        private readonly DynamicEnvironment.DynamicEnvironment dynamicEnvironment;
        private readonly Engine.Engine? engine;
        private readonly IStringLocalizer localiser;
        private readonly ILog log;
        private readonly string? userName;
        private readonly IInvokeUserStateSource? userStates;

        public InvokeService(Engine.Engine? engine,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, ILog log, string? userName,
            IStringLocalizer localiser, Func<DbContext>? dbContextFactory = null,
            IInvokeUserStateSource? userStates = null)
        {
            this.userStates = userStates;
            this.localiser = localiser;
            this.engine = engine;
            this.log = log;
            this.dynamicEnvironment = dynamicEnvironment;
            this.userName = userName;
            this.dbContextFactory = dbContextFactory;

            if (this.engine != null)
            {
                Interlocked.Increment(ref this.engine.Context.Counters.HttpCounterAllRequests);
            }
        }

        private bool PublicInvokeEnabled()
        {
            return dynamicEnvironment.AppSettings("EnablePublicInvokeController")
                .Equals("True", StringComparison.OrdinalIgnoreCase);
        }

        public async Task<InvokeResult> CallbackAsync(Guid guid, int? timeout, CancellationToken token = default)
        {
            try
            {
                if (!PublicInvokeEnabled())
                {
                    return InvokeResult.Empty(404);
                }

                if (engine?.Context == null)
                {
                    return InvokeResult.Empty(503);
                }

                Interlocked.Increment(ref engine.Context.Counters.HttpCounterCallback);

                var waited = Stopwatch.StartNew();
                var timeoutSeconds = Math.Clamp(timeout ?? 30000, 0, 30000);

                var tcs = engine.Context.Services.CacheService.CacheCallbackPublishSubscribe.Callbacks.GetOrAdd(guid,
                    // ReSharper disable once RedundantNameQualifier
                    _ => new TaskCompletionSource<Callback>(
                        TaskCreationOptions.RunContinuationsAsynchronously));

                var callback = await tcs.Task.WaitAsync(TimeSpan.FromSeconds(timeoutSeconds), token);

                if (!await CallerBelongsToTenantOfCallbackAsync(callback.TenantRegistryId, token)
                        .ConfigureAwait(false))
                {
                    var callbackTimeoutMilliseconds = int.TryParse(
                        dynamicEnvironment.AppSettings("CallbackTimeout"), out var configured)
                        ? configured
                        : 1000;

                    var remaining = TimeSpan.FromMilliseconds(
                        Math.Min(timeoutSeconds * 1000.0, callbackTimeoutMilliseconds)) - waited.Elapsed;

                    if (remaining > TimeSpan.Zero)
                    {
                        await Task.Delay(remaining, token).ConfigureAwait(false);
                    }

                    Interlocked.Increment(ref engine.Context.Counters.HttpCounterCallbackTimeout);

                    return InvokeResult.Empty(408);
                }

                await engine.Context.Services.CacheService
                    .CacheCallbackPublishSubscribe
                    .DeleteAsync(guid, token).ConfigureAwait(false);

                return InvokeResult.Content(callback.Payload, callback.ContentType ?? "application/json");
            }
            catch (TimeoutException)
            {
                if (engine?.Context is { } timeoutContext)
                {
                    Interlocked.Increment(ref timeoutContext.Counters.HttpCounterCallbackTimeout);
                }

                return InvokeResult.Empty(408);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.Error($"Callback Fetch: Has seen an error as {ex}. Returning 500.");

                if (engine?.Context != null)
                {
                    Interlocked.Increment(ref engine.Context.Counters.HttpCounterCallback);
                }

                return InvokeResult.Empty(500);
            }
        }

        private async Task<T> AuthorisedAsync<T>(Func<InvokeUserState, T> fromState,
            Func<Func<DbContext>, Task<T>> fromDatabase)
        {
            if (userStates == null || string.IsNullOrWhiteSpace(userName))
            {
                return await fromDatabase(dbContextFactory!).ConfigureAwait(false);
            }

            InvokeUserState state;

            try
            {
                state = await userStates.GetAsync(userName).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                log.Warn($"The state of user {userName} is not held and could not be read; refusing: {ex.Message}");

                state = InvokeUserState.Refused;
            }

            return fromState(state);
        }

        private async Task<bool> CallerBelongsToTenantOfCallbackAsync(int tenantRegistryId,
            CancellationToken token)
        {
            if (dbContextFactory == null || string.IsNullOrWhiteSpace(userName))
            {
                return false;
            }

            return await AuthorisedAsync(state => state.TenantRegistryIds.Contains(tenantRegistryId),
                    factory => ReadMembershipAsync(factory, tenantRegistryId, token))
                .ConfigureAwait(false);
        }

        private async Task<bool> ReadMembershipAsync(Func<DbContext> factory, int tenantRegistryId,
            CancellationToken token)
        {
            await using var dbContext = factory();

            return await dbContext.UserInTenant.AnyAsync(
                    w => w.User == userName && w.TenantRegistryId == tenantRegistryId, token)
                .ConfigureAwait(false);
        }

        private async Task<int?> CallerTenantRegistryIdAsync(CancellationToken token)
        {
            if (dbContextFactory == null || string.IsNullOrWhiteSpace(userName))
            {
                return null;
            }

            return await AuthorisedAsync(state => state.FirstTenantRegistryId, async factory =>
            {
                await using var dbContext = factory();

                return await dbContext.UserInTenant.Where(w => w.User == userName)
                    .Select(s => (int?)s.TenantRegistryId)
                    .FirstOrDefaultAsync(token)
                    .ConfigureAwait(false);
            }).ConfigureAwait(false);
        }

        private async Task<bool> CallerMayRecallAsync(
            Engine.EntityAnalysisModelManager.EntityAnalysisModel.EntityAnalysisModel model,
            int permissionSpecificationId = ExhaustivePermissionSpecificationId)
        {
            if (userName != null && model.Snapshot.ApiKeyUsers.Contains(userName))
            {
                return true;
            }

            if (dbContextFactory == null || string.IsNullOrWhiteSpace(userName))
            {
                return false;
            }

            var tenantRegistryId = model.Instance.TenantRegistryId;

            return await AuthorisedAsync(
                state => state.TenantRegistryIds.Contains(tenantRegistryId)
                         && state.Permissions.Contains(permissionSpecificationId),
                async factory =>
                {
                    if (!await ReadMembershipAsync(factory, tenantRegistryId, CancellationToken.None)
                            .ConfigureAwait(false))
                    {
                        return false;
                    }

                    await using var dbContext = factory();

                    var permissions = await new PermissionValidation()
                        .GetPermissionsAsync(dbContext, userName, log).ConfigureAwait(false);

                    return permissions.Permissions.Contains(permissionSpecificationId);
                }).ConfigureAwait(false);
        }

        private async Task<(ExhaustiveSearchInstance? Exhaustive, InvokeResult? Failure)>
            ResolveExhaustiveForDirectInvokeAsync(Guid guid, CancellationToken token = default)
        {
            var foundExhaustive = engine!.Context.Tasks.EntityAnalysisModelManager.Context.EntityAnalysisModels
                .ActiveEntityAnalysisModels
                .Where(w => w.Value.Snapshot.ExhaustiveModels.Any(a => a.Guid == guid)).ToList();

            foreach (var (_, value) in foundExhaustive)
            {
                if (!await CallerMayRecallAsync(value).ConfigureAwait(false))
                {
                    continue;
                }

                return (value.Snapshot.ExhaustiveModels.First(a => a.Guid == guid), null);
            }

            if (foundExhaustive.Count > 0)
            {
                return (null, InvokeResult.Forbidden());
            }

            return await HydrateExhaustiveForDirectInvokeAsync(guid, token).ConfigureAwait(false);
        }

        private async Task<(ExhaustiveSearchInstance? Exhaustive, InvokeResult? Failure)>
            HydrateExhaustiveForDirectInvokeAsync(Guid guid, CancellationToken token)
        {
            if (dbContextFactory == null || string.IsNullOrWhiteSpace(userName))
            {
                return (null, InvokeResult.Empty(404));
            }

            await using var dbContext = dbContextFactory();

            var record = await new ExhaustiveSearchInstanceRepository(dbContext).GetByGuidAsync(guid, token)
                .ConfigureAwait(false);

            if (record?.EntityAnalysisModelId == null)
            {
                return (null, InvokeResult.Empty(404));
            }

            var entityAnalysisModel = await dbContext.EntityAnalysisModel
                .FirstOrDefaultAsync(w => w.Id == record.EntityAnalysisModelId.Value
                                          && (w.Deleted == null || w.Deleted == 0), token).ConfigureAwait(false);

            if (entityAnalysisModel?.TenantRegistryId == null)
            {
                return (null, InvokeResult.Empty(404));
            }

            if (!await CallerBelongsToTenantOfCallbackAsync(entityAnalysisModel.TenantRegistryId.Value, token)
                    .ConfigureAwait(false))
            {
                return (null, InvokeResult.Forbidden());
            }

            var mayUseModel = await (
                    from u in dbContext.UserRegistry
                    join rr in dbContext.RoleRegistry on u.RoleRegistryGuid equals rr.Guid
                    join r in dbContext.EntityAnalysisModelRole on rr.Guid equals r.RoleRegistryGuid
                    where u.Name == userName && u.Active == 1
                    where u.Deleted == 0 || u.Deleted == null
                    where rr.Deleted == 0 || rr.Deleted == null
                    where r.Deleted == 0 || r.Deleted == null
                    where r.EntityAnalysisModelGuid == entityAnalysisModel.Guid
                    select r)
                .AnyAsync(token).ConfigureAwait(false);

            if (!mayUseModel)
            {
                var permissions = await new PermissionValidation()
                    .GetPermissionsAsync(dbContext, userName, log).ConfigureAwait(false);

                if (!permissions.Permissions.Contains(ExhaustivePermissionSpecificationId))
                {
                    return (null, InvokeResult.Forbidden());
                }
            }

            var promoted = await new ExhaustiveSearchInstancePromotedTrialInstanceRepository(dbContext)
                .GetLastActiveByExhaustiveSearchInstanceIdAsync(record.Id, token).ConfigureAwait(false);

            if (promoted == null)
            {
                return (null, InvokeResult.Empty(404));
            }

            var variableRows = await new GetExhaustiveSearchInstancePromotedTrialInstanceVariableQuery(dbContext)
                .ExecuteByExhaustiveSearchInstanceTrialInstanceIdAsync(
                    promoted.ExhaustiveSearchInstanceTrialInstanceId.GetValueOrDefault(), token)
                .ConfigureAwait(false);

            var exhaustive = SyncExhaustiveSearchInstancesExtensions.BuildExhaustiveModel(record, promoted,
                variableRows,
                engine!.Context.JsonSerializationHelper.DeserializeTopologyNetworkJsonSerializerSettings,
                ex => log.Error($"Exhaustive Recall: GUID {guid} failed to load the promoted network as {ex}."),
                dynamicEnvironment);

            return (exhaustive, null);
        }

        internal const int SanctionPermissionSpecificationId = 29;

        public async Task<InvokeResult> SanctionAsync(SanctionSearchRequestDto request,
            CancellationToken token = default)
        {
            try
            {
                if (!PublicInvokeEnabled()
                    || !dynamicEnvironment.AppSettings("EnableEngine")
                        .Equals("True", StringComparison.OrdinalIgnoreCase))
                {
                    return InvokeResult.Empty(404);
                }

                if (engine?.Context is not { Ready: true })
                {
                    return InvokeResult.Empty(503);
                }

                if (!await CallerMaySearchSanctionsAsync(token).ConfigureAwait(false))
                {
                    return InvokeResult.Forbidden();
                }

                if (!ParseRateLimiter.TryAcquire($"sanction:{userName}",
                        SanctionSetting("SanctionSearchMaxPerUserPerWindow", 300),
                        TimeSpan.FromSeconds(SanctionSetting("SanctionSearchWindowSeconds", 60)), DateTime.UtcNow))
                {
                    if (log.IsWarnEnabled)
                    {
                        log.Warn($"Sanction Fetch: rate limited user={userName}");
                    }

                    return InvokeResult.Empty(429);
                }

                var validationResult = await new SanctionSearchRequestDtoValidator(localiser)
                    .ValidateAsync(request, token)
                    .ConfigureAwait(false);

                if (!validationResult.IsValid)
                {
                    throw new DtoValidationException(validationResult);
                }

                var multiPartString = request.MultiPartString ?? string.Empty;

                var distance = string.IsNullOrWhiteSpace(request.Distance)
                    ? 0
                    : int.Parse(request.Distance, CultureInfo.InvariantCulture);

                var maxDistanceRatio = ParseOptionalDouble(request.MaxDistanceRatio);
                var maxCoverageRatio = ParseOptionalDouble(request.MaxCoverageRatio);
                var matchOptions = SanctionMatchOptionsOf(request);

                Interlocked.Increment(ref engine.Context.Counters.HttpCounterSanction);

                var effectiveMaxDistanceRatio = maxDistanceRatio ??
                                                LevenshteinDistance.ParseNullableDistanceRatio(
                                                    dynamicEnvironment.AppSettings(
                                                        "SanctionsLevenshteinMaxDistanceRatio"));

                var effectiveMaxCoverageRatio = maxCoverageRatio ??
                                                LevenshteinDistance.ParseNullableCoverageRatio(
                                                    dynamicEnvironment.AppSettings(
                                                        "SanctionsLevenshteinMaxCoverageRatio"));

                if (log.IsInfoEnabled)
                {
                    log.Info(
                        $"Sanction Fetch: Reached Sanction Get controller with distance of {distance}, max distance ratio of {effectiveMaxDistanceRatio}, max coverage ratio of {effectiveMaxCoverageRatio}, match options {matchOptions} and string of {multiPartString}.");
                }

                var sanctionEntryReturns = new LevenshteinDistance(effectiveMaxDistanceRatio, effectiveMaxCoverageRatio,
                        matchOptions)
                    .CheckMultipartString(multiPartString, distance, engine.Context.Sanctions.SanctionsEntries,
                        engine.Context.Sanctions.SanctionsStopTokens);

                var entries = sanctionEntryReturns
                    .OrderBy(sanctionEntryReturn => sanctionEntryReturn.LevenshteinDistance)
                    .ThenBy(sanctionEntryReturn => sanctionEntryReturn.SanctionEntry.SanctionEntryId)
                    .Take(SanctionSetting("SanctionSearchMaxEntries", 1000))
                    .Select(sanctionEntryReturn => new SanctionEntryDto
                    {
                        Reference = sanctionEntryReturn.SanctionEntry.SanctionEntryReference,
                        Value = string.Join(' ', sanctionEntryReturn.SanctionEntry.SanctionElementValue),
                        SanctionEntrySourceId = sanctionEntryReturn.SanctionEntry.SanctionEntrySourceId,
                        Source = engine.Context.Sanctions.SanctionsSources.TryGetValue(sanctionEntryReturn.SanctionEntry
                            .SanctionEntrySourceId, out var source)
                            ? source.Name
                            : "Missing",
                        Distance = sanctionEntryReturn.LevenshteinDistance,
                        Id = sanctionEntryReturn.SanctionEntry.SanctionEntryId
                    })
                    .ToList();

                var groupBySource = sanctionEntryReturns
                    .GroupBy(sanctionEntryReturn => sanctionEntryReturn.SanctionEntry.SanctionEntrySourceId)
                    .Select(sourceGroup =>
                    {
                        var sourceMatches = sourceGroup.ToList();

                        return new SanctionSourceAggregationDto
                        {
                            SourceId = sourceGroup.Key,
                            SourceName =
                                engine.Context.Sanctions.SanctionsSources.TryGetValue(sourceGroup.Key, out var source)
                                    ? source.Name
                                    : "Missing",
                            Sum = SanctionAggregationCalculator.CalculateSum(sourceMatches),
                            Average = SanctionAggregationCalculator.CalculateAverage(sourceMatches),
                            Count = SanctionAggregationCalculator.CalculateCount(sourceMatches),
                            Max = SanctionAggregationCalculator.CalculateMax(sourceMatches),
                            Min = SanctionAggregationCalculator.CalculateMin(sourceMatches),
                            First = SanctionAggregationCalculator.CalculateFirst(sourceMatches),
                            Last = SanctionAggregationCalculator.CalculateLast(sourceMatches),
                            Confidence = SanctionAggregationCalculator.CalculateConfidence(sourceMatches)
                        };
                    })
                    .OrderBy(sourceAggregation => sourceAggregation.SourceName, StringComparer.CurrentCulture)
                    .ToList();

                var total = new SanctionAggregationDto
                {
                    Sum = SanctionAggregationCalculator.CalculateSum(sanctionEntryReturns),
                    Average = SanctionAggregationCalculator.CalculateAverage(sanctionEntryReturns),
                    Count = SanctionAggregationCalculator.CalculateCount(sanctionEntryReturns),
                    Max = SanctionAggregationCalculator.CalculateMax(sanctionEntryReturns),
                    Min = SanctionAggregationCalculator.CalculateMin(sanctionEntryReturns),
                    First = SanctionAggregationCalculator.CalculateFirst(sanctionEntryReturns),
                    Last = SanctionAggregationCalculator.CalculateLast(sanctionEntryReturns),
                    Confidence = SanctionAggregationCalculator.CalculateConfidence(sanctionEntryReturns)
                };

                return InvokeResult.Json(200, new SanctionSearchResponseDto
                {
                    Aggregations = new SanctionAggregationsDto
                    {
                        Total = total,
                        BySource = groupBySource
                    },
                    Entries = entries
                });
            }
            catch (DtoValidationException)
            {
                throw;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.Error($"Sanction Fetch: Has seen an error as {ex}. Returning 500.");

                if (engine?.Context != null)
                {
                    Interlocked.Increment(ref engine.Context.Counters.HttpCounterAllError);
                }

                return InvokeResult.Empty(500);
            }
        }

        internal static SanctionMatchOptions SanctionMatchOptionsOf(SanctionSearchRequestDto request)
        {
            var defaults = new SanctionMatchOptions();

            return new SanctionMatchOptions(
                string.IsNullOrWhiteSpace(request.MatchAlgorithmId)
                    ? defaults.AlgorithmId
                    : byte.Parse(request.MatchAlgorithmId, CultureInfo.InvariantCulture),
                ParseOptionalDouble(request.MinimumSimilarity) ?? defaults.MinimumSimilarity,
                bool.TryParse(request.Transliterate, out var transliterate) ? transliterate : defaults.Transliterate);
        }

        private int SanctionSetting(string key, int fallback)
        {
            return int.TryParse(dynamicEnvironment.AppSettings(key), NumberStyles.Integer,
                CultureInfo.InvariantCulture, out var value) && value > 0
                ? value
                : fallback;
        }

        private async Task<bool> CallerMaySearchSanctionsAsync(CancellationToken token)
        {
            if (dbContextFactory == null || string.IsNullOrWhiteSpace(userName))
            {
                return false;
            }

            var allowed = await AuthorisedAsync(
                state => state.ActiveUser && state.Permissions.Contains(SanctionPermissionSpecificationId),
                async factory =>
                {
                    await using var dbContext = factory();

                    var permissions = await new PermissionValidation()
                        .GetPermissionsAsync(dbContext, userName, log).ConfigureAwait(false);

                    return permissions.ActiveUser &&
                           permissions.Permissions.Contains(SanctionPermissionSpecificationId);
                }).ConfigureAwait(false);

            token.ThrowIfCancellationRequested();

            return allowed;
        }

        private static double? ParseOptionalDouble(string? value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : double.Parse(value, CultureInfo.InvariantCulture);
        }

        public async Task<InvokeResult> TagAsync(ArchiveTagDto? model, CancellationToken token = default)
        {
            try
            {
                if (!PublicInvokeEnabled())
                {
                    return InvokeResult.Empty(404);
                }

                if (engine?.Context is not { Ready: true })
                {
                    return InvokeResult.Empty(503);
                }

                if (model == null)
                {
                    return InvokeResult.Empty(400);
                }

                if (log.IsInfoEnabled)
                {
                    log.Info(
                        $"Tagging: Controller has Put request with guid {model.EntityAnalysisModelInstanceEntryGuid}," +
                        $" name {string.Join(", ", model.Tag ?? [])}.");
                }

                Interlocked.Increment(ref engine.Context.Counters.HttpCounterTag);

                var tag = new TagMessage
                {
                    Tag = model.Tag,
                    EntityAnalysisModelInstanceEntryGuid = model.EntityAnalysisModelInstanceEntryGuid,
                    UserName = userName,
                    EnqueuedDate = DateTime.UtcNow
                };

                if (model.Tag != null && model.EntityAnalysisModelInstanceEntryGuid != Guid.Empty)
                {
                    var tenantRegistryId = await CallerTenantRegistryIdAsync(token).ConfigureAwait(false);

                    if (tenantRegistryId == null)
                    {
                        return InvokeResult.Forbidden();
                    }

                    await engine.Context.ConcurrentQueues.PendingTagging
                        .EnqueueAsync(new RespMessageQueueOwner(tenantRegistryId.Value, null), tag, token)
                        .ConfigureAwait(false);
                }

                if (log.IsInfoEnabled)
                {
                    log.Info(
                        "Tagging: Controller has put tag in queue with guid " +
                        $"{tag.EntityAnalysisModelInstanceEntryGuid} and tags {string.Join(", ", model.Tag ?? [])}.  Returning Ok.");
                }

                return InvokeResult.Empty(200);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.Error(
                    "Tagging: An error has been created while tagging guid " +
                    $"{model?.EntityAnalysisModelInstanceEntryGuid} as {ex}.");

                engine?.Context?.Counters.HttpCounterAllError += 1;

                return InvokeResult.Empty(500);
            }
        }

        private InvokeResult ErrorFor(string? guidRouteValue, int statusCode, string message)
        {
            if (!Guid.TryParse(guidRouteValue, out var guid)
                || engine?.Context?.Tasks?.EntityAnalysisModelManager?.Context?.EntityAnalysisModels
                    ?.ActiveEntityAnalysisModels is not { } models)
            {
                return InvokeResult.Json(statusCode, message);
            }

            var model = models.Values.FirstOrDefault(m => m.Instance.Guid == guid
                                                          && m.Snapshot.Users.Contains(userName));

            return model != null ? ModelError(model, statusCode, message) : InvokeResult.Json(statusCode, message);
        }

        private static InvokeResult ModelError(
            Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.EntityAnalysisModel model, int statusCode,
            string message)
        {
            return model.Flags.PayloadFormat == PayloadFormat.Xml
                ? InvokeResult.Content(statusCode, ResponseTranscoder.ValueToXml(message),
                    ResponseTranscoder.XmlContentType)
                : InvokeResult.Json(statusCode, message);
        }

        private static InvokeResult DuplicateOf(
            Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.EntityAnalysisModel model,
            DuplicateInvocationException duplicate)
        {
            if (duplicate.HasResponse)
            {
                var contentType = duplicate.ResponseContentType ?? ResponseTranscoder.JsonContentType;

                return InvokeResult.Content(IdempotentReplayMarker.Mark(duplicate.ResponseBody!, contentType),
                    contentType);
            }

            var result = ModelError(model, 409, duplicate.InProgress
                ? "Duplicate request, the original is still being processed."
                : "Duplicate request, the original has already been processed.");

            return duplicate.InProgress ? result.WithHeader(RetryAfterHeader, RetryAfterSeconds) : result;
        }

        public async Task<InvokeResult> InvokeModelAsync(string? guidRouteValue, string? asyncRouteValue,
            Func<int, Task<MemoryStream>> readBodyAsync, bool hasContentLength,
            IReadOnlyList<string?>? idempotencyKeyValues = null)
        {
            try
            {
                if (!PublicInvokeEnabled())
                {
                    return InvokeResult.Empty(404);
                }

                if (engine?.Context is not { Ready: true })
                {
                    return InvokeResult.Empty(503).WithHeader(RetryAfterHeader, RetryAfterSeconds);
                }

                if (!IdempotencyKeyHeader.TryParse(idempotencyKeyValues, out var idempotencyKey))
                {
                    return ErrorFor(guidRouteValue, 400, "The Idempotency-Key header is not valid.");
                }

                Interlocked.Increment(ref engine.Context.Counters.HttpCounterModel);

                var maxRequestBytes = int.Parse(dynamicEnvironment.AppSettings("MaxInvokeControllerRequestBytes"));

                MemoryStream ms;

                try
                {
                    ms = await readBodyAsync(maxRequestBytes).ConfigureAwait(false);
                }
                catch (ExceededBytesException)
                {
                    return ErrorFor(guidRouteValue, 400, "Exceeded the maximum allowed bytes in POST body.");
                }
                catch (ZeroBytesException)
                {
                    return ErrorFor(guidRouteValue, 400, "Empty POST body.");
                }

                try
                {
                    if (!Guid.TryParse(guidRouteValue, out var guid))
                    {
                        return InvokeResult.Empty(404);
                    }

                    var async = false;

                    if (asyncRouteValue != null)
                    {
                        async = asyncRouteValue.Equals("Async", StringComparison.OrdinalIgnoreCase);
                        Interlocked.Increment(ref engine.Context.Counters.HttpCounterModelAsync);
                    }

                    var foundModels = engine.Context.Tasks.EntityAnalysisModelManager.Context.EntityAnalysisModels
                        .ActiveEntityAnalysisModels
                        .Where(modelKvp => guid == modelKvp.Value.Instance.Guid).ToList();

                    if (foundModels.Count == 0)
                    {
                        return InvokeResult.Empty(404);
                    }

                    foreach (var (_, value) in foundModels)
                    {
                        if (!value.Snapshot.Users.Contains(userName))
                        {
                            continue;
                        }

                        if (log.IsInfoEnabled)
                        {
                            log.Info(
                                $"HTTP Handler Entity: GUID matched for Requested Model GUID {guid}.  Model id is {value.Instance.Id}.");
                        }

                        if (log.IsInfoEnabled)
                        {
                            log.Info(
                                $"HTTP Handler Entity: GUID payload {guid} model id is {value.Instance.Id} will now begin payload parsing.");
                        }

                        if (hasContentLength)
                        {
                            try
                            {
                                // ReSharper disable once RedundantNameQualifier
                                var context = await EntityAnalysisModelInvoke.InvokeAsync(
                                    value,
                                    ms,
                                    maxRequestBytes,
                                    async,
                                    idempotencyKey).ConfigureAwait(false);

                                var (bytes, contentType) = ResponseFinaliser.Resolve(context);

                                if (bytes != null && bytes.Length != 0)
                                {
                                    return InvokeResult.Content(bytes, contentType);
                                }

                                log.Error(
                                    $"HTTP Handler Entity: The engine processed the request for model id {value.Instance.Id} but produced no response as it hit an error (see the engine log). Returning 500.");

                                Interlocked.Increment(ref engine.Context.Counters.HttpCounterAllError);

                                return InvokeResult.Empty(500);
                            }
                            catch (DuplicateInvocationException ex)
                            {
                                Interlocked.Increment(ref engine.Context.Counters.HttpCounterModelDuplicate);

                                return DuplicateOf(value, ex);
                            }
                            catch (InvokeIdempotencyUnavailableException)
                            {
                                Interlocked.Increment(ref engine.Context.Counters.HttpCounterAllError);

                                return ModelError(value, 503,
                                        "The request could not be checked for duplication, try again.")
                                    .WithHeader(RetryAfterHeader, RetryAfterSeconds);
                            }
                            catch (IdempotencyKeyMismatchException)
                            {
                                return ModelError(value, 422,
                                    "The Idempotency-Key has already been used with a different request body.");
                            }
                            catch (ExceededBytesException)
                            {
                                return ModelError(value, 400, "Exceeded the maximum allowed bytes in POST body.");
                            }
                            catch (ExceededQueueLengthException)
                            {
                                return ModelError(value, 429, "Too many asynchronous requests in the queue.")
                                    .WithHeader(RetryAfterHeader, RetryAfterSeconds);
                            }
                            catch (ReferenceDateInFutureException)
                            {
                                return ModelError(value, 400, "Reference Date can't be in the future.");
                            }
                            catch (ZeroBytesException)
                            {
                                return ModelError(value, 400, "Empty POST body.");
                            }
                            catch (JsonException ex)
                            {
                                if (log.IsWarnEnabled)
                                {
                                    log.Warn(
                                        $"HTTP Handler Entity: The POST body is not a valid JSON object: {ex.Message}");
                                }

                                return ModelError(value, 400, "Malformed JSON in POST body.");
                            }
                            catch (XmlException ex)
                            {
                                if (log.IsWarnEnabled)
                                {
                                    log.Warn(
                                        $"HTTP Handler Entity: The POST body is not a valid XML document: {ex.Message}");
                                }

                                return ModelError(value, 400, "Malformed XML in POST body.");
                            }
                        }

                        if (log.IsInfoEnabled)
                        {
                            log.Info(
                                "HTTP Handler Entity: Json content body is zero.");
                        }

                        return ModelError(value, 400, "Content body is zero length.");
                    }

                    if (log.IsInfoEnabled)
                    {
                        log.Info(
                            $"HTTP Handler Entity: Could not locate the model for Guid {guid}.");
                    }

                    return InvokeResult.Forbidden();
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    log.Error($"HTTP Handler Entity: Error as {ex}.  Returning 500.");

                    return InvokeResult.Empty(500);
                }
            }
            catch (ClientRequestException ex)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn(
                        $"HTTP Handler Entity: Client did not complete the request body as {ex.Message}.  " +
                        $"Returning {ex.StatusCode}.");
                }

                return InvokeResult.Empty(ex.StatusCode);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.Error(
                    $"HTTP Handler Entity: Error as {ex}.  Returning 500.");

                engine?.Context.Counters.HttpCounterAllError += 1;

                return InvokeResult.Empty(500);
            }
        }

        internal static bool RecallBodyHasValidTypes(
            ExhaustiveSearchInstance exhaustive, JObject recallBody)
        {
            foreach (var variable in exhaustive.NetworkVariablesInOrder)
            {
                if (!recallBody.TryGetValue(variable.IsCategorical ? variable.CategoricalSourceName : variable.Name,
                        StringComparison.Ordinal, out var token))
                {
                    continue;
                }

                if (variable.IsCategorical)
                {
                    if (token.Type is JTokenType.Object or JTokenType.Array or JTokenType.Constructor
                            or JTokenType.Property or JTokenType.Comment or JTokenType.Raw or JTokenType.Bytes
                        || (token.Type == JTokenType.Float && !double.IsFinite(token.Value<double>())))
                    {
                        return false;
                    }

                    continue;
                }

                var valid = token.Type switch
                {
                    JTokenType.Integer => true,
                    JTokenType.Float => double.IsFinite(token.Value<double>()),
                    JTokenType.Boolean or JTokenType.Null => true,
                    JTokenType.String => double.TryParse(token.Value<string>(),
                        NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed) && double.IsFinite(parsed),
                    _ => false
                };

                if (!valid)
                {
                    return false;
                }
            }

            return true;
        }

        public async Task<InvokeResult> ExhaustiveSearchInstanceAsync(string? guidRouteValue,
            Func<int, Task<MemoryStream>> readBodyAsync)
        {
            try
            {
                if (!PublicInvokeEnabled())
                {
                    return InvokeResult.Empty(404);
                }

                if (engine?.Context is not { Ready: true })
                {
                    return InvokeResult.Empty(503);
                }

                Interlocked.Increment(ref engine.Context.Counters.HttpCounterExhaustive);

                MemoryStream ms;

                try
                {
                    ms = await readBodyAsync(
                        int.Parse(dynamicEnvironment.AppSettings("MaxInvokeControllerRequestBytes"))
                    ).ConfigureAwait(false);
                }
                catch (ExceededBytesException)
                {
                    return InvokeResult.Json(400, "Exceeded the maximum allowed bytes in POST body.");
                }
                catch (ZeroBytesException)
                {
                    return InvokeResult.Json(400, "Empty POST body.");
                }

                if (!Guid.TryParse(guidRouteValue, out var guid))
                {
                    return InvokeResult.Empty(404);
                }

                if (log.IsInfoEnabled)
                {
                    log.Info($"Exhaustive Recall:  Recall received for {guid}.  Invoking handler.");
                }

                var (exhaustive, failure) = await ResolveExhaustiveForDirectInvokeAsync(guid).ConfigureAwait(false);

                if (failure != null || exhaustive == null)
                {
                    return failure ?? InvokeResult.Empty(404);
                }

                JObject recallBody;

                try
                {
                    recallBody = JObject.Parse(Encoding.UTF8.GetString(ms.ToArray()));
                }
                catch (JsonException)
                {
                    return InvokeResult.Json(400, "Malformed JSON in POST body.");
                }

                if (!RecallBodyHasValidTypes(exhaustive, recallBody))
                {
                    return InvokeResult.Json(400, "Exhaustive recall input has an invalid shape or types.");
                }

                var (recalled, relevance) = engine.Context.RecallExhaustiveWithExplainability(exhaustive, recallBody);

                if (!double.IsFinite(recalled))
                {
                    log.Error($"Exhaustive Recall: The recall for {guid} was not a finite number.  Returning 500.");

                    Interlocked.Increment(ref engine.Context.Counters.HttpCounterAllError);

                    return InvokeResult.Empty(500);
                }

                if (log.IsInfoEnabled)
                {
                    log.Info(
                        $"Exhaustive Recall:  Has invoked the handler and returned a value of {recalled}.  Returning.");
                }

                var response = new ExhaustiveRecallDto
                {
                    Score = Math.Round(recalled, 4),
                    BaseValue = relevance?.BaseValue ?? 0,
                    Relevance = relevance?.Variables.Select(v => new ExhaustiveRecallVariableRelevanceDto
                    {
                        Name = v.Name,
                        ConnectionWeight = v.ConnectionWeight,
                        LrpRelevance = v.LrpRelevance
                    }).ToList() ?? [],
                    NodeRelevance = relevance?.NodeRelevance.Select(l => l.ToList()).ToList() ?? []
                };

                return InvokeResult.Json(200, response);
            }
            catch (ClientRequestException ex)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn(
                        $"Exhaustive Recall: Client did not complete the request body as {ex.Message}.  " +
                        $"Returning {ex.StatusCode}.");
                }

                return InvokeResult.Empty(ex.StatusCode);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.Error($"Exhaustive Recall:  An error has been raised as {ex}.  Returning 500.");

                engine?.Context?.Counters.HttpCounterAllError += 1;

                return InvokeResult.Empty(500);
            }
        }

        public async Task<InvokeResult> ExhaustiveSearchInstanceBatchAsync(string? guidRouteValue,
            Func<Func<DatasetKind, Stream, Task<InvokeResult>>, Task<InvokeResult>> readUploadAsync,
            CancellationToken token = default)
        {
            try
            {
                if (!PublicInvokeEnabled())
                {
                    return InvokeResult.Empty(404);
                }

                if (engine?.Context is not { Ready: true })
                {
                    return InvokeResult.Empty(503);
                }

                if (!Guid.TryParse(guidRouteValue, out var guid))
                {
                    return InvokeResult.Empty(404);
                }

                var (exhaustive, failure) = await ResolveExhaustiveForDirectInvokeAsync(guid, token)
                    .ConfigureAwait(false);

                if (failure != null || exhaustive == null)
                {
                    return failure ?? InvokeResult.Empty(404);
                }

                return await readUploadAsync((kind, body) => RecallBatchAsync(exhaustive, kind, body, token))
                    .ConfigureAwait(false);
            }
            catch (ClientRequestException ex)
            {
                return InvokeResult.Empty(ex.StatusCode);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.Error($"Exhaustive Batch Recall:  An error has been raised as {ex}.  Returning 500.");

                engine?.Context?.Counters.HttpCounterAllError += 1;

                return InvokeResult.Empty(500);
            }
        }

        private async Task<InvokeResult> RecallBatchAsync(ExhaustiveSearchInstance exhaustive, DatasetKind kind,
            Stream body, CancellationToken token)
        {
            var limits = DatasetLimitsFactory.FromEnvironment(dynamicEnvironment) with
            {
                MaxRows = MaxBatchRecallRows()
            };

            var rows = new List<(long RowNumber, DatasetCell[] Cells)>();

            DatasetParseReport report;

            try
            {
                report = kind == DatasetKind.Csv
                    ? await DatasetCsvParser.ParseAsync(body, limits, SinkAsync, token).ConfigureAwait(false)
                    : await DatasetJsonParser.ParseAsync(body, limits, SinkAsync, token).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                return InvokeResult.Json(400, new { code = "UploadRejected", message = ex.Message });
            }

            if (!report.Success)
            {
                return InvokeResult.Json(400, new
                {
                    code = "UploadRejected",
                    errors = report.Errors.Select(e => e.Message).ToList()
                });
            }

            var headers = report.Columns.Select(c => c.Header).ToArray();

            var result = new ExhaustiveBatchRecallResultDto
            {
                RowCount = report.RowCount,
                Warnings = report.Warnings
            };

            foreach (var key in exhaustive.NetworkVariablesInOrder.Select(variable =>
                         variable.IsCategorical ? variable.CategoricalSourceName : variable.Name))
            {
                (headers.Contains(key, StringComparer.Ordinal) ? result.MappedVariables : result.UnmappedVariables)
                    .Add(key);
            }

            foreach (var (rowNumber, cells) in rows)
            {
                var jObject = new JObject();

                for (var i = 0; i < headers.Length && i < cells.Length; i++)
                {
                    jObject[headers[i]] = cells[i].Kind switch
                    {
                        DatasetCellKind.Number => new JValue(cells[i].Number),
                        DatasetCellKind.Text => new JValue(cells[i].Text),
                        _ => JValue.CreateNull()
                    };
                }

                if (!RecallBodyHasValidTypes(exhaustive, jObject))
                {
                    result.Rows.Add(new ExhaustiveBatchRecallRowDto
                    {
                        RowNumber = rowNumber,
                        Error = "One or more mapped values could not be interpreted as the trained variable's " +
                                "type."
                    });

                    continue;
                }

                var (recalled, relevance) = engine!.Context.RecallExhaustiveWithExplainability(exhaustive, jObject);

                if (!double.IsFinite(recalled))
                {
                    result.Rows.Add(new ExhaustiveBatchRecallRowDto
                    {
                        RowNumber = rowNumber,
                        Error = "The recall for this row was not a finite number."
                    });

                    continue;
                }

                result.Rows.Add(new ExhaustiveBatchRecallRowDto
                {
                    RowNumber = rowNumber,
                    Score = Math.Round(recalled, 4),
                    BaseValue = relevance?.BaseValue ?? 0,
                    Relevance = relevance?.Variables.Select(v => new ExhaustiveRecallVariableRelevanceDto
                    {
                        Name = v.Name,
                        ConnectionWeight = v.ConnectionWeight,
                        LrpRelevance = v.LrpRelevance
                    }).ToList() ?? []
                });

                result.ScoredCount++;
            }

            return InvokeResult.Json(200, result);

            ValueTask SinkAsync(DatasetRow row, CancellationToken _)
            {
                rows.Add((row.RowNumber, (DatasetCell[])row.Cells.Clone()));

                return ValueTask.CompletedTask;
            }
        }

        private int MaxBatchRecallRows()
        {
            return int.TryParse(dynamicEnvironment.AppSettings("ExhaustiveBatchRecallMaxRows"),
                out var parsed) && parsed > 0
                ? parsed
                : 2000;
        }

        internal static bool RecallBodyHasValidTypesForAdvancedAnalytics(
            AdvancedAnalyticsModel model, JObject recallBody)
        {
            foreach (var variable in model.VariablesInOrder)
            {
                if (!recallBody.TryGetValue(variable.Name, StringComparison.Ordinal, out var token))
                {
                    continue;
                }

                var valid = token.Type switch
                {
                    JTokenType.Integer => true,
                    JTokenType.Float => double.IsFinite(token.Value<double>()),
                    JTokenType.Boolean or JTokenType.Null => true,
                    JTokenType.String => double.TryParse(token.Value<string>(),
                        NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed) && double.IsFinite(parsed),
                    _ => false
                };

                if (!valid)
                {
                    return false;
                }
            }

            return true;
        }

        public async Task<InvokeResult> AdvancedAnalyticsAsync(string? guidRouteValue,
            Func<int, Task<MemoryStream>> readBodyAsync)
        {
            try
            {
                if (!PublicInvokeEnabled())
                {
                    return InvokeResult.Empty(404);
                }

                if (engine?.Context is not { Ready: true })
                {
                    return InvokeResult.Empty(503);
                }

                MemoryStream ms;

                try
                {
                    ms = await readBodyAsync(
                        int.Parse(dynamicEnvironment.AppSettings("MaxInvokeControllerRequestBytes"))
                    ).ConfigureAwait(false);
                }
                catch (ExceededBytesException)
                {
                    return InvokeResult.Json(400, "Exceeded the maximum allowed bytes in POST body.");
                }
                catch (ZeroBytesException)
                {
                    return InvokeResult.Json(400, "Empty POST body.");
                }

                if (!Guid.TryParse(guidRouteValue, out var guid))
                {
                    return InvokeResult.Empty(404);
                }

                if (log.IsInfoEnabled)
                {
                    log.Info($"Advanced Analytics Recall: Recall received for {guid}. Invoking handler.");
                }

                var found = engine.Context.Tasks.EntityAnalysisModelManager.Context.EntityAnalysisModels
                    .ActiveEntityAnalysisModels
                    .Where(w => w.Value.Snapshot.AdvancedAnalyticsModels.Any(a => a.Guid == guid)).ToList();

                if (found.Count == 0)
                {
                    return InvokeResult.Empty(404);
                }

                foreach (var (_, value) in found)
                {
                    if (!await CallerMayRecallAsync(value, AdvancedAnalyticsRecallPermissionSpecificationId)
                            .ConfigureAwait(false))
                    {
                        continue;
                    }

                    JObject recallBody;

                    try
                    {
                        recallBody = JObject.Parse(Encoding.UTF8.GetString(ms.ToArray()));
                    }
                    catch (JsonException)
                    {
                        return InvokeResult.Json(400, "Advanced Analytics recall input is not valid JSON.");
                    }

                    var model = value.Snapshot.AdvancedAnalyticsModels.First(a => a.Guid == guid);

                    if (!RecallBodyHasValidTypesForAdvancedAnalytics(model, recallBody))
                    {
                        return InvokeResult.Json(400, "Advanced Analytics recall input has an invalid shape or types.");
                    }

                    var (score, adaptation) = engine.Context.RecallAdvancedAnalyticsWithExplainability(guid,
                        recallBody);

                    if (!double.IsFinite(score))
                    {
                        log.Error(
                            $"Advanced Analytics Recall: The recall for {guid} was not a finite number. Returning 500.");

                        engine.Context.Counters.HttpCounterAllError += 1;

                        return InvokeResult.Empty(500);
                    }

                    var response = new AdvancedAnalyticsRecallDto
                    {
                        Score = Math.Round(score, 4),
                        BaseValue = adaptation?.Contribution?.BaseValue,
                        Contribution = adaptation?.Contribution?.Items.Select(i =>
                            new AdvancedAnalyticsRecallContributionDto
                            {
                                Name = i.Name,
                                Weight = i.Weight,
                                Significance = i.Significance,
                                Source = i.Source
                            }).ToList() ?? []
                    };

                    return InvokeResult.Json(200, response);
                }

                return InvokeResult.Forbidden();
            }
            catch (ClientRequestException ex)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn(
                        $"Advanced Analytics Recall: Client did not complete the request body as {ex.Message}. " +
                        $"Returning {ex.StatusCode}.");
                }

                return InvokeResult.Empty(ex.StatusCode);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.Error($"Advanced Analytics Recall: An error has been raised as {ex}. Returning 500.");

                engine?.Context?.Counters.HttpCounterAllError += 1;

                return InvokeResult.Empty(500);
            }
        }
    }
}