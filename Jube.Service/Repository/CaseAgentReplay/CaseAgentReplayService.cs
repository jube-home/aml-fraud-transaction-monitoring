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

using Jube.BackgroundJobs;
using Jube.Service.Agent.Models;
using System.ComponentModel;
using Jube.Data.Query.GetAccessibleCaseWorkflowsQuery;
using Jube.Service.Query.JobAwait;
using Jube.Validations.Repository.CaseAgentReplay;
using Jube.Resources;
using Microsoft.Extensions.Localization;
using Jube.Data.Context;
using Jube.Service.Exceptions.Repository.CaseAgentReplay;
using Jube.Data.Poco;
using Jube.Data.Query.GetCaseAgentReplayResultsQuery;
using Jube.Data.Repository;
using Jube.Dto.Options;
using Jube.Dto.Repository.CaseAgentReplay;
using Jube.Service.Observability;
using Jube.Service.Query.CaseTriage;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Security;
using log4net;
using LinqToDB;
using LinqToDB.Async;

namespace Jube.Service.Repository.CaseAgentReplay
{
    public sealed class CaseAgentReplayService
    {
        public const int WorkflowPermission = 18;
        public const int MaximumActiveReplays = 2;
        public const int MaximumPrompt = CaseAgentReplayRequestDtoValidator.MaxPromptLength;
        public const int MaximumWindowDays = CaseAgentReplayRequestDtoValidator.MaxWindowDays;
        public const int MaximumNote = CaseAgentReplayNoteRequestDtoValidator.MaxNoteLength;
        private static readonly int[] permissions = [WorkflowPermission];

        private readonly DbContext dbContext;
        private readonly string userName;
        private readonly int tenantRegistryId;
        private readonly PermissionValidation permissionValidation;
        private readonly ILog log;
        private readonly ILog auditLog;
        private readonly IServiceChangeBus serviceChangeBus;
        private readonly ReplayThresholds thresholds;
        private readonly IStringLocalizer strings;
        private readonly CaseAgentReplayRequestDtoValidator requestValidator;
        private readonly CaseAgentReplayDispositionRequestDtoValidator dispositionValidator;
        private readonly CaseAgentReplayNoteRequestDtoValidator noteValidator;

        private CaseAgentReplayService(DbContext dbContext, string userName, int tenantRegistryId,
            PermissionValidation permissionValidation, ILog log, ILog auditLog, IServiceChangeBus serviceChangeBus,
            ReplayThresholds thresholds, IStringLocalizer strings)
        {
            this.thresholds = thresholds;
            this.strings = strings;
            requestValidator = new CaseAgentReplayRequestDtoValidator(strings);
            dispositionValidator = new CaseAgentReplayDispositionRequestDtoValidator(strings);
            noteValidator = new CaseAgentReplayNoteRequestDtoValidator(strings);
            this.dbContext = dbContext;
            this.userName = userName;
            this.tenantRegistryId = tenantRegistryId;
            this.permissionValidation = permissionValidation;
            this.log = log;
            this.auditLog = auditLog;
            this.serviceChangeBus = serviceChangeBus;
        }

        public static IReadOnlyList<int> RequiredPermissions => permissions;

        public static Task<CaseAgentReplayService> CreateAsync(DbContext dbContext, string? userName, ILog log,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            ReplayThresholds? thresholds = null,
            CancellationToken token = default)
        {
            return CreateAsync(dbContext, userName, log, stringLocalizerFactory, serviceChangeBus,
                LogManager.GetLogger("Jube.Audit"), thresholds, token);
        }

        internal static async Task<CaseAgentReplayService> CreateAsync(DbContext dbContext, string? userName, ILog log,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus, ILog auditLog,
            ReplayThresholds? thresholds = null,
            CancellationToken token = default)
        {
            var strings = stringLocalizerFactory.Create(typeof(CaseAgentReplayResources));

            if (string.IsNullOrWhiteSpace(userName))
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn("CaseAgentReplay.Create: no authenticated user; refusing.");
                }

                throw new NotAuthenticatedException(strings[CaseAgentReplayResources.NotAuthenticated]);
            }

            var resolvedTenantRegistryId = await UserInTenantRepository
                .GetTenantRegistryIdAsync(dbContext, userName, token).ConfigureAwait(false);

