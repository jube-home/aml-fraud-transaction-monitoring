/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

using System.Linq;
using FluentAssertions;
using Jube.Dto.Options;
using Jube.Service.Repository.DefaultProvision;
using Xunit;

namespace Jube.Test.DefaultTemplates.Provision
{
    [Trait("Category", "Unit")]
    public sealed class DefaultProvisionAreasTests
    {
        [Fact]
        public void AllFourAreasAreRegisteredAndNoneIsListedAsPending()
        {
            DefaultProvisionAreas.RegisteredAreas.Should().Equal(DefaultArea.Visualisation, DefaultArea.Process,
                DefaultArea.Role, DefaultArea.WorkingCalendar);
            DefaultProvisionAreas.NotYetRegistered.Should().BeEmpty();
        }

        [Fact]
        public void EveryAreaOfTheEnumIsRegisteredOrPendingExactlyOnce()
        {
            var all = DefaultProvisionAreas.RegisteredAreas.Concat(DefaultProvisionAreas.NotYetRegistered).ToList();

            all.Should().OnlyHaveUniqueItems();
            all.Should().BeEquivalentTo(System.Enum.GetValues<DefaultArea>());
        }

        [Fact]
        public void TheEnumNumbersAreTheOnesTheWireAndTheAgentsDocument()
        {
            ((int)DefaultArea.Visualisation).Should().Be(1);
            ((int)DefaultArea.Process).Should().Be(2);
            ((int)DefaultArea.Role).Should().Be(3);
            ((int)DefaultArea.WorkingCalendar).Should().Be(4);
        }

        [Fact]
        public void TheVisualisationAreaNeedsPermissionNinetyThreeToProvisionAndAlsoReadsTheVisualisationPermissions()
        {
            var area = DefaultProvisionAreas.Find(1)!;

            area.ProvisionPermissions.Should().Equal(93);
            area.ReadPermissions.Should().Equal(28, 31);
            area.ChangeArea.Should().Be("VisualisationRegistry");
            DefaultProvisionAreas.ProvisionPermissions.Should().Equal(93, 94, 95, 96);
            DefaultProvisionAreas.StatePermissions.Should().Equal(28, 31, 34, 36, 44, 81, 85, 93, 94, 95, 96);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(5)]
        [InlineData(-1)]
        public void FindAnswersNothingForAnAreaThatIsNotRegistered(int areaId)
        {
            DefaultProvisionAreas.Find(areaId).Should().BeNull();
        }

        [Fact]
        public void EveryRegisteredAreaCarriesAProvisionPermissionAResourcesTypeAndAChangeArea()
        {
            foreach (var definition in DefaultProvisionAreas.Registered)
            {
                definition.ProvisionPermissions.Should().NotBeEmpty();
                definition.ResourcesType.Should().NotBeNull();
                definition.ChangeArea.Should().NotBeNullOrWhiteSpace();
            }
        }

        [Fact]
        public void EachAreaAnswersOnlyItsOwnPermissionToProvisionAndItsOwnReadPermissionsBesideItForTheState()
        {
            DefaultProvisionAreas.ProvisionPermissionsOf(DefaultArea.Visualisation).Should().Equal(93);
            DefaultProvisionAreas.StatePermissionsOf(DefaultArea.Visualisation).Should().Equal(28, 31, 93);
            DefaultProvisionAreas.ProvisionPermissionsOf(DefaultArea.Process).Should().Equal(94);
            DefaultProvisionAreas.StatePermissionsOf(DefaultArea.Process).Should().Equal(44, 81, 94);
            DefaultProvisionAreas.ProvisionPermissionsOf(DefaultArea.Role).Should().Equal(95);
            DefaultProvisionAreas.StatePermissionsOf(DefaultArea.Role).Should().Equal(34, 36, 95);
            DefaultProvisionAreas.ProvisionPermissionsOf(DefaultArea.WorkingCalendar).Should().Equal(96);
            DefaultProvisionAreas.StatePermissionsOf(DefaultArea.WorkingCalendar).Should().Equal(85, 96);
        }
    }
}
