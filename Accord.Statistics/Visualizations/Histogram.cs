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
using Accord.Math;

namespace Accord.Statistics.Visualizations
{
    /// <summary>
    ///     Optimum histogram bin size adjustment rule.
    /// </summary>
    public enum BinAdjustmentRule
    {
        /// <summary>
        ///     Does not attempts to automatically calculate
        ///     an optimum bin width and preserves the current
        ///     histogram organization.
        /// </summary>
        None,

        /// <summary>
        ///     Calculates the optimum bin width as 3.49σN, where σ
        ///     is the sample standard deviation and N is the number
        ///     of samples.
        /// </summary>
        /// <remarks>
        ///     Scott, D. 1979. On optimal and data-based histograms. Biometrika, 66:605-610.
        /// </remarks>
        Scott,

        /// <summary>
        ///     Calculates the optimum bin width as <c>ceiling(log2(N) + 1)</c>
        ///     where N is the number of samples. The rule implicitly bases
        ///     the bin sizes on the range of the data, and can perform poorly
        ///     if n &lt; 30.
        /// </summary>
        Sturges,

        /// <summary>
        ///     Calculates the optimum bin width as the square root of the
        ///     number of samples. This is the same rule used by Microsoft (c)
        ///     Excel and many others.
        /// </summary>
        SquareRoot
    }

    /// <summary>
    ///     Histogram.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         In a more general mathematical sense, a histogram is a mapping Mi
    ///         that counts the number of observations that fall into various
    ///         disjoint categories (known as bins).
    ///     </para>
    ///     <para>
    ///         This class represents a Histogram mapping of Discrete or Continuous
    ///         data. To use it as a discrete mapping, pass a bin size (length) of 1.
    ///         To use it as a continuous mapping, pass any real number instead.
    ///     </para>
    ///     <para>
    ///         Currently, only a constant bin width is supported.
    ///     </para>
    /// </remarks>
    /// <example>
    ///     <code source="Unit Tests\Accord.Tests.Statistics\Visualizations\HistogramTest.cs" region="doc_example1" />
    /// </example>
    [Serializable]
    public class Histogram : ICloneable
    {
        private HistogramBinCollection binCollection;
        private bool cumulative;
        private bool inclusiveUpperBound = true;
        private int? max;
        private double? mean;
        private int? median;
        private int? min;
        private BinAdjustmentRule rule = BinAdjustmentRule.SquareRoot;
        private double? stdDev;
        private string title = "Histogram";
        private long? total;

        private bool uniform;

        /// <summary>
        ///     Constructs an empty histogram
        /// </summary>
        public Histogram()
            : this(new int[0])
        {
        }

        /// <summary>
        ///     Constructs an empty histogram
        /// </summary>
        /// <param name="values">The values to be binned in the histogram.</param>
        [Obsolete("Please use Histogram.FromData instead.")]
        public Histogram(double[] values)
        {
            Compute(values);
        }

        /// <summary>
        ///     Constructs an empty histogram
        /// </summary>
        /// <param name="values">The values to be binned in the histogram.</param>
        public Histogram(int[] values)
        {
            Values = values;
            Edges = Vector.Ones(values.Length + 1);
            uniform = true;
        }

        /// <summary>
        ///     Gets the Bin values of this Histogram.
        /// </summary>
        /// <param name="index">Bin index.</param>
        /// <returns>The number of hits of the selected bin.</returns>
        public int this[int index]
        {
            get => Values[index];
            set => Values[index] = value;
        }

        /// <summary>
        ///     Gets or sets the title of this histogram. Default value is "Histogram".
        /// </summary>
        public string Title
        {
            get => title;
            set => title = value;
        }

        /// <summary>
        ///     Gets the Bin values for this Histogram.
        /// </summary>
        public int[] Values { get; private set; }

        /// <summary>
        ///     Gets the Range of the values in this Histogram.
        /// </summary>
        public DoubleRange Range => new(Edges[0], Edges[Edges.Length - 1]);

        /// <summary>
        ///     Gets the edges of each bin in this Histogram.
        /// </summary>
        public double[] Edges { get; private set; }

        /// <summary>
        ///     Gets the collection of bins of this Histogram.
        /// </summary>
        public HistogramBinCollection Bins
        {
            get
            {
                if (binCollection == null)
                {
                    var bins = new HistogramBin[Values.Length];
                    for (var i = 0; i < bins.Length; i++)
                    {
                        bins[i] = new HistogramBin(this, i);
                    }

                    binCollection = new HistogramBinCollection(bins);
                }

                return binCollection;
            }
        }

