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
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Engine.TrainingData;
using Jube.Engine.TrainingData.Models;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using Xunit;

namespace Jube.Test.Exhaustive
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class ArchiveTrainingMatrixBuilderTests(DatabaseFixture fx)
    {
        private const string RowExpression =
            "jsonb_build_object('payload', jsonb_build_object(), " +
            "'abstraction', jsonb_build_object('A', CASE WHEN g <= 40 THEN 1000 + g ELSE g % 13 END, 'B', g % 7), " +
            "'tag', CASE WHEN g <= 40 THEN jsonb_build_array('Fraud') ELSE '[]'::jsonb END)";

        private readonly LoadModelSeed seed = new(fx);

        private static string ConnectionString =>
            Environment.GetEnvironmentVariable("JubeTestConnectionString")
            ?? Environment.GetEnvironmentVariable("ConnectionString")!;

        private async Task<ArchiveTrainingRequest> SeedAsync()
        {
            var (modelId, tenantId) = await seed.CreateModelAsync();
            await seed.AddChildAsync("EntityAnalysisModelAbstractionRule", modelId, "A");
            await seed.AddChildAsync("EntityAnalysisModelAbstractionRule", modelId, "B");
            await seed.AddChildAsync("EntityAnalysisModelAbstractionRule", modelId, "Empty");
            await seed.AddChildAsync("EntityAnalysisModelTag", modelId, "Fraud");
            await seed.AddRowsAsync("Archive", modelId, 400, RowExpression);

            return new ArchiveTrainingRequest(tenantId, modelId) { ReportConnectionString = ConnectionString };
        }

        [Fact]
        public async Task TaggedRowsBecomeClassOneAndAppearOnceAsync()
        {
            var request = await SeedAsync();
            await using var db = fx.GetDbContext();

            var description = await ArchiveTrainingMatrixBuilder.DescribeAsync(db, request, TestLog.NoOp);
            var matrix = await ArchiveTrainingMatrixBuilder.BuildAsync(db,
                request with { ClassFilterJson = ArchiveTrainingMatrixBuilder.TagFilterJson(["Fraud"]) },
                TestLog.NoOp);

            description.Rows.Should().Be(400);
            description.TagRows["Fraud"].Should().Be(40);
            matrix.FromAnomaly.Should().BeFalse();
            matrix.Rows.Should().HaveCount(400);
            matrix.Labels.Sum().Should().Be(40);
            matrix.ClassRows.Should().Be(40);
            matrix.VariableNames.Should().Equal("Abstraction.A", "Abstraction.B");
            matrix.SeparatingAlone.Should().Equal("Abstraction.A");
            matrix.NeverVarying.Should().Equal("Abstraction.Empty");
        }

        [Fact]
        public async Task WithNoClassFilterTheAnomalyRunLabelsRowsAsync()
        {
            var request = await SeedAsync();
            await using var db = fx.GetDbContext();

            var matrix = await ArchiveTrainingMatrixBuilder.BuildAsync(db,
                request with { Exclude = ["Abstraction.B"] }, TestLog.NoOp);

            matrix.FromAnomaly.Should().BeTrue();
            matrix.Rows.Should().HaveCount(400);
            matrix.VariableNames.Should().Equal("Abstraction.A");
            matrix.ClassRows.Should().BeInRange(1, 399);
        }
    }
}
