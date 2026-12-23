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

using Jube.Service.Agent.AdvancedAnalyticsTools.CategoricalAndSurvival.Models;

namespace Jube.Service.Agent.AdvancedAnalyticsTools.CategoricalAndSurvival
{
    internal static class ContingencyMath
    {
        private static void RequireObservedMargins(double[][] table, string[] rowLabels, string[] columnLabels,
            double[] rowTotals, double[] columnTotals)
        {
            for (var i = 0; i < rowTotals.Length; i++)
            {
                if (rowTotals[i] <= 0d)
                {
                    throw new ArgumentException(
                        $"Row {i} ('{rowLabels[i]}') has no observations, so its expected counts are zero. Remove that row and call again.",
                        nameof(table));
                }
            }

            for (var j = 0; j < columnTotals.Length; j++)
            {
                if (columnTotals[j] <= 0d)
                {
                    throw new ArgumentException(
                        $"Column {j} ('{columnLabels[j]}') has no observations, so its expected counts are zero. Remove that column and call again.",
                        nameof(table));
                }
            }
        }

        public static ContingencyAssociationResult Analyse(double[][] table, string[] rowLabels, string[] columnLabels)
        {
            var rows = table.Length;
            var columns = table[0].Length;
            var rowTotals = new double[rows];
            var columnTotals = new double[columns];
            double total = 0;

            for (var i = 0; i < rows; i++)
            {
                for (var j = 0; j < columns; j++)
                {
                    rowTotals[i] += table[i][j];
                    columnTotals[j] += table[i][j];
                    total += table[i][j];
                }
            }

            if (total <= 0d)
            {
                throw new ArgumentException("The table has no observations: every count is zero.", nameof(table));
            }

            RequireObservedMargins(table, rowLabels, columnLabels, rowTotals, columnTotals);

            var expected = new double[rows][];
            var pearson = new double[rows][];
            var adjusted = new double[rows][];
            var contribution = new double[rows][];
            double chi = 0;
            double g2 = 0;
            double yates = 0;
            var smallest = double.MaxValue;
            var below = 0;

            for (var i = 0; i < rows; i++)
            {
                expected[i] = new double[columns];
                pearson[i] = new double[columns];
                adjusted[i] = new double[columns];
                contribution[i] = new double[columns];

                for (var j = 0; j < columns; j++)
                {
                    var e = rowTotals[i] * columnTotals[j] / total;
                    var o = table[i][j];
                    expected[i][j] = e;
                    pearson[i][j] = (o - e) / Math.Sqrt(e);
                    var variance = e * (1d - rowTotals[i] / total) * (1d - columnTotals[j] / total);
                    adjusted[i][j] = variance > 0d ? (o - e) / Math.Sqrt(variance) : 0d;
                    contribution[i][j] = (o - e) * (o - e) / e;
                    chi += contribution[i][j];

                    if (o > 0d)
                    {
                        g2 += 2d * o * Math.Log(o / e);
                    }

                    var corrected = Math.Max(0d, Math.Abs(o - e) - 0.5);
                    yates += corrected * corrected / e;
                    smallest = Math.Min(smallest, e);

                    if (e < 5d)
                    {
                        below++;
                    }
                }
            }

            var df = (rows - 1) * (columns - 1);
            var minimumDimension = Math.Min(rows - 1, columns - 1);
            var phi2 = chi / total;
            double vBias;

            if (total > 1d)
            {
                var phi2Corrected = Math.Max(0d, phi2 - (rows - 1d) * (columns - 1d) / (total - 1d));
                var rowsCorrected = rows - (rows - 1d) * (rows - 1d) / (total - 1d);
                var columnsCorrected = columns - (columns - 1d) * (columns - 1d) / (total - 1d);
                var denominator = Math.Min(rowsCorrected - 1d, columnsCorrected - 1d);
                vBias = denominator > 0d ? Math.Sqrt(phi2Corrected / denominator) : double.NaN;
            }
            else
            {
                vBias = double.NaN;
            }

            var v = Math.Sqrt(phi2 / minimumDimension);
            var signedPhi = double.NaN;
            var yatesPValue = double.NaN;
            var yatesStatistic = double.NaN;

            if (rows == 2 && columns == 2)
            {
                var a = table[0][0];
                var b = table[0][1];
                var c = table[1][0];
                var d = table[1][1];

                signedPhi = (a * d - b * c) /
                            Math.Sqrt(rowTotals[0] * rowTotals[1] * columnTotals[0] * columnTotals[1]);

                yatesStatistic = yates;
                yatesPValue = CategoricalLibrary.ChiSquareSurvival(yates, 1);
            }

            var cells = rows * columns;
            var fraction = below / (double)cells;
            var warnings = new List<string>();

            if (fraction > 0.2 || smallest < 1d)
            {
                warnings.Add(
                    "More than 20 percent of cells have an expected count below 5 or one is below 1, so the chi-square approximation is unreliable; merge sparse categories or use an exact test.");
            }

            if (total < 20d)
            {
                warnings.Add("Fewer than 20 observations in total; treat every p-value as indicative only.");
            }

            return new ContingencyAssociationResult
            {
                RowLabels = rowLabels,
                ColumnLabels = columnLabels,
                Total = total,
                RowTotals = rowTotals,
                ColumnTotals = columnTotals,
                Expected = expected,
                PearsonResiduals = pearson,
                AdjustedResiduals = adjusted,
                CellChiSquare = contribution,
                ChiSquare = chi,
                DegreesOfFreedom = df,
                PValue = CategoricalLibrary.ChiSquareSurvival(chi, df),
                LikelihoodRatioChiSquare = g2,
                LikelihoodRatioPValue = CategoricalLibrary.ChiSquareSurvival(g2, df),
                YatesChiSquare = yatesStatistic,
                YatesPValue = yatesPValue,
                CramersV = v,
                CramersVBiasCorrected = vBias,
                Phi = Math.Sqrt(phi2),
                SignedPhi = signedPhi,
                ContingencyCoefficient = Math.Sqrt(chi / (chi + total)),
                TschuprowT = Math.Sqrt(phi2 / Math.Sqrt((rows - 1d) * (columns - 1d))),
                EffectSizeLabel = EffectSize(v, minimumDimension),
                SmallestExpectedCount = smallest,
                FractionOfCellsExpectedBelowFive = fraction,
                Warnings = [.. warnings]
            };
        }

