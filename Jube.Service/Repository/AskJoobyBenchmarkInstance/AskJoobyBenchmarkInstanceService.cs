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

using System.ComponentModel;
using System.Globalization;
using System.Text;
using Jube.Data.Context;
using Jube.Data.Query.GetAskJoobyBenchmarkComparisonQuery;
using Jube.Data.Query.GetAskJoobyBenchmarkComparisonQuery.Models;
using Jube.Service.Query.AskJoobyBenchmark.Probes;
using Jube.Data.Query.GetAskJoobyBenchmarkSummaryQuery;
using Jube.Data.Repository;
using Jube.Dto.Options;
using Jube.Dto.Repository.AskJoobyBenchmarkInstance;
using Jube.Resources;
using Jube.Service.Agent.Models;
using Jube.Service.Exceptions.Repository.AskJoobyBenchmarkInstance;
using Jube.Service.Observability;
using Jube.Service.Query.AskJoobyBenchmark;
using Jube.Service.Query.AskJoobyBenchmark.Models;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Security;
using Jube.Validations.Repository.AskJoobyBenchmarkInstance;
using log4net;
using Microsoft.Extensions.Localization;

namespace Jube.Service.Repository.AskJoobyBenchmarkInstance
{
    public sealed class AskJoobyBenchmarkInstanceService
    {
        public const int MaxCompare = 20;

        private const int DefaultLoadConcurrency = 16;
        private const int DefaultLoadPromptTokens = 20000;
        private const int MaxListTake = 500;
        private const int MaxAskResultTake = 2000;
        private static readonly int[] permissions = [];
        private readonly ILog auditLog;
        private readonly DbContext dbContext;
        private readonly AskJoobyBenchmarkInstanceRepository instances;
        private readonly BenchmarkLimits limits;
        private readonly ILog log;
        private readonly IStringLocalizer probeStrings;
        private readonly PermissionValidation permissionValidation;
        private readonly AskJoobyModelProfileRepository profiles;
        private readonly IServiceChangeBus serviceChangeBus;
        private readonly IStringLocalizer strings;
        private readonly int tenantRegistryId;
        private readonly string userName;
        private readonly AskJoobyBenchmarkInstanceRequestDtoValidator requestValidator;

        private AskJoobyBenchmarkInstanceService(DbContext dbContext, string userName, int tenantRegistryId,
            PermissionValidation permissionValidation, ILog log, ILog auditLog, IServiceChangeBus serviceChangeBus,
            IStringLocalizer strings, IStringLocalizer probeStrings, BenchmarkLimits limits)
        {
            this.dbContext = dbContext;
            this.log = log;
            this.auditLog = auditLog;
            this.serviceChangeBus = serviceChangeBus;
            this.strings = strings;
            this.probeStrings = probeStrings;
            this.userName = userName;
            this.tenantRegistryId = tenantRegistryId;
            this.permissionValidation = permissionValidation;
            this.limits = limits;
            instances = new AskJoobyBenchmarkInstanceRepository(dbContext);
            profiles = new AskJoobyModelProfileRepository(dbContext, userName);
            requestValidator = new AskJoobyBenchmarkInstanceRequestDtoValidator(strings, limits.MaxRepeats,
                AskJoobyBenchmarkInstanceMapper.AskExists);
        }

        public static IReadOnlyList<int> RequiredPermissions => permissions;

        public static bool RequiresLandlord => true;

        public static Task<AskJoobyBenchmarkInstanceService> CreateAsync(DbContext dbContext, string? userName,
            ILog log,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, CancellationToken token = default)
        {
            return CreateAsync(dbContext, userName, log, stringLocalizerFactory, serviceChangeBus,
                BenchmarkLimits.From(dynamicEnvironment, log), LogManager.GetLogger("Jube.Audit"), token);
        }

