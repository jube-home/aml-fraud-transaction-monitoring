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
using System.Linq;

namespace Jube.Engine.EntityAnalysisModelInvoke.Replay
{
    public static class ReplayKeptActivation
    {
        public static ReplayKeptContribution Contribution(double archivedElevation, bool ruleStillExists,
            DateTime? ruleChangedDate, DateTime? archivedDate, bool ruleElevates, double ruleElevation)
        {
            if (archivedElevation is not > 0)
            {
                return ReplayKeptContribution.None;
            }

            var unchangedSinceArchived = ruleStillExists && ruleChangedDate.HasValue && archivedDate.HasValue &&
                                         ruleChangedDate.Value <= archivedDate.Value;

            if (!unchangedSinceArchived)
            {
                return ReplayKeptContribution.ArchivedFloor;
            }

            if (!ruleElevates)
            {
                return ReplayKeptContribution.None;
            }

            return ruleElevation <= archivedElevation
                ? ReplayKeptContribution.Rule
                : ReplayKeptContribution.ArchivedFloor;
        }

        public static double Elevation(double archivedElevation, ReplayKeptContribution[] kept,
            double[] ruleElevations, double[] reevaluatedElevations)
        {
            var elevation = 0d;

            for (var i = 0; i < kept.Length; i++)
            {
                elevation = kept[i] switch
                {
                    ReplayKeptContribution.Rule => Math.Max(elevation, ruleElevations[i]),
                    ReplayKeptContribution.ArchivedFloor => Math.Max(elevation, archivedElevation),
                    _ => elevation
                };
            }

            return reevaluatedElevations.Aggregate(elevation, Math.Max);
        }
    }
}