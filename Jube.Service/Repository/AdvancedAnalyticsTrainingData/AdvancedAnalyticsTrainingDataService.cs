/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

using System.ComponentModel;
using System.Globalization;
using FluentValidation.Results;
using Jube.AskJooby.DataCache.Interfaces;
using Jube.AskJooby.DataCache.Models;
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Analytics.Datasets;
using Jube.Analytics.Datasets.Models;
using Jube.Analytics.Preparation;
using Jube.Analytics.Preparation.Models;
using Jube.Data.Repository;
using Jube.Engine.TrainingData;
using Jube.Engine.TrainingData.Models;
using Jube.Resources;
using Jube.Service.Agent.AdvancedAnalyticsTools;
using Jube.Service.Agent.Models;
using Jube.Service.Exceptions.AdvancedAnalytics;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Repository.AdvancedAnalyticsOperation;
using Jube.Service.Repository.AdvancedAnalyticsTrainingData.Models;
using log4net;
using Microsoft.Extensions.Localization;

namespace Jube.Service.Repository.AdvancedAnalyticsTrainingData
{
    public sealed class AdvancedAnalyticsTrainingDataService
    {
        private const int MinimumRows = 2;
        private const int MaximumBootstrapTo = 200000;
        private static readonly int[] archiveRead = [1];
        private readonly string? reportConnectionString;
        private readonly AdvancedAnalyticsCacheRepository repository;
        private readonly AdvancedAnalyticsOperationRunner runner;
        private readonly IToolResultCache? toolCache;

        private AdvancedAnalyticsTrainingDataService(AdvancedAnalyticsOperationRunner runner,
            IToolResultCache? toolCache, string? reportConnectionString)
        {
            this.runner = runner;
            this.reportConnectionString = reportConnectionString;
            this.toolCache = toolCache;

            repository = new AdvancedAnalyticsCacheRepository(runner.DbContext, runner.TenantRegistryId,
                runner.UserName);
        }

        public static Task<AdvancedAnalyticsTrainingDataService> CreateAsync(DbContext dbContext, string? userName,
            ILog log, IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            IToolResultCache? resultCache, DynamicEnvironment.DynamicEnvironment? dynamicEnvironment = null,
            CancellationToken token = default)
        {
            return CreateAsync(dbContext, userName, log, stringLocalizerFactory, serviceChangeBus, resultCache,
                LogManager.GetLogger("Jube.Audit"),
                dynamicEnvironment?.AppSettings("ReportConnectionString")
                ?? dynamicEnvironment?.AppSettings("ConnectionString"), token);
        }

        internal static async Task<AdvancedAnalyticsTrainingDataService> CreateAsync(DbContext dbContext,
            string? userName, ILog log, IStringLocalizerFactory stringLocalizerFactory,
            IServiceChangeBus serviceChangeBus, IToolResultCache? resultCache, ILog auditLog,
            string? reportConnectionString = null, CancellationToken token = default)
        {
            var runner = await AdvancedAnalyticsOperationRunner.CreateAsync(
                AdvancedAnalyticsChangeAreas.TrainedModel, typeof(AdvancedAnalyticsTrainingResources),
                AdvancedAnalyticsTrainingResources.NotAuthenticated, dbContext, userName, log,
                stringLocalizerFactory, serviceChangeBus, auditLog, token).ConfigureAwait(false);

            return new AdvancedAnalyticsTrainingDataService(runner, resultCache, reportConnectionString);
        }