        internal static async Task<AskJoobyBenchmarkInstanceService> CreateAsync(DbContext dbContext, string? userName,
            ILog log, IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            BenchmarkLimits limits, ILog auditLog, CancellationToken token = default)
        {
            var strings = stringLocalizerFactory.Create(typeof(AskJoobyBenchmarkInstanceResources));

            if (string.IsNullOrWhiteSpace(userName))
            {
                throw new NotAuthenticatedException(strings[AskJoobyBenchmarkInstanceResources.NotAuthenticated]);
            }

            var resolvedTenantRegistryId = await UserInTenantRepository
                .GetTenantRegistryIdAsync(dbContext, userName, token).ConfigureAwait(false);

            if (resolvedTenantRegistryId is null)
            {
                throw new NotAuthenticatedException(strings[AskJoobyBenchmarkInstanceResources.NotAuthenticated]);
            }

            var permissionValidation = await PermissionValidation.CreateAsync(dbContext, userName, log, token)
                .ConfigureAwait(false);

            return new AskJoobyBenchmarkInstanceService(dbContext, userName, resolvedTenantRegistryId.Value,
                permissionValidation, log, auditLog, serviceChangeBus, strings,
                stringLocalizerFactory.Create(typeof(AskJoobyBenchmarkProbeResources)), limits);
        }

        [Description(
            "Queues a compatibility check, a benchmark or a load sweep of one model profile and returns the guid of the run " +
            "straight away. A compatibility check sends a set of probes to the endpoint to find whether the " +
            "model can run Ask Jooby. A benchmark runs the golden asks against the demonstration data and " +
            "needs a completed compatibility check of the profile first. A load sweep sends synthetic requests of " +
            "one size at rising concurrency and measures time to first token, time to reply and throughput. The prompts of the run are sent to " +
            "the endpoint of the profile and tokens are spent, so ConfirmExternalEgress must be true. Read it " +
            "with AskJoobyBenchmarkInstanceGet.")]
        [ServiceOperation("AskJoobyBenchmarkInstanceStart", OperationKind.Write)]
        public Task<Guid> StartAsync(
            [Description(
                "What to run: the profile guid, the kind (1 compatibility, 2 benchmark, 3 load sweep), for a benchmark the repeats, optionally the capability areas and ask ids, for a load sweep the most requests in flight and the prompt size, and ConfirmExternalEgress true.")]
            AskJoobyBenchmarkInstanceRequestDto model,
            CancellationToken token = default)
        {
            return RunAsync("Start", async op =>
            {
                var validation = await requestValidator.ValidateAsync(model, token).ConfigureAwait(false);

                if (!validation.IsValid)
                {
                    throw new DtoValidationException(validation);
                }

                var profile = await profiles.GetByGuidAsync(model.ProfileGuid, token).ConfigureAwait(false)
                              ?? throw new NotFoundException(
                                  strings[AskJoobyBenchmarkInstanceResources.ProfileNotFound]);

                if (profile.Active != 1)
                {
                    throw new ConflictException(strings[AskJoobyBenchmarkInstanceResources.ProfileInactive]);
                }

                if (await instances.CountPendingAsync(token).ConfigureAwait(false) >= limits.MaxPending)
                {
                    throw new ConflictException(strings[AskJoobyBenchmarkInstanceResources.QueueFull]);
                }

                var benchmark = model.KindId == (int)AskJoobyBenchmarkKind.Benchmark;

                var load = model.KindId == (int)AskJoobyBenchmarkKind.Load;

                if (benchmark)
                {
                    await EnsureCompatibleAsync(profile.Id, token).ConfigureAwait(false);
                }

                var inserted = await instances.InsertAsync(new Data.Poco.AskJoobyBenchmarkInstance
                {
                    AskJoobyModelProfileId = profile.Id,
                    KindId = (short)model.KindId,
                    Model = profile.Model,
                    EndpointHost = CandidateEndpoint.Host(profile.Endpoint),
                    ThinkingDialectId = profile.ThinkingDialectId,
                    EnableThinking = profile.EnableThinking,
                    ThinkingEffort = profile.ThinkingEffort,
                    PlanningCallThinking = profile.PlanningCallThinking,
                    Temperature = profile.Temperature,
                    MaxOutputTokens = profile.MaxOutputTokens,
                    Repeats = (short)(benchmark ? model.Repeats : 1),
                    AreaIds = benchmark ? string.Join(',', model.AreaIds ?? []) : string.Empty,
                    AskIds = benchmark ? string.Join(',', model.AskIds ?? []) : string.Empty,
                    MaxAsks = limits.MaxAsks,
                    MaxTokens = limits.MaxTokens,
                    LoadMaxConcurrency = (short)(load ? model.LoadMaxConcurrency ?? DefaultLoadConcurrency : 0),
                    LoadPromptTokens = load ? model.LoadPromptTokens ?? DefaultLoadPromptTokens : 0,
                    EgressConfirmedUser = userName,
                    EgressConfirmedDate = DateTime.UtcNow
                }, userName, token).ConfigureAwait(false);

                op.Entity(inserted.Id);
                op.Created();

                return inserted.Guid;
            });
        }

