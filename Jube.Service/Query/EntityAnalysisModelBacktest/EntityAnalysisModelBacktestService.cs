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
using Jube.BackgroundJobs;
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Data.QueryBuilder;
using Jube.Data.QueryBuilder.Models;
using Jube.Data.Repository;
using Jube.Data.Repository.Models;
using Jube.Dto.Filter;
using Jube.Dto.Query.EntityAnalysisModelBacktest;
using Jube.Dto.Validation;
using Jube.Engine.EntityAnalysisModelInvoke.Simulation;
using Jube.Engine.EntityAnalysisModelInvoke.Simulation.Models;
using Jube.Resources;
using Jube.Service.Agent.Models;
using Jube.Service.Charts;
using Jube.Service.Charts.Models;
using Jube.Service.Exceptions.Query.EntityAnalysisModelBacktest;
using Jube.Service.Observability;
using Jube.Service.Query.JobAwait;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Security;
using log4net;
using Microsoft.Extensions.Localization;
using Newtonsoft.Json;

namespace Jube.Service.Query.EntityAnalysisModelBacktest
{
    public sealed class EntityAnalysisModelBacktestService
    {
        private const int MaximumTuneCandidates = 12;
        private static readonly int[] permissions = [61];
        private readonly ILog auditLog;
        private readonly IStringLocalizer chartStrings;
        private readonly DbContext dbContext;
        private readonly ILog log;
        private readonly PermissionValidation permissionValidation;
        private readonly string? reportConnectionString;
        private readonly IServiceChangeBus serviceChangeBus;
        private readonly IStringLocalizer strings;
        private readonly int tenantRegistryId;
        private readonly string userName;

        private EntityAnalysisModelBacktestService(DbContext dbContext, string userName, int tenantRegistryId,
            PermissionValidation permissionValidation, ILog log,
            ILog auditLog, IServiceChangeBus serviceChangeBus, IStringLocalizer strings, IStringLocalizer chartStrings,
            string? reportConnectionString)
        {
            this.dbContext = dbContext;
            this.chartStrings = chartStrings;
            this.reportConnectionString = reportConnectionString;
            this.userName = userName;
            this.tenantRegistryId = tenantRegistryId;
            this.permissionValidation = permissionValidation;
            this.log = log;
            this.auditLog = auditLog;
            this.serviceChangeBus = serviceChangeBus;
            this.strings = strings;
        }

        public static IReadOnlyList<int> RequiredPermissions => permissions;

        public static Task<EntityAnalysisModelBacktestService> CreateAsync(DbContext dbContext,
            string? userName, ILog log, IStringLocalizerFactory stringLocalizerFactory,
            IServiceChangeBus serviceChangeBus, CancellationToken token = default)
        {
            return CreateAsync(dbContext, userName, log, stringLocalizerFactory, serviceChangeBus,
                LogManager.GetLogger("Jube.Audit"), null, token);
        }

        public static Task<EntityAnalysisModelBacktestService> CreateAsync(DbContext dbContext,
            string? userName, ILog log, IStringLocalizerFactory stringLocalizerFactory,
            IServiceChangeBus serviceChangeBus, string? reportConnectionString, CancellationToken token = default)
        {
            return CreateAsync(dbContext, userName, log, stringLocalizerFactory, serviceChangeBus,
                LogManager.GetLogger("Jube.Audit"), reportConnectionString, token);
        }

        internal static async Task<EntityAnalysisModelBacktestService> CreateAsync(DbContext dbContext,
            string? userName, ILog log, IStringLocalizerFactory stringLocalizerFactory,
            IServiceChangeBus serviceChangeBus, ILog auditLog, string? reportConnectionString,
            CancellationToken token = default)
        {
            var strings = stringLocalizerFactory.Create(typeof(EntityAnalysisModelBacktestResources));

            if (string.IsNullOrWhiteSpace(userName))
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn("EntityAnalysisModelBacktest.Create: no authenticated user; refusing.");
                }

                throw new NotAuthenticatedException(strings[EntityAnalysisModelBacktestResources
                    .NotAuthenticated]);
            }

            var resolvedTenantRegistryId = await UserInTenantRepository
                .GetTenantRegistryIdAsync(dbContext, userName, token).ConfigureAwait(false);

