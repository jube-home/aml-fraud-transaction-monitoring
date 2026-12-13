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

using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Dto.Repository.VisualisationRegistryDatasource;
using Jube.Service.Agent.Models;
using Jube.Service.Repository.VisualisationRegistryDatasource;
using Jube.Test.Infrastructure.DatabaseFixture;
using Xunit;

namespace Jube.Test.Service.Repository.VisualisationRegistryDatasource
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class VisualisationRegistryDatasourceCheckSqlServiceTests(DatabaseFixture fx)
        : VisualisationRegistryDatasourceServiceTestBase(fx)
    {
        private static VisualisationRegistryDatasourceIntrospectionRequestDto Request(int registryId, string command)
        {
            return new VisualisationRegistryDatasourceIntrospectionRequestDto
            {
                VisualisationRegistryId = registryId,
                Command = command
            };
        }

        [Fact]
        public async Task ACleanSelectIsValidWithNoFindingsAsync()
        {
            var (_, service, registryId) = await ArrangeAsync("CheckClean");

            var result = await service.CheckSqlAsync(Request(registryId, "SELECT 1 AS \"A\""));

            result.Valid.Should().BeTrue(string.Join("; ", result.Findings.Select(f => f.Message)));
            result.Findings.Should().BeEmpty();
        }

        [Fact]
        public async Task ATableThatIsNotPermittedIsAFindingWithACodeAndNeverDatabaseTextAsync()
        {
            var (_, service, registryId) = await ArrangeAsync("CheckUnregistered");

            var result = await service.CheckSqlAsync(Request(registryId,
                "SELECT \"Id\" FROM \"TableThatIsNotPermittedAnywhere\""));

            result.Valid.Should().BeFalse();
            result.Findings.Should().NotBeEmpty();
            result.Findings.Should().OnlyContain(f => f.Code != string.Empty && f.Message != string.Empty);
            result.Findings.Select(f => f.Message).Should()
                .NotContain(m => m.Contains("SQLSTATE") || m.Contains("42P01"));
        }

        [Fact]
        public async Task AStatementThatChangesDataIsNeverValidAsync()
        {
            var (_, service, registryId) = await ArrangeAsync("CheckWrite");

            var result = await service.CheckSqlAsync(Request(registryId, "DELETE FROM \"EntityAnalysisModel\""));

            result.Valid.Should().BeFalse();
            result.Findings.Should().NotBeEmpty();
        }

        [Fact]
        public void TheCheckIsAnIdempotentAgentReadTool()
        {
            var attribute = typeof(VisualisationRegistryDatasourceService)
                .GetMethod(nameof(VisualisationRegistryDatasourceService.CheckSqlAsync))!
                .GetCustomAttribute<ServiceOperationAttribute>()!;

            attribute.Name.Should().Be("VisualisationRegistryDatasourceCheckSql");
            attribute.Kind.Should().Be(OperationKind.Read);
            attribute.Idempotent.Should().BeTrue();
        }
    }
}