        [Description(
            "Lists the compatibility checks and benchmark runs, newest first, each with its status, progress, " +
            "tokens spent and the counts of probes or asks passed.")]
        [ServiceOperation("AskJoobyBenchmarkInstanceList", OperationKind.Read, Idempotent = true)]
        public Task<List<AskJoobyBenchmarkInstanceDto>> ListAsync(
            [Description("Only the runs of this model profile guid. Omit for every profile.")]
            Guid? profileGuid = null,
            [Description("The most runs to return, newest first; clamped to 500.")]
            int take = 100,
            CancellationToken token = default)
        {
            return RunAsync("List", async op =>
            {
                int? profileId = null;

                if (profileGuid is { } guid)
                {
                    profileId = (await profiles.GetByGuidAsync(guid, token).ConfigureAwait(false))?.Id
                                ?? throw new NotFoundException(
                                    strings[AskJoobyBenchmarkInstanceResources.ProfileNotFound]);
                }

                var rows = await instances.GetOrderByIdDescAsync(Math.Clamp(take, 1, MaxListTake), profileId, token)
                    .ConfigureAwait(false);

                op.Rows(rows.Count);

                var result = new List<AskJoobyBenchmarkInstanceDto>(rows.Count);

                foreach (var row in rows)
                {
                    result.Add(await ToDtoAsync(row, token).ConfigureAwait(false));
                }

                return result;
            });
        }

        [Description("Returns one run: its status, progress, stop cause, counts and tokens. With waitSeconds greater " +
                     "than zero it waits up to that long for the run to leave pending or running, so poll it with " +
                     "a wait of up to 30 seconds rather than in a tight loop.")]
        [ServiceOperation("AskJoobyBenchmarkInstanceGet", OperationKind.Read, Idempotent = true)]
        public Task<AskJoobyBenchmarkInstanceDto> GetAsync(
            [Description("The guid of the run.")] Guid guid,
            [Description("Seconds to wait for the run to finish, from 0 to 30.")]
            int waitSeconds = 0,
            CancellationToken token = default)
        {
            return RunAsync("Get", async _ =>
            {
                var until = DateTime.UtcNow.AddSeconds(Math.Clamp(waitSeconds, 0, 30));

                while (true)
                {
                    var instance = await instances.GetByGuidAsync(guid, token).ConfigureAwait(false) ??
                                   throw NotFound();

                    if (instance.StatusId > (short)AskJoobyBenchmarkStatus.Running || DateTime.UtcNow >= until)
                    {
                        return await ToDtoAsync(instance, token).ConfigureAwait(false);
                    }

                    await Task.Delay(TimeSpan.FromSeconds(1), token).ConfigureAwait(false);
                }
            });
        }

        [Description(
            "Lists the probes of a compatibility check: what each sent, whether it passed, warned or failed, " +
            "what was observed and what to change.")]
        [ServiceOperation("AskJoobyBenchmarkInstanceListProbeResults", OperationKind.Read, Idempotent = true)]
        public Task<List<AskJoobyBenchmarkInstanceProbeResultDto>> ListProbeResultsAsync(
            [Description("The guid of the compatibility run.")]
            Guid guid,
            CancellationToken token = default)
        {
            return RunAsync("ListProbeResults", async op =>
            {
                var instance = await instances.GetByGuidAsync(guid, token).ConfigureAwait(false) ?? throw NotFound();
                var rows = await new AskJoobyBenchmarkProbeResultRepository(dbContext)
                    .GetByInstanceAsync(instance.Id, token).ConfigureAwait(false);

                op.Rows(rows.Count);

                return rows.Select(s => AskJoobyBenchmarkInstanceMapper.ToDto(s, probeStrings)).ToList();
            });
        }

