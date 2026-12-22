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
using System.Globalization;
using System.Linq;
using FluentAssertions;
using Jube.Data.Query.GetFirstResponderAggregateLastSampleDateQuery;
using Jube.Data.Query.GetFirstResponderAggregateObservationsQuery;
using Jube.Data.Query.GetFirstResponderAggregateObservationsQuery.Models;
using Jube.Dto.Options;
using Jube.Service.Query.FirstResponder;
using Jube.Service.Query.FirstResponder.Models;
using Jube.Service.Query.FirstResponder.Sources;
using Xunit;

namespace Jube.Test.Service.Query.FirstResponder
{
    [Trait("Category", "Unit")]
    public sealed class FirstResponderAggregateTests
    {
        private static readonly FirstResponderAggregate aggregate = new("Sample", "CreatedDate",
            ["\"Instance\"", "\"Name\""],
            [
                new FirstResponderMeasure("rows", FirstResponderMeasureKind.Count),
                new FirstResponderMeasure("bad", FirstResponderMeasureKind.CountWhere, "\"Level\" = 'ERROR'"),
                new FirstResponderMeasure("peak", FirstResponderMeasureKind.Maximum, "\"Depth\""),
                new FirstResponderMeasure("last", FirstResponderMeasureKind.Latest, "\"Depth\""),
                new FirstResponderMeasure("grown", FirstResponderMeasureKind.Increase, "\"Total\"")
            ], "\"Kind\" = 1");

        [Fact]
        public void TheStatementReadsOnlyTheWindowGroupsBySubjectAndReducesEachMeasureByItsKind()
        {
            var sql = GetFirstResponderAggregateObservationsQuery.BuildSql(aggregate);

            sql.Should()
                .Contain("FROM \"Sample\" WHERE \"CreatedDate\" >= @From AND \"CreatedDate\" < @To AND (\"Kind\" = 1)");
            sql.Should().Contain("concat_ws(' / ', \"S0\", \"S1\") AS \"Subject\"");
            sql.Should().Contain("GROUP BY \"S0\", \"S1\"");
            sql.Should().Contain("'rows', COUNT(*)::float8");
            sql.Should().Contain("CASE WHEN (\"Level\" = 'ERROR') THEN 1 ELSE 0 END AS \"V1\"");
            sql.Should().Contain("'peak', MAX(\"V2\")");
            sql.Should().Contain("'last', (MAX(\"V3\") FILTER (WHERE \"Latest\" = 1))");
            sql.Should().Contain("GREATEST((\"Total\") - LAG(\"Total\") OVER w, 0)::float8 AS \"V4\"");
            sql.Should().Contain("WINDOW w AS (PARTITION BY \"Instance\", \"Name\" ORDER BY \"CreatedDate\", \"Id\")");
        }

        [Fact]
        public void AnAggregateWithNoSubjectIsOneRowForThePlatformAndNoRowWhenNothingWasSampled()
        {
            var sql = GetFirstResponderAggregateObservationsQuery.BuildSql(aggregate with { Subjects = [] });

            sql.Should().Contain("NULL::text AS \"Subject\"");
            sql.Should().Contain("HAVING COUNT(*) > 0");
            sql.Should().NotContain("GROUP BY");
            sql.Should().NotContain("PARTITION BY");
        }

        [Fact]
        public void AnAggregateOfCurrentStateIsNotBoundedByTheWindowAndAnAgeIsMeasuredToItsEnd()
        {
            var state = new FirstResponderAggregate("Node", "HeartbeatDate", ["\"Instance\""],
                [new FirstResponderMeasure("age", FirstResponderMeasureKind.AgeSeconds, "\"HeartbeatDate\"")],
                "\"Deleted\" = 0", false);

            var sql = GetFirstResponderAggregateObservationsQuery.BuildSql(state);

            sql.Should().Contain("FROM \"Node\" WHERE (\"Deleted\" = 0)");
            sql.Should().NotContain("@From");
            sql.Should().Contain("EXTRACT(EPOCH FROM @To::timestamp - MAX(\"V0\"))::float8");
        }

        [Fact]
        public void TheLastSampleIsTheNewestRowBeforeTheEndOfTheWindowUnderTheSameFilter()
        {
            GetFirstResponderAggregateLastSampleDateQuery.BuildSql(aggregate).Should().Be(
                "SELECT MAX(\"CreatedDate\") AS \"LastSampleDate\" FROM \"Sample\" WHERE \"CreatedDate\" < @To AND (\"Kind\" = 1)");
        }

        [Fact]
        public void MeasuresAreReadFromTheRowAndAMissingOrEmptyOneIsNoValue()
        {
            var measures = AggregateCheckSource.Measures("{\"peak\": 12.5, \"rows\": 3, \"last\": null}");

            measures.Of("peak").Should().Be(12.5);
            measures.Of("rows").Should().Be(3);
            measures.Of("last").Should().BeNull();
            measures.Of("absent").Should().BeNull();
            AggregateCheckSource.Measures(null).Should().BeEmpty();
        }

        [Fact]
        public void EachCheckOfABindingIsObservedPerSubjectAndLeftOutWhereItHasNoValue()
        {
            var binding = new FirstResponderAggregateBinding(aggregate,
            [
                new FirstResponderCheckBinding(Check("Sample.Peak"), m => m.Of("peak")),
                new FirstResponderCheckBinding(Check("Sample.Share"),
                    m => FirstResponderEvaluator.ShareOf(m.Of("bad"), m.Of("rows"), 10))
            ]);

            var observations = AggregateCheckSource.Observe(binding,
            [
                new GetFirstResponderAggregateObservationsQueryDto
                {
                    Subject = "node-a / one", Samples = 20, Measures = "{\"peak\": 7, \"bad\": 5, \"rows\": 20}"
                },
                new GetFirstResponderAggregateObservationsQueryDto
                {
                    Subject = "node-a / two", Samples = 4, Measures = "{\"peak\": null, \"bad\": 4, \"rows\": 4}"
                }
            ]);

            observations.Select(s => (s.CheckKey, s.Subject, s.Value, s.SampleCount)).Should().BeEquivalentTo(
            [
                ("Sample.Peak", "node-a / one", 7d, 20L), ("Sample.Share", "node-a / one", 25d, 20L)
            ]);
        }

