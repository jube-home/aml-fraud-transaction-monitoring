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

using Jube.Data.Context;
using Jube.Service.Query.FirstResponder.Interfaces;
using Jube.Service.Query.FirstResponder.Models;
using log4net;

namespace Jube.Service.Query.FirstResponder
{
    public sealed class FirstResponderSourceEvaluator(ILog log)
    {
        public async Task<FirstResponderSourceOutcome> EvaluateAsync(IFirstResponderCheckSource source,
            DbContext dbContext, FirstResponderWindow window, FirstResponderThresholdSet thresholds, TimeSpan timeout,
            string context, CancellationToken token)
        {
            var checks = source.Checks.ToDictionary(c => c.Key, StringComparer.Ordinal);
            IReadOnlyList<FirstResponderObservation> observations;
            var failed = false;
            var timedOut = false;

            using var limit = CancellationTokenSource.CreateLinkedTokenSource(token);
            limit.CancelAfter(timeout);

            try
            {
                observations = await source.ObserveAsync(dbContext, window, limit.Token).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                failed = true;
                timedOut = limit.IsCancellationRequested;

                log.Error($"FirstResponderSourceEvaluator: the {source.Name} checks of {context} could not be read.",
                    ex);

                observations =
                [
                    new FirstResponderObservation(FirstResponderSourceChecks.FailedKey(source.Name), null, 1, 0)
                ];
            }

            var evaluations = new List<FirstResponderEvaluation>(observations.Count);

            foreach (var observation in observations)
            {
                if (!checks.TryGetValue(observation.CheckKey, out var check))
                {
                    continue;
                }

                var threshold = thresholds.For(check);

                evaluations.Add(new FirstResponderEvaluation(check, observation, threshold,
                    threshold.Active &&
                    FirstResponderEvaluator.Matches(check.Comparison, observation.Value, threshold.Value)));
            }

            return new FirstResponderSourceOutcome(source.Name, failed, timedOut, evaluations);
        }
    }
}