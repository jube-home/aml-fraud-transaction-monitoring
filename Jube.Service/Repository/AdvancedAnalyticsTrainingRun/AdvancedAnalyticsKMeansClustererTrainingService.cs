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
using FluentValidation.Results;
using Jube.Analytics;
using Jube.BackgroundJobs;
using Jube.Data.Context;
using Jube.Data.Naming;
using Jube.Data.Repository;
using Jube.Data.Repository.Models;
using Jube.Engine.AdvancedAnalytics.Clustering;
using Jube.Engine.AdvancedAnalytics.Evidence;
using Jube.Engine.AdvancedAnalytics.Regression;
using Jube.Engine.AdvancedAnalytics.Training.Exceptions;
using Jube.Resources;
using Jube.Service.Exceptions.AdvancedAnalytics;
using Jube.Service.Observability;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Repository.AskJoobyAnalyticsModel.Models;
using Jube.Service.Repository.AdvancedAnalyticsOperation;
using Jube.Service.Repository.AdvancedAnalyticsTrainingRun.Models;
using log4net;
using Microsoft.Extensions.Localization;

namespace Jube.Service.Repository.AdvancedAnalyticsTrainingRun
{
    public sealed class AdvancedAnalyticsKMeansClustererTrainingService
    {
        private readonly AdvancedAnalyticsOperationRunner runner;
        private readonly AdvancedAnalyticsTrainingRunRepository runs;
        private readonly AdvancedAnalyticsKMeansClustererTrainingValidator validator;
        private readonly AskJoobyAnalyticsTrainedModelVersionRepository versions;

        private AdvancedAnalyticsKMeansClustererTrainingService(AdvancedAnalyticsOperationRunner runner)
        {
            this.runner = runner;
            var tenant = runner.TenantRegistryId;
            var user = runner.UserName;
            var instances = new AskJoobyAnalyticsInstanceRepository(runner.DbContext, tenant, user);
            versions = new AskJoobyAnalyticsTrainedModelVersionRepository(runner.DbContext, tenant, user);
            runs = new AdvancedAnalyticsTrainingRunRepository(runner.DbContext, tenant, user);

            validator = new AdvancedAnalyticsKMeansClustererTrainingValidator(runner.Strings,
                async (id, token) => await instances.GetByIdAsync(id, token).ConfigureAwait(false) != null);
        }

        internal Func<double[][], string[], KMeansClustererOptions, CancellationToken,
                Jube.Engine.AdvancedAnalytics.Clustering.Models.KMeansClustererResult>
            Trainer { get; set; } = KMeansClustererTrainer.Train;

        internal AdvancedAnalyticsTrainingSettings Settings { get; set; } = AdvancedAnalyticsTrainingSettings.Current;

        public static Task<AdvancedAnalyticsKMeansClustererTrainingService> CreateAsync(DbContext dbContext,
            string? userName, ILog log, IStringLocalizerFactory stringLocalizerFactory,
            IServiceChangeBus serviceChangeBus, CancellationToken token = default)
        {
            return CreateAsync(dbContext, userName, log, stringLocalizerFactory, serviceChangeBus,
                LogManager.GetLogger("Jube.Audit"), token);
        }

        internal static async Task<AdvancedAnalyticsKMeansClustererTrainingService> CreateAsync(DbContext dbContext,
            string? userName, ILog log, IStringLocalizerFactory stringLocalizerFactory,
            IServiceChangeBus serviceChangeBus, ILog auditLog, CancellationToken token = default)
        {
            var runner = await AdvancedAnalyticsOperationRunner.CreateAsync(
                AdvancedAnalyticsChangeAreas.TrainedModel, typeof(AdvancedAnalyticsTrainingResources),
                AdvancedAnalyticsTrainingResources.NotAuthenticated, dbContext, userName, log,
                stringLocalizerFactory, serviceChangeBus, auditLog, token).ConfigureAwait(false);

            return new AdvancedAnalyticsKMeansClustererTrainingService(runner);
        }