        [Fact]
        public void AShareIsLeftOutBelowItsMinimumWhole()
        {
            FirstResponderEvaluator.ShareOf(5, 20, 20).Should().Be(25);
            FirstResponderEvaluator.ShareOf(5, 19, 20).Should().BeNull();
            FirstResponderEvaluator.ShareOf(5, 0, 0).Should().BeNull();
            FirstResponderEvaluator.ShareOf(null, 20, 1).Should().BeNull();
        }

        [Fact]
        public void EveryFamilyIsInTheCatalogueAndEveryAggregateSourceBindsOnlyItsOwnChecks()
        {
            FirstResponderCatalogue.Sources.Select(s => s.Name).Should().BeEquivalentTo(
                "Runtime", "BackgroundJobs", "Queues", "RespMessageQueues", "ProxyAndNetwork", "Engine", "EngineNodes",
                "Http", "Postgres",
                "Resp", "EtcdAndPatroni", "Docker", "ArchiverAndCaseCreation", "Logs", "Security", "Process",
                "AskJooby", "PaymentHolds");

            foreach (var source in FirstResponderCatalogue.Sources.OfType<AggregateCheckSource>())
            {
                var bound = source.Bindings.SelectMany(s => s.Checks).Select(s => s.Check.Key).ToList();

                bound.Should().OnlyHaveUniqueItems(source.Name);
                source.Checks.Select(s => s.Key).Should().Contain(bound, source.Name);

                source.Bindings.SelectMany(s => s.Aggregate.Measures).Select(s => s.Name).Should()
                    .OnlyContain(n => n.All(char.IsLetterOrDigit), source.Name);
            }
        }

        [Fact]
        public void TheRespChecksCoverTheOrchestratorTablesWithTheNineChecks()
        {
            var bindings = OrchestratorBindings();

            bindings.SelectMany(s => s.Checks).Select(s => s.Check.Key).Should().BeEquivalentTo(
                "Resp.OrchestratorEnabled", "Resp.OrchestratorLeader", "Resp.OrchestratorEtcdQuorum",
                "Resp.OrchestratorObserverQuorum", "Resp.OrchestratorRedundancyNone",
                "Resp.OrchestratorReplicaLagBytes", "Resp.OrchestratorFailovers",
                "Resp.OrchestratorEstimatedLossBytes", "Resp.OrchestratorFailoverWithheld");

            bindings.SelectMany(s => s.Checks).Should().OnlyContain(c =>
                c.Check.Family == FirstResponderFamily.Resp && c.Check.Severity == FirstResponderSeverity.Alert);

            bindings.Where(w => w.Aggregate.Table == "RespOrchestratorQuorum" && w.Aggregate.Subjects.Count > 0)
                .Should().ContainSingle().Which.Aggregate.Subjects.Should().Equal("\"Instance\"");
        }

        [Theory]
        [InlineData("Resp.OrchestratorEnabled", "enabled", 0, true)]
        [InlineData("Resp.OrchestratorEnabled", "enabled", 1, false)]
        [InlineData("Resp.OrchestratorLeader", "leader", 0, true)]
        [InlineData("Resp.OrchestratorEtcdQuorum", "etcd", 0, true)]
        [InlineData("Resp.OrchestratorObserverQuorum", "observers", 0, true)]
        [InlineData("Resp.OrchestratorRedundancyNone", "exposed", 1, true)]
        [InlineData("Resp.OrchestratorRedundancyNone", "exposed", 0, false)]
        [InlineData("Resp.OrchestratorReplicaLagBytes", "lag", 1048576, false)]
        [InlineData("Resp.OrchestratorReplicaLagBytes", "lag", 1048577, true)]
        [InlineData("Resp.OrchestratorFailovers", "failovers", 1, true)]
        [InlineData("Resp.OrchestratorEstimatedLossBytes", "loss", 4096, true)]
        [InlineData("Resp.OrchestratorFailoverWithheld", "withheld", 0, false)]
        public void AnOrchestratorCheckAlertsOnItsOwnMeasure(string key, string measure, double value, bool alerts)
        {
            var binding = OrchestratorBindings().Single(s => s.Checks.Any(c => c.Check.Key == key));
            var check = binding.Checks.Single(s => s.Check.Key == key);

            var observed = check.Value(AggregateCheckSource.Measures(
                $"{{\"{measure}\": {value.ToString(CultureInfo.InvariantCulture)}}}"));

            FirstResponderEvaluator.Matches(check.Check.Comparison, observed!.Value, check.Check.DefaultThreshold)
                .Should().Be(alerts);
        }

        private static List<FirstResponderAggregateBinding> OrchestratorBindings()
        {
            return
            [
                .. RespChecks.Create().Bindings
                    .Where(w => w.Aggregate.Table.StartsWith("RespOrchestrator", StringComparison.Ordinal))
            ];
        }

        private static FirstResponderCheck Check(string key)
        {
            return new FirstResponderCheck(key, FirstResponderFamily.Runtime, FirstResponderSeverity.Alert,
                FirstResponderComparison.Above, 0, "count", "Title", "Meaning");
        }
    }
}