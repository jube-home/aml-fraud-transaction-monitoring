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
using Jube.Analytics.Anomaly.Models;

namespace Jube.Analytics.Anomaly
{
    public static class AnomalyRunner
    {
        public static AnomalyRunResult Run(AnomalyRunRequest request, CancellationToken token)
        {
            var clock = Stopwatch.StartNew();
            var parameters = request.Parameters;
            var requested = request.Algorithm;
            var warnings = new List<string>();

            var reduction = parameters.Reduction ?? (requested == AnomalyAlgorithm.OneClassSvm
                ? ReductionOptions.Off
                : ReductionOptions.Recommended);

            var input = request.Data;
            IReadOnlyList<VariableDecision> decisions;
            var components = 0;
            var kept = input[0].Length;
            double[][] matrix;
            ReducerModel? reducer = null;

            if (reduction is
                {
                    Mode: ReductionMode.None, Scaling: ReductionScaling.None, Projection: ReductionProjection.None
                })
            {
                matrix = input;

                decisions =
                [
                    .. Enumerable.Range(0, kept).Select(j =>
                        new VariableDecision(j, Name(request, j), true, "Kept", string.Empty))
                ];
            }
            else
            {
                reducer = AnomalyVariableReducer.Fit(input, request.VariableNames, reduction, request.Seed, token);
                matrix = reducer.Transform(input);
                decisions = reducer.Decisions;
                components = reducer.Components;
                kept = reducer.KeptIndices.Count;
            }

            token.ThrowIfCancellationRequested();

            AutoEvaluation? auto = null;
            var algorithm = requested;

            if (requested == AnomalyAlgorithm.Automatic)
            {
                var positives = request.LabelledPositives is { Length: > 0 } && reducer != null
                    ? reducer.Transform(request.LabelledPositives)
                    : request.LabelledPositives;

                var candidates = request.Supplier.Candidates(matrix[0].Length, matrix.Length, parameters);

                var selection = AnomalyAutoSelector.Select(new AutoRequest
                {
                    Candidates = candidates,
                    Data = matrix,
                    LabelledPositives = positives,
                    Contamination = Contamination(request, parameters),
                    TimeBudgetSeconds = parameters.Auto?.TimeBudgetSeconds ?? request.Supplier.BudgetSeconds,
                    EvaluationRowCap = parameters.Auto?.EvaluationRowCap ?? 2000,
                    Resamples = parameters.Auto?.Resamples ?? 4,
                    Subspaces = parameters.Auto?.Subspaces ?? 4,
                    Seed = request.Seed
                }, token);

                auto = selection.Evaluation;

                if (selection.Selected.HasValue)
                {
                    algorithm = selection.Selected.Value;
                }
                else
                {
                    algorithm = AnomalyAlgorithm.IsolationForest;

                    warnings.Add(
                        "No candidate survived automatic evaluation; IsolationForest was used as the safe default.");
                }
            }

            var detector = request.Supplier.Create(algorithm, parameters);
            detector.Fit(matrix, request.Seed, token);
            var scores = AnomalyInput.ScoreAll(detector, matrix, request.Supplier.ScoresAsSupportVector(detector) ? 1 : 0, token);

            double[] labels;
            ThresholdApplied threshold;

            if (algorithm == AnomalyAlgorithm.OneClassSvm)
            {
                var cut = -request.Probability;
                labels = AnomalyLabeller.Label(scores, cut);

                threshold = new ThresholdApplied("SvmProbability", request.Probability, null,
                    (int)labels.Sum(), labels.Length);
            }
            else
            {
                var contamination = Contamination(request, parameters);
                threshold = AnomalyLabeller.Contamination(scores, contamination);
                labels = AnomalyLabeller.Label(scores, threshold.Value);
            }

            if (threshold.Flagged == 0)
            {
                warnings.Add("No rows were flagged as anomalous; supervised training will report no class available.");
            }

            var report = new AnomalyReport
            {
                Algorithm = algorithm.ToString(),
                Requested = requested.ToString(),
                Parameters = parameters.ToJson(),
                Seed = request.Seed,
                Rows = matrix.Length,
                InputVariables = input[0].Length,
                KeptVariables = kept,
                DetectorDimensions = matrix[0].Length,
                Components = components,
                Reduction = reduction.Mode.ToString(),
                Scaling = reduction.Scaling.ToString(),
                Variables = decisions,
                Scores = ScoreSummary.From(scores),
                Threshold = threshold,
                Auto = auto,
                Warnings = warnings,
                ElapsedMilliseconds = clock.ElapsedMilliseconds
            };

            return new AnomalyRunResult(labels, report);
        }

        private static double Contamination(AnomalyRunRequest request, AnomalyParameters parameters)
        {
            var contamination = parameters.Contamination ?? request.Probability;

            if (contamination is not (> 0 and <= 0.5))
            {
                throw new ArgumentException(
                    $"The contamination fraction {contamination} must be in (0, 0.5] for {request.Algorithm}.");
            }

            return contamination;
        }

        private static string Name(AnomalyRunRequest request, int index)
        {
            return index < request.VariableNames.Count
                ? request.VariableNames[index]
                : $"V{index}";
        }
    }
}