        [Description("Queues a k-means clustering training run and returns its run identifier at once, before " +
                     "anything is trained. A background worker in the engine picks the run up, fits the clusters, " +
                     "records the steps and evidence and stores the model as a new immutable version that is " +
                     "never made live by training. Only inline rows are supported for this kind. Poll the run " +
                     "status, then read the result. Needs the Advanced Analytics Training permission.")]
        public Task<AdvancedAnalyticsTrainingSubmissionDto> SubmitTrainingAsync(
            [Description("The rows, variable names and options of the clustering training run.")]
            AdvancedAnalyticsKMeansClustererTrainingDto? request,
            CancellationToken token = default)
        {
            return runner.RunAsync("SubmitTraining", async op =>
            {
                ArgumentNullException.ThrowIfNull(request);
                request.ModelName = TokenName.Escape(request.ModelName);

                runner.EnsurePermitted(AdvancedAnalyticsPermissionSpecifications.trainingOnly,
                    "SubmitTraining", AdvancedAnalyticsTrainingResources.PermissionDenied);

                var validation = await validator.ValidateAsync(request, token).ConfigureAwait(false);

                if (!validation.IsValid)
                {
                    throw new DtoValidationException(validation);
                }

                if (request.Inputs!.Length > Settings.InlineMaxRows)
                {
                    throw Invalid("Inputs", "InlineTooManyRows", string.Format(
                        runner.Strings[AdvancedAnalyticsTrainingResources.InlineTooManyRows], Settings.InlineMaxRows));
                }

                var run = await runs.InsertAsync(new Jube.Data.Poco.AdvancedAnalyticsTrainingRun
                {
                    AskJoobyAnalyticsInstanceId = request.AskJoobyAnalyticsInstanceId,
                    KindId = AdvancedAnalyticsKind.Clusterer,
                    ModelKindId = AdvancedAnalyticsModelKind.KMeansClustererPipeline,
                    JobMode = AdvancedAnalyticsJobMode.Batch,
                    Seed = request.Seed,
                    Arguments = ArgumentsOf(request).ToJson()
                }, token).ConfigureAwait(false);

                JobWakeSignal.Signal(JobWakeNames.AdvancedAnalyticsTraining);

                op.Entity(run.Id);
                op.Created();

                runner.Info($"AskJoobyAnalyticsTrainedModel.SubmitTraining: run {run.Id} queued " +
                            $"kind=Clusterer rows={request.Inputs!.Length} user={runner.UserName}");

                return new AdvancedAnalyticsTrainingSubmissionDto
                {
                    RunId = run.Id,
                    RunGuid = run.Guid,
                    Status = AdvancedAnalyticsStatus.Pending,
                    HowToPoll = "Read the run result with this run id: that call waits for the run to finish. If it " +
                                "comes back unfinished the run is still training, so read the run status or the " +
                                "run result again. Nothing has been trained yet."
                };
            });
        }

        [Description("Requests that a queued or running clustering training run stop, identified by its Guid. A " +
                     "queued run becomes Cancelled at once; a running run becomes Cancelling and the worker stops " +
                     "it at the next step boundary. Needs the Advanced Analytics Training permission.")]
        public Task<AdvancedAnalyticsTrainingRunStatusDto> StopRunAsync(
            [Description("Globally unique identifier of the training run to stop.")]
            Guid runGuid,
            CancellationToken token = default)
        {
            return runner.RunAsync("StopRun", async op =>
            {
                runner.EnsurePermitted(AdvancedAnalyticsPermissionSpecifications.trainingOnly,
                    "StopRun", AdvancedAnalyticsTrainingResources.PermissionDenied);

                var run = await runs.GetByGuidAsync(runGuid, token).ConfigureAwait(false)
                          ?? throw new NotFoundException(
                              runner.Strings[AdvancedAnalyticsTrainingResources.RunNotFound]);

                return await StopCoreAsync(op, run.Id, token).ConfigureAwait(false);
            });
        }