        /// <summary>
        ///     Gets or sets whether this histogram represents a cumulative distribution.
        /// </summary>
        public bool Cumulative
        {
            get => cumulative;
            set => cumulative = value;
        }

        /// <summary>
        ///     Gets or sets the bin size auto adjustment rule
        ///     to be used when computing this histogram from
        ///     new data. Default is <see cref="BinAdjustmentRule.SquareRoot" />.
        /// </summary>
        /// <value>The bin size auto adjustment rule.</value>
        public BinAdjustmentRule AutoAdjustmentRule
        {
            get => rule;
            set => rule = value;
        }

        /// <summary>
        ///     Mean value.
        /// </summary>
        /// <remarks>
        ///     <para>The property allows to retrieve mean value of the histogram.</para>
        /// </remarks>
        public double Mean
        {
            get
            {
                if (mean == null)
                {
                    if (uniform)
                    {
                        mean = Values.HistogramMean();
                    }
                    else
                    {
                        mean = midpointMean();
                    }
                }

                return mean.Value;
            }
        }

        /// <summary>
        ///     Standard deviation.
        /// </summary>
        /// <remarks>
        ///     <para>The property allows to retrieve standard deviation value of the histogram.</para>
        /// </remarks>
        public double StdDev
        {
            get
            {
                if (stdDev == null)
                {
                    if (uniform)
                    {
                        stdDev = Values.HistogramStandardDeviation(Mean);
                    }
                    else
                    {
                        stdDev = midpointStandardDeviation();
                    }
                }

                return stdDev.Value;
            }
        }

        /// <summary>
        ///     Median value.
        /// </summary>
        /// <remarks>
        ///     <para>The property allows to retrieve median value of the histogram.</para>
        /// </remarks>
        public int Median
        {
            get
            {
                median ??= Values.HistogramMedian();

                return median.Value;
            }
        }

        /// <summary>
        ///     Minimum value.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         The property allows to retrieve minimum value of the histogram with non zero
        ///         hits count.
        ///     </para>
        /// </remarks>
        public int Min
        {
            get
            {
                min ??= Values.HistogramMin();

                return min.Value;
            }
        }

        /// <summary>
        ///     Maximum value.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         The property allows to retrieve maximum value of the histogram with non zero
        ///         hits count.
        ///     </para>
        /// </remarks>
        public int Max
        {
            get
            {
                max ??= Values.HistogramMax();

                return max.Value;
            }
        }

        /// <summary>
        ///     Total count of values.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         The property represents total count of values contributed to the histogram, which is
        ///         essentially sum of the <see cref="Values" /> array.
        ///     </para>
        /// </remarks>
        public long TotalCount
        {
            get
            {
                total ??= Values.HistogramSum();

                return total.Value;
            }
        }

        /// <summary>
        ///     Gets or sets a value indicating whether the last bin
        ///     should have an inclusive upper bound. Default is <c>true</c>.
        /// </summary>
        /// <remarks>
        ///     If set to <c>false</c>, the last bin's range will be defined
        ///     as Edge[i] &lt;= x &lt; Edge[i+1]. If set to <c>true</c>, the
        ///     last bin will have an inclusive upper bound and be defined as
        ///     Edge[i] &lt;= x &lt;= Edge[i+1] instead.
        /// </remarks>
        /// <value>
        ///     <c>true</c> if the last bin should have an inclusive upper bound;
        ///     <c>false</c> otherwise.
        /// </value>
        public bool InclusiveUpperBound
        {
            get => inclusiveUpperBound;
            set => inclusiveUpperBound = value;
        }

        /// <summary>
        ///     Creates a new object that is a copy of the current instance.
        /// </summary>
        /// <returns>
        ///     A new object that is a copy of this instance.
        /// </returns>
        public object Clone()
        {
            var clone = new Histogram();
            clone.initialize(Values.Length);

            for (var i = 0; i < clone.Edges.Length; i++)
            {
                clone.Edges[i] = Edges[i];
            }

            for (var i = 0; i < clone.Values.Length; i++)
            {
                clone.Values[i] = Values[i];
            }

            clone.cumulative = cumulative;
            clone.inclusiveUpperBound = inclusiveUpperBound;
            clone.rule = rule;

            return clone;
        }