        [Description(
            "Turns a cached table into training data a run can be submitted against, and returns the cache " +
            "pointer to give to any Submit tool. Takes the data_pointer of a table already in the tool cache -- " +
            "whatever RunSqlQuery, GetDemoDataset or an attached file put there -- and the names of the columns " +
            "to train on. Name the predictors in the order you want them; the label column is named separately " +
            "and is always packed last, so the labelColumn index this returns is the one to pass on and the " +
            "VariableNames it returns are the variableNames to pass on, in that order. Every value must be a " +
            "number: a blank becomes a missing value for the missing value policy to handle, and a column of " +
            "text that is not numeric is refused rather than silently encoded. The label must be 0 or 1 in " +
            "every row. The entry expires, so submit the run in the same session rather than storing the " +
            "pointer for later.")]
        [AdvancedAnalyticsRequiresPermission(AdvancedAnalyticsPermissions.Training)]
        [ServiceOperation("AdvancedAnalyticsTrainingDataPut", OperationKind.Write)]
        public Task<AdvancedAnalyticsTrainingDataDto> PutAsync(
            [Description("The data_pointer of the cached table, as returned by RunSqlQuery or GetDemoDataset.")]
            string dataPointer,
            [Description("The predictor column names, in the order the model should receive them.")]
            string[] variableNames,
            [Description("The name of the column holding the outcome, which must be 0 or 1 in every row.")]
            string labelColumnName,
            CancellationToken token = default)
        {
            return runner.RunAsync("PutTrainingData", async op =>
            {
                Ensure(AdvancedAnalyticsPermissionSpecifications.trainingOnly, "PutTrainingData");

                var table = await ReadTableAsync(dataPointer, token).ConfigureAwait(false);
                var matrix = AdvancedAnalyticsTrainingMatrix.Build(table, variableNames, labelColumnName);

                var entry = await repository.PutAsync(matrix.Packed, matrix.Rows, matrix.Columns, token: token)
                    .ConfigureAwait(false);

                op.Rows(table.Rows.Count);

                return Describe(entry, variableNames, labelColumnName, matrix.MissingValues, matrix.PositiveLabels);
            });
        }

        [Description(
            "Says what real data a model holds for training, before preparing any: how many rows its Archive "
            + "holds, how many carry each tag, and which numeric columns can be predictors. Use it to choose "
            + "the class for AdvancedAnalyticsTrainingDataPutFromArchive; a tag carried by fewer than 30 rows "
            + "is too thin to be a class. Because it reads real "
            + "transactions, it also needs the Read Write Case permission.")]
        [AdvancedAnalyticsRequiresPermission(AdvancedAnalyticsPermissions.Training)]
        [ServiceOperation("AdvancedAnalyticsTrainingDataDescribeArchive", OperationKind.Read, Idempotent = true)]
        public Task<AdvancedAnalyticsArchiveDescriptionDto> DescribeArchiveAsync(
            [Description("Id of the model whose Archive is described.")]
            int entityAnalysisModelId,
            CancellationToken token = default)
        {
            return runner.RunAsync("DescribeArchiveTrainingData", async op =>
            {
                await EnsureArchiveAsync(entityAnalysisModelId, "DescribeArchiveTrainingData", token)
                    .ConfigureAwait(false);

                var description = await ArchiveTrainingMatrixBuilder.DescribeAsync(runner.DbContext,
                        new ArchiveTrainingRequest(runner.TenantRegistryId, entityAnalysisModelId)
                        {
                            ReportConnectionString = reportConnectionString
                        }, runner.Log, token)
                    .ConfigureAwait(false);

                op.Rows((int)Math.Min(description.Rows, int.MaxValue));

                return new AdvancedAnalyticsArchiveDescriptionDto
                {
                    Rows = description.Rows,
                    TagRows = description.TagRows,
                    Predictors = description.Predictors
                };
            });
        }

