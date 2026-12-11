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

using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using FluentAssertions;
using Jube.Dto.EntityAnalysisModelRequestXPath;
using Jube.Dto.Forms;
using Jube.Dto.Query.FormModel;
using Jube.Service.Query.FormModel;
using Jube.Validations.EntityAnalysisModelTag;
using MessagePack;
using Xunit;

namespace Jube.Test.Service.Query.FormModel
{
    [Trait("Category", "Unit")]
    public sealed class FormModelModelChildTests
    {
        private static readonly FormModelRegistry registry =
            FormModelRegistry.Build(typeof(FormEndpointAttribute).Assembly,
                typeof(EntityAnalysisModelTagDtoValidator).Assembly);

        private static FormModelDto Model(string area)
        {
            registry.TryGet(area, out var model).Should().BeTrue();

            return model!;
        }

        private static List<string> Group(string area, string group)
        {
            return [.. Model(area).Fields.Where(field => field.Group == group).Select(field => field.Name)];
        }

        [Theory]
        [InlineData(nameof(EntityAnalysisModelRequestXPathDto.EncryptOffDeploymentRegion), 21)]
        [InlineData(nameof(EntityAnalysisModelRequestXPathDto.XPathExpression), 22)]
        [InlineData(nameof(EntityAnalysisModelRequestXPathDto.HashEntityKeyComposite), 23)]
        [InlineData(nameof(EntityAnalysisModelRequestXPathDto.HashEntryKeyComposite), 24)]
        public void ARequestXPathMemberThatIsNeverStoredIsNotOnTheFormAndKeepsItsWirePosition(string member, int key)
        {
            var property = typeof(EntityAnalysisModelRequestXPathDto).GetProperty(member)!;

            property.GetCustomAttribute<KeyAttribute>()!.IntKey.Should().Be(key);
            Model("EntityAnalysisModelRequestXPath").Fields.Select(field => field.Name)
                .Should().NotContain(char.ToLowerInvariant(member[0]) + member[1..]);
        }

        [Theory]
        [InlineData("reportTable")]
        [InlineData("narrative")]
        public void ANewSvirfdEntryNeitherArchivesNorNarratesUntilAsked(string name)
        {
            Model("EntityAnalysisModelSvirfd").Fields.Single(field => field.Name == name).NewDefault
                .Should().Be(false);
        }

        [Fact]
        public void ActiveComesBeforeLockedOnEveryFormThatHasBoth()
        {
            var reversed = registry.Areas.Where(area =>
            {
                var names = Model(area).Fields.Select(field => field.Name).ToList();
                var locked = names.IndexOf("locked");

                return locked >= 0 && names.IndexOf("active") > locked;
            });

            reversed.Should().BeEmpty();
        }

        [Fact]
        public void OnlineAggregationFollowsTheDecrementFieldsOfATtlCounter()
        {
            Group("EntityAnalysisModelTtlCounter", "Decrement").Should().Equal("enableLiveForever",
                "ttlCounterInterval", "ttlCounterValue", "resolutionInterval", "enableSum", "ttlCounterDataValue",
                "onlineAggregation");
        }

        [Fact]
        public void TheOffsetSwitchAndItsFieldsStandAtTheTopOfSearchAndAggregation()
        {
            Group("EntityAnalysisModelAbstractionRule", "Search and Aggregation").Take(5).Should()
                .Equal("search", "offset", "offsetTypeId", "offsetValue", "searchKey");
            Model("EntityAnalysisModelAbstractionRule").Groups.Select(group => group.Path)
                .Should().NotContain("Offset");
        }

        [Fact]
        public void DeclineAndHoldAreOneOutcomeSoBothCannotBeChosen()
        {
            var model = Model("EntityAnalysisModelResponseElevationRange");
            var editor = model.Editors.Should().ContainSingle(candidate => candidate.Kind == "outcome").Subject;

            editor.Roles.Should().Equal(new Dictionary<string, string>
            {
                ["decline"] = "decline",
                ["hold"] = "hold"
            });
        }
    }
}
