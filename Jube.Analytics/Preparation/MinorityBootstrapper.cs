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

using Jube.Analytics.Bootstrap;
using Jube.Analytics.Preparation.Models;

namespace Jube.Analytics.Preparation
{
    public static class MinorityBootstrapper
    {
        public const string Method = "DVineCopula";

        public static BootstrapResult Sample(double[][] data, double[] labels, int targetPerClass, Random random)
        {
            var positive = Enumerable.Range(0, labels.Length).Where(i => labels[i] > 0.5).ToArray();
            var negative = Enumerable.Range(0, labels.Length).Where(i => labels[i] <= 0.5).ToArray();

            var minorityLabel = positive.Length <= negative.Length ? 1d : 0d;
            var minority = minorityLabel > 0.5 ? positive : negative;
            var variables = data.Length > 0 ? data[0].Length : 0;

            if (variables == 0 || minority.Length >= targetPerClass || minority.Length < 2)
            {
                return new BootstrapResult([], minorityLabel, minority.Length,
                    minority.Length >= targetPerClass ? "NotRequired" : "TooFewRows");
            }

            var columns = Enumerable.Range(0, variables)
                .Select(v => Filled([.. minority.Select(i => data[i][v])]))
                .ToArray();

            double[][] synthetic;

            try
            {
                var vine = DVineCopula.Fit(columns);
                synthetic = vine.Sample(targetPerClass - minority.Length, new Random(random.Next()));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                return new BootstrapResult([], minorityLabel, minority.Length, "FitFailed", ex);
            }

            return synthetic.Any(row => row.Any(value => !double.IsFinite(value)))
                ? new BootstrapResult([], minorityLabel, minority.Length, "NonFinite")
                : new BootstrapResult(synthetic, minorityLabel, minority.Length, string.Empty);
        }

        private static double[] Filled(double[] column)
        {
            var finite = column.Where(double.IsFinite).ToArray();

            if (finite.Length == column.Length)
            {
                return column;
            }

            var fill = finite.Length > 0 ? finite.Average() : 0d;

            return [.. column.Select(value => double.IsFinite(value) ? value : fill)];
        }
    }
}