        [Description(
            "Prepares training data from a model's own Archive, the real transactions, and returns the cache "
            + "pointer to give to any Submit tool together with the labelColumn, variableNames and "
            + "processingTypeIds to pass on. It samples up to 10,000 rows as Exhaustive training does. Rows "
            + "carrying any of the named tags are class 1 and the rest 0; with no tags, or fewer than 30 "
            + "tagged rows, a one-class support vector machine marks the anomalous rows as class 1. Tell the "
            + "person the ClassSource and every caution returned. Because it reads real transactions, it also needs "
            + "the Read Write Case permission.")]
        [AdvancedAnalyticsRequiresPermission(AdvancedAnalyticsPermissions.Training)]
        [ServiceOperation("AdvancedAnalyticsTrainingDataPutFromArchive", OperationKind.Write)]
        public Task<AdvancedAnalyticsTrainingDataArchiveDto> PutFromArchiveAsync(
            [Description("Id of the model whose Archive is sampled.")]
            int entityAnalysisModelId,
            [Description("Tags that make a row class 1. Leave empty to find the class by anomaly detection.")]
            string[]? tags = null,
            [Description("True to also use payload fields as predictors. Leave false unless asked.")]
            bool includePayload = false,
            [Description("Predictor names to leave out, for example one that gives the class away.")]
            string[]? excludeVariableNames = null,
            CancellationToken token = default)
        {
            return runner.RunAsync("PutArchiveTrainingData", async op =>
            {
                await EnsureArchiveAsync(entityAnalysisModelId, "PutArchiveTrainingData", token)
                    .ConfigureAwait(false);

                var request = new ArchiveTrainingRequest(runner.TenantRegistryId, entityAnalysisModelId)
                {
                    IncludePayload = includePayload,
                    ReportConnectionString = reportConnectionString,
                    Exclude = excludeVariableNames ?? []
                };
                var cautions = new List<string>();
                ArchiveTrainingMatrix? matrix = null;
                var description = await ArchiveTrainingMatrixBuilder
                    .DescribeAsync(runner.DbContext, request, runner.Log, token).ConfigureAwait(false);

                if (tags is { Length: > 0 })
                {
                    var unknown = tags.Where(tag => !description.TagRows.ContainsKey(tag)).ToArray();

                    if (unknown.Length > 0)
                    {
                        throw Invalid("tags", "TagNotFound", string.Join(", ", unknown));
                    }

                    var tagged = await ArchiveTrainingMatrixBuilder.BuildAsync(runner.DbContext,
                        request with { ClassFilterJson = ArchiveTrainingMatrixBuilder.TagFilterJson(tags) },
                        runner.Log, token).ConfigureAwait(false);

                    if (tagged.ClassRows >= request.MinimumClassRows)
                    {
                        matrix = tagged;
                    }
                    else
                    {
                        cautions.Add($"Only {tagged.ClassRows} sampled rows carry the tags, fewer than "
                                     + $"{request.MinimumClassRows}, so the class is from anomaly detection.");
                    }
                }

                matrix ??= await ArchiveTrainingMatrixBuilder
                    .BuildAsync(runner.DbContext, request, runner.Log, token).ConfigureAwait(false);

                if (matrix.Rows.Length < MinimumRows || matrix.VariableNames.Count == 0)
                {
                    throw Invalid("entityAnalysisModelId", "TooFewRows");
                }

                if (matrix.Rows.Length < description.Rows)
                {
                    cautions.Add($"{matrix.Rows.Length} of {description.Rows} archived rows were sampled, not "
                                 + "chosen by date.");

                    var sampleShare = (double)matrix.ClassRows / matrix.Rows.Length;

                    if (!matrix.FromAnomaly && matrix.PopulationRate is { } archiveShare && sampleShare > archiveShare)
                    {
                        cautions.Add(string.Create(CultureInfo.InvariantCulture,
                            $"Tagged rows are sampled apart from the rest, so the class is {sampleShare:P1} of the sample against {archiveShare:P1} of the Archive: probabilities and precision read higher than they would on all rows. Say this with any result."));
                    }
                }

                if (matrix.NeverVarying.Count > 0)
                {
                    cautions.Add("These predictors hold one value on every sampled row and were left out: "
                                 + string.Join(", ", matrix.NeverVarying) + ".");
                }

                if (matrix.FromAnomaly)
                {
                    cautions.Add("The class is what anomaly detection found unusual, not confirmed fraud.");
                }

                if (matrix.SeparatingAlone.Count > 0)
                {
                    cautions.Add("These predictors separate the class on their own and may be leaking it: "
                                 + string.Join(", ", matrix.SeparatingAlone) + ".");
                }

                var positives = (int)matrix.Labels.Sum();

                if (positives < request.MinimumClassRows || matrix.Rows.Length - positives < request.MinimumClassRows)
                {
                    cautions.Add("One class is very small, so measured performance will not be reliable.");
                }

                double[] values =
                [
                    .. matrix.Rows.SelectMany((row, index) => row.Append(matrix.Labels[index]))
                ];

                var metadata = new TrainingDataMetadata
                {
                    VariableNames = [.. matrix.VariableNames],
                    ProcessingTypeIds = [.. matrix.ProcessingTypeIds],
                    PopulationRate = matrix.PopulationRate,
                    Steps = ["Archive"]
                };
                var entry = await repository.PutAsync(AdvancedAnalyticsPacking.Pack(values, metadata),
                    matrix.Rows.Length, matrix.VariableNames.Count + 1, AdvancedAnalyticsPacking.MetadataVersion,
                    token: token).ConfigureAwait(false);

                op.Rows(matrix.Rows.Length);

                return new AdvancedAnalyticsTrainingDataArchiveDto
                {
                    CachePointer = entry.Guid,
                    Rows = entry.Rows,
                    LabelColumn = entry.Columns - 1,
                    VariableNames = matrix.VariableNames,
                    ProcessingTypeIds = matrix.ProcessingTypeIds,
                    PositiveLabels = positives,
                    ClassSource = matrix.FromAnomaly ? "Anomaly" : "Tags",
                    Cautions = cautions,
                    ExpiryDate = entry.ExpiryDate
                };
            });
        }

