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

using Jube.DynamicEnvironment;
using log4net;

namespace Jube.Service.Query.AskJoobyBenchmark.Models
{
    public sealed record BenchmarkLimits(
        int MaxAsks,
        long MaxTokens,
        int MaxRepeats,
        int AskTokenBudget,
        int AskMaxModelCalls,
        int AskTimeoutSeconds,
        int ProbeTimeoutSeconds,
        int ConsecutiveErrorStop,
        int RetryBackoffSeconds,
        int MaxPending,
        double MainPassRateBar)
    {
        public static BenchmarkLimits From(DynamicEnvironment.DynamicEnvironment environment, ILog log)
        {
            var bar = double.TryParse(environment.AppSettings("ModelBenchmarkMainPassRateBar"),
                System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture,
                out var parsed) && parsed is > 0 and <= 1
                ? parsed
                : 0.8;

            return new BenchmarkLimits(Number("ModelBenchmarkMaxAsks", 300),
                DynamicEnvironmentNumber.NonNegative(environment, log, "ModelBenchmarkMaxTokens", 15000000),
                Math.Max(1, Number("ModelBenchmarkMaxRepeats", 3)),
                Math.Max(10000, Number("ModelBenchmarkAskTokenBudget", 1000000)),
                Math.Max(1, Number("ModelBenchmarkAskMaxModelCalls", 40)),
                Math.Max(1, Number("ModelBenchmarkAskTimeoutSeconds", 300)),
                Math.Max(1, Number("ModelBenchmarkProbeTimeoutSeconds", 60)),
                Math.Max(1, Number("ModelBenchmarkConsecutiveErrorStop", 5)),
                Number("ModelBenchmarkRetryBackoffSeconds", 20),
                Math.Max(1, Number("ModelBenchmarkMaxPending", 20)), bar);

            int Number(string name, long fallback)
            {
                return (int)Math.Min(int.MaxValue,
                    DynamicEnvironmentNumber.NonNegative(environment, log, name, fallback));
            }
        }
    }
}