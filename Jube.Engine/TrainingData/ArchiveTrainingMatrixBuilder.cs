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

using Jube.Analytics.Preparation;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Jube.Analytics.Anomaly;
using Jube.Analytics.Anomaly.Models;
using Jube.Analytics.Categorical;
using Jube.Data.Context;
using Jube.Data.Query.GetEntityAnalysisModelFieldByEntityAnalysisModelIdParseTypeIdQuery;
using Jube.Data.Reporting;
using Jube.Data.Repository;
using Jube.Engine.Exhaustive.Algorithms.Models;
using Jube.Engine.Exhaustive.Anomaly;
using Jube.Engine.TrainingData.Models;
using Jube.Engine.Exhaustive.Preparation;
using Jube.Engine.Exhaustive.Utilities;
using Jube.Engine.Exhaustive.Utilities.QueryBuilder;
using Jube.Engine.Exhaustive.Utilities.QueryBuilder.Models;
using log4net;
using Newtonsoft.Json;

namespace Jube.Engine.TrainingData
{
    public static class ArchiveTrainingMatrixBuilder
    {
        private const int AnomalySeed = 17;

        public static async Task<ArchiveTrainingDescription> DescribeAsync(DbContext dbContext,
            ArchiveTrainingRequest request, ILog log, CancellationToken token = default)
        {
            var source = SampleSource.Archive(request.EntityAnalysisModelId);

            using var postgres = new Postgres(request.ReportConnectionString ?? dbContext.ConnectionString, log,
                consumer: "Exhaustive");

            var rows = await postgres.ExecuteCountFromArchiveAsync(source, "true", "[]", token)
                .ConfigureAwait(false);

            var tags = (await new EntityAnalysisModelTagRepository(dbContext, request.TenantRegistryId)
                    .GetByEntityAnalysisModelIdOrderByNameAsync(request.EntityAnalysisModelId, token)
                    .ConfigureAwait(false))
                .Where(tag => tag.Active == 1)
                .Select(tag => tag.Name)
                .ToList();

            var tagRows = new Dictionary<string, long>();

            foreach (var tag in tags)
            {
                var parser = await ParserJsonToSqlEntityAnalysisModel.CreateAsync(TagRule(tag), dbContext,
                        request.TenantRegistryId, request.EntityAnalysisModelId, token)
                    .ConfigureAwait(false);

                tagRows[tag] = await postgres.ExecuteCountFromArchiveAsync(source, parser.Sql,
                    JsonConvert.SerializeObject(parser.Tokens), token).ConfigureAwait(false);
            }

            var fields = await new GetEntityAnalysisModelFieldByEntityAnalysisModelIdParseTypeIdQuery(dbContext,
                    request.TenantRegistryId)
                .ExecuteAsync(request.EntityAnalysisModelId, 5, true, token).ConfigureAwait(false);

            return new ArchiveTrainingDescription(rows, tagRows,
                [.. Extraction.BuildVariablesFromFields(fields).Values.Select(variable => variable.Name)]);
        }

        public static string TagFilterJson(IEnumerable<string> tags)
        {
            return JsonConvert.SerializeObject(new
            {
                condition = "OR",
                rules = tags.Select(tag => new
                {
                    id = $"Tag.{tag}", field = $"Tag.{tag}", type = "boolean", @operator = "equal", value = "true"
                })
            });
        }

        public static async Task<ArchiveTrainingMatrix> BuildAsync(DbContext dbContext,
            ArchiveTrainingRequest request, ILog log, CancellationToken token = default)
        {
            var categorical = request.IncludePayload ? new CategoricalOptions { Enabled = true } : null;

            if (string.IsNullOrWhiteSpace(request.ClassFilterJson))
            {
                return await FromAnomalyAsync(dbContext, request, categorical, log, token).ConfigureAwait(false);
            }

            var parser = await ParserJsonToSqlEntityAnalysisModel.CreateAsync(
                    JsonConvert.DeserializeObject<Rule>(request.ClassFilterJson), dbContext,
                    request.TenantRegistryId, request.EntityAnalysisModelId, token)
                .ConfigureAwait(false);

            var tokens = JsonConvert.SerializeObject(parser.Tokens);

            var (variables, others) = await Extraction.GetSampleDataAsync(dbContext, request.TenantRegistryId,
                request.EntityAnalysisModelId, request.ClassFilterJson, tokens, false, log,
                request.ReportConnectionString, categorical, token: token).ConfigureAwait(false);

            var (matching, _) = await Extraction.GetClassDataAsync(dbContext, request.EntityAnalysisModelId,
                    parser.Sql, tokens, variables, false, log, request.ReportConnectionString, token)
                .ConfigureAwait(false);

            var rows = others.Concat(matching).ToArray();
            var labels = new double[rows.Length];
            Array.Fill(labels, 1d, others.Length, matching.Length);

            using var postgres = new Postgres(request.ReportConnectionString ?? dbContext.ConnectionString, log,
                consumer: "Exhaustive");
            var source = SampleSource.Archive(request.EntityAnalysisModelId);
            var all = await postgres.ExecuteCountFromArchiveAsync(source, "true", "[]", token).ConfigureAwait(false);
            var positive = await postgres.ExecuteCountFromArchiveAsync(source, parser.Sql, tokens, token)
                .ConfigureAwait(false);

            return Describe(variables, rows, labels, false, matching.Length, request.Exclude) with
            {
                PopulationRate = all > 0 ? positive / (double)all : null
            };
        }