        [Description(
            "Screens prepared training data before training: predictors that never vary, predictors that separate "
            + "the class on their own and may be leaking it, and pairs that move together. It returns names only, "
            + "never rows, and changes nothing.")]
        [AdvancedAnalyticsRequiresPermission(AdvancedAnalyticsPermissions.Training)]
        [ServiceOperation("AdvancedAnalyticsTrainingDataScreen", OperationKind.Read, Idempotent = true)]
        public Task<AdvancedAnalyticsScreenDto> ScreenAsync(
            [Description("The cache pointer of the prepared training data.")]
            Guid cachePointer,
            [Description("The predictor names in the order they were packed, when the pointer does not hold them.")]
            string[]? variableNames = null,
            CancellationToken token = default)
        {
            return runner.RunAsync("ScreenTrainingData", async op =>
            {
                Ensure(AdvancedAnalyticsPermissionSpecifications.trainingOnly, "ScreenTrainingData");

                var data = await ReadPreparedAsync(cachePointer, variableNames, token).ConfigureAwait(false);
                var names = data.Metadata.VariableNames;

                op.Rows(data.Rows.Length);

                return new AdvancedAnalyticsScreenDto
                {
                    Rows = data.Rows.Length,
                    PositiveLabels = (int)data.Labels.Sum(),
                    NeverVarying =
                        [.. ColumnScreen.NeverVarying(data.Rows, names.Length).Select(column => names[column])],
                    SeparatingAlone =
                    [
                        .. ColumnScreen.SeparatingAlone(data.Rows, data.Labels, names.Length)
                            .Select(column => names[column])
                    ],
                    CorrelatedPairs =
                    [
                        .. ColumnScreen.Correlated(data.Rows, names.Length).Select(pair => string.Create(
                            CultureInfo.InvariantCulture,
                            $"{names[pair.First]} ~ {names[pair.Second]} ({pair.Correlation:0.00})"))
                    ]
                };
            });
        }

        [Description(
            "Replaces the class of prepared training data with what a one-class support vector machine finds "
            + "anomalous, and returns a new cache pointer. Label before splitting. The class is what looks "
            + "unusual, not confirmed fraud, and must be described that way.")]
        [AdvancedAnalyticsRequiresPermission(AdvancedAnalyticsPermissions.Training)]
        [ServiceOperation("AdvancedAnalyticsTrainingDataLabelByAnomaly", OperationKind.Write)]
        public Task<AdvancedAnalyticsTrainingDataPreparedDto> LabelByAnomalyAsync(
            [Description("The cache pointer of the prepared training data.")]
            Guid cachePointer,
            [Description("The share of rows to mark anomalous, above 0 and at most 0.5.")]
            double probability = 0.02,
            [Description("The predictor names in the order they were packed, when the pointer does not hold them.")]
            string[]? variableNames = null,
            CancellationToken token = default)
        {
            return runner.RunAsync("LabelTrainingDataByAnomaly", async op =>
            {
                Ensure(AdvancedAnalyticsPermissionSpecifications.trainingOnly, "LabelTrainingDataByAnomaly");

                if (probability is not (> 0 and <= 0.5))
                {
                    throw Invalid("probability", "AnomalyProbabilityInvalid");
                }

                var data = await ReadPreparedAsync(cachePointer, variableNames, token).ConfigureAwait(false);

                if (data.Metadata.Partitions != null)
                {
                    throw Invalid("cachePointer", "LabelBeforeSplit");
                }

                if (data.Rows.Any(row => row.Any(value => !double.IsFinite(value))))
                {
                    throw Invalid("cachePointer", "MissingValuesPresent");
                }

                var labels = ArchiveTrainingMatrixBuilder.LabelByAnomaly(
                    data.Metadata.VariableNames, data.Rows, probability, runner.Log, token);
                var labelled = data with
                {
                    Labels = labels,
                    Metadata = data.Metadata with
                    {
                        PopulationRate = labels.Average(),
                        Steps = [.. data.Metadata.Steps, "LabelByAnomaly"]
                    }
                };

                op.Rows(labelled.Rows.Length);

                return await StoreAsync(labelled,
                        ["The class is what anomaly detection found unusual, not confirmed fraud."], token)
                    .ConfigureAwait(false);
            });
        }