        /// <summary>
        ///     Initializes the histogram's bins.
        /// </summary>
        private void initialize(int numberOfBins)
        {
            Values = new int[numberOfBins];
            Edges = new double[numberOfBins + 1];
            Update();
        }

        /// <summary>
        ///     Sets the histogram's bin ranges (edges).
        /// </summary>
        private void initialize(double startValue, double width)
        {
            Edges[0] = startValue;
            for (var i = 1; i < Edges.Length; i++)
            {
                Edges[i] = Edges[i - 1] + width;
            }
        }

        private double midpointMean()
        {
            double sum = 0;
            double count = 0;
            for (var i = 0; i < Values.Length; i++)
            {
                sum += Values[i] * (Edges[i] + Edges[i + 1]) / 2.0;
                count += Values[i];
            }

            return count == 0 ? 0 : sum / count;
        }

        private double midpointStandardDeviation()
        {
            var m = Mean;
            double sum = 0;
            double count = 0;
            for (var i = 0; i < Values.Length; i++)
            {
                var d = (Edges[i] + Edges[i + 1]) / 2.0 - m;
                sum += Values[i] * d * d;
                count += Values[i];
            }

            return count == 0 ? 0 : System.Math.Sqrt(sum / count);
        }

        /// <summary>
        ///     Update statistical value of the histogram.
        /// </summary>
        /// <remarks>
        ///     The method recalculates statistical values of the histogram, like mean,
        ///     standard deviation, etc., in the case if histogram's values were changed directly.
        ///     The method should be called only in the case if histogram's values were retrieved
        ///     through <see cref="Values" /> property and updated after that.
        /// </remarks>
        public void Update()
        {
            mean = null;
            stdDev = null;
            median = null;
            min = null;
            max = null;
            total = null;
        }

        /// <summary>
        ///     Get range around median containing specified percentage of values.
        /// </summary>
        /// <param name="percent">Values percentage around median.</param>
        /// <returns>Returns the range which containes specifies percentage of values.</returns>
        /// <remarks>
        ///     <para>
        ///         The method calculates range of stochastic variable, which summary probability
        ///         comprises the specified percentage of histogram's hits.
        ///     </para>
        ///     <para>Sample usage:</para>
        ///     <code>
        /// // create histogram
        /// Histogram histogram = new Histogram( new int[10] { 0, 0, 1, 3, 6, 8, 11, 0, 0, 0 } );
        /// // get 50% range
        /// IntRange range = histogram.GetRange( 0.5 );
        /// // show the range ([4, 6])
        /// Console.WriteLine( "50% range = [" + range.Min + ", " + range.Max + "]" );
        /// </code>
        /// </remarks>
        public IntRange GetRange(double percent)
        {
            return Values.GetHistogramRange(percent);
        }

        /// <summary>
        ///     Computes (populates) an Histogram mapping with values from a sample.
        /// </summary>
        /// <param name="values">The values to be binned in the histogram.</param>
        /// <param name="binWidth">The desired width for the histogram's bins.</param>
        public void Compute(double[] values, double binWidth)
        {
            ArgumentNullException.ThrowIfNull(values);

            if (binWidth <= 0.0)
            {
                throw new ArgumentOutOfRangeException(nameof(binWidth));
            }

            // Compute values' range
            var range = values.GetRange();

            // Determine number of bins based on the given width
            var numberOfBins = (int)System.Math.Ceiling(range.Length / binWidth);

            // Create bin structure
            initialize(numberOfBins);

            // Create ranges w/ fixed width
            initialize(range.Min, binWidth);

            // Create histogram
            compute(values);
        }

        /// <summary>
        ///     Computes (populates) an Histogram mapping with values from a sample.
        /// </summary>
        /// <param name="values">The values to be binned in the histogram.</param>
        /// <param name="numberOfBins">The desired number of histogram's bins.</param>
        public void Compute(double[] values, int numberOfBins)
        {
            Compute(values, numberOfBins, false);
        }

        /// <summary>
        ///     Computes (populates) an Histogram mapping with values from a sample.
        /// </summary>
        /// <param name="values">The values to be binned in the histogram.</param>
        /// <param name="numberOfBins">The desired number of histogram's bins.</param>
        /// <param name="extraUpperBin">Whether to include an extra upper bin going to infinity.</param>
        public void Compute(double[] values, int numberOfBins, bool extraUpperBin)
        {
            ArgumentNullException.ThrowIfNull(values);

            if (numberOfBins <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(numberOfBins));
            }

