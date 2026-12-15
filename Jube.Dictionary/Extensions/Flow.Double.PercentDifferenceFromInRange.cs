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

namespace Jube.Dictionary.Extensions
{
    public static partial class Extensions
    {
        extension(Flow<double> flow)
        {
            [Description(
                "True when: the gap between the two as a percentage of their average size, the same either way round is between the bounds, both included. Decides matched if so; otherwise continues.")]
            public Flow<double> MatchPercentDifferenceFromInRange([Description("The other number.")] double other,
                [Description("The lower bound the calculation is compared with.")]
                double lowerBound,
                [Description("The upper bound the calculation is compared with.")]
                double upperBound)
            {
                return flow.IsDecided
                    ? flow
                    : flow.Apply(FlowKind.Match,
                        FlowPredicates.DoublePercentDifferenceFromInRange(flow.Value, other, lowerBound, upperBound));
            }

            [Description(
                "True when: the gap between the two as a percentage of their average size, the same either way round is between the bounds, both included. Decides rejected if so; otherwise continues.")]
            public Flow<double> RejectPercentDifferenceFromInRange([Description("The other number.")] double other,
                [Description("The lower bound the calculation is compared with.")]
                double lowerBound,
                [Description("The upper bound the calculation is compared with.")]
                double upperBound)
            {
                return flow.IsDecided
                    ? flow
                    : flow.Apply(FlowKind.Reject,
                        FlowPredicates.DoublePercentDifferenceFromInRange(flow.Value, other, lowerBound, upperBound));
            }

            [Description(
                "True when: the gap between the two as a percentage of their average size, the same either way round is between the bounds, both included. Decides broken if so; otherwise continues.")]
            public Flow<double> BreakPercentDifferenceFromInRange([Description("The other number.")] double other,
                [Description("The lower bound the calculation is compared with.")]
                double lowerBound,
                [Description("The upper bound the calculation is compared with.")]
                double upperBound)
            {
                return flow.IsDecided
                    ? flow
                    : flow.Apply(FlowKind.Break,
                        FlowPredicates.DoublePercentDifferenceFromInRange(flow.Value, other, lowerBound, upperBound));
            }

            [Description(
                "True when: the gap between the two as a percentage of their average size, the same either way round is between the bounds, both included. Continues if so; otherwise decides rejected.")]
            public Flow<double> RequirePercentDifferenceFromInRange([Description("The other number.")] double other,
                [Description("The lower bound the calculation is compared with.")]
                double lowerBound,
                [Description("The upper bound the calculation is compared with.")]
                double upperBound)
            {
                return flow.IsDecided
                    ? flow
                    : flow.Apply(FlowKind.Require,
                        FlowPredicates.DoublePercentDifferenceFromInRange(flow.Value, other, lowerBound, upperBound));
            }

            [Description(
                "True when: the gap between the two as a percentage of their average size, the same either way round is between the bounds, both included. Continues if so; otherwise decides broken.")]
            public Flow<double> EnsurePercentDifferenceFromInRange([Description("The other number.")] double other,
                [Description("The lower bound the calculation is compared with.")]
                double lowerBound,
                [Description("The upper bound the calculation is compared with.")]
                double upperBound)
            {
                return flow.IsDecided
                    ? flow
                    : flow.Apply(FlowKind.Ensure,
                        FlowPredicates.DoublePercentDifferenceFromInRange(flow.Value, other, lowerBound, upperBound));
            }
        }

        extension(double value)
        {
            [Description(
                "Begins a pipeline from the value. True when: the gap between the two as a percentage of their average size, the same either way round is between the bounds, both included. Decides matched if so; otherwise continues.")]
            public Flow<double> MatchPercentDifferenceFromInRange([Description("The other number.")] double other,
                [Description("The lower bound the calculation is compared with.")]
                double lowerBound,
                [Description("The upper bound the calculation is compared with.")]
                double upperBound)
            {
                return value.Start().MatchPercentDifferenceFromInRange(other, lowerBound, upperBound);
            }

            [Description(
                "Begins a pipeline from the value. True when: the gap between the two as a percentage of their average size, the same either way round is between the bounds, both included. Decides rejected if so; otherwise continues.")]
            public Flow<double> RejectPercentDifferenceFromInRange([Description("The other number.")] double other,
                [Description("The lower bound the calculation is compared with.")]
                double lowerBound,
                [Description("The upper bound the calculation is compared with.")]
                double upperBound)
            {
                return value.Start().RejectPercentDifferenceFromInRange(other, lowerBound, upperBound);
            }

            [Description(
                "Begins a pipeline from the value. True when: the gap between the two as a percentage of their average size, the same either way round is between the bounds, both included. Decides broken if so; otherwise continues.")]
            public Flow<double> BreakPercentDifferenceFromInRange([Description("The other number.")] double other,
                [Description("The lower bound the calculation is compared with.")]
                double lowerBound,
                [Description("The upper bound the calculation is compared with.")]
                double upperBound)
            {
                return value.Start().BreakPercentDifferenceFromInRange(other, lowerBound, upperBound);
            }

            [Description(
                "Begins a pipeline from the value. True when: the gap between the two as a percentage of their average size, the same either way round is between the bounds, both included. Continues if so; otherwise decides rejected.")]
            public Flow<double> RequirePercentDifferenceFromInRange([Description("The other number.")] double other,
                [Description("The lower bound the calculation is compared with.")]
                double lowerBound,
                [Description("The upper bound the calculation is compared with.")]
                double upperBound)
            {
                return value.Start().RequirePercentDifferenceFromInRange(other, lowerBound, upperBound);
            }

            [Description(
                "Begins a pipeline from the value. True when: the gap between the two as a percentage of their average size, the same either way round is between the bounds, both included. Continues if so; otherwise decides broken.")]
            public Flow<double> EnsurePercentDifferenceFromInRange([Description("The other number.")] double other,
                [Description("The lower bound the calculation is compared with.")]
                double lowerBound,
                [Description("The upper bound the calculation is compared with.")]
                double upperBound)
            {
                return value.Start().EnsurePercentDifferenceFromInRange(other, lowerBound, upperBound);
            }
        }
    }
}