        [Description(
            "Splits prepared training data into train, validation and test rows, stratified by class, and returns "
            + "a new cache pointer. Classifiers submitted against it train and measure on exactly this split, and "
            + "only the classifiers accept it. Split before balancing or bootstrapping.")]
        [AdvancedAnalyticsRequiresPermission(AdvancedAnalyticsPermissions.Training)]
        [ServiceOperation("AdvancedAnalyticsTrainingDataSplit", OperationKind.Write)]
        public Task<AdvancedAnalyticsTrainingDataPreparedDto> SplitAsync(
            [Description("The cache pointer of the prepared training data.")]
            Guid cachePointer,
            [Description("The share of rows held out for validation.")]
            double validationFraction = 0.15,
            [Description("The share of rows held out for testing.")]
            double testFraction = 0.15,
            [Description("The seed, so the same split can be made again.")]
            int seed = 1,
            CancellationToken token = default)
        {
            return runner.RunAsync("SplitTrainingData", async op =>
            {
                Ensure(AdvancedAnalyticsPermissionSpecifications.trainingOnly, "SplitTrainingData");

                if (!(validationFraction >= 0 && testFraction > 0 && validationFraction + testFraction < 1))
                {
                    throw Invalid("testFraction", "SplitFractionsInvalid");
                }

                var data = await ReadPreparedAsync(cachePointer, null, token).ConfigureAwait(false);

                if (data.Metadata.Partitions != null)
                {
                    throw Invalid("cachePointer", "AlreadySplit");
                }

                var split = TrainingDataResampling.Split(data, validationFraction, testFraction, seed);

                if (!TrainingDataResampling.TrainHoldsBothClasses(split))
                {
                    throw Invalid("cachePointer", "SplitLosesClass");
                }

                op.Rows(split.Rows.Length);

                return await StoreAsync(split, [], token).ConfigureAwait(false);
            });
        }

        [Description(
            "Balances the classes of split training data by sampling the larger class of the train rows down to "
            + "the smaller, leaving validation and test rows as they were, and returns a new cache pointer.")]
        [AdvancedAnalyticsRequiresPermission(AdvancedAnalyticsPermissions.Training)]
        [ServiceOperation("AdvancedAnalyticsTrainingDataBalance", OperationKind.Write)]
        public Task<AdvancedAnalyticsTrainingDataPreparedDto> BalanceAsync(
            [Description("The cache pointer of split training data.")]
            Guid cachePointer,
            [Description("The seed, so the same sample can be drawn again.")]
            int seed = 1,
            CancellationToken token = default)
        {
            return runner.RunAsync("BalanceTrainingData", async op =>
            {
                Ensure(AdvancedAnalyticsPermissionSpecifications.trainingOnly, "BalanceTrainingData");

                var data = await ReadForResamplingAsync(cachePointer, token).ConfigureAwait(false);
                var balanced = TrainingDataResampling.Balance(data, seed);

                op.Rows(balanced.Rows.Length);

                return await StoreAsync(balanced, [], token).ConfigureAwait(false);
            });
        }