            // Compute values' range
            var range = values.GetRange();

            // Determine bin width based on the given number of bins
            var binWidth = range.Length / numberOfBins;

            if (extraUpperBin)
            {
                numberOfBins++;
            }

            // Create bin structure
            initialize(numberOfBins);

            // Create ranges w/ fixed width
            initialize(range.Min, binWidth);

            // Create histogram
            compute(values);
        }

        /// <summary>
        ///     Computes (populates) an Histogram mapping with values from a sample.
        /// </summary>
        /// <param name="values">The values to be binned in the histogram.</param>
        /// <param name="numberOfBins">The desired number of histogram's bins.</param>
        /// <param name="binWidth">The desired width for the histogram's bins.</param>
        public void Compute(double[] values, int numberOfBins, double binWidth)
        {
            ArgumentNullException.ThrowIfNull(values);

            if (numberOfBins <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(numberOfBins));
            }

            if (binWidth <= 0.0)
            {
                throw new ArgumentOutOfRangeException(nameof(binWidth));
            }

            // Compute values' range
            var range = values.GetRange();

            // Create bin structure
            initialize(numberOfBins);

            // Create ranges w/ fixed width
            initialize(range.Min, binWidth);

            // Create histogram
            compute(values);
        }

        /// <summary>
        ///     Computes (populates) an Histogram mapping with values from a sample.
        /// </summary>
        /// <param name="values">The values to be binned in the histogram.</param>
        public void Compute(double[] values)
        {
            // Compute values' range
            var range = values.GetRange();

            // Check if there are no values
            if (values.Length == 0)
            {
                initialize(0);
            }

            // Check if we have a constant value
            else if (range.Length == 0)
            {
                // Yes, we will create a special histogram
                // bin to accommodate those constant values.
                initialize(1);

                Edges[0] = range.Min;
                Edges[1] = range.Max;
            }

            // Check if we have to auto-adjust the histogram
            //  bins according to some selection choice.
            else if (rule != BinAdjustmentRule.None)
            {
                // Yes, we will be recomputing the optimal number of bins
                var numberOfBins = NumberOfBins(values, range, rule);

                // Determine bin width based on the given number of bins
                var binWidth = range.Length / numberOfBins;

                // Create bin structure
                initialize(numberOfBins);

                // Create ranges w/ fixed width
                initialize(range.Min, binWidth);
            }

            // Create histogram
            compute(values);
        }

        /// <summary>
        ///     Actually computes the histogram.
        /// </summary>
        private void compute(double[] values)
        {
            var numberOfBins = Values.Length;
            var scale = new DoubleRange(0, numberOfBins);
            var range = Range;

            if (range.Length == 0)
            {
                if (values.Length > 0)
                {
                    Values[0] = values.Length;
                }

                return;
            }

            // Populate Bins
            foreach (var v in values)
            {
                // Convert the value to the range of histogram
                //  bins to check which bin the value belongs.
                var index = (int)v.Scale(range, scale);

                if (index < numberOfBins)
                {
                    Values[index]++;
                }
                else if (inclusiveUpperBound)
                {
                    Values[numberOfBins - 1]++;
                }
            }


            // If this is a cumulative histogram,
            //  accumulate values in the bins.
            if (cumulative)
            {
                for (var i = 1; i < Values.Length; i++)
                {
                    Values[i] += Values[i - 1];
                }
            }
        }

        /// <summary>
        ///     Computes the optimum number of bins based on a <see cref="BinAdjustmentRule" />.
        /// </summary>
        public static int NumberOfBins(double[] values, DoubleRange range, BinAdjustmentRule rule)
        {
            switch (rule)
            {
                case BinAdjustmentRule.None:
                    return 0;

                case BinAdjustmentRule.Scott:
                    var h = 3.49 * values.StandardDeviation()
                            / System.Math.Pow(values.Length, 1.0 / 3.0);
                    return (int)System.Math.Ceiling(range.Length / h);

                case BinAdjustmentRule.Sturges:
                    return (int)System.Math.Ceiling(System.Math.Log(values.Length, 2));

                case BinAdjustmentRule.SquareRoot:
                    return (int)System.Math.Floor(System.Math.Sqrt(values.Length));

                default:
                    goto case BinAdjustmentRule.SquareRoot;
            }
        }

        /// <summary>
        ///     Integer array implicit conversion.
        /// </summary>
        public static implicit operator int[](Histogram value)
        {
            return value.Values;
        }

        /// <summary>
        ///     Converts this histogram into an integer array representation.
        /// </summary>
        public int[] ToArray()
        {
            return Values;
        }

        /// <summary>
        ///     Creates a histogram of values from a sample.
        /// </summary>
        /// <param name="values">The values to be binned in the histogram.</param>
        /// <returns>A histogram reflecting the distribution of values in the sample.</returns>
        public Histogram FromData(double[] values)
        {
            var hist = new Histogram();
            hist.Compute(values);
            return hist;
        }

        /// <summary>
        ///     Subtracts one histogram from the other, storing
        ///     results in a new histogram, without changing the
        ///     current instance.
        /// </summary>
        /// <param name="histogram">The histogram whose bin values will be subtracted.</param>
        /// <returns>A new <see cref="Histogram" /> containing the result of this operation.</returns>
        public Histogram Subtract(Histogram histogram)
        {
            return Subtract(histogram.Values);
        }

        /// <summary>
        ///     Subtracts one histogram from the other, storing
        ///     results in a new histogram, without changing the
        ///     current instance.
        /// </summary>
        /// <param name="histogram">The histogram whose bin values will be subtracted.</param>
        /// <returns>A new <see cref="Histogram" /> containing the result of this operation.</returns>
        public Histogram Subtract(int[] histogram)
        {
            var clone = Clone() as Histogram;
            for (var i = 0; i < Values.Length; i++)
            {
                clone.Values[i] -= histogram[i];
            }

            return clone;
        }

        /// <summary>
        ///     Adds one histogram from the other, storing
        ///     results in a new histogram, without changing the
        ///     current instance.
        /// </summary>
        /// <param name="histogram">The histogram whose bin values will be added.</param>
        /// <returns>A new <see cref="Histogram" /> containing the result of this operation.</returns>
        public Histogram Add(Histogram histogram)
        {
            return Add(histogram.Values);
        }

        /// <summary>
        ///     Adds one histogram from the other, storing
        ///     results in a new histogram, without changing the
        ///     current instance.
        /// </summary>
        /// <param name="histogram">The histogram whose bin values will be added.</param>
        /// <returns>A new <see cref="Histogram" /> containing the result of this operation.</returns>
        public Histogram Add(int[] histogram)
        {
            var clone = Clone() as Histogram;
            for (var i = 0; i < Values.Length; i++)
            {
                clone.Values[i] += histogram[i];
            }

            return clone;
        }

        /// <summary>
        ///     Multiplies one histogram from the other, storing
        ///     results in a new histogram, without changing the
        ///     current instance.
        /// </summary>
        /// <param name="histogram">The histogram whose bin values will be multiplied.</param>
        /// <returns>A new <see cref="Histogram" /> containing the result of this operation.</returns>
        public Histogram Multiply(int[] histogram)
        {
            var clone = Clone() as Histogram;
            for (var i = 0; i < Values.Length; i++)
            {
                clone.Values[i] *= histogram[i];
            }

            return clone;
        }

        /// <summary>
        ///     Multiplies one histogram from the other, storing
        ///     results in a new histogram, without changing the
        ///     current instance.
        /// </summary>
        /// <param name="value">The value to be multiplied.</param>
        /// <returns>A new <see cref="Histogram" /> containing the result of this operation.</returns>
        public Histogram Multiply(int value)
        {
            var clone = Clone() as Histogram;
            for (var i = 0; i < Values.Length; i++)
            {
                clone.Values[i] *= value;
            }

            return clone;
        }

        /// <summary>
        ///     Adds a value to each histogram bin.
        /// </summary>
        /// <param name="value">The value to be added.</param>
        /// <returns>A new <see cref="Histogram" /> containing the result of this operation.</returns>
        public Histogram Add(int value)
        {
            var clone = Clone() as Histogram;
            for (var i = 0; i < Values.Length; i++)
            {
                clone.Values[i] += value;
            }

            return clone;
        }

        /// <summary>
        ///     Subtracts a value to each histogram bin.
        /// </summary>
        /// <param name="value">The value to be subtracted.</param>
        /// <returns>A new <see cref="Histogram" /> containing the result of this operation.</returns>
        public Histogram Subtract(int value)
        {
            var clone = Clone() as Histogram;
            for (var i = 0; i < Values.Length; i++)
            {
                clone.Values[i] -= value;
            }

            return clone;
        }
    }
}