            if (resolvedTenantRegistryId is null)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn(
                        $"EntityAnalysisModelBacktest.Create: user '{userName}' resolves to no tenant; refusing.");
                }

                throw new NotAuthenticatedException(strings[EntityAnalysisModelBacktestResources
                    .NotAuthenticated]);
            }

            var permissionValidation = await PermissionValidation.CreateAsync(dbContext, userName, log, token)
                .ConfigureAwait(false);

            return new EntityAnalysisModelBacktestService(dbContext, userName,
                resolvedTenantRegistryId.Value, permissionValidation, log, auditLog, serviceChangeBus, strings,
                stringLocalizerFactory.Create(typeof(BacktestChartResources)), reportConnectionString);
        }

        [Description("Lists the fields a backtest's filter and class may use: FilterFields for FilterJson (the " +
                     "fields of a reprocessing rule) and ClassFields for ClassJson (everything an activation rule " +
                     "can see, plus Tag.<Name> as True or False for each of the model's tags).")]
        [ServiceOperation("EntityAnalysisModelBacktestFields", OperationKind.Read, Idempotent = true)]
        public Task<EntityAnalysisModelBacktestFieldsDto> FieldsAsync(
            [Description("The model.")] int entityAnalysisModelId,
            CancellationToken token = default)
        {
            return RunAsync("Fields", async () =>
            {
                var model = await RequireModelAsync(entityAnalysisModelId, token).ConfigureAwait(false);

                return new EntityAnalysisModelBacktestFieldsDto
                {
                    FilterFields = ToFieldDtos(BuilderTarget.RuleText, await BacktestExecutor.FilterFieldsAsync(
                        dbContext, tenantRegistryId,
                        model.Id, token).ConfigureAwait(false)),
                    ClassFields = ToFieldDtos(BuilderTarget.InMemory, await BacktestExecutor.ClassFieldsAsync(dbContext,
                        tenantRegistryId,
                        model.Id, token).ConfigureAwait(false))
                };
            }, token);
        }

        [Description("Backtests a rule immediately, while the caller waits: reads a model's archived " +
                     "transactions newest first (up to Limit, at most BacktestOnlineMaxRows, optionally between " +
                     "From and To), keeps those the filter (FilterJson or FilterRuleText, run as a reprocessing " +
                     "rule) keeps, instances the rule exactly as the engine compiles and calls it on each with every " +
                     "value as it was when invoked, and with a class (ClassJson, which may use Tag.<Name>) counts " +
                     "the four raw confusion matrix cells with examples of each. No rates are worked out and " +
                     "nothing is stored. Submit larger backtests with EntityAnalysisModelBacktestSubmit. Invalid " +
                     "input is not an error: Valid is false and Errors says why.")]
        [ServiceOperation("EntityAnalysisModelBacktestRunRule", OperationKind.Read, Idempotent = true)]
        public Task<EntityAnalysisModelBacktestResultDto> RunRuleAsync(
            [Description("The filter, rule, class, range and limit.")]
            EntityAnalysisModelBacktestRequestDto? request,
            CancellationToken token = default)
        {
            return RunAsync("RunRule", () => RunRuleCoreAsync(request, token), token);
        }

        [Description("Tunes a rule from outcomes: runs the same backtest once for each candidate value, putting the " +
                     "candidate in place of Placeholder wherever it appears in RuleText, and returns each " +
                     "variant's confusion matrix with precision and recall so the thresholds can be compared. The class " +
                     "decides what is positive, so set ClassJson to a confirmed outcome tag. At most 12 candidates, " +
                     "each a plain number. Nothing is stored or changed: promote a chosen variant by saving it as " +
                     "a shadow activation rule and promoting it through approval.")]
        [ServiceOperation("EntityAnalysisModelBacktestTune", OperationKind.Read, Idempotent = true)]
        public Task<EntityAnalysisModelBacktestTuneResultDto> TuneAsync(
            [Description("The base backtest, the placeholder in its RuleText and the candidate values.")]
            EntityAnalysisModelBacktestTuneRequestDto? request,
            CancellationToken token = default)
        {
            return RunAsync("Tune", async () =>
            {
                ArgumentNullException.ThrowIfNull(request);
                ArgumentNullException.ThrowIfNull(request.Request);

                var errors = new List<ValidationErrorDto>();

                if (string.IsNullOrEmpty(request.Placeholder) || request.Request.RuleText?.Contains(
                        request.Placeholder, StringComparison.Ordinal) != true)
                {
                    errors.Add(Error("Placeholder", "PlaceholderNotInRule",
                        strings[EntityAnalysisModelBacktestResources.PlaceholderNotInRule]));
                }

                var candidates = request.Candidates ?? [];

                if (candidates.Count is 0 or > MaximumTuneCandidates || candidates.Any(c =>
                        !decimal.TryParse(c, System.Globalization.NumberStyles.Float,
                            System.Globalization.CultureInfo.InvariantCulture, out _)))
                {
                    errors.Add(Error("Candidates", "CandidatesInvalid",
                        strings[EntityAnalysisModelBacktestResources.CandidatesInvalid, MaximumTuneCandidates]));
                }

                if (errors.Count > 0)
                {
                    return new EntityAnalysisModelBacktestTuneResultDto { Errors = errors };
                }

                var variants = new List<EntityAnalysisModelBacktestTuneVariantDto>();

                if (!TuneGate.TryEnter(tenantRegistryId))
                {
                    return new EntityAnalysisModelBacktestTuneResultDto
                    {
                        Errors =
                        [
                            Error("Request", "TuneBusy", "Two sweeps are already running; try again when one finishes.")
                        ]
                    };
                }

                try
                {
                    foreach (var candidate in candidates.OfType<string>().Distinct(StringComparer.Ordinal))
                    {
                        token.ThrowIfCancellationRequested();

                        var variantRequest = ToRequest(ToSpecification(request.Request,
                            request.Request.EntityAnalysisModelId,
                            request.Request.Limit), request.Request.RuleId);
                        variantRequest.RuleText = request.Request.RuleText!.Replace(request.Placeholder,
                            candidate, StringComparison.Ordinal);
                        variantRequest.SampleSize = 0;

                        var result = await RunRuleCoreAsync(variantRequest, token).ConfigureAwait(false);

                        if (!result.Valid)
                        {
                            return new EntityAnalysisModelBacktestTuneResultDto { Errors = result.Errors };
                        }

                        var firedPositives = result.TruePositives;
                        var firedAll = result.TruePositives + result.FalsePositives;
                        var positives = result.TruePositives + result.FalseNegatives;

                        variants.Add(new EntityAnalysisModelBacktestTuneVariantDto
                        {
                            Value = candidate,
                            Evaluated = result.Evaluated,
                            Fired = result.Fired,
                            RuntimeErrors = result.RuntimeErrors,
                            TruePositives = result.TruePositives,
                            FalsePositives = result.FalsePositives,
                            FalseNegatives = result.FalseNegatives,
                            TrueNegatives = result.TrueNegatives,
                            Precision = firedAll == 0 ? null : (double)firedPositives / firedAll,
                            Recall = positives == 0 ? null : (double)firedPositives / positives
                        });
                    }
                }
                finally
                {
                    TuneGate.Leave(tenantRegistryId);
                }

                return new EntityAnalysisModelBacktestTuneResultDto { Valid = true, Variants = variants };
            }, token);
        }

        [Description("Submits a backtest to run in the background on the engine's backtest threads and returns at " +
                     "once with the instance, which starts Pending; read it once with " +
                     "EntityAnalysisModelBacktestResult, which waits for it to finish and returns the counts, so " +
                     "there is no need to poll EntityAnalysisModelBacktestStatus. Takes the same " +
                     "request as EntityAnalysisModelBacktestRunRule, with Limit up to BacktestMaxRows (millions " +
                     "are practical). The request is checked and compiled first; an invalid one is refused with " +
                     "Errors and nothing is submitted.")]
        [ServiceOperation("EntityAnalysisModelBacktestSubmit", OperationKind.Write, Idempotent = false)]
        public Task<EntityAnalysisModelBacktestSubmitResultDto> SubmitAsync(
            [Description("The filter, rule, class, range and limit.")]
            EntityAnalysisModelBacktestRequestDto? request,
            CancellationToken token = default)
        {
            return RunAsync("Submit", async () =>
            {
                ArgumentNullException.ThrowIfNull(request);
                var model = await RequireModelAsync(request.EntityAnalysisModelId, token).ConfigureAwait(false);

                var refusal = await PendingLimitRefusalAsync(model.Id, token).ConfigureAwait(false);

                if (refusal != null)
                {
                    return new EntityAnalysisModelBacktestSubmitResultDto { Errors = [refusal] };
                }

                var specification = ToSpecification(request, model.Id,
                    Math.Min(request.Limit, Setting("BacktestMaxRows", 1_000_000)));

                var (plan, errors) = await BacktestExecutor.PrepareAsync(dbContext, tenantRegistryId, specification,
                    token).ConfigureAwait(false);

                if (plan == null)
                {
                    return new EntityAnalysisModelBacktestSubmitResultDto
                    {
                        Errors = [.. errors.Select(e => ToDto(e, request.RuleType))]
                    };
                }

                var instance = await new EntityAnalysisModelBacktestInstanceRepository(dbContext, tenantRegistryId)
                    .InsertAsync(
                        new EntityAnalysisModelBacktestInstance
                        {
                            EntityAnalysisModelId = model.Id,
                            RuleType = specification.RuleType,
                            RuleId = request.RuleId,
                            Request = JsonConvert.SerializeObject(specification),
                            Status = (short)BacktestInstanceStatus.Pending,
                            CreatedUser = userName
                        }, token).ConfigureAwait(false);

                JobWakeSignal.Signal(JobWakeNames.Backtest);

                return new EntityAnalysisModelBacktestSubmitResultDto
                    { Valid = true, Instance = ToDto(instance, request.RuleId) };
            }, token);
        }

        [Description("Returns a submitted backtest's status and progress, and when it has finished its headline " +
                     "counts.")]
        [ServiceOperation("EntityAnalysisModelBacktestStatus", OperationKind.Read, Idempotent = true)]
        public Task<EntityAnalysisModelBacktestInstanceDto> StatusAsync(
            [Description("The instance's id.")] int id,
            CancellationToken token = default)
        {
            return RunAsync("Status", async () => ToDto(await RequireInstanceAsync(id, token).ConfigureAwait(false)),
                token);
        }

        [Description("Lists a model's submitted backtests, newest first, optionally only those of one kind of " +
                     "rule or one saved rule.")]
        [ServiceOperation("EntityAnalysisModelBacktestList", OperationKind.Read, Idempotent = true)]
        public Task<List<EntityAnalysisModelBacktestInstanceDto>> ListAsync(
            [Description("The model.")] int entityAnalysisModelId,
            [Description("Only backtests of this kind of rule: GatewayRule, ActivationRule or ReprocessingRule.")]
            string? ruleType = null,
            [Description("Only backtests started from this saved rule.")]
            int? ruleId = null,
            [Description("The most instances to return; at most 100.")]
            int take = 20,
            CancellationToken token = default)
        {
            return RunAsync("List", async () =>
            {
                var model = await RequireModelAsync(entityAnalysisModelId, token).ConfigureAwait(false);

                return (await new EntityAnalysisModelBacktestInstanceRepository(dbContext, tenantRegistryId)
                        .GetByRuleAsync(model.Id, ruleType, ruleId, Math.Clamp(take, 1, 100), token)
                        .ConfigureAwait(false))
                    .Select(r => ToDto(r)).ToList();
            }, token);
        }

        [Description("Returns a finished backtest's full result: every count and the examples of each outcome. " +
                     "It waits for the backtest to finish before answering, up to waitSeconds, so call it straight " +
                     "after submitting and there is no need to read the status again and again. A backtest still " +
                     "unfinished after the wait, or finished without a result, comes back with Valid false and " +
                     "says why; one that is still Pending or Running is not a failure.")]
        [ServiceOperation("EntityAnalysisModelBacktestResult", OperationKind.Read, Idempotent = true)]
        public Task<EntityAnalysisModelBacktestResultDto> ResultAsync(
            [Description("The instance's id.")] int id,
            [Description("How many seconds to wait for the backtest to finish before answering; 0 answers at once. " +
                         "Defaults to 120 and is at most 150.")]
            int waitSeconds = JobAwaiter.DefaultWaitSeconds,
            CancellationToken token = default)
        {
            return RunAsync("Result", async () =>
            {
                var instance = await JobAwaiter.WaitAsync(read => RequireInstanceAsync(id, read),
                        waited => (BacktestInstanceStatus)waited.Status is BacktestInstanceStatus.Succeeded
                            or BacktestInstanceStatus.Failed or BacktestInstanceStatus.Cancelled, waitSeconds, token)
                    .ConfigureAwait(false);

                if (instance.Result == null)
                {
                    return new EntityAnalysisModelBacktestResultDto
                    {
                        Errors =
                        [
                            Error("Status", "ResultUnavailable",
                                strings[EntityAnalysisModelBacktestResources.ResultUnavailable,
                                    (BacktestInstanceStatus)instance.Status] +
                                (instance.Error == null ? string.Empty : $": {instance.Error}"))
                        ]
                    };
                }

                return ToDto(JsonConvert.DeserializeObject<BacktestResult>(instance.Result)!);
            }, token);
        }

        public Task<string> ChartAsync(int id, BacktestChart chart, bool dark, CancellationToken token = default)
        {
            return RunAsync("Chart", async () =>
            {
                var instance = await RequireInstanceAsync(id, token).ConfigureAwait(false);

                if (instance.Result == null)
                {
                    throw new NotFoundException(strings[EntityAnalysisModelBacktestResources.ResultUnavailable,
                        (BacktestInstanceStatus)instance.Status]);
                }

                var figures = ToFigures(JsonConvert.DeserializeObject<BacktestResult>(instance.Result)!, dark);

                if ((chart == BacktestChart.Confusion && !figures.ClassDefined) ||
                    (chart == BacktestChart.Tags && figures.Tags.Count == 0))
                {
                    throw new NotFoundException(strings[EntityAnalysisModelBacktestResources.ChartUnavailable]);
                }

                return chart switch
                {
                    BacktestChart.Funnel => BacktestChartRenderer.Funnel(figures, chartStrings),
                    BacktestChart.Confusion => BacktestChartRenderer.Confusion(figures, chartStrings),
                    BacktestChart.Rates => BacktestChartRenderer.Rates(figures, chartStrings),
                    BacktestChart.Tags => BacktestChartRenderer.Tags(figures, chartStrings),
                    _ => throw new NotFoundException(strings[EntityAnalysisModelBacktestResources.ChartUnavailable])
                };
            }, token);
        }

        [Description("Stops a submitted backtest: a Pending one is cancelled at once, a Running one is asked to " +
                     "stop and is Cancelled when its backtest thread next reads a page.")]
        [ServiceOperation("EntityAnalysisModelBacktestStop", OperationKind.Write, Idempotent = true)]
        public Task<EntityAnalysisModelBacktestInstanceDto> StopAsync(
            [Description("The instance's id.")] int id,
            CancellationToken token = default)
        {
            return RunAsync("Stop", async () =>
            {
                await RequireInstanceAsync(id, token).ConfigureAwait(false);

                await new EntityAnalysisModelBacktestInstanceRepository(dbContext, tenantRegistryId)
                    .StopAsync(id, token)
                    .ConfigureAwait(false);

                return ToDto(await RequireInstanceAsync(id, token).ConfigureAwait(false));
            }, token);
        }

        [Description("Explains one archived transaction for a backtest request: whether the filter kept it, " +
                     "whether the rule fired and whether it is positive, with the values the rule and filter " +
                     "read. Use it on an example from a result to see why it was counted as it was.")]
        [ServiceOperation("EntityAnalysisModelBacktestExplain", OperationKind.Read, Idempotent = true)]
        public Task<EntityAnalysisModelBacktestExplanationDto> ExplainAsync(
            [Description("The backtest request, as run.")]
            EntityAnalysisModelBacktestRequestDto? request,
            [Description("The archived transaction's entry Guid.")]
            Guid entityAnalysisModelInstanceEntryGuid,
            CancellationToken token = default)
        {
            return RunAsync("Explain", async () =>
            {
                ArgumentNullException.ThrowIfNull(request);
                var model = await RequireModelAsync(request.EntityAnalysisModelId, token).ConfigureAwait(false);
                await using var archive = ReportDbContext();

                var (explanation, errors) = await BacktestExecutor.ExplainAsync(dbContext, tenantRegistryId,
                        ToSpecification(request, model.Id, 1), entityAnalysisModelInstanceEntryGuid, archive, token)
                    .ConfigureAwait(false);

                if (explanation == null)
                {
                    return new EntityAnalysisModelBacktestExplanationDto
                    {
                        Errors = [.. errors.Select(e => ToDto(e, request.RuleType))]
                    };
                }

                return new EntityAnalysisModelBacktestExplanationDto
                {
                    Valid = true,
                    EntityAnalysisModelInstanceEntryGuid = explanation.EntityAnalysisModelInstanceEntryGuid,
                    EntryKeyValue = explanation.EntryKeyValue,
                    ReferenceDate = explanation.ReferenceDate,
                    Tags = [.. explanation.Tags],
                    PassedFilter = explanation.PassedFilter,
                    FilterError = explanation.FilterError,
                    Fired = explanation.Fired,
                    RuleError = explanation.RuleError,
                    Positive = explanation.Positive,
                    Values =
                    [
                        .. explanation.Values.Select(v => new EntityAnalysisModelBacktestValueDto
                            { Name = v.Name, Value = v.Value })
                    ]
                };
            }, token);
        }

        private async Task<EntityAnalysisModelBacktestResultDto> RunRuleCoreAsync(
            EntityAnalysisModelBacktestRequestDto? request, CancellationToken token)
        {
            ArgumentNullException.ThrowIfNull(request);
            var model = await RequireModelAsync(request.EntityAnalysisModelId, token).ConfigureAwait(false);
            var onlineMax = Setting("BacktestOnlineMaxRows", 10_000);

            if (request.Limit > onlineMax)
            {
                return new EntityAnalysisModelBacktestResultDto
                {
                    Errors =
                    [
                        Error("Limit", "LimitTooLarge",
                            strings[EntityAnalysisModelBacktestResources.LimitTooLarge, onlineMax])
                    ]
                };
            }

            await using var archive = ReportDbContext();

            using var timeLimit = CancellationTokenSource.CreateLinkedTokenSource(token);
            var onlineSeconds = Setting("BacktestOnlineMaxSeconds", 60);
            timeLimit.CancelAfter(TimeSpan.FromSeconds(onlineSeconds));

            BacktestExecution execution;

            try
            {
                execution = await BacktestExecutor.ExecuteAsync(dbContext, tenantRegistryId,
                    ToSpecification(request, model.Id, request.Limit), (int)Setting("BacktestPageSize", 5000),
                    null, archive, timeLimit.Token).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (!token.IsCancellationRequested)
            {
                return new EntityAnalysisModelBacktestResultDto
                {
                    Errors =
                    [
                        Error("Limit", "OnlineTimeLimit",
                            strings[EntityAnalysisModelBacktestResources.OnlineTimeLimit, onlineSeconds])
                    ]
                };
            }

            return execution.Valid
                ? ToDto(execution.Result)
                : new EntityAnalysisModelBacktestResultDto
                {
                    Errors = [.. execution.Errors.Select(e => ToDto(e, request.RuleType))]
                };
        }

        private async Task<ValidationErrorDto?> PendingLimitRefusalAsync(int modelId, CancellationToken token)
        {
            var repository = new EntityAnalysisModelBacktestInstanceRepository(dbContext, tenantRegistryId);
            var perModel = Setting("BacktestMaxPendingPerModel", 5);
            var perTenant = Setting("BacktestMaxPendingPerTenant", 20);

            if (await repository.CountUncompletedAsync(modelId, token).ConfigureAwait(false) >= perModel)
            {
                return Error("Instance", "PendingLimitModel",
                    strings[EntityAnalysisModelBacktestResources.PendingLimitModel, perModel]);
            }

            if (await repository.CountUncompletedAsync(null, token).ConfigureAwait(false) >= perTenant)
            {
                return Error("Instance", "PendingLimitTenant",
                    strings[EntityAnalysisModelBacktestResources.PendingLimitTenant, perTenant]);
            }

            return null;
        }

        private async Task<EntityAnalysisModelBacktestInstance> RequireInstanceAsync(int id,
            CancellationToken token)
        {
            return await new EntityAnalysisModelBacktestInstanceRepository(dbContext, tenantRegistryId)
                       .GetByIdAsync(id, token).ConfigureAwait(false)
                   ?? throw new NotFoundException(strings[EntityAnalysisModelBacktestResources.InstanceNotFound]);
        }

        private static BacktestSpecification ToSpecification(EntityAnalysisModelBacktestRequestDto request, int modelId,
            long limit)
        {
            return new BacktestSpecification(modelId, request.RuleType, request.RuleText, request.FilterJson,
                request.FilterRuleText, request.ClassJson, request.From, request.To, Math.Max(1, limit),
                request.SampleSize);
        }

        private static EntityAnalysisModelBacktestRequestDto ToRequest(BacktestSpecification specification, int? ruleId)
        {
            return new EntityAnalysisModelBacktestRequestDto
            {
                EntityAnalysisModelId = specification.EntityAnalysisModelId, RuleType = specification.RuleType,
                RuleId = ruleId, RuleText = specification.RuleText, FilterJson = specification.FilterJson,
                FilterRuleText = specification.FilterRuleText, ClassJson = specification.ClassJson,
                From = specification.From, To = specification.To, Limit = specification.Limit,
                SampleSize = specification.SampleSize
            };
        }

        private static EntityAnalysisModelBacktestInstanceDto ToDto(EntityAnalysisModelBacktestInstance instance,
            int? ruleId = null)
        {
            var specification = JsonConvert.DeserializeObject<BacktestSpecification>(instance.Request)!;

            var result = instance.Result == null
                ? null
                : JsonConvert.DeserializeObject<BacktestResult>(instance.Result);

            return new EntityAnalysisModelBacktestInstanceDto
            {
                Id = instance.Id, Guid = instance.Guid, EntityAnalysisModelId = instance.EntityAnalysisModelId,
                RuleType = instance.RuleType, RuleId = instance.RuleId ?? ruleId,
                Status = ((BacktestInstanceStatus)instance.Status).ToString(), Progress = instance.Progress,
                Scanned = instance.Scanned,
                Evaluated = instance.Evaluated, CreatedDate = instance.CreatedDate, CreatedUser = instance.CreatedUser,
                StartedDate = instance.StartedDate, CompletedDate = instance.CompletedDate, Error = instance.Error,
                Request = ToRequest(specification, instance.RuleId ?? ruleId),
                Fired = result?.Fired,
                Positives = result is { ClassDefined: true } ? result.Positives : null,
                TruePositives = result is { ClassDefined: true } ? result.TruePositives : null,
                FalsePositives = result is { ClassDefined: true } ? result.FalsePositives : null,
                FalseNegatives = result is { ClassDefined: true } ? result.FalseNegatives : null,
                TrueNegatives = result is { ClassDefined: true } ? result.TrueNegatives : null
            };
        }

        private static List<FilterFieldDto> ToFieldDtos(BuilderTarget target, IEnumerable<BacktestField> fields)
        {
            return
            [
                .. fields.Select(f => new FilterFieldDto
                {
                    Name = f.Name, DataType = f.Type.ToString(),
                    Operators =
                    [
                        .. (target == BuilderTarget.RuleText
                            ? BuilderProfile.RuleTextOperators
                            : BuilderProfile.Operators)[f.Type]
                    ]
                })
            ];
        }

        private static EntityAnalysisModelBacktestResultDto ToDto(BacktestResult backtest)
        {
            return new EntityAnalysisModelBacktestResultDto
            {
                Valid = true,
                Scanned = backtest.Scanned,
                FilteredOut = backtest.FilteredOut,
                FilterErrors = backtest.FilterErrors,
                Evaluated = backtest.Evaluated,
                LimitReached = backtest.LimitReached,
                EarliestReferenceDate = backtest.EarliestReferenceDate,
                LatestReferenceDate = backtest.LatestReferenceDate,
                Fired = backtest.Fired,
                NotFired = backtest.NotFired,
                RuntimeErrors = backtest.RuntimeErrors,
                Aborted = backtest.Aborted,
                AbortReason = backtest.AbortReason,
                ClassDefined = backtest.ClassDefined,
                Positives = backtest.Positives,
                TruePositives = backtest.TruePositives,
                FalsePositives = backtest.FalsePositives,
                FalseNegatives = backtest.FalseNegatives,
                TrueNegatives = backtest.TrueNegatives,
                DurationMicroseconds = backtest.DurationMicroseconds,
                TagsInSample =
                [
                    .. backtest.TagsInSample.OrderByDescending(t => t.Value)
                        .ThenBy(t => t.Key, StringComparer.Ordinal)
                        .Select(t => new EntityAnalysisModelBacktestTagCountDto { Name = t.Key, Count = t.Value })
                ],
                TruePositiveSamples = [.. backtest.TruePositiveSamples.Select(ToDto)],
                FalsePositiveSamples = [.. backtest.FalsePositiveSamples.Select(ToDto)],
                FalseNegativeSamples = [.. backtest.FalseNegativeSamples.Select(ToDto)],
                ErrorSamples = [.. backtest.ErrorSamples.Select(ToDto)]
            };
        }

        private static BacktestChartFigures ToFigures(BacktestResult backtest, bool dark)
        {
            return new BacktestChartFigures(dark, backtest.Scanned, backtest.Evaluated, backtest.Fired,
                backtest.Positives, backtest.TruePositives, backtest.FalsePositives, backtest.FalseNegatives,
                backtest.TrueNegatives, backtest.ClassDefined,
                [
                    .. backtest.TagsInSample.OrderByDescending(t => t.Value)
                        .ThenBy(t => t.Key, StringComparer.Ordinal)
                        .Select(t => new BacktestChartTag(t.Key, t.Value))
                ]);
        }

        private static EntityAnalysisModelBacktestSampleDto ToDto(BacktestSample sample)
        {
            return new EntityAnalysisModelBacktestSampleDto
            {
                EntityAnalysisModelInstanceEntryGuid = sample.EntityAnalysisModelInstanceEntryGuid,
                EntryKeyValue = sample.EntryKeyValue,
                ReferenceDate = sample.ReferenceDate,
                Fired = sample.Fired,
                Positive = sample.Positive,
                Error = sample.Error
            };
        }

        private ValidationErrorDto ToDto(BacktestError error, string? ruleType)
        {
            var message = error.Code switch
            {
                "RuleTypeInvalid" => strings[EntityAnalysisModelBacktestResources.RuleTypeInvalid,
                    ruleType ?? string.Empty],
                "RangeInvalid" => strings[EntityAnalysisModelBacktestResources.RangeInvalid],
                "RuleTextRequired" => strings[EntityAnalysisModelBacktestResources.RuleTextRequired],
                "ArchiveNotFound" => strings[EntityAnalysisModelBacktestResources.ArchiveNotFound],
                _ => error.Message
            };

            return new ValidationErrorDto
            {
                PropertyName = error.Property, ErrorCode = error.Code, Message = message, Line = error.Line,
                Start = error.Start, Length = error.Length
            };
        }

        private DbContext? ReportDbContext()
        {
            return string.IsNullOrWhiteSpace(reportConnectionString)
                ? null
                : DataConnectionDbContext.GetResilientDbContextDataConnection(reportConnectionString, log);
        }

        private static long Setting(string key, long fallback)
        {
            return long.TryParse(Environment.GetEnvironmentVariable(key), out var value) && value > 0
                ? value
                : fallback;
        }

        private async Task<T> RunAsync<T>(string operation, Func<Task<T>> body, CancellationToken token)
        {
            using var op = OperationScope.Start("EntityAnalysisModelBacktest", operation, userName, tenantRegistryId,
                auditLog, log,
                serviceChangeBus);

            if (log.IsDebugEnabled)
            {
                log.Debug($"EntityAnalysisModelBacktest.{operation}: entry user={userName}");
            }

            try
            {
                token.ThrowIfCancellationRequested();
                EnsurePermitted($"EntityAnalysisModelBacktest.{operation}");

                return await body().ConfigureAwait(false);
            }
            catch (ForbiddenException)
            {
                op.Outcome("forbidden");
                throw;
            }
            catch (NotFoundException)
            {
                op.Outcome("notfound");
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
                log.Error($"EntityAnalysisModelBacktest.{operation}: unexpected failure user={userName}", ex);
                throw;
            }
        }

        private async Task<Data.Poco.EntityAnalysisModel> RequireModelAsync(int entityAnalysisModelId,
            CancellationToken token)
        {
            var model = await new EntityAnalysisModelRepository(dbContext, tenantRegistryId)
                .GetByIdAsync(entityAnalysisModelId, token).ConfigureAwait(false);

            if (model == null || model.TenantRegistryId != tenantRegistryId)
            {
                throw new NotFoundException(strings[EntityAnalysisModelBacktestResources.ModelNotFound]);
            }

            return model;
        }

        private static ValidationErrorDto Error(string propertyName, string errorCode, string message)
        {
            return new ValidationErrorDto { PropertyName = propertyName, ErrorCode = errorCode, Message = message };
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

            throw new ForbiddenException(strings[EntityAnalysisModelBacktestResources.PermissionDenied], permissions);
        }
    }
}