        [Description(
            "Bootstraps the smaller class of split training data: synthetic rows are drawn from a D-vine copula "
            + "fitted on it and added to the train rows only, with the larger class sampled down to the same "
            + "target. Validation and test rows stay real. Returns a new cache pointer.")]
        [AdvancedAnalyticsRequiresPermission(AdvancedAnalyticsPermissions.Training)]
        [ServiceOperation("AdvancedAnalyticsTrainingDataBootstrap", OperationKind.Write)]
        public Task<AdvancedAnalyticsTrainingDataPreparedDto> BootstrapAsync(
            [Description("The cache pointer of split training data.")]
            Guid cachePointer,
            [Description("The number of train rows aimed for across both classes.")]
            int bootstrapTo = ClassTarget.DefaultBootstrapTo,
            [Description("The seed, so the same rows can be drawn again.")]
            int seed = 1,
            CancellationToken token = default)
        {
            return runner.RunAsync("BootstrapTrainingData", async op =>
            {
                Ensure(AdvancedAnalyticsPermissionSpecifications.trainingOnly, "BootstrapTrainingData");

                if (bootstrapTo is < 2 or > MaximumBootstrapTo)
                {
                    throw Invalid("bootstrapTo", "BootstrapToInvalid");
                }

                var data = await ReadForResamplingAsync(cachePointer, token).ConfigureAwait(false);
                var (bootstrapped, skipReason) = TrainingDataResampling.Bootstrap(data, bootstrapTo, seed);
                var cautions = new List<string>();

                if (skipReason is "FitFailed" or "NonFinite")
                {
                    cautions.Add("The copula could not be fitted, so the data is unchanged.");
                }
                else if (skipReason is "TooFewRows")
                {
                    cautions.Add("The train rows hold too few of the smaller class to bootstrap, so the data is "
                                 + "unchanged.");
                }
                else if (bootstrapped.Metadata.SyntheticRows > 0)
                {
                    cautions.Add($"{bootstrapped.Metadata.SyntheticRows} train rows are synthetic.");
                }

                op.Rows(bootstrapped.Rows.Length);

                return await StoreAsync(bootstrapped, cautions, token).ConfigureAwait(false);
            });
        }

        private async Task<LabelledRows> ReadForResamplingAsync(Guid cachePointer, CancellationToken token)
        {
            var data = await ReadPreparedAsync(cachePointer, null, token).ConfigureAwait(false);

            if (data.Metadata.Partitions == null)
            {
                throw Invalid("cachePointer", "SplitRequired");
            }

            return data.Metadata.Balanced ? throw Invalid("cachePointer", "AlreadyBalanced") : data;
        }

        private async Task<LabelledRows> ReadPreparedAsync(Guid cachePointer, string[]? variableNames,
            CancellationToken token)
        {
            var entry = await repository.GetAsync(cachePointer, token).ConfigureAwait(false);

            if (entry == null || entry.Columns < 2 || entry.Rows < MinimumRows)
            {
                throw Invalid("cachePointer", "PreparedDataNotFound");
            }

            var values = AdvancedAnalyticsPacking.Unpack(entry.Data, entry.PackingVersion);
            var metadata = AdvancedAnalyticsPacking.ReadMetadata(entry.Data, entry.PackingVersion)
                           ?? new TrainingDataMetadata();
            var width = entry.Columns - 1;
            var rows = new double[entry.Rows][];
            var labels = new double[entry.Rows];

            for (var row = 0; row < entry.Rows; row++)
            {
                rows[row] = [.. values.AsSpan(row * entry.Columns, width)];
                labels[row] = values[row * entry.Columns + width];
            }

            if (labels.Any(label => label is not (0d or 1d)))
            {
                throw Invalid("cachePointer", "PreparedDataNotFound");
            }

            if (metadata.VariableNames.Length != width)
            {
                metadata = metadata with
                {
                    VariableNames = variableNames?.Length == width
                        ? variableNames
                        : [.. Enumerable.Range(1, width).Select(column => $"column{column}")]
                };
            }

            return new LabelledRows(rows, labels, metadata);
        }

        private async Task<AdvancedAnalyticsTrainingDataPreparedDto> StoreAsync(LabelledRows data,
            IReadOnlyList<string> cautions, CancellationToken token)
        {
            double[] values = [.. data.Rows.SelectMany((row, index) => row.Append(data.Labels[index]))];

            var entry = await repository.PutAsync(AdvancedAnalyticsPacking.Pack(values, data.Metadata),
                data.Rows.Length, data.Metadata.VariableNames.Length + 1,
                AdvancedAnalyticsPacking.MetadataVersion, token: token).ConfigureAwait(false);

            var partitions = data.Metadata.Partitions;

            return new AdvancedAnalyticsTrainingDataPreparedDto
            {
                CachePointer = entry.Guid,
                Rows = entry.Rows,
                LabelColumn = entry.Columns - 1,
                VariableNames = data.Metadata.VariableNames,
                ProcessingTypeIds = data.Metadata.ProcessingTypeIds,
                PositiveLabels = (int)data.Labels.Sum(),
                TrainRows = Count(PartitionKind.Train),
                ValidationRows = Count(PartitionKind.Validation),
                TestRows = Count(PartitionKind.Test),
                SyntheticRows = data.Metadata.SyntheticRows,
                PopulationRate = data.Metadata.PopulationRate,
                Cautions = cautions,
                ExpiryDate = entry.ExpiryDate
            };

            int Count(PartitionKind kind)
            {
                return partitions?.Count(partition => partition == (byte)kind) ?? 0;
            }
        }

