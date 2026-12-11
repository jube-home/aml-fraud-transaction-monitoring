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

using FluentAssertions;
using Jube.Dto.Repository.CaseWorkflow;
using Jube.Dto.Repository.CaseWorkflowChecklistItem;
using Jube.Dto.Repository.CaseWorkflowStatus;
using Jube.Dto.Repository.GraphRegistry;
using Jube.Dto.Repository.GraphRegistryEdge;
using Jube.Service.Repository.CaseWorkflow;
using Jube.Service.Repository.CaseWorkflowChecklistItem;
using Jube.Service.Repository.CaseWorkflowStatus;
using Jube.Service.Repository.GraphRegistry;
using Jube.Service.Repository.GraphRegistryEdge;
using Xunit;
using Poco = Jube.Data.Poco;

namespace Jube.Test.Service.Repository
{
    [Trait("Category", "Unit")]
    public sealed class DurationMapperTests
    {
        [Fact]
        public void TheWorkflowPairSetsTheKeptColumnsAndASentKeptValueDoesNotSurvive()
        {
            var poco = CaseWorkflowMapper.ToPoco(new CaseWorkflowDto
            {
                FirstViewTargetInterval = "h", FirstViewTargetValue = 2, FirstViewTargetMinutes = 7,
                OwnershipTargetMinutes = 7,
                ResolutionTargetInterval = "d", ResolutionTargetValue = 3,
                RiskDeadlineLaneInterval = "m", RiskDeadlineLaneValue = 2,
                RiskKeyHistoryHalfLifeInterval = "h", RiskKeyHistoryHalfLifeValue = 12
            });

            poco.FirstViewTargetMinutes.Should().Be(120);
            poco.FirstViewTargetInterval.Should().Be("h");
            poco.FirstViewTargetValue.Should().Be(2);
            poco.OwnershipTargetMinutes.Should().BeNull();
            poco.ResolutionTargetMinutes.Should().Be(4320);
            poco.RiskDeadlineLaneDays.Should().Be(60);
            poco.RiskKeyHistoryHalfLifeDays.Should().Be(0.5);
        }

        [Fact]
        public void ARowWithOnlyTheKeptColumnsReadsBackWithADerivedPair()
        {
            var dto = CaseWorkflowMapper.ToDto(new Poco.CaseWorkflow
            {
                FirstViewTargetMinutes = 90, ResolutionTargetMinutes = 4320, RiskKeyHistoryHalfLifeDays = 0.5
            });

            dto.FirstViewTargetInterval.Should().Be("n");
            dto.FirstViewTargetValue.Should().Be(90);
            dto.FirstViewTargetMinutes.Should().Be(90);
            dto.ResolutionTargetInterval.Should().Be("d");
            dto.ResolutionTargetValue.Should().Be(3);
            dto.OwnershipTargetValue.Should().BeNull();
            dto.RiskKeyHistoryHalfLifeInterval.Should().Be("h");
            dto.RiskKeyHistoryHalfLifeValue.Should().Be(12);
        }

        [Fact]
        public void AStoredPairIsTheTruthOnRead()
        {
            var dto = CaseWorkflowStatusMapper.ToDto(new Poco.CaseWorkflowStatus
            {
                MaxDwellMinutes = 1440, MaxDwellInterval = "h", MaxDwellValue = 24
            });

            dto.MaxDwellInterval.Should().Be("h");
            dto.MaxDwellValue.Should().Be(24);
        }

        [Fact]
        public void TheStatusAndChecklistPairsSetMinutes()
        {
            CaseWorkflowStatusMapper
                .ToPoco(new CaseWorkflowStatusDto { MaxDwellInterval = "d", MaxDwellValue = 2 })
                .MaxDwellMinutes.Should().Be(2880);
            CaseWorkflowStatusMapper.ToPoco(new CaseWorkflowStatusDto { MaxDwellMinutes = 5 })
                .MaxDwellMinutes.Should().BeNull();
            CaseWorkflowChecklistItemMapper
                .ToPoco(new CaseWorkflowChecklistItemDto { SlaInterval = "h", SlaValue = 1 })
                .SlaMinutes.Should().Be(60);
            CaseWorkflowChecklistItemMapper.ToDto(new Poco.CaseWorkflowChecklistItem { SlaMinutes = 60 })
                .SlaInterval.Should().Be("h");
        }

        [Fact]
        public void TheGraphMembersKeepTheirDefaultsWhenNothingIsStored()
        {
            GraphRegistryMapper.ToPoco(new GraphRegistryDto()).DefaultWindowDays.Should().Be(30);
            GraphRegistryMapper.ToPoco(new GraphRegistryDto { DefaultWindowInterval = "y", DefaultWindowValue = 1 })
                .DefaultWindowDays.Should().Be(365);
            GraphRegistryMapper.ToDto(new Poco.GraphRegistry()).DefaultWindowValue.Should().Be(30);
            GraphRegistryEdgeMapper.ToPoco(new GraphRegistryEdgeDto { HalfLifeInterval = "m", HalfLifeValue = 3 })
                .HalfLifeDays.Should().Be(90);
            GraphRegistryEdgeMapper.ToDto(new Poco.GraphRegistryEdge { HalfLifeDays = 180 })!
                .HalfLifeValue.Should().Be(180);
        }
    }
}
