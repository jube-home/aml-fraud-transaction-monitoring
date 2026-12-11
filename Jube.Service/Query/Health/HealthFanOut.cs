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
using Jube.Service.Query.FirstResponder;
using Jube.Service.Query.FirstResponder.Interfaces;
using Jube.Service.Query.FirstResponder.Models;
using log4net;

namespace Jube.Service.Query.Health
{
    public static class HealthFanOut
    {
        public static async Task<IReadOnlyList<FirstResponderSourceOutcome>> RunAsync(
            IReadOnlyList<IFirstResponderCheckSource> sources, Func<DbContext> contextFactory,
            FirstResponderWindow window, FirstResponderThresholdSet thresholds, TimeSpan sourceTimeout,
            SemaphoreSlim slots, ILog log, CancellationToken deadline, CancellationToken stopping)
        {
            var evaluator = new FirstResponderSourceEvaluator(log);

            return await Task.WhenAll(sources.Select(source => RunSourceAsync(source, evaluator, contextFactory,
                window, thresholds, sourceTimeout, slots, log, deadline, stopping))).ConfigureAwait(false);
        }

        private static async Task<FirstResponderSourceOutcome> RunSourceAsync(IFirstResponderCheckSource source,
            FirstResponderSourceEvaluator evaluator, Func<DbContext> contextFactory, FirstResponderWindow window,
            FirstResponderThresholdSet thresholds, TimeSpan sourceTimeout, SemaphoreSlim slots, ILog log,
            CancellationToken deadline, CancellationToken stopping)
        {
            try
            {
                await slots.WaitAsync(deadline).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (!stopping.IsCancellationRequested)
            {
                return new FirstResponderSourceOutcome(source.Name, true, true, []);
            }

            try
            {
                await using var dbContext = contextFactory();
                dbContext.CommandTimeout = Math.Max(1, (int)Math.Ceiling(sourceTimeout.TotalSeconds));

                return await evaluator.EvaluateAsync(source, dbContext, window, thresholds, sourceTimeout, "health",
                    deadline).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (!stopping.IsCancellationRequested)
            {
                return new FirstResponderSourceOutcome(source.Name, true, true, []);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.Error($"HealthFanOut: the {source.Name} checks could not be read.", ex);

                return new FirstResponderSourceOutcome(source.Name, true, false, []);
            }
            finally
            {
                slots.Release();
            }
        }
    }
}
