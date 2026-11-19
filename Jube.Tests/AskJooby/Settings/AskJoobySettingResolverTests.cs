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
using FluentAssertions;
using Jube.AskJooby.Settings;
using Jube.AskJooby.Settings.Models;
using Xunit;

namespace Jube.Test.AskJooby.Settings
{
    [Trait("Category", "Unit")]
    public sealed class AskJoobySettingResolverTests
    {
        private const string Key = "AskJoobyRootWallClockSeconds";

        private static AskJoobySettingsSnapshot Resolve(IEnumerable<AskJoobySettingOverride>? rows = null,
            string? environment = null, string key = Key)
        {
            return AskJoobySettingResolver.Resolve(rows ?? [], k => k == key ? environment : null);
        }

        private static AskJoobySettingOverride Tenant(string value, string key = Key, int version = 1)
        {
            return new AskJoobySettingOverride(7, key, value, version);
        }

        private static AskJoobySettingOverride Global(string value, string key = Key, int version = 1)
        {
            return new AskJoobySettingOverride(null, key, value, version);
        }

        [Fact]
        public void WithNothingSetTheCatalogueDefaultAppliesAndIsReportedAsTheDefault()
        {
            var resolved = Resolve().Get(Key);

            resolved.Value.Should().Be("600");
            resolved.Source.Should().Be(AskJoobySettingSource.Default);
        }

        [Fact]
        public void AnEnvironmentVariableBeatsTheDefault()
        {
            var resolved = Resolve(environment: "300").Get(Key);

            resolved.Value.Should().Be("300");
            resolved.Source.Should().Be(AskJoobySettingSource.Environment);
        }

        [Fact]
        public void AGlobalOverrideBeatsTheEnvironment()
        {
            var resolved = Resolve([Global("200", version: 4)], "300").Get(Key);

            resolved.Value.Should().Be("200");
            resolved.Source.Should().Be(AskJoobySettingSource.Global);
            resolved.Version.Should().Be(4);
        }

        [Fact]
        public void ATenantOverrideBeatsTheGlobalOverride()
        {
            var resolved = Resolve([Global("200"), Tenant("100", version: 9)], "300").Get(Key);

            resolved.Value.Should().Be("100");
            resolved.Source.Should().Be(AskJoobySettingSource.Tenant);
            resolved.Version.Should().Be(9);
            resolved.GlobalValue.Should().Be("200");
            resolved.EnvironmentValue.Should().Be("300");
        }

        [Fact]
        public void ATenantValueAboveTheEffectiveGlobalValueIsIgnoredAndFlagged()
        {
            var resolved = Resolve([Global("200"), Tenant("400")]).Get(Key);

            resolved.Value.Should().Be("200");
            resolved.Source.Should().Be(AskJoobySettingSource.Global);
            resolved.Note.Should().Be(AskJoobySettingNote.AboveCeilingIgnored);
        }

        [Fact]
        public void ATenantValueAboveTheDefaultCeilingIsIgnoredWhenNothingElseIsSet()
        {
            var resolved = Resolve([Tenant("900")]).Get(Key);

            resolved.Value.Should().Be("600");
            resolved.Source.Should().Be(AskJoobySettingSource.Default);
            resolved.Note.Should().Be(AskJoobySettingNote.AboveCeilingIgnored);
        }

        [Theory]
        [InlineData("0")]
        [InlineData("-5")]
        [InlineData("99999")]
        [InlineData("abc")]
        [InlineData("1.5")]
        public void AStoredValueOutsideTheRangeOrNotANumberIsIgnoredAndFlagged(string stored)
        {
            var resolved = Resolve([Global(stored)]).Get(Key);

            resolved.Value.Should().Be("600");
            resolved.Source.Should().Be(AskJoobySettingSource.Default);
            resolved.Note.Should().Be(AskJoobySettingNote.InvalidIgnored);
        }

        [Fact]
        public void ATenantRowOnALandlordOnlySettingIsIgnored()
        {
            var resolved = Resolve([Tenant("True", "AskJoobyEnableThinking")], key: "AskJoobyEnableThinking")
                .Get("AskJoobyEnableThinking");

            resolved.Value.Should().Be("False");
            resolved.Source.Should().Be(AskJoobySettingSource.Default);
        }

        [Fact]
        public void AGlobalRowOnAnEnvironmentOnlySettingIsIgnored()
        {
            var resolved = Resolve([Global("False", "AskJoobyRequireWriteApproval")]).Get("AskJoobyRequireWriteApproval");

            resolved.Value.Should().Be("True");
            resolved.Source.Should().Be(AskJoobySettingSource.Default);
        }

        [Fact]
        public void ATenantMayLoosenAFreeSettingWithinItsRange()
        {
            var resolved = Resolve([Tenant("9", "AskJoobyRagTopK")]).Get("AskJoobyRagTopK");

            resolved.Value.Should().Be("9");
            resolved.Source.Should().Be(AskJoobySettingSource.Tenant);
        }

        [Fact]
        public void ASecretNeverCarriesItsValueButShowsThatItIsSet()
        {
            var resolved = AskJoobySettingResolver.Resolve([], k => k == "AskJoobyApiKey" ? "sk-live-123" : null)
                .Get("AskJoobyApiKey");

            resolved.Value.Should().BeNull();
            resolved.Source.Should().Be(AskJoobySettingSource.Environment);
        }

        [Fact]
        public void AnInvalidEnvironmentValueFallsBackToTheDefault()
        {
            Resolve(environment: "0").Get(Key).Source.Should().Be(AskJoobySettingSource.Default);
        }

        [Fact]
        public void TheStampChangesWithAnOverrideAndIsStableWithout()
        {
            var plain = Resolve();

            plain.Stamp.Should().HaveLength(16);
            Resolve().Stamp.Should().Be(plain.Stamp);
            Resolve([Global("200")]).Stamp.Should().NotBe(plain.Stamp);
            Resolve([Global("200", version: 2)]).Stamp.Should().NotBe(Resolve([Global("200")]).Stamp);
        }

        [Fact]
        public void TheStampIgnoresSecrets()
        {
            var one = AskJoobySettingResolver.Resolve([], k => k == "AskJoobyApiKey" ? "one" : null);
            var two = AskJoobySettingResolver.Resolve([], k => k == "AskJoobyApiKey" ? "two" : null);

            one.Stamp.Should().Be(two.Stamp);
        }

        [Fact]
        public void TypedAccessorsParseInvariantCultureValues()
        {
            var snapshot = Resolve();

            snapshot.Int32("AskJoobyMaxFanOut").Should().Be(8);
            snapshot.Whole("AskJoobyTurnTokenBudget").Should().Be(10_000_000L);
            snapshot.Real("AskJoobyCachedTokenBudgetWeight").Should().Be(0.1);
            snapshot.Flag("AskJoobyEnableValidation").Should().BeTrue();
            snapshot.OptionalReal("AskJoobyTemperature").Should().BeNull();
            snapshot.Text("AskJoobyModel").Should().Be("deepseek-v4.1-flash");
        }

        [Fact]
        public void AnUnknownKeyIsAProgrammingErrorNotAQuietDefault()
        {
            var act = () => Resolve().Get("AskJoobyNotASetting");

            act.Should().Throw<System.ArgumentException>();
        }

        [Fact]
        public void EveryCatalogueKeyResolvesInTheSnapshot()
        {
            var snapshot = Resolve();

            snapshot.All.Select(a => a.Key).Should().BeEquivalentTo(AskJoobySettingCatalogue.All.Select(d => d.Key));
        }
    }
}