        [Description("Lists the asks of a benchmark run with whether each passed, the tools called against the tools " +
                     "expected, the tokens and time spent and why it failed. Asks that ended in a provider error are " +
                     "marked and are not data.")]
        [ServiceOperation("AskJoobyBenchmarkInstanceListAskResults", OperationKind.Read, Idempotent = true)]
        public Task<List<AskJoobyBenchmarkInstanceAskResultDto>> ListAskResultsAsync(
            [Description("The guid of the benchmark run.")]
            Guid guid,
            [Description("Only asks of this capability area, by number. Omit for every area.")]
            int? areaId = null,
            [Description("Only asks that passed (true) or failed (false). Omit for both.")]
            bool? passed = null,
            [Description("The most asks to return; clamped to 2000.")]
            int take = 500,
            CancellationToken token = default)
        {
            return RunAsync("ListAskResults", async op =>
            {
                var instance = await instances.GetByGuidAsync(guid, token).ConfigureAwait(false) ?? throw NotFound();
                var rows = await new AskJoobyBenchmarkAskResultRepository(dbContext)
                    .GetByInstanceAsync(instance.Id, (short?)areaId, passed, Math.Clamp(take, 1, MaxAskResultTake),
                        token)
                    .ConfigureAwait(false);

                op.Rows(rows.Count);

                return rows.Select(s => AskJoobyBenchmarkInstanceMapper.ToDto(s, strings)).ToList();
            });
        }

        [Description(
            "Summarises a benchmark run: pass rate overall and per capability area, tool recall, wasted calls, " +
            "unexpected write calls, tokens and time per ask, the asks lost to provider errors by kind, and " +
            "the cost where the profile has prices. For a compatibility run it returns which roles the model " +
            "can fill. For a load sweep it returns each level: the requests in flight, the errors, the time to " +
            "the first token and to the whole reply at the median and 95th percentile, and the output tokens " +
            "per second.")]
        [ServiceOperation("AskJoobyBenchmarkInstanceSummary", OperationKind.Read, Idempotent = true)]
        public Task<AskJoobyBenchmarkInstanceSummaryDto> SummaryAsync(
            [Description("The guid of the run.")] Guid guid,
            CancellationToken token = default)
        {
            return RunAsync("Summary", async _ =>
            {
                var instance = await instances.GetByGuidAsync(guid, token).ConfigureAwait(false) ?? throw NotFound();
                var summary = new AskJoobyBenchmarkInstanceSummaryDto { Areas = [], ErroredByKind = [], Load = [] };

                switch ((AskJoobyBenchmarkKind)instance.KindId)
                {
                    case AskJoobyBenchmarkKind.Compatibility:
                        var probes = await new AskJoobyBenchmarkProbeResultRepository(dbContext)
                            .GetByInstanceAsync(instance.Id, token).ConfigureAwait(false);
                        summary.Verdict = AskJoobyBenchmarkInstanceMapper.ToDto(RoleVerdicts.Of(Outcomes(probes)));

                        return summary;
                    case AskJoobyBenchmarkKind.Load:
                        var levels = await new AskJoobyBenchmarkLoadResultRepository(dbContext)
                            .GetByInstanceAsync(instance.Id, token).ConfigureAwait(false);
                        summary.Load = [.. levels.Select(AskJoobyBenchmarkInstanceMapper.ToDto)];

                        return summary;
                    case AskJoobyBenchmarkKind.Benchmark:
                    default:
                        break;
                }

                var query = await new GetAskJoobyBenchmarkSummaryQuery(dbContext, instance.Id).ExecuteAsync(token)
                    .ConfigureAwait(false);

                summary.Overall = query.Overall is null ? null : AskJoobyBenchmarkInstanceMapper.ToDto(query.Overall);
                summary.Areas = [.. query.Areas.Select(AskJoobyBenchmarkInstanceMapper.ToDto)];
                summary.ErroredByKind =
                    [.. query.ErroredByKind.Select(s => AskJoobyBenchmarkInstanceMapper.ToDto(s, strings))];

                var profile = await profiles.GetByIdAsync(instance.AskJoobyModelProfileId, token).ConfigureAwait(false);

                summary.Cost = Cost(profile?.InputPricePerMillion, profile?.OutputPricePerMillion, instance.InputTokens,
                    instance.OutputTokens);
                summary.Viability = await ViabilityOfAsync(instance, token).ConfigureAwait(false);

                return summary;
            });
        }

