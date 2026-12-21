// Accord.NET Framework (originally)
// http://accord-framework.net
//
// Copyright © César Souza, 2009-2017
// cesarsouza at gmail.com
//
// Relicensed to MIT per the author's own explicit grant made when the
// upstream project was archived (2020-11-19):
// https://github.com/accord-net/framework
// "I am also willing to change the license of any file where I am the
// single author... to MIT so people can reuse individual pieces of code
// more easily." -- Cesar De Souza
//
// Permission is hereby granted, free of charge, to any person obtaining a copy
// of this software and associated documentation files (the "Software"), to deal
// in the Software without restriction, including without limitation the rights
// to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
// copies of the Software, and to permit persons to whom the Software is
// furnished to do so, subject to the following conditions:
//
// The above copyright notice and this permission notice shall be included in
// all copies or substantial portions of the Software.
//
// THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
// IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
// FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
// AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
// LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
// OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN
// THE SOFTWARE.
//

using System;
using System.Collections;
using Accord.Math;
using Accord.Statistics.Distributions;

namespace Accord.Statistics.Models.Markov
{
    /// <summary>
    ///     Internal methods for validation and other shared functions.
    /// </summary>
    internal static class MarkovHelperMethods
    {
        /// <summary>
        ///     Converts a univariate or multivariate array
        ///     of observations into a two-dimensional jagged array.
        /// </summary>
        internal static double[][] convertNoCheck(Array array, int dimension)
        {
            if (array is double[][] multivariate)
            {
                return multivariate;
            }

            return array is double[] univariate
                ? univariate.Split(dimension)
                : throw new ArgumentException("Invalid array argument type.", nameof(array));
        }

        /// <summary>
        ///     Converts a univariate or multivariate array
        ///     of observations into a two-dimensional jagged array.
        /// </summary>
        internal static double[][] checkAndConvert(Array observations, int dimension)
        {
            ArgumentNullException.ThrowIfNull(observations);

            // Test if the observations are multivariate
            {
                if (observations is double[][] multivariate)
                {
                    foreach (var observation in multivariate)
                    {
                        if (observation.Length != dimension)
                        {
                            throw new DimensionMismatchException(nameof(observations),
                                "This model expects observations of length " + dimension);
                        }
                    }

                    return multivariate;
                }

                // Test if the observations are univariate
                if (observations is double[] univariate)
                {
                    if (dimension != 1)
                    {
                        throw new DimensionMismatchException(nameof(observations),
                            "This model expects univariate observations");
                    }

                    return univariate.Split(dimension);
                }
            }

            {
                // Test if the observations are multivariate integers
                if (observations is int[][] multivariate)
                {
                    foreach (var observation in multivariate)
                    {
                        if (observation.Length != dimension)
                        {
                            throw new DimensionMismatchException(nameof(observations),
                                "This model expects observations of length " + dimension);
                        }
                    }

                    return multivariate.ToDouble();
                }

                // Test if the observations are univariate
                if (observations is int[] univariate)
                {
                    if (dimension != 1)
                    {
                        throw new DimensionMismatchException(nameof(observations),
                            "This model expects univariate observations");
                    }

                    return univariate.Split(dimension).ToDouble();
                }
            }

            // else
            throw new ArgumentException("Argument should be either of type " +
                                        "double[] (for univariate observation) or double[][] (for " +
                                        "multivariate observation).", nameof(observations));
        }

        internal static void CheckObservationDimensions<TObservation, TDistribution>(TObservation[][] x,
            HiddenMarkovModel<TDistribution, TObservation> hmm)
            where TDistribution : IFittableDistribution<TObservation>
        {
            var expected = GetObservationDimensions(x);
            var actual = hmm.NumberOfInputs;

            if (actual != expected)
            {
                throw new InvalidOperationException(
                    "The specified emission distributions do not model observations with the same name of dimensions " +
                    $"as the training data. The training data has {expected}-dimensional observations, but the emissions can model up to {actual} dimensions.");
            }
        }

        internal static void checkArgs(int[][] observations, int symbols)
        {
            ArgumentNullException.ThrowIfNull(observations);

            for (var i = 0; i < observations.Length; i++)
            {
                for (var j = 0; j < observations[i].Length; j++)
                {
                    var symbol = observations[i][j];

                    if (symbol < 0 || symbol >= symbols)
                    {
                        const string message = "Observation sequences should only contain symbols that are " +
                                               "greater than or equal to 0, and lesser than the number of symbols passed to " +
                                               "the HiddenMarkovModel. This model is expecting at most {0} symbols.";

                        throw new ArgumentOutOfRangeException(nameof(observations), string.Format(message, symbols));
                    }
                }
            }
        }

        public static int GetObservationDimensions<T>(T[][] x)
        {
            return x[0][0] is IList arr ? arr.Count : 1;
        }
    }
}