        public static double[] LabelByAnomaly(IReadOnlyList<string> names, double[][] rows, double probability,
            ILog log, CancellationToken token = default)
        {
            var columns = Enumerable.Range(0, names.Count)
                .ToDictionary(column => column, column => Profile(names[column], rows, column));
            var normalised = new Normalisation(log).NormaliseData(columns, [.. rows.Select(row => (double[])row.Clone())]);

            return AnomalyRunner.Run(new AnomalyRunRequest(normalised, names, AnomalyAlgorithm.OneClassSvm,
                new AnomalyParameters(), probability, AnomalySeed, null, new EngineAnomalyDetectorSupplier(log)), token).Labels;
        }

        private static async Task<ArchiveTrainingMatrix> FromAnomalyAsync(DbContext dbContext,
            ArchiveTrainingRequest request, CategoricalOptions categorical, ILog log, CancellationToken token)
        {
            var (variables, rows) = await Extraction.GetSampleDataAsync(dbContext, request.TenantRegistryId,
                    request.EntityAnalysisModelId, false, categorical, token: token)
                .ConfigureAwait(false);

            var unlabelled = Describe(variables, rows, new double[rows.Length], true, 0, request.Exclude);

            if (unlabelled.Rows.Length < 2 || unlabelled.VariableNames.Count == 0)
            {
                return unlabelled;
            }

            var columns = Enumerable.Range(0, unlabelled.VariableNames.Count)
                .ToDictionary(column => column, column => Profile(unlabelled.VariableNames[column],
                    unlabelled.Rows, column));

            var normalised = new Normalisation(log)
                .NormaliseData(columns, [.. unlabelled.Rows.Select(row => (double[])row.Clone())]);

            var labels = AnomalyRunner.Run(new AnomalyRunRequest(normalised,
                    unlabelled.VariableNames, AnomalyAlgorithm.OneClassSvm, new AnomalyParameters(),
                    request.AnomalyProbability, AnomalySeed, null, new EngineAnomalyDetectorSupplier(log)), token).Labels;

            return unlabelled with
            {
                Labels = labels,
                ClassRows = (int)labels.Sum(),
                PopulationRate = labels.Average(),
                SeparatingAlone = Separating(unlabelled.VariableNames, unlabelled.Rows, labels)
            };
        }

        private static ArchiveTrainingMatrix Describe(Dictionary<int, Variable> variables, double[][] rows,
            double[] labels, bool fromAnomaly, int classRows, IReadOnlyCollection<string> exclude)
        {
            var kept = variables.OrderBy(variable => variable.Key)
                .Where(variable => !exclude.Contains(variable.Value.Name, StringComparer.OrdinalIgnoreCase))
                .ToList();

            var neverVarying = ColumnScreen.NeverVarying(rows, variables.Count);
            var dropped = kept.Where(variable => neverVarying.Contains(variable.Key)).ToList();

            kept = [.. kept.Where(variable => !neverVarying.Contains(variable.Key))];

            var names = kept.Select(variable => variable.Value.Name).ToList();
            var values = rows.Select(row => kept.Select(variable => row[variable.Key]).ToArray()).ToArray();

            return new ArchiveTrainingMatrix(names,
                [.. kept.Select(variable => (int)variable.Value.ProcessingTypeId)], values, labels, fromAnomaly,
                classRows, Separating(names, values, labels),
                [.. dropped.Select(variable => variable.Value.Name)]);
        }

        private static Variable Profile(string name, double[][] rows, int column)
        {
            var values = rows.Select(row => row[column]).ToList();
            var mean = values.Average();
            var deviation = Math.Sqrt(values.Sum(value => (value - mean) * (value - mean)) / (values.Count - 1));

            return new Variable
            {
                Name = name,
                Mean = mean,
                Sd = deviation,
                NormalisationType = deviation > 0 ? ColumnNormalisation.TypeFor(values.Min(), values.Max()) : (byte)0
            };
        }

        private static IReadOnlyList<string> Separating(IReadOnlyList<string> names, double[][] rows,
            double[] labels)
        {
            return [.. ColumnScreen.SeparatingAlone(rows, labels, names.Count).Select(column => names[column])];
        }

        private static Rule TagRule(string tag)
        {
            return JsonConvert.DeserializeObject<Rule>(TagFilterJson([tag]))!;
        }
    }
}