        [Description(
            "Compares benchmark runs of different model profiles side by side, with the compatibility result " +
            "of each, and recommends the smallest model that clears the bar for each role and memory tier. " +
            "A row is marked when its corpus or documentation build differs from the baseline run.")]
        [ServiceOperation("AskJoobyBenchmarkInstanceCompare", OperationKind.Read, Idempotent = true)]
        public Task<AskJoobyBenchmarkInstanceComparisonDto> CompareAsync(
            [Description("The guids of the benchmark runs to compare, at most 20.")]
            AskJoobyBenchmarkInstanceCompareRequestDto model,
            CancellationToken token = default)
        {
            return RunAsync("Compare", async op =>
            {
                var guids = model.Guids ?? [];

                switch (guids.Count)
                {
                    case 0:
                        throw new DtoValidationException(Failure("Guids",
                            AskJoobyBenchmarkInstanceResources.NothingToCompare));
                    case > MaxCompare:
                        throw new DtoValidationException(Failure("Guids",
                            AskJoobyBenchmarkInstanceResources.TooManyToCompare));
                }

                var ids = new List<long>();

                foreach (var guid in guids)
                {
                    ids.Add((await instances.GetByGuidAsync(guid, token).ConfigureAwait(false) ?? throw NotFound()).Id);
                }

                var query = await new GetAskJoobyBenchmarkComparisonQuery(dbContext, ids,
                        await CommonAskIdsAsync(ids, token).ConfigureAwait(false)).ExecuteAsync(token)
                    .ConfigureAwait(false);
                var probeRepository = new AskJoobyBenchmarkProbeResultRepository(dbContext);
                var baseline = query.Rows.FirstOrDefault(f => f.Baseline == 1);
                var rows = new List<AskJoobyBenchmarkInstanceComparisonRowDto>();
                var candidates = new List<BenchmarkCandidate>();
                var inputs = new List<BenchmarkViabilityInput>();

                foreach (var row in query.Rows)
                {
                    var probes = row.CompatibilityInstanceId is { } compatibilityId
                        ? await probeRepository.GetByInstanceAsync(compatibilityId, token).ConfigureAwait(false)
                        : [];
                    var verdict = probes.Count == 0 ? null : RoleVerdicts.Of(Outcomes(probes));
                    var cost = Cost(row.InputPricePerMillion, row.OutputPricePerMillion,
                        (long)(row.MeanInputTokensPerAsk * row.Asks), (long)(row.MeanOutputTokensPerAsk * row.Asks));

                    rows.Add(new AskJoobyBenchmarkInstanceComparisonRowDto
                    {
                        InstanceGuid = row.InstanceGuid,
                        ProfileName = row.ProfileName,
                        Model = row.Model,
                        MemoryTierId = row.MemoryTierId,
                        ParameterBillions = row.ParameterBillions,
                        Baseline = row.Baseline == 1,
                        CorpusHash = row.CorpusHash,
                        RagBuild = row.RagBuild,
                        DiffersFromBaseline = baseline is not null && row.Baseline != 1 &&
                                              (row.CorpusHash != baseline.CorpusHash ||
                                               row.RagBuild != baseline.RagBuild),
                        Asks = row.Asks,
                        Passed = row.Passed,
                        PassRate = row.PassRate,
                        ToolRecall = row.ToolRecall,
                        WastedCallsPerAsk = row.WastedCallsPerAsk,
                        UnexpectedWriteCalls = row.UnexpectedWriteCalls,
                        MeanTokensPerAsk = row.MeanTokensPerAsk,
                        DurationP50Ms = row.DurationP50Ms,
                        DurationP90Ms = row.DurationP90Ms,
                        FlakeRate = row.FlakeRate,
                        ErroredAsks = row.ErroredAsks,
                        CostPer100Asks = row.Asks > 0 && cost is { } total ? total / row.Asks * 100 : null,
                        ProbesPassed = row.ProbesPassed,
                        ProbesWarned = row.ProbesWarned,
                        ProbesFailed = row.ProbesFailed,
                        BlockingFailures = row.BlockingFailures,
                        Verdict = verdict is null ? null : AskJoobyBenchmarkInstanceMapper.ToDto(verdict),
                        Probes =
                        [
                            .. probes.Select(s => new AskJoobyBenchmarkInstanceProbeOutcomeDto
                                { ProbeId = s.ProbeId, OutcomeId = s.OutcomeId })
                        ],
                        Areas = []
                    });

                    inputs.Add(ViabilityInput(row, probes));

                    candidates.Add(new BenchmarkCandidate(row.ProfileName, row.MemoryTierId, row.ParameterBillions,
                        row.Baseline == 1, row.ToolRecall, row.CorpusHash, row.MeanTokensPerAsk, row.DurationP50Ms,
                        verdict));
                }

                var baselineIndex = query.Rows.FindIndex(f => f.Baseline == 1);
                var baselineInput = baselineIndex < 0 ? null : inputs[baselineIndex];

                for (var i = 0; i < rows.Count; i++)
                {
                    rows[i].Viability = AskJoobyBenchmarkInstanceMapper.ToDto(
                        BenchmarkViabilityScore.Score(inputs[i], baselineInput));
                }

                op.Rows(rows.Count);

                return new AskJoobyBenchmarkInstanceComparisonDto
                {
                    Rows = rows,
                    Recommendation =
                    [
                        .. BenchmarkRecommendation.Recommend(candidates, limits.MainPassRateBar)
                            .Select(AskJoobyBenchmarkInstanceMapper.ToDto)
                    ],
                    PassRateBar = limits.MainPassRateBar
                };
            });
        }