        private static string EffectSize(double v, int minimumDimension)
        {
            double small;
            double medium;
            double large;

            switch (minimumDimension)
            {
                case <= 1:
                    small = 0.1;
                    medium = 0.3;
                    large = 0.5;
                    break;
                case 2:
                    small = 0.07;
                    medium = 0.21;
                    large = 0.35;
                    break;
                default:
                    small = 0.06;
                    medium = 0.17;
                    large = 0.29;
                    break;
            }

            if (v < small)
            {
                return "negligible";
            }

            if (v < medium)
            {
                return "small";
            }

            return v < large ? "medium" : "large";
        }

        private static (double[] Maxima, int[] MaxIndex) RowMaxima(double[][] table, int rows, int columns)
        {
            var rowMaxima = new double[rows];
            var rowMaxColumn = new int[rows];

            for (var i = 0; i < rows; i++)
            {
                for (var j = 0; j < columns; j++)
                {
                    if (j != 0 && (table[i][j] > rowMaxima[i]) is false)
                    {
                        continue;
                    }

                    rowMaxima[i] = table[i][j];
                    rowMaxColumn[i] = j;
                }
            }

            return (rowMaxima, rowMaxColumn);
        }

        private static (double[] Maxima, int[] MaxIndex) ColumnMaxima(double[][] table, int rows, int columns)
        {
            var columnMaxima = new double[columns];
            var columnMaxRow = new int[columns];

            for (var j = 0; j < columns; j++)
            {
                for (var i = 0; i < rows; i++)
                {
                    if (i != 0 && (table[i][j] > columnMaxima[j]) is false)
                    {
                        continue;
                    }

                    columnMaxima[j] = table[i][j];
                    columnMaxRow[j] = i;
                }
            }

            return (columnMaxima, columnMaxRow);
        }

        private static (double Total, int Index) LargestTotal(double[] totals)
        {
            var maxTotal = 0d;
            var maxIndex = 0;

            for (var k = 0; k < totals.Length; k++)
            {
                if ((totals[k] > maxTotal) is false)
                {
                    continue;
                }

                maxTotal = totals[k];
                maxIndex = k;
            }

            return (maxTotal, maxIndex);
        }

        private static (double Lambda, double StandardError) LambdaGiven(double n, double sumMax, double maxTotal,
            double sumMaxInModal)
        {
            var denominator = n - maxTotal;

            if (denominator <= 0d)
            {
                return (double.NaN, double.NaN);
            }

            return ((sumMax - maxTotal) / denominator, Math.Sqrt(Math.Max(0d,
                (n - sumMax) * (sumMax + maxTotal - 2d * sumMaxInModal) /
                Math.Pow(denominator, 3))));
        }

