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
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Jube.Schema.DoBlocks.Models;
using Jube.Schema.Fold.Comparison.Models;
using Jube.Schema.Fold.Models;
using Jube.Test.Schema.Fold.Live.Models;

namespace Jube.Test.Schema.Fold.Live
{
    public sealed class DifferenceClassifier
    {
        private static readonly Regex monthlyChild = new(@"^(?<parent>.+)_(?<year>20\d{2})(?<month>0[1-9]|1[0-2])$",
            RegexOptions.Compiled, TimeSpan.FromSeconds(5));

        private readonly HashSet<string> datePartitionedParents;
        private readonly HashSet<string> knownStale;

        public DifferenceClassifier(SchemaDescription folded, IEnumerable<DoBlockExclusion> exclusions,
            IEnumerable<string> knownStale)
        {
            var declared = exclusions.Where(e => e is
                {
                    Reason: DoBlockExclusionReason.DateDependentPartitions, PartitionParent: not null
                })
                .Select(e => e.PartitionParent!).ToHashSet();

            datePartitionedParents =
            [
                .. folded.Relations
                    .Where(r => r.PartitionKey != null && declared.Contains(r.Name))
                    .Select(r => r.Schema + "." + r.Name)
            ];

            this.knownStale = [.. knownStale];
        }

        public DifferenceCause Classify(SchemaDifference difference)
        {
            if (difference is { Facet: DifferenceFacet.Extension, Subject: "plpgsql" })
            {
                return DifferenceCause.DatabaseBuiltIn;
            }

            if (difference is { Facet: DifferenceFacet.Relation, Relation: "public.VersionInfo" })
            {
                return DifferenceCause.MigrationRunnerObject;
            }

            if (knownStale.Contains(difference.Key))
            {
                return DifferenceCause.StaleDatabase;
            }

            return IsDatePartitionChild(difference) ? DifferenceCause.DatePartitionChild : DifferenceCause.Unexplained;
        }

        private bool IsDatePartitionChild(SchemaDifference difference)
        {
            if (difference.Facet != DifferenceFacet.Relation || difference.Expected != SchemaDifference.Absent ||
                difference.Actual != "Partition")
            {
                return false;
            }

            var separator = difference.Relation.IndexOf('.', StringComparison.Ordinal);

            var schema = difference.Relation[..separator];
            var match = monthlyChild.Match(difference.Relation[(separator + 1)..]);

            return match.Success && datePartitionedParents.Contains(schema + "." + match.Groups["parent"].Value);
        }
    }
}