        [Description(
            "Stops a run. A pending run is cancelled at once; a running one stops within seconds, keeping the " +
            "partial result it has. Returns false when the run had already finished.")]
        [ServiceOperation("AskJoobyBenchmarkInstanceCancel", OperationKind.Write, Idempotent = true)]
        public Task<bool> CancelAsync(
            [Description("The guid of the run.")] Guid guid,
            CancellationToken token = default)
        {
            return RunAsync("Cancel", async op =>
            {
                var instance = await instances.GetByGuidAsync(guid, token).ConfigureAwait(false) ?? throw NotFound();

                var changed = await instances.UpdatePendingToCancelledAsync(guid, token).ConfigureAwait(false)
                              + await instances.UpdateRunningCancelRequestedAsync(guid, token).ConfigureAwait(false);

                op.Entity(instance.Id);
                op.Updated();

                return changed > 0;
            });
        }

        [Description("Removes one finished run from the list. A run that is pending or running cannot be removed.")]
        [ServiceOperation("AskJoobyBenchmarkInstanceDelete", OperationKind.Delete, Idempotent = true,
            Destructive = true)]
        public Task<bool> DeleteAsync(
            [Description("The guid of the run.")] Guid guid,
            CancellationToken token = default)
        {
            return RunAsync("Delete", async op =>
            {
                var instance = await instances.GetByGuidAsync(guid, token).ConfigureAwait(false) ?? throw NotFound();

                if (await instances.DeleteAsync(instance.Guid, userName, token).ConfigureAwait(false) == 0)
                {
                    throw new ConflictException(strings[AskJoobyBenchmarkInstanceResources.InstanceStillActive]);
                }

                op.Entity(instance.Id);
                op.Deleted();

                return true;
            });
        }

        public async Task<string> ExportCsvAsync(AskJoobyBenchmarkInstanceCompareRequestDto model,
            CancellationToken token = default)
        {
            var comparison = await CompareAsync(model, token).ConfigureAwait(false);
            var builder = new StringBuilder();

            builder.AppendLine("Profile,Model,MemoryTier,Asks,Passed,PassRate,ToolRecall,WastedCallsPerAsk," +
                               "UnexpectedWriteCalls,MeanTokensPerAsk,DurationP50Ms,DurationP90Ms,FlakeRate,ErroredAsks");

            foreach (var row in comparison.Rows)
            {
                builder.AppendLine(string.Join(',', Cell(row.ProfileName), Cell(row.Model), row.MemoryTierId,
                    row.Asks, row.Passed, Number(row.PassRate), Number(row.ToolRecall), Number(row.WastedCallsPerAsk),
                    row.UnexpectedWriteCalls, Number(row.MeanTokensPerAsk), Number(row.DurationP50Ms),
                    Number(row.DurationP90Ms), Number(row.FlakeRate), row.ErroredAsks));
            }

            return builder.ToString();
        }

