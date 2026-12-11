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
using FluentAssertions;
using Jube.AskJooby.Settings;
using Jube.AskJooby.Settings.Models;
using Jube.Service.Repository.AskJoobySetting;
using Xunit;

namespace Jube.Test.AskJooby.Settings
{
    [Trait("Category", "Unit")]
    public sealed class AskJoobySettingListedDefinitionsTests
    {
        [Fact]
        public void TheListHoldsEveryEditableDefinitionAndNoneReadOnlyFromTheEnvironment()
        {
            var listed = AskJoobySettingService.ListedDefinitions.Select(d => d.Key).ToList();

            listed.Should().BeEquivalentTo(AskJoobySettingCatalogue.All
                .Where(d => d.Mode != AskJoobyOverrideMode.EnvironmentOnly).Select(d => d.Key));
            listed.Should().NotContain("AskJoobyApiKey").And.NotContain("AskJoobyModel")
                .And.Contain("AskJoobyRagTopK");
        }

        [Fact]
        public void EverySettingLeftOffTheListIsOneTheEnvironmentSettingsReport()
        {
            var omitted = AskJoobySettingCatalogue.All
                .Where(d => d.Mode == AskJoobyOverrideMode.EnvironmentOnly).Select(d => d.Key).ToList();

            omitted.Should().NotBeEmpty();
            omitted.Where(key => !Jube.DynamicEnvironment.DynamicEnvironment.IsRegistered(key)).Should().BeEmpty();
        }
    }
}
