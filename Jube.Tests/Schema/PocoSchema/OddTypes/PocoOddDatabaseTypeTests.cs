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
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Poco;
using Jube.Test.Infrastructure.DatabaseFixture;
using Xunit;

namespace Jube.Test.Schema.PocoSchema.OddTypes
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class PocoOddDatabaseTypeTests(DatabaseFixture fx)
    {
        private static readonly DateTime utcStamp = new(2026, 11, 28, 10, 30, 15, DateTimeKind.Utc);

        private static readonly DateTime tickStamp =
            new DateTime(2026, 11, 28, 10, 30, 15, DateTimeKind.Utc).AddTicks(1234567);

        public static IEnumerable<object[]> Cases()
        {
            return All().Select(s => new object[] { s });
        }

        public static IEnumerable<OddTypeCase> All()
        {
            yield return new OddTypeCase(typeof(CaseWorkflowXPath), nameof(CaseWorkflowXPath.BackRowColorScope), "text",
                (byte)3);
            yield return new OddTypeCase(typeof(CaseWorkflowXPath), nameof(CaseWorkflowXPath.ForeRowColorScope), "text",
                (byte)3);
            yield return new OddTypeCase(typeof(CaseWorkflowXPathVersion),
                nameof(CaseWorkflowXPathVersion.BackRowColorScope), "text", (byte)3);
            yield return new OddTypeCase(typeof(CaseWorkflowXPathVersion),
                nameof(CaseWorkflowXPathVersion.ForeRowColorScope), "text", (byte)3);
            yield return new OddTypeCase(typeof(Country), nameof(Country.Latitude), "text", 51.5074d);
            yield return new OddTypeCase(typeof(Country), nameof(Country.Longitude), "text", 51.5074d);
            yield return new OddTypeCase(typeof(EntityAnalysisModelActivationRule),
                nameof(EntityAnalysisModelActivationRule.RuleScriptTypeId), "text", (byte)2);
            yield return new OddTypeCase(typeof(EntityAnalysisModelActivationRuleVersion),
                nameof(EntityAnalysisModelActivationRuleVersion.RuleScriptTypeId), "text", (byte)2);
            yield return new OddTypeCase(typeof(EntityAnalysisModelProcessingCounter),
                nameof(EntityAnalysisModelProcessingCounter.ActivationWatcher), "integer", 2d);
            yield return new OddTypeCase(typeof(EntityAnalysisModelRequestXpathVersion),
                nameof(EntityAnalysisModelRequestXpathVersion.SearchKeyTtlIntervalValue), "text", 15);
            yield return new OddTypeCase(typeof(EntityAnalysisModelTtlCounter),
                nameof(EntityAnalysisModelTtlCounter.ReportTable), "text", (byte)1);
            yield return new OddTypeCase(typeof(EntityAnalysisModelTtlCounterVersion),
                nameof(EntityAnalysisModelTtlCounterVersion.ReportTable), "text", (byte)1);
            yield return new OddTypeCase(typeof(ExhaustiveSearchInstance),
                nameof(ExhaustiveSearchInstance.TopologyComplexity), "double precision", 5);
            yield return new OddTypeCase(typeof(ExhaustiveSearchInstancePromotedTrialInstance),
                nameof(ExhaustiveSearchInstancePromotedTrialInstance.TopologyComplexity), "double precision", 5);
            yield return new OddTypeCase(typeof(ExhaustiveSearchInstanceVersion),
                nameof(ExhaustiveSearchInstanceVersion.TopologyComplexity), "double precision", 5);
            yield return new OddTypeCase(typeof(RoleRegistry), nameof(RoleRegistry.DeletedDate), "text", utcStamp);
            yield return new OddTypeCase(typeof(RoleRegistryVersion), nameof(RoleRegistryVersion.DeletedDate), "text",
                utcStamp);
            yield return new OddTypeCase(typeof(VisualisationRegistryDatasource),
                nameof(VisualisationRegistryDatasource.Priority), "integer", 2d);
            yield return new OddTypeCase(typeof(VisualisationRegistryDatasourceVersion),
                nameof(VisualisationRegistryDatasourceVersion.Priority), "integer", 2d);
        }

        public static IEnumerable<object[]> TextColumns()
        {
            return All().Where(w => w.DatabaseType == "text").Select(s => new object[] { s });
        }

        public static IEnumerable<object[]> NumericTextColumns()
        {
            return All().Where(w =>
                    w.DatabaseType == "text" && w.Type != typeof(RoleRegistry) && w.Type != typeof(RoleRegistryVersion))
                .Select(s => new object[] { s });
        }

        public static IEnumerable<object[]> IntegerColumns()
        {
            return All().Where(w => w.DatabaseType == "integer").Select(s => new object[] { s });
        }

        private async Task<OddTypeObservation> ObserveAsync(OddTypeCase oddCase, object probe, bool rawText = false)
        {
            await using var db = fx.GetDbContext();

            return await OddTypeObserver.ObserveAsync(db, oddCase, probe, rawText);
        }

        [Theory]
        [MemberData(nameof(Cases))]
        public async Task AValueTheCodeWritesThroughTheEntityIsStoredAndReadBackUnchangedAsync(OddTypeCase oddCase)
        {
            var observation = await ObserveAsync(oddCase, oddCase.Probe);

            observation.Written.Should().BeTrue(observation.WriteError);
            observation.ReadBack.Should().Be(Expected(oddCase.Probe));
        }

        [Theory]
        [MemberData(nameof(TextColumns))]
        public async Task AFilterOnAColumnHeldAsTextCannotBeComparedWithTheNumberOrDateTheClassHoldsAsync(
            OddTypeCase oddCase)
        {
            var observation = await ObserveAsync(oddCase, oddCase.Probe);

            observation.Predicate.Should()
                .StartWith("THROWS PostgresException: 42883: operator does not exist: text =");
        }

        [Theory]
        [MemberData(nameof(NumericTextColumns))]
        public async Task TextTheCodeCannotParseMakesTheWholeRowUnreadableAsync(OddTypeCase oddCase)
        {
            var observation = await ObserveAsync(oddCase, "x", true);

            observation.ReadBack.Should().StartWith("THROWS LinqToDBConvertException");
        }

        [Theory]
        [MemberData(nameof(IntegerColumns))]
        public async Task AFractionalValueIsRoundedBeforeItIsStoredInAnIntegerColumnAsync(OddTypeCase oddCase)
        {
            var observation = await ObserveAsync(oddCase, 2.5d);

            observation.StoredText.Should().Be("2");
            observation.ReadBack.Should().Be("2");
            observation.Predicate.Should().Be("works, 0 row(s)",
                "the value 2.5 was stored as 2, so a filter on 2.5 finds nothing");
        }

        [Theory]
        [MemberData(nameof(IntegerColumns))]
        public async Task AValueBeyondTheIntegerRangeIsRefusedByTheDatabaseAsync(OddTypeCase oddCase)
        {
            var observation = await ObserveAsync(oddCase, 3000000000d);

            observation.Written.Should().BeFalse();
            observation.WriteError.Should().Contain("22003");
        }

        [Fact]
        public async Task ACommaDecimalStoredInTheLatitudeTextIsReadAsAThousandsSeparatorWithoutErrorAsync()
        {
            var observation =
                await ObserveAsync(
                    All().Single(s => s.Type == typeof(Country) && s.Property == nameof(Country.Latitude)), "51,5074",
                    true);

            observation.ReadBack.Should().Be("515074");
        }

        [Fact]
        public async Task AWholeNumberHeldAsDoublePrecisionIsReadAsAnIntegerAndAFractionIsTruncatedAsync()
        {
            var oddCase = All().First(s => s.Type == typeof(ExhaustiveSearchInstance));

            (await ObserveAsync(oddCase, 5)).ReadBack.Should().Be("5");
            (await ObserveAsync(oddCase, "5.7", true)).ReadBack.Should().Be("5");
            (await ObserveAsync(oddCase, "2147483648", true)).ReadBack.Should().StartWith("THROWS OverflowException");
        }

        [Fact]
        public async Task ADeletedDateHeldAsTextIsWrittenToTheMicrosecondWithoutAKindAndReadBackUnspecifiedAsync()
        {
            var oddCase = All().First(s => s.Type == typeof(RoleRegistry));

            var observation = await ObserveAsync(oddCase, tickStamp);

            observation.StoredText.Should().Be("2026-11-28 10:30:15.123456");
            observation.ReadBack.Should().Be("2026-11-28T10:30:15.1234560 Kind=Unspecified");
        }

        private static string Expected(object probe)
        {
            return probe is DateTime date
                ? $"{DateTime.SpecifyKind(date, DateTimeKind.Unspecified):O} Kind=Unspecified"
                : Convert.ToString(probe, System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty;
        }
    }
}