            if (resolvedTenantRegistryId is null)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"CaseAgentReplay.Create: user '{userName}' resolves to no tenant; refusing.");
                }

                throw new NotAuthenticatedException(strings[CaseAgentReplayResources.NotAuthenticated]);
            }

            var permissionValidation = await PermissionValidation.CreateAsync(dbContext, userName, log, token)
                .ConfigureAwait(false);

            return new CaseAgentReplayService(dbContext, userName, resolvedTenantRegistryId.Value, permissionValidation,
                log,
                auditLog, serviceChangeBus, thresholds ?? ReplayThresholds.Default, strings);
        }

        [Description("Queues a replay of the case triage prompt over cases already closed in a date window, to " +
                     "compare what the model would have recommended with what people decided. Returns the guid " +
                     "of the replay straight away; it runs in the background, so read it once with " +
                     "CaseAgentReplayGet and a waitSeconds, which waits for it to end. Optionally replays a prompt supplied " +
                     "for testing in place of the built-in one, so that two prompts over the same window can " +
                     "be compared.")]
        [ServiceOperation("CaseAgentReplayStart", OperationKind.Write)]
        public async Task<Guid> StartAsync(
            [Description(
                "The replay request: closed-date window in UTC (within 366 days), the most cases to replay (1 to 200, default 50), minutes after creation at which facts are cut off (0 to 10080, default 60), an optional Case Workflow guid and an optional prompt to test (at most 4000 characters).")]
            CaseAgentReplayRequestDto? model,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("CaseAgentReplay", "Start", userName, tenantRegistryId, auditLog, log,
                serviceChangeBus);

            try
            {
                ArgumentNullException.ThrowIfNull(model);
                EnsurePermitted("CaseAgentReplay.Start");

                var results = await requestValidator.ValidateAsync(model, token).ConfigureAwait(false);

                if (!results.IsValid)
                {
                    if (log.IsWarnEnabled)
                    {
                        log.Warn($"CaseAgentReplay.Start: validation failed user={userName} " +
                                 $"props=[{string.Join(",", results.Errors.Select(e => e.PropertyName).Distinct())}]");
                    }

                    throw new DtoValidationException(results);
                }

                if (model.CaseWorkflowGuid is { } workflow && (!await WorkflowInTenantAsync(workflow, token)
                        .ConfigureAwait(false) || await new CaseSearchFilterRepository(dbContext, userName,
                            tenantRegistryId).GetAccessibleCaseWorkflowIdAsync(workflow, token)
                        .ConfigureAwait(false) == null))
                {
                    throw new NotFoundException(strings[CaseAgentReplayResources.CaseWorkflowNotFound]);
                }

                if (await new CaseAgentReplayRepository(dbContext, tenantRegistryId).CountPendingOrRunningAsync(token)
                        .ConfigureAwait(false) >= MaximumActiveReplays)
                {
                    throw new ConflictException(strings[CaseAgentReplayResources.ReplaysAlreadyActive]);
                }

                var prompt = string.IsNullOrWhiteSpace(model.Prompt) ? null : model.Prompt.Trim();
                var guid = Guid.NewGuid();

                await new CaseAgentReplayRepository(dbContext, tenantRegistryId).InsertAsync(
                    new Data.Poco.CaseAgentReplay
                    {
                        Guid = guid,
                        TenantRegistryId = tenantRegistryId,
                        StatusId = (short)CaseAgentReplayStatus.Pending,
                        PromptText = prompt,
                        AgentDefinitionHash = CaseTriagePrompt.DefinitionHash(prompt ?? CaseTriagePrompt.Replay),
                        FromDate = DateTime.SpecifyKind(model.FromDate, DateTimeKind.Unspecified),
                        ToDate = DateTime.SpecifyKind(model.ToDate, DateTimeKind.Unspecified),
                        MaximumCases = model.MaximumCases,
                        AsOfMinutes = model.AsOfMinutes,
                        CaseWorkflowGuid = model.CaseWorkflowGuid,
                        CreatedUser = userName,
                        CreatedDate = DateTime.UtcNow
                    }, token).ConfigureAwait(false);

                JobWakeSignal.Signal(JobWakeNames.CaseTriageReplay);

                op.Entity(tenantRegistryId);
                op.Created();

                return guid;
            }
            catch (ForbiddenException)
            {
                op.Outcome("forbidden");
                throw;
            }
            catch (DtoValidationException)
            {
                op.Outcome("invalid");
                throw;
            }
            catch (NotFoundException)
            {
                op.Outcome("not_found");
                throw;
            }
            catch (ConflictException)
            {
                op.Outcome("conflict");
                throw;
            }
            catch (OperationCanceledException)
            {
                op.Outcome("cancelled");
                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"CaseAgentReplay.Start: unexpected failure user={userName}", ex);
                throw;
            }
        }

        [Description("Lists the replays of the case triage prompt the caller can see, each with its status, " +
                     "the window it covered and its agreement figures. Use CaseAgentReplayGet for one replay " +
                     "and its recommendations.")]
        [ServiceOperation("CaseAgentReplayList", OperationKind.Read, Idempotent = true)]
        public async Task<List<CaseAgentReplayDto>> ListAsync(CancellationToken token = default)
        {
            using var op = OperationScope.Start("CaseAgentReplay", "List", userName, tenantRegistryId, auditLog, log,
                serviceChangeBus);

            try
            {
                EnsurePermitted("CaseAgentReplay.List");

                var repository = new CaseAgentReplayRepository(dbContext, tenantRegistryId);
                var replays = await repository.GetOrderByIdDescAsync(20, token).ConfigureAwait(false);
                var list = new List<CaseAgentReplayDto>();

                foreach (var replay in replays)
                {
                    list.Add(CaseAgentReplayMapper.ToDto(replay, await new CaseAgentReplayResultRepository(dbContext)
                        .GetByReplayGuidOrderByCaseIdAsync(replay.Guid, token).ConfigureAwait(false), thresholds));
                }

                return list;
            }
            catch (ForbiddenException)
            {
                op.Outcome("forbidden");
                throw;
            }
            catch (NotFoundException)
            {
                op.Outcome("not_found");
                throw;
            }
            catch (OperationCanceledException)
            {
                op.Outcome("cancelled");
                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"CaseAgentReplay.List: unexpected failure user={userName}", ex);
                throw;
            }
        }

        [Description("Returns one replay: its status, the exact prompt used, the window, how many cases were " +
                     "selected, scored, agreed, missed or over-escalated, its agreement rate, and what the " +
                     "figures suggest should be done once it has completed. To wait for a replay after " +
                     "CaseAgentReplayStart, pass waitSeconds: the call then answers when the replay is Completed " +
                     "or Failed or when the wait is over, whichever is first, so there is no need to read it " +
                     "again and again. A replay asks the model about every case, so it can outlast the wait; " +
                     "one returned Pending or Running is still in progress, not failed.")]
        [ServiceOperation("CaseAgentReplayGet", OperationKind.Read, Idempotent = true)]
        public async Task<CaseAgentReplayDto> GetAsync(
            [Description("Guid of the replay, as returned by CaseAgentReplayStart or CaseAgentReplayList.")]
            Guid guid,
            [Description("How many seconds to wait for the replay to end before answering; 0, the default, answers " +
                         "at once. At most 150.")]
            int waitSeconds = 0,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("CaseAgentReplay", "Get", userName, tenantRegistryId, auditLog, log,
                serviceChangeBus);

            try
            {
                EnsurePermitted("CaseAgentReplay.Get");

                var repository = new CaseAgentReplayRepository(dbContext, tenantRegistryId);

                var replay = await JobAwaiter.WaitAsync(read => RequireAsync(repository, guid, read),
                    waited => waited.StatusId is (short)CaseAgentReplayStatus.Completed
                        or (short)CaseAgentReplayStatus.Failed, waitSeconds, token).ConfigureAwait(false);

                return CaseAgentReplayMapper.ToDto(replay, await new CaseAgentReplayResultRepository(dbContext)
                    .GetByReplayGuidOrderByCaseIdAsync(guid, token).ConfigureAwait(false), thresholds);
            }
            catch (ForbiddenException)
            {
                op.Outcome("forbidden");
                throw;
            }
            catch (NotFoundException)
            {
                op.Outcome("not_found");
                throw;
            }
            catch (OperationCanceledException)
            {
                op.Outcome("cancelled");
                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"CaseAgentReplay.Get: unexpected failure guid={guid} user={userName}", ex);
                throw;
            }
        }

        [Description("Compares two replays over the cases both replayed and scored: how many each answered the " +
                     "same, how many each matched the human outcome on, and the cases they answered " +
                     "differently. Use it to see whether a changed prompt did better.")]
        [ServiceOperation("CaseAgentReplayCompare", OperationKind.Read, Idempotent = true)]
        public async Task<CaseAgentReplayComparisonDto> CompareAsync(
            [Description("Guid of the first replay.")]
            Guid first,
            [Description("Guid of the second replay.")]
            Guid second,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("CaseAgentReplay", "Compare", userName, tenantRegistryId, auditLog, log,
                serviceChangeBus);

            try
            {
                EnsurePermitted("CaseAgentReplay.Compare");

                var repository = new CaseAgentReplayRepository(dbContext, tenantRegistryId);
                var a = await RequireAsync(repository, first, token).ConfigureAwait(false);
                var b = await RequireAsync(repository, second, token).ConfigureAwait(false);
                var aResults = await new CaseAgentReplayResultRepository(dbContext)
                    .GetByReplayGuidOrderByCaseIdAsync(first, token).ConfigureAwait(false);
                var bResults = await new CaseAgentReplayResultRepository(dbContext)
                    .GetByReplayGuidOrderByCaseIdAsync(second, token).ConfigureAwait(false);

                var common = (from x in aResults.Where(r => r.RecommendedOutcomeId is not null)
                    join y in bResults.Where(r => r.RecommendedOutcomeId is not null) on x.CaseId equals y.CaseId
                    select (x, y)).ToList();

                var visible = (await VisibleAsync(first, token).ConfigureAwait(false)).ToDictionary(r => r.CaseId);

                return new CaseAgentReplayComparisonDto
                {
                    First = CaseAgentReplayMapper.ToDto(a, aResults, thresholds),
                    Second = CaseAgentReplayMapper.ToDto(b, bResults, thresholds),
                    CommonCases = common.Count,
                    SameRecommendation = common.Count(c => c.x.RecommendedOutcomeId == c.y.RecommendedOutcomeId),
                    FirstAgreed = common.Count(c => c.x.RecommendedOutcomeId == c.x.HumanOutcomeId),
                    SecondAgreed = common.Count(c => c.y.RecommendedOutcomeId == c.y.HumanOutcomeId),
                    Differences =
                    [
                        .. common
                            .Where(c => c.x.RecommendedOutcomeId != c.y.RecommendedOutcomeId &&
                                        visible.ContainsKey(c.x.CaseId))
                            .Select(c => new CaseAgentReplayDifferenceDto
                            {
                                CaseId = c.x.CaseId,
                                CaseKey = visible[c.x.CaseId].CaseKey,
                                CaseKeyValue = visible[c.x.CaseId].CaseKeyValue,
                                HumanOutcomeId = c.x.HumanOutcomeId,
                                FirstOutcomeId = c.x.RecommendedOutcomeId!.Value,
                                SecondOutcomeId = c.y.RecommendedOutcomeId!.Value,
                                FirstResultId = c.x.Id,
                                SecondResultId = c.y.Id
                            })
                    ]
                };
            }
            catch (ForbiddenException)
            {
                op.Outcome("forbidden");
                throw;
            }
            catch (NotFoundException)
            {
                op.Outcome("not_found");
                throw;
            }
            catch (OperationCanceledException)
            {
                op.Outcome("cancelled");
                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"CaseAgentReplay.Compare: unexpected failure user={userName}", ex);
                throw;
            }
        }

        [Description("Lists the result of every case in one replay: what the model recommended against what " +
                     "people decided, whether the two agreed, and any audit disposition recorded. Results of " +
                     "Case Workflows the caller cannot access are left out and counted as withheld.")]
        [ServiceOperation("CaseAgentReplayListResults", OperationKind.Read, Idempotent = true)]
        public async Task<CaseAgentReplayResultsDto> ResultsAsync(
            [Description("Guid of the replay.")] Guid guid,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("CaseAgentReplay", "Results", userName, tenantRegistryId, auditLog, log,
                serviceChangeBus);

            try
            {
                EnsurePermitted("CaseAgentReplay.Results");

                var repository = new CaseAgentReplayRepository(dbContext, tenantRegistryId);
                var replay = await RequireAsync(repository, guid, token).ConfigureAwait(false);
                var results = await new CaseAgentReplayResultRepository(dbContext)
                    .GetByReplayGuidOrderByCaseIdAsync(guid, token).ConfigureAwait(false);
                var visible = await VisibleAsync(guid, token).ConfigureAwait(false);

                return new CaseAgentReplayResultsDto
                {
                    Replay = CaseAgentReplayMapper.ToDto(replay, results, thresholds),
                    Results = [.. visible.Select(CaseAgentReplayMapper.ToResultDto)],
                    Withheld = results.Count - visible.Count
                };
            }
            catch (ForbiddenException)
            {
                op.Outcome("forbidden");
                throw;
            }
            catch (NotFoundException)
            {
                op.Outcome("not_found");
                throw;
            }
            catch (OperationCanceledException)
            {
                op.Outcome("cancelled");
                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"CaseAgentReplay.Results: unexpected failure guid={guid} user={userName}", ex);
                throw;
            }
        }

        [Description(
            "Lists the audit notes added to one result of a replay, with who wrote each. Returns an empty list when none was added; add one with CaseAgentReplayAddNote.")]
        [ServiceOperation("CaseAgentReplayListNotes", OperationKind.Read, Idempotent = true)]
        public async Task<List<CaseAgentReplayResultNoteDto>> NotesAsync(
            [Description("Numeric identifier of the replay result, from CaseAgentReplayListResults.")]
            long resultId,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("CaseAgentReplay", "Notes", userName, tenantRegistryId, auditLog, log,
                serviceChangeBus);

            try
            {
                EnsurePermitted("CaseAgentReplay.Notes");

                await RequireResultAsync(resultId, token).ConfigureAwait(false);

                return
                [
                    .. (await new CaseAgentReplayResultNoteRepository(dbContext).ListByResultIdAsync(resultId, token)
                        .ConfigureAwait(false)).Select(CaseAgentReplayMapper.ToNoteDto)
                ];
            }
            catch (ForbiddenException)
            {
                op.Outcome("forbidden");
                throw;
            }
            catch (NotFoundException)
            {
                op.Outcome("not_found");
                throw;
            }
            catch (OperationCanceledException)
            {
                op.Outcome("cancelled");
                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"CaseAgentReplay.Notes: unexpected failure resultId={resultId} user={userName}", ex);
                throw;
            }
        }

        [Description("Records the auditor's finding on one result of a replay: that the agent was right, that " +
                     "the analyst was right, or that it is unclear. Setting the finding already recorded " +
                     "changes nothing more.")]
        [ServiceOperation("CaseAgentReplaySetDisposition", OperationKind.Write, Idempotent = true)]
        public async Task<CaseAgentReplayResultDto> SetDispositionAsync(
            [Description(
                "The finding: the numeric result id and the disposition (1 The agent was right, 2 The analyst was right, 3 Unclear).")]
            CaseAgentReplayDispositionRequestDto? model,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("CaseAgentReplay", "SetDisposition", userName, tenantRegistryId,
                auditLog, log, serviceChangeBus);

            try
            {
                ArgumentNullException.ThrowIfNull(model);
                EnsurePermitted("CaseAgentReplay.SetDisposition");

                var results = await dispositionValidator.ValidateAsync(model, token).ConfigureAwait(false);

                if (!results.IsValid)
                {
                    if (log.IsWarnEnabled)
                    {
                        log.Warn($"CaseAgentReplay.SetDisposition: validation failed user={userName} " +
                                 $"props=[{string.Join(",", results.Errors.Select(e => e.PropertyName).Distinct())}]");
                    }

                    throw new DtoValidationException(results);
                }

                await RequireResultAsync(model.ResultId, token).ConfigureAwait(false);

                await new CaseAgentReplayResultRepository(dbContext).SetDispositionAsync(model.ResultId,
                    (short)model.DispositionId, userName, token).ConfigureAwait(false);

                op.Entity(model.ResultId);
                op.Updated();

                return CaseAgentReplayMapper.ToResultDto(await RequireResultAsync(model.ResultId, token)
                    .ConfigureAwait(false));
            }
            catch (ForbiddenException)
            {
                op.Outcome("forbidden");
                throw;
            }
            catch (DtoValidationException)
            {
                op.Outcome("invalid");
                throw;
            }
            catch (NotFoundException)
            {
                op.Outcome("not_found");
                throw;
            }
            catch (ConflictException)
            {
                op.Outcome("conflict");
                throw;
            }
            catch (OperationCanceledException)
            {
                op.Outcome("cancelled");
                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"CaseAgentReplay.SetDisposition: unexpected failure user={userName}", ex);
                throw;
            }
        }

        [Description("Adds an audit note to one result of a replay. Notes are added, never edited, and calling " +
                     "it twice adds two notes.")]
        [ServiceOperation("CaseAgentReplayAddNote", OperationKind.Write)]
        public async Task<CaseAgentReplayResultNoteDto> AddNoteAsync(
            [Description("The note: the numeric result id and the note text, 1 to 2000 characters.")]
            CaseAgentReplayNoteRequestDto? model,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("CaseAgentReplay", "AddNote", userName, tenantRegistryId, auditLog,
                log, serviceChangeBus);

            try
            {
                ArgumentNullException.ThrowIfNull(model);
                EnsurePermitted("CaseAgentReplay.AddNote");

                var results = await noteValidator.ValidateAsync(model, token).ConfigureAwait(false);

                if (!results.IsValid)
                {
                    if (log.IsWarnEnabled)
                    {
                        log.Warn($"CaseAgentReplay.AddNote: validation failed user={userName} " +
                                 $"props=[{string.Join(",", results.Errors.Select(e => e.PropertyName).Distinct())}]");
                    }

                    throw new DtoValidationException(results);
                }

                var note = model.Note!.Trim();

                await RequireResultAsync(model.ResultId, token).ConfigureAwait(false);

                var inserted = await new CaseAgentReplayResultNoteRepository(dbContext).InsertAsync(
                    new CaseAgentReplayResultNote
                    {
                        CaseAgentReplayResultId = model.ResultId,
                        Note = note,
                        CreatedUser = userName,
                        CreatedDate = DateTime.UtcNow
                    }, token).ConfigureAwait(false);

                op.Entity(inserted.Id);
                op.Created();

                return CaseAgentReplayMapper.ToNoteDto(inserted);
            }
            catch (ForbiddenException)
            {
                op.Outcome("forbidden");
                throw;
            }
            catch (DtoValidationException)
            {
                op.Outcome("invalid");
                throw;
            }
            catch (NotFoundException)
            {
                op.Outcome("not_found");
                throw;
            }
            catch (ConflictException)
            {
                op.Outcome("conflict");
                throw;
            }
            catch (OperationCanceledException)
            {
                op.Outcome("cancelled");
                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"CaseAgentReplay.AddNote: unexpected failure user={userName}", ex);
                throw;
            }
        }

        private async Task<List<GetCaseAgentReplayResultsQueryDto>> VisibleAsync(Guid guid, CancellationToken token)
        {
            var accessible = (await new GetAccessibleCaseWorkflowsQuery(dbContext, userName, tenantRegistryId)
                .ExecuteAsync(token).ConfigureAwait(false)).Select(w => w.Guid).ToArray();

            return accessible.Length == 0
                ? []
                : await new GetCaseAgentReplayResultsQuery(dbContext).ExecuteAsync(guid, tenantRegistryId, accessible,
                    token).ConfigureAwait(false);
        }

        private async Task<GetCaseAgentReplayResultsQueryDto> RequireResultAsync(long resultId,
            CancellationToken token)
        {
            var result = await new CaseAgentReplayResultRepository(dbContext).GetByIdAsync(resultId, token)
                .ConfigureAwait(false);

            if (result is null)
            {
                throw new NotFoundException(strings[CaseAgentReplayResources.ResultNotFound]);
            }

            await RequireAsync(new CaseAgentReplayRepository(dbContext, tenantRegistryId), result.ReplayGuid, token)
                .ConfigureAwait(false);

            return (await VisibleAsync(result.ReplayGuid, token).ConfigureAwait(false))
                   .FirstOrDefault(r => r.Id == resultId)
                   ?? throw new NotFoundException(strings[CaseAgentReplayResources.ResultNotFound]);
        }

        private async Task<Data.Poco.CaseAgentReplay> RequireAsync(CaseAgentReplayRepository repository, Guid guid,
            CancellationToken token)
        {
            var replay = await repository.GetByGuidAsync(guid, token).ConfigureAwait(false);

            if (replay is null || replay.TenantRegistryId != tenantRegistryId)
            {
                throw new NotFoundException(strings[CaseAgentReplayResources.ReplayNotFound]);
            }

            return replay;
        }

        private Task<bool> WorkflowInTenantAsync(Guid workflow, CancellationToken token)
        {
            return (from w in dbContext.CaseWorkflow
                from m in dbContext.EntityAnalysisModel.InnerJoin(m => m.Id == w.EntityAnalysisModelId)
                where w.Guid == workflow && (w.Deleted == 0 || w.Deleted == null)
                                         && m.TenantRegistryId == tenantRegistryId
                select w.Id).AnyAsync(token);
        }

        private void EnsurePermitted(string op)
        {
            if (permissionValidation.Validate(permissions))
            {
                return;
            }

            if (log.IsWarnEnabled)
            {
                log.Warn($"{op}: permission denied user={userName} specs=[{string.Join(",", permissions)}]");
            }

            throw new ForbiddenException(strings[CaseAgentReplayResources.PermissionDenied], permissions);
        }
    }
}