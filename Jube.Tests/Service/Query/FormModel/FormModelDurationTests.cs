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
using FluentAssertions;
using Jube.Dto.Forms;
using Jube.Dto.Query.FormModel;
using Jube.Service.Query.FormModel;
using Jube.Validations.EntityAnalysisModelTag;
using Xunit;

namespace Jube.Test.Service.Query.FormModel
{
    [Trait("Category", "Unit")]
    public sealed class FormModelDurationTests
    {
        private static readonly FormModelRegistry registry =
            FormModelRegistry.Build(typeof(FormEndpointAttribute).Assembly,
                typeof(EntityAnalysisModelTagDtoValidator).Assembly);

        private static readonly string[] units = ["Minutes", "Hours", "Days", "Seconds", "Weeks", "Months"];

        private static FormModelDto Model(string area)
        {
            registry.TryGet(area, out var model).Should().BeTrue();

            return model!;
        }

        [Fact]
        public void NoFormFieldIsFixedToAUnitOfTime()
        {
            var fixedFields = registry.Areas
                .SelectMany(area => Model(area).Fields
                    .Where(field => !field.ReadOnly
                                    && units.Any(unit => field.Name.EndsWith(unit, StringComparison.Ordinal)))
                    .Select(field => $"{area}.{field.Name}"));

            fixedFields.Should().BeEmpty();
        }

        [Theory]
        [InlineData("CaseWorkflow", "firstViewTarget", "n,h,d")]
        [InlineData("CaseWorkflow", "ownershipTarget", "n,h,d")]
        [InlineData("CaseWorkflow", "resolutionTarget", "n,h,d")]
        [InlineData("CaseWorkflow", "riskDeadlineLane", "d,m,y")]
        [InlineData("CaseWorkflow", "riskKeyHistoryHalfLife", "h,d,m,y")]
        [InlineData("CaseWorkflowStatus", "maxDwell", "n,h,d")]
        [InlineData("CaseWorkflowChecklistItem", "sla", "n,h,d")]
        [InlineData("GraphRegistry", "defaultWindow", "d,m,y")]
        [InlineData("GraphRegistryEdge", "halfLife", "d,m,y")]
        [InlineData("ProcessBinding", "expireAfter", "h,d")]
        [InlineData("EntityAnalysisModelResponseElevationRange", "holdPeriod", "h,d")]
        public void EveryDurationIsARadioOfIntervalUnitsWithItsValueBesideIt(string area, string name,
            string letters)
        {
            var fields = Model(area).Fields;
            var interval = fields.Single(field => field.Name == name + "Interval");
            var value = fields.Single(field => field.Name == name + "Value");

            interval.Widget.Should().Be("radio");
            interval.Options.Select(option => option.Value.ToString()).Should().Equal(letters.Split(','));
            value.Widget.Should().Be("number");
            value.Group.Should().Be(interval.Group);
            value.Order.Should().Be(interval.Order + 1);
            value.VisibleWhen.Should().BeEquivalentTo(interval.VisibleWhen);
        }
    }
}