        public static GoodmanKruskalLambdaResult Lambda(double[][] table)
        {
            var rows = table.Length;
            var columns = table[0].Length;
            var rowTotals = new double[rows];
            var columnTotals = new double[columns];
            double n = 0;

            for (var i = 0; i < rows; i++)
            {
                for (var j = 0; j < columns; j++)
                {
                    rowTotals[i] += table[i][j];
                    columnTotals[j] += table[i][j];
                    n += table[i][j];
                }
            }

            if (n <= 0d)
            {
                throw new ArgumentException("The table has no observations: every count is zero.", nameof(table));
            }

            var (rowMaxima, rowMaxColumn) = RowMaxima(table, rows, columns);
            var (columnMaxima, columnMaxRow) = ColumnMaxima(table, rows, columns);
            var (maxColumnTotal, maxColumnIndex) = LargestTotal(columnTotals);
            var (maxRowTotal, maxRowIndex) = LargestTotal(rowTotals);

            var sumRowMax = 0d;
            var sumRowMaxInModal = 0d;

            for (var i = 0; i < rows; i++)
            {
                sumRowMax += rowMaxima[i];

                if (rowMaxColumn[i] == maxColumnIndex)
                {
                    sumRowMaxInModal += rowMaxima[i];
                }
            }

            var sumColumnMax = 0d;
            var sumColumnMaxInModal = 0d;

            for (var j = 0; j < columns; j++)
            {
                sumColumnMax += columnMaxima[j];

                if (columnMaxRow[j] == maxRowIndex)
                {
                    sumColumnMaxInModal += columnMaxima[j];
                }
            }

            var (columnGivenRow, columnGivenRowSe) =
                LambdaGiven(n, sumRowMax, maxColumnTotal, sumRowMaxInModal);
            var (rowGivenColumn, rowGivenColumnSe) =
                LambdaGiven(n, sumColumnMax, maxRowTotal, sumColumnMaxInModal);

            var symmetricDenominator = 2d * n - maxRowTotal - maxColumnTotal;

            var symmetric = symmetricDenominator <= 0d
                ? double.NaN
                : (sumRowMax + sumColumnMax - maxRowTotal - maxColumnTotal) / symmetricDenominator;

            return new GoodmanKruskalLambdaResult
            {
                LambdaColumnGivenRow = columnGivenRow,
                StandardErrorColumnGivenRow = columnGivenRowSe,
                LambdaRowGivenColumn = rowGivenColumn,
                StandardErrorRowGivenColumn = rowGivenColumnSe,
                LambdaSymmetric = symmetric,
                Total = n
            };
        }

        private static (double TiedRow, double TiedColumn) TiedPairs(double[][] table, int rows, int columns,
            double[] rowTotals, double[] columnTotals)
        {
            double tiedRow = 0;
            double tiedColumn = 0;

            for (var i = 0; i < rows; i++)
            {
                tiedRow += (rowTotals[i] * rowTotals[i] - SumOfSquares(table[i])) / 2d;
            }

            for (var j = 0; j < columns; j++)
            {
                double squares = 0;

                for (var i = 0; i < rows; i++)
                {
                    squares += table[i][j] * table[i][j];
                }

                tiedColumn += (columnTotals[j] * columnTotals[j] - squares) / 2d;
            }

            return (tiedRow, tiedColumn);
        }

        private static double GammaStandardError(double[][] table, int rows, int columns, double[,] concordantCells,
            double[,] discordantCells, double doubleConcordant, double doubleDiscordant)
        {
            double sum = 0;

            for (var i = 0; i < rows; i++)
            {
                for (var j = 0; j < columns; j++)
                {
                    var term = doubleDiscordant * concordantCells[i, j] - doubleConcordant * discordantCells[i, j];
                    sum += table[i][j] * term * term;
                }
            }

            return 4d * Math.Sqrt(sum) / Math.Pow(doubleConcordant + doubleDiscordant, 2d);
        }

