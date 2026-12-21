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
using System.Threading;
using System.Threading.Tasks;
using Jube.Data.Query.GetPostgresSchemaDescriptionQuery;
using Jube.Schema.DoBlocks;
using Jube.Schema.Fold;
using Jube.Schema.Fold.Catalogue;
using Jube.Schema.Fold.Catalogue.Models;
using Jube.Schema.Fold.Comparison;
using Jube.Schema.Recording.Models;
using Jube.Test.Schema.Fold.Live;
using Jube.Test.Schema.Guard.Models;

namespace Jube.Test.Schema.Guard
{
    public static class SchemaGuard
    {
        public static readonly string[] KnownStale =
        [
            "Column|public.EnvironmentSetting|Hidden",
            "RelationComment|public.EnvironmentSetting|",
            "ColumnComment|public.EnvironmentSetting|Value",
            "ColumnComment|public.EnvironmentSetting|OverrideValue"
        ];

        public static string ConnectionString()
        {
            return Environment.GetEnvironmentVariable("JubeTestConnectionString")
                   ?? Environment.GetEnvironmentVariable("ConnectionString")
                   ??
                   "Host=localhost;Port=5432;Database=postgres;Username=postgres;Password=SuperSecretPasswordToChangeForPg;";
        }

        public static bool RunsInContinuousIntegration()
        {
            return string.Equals(Environment.GetEnvironmentVariable("CI"), "true", StringComparison.OrdinalIgnoreCase);
        }

        public static async Task<GuardRun> RunAsync(IReadOnlyList<RecordedMigration> recorded, bool allowStale,
            Func<CatalogueSnapshot, CatalogueSnapshot>? doctor, CancellationToken cancellationToken)
        {
            var query = new GetPostgresSchemaDescriptionQuery(ConnectionString());
            var applied = await query.ReadAppliedVersionsAsync(cancellationToken);
            var snapshot = CatalogueSnapshotMapper.Map(await query.ExecuteAsync(cancellationToken));
            var appliedSet = applied.ToHashSet();
            var folded = SchemaFolding.Fold(recorded, appliedSet.Contains, cancellationToken);
            var known = folded.Schemas.ToHashSet();

            snapshot = snapshot with
            {
                Schemas = [.. snapshot.Schemas.Where(known.Contains)],
                Relations = [.. snapshot.Relations.Where(r => known.Contains(r.Schema))],
                Columns = [.. snapshot.Columns.Where(c => known.Contains(c.Schema))],
                Constraints = [.. snapshot.Constraints.Where(c => known.Contains(c.Schema))],
                Indexes = [.. snapshot.Indexes.Where(i => known.Contains(i.Schema))]
            };

            if (doctor != null)
            {
                snapshot = doctor(snapshot);
            }

            var live = CatalogueSnapshotFolder.Fold(snapshot);

            if (live.Unhandled.Length > 0)
            {
                throw new InvalidOperationException(
                    "The catalogue is folded through the same fold, so every statement it synthesises must apply: " +
                    string.Join("; ", live.Unhandled.Select(u => u.Detail)));
            }

            var classifier = new DifferenceClassifier(folded, DoBlockExclusions.All, allowStale ? KnownStale : []);

            var classified = SchemaComparer.Compare(folded, live).Select(d => (d, classifier.Classify(d))).ToList();

            return new GuardRun(classified, applied, folded, snapshot);
        }
    }
}