        private static string Cell(string? value)
        {
            var text = value ?? string.Empty;

            if (text.Length > 0 && "=+-@\t\r".Contains(text[0]))
            {
                text = "'" + text;
            }

            return "\"" + text.Replace("\"", "\"\"") + "\"";
        }

        private static string Number(double? value)
        {
            return value is { } v ? v.ToString("0.####", CultureInfo.InvariantCulture) : string.Empty;
        }

        private async Task<AskJoobyBenchmarkInstanceViabilityDto> ViabilityOfAsync(
            Data.Poco.AskJoobyBenchmarkInstance instance,
            CancellationToken token)
        {
            var baselineProfile = (await profiles.GetAsync(token).ConfigureAwait(false))
                .FirstOrDefault(f => f.Baseline == 1);
            var baselineRun = baselineProfile is null
                ? null
                : await instances.GetLatestSucceededForProfileAsync(baselineProfile.Id,
                    AskJoobyBenchmarkKind.Benchmark, token).ConfigureAwait(false);
            var baselineId = baselineRun?.Id;

            var ids = baselineId is { } reference && reference != instance.Id
                ? new List<long> { instance.Id, reference }
                : [instance.Id];

            var query = await new GetAskJoobyBenchmarkComparisonQuery(dbContext, ids,
                    await CommonAskIdsAsync(ids, token).ConfigureAwait(false)).ExecuteAsync(token)
                .ConfigureAwait(false);
            var probeRepository = new AskJoobyBenchmarkProbeResultRepository(dbContext);
            var own = query.Rows.FirstOrDefault(f => f.InstanceId == instance.Id);

            if (own is null)
            {
                return AskJoobyBenchmarkInstanceMapper.ToDto(BenchmarkViabilityScore.Score(
                    new BenchmarkViabilityInput(0, 0, null, 0, 0, 0, null, null, 0, []), null));
            }

            var reference2 = baselineId == instance.Id
                ? own
                : query.Rows.FirstOrDefault(f => f.InstanceId == baselineId);

            var ownInput = ViabilityInput(own, await ProbesOfAsync(probeRepository, own, token).ConfigureAwait(false));
            var baselineInput = reference2 is null
                ? null
                : ViabilityInput(reference2,
                    await ProbesOfAsync(probeRepository, reference2, token).ConfigureAwait(false));

            return AskJoobyBenchmarkInstanceMapper.ToDto(BenchmarkViabilityScore.Score(ownInput, baselineInput));
        }

        private async Task<IReadOnlyCollection<string>?> CommonAskIdsAsync(List<long> ids,
            CancellationToken token)
        {
            if (ids.Count < 2)
            {
                return null;
            }

            var sets = await new AskJoobyBenchmarkAskResultRepository(dbContext).GetScoredAskIdsAsync(ids, token)
                .ConfigureAwait(false);

            if (sets.Count < ids.Count)
            {
                return null;
            }

            var common = sets.Values.Skip(1).Aggregate(new HashSet<string>(sets.Values.First(), StringComparer.Ordinal),
                (acc, next) =>
                {
                    acc.IntersectWith(next);

                    return acc;
                });

            return common.Count == 0 ? null : common.OrderBy(o => o, StringComparer.Ordinal).ToList();
        }

        private static async Task<IReadOnlyList<Data.Poco.AskJoobyBenchmarkProbeResult>> ProbesOfAsync(
            AskJoobyBenchmarkProbeResultRepository repository, GetAskJoobyBenchmarkComparisonRowDto row,
            CancellationToken token)
        {
            return row.CompatibilityInstanceId is { } id
                ? await repository.GetByInstanceAsync(id, token).ConfigureAwait(false)
                : [];
        }

