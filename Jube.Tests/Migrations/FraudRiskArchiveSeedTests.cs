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
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Engine.TrainingData;
using Jube.Engine.TrainingData.Models;
using Jube.Migrations.Branches.VueVapor.Helpers;
using Jube.Service.DemoDataset;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB.Async;
using Xunit;

namespace Jube.Test.Migrations
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class FraudRiskArchiveSeedTests(DatabaseFixture fx)
    {
        private static string ConnectionString =>
            Environment.GetEnvironmentVariable("JubeTestConnectionString")
            ?? Environment.GetEnvironmentVariable("ConnectionString")!;

        [Fact]
        public void TheSeedCarriesEveryRowOfTheFraudRiskFile()
        {
            using var stream = typeof(AskJoobyDemoDatasetProvider).Assembly
                .GetManifestResourceStream("Jube.Service.DemoDataset.Mock.csv")!;
            using var reader = new StreamReader(stream);
            var file = reader.ReadToEnd().Split('\n', StringSplitOptions.RemoveEmptyEntries |
                                                      StringSplitOptions.TrimEntries).Skip(1);

#pragma warning disable SYSLIB1045
            var seeded = Regex.Matches(SeedScript.Read("SeedDemonstrationFraudRiskArchive"),
                    @"'([01](?:,-?[0-9.]+){26})'")
                .Select(match => match.Groups[1].Value);
#pragma warning restore SYSLIB1045

            seeded.Should().Equal(file);
        }

        [Fact]
        public async Task TheSeededArchiveTrainsLikeTheFraudRiskFileWithoutOneColumnGivingItAwayAsync()
        {
            await using var db = fx.GetDbContext();
            var model = await db.EntityAnalysisModel
                .Where(w => w.Name == "Detailed Account Financial Transactions" && (w.Deleted == null || w.Deleted == 0))
                .OrderBy(o => o.Id).FirstAsync();
            var request = new ArchiveTrainingRequest(model.TenantRegistryId!.Value, model.Id)
            {
                ClassFilterJson = ArchiveTrainingMatrixBuilder.TagFilterJson(["Fraud"]),
                ReportConnectionString = ConnectionString
            };

            var matrix = await ArchiveTrainingMatrixBuilder.BuildAsync(db, request, TestLog.NoOp);

            matrix.ClassRows.Should().BeInRange(600, 900);
            matrix.VariableNames.Count.Should().BeGreaterThanOrEqualTo(20);
            matrix.SeparatingAlone.Should().BeEmpty();

            var best = Enumerable.Range(0, matrix.VariableNames.Count)
                .Max(column => Math.Abs(AreaUnderCurve(matrix, column) - 0.5) + 0.5);

            best.Should().BeInRange(0.7, 0.9);
        }

        private static double AreaUnderCurve(ArchiveTrainingMatrix matrix, int column)
        {
            var positives = matrix.Rows.Where((_, index) => matrix.Labels[index] > 0).Select(row => row[column])
                .ToArray();
            var negatives = matrix.Rows.Where((_, index) => matrix.Labels[index] <= 0).Select(row => row[column])
                .GroupBy(value => value).OrderBy(group => group.Key)
                .Select(group => (Value: group.Key, Count: group.Count())).ToArray();
            var total = negatives.Sum(group => group.Count);

            return positives.Sum(value => negatives.Sum(group =>
                value > group.Value ? group.Count : value < group.Value ? 0d : group.Count / 2d))
                   / (positives.Length * (double)total);
        }
    }
}
