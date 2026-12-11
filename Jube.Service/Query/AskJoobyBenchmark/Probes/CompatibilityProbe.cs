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


using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using Jube.Dto.Options;
using Jube.Service.Query.AskJoobyBenchmark.Probes.Interfaces;
using Jube.Service.Query.AskJoobyBenchmark.Probes.Models;

namespace Jube.Service.Query.AskJoobyBenchmark.Probes
{
    public abstract class CompatibilityProbe : ICompatibilityProbe
    {
        public abstract AskJoobyCompatibilityProbe Id { get; }

        public abstract bool Blocking { get; }

        protected virtual AskJoobyProbeOutcome OnError => AskJoobyProbeOutcome.Errored;

        public async Task<ProbeResult> RunAsync(ProbeContext context, CancellationToken token)
        {
            var inputBefore = context.Tokens.Input;
            var outputBefore = context.Tokens.Output;
            var watch = Stopwatch.StartNew();

            ProbeResult result;

            try
            {
                result = await ExecuteAsync(context, token).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                var classified = ProviderErrorClassifier.Classify(ex, true);

                result = new ProbeResult(OnError, HttpStatus: classified.HttpStatus);
            }

            return result with
            {
                DurationMs = watch.ElapsedMilliseconds,
                InputTokens = context.Tokens.Input - inputBefore,
                OutputTokens = context.Tokens.Output - outputBefore
            };
        }

        protected abstract Task<ProbeResult> ExecuteAsync(ProbeContext context, CancellationToken token);

        protected static ProbeResult Of(AskJoobyProbeOutcome outcome, int? observedId = null,
            double? observedValue = null, string? sample = null)
        {
            return new ProbeResult(outcome, observedId, observedValue, null, sample);
        }
    }
}