        private static BenchmarkViabilityInput ViabilityInput(GetAskJoobyBenchmarkComparisonRowDto row,
            IReadOnlyList<Data.Poco.AskJoobyBenchmarkProbeResult> probes)
        {
            var blocking = CompatibilityProbeCatalogue.All.Where(w => w.Blocking).Select(s => (int)s.Id).ToHashSet();
            var failures = probes.Where(w => blocking.Contains(w.ProbeId) &&
                                             w.OutcomeId is (short)AskJoobyProbeOutcome.Failed
                                                 or (short)AskJoobyProbeOutcome.Errored)
                .Select(s => ((AskJoobyCompatibilityProbe)s.ProbeId).ToString()).ToList();

            return new BenchmarkViabilityInput(row.Asks, row.Passed, row.ToolRecall, row.WastedCallsPerAsk,
                row.UnexpectedWriteCalls, row.MeanTokensPerAsk, row.DurationP50Ms, row.FlakeRate, row.ErroredAsks,
                failures, row.AsksPlanned <= 0 || row.Asks + row.ErroredAsks >= row.AsksPlanned);
        }

        private static double? Cost(double? inputPrice, double? outputPrice, long inputTokens, long outputTokens)
        {
            return inputPrice is { } input && outputPrice is { } output
                ? (inputTokens * input + outputTokens * output) / 1_000_000d
                : null;
        }

        private static Dictionary<AskJoobyCompatibilityProbe, AskJoobyProbeOutcome> Outcomes(
            IEnumerable<Data.Poco.AskJoobyBenchmarkProbeResult> probes)
        {
            return probes.ToDictionary(k => (AskJoobyCompatibilityProbe)k.ProbeId,
                v => (AskJoobyProbeOutcome)v.OutcomeId);
        }

        private FluentValidation.Results.ValidationResult Failure(string property, string key)
        {
            return new FluentValidation.Results.ValidationResult(
                [new FluentValidation.Results.ValidationFailure(property, strings[key])]);
        }

        private NotFoundException NotFound()
        {
            return new NotFoundException(strings[AskJoobyBenchmarkInstanceResources.InstanceNotFound]);
        }

        private async Task EnsureCompatibleAsync(int profileId, CancellationToken token)
        {
            var latest = await instances.GetLatestSucceededForProfileAsync(profileId,
                AskJoobyBenchmarkKind.Compatibility,
                token).ConfigureAwait(false);

            if (latest is null)
            {
                throw new ConflictException(strings[AskJoobyBenchmarkInstanceResources.CompatibilityRequired]);
            }

            var probes = await new AskJoobyBenchmarkProbeResultRepository(dbContext)
                .GetByInstanceAsync(latest.Id, token)
                .ConfigureAwait(false);

            if (probes.Any(a => a.Blocking == 1 && a.OutcomeId >= (short)AskJoobyProbeOutcome.Failed
                                                && a.OutcomeId != (short)AskJoobyProbeOutcome.Skipped))
            {
                throw new ConflictException(strings[AskJoobyBenchmarkInstanceResources.CompatibilityBlocked]);
            }
        }

        private async Task<AskJoobyBenchmarkInstanceDto> ToDtoAsync(Data.Poco.AskJoobyBenchmarkInstance row,
            CancellationToken token)
        {
            var profile = await profiles.GetByIdAsync(row.AskJoobyModelProfileId, token).ConfigureAwait(false);

            return AskJoobyBenchmarkInstanceMapper.ToDto(row, profile?.Guid ?? Guid.Empty, profile?.Name, strings);
        }

        private async Task<T> RunAsync<T>(string operation, Func<OperationScope, Task<T>> body)
        {
            using var op = OperationScope.Start("AskJoobyBenchmarkInstance", operation, userName, tenantRegistryId,
                auditLog, log, serviceChangeBus);

            try
            {
                EnsurePermitted($"AskJoobyBenchmarkInstance.{operation}");

                return await body(op).ConfigureAwait(false);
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
            catch (DtoValidationException)
            {
                op.Outcome("invalid");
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
                log.Error($"AskJoobyBenchmarkInstance.{operation}: unexpected failure user={userName}", ex);
                throw;
            }
        }

        private void EnsurePermitted(string op)
        {
            if (permissionValidation.Landlord)
            {
                return;
            }

            if (log.IsWarnEnabled)
            {
                log.Warn($"{op}: permission denied (landlord only) user={userName}");
            }

            throw new ForbiddenException(strings[AskJoobyBenchmarkInstanceResources.PermissionDenied], permissions);
        }
    }
}