        private async Task EnsureArchiveAsync(int entityAnalysisModelId, string operation, CancellationToken token)
        {
            Ensure(AdvancedAnalyticsPermissionSpecifications.trainingOnly, operation);
            Ensure(archiveRead, operation);

            var model = await new EntityAnalysisModelRepository(runner.DbContext, runner.TenantRegistryId)
                .GetByIdAsync(entityAnalysisModelId, token).ConfigureAwait(false);

            if (model == null)
            {
                throw Invalid("entityAnalysisModelId", "ModelNotFound");
            }
        }

        [Description(
            "Reports whether training data put in the cache earlier is still there, and what shape it is: how " +
            "many rows and columns it holds, how large it is and when it expires. Returns null when the pointer " +
            "has expired or belongs to another tenant, which is the answer to give a caller whose run has just " +
            "failed for want of its input. The columns themselves are not returned: the entry holds numbers, " +
            "and the names belong to the submission that was made against it.")]
        [AdvancedAnalyticsRequiresPermission(AdvancedAnalyticsPermissions.Analytics)]
        [ServiceOperation("AdvancedAnalyticsTrainingDataGet", OperationKind.Read, Idempotent = true)]
        public Task<AdvancedAnalyticsTrainingDataDto?> GetAsync(
            [Description("The cache pointer returned when the training data was put in the cache.")]
            Guid cachePointer,
            CancellationToken token = default)
        {
            return runner.RunAsync("GetTrainingData", async op =>
            {
                Ensure(AdvancedAnalyticsPermissionSpecifications.analyticsOnly, "GetTrainingData");

                var entry = await repository.GetMetadataAsync(cachePointer, token).ConfigureAwait(false);

                if (entry == null)
                {
                    return null;
                }

                op.Rows(entry.Rows);

                return Describe(entry, [], string.Empty, 0, 0);
            });
        }

        private async Task<CachedTable> ReadTableAsync(string dataPointer, CancellationToken token)
        {
            if (toolCache == null)
            {
                throw Invalid("dataPointer", "NoToolCache");
            }

            if (string.IsNullOrWhiteSpace(dataPointer))
            {
                throw Invalid("dataPointer", "DataPointerRequired");
            }

            var table = await toolCache.GetAsync(dataPointer, token).ConfigureAwait(false);

            if (table == null)
            {
                throw Invalid("dataPointer", "DataPointerNotFound");
            }

            return table.Rows.Count < MinimumRows
                ? throw Invalid("dataPointer", "TooFewRowsInTable", table.Rows.Count)
                : table;
        }

        private static AdvancedAnalyticsTrainingDataDto Describe(AdvancedAnalyticsCache entry,
            IReadOnlyList<string> variableNames, string labelColumnName, int missing, int positives)
        {
            return new AdvancedAnalyticsTrainingDataDto
            {
                CachePointer = entry.Guid,
                Rows = entry.Rows,
                Columns = entry.Columns,
                LabelColumn = entry.Columns - 1,
                VariableNames = variableNames,
                LabelColumnName = labelColumnName,
                SizeBytes = entry.SizeBytes,
                ExpiryDate = entry.ExpiryDate,
                MissingValues = missing,
                PositiveLabels = positives
            };
        }

        private void Ensure(int[] specifications, string operation)
        {
            runner.EnsurePermitted(specifications, operation, AdvancedAnalyticsTrainingResources.PermissionDenied);
        }

        private DtoValidationException Invalid(string property, string code, params object[] arguments)
        {
            return new DtoValidationException(new ValidationResult(
            [
                new ValidationFailure(property, runner.Strings[code, arguments].Value) { ErrorCode = code }
            ]));
        }
    }
}