        public static OrdinalAssociationResult Ordinal(double[][] table, double level)
        {
            var rows = table.Length;
            var columns = table[0].Length;
            double n = 0;
            var rowTotals = new double[rows];
            var columnTotals = new double[columns];

            for (var i = 0; i < rows; i++)
            {
                for (var j = 0; j < columns; j++)
                {
                    n += table[i][j];
                    rowTotals[i] += table[i][j];
                    columnTotals[j] += table[i][j];
                }
            }

            if (n < 2d)
            {
                throw new ArgumentException("At least two observations are needed to form pairs.", nameof(table));
            }

            var concordantCells = new double[rows, columns];
            var discordantCells = new double[rows, columns];
            double doubleConcordant = 0;
            double doubleDiscordant = 0;

            for (var i = 0; i < rows; i++)
            {
                for (var j = 0; j < columns; j++)
                {
                    double a = 0;
                    double d = 0;

                    for (var k = 0; k < rows; k++)
                    {
                        for (var l = 0; l < columns; l++)
                        {
                            if ((k < i && l < j) || (k > i && l > j))
                            {
                                a += table[k][l];
                            }
                            else if ((k < i && l > j) || (k > i && l < j))
                            {
                                d += table[k][l];
                            }
                        }
                    }

                    concordantCells[i, j] = a;
                    discordantCells[i, j] = d;
                    doubleConcordant += table[i][j] * a;
                    doubleDiscordant += table[i][j] * d;
                }
            }

            var p = doubleConcordant / 2d;
            var q = doubleDiscordant / 2d;

            var (tiedRow, tiedColumn) = TiedPairs(table, rows, columns, rowTotals, columnTotals);

            var gamma = p + q > 0d ? (p - q) / (p + q) : double.NaN;
            var gammaSe = p + q > 0d
                ? GammaStandardError(table, rows, columns, concordantCells, discordantCells, doubleConcordant,
                    doubleDiscordant)
                : double.NaN;

            var z = CategoricalGuards.TwoSidedZ(level);
            var tauBDenominator = Math.Sqrt((p + q + tiedRow) * (p + q + tiedColumn));
            var minimumDimension = Math.Min(rows, columns);

            return new OrdinalAssociationResult
            {
                ConcordantPairs = p,
                DiscordantPairs = q,
                PairsTiedOnRowOnly = tiedRow,
                PairsTiedOnColumnOnly = tiedColumn,
                Gamma = gamma,
                GammaStandardError = gammaSe,
                GammaLower = Math.Max(-1d, gamma - z * gammaSe),
                GammaUpper = Math.Min(1d, gamma + z * gammaSe),
                KendallTauB = tauBDenominator > 0d ? (p - q) / tauBDenominator : double.NaN,
                StuartTauC = 2d * minimumDimension * (p - q) / (n * n * (minimumDimension - 1d)),
                SomersDColumnDependent = p + q + tiedColumn > 0d ? (p - q) / (p + q + tiedColumn) : double.NaN,
                SomersDRowDependent = p + q + tiedRow > 0d ? (p - q) / (p + q + tiedRow) : double.NaN,
                SomersDSymmetric = p + q + (tiedRow + tiedColumn) / 2d > 0d
                    ? (p - q) / (p + q + (tiedRow + tiedColumn) / 2d)
                    : double.NaN
            };
        }

        private static double SumOfSquares(double[] values)
        {
            return values.Aggregate(0d, (sum, v) => sum + v * v);
        }

        public static InformationTheoryAssociationResult InformationTheory(double[][] table, bool useBits)
        {
            var rows = table.Length;
            var columns = table[0].Length;
            double n = 0;
            var rowTotals = new double[rows];
            var columnTotals = new double[columns];

            for (var i = 0; i < rows; i++)
            {
                for (var j = 0; j < columns; j++)
                {
                    n += table[i][j];
                    rowTotals[i] += table[i][j];
                    columnTotals[j] += table[i][j];
                }
            }

            if (n <= 0d)
            {
                throw new ArgumentException("The table has no observations: every count is zero.", nameof(table));
            }

            var scale = useBits ? 1d / Math.Log(2d) : 1d;
            double hRow = 0;
            double hColumn = 0;
            double hJoint = 0;

            hRow = rowTotals.Where(r => r > 0d).Aggregate(hRow, (current, r) => current - r / n * Math.Log(r / n));

            hColumn = columnTotals.Where(c => c > 0d)
                .Aggregate(hColumn, (current, c) => current - c / n * Math.Log(c / n));

            for (var i = 0; i < rows; i++)
            {
                for (var j = 0; j < columns; j++)
                {
                    if (table[i][j] > 0d)
                    {
                        hJoint -= table[i][j] / n * Math.Log(table[i][j] / n);
                    }
                }
            }

            hRow *= scale;
            hColumn *= scale;
            hJoint *= scale;
            var mi = Math.Max(0d, hRow + hColumn - hJoint);

            return new InformationTheoryAssociationResult
            {
                RowEntropy = hRow,
                ColumnEntropy = hColumn,
                JointEntropy = hJoint,
                MutualInformation = mi,
                NormalisedMutualInformation = hRow > 0d && hColumn > 0d ? mi / Math.Sqrt(hRow * hColumn) : double.NaN,
                UncertaintyCoefficientRowGivenColumn = hRow > 0d ? mi / hRow : double.NaN,
                UncertaintyCoefficientColumnGivenRow = hColumn > 0d ? mi / hColumn : double.NaN,
                UncertaintyCoefficientSymmetric = hRow + hColumn > 0d ? 2d * mi / (hRow + hColumn) : double.NaN,
                Unit = useBits ? "bits" : "nats"
            };
        }
    }
}