        [Description("Cancels a queued or running clustering training run by its numeric identifier. A queued run " +
                     "becomes Cancelled at once; a running run becomes Cancelling and the worker stops it at the " +
                     "next step boundary, storing no model. Needs the Advanced Analytics Training permission.")]
        public Task<AdvancedAnalyticsTrainingRunStatusDto> CancelRunAsync(
            [Description("Numeric identifier of the training run to cancel.")]
            int runId,
            CancellationToken token = default)
        {
            return runner.RunAsync("CancelRun", op =>
            {
                runner.EnsurePermitted(AdvancedAnalyticsPermissionSpecifications.trainingOnly,
                    "CancelRun", AdvancedAnalyticsTrainingResources.PermissionDenied);

                return StopCoreAsync(op, runId, token);
            });
        }

        [Description("Reads the status of one clustering training run: its status, elapsed time, error and the " +
                     "version it produced, for polling a queued run. Needs the Advanced Analytics permission.")]
        public Task<AdvancedAnalyticsTrainingRunStatusDto> GetRunAsync(
            [Description("Numeric identifier of the training run.")]
            int runId,
            CancellationToken token = default)
        {
            return runner.RunAsync("GetRun", async op =>
            {
                runner.EnsurePermitted(AdvancedAnalyticsPermissionSpecifications.analyticsOnly,
                    "GetRun", AdvancedAnalyticsTrainingResources.PermissionDenied);

                var run = await runs.GetByIdAsync(runId, token).ConfigureAwait(false)
                          ?? throw new NotFoundException(
                              runner.Strings[AdvancedAnalyticsTrainingResources.RunNotFound]);

                op.Entity(run.Id);

                return await StatusOfAsync(run, true, token).ConfigureAwait(false);
            });
        }

        [Description("Reads the result of a clustering training run: its status and, once it Succeeded, the " +
                     "version it produced and the complete evidence needed to decide on promotion. Needs the " +
                     "Advanced Analytics permission.")]
        public Task WaitForRunAsync(int runId, int waitSeconds, CancellationToken token = default)
        {
            runner.EnsurePermitted(AdvancedAnalyticsPermissionSpecifications.analyticsOnly, "WaitForRun",
                AdvancedAnalyticsTrainingResources.PermissionDenied);

            return AdvancedAnalyticsTrainingRunWait.UntilTerminalAsync(runs, runId, waitSeconds, token);
        }

        public Task<AdvancedAnalyticsKMeansClustererTrainingRunResultDto> GetRunResultAsync(
            [Description("Numeric identifier of the training run.")]
            int runId,
            CancellationToken token = default)
        {
            return runner.RunAsync("GetRunResult", async op =>
            {
                runner.EnsurePermitted(AdvancedAnalyticsPermissionSpecifications.analyticsOnly,
                    "GetRunResult", AdvancedAnalyticsTrainingResources.PermissionDenied);

                var run = await runs.GetByIdAsync(runId, token).ConfigureAwait(false)
                          ?? throw new NotFoundException(
                              runner.Strings[AdvancedAnalyticsTrainingResources.RunNotFound]);

                op.Entity(run.Id);

                var dto = new AdvancedAnalyticsKMeansClustererTrainingRunResultDto
                {
                    Run = await StatusOfAsync(run, true, token).ConfigureAwait(false)
                };

                if (run.StatusId != AdvancedAnalyticsStatus.Succeeded)
                {
                    return dto;
                }

                var version = await versions.GetByRunIdAsync(run.Id, token).ConfigureAwait(false);

                if (version == null)
                {
                    return dto;
                }

                dto.TrainedModelId = version.AskJoobyAnalyticsTrainedModelId;
                dto.TrainedModelVersionId = version.Id;
                dto.VersionNumber = version.VersionNumber;
                dto.Run.TrainedModelVersionId = version.Id;

                dto.Evidence = string.IsNullOrWhiteSpace(version.MetricsJson)
                    ? null
                    : AdvancedAnalyticsEvidenceJson.Deserialise<AdvancedAnalyticsEvidence<KMeansEvidenceDetails>>(
                        version.MetricsJson);

                return dto;
            });
        }

        private async Task<AdvancedAnalyticsTrainingRunStatusDto> StopCoreAsync(
            OperationScope op, int runId, CancellationToken token)
        {
            var outcome = await runs.StopAsync(runId,
                runner.Strings[AdvancedAnalyticsTrainingResources.TrainingCancelled], token).ConfigureAwait(false);

            if (outcome == AdvancedAnalyticsCancelOutcome.NotFound)
            {
                throw new NotFoundException(runner.Strings[AdvancedAnalyticsTrainingResources.RunNotFound]);
            }

            op.Entity(runId);

            if (outcome is AdvancedAnalyticsCancelOutcome.CancelledPending
                or AdvancedAnalyticsCancelOutcome.CancellationRequested)
            {
                op.Updated();

                runner.Info($"AskJoobyAnalyticsTrainedModel.StopRun: run {runId} {outcome} " +
                            $"user={runner.UserName}");
            }

            var run = await runs.GetByIdAsync(runId, token).ConfigureAwait(false)
                      ?? throw new NotFoundException(runner.Strings[AdvancedAnalyticsTrainingResources.RunNotFound]);

            return await StatusOfAsync(run, true, token).ConfigureAwait(false);
        }

        private async Task<AdvancedAnalyticsTrainingRunStatusDto> StatusOfAsync(
            Jube.Data.Poco.AdvancedAnalyticsTrainingRun run,
            bool includeDetail, CancellationToken token)
        {
            var finished = AdvancedAnalyticsTrainingRunRepository.IsTerminal(run.StatusId);
            var now = DateTime.UtcNow;
            var end = run.CompletedDate ?? now;
            var start = run.StartedDate ?? run.CreatedDate;
            string? parameters = null;
            int? versionId = null;

            if (includeDetail)
            {
                parameters = ParametersOf(run.Arguments);
            }

            if (includeDetail && run.StatusId == AdvancedAnalyticsStatus.Succeeded)
            {
                versionId = (await versions.GetByRunIdAsync(run.Id, token).ConfigureAwait(false))?.Id;
            }

            return new AdvancedAnalyticsTrainingRunStatusDto
            {
                RunId = run.Id,
                RunGuid = run.Guid,
                AskJoobyAnalyticsInstanceId = run.AskJoobyAnalyticsInstanceId,
                Status = run.StatusId,
                JobMode = run.JobMode,
                ElapsedSeconds = Math.Max(0, (end - start).TotalSeconds),
                Error = run.Error,
                Finished = finished,
                CreatedDate = run.CreatedDate,
                StartedDate = run.StartedDate,
                CompletedDate = run.CompletedDate,
                Parameters = parameters,
                TrainedModelVersionId = versionId
            };
        }

        private static string? ParametersOf(string? argumentsJson)
        {
            if (string.IsNullOrWhiteSpace(argumentsJson))
            {
                return null;
            }

            try
            {
                var arguments = AdvancedAnalyticsClustererTrainingArguments.FromJson(argumentsJson);

                return arguments.WithoutData().ToJson();
            }
            catch (AdvancedAnalyticsTrainingInputException)
            {
                return null;
            }
        }

        private static DtoValidationException Invalid(string property, string code, string message)
        {
            return new DtoValidationException(new ValidationResult(
            [
                new ValidationFailure(property, message) { ErrorCode = code }
            ]));
        }

        private static AdvancedAnalyticsClustererTrainingArguments ArgumentsOf(
            AdvancedAnalyticsKMeansClustererTrainingDto request)
        {
            return new AdvancedAnalyticsClustererTrainingArguments
            {
                Rows = request.Inputs!.Length,
                ModelName = request.ModelName,
                CorrelationKey = request.CorrelationKey,
                VariableNames = request.VariableNames,
                ProcessingTypeIds = request.ProcessingTypeIds,
                Inputs = request.Inputs,
                Clusters = request.Clusters,
                Seeding = request.Seeding,
                MaximumIterations = request.MaximumIterations,
                Tolerance = request.Tolerance,
                Standardise = request.Standardise,
                ValidationFraction = request.ValidationFraction,
                TestFraction = request.TestFraction,
                Seed = request.Seed
            };
        }
    }
}