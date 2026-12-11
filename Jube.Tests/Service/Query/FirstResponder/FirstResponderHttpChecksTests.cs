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
using System.Text.RegularExpressions;
using FluentAssertions;
using Jube.Data.Query.GetFirstResponderAggregateObservationsQuery;
using Jube.Service.Query.FirstResponder.Models;
using Jube.Service.Query.FirstResponder.Sources;
using Xunit;

namespace Jube.Test.Service.Query.FirstResponder
{
    [Trait("Category", "Unit")]
    public sealed class FirstResponderHttpChecksTests
    {
        private static readonly FirstResponderAggregateBinding requests = HttpChecks.Create().Bindings
            .Single(binding => binding.Aggregate.Measures.Any(measure => measure.Name == "errors")
                               && binding.Aggregate.Table == "OpenTelemetryMetric");

        private static string Expression(string name)
        {
            return requests.Aggregate.Measures.Single(measure => measure.Name == name).Expression!;
        }

        [Theory]
        [InlineData("/api/ServiceChange/Stream", true)]
        [InlineData("/api/Watcher/Stream", true)]
        [InlineData("/api/AskJoobyConversation/{id:int}/Start", true)]
        [InlineData("/api/AskJoobyConversation/{id:int}/SendMessage", true)]
        [InlineData("/api/Watcher/StreamSettings", false)]
        [InlineData("/api/AskJoobyConversation/{id:int}/Messages", false)]
        [InlineData("/api/Invoke/EntityAnalysisModel/{guid}", false)]
        public void OnlyARouteThatHoldsAStreamOpenIsLeftOutOfTheTimings(string route, bool stream)
        {
            foreach (var (name, column) in new[] { ("maximum", "Max"), ("sum", "Sum"), ("timedCount", "Count") })
            {
                var match = Regex.Match(Expression(name),
                    $"^CASE WHEN \"Tags\" ~ '(?<pattern>[^']+)' THEN NULL ELSE \"{column}\" END$");

                match.Success.Should().BeTrue($"{name} must contribute nothing for a stream");

                var pattern = match.Groups["pattern"].Value;

                Regex.IsMatch($"http.route={route},url.scheme=http", pattern).Should().Be(stream);
                Regex.IsMatch($"http.request.method=GET,http.route={route}", pattern).Should().Be(stream);
            }
        }

        [Fact]
        public void TheErrorShareStillCountsEveryRequest()
        {
            Expression("count").Should().Be("\"Count\"");
            Expression("errors").Should().NotContain("Stream");
        }

        [Fact]
        public void AStreamingRouteHasNoTimingFindingAndKeepsItsErrorShare()
        {
            var observed = AggregateCheckSource.Observe(requests,
            [
                new GetFirstResponderAggregateObservationsQueryDto
                {
                    Subject = "node / /api/ServiceChange/Stream", Samples = 1,
                    Measures = """{"maximum": null, "sum": null, "timedCount": null, "count": 100, "errors": 10}"""
                }
            ]);

            observed.Select(observation => observation.CheckKey).Should().Equal("Http.ServerErrorShare");
        }

        [Fact]
        public void TheMeanIsTakenOverTheTimedRequestsAlone()
        {
            var observed = AggregateCheckSource.Observe(requests,
            [
                new GetFirstResponderAggregateObservationsQueryDto
                {
                    Subject = "node / /api/Ready", Samples = 1,
                    Measures = """{"maximum": 1.5, "sum": 8, "timedCount": 20, "count": 100, "errors": 0}"""
                }
            ]);

            observed.Single(observation => observation.CheckKey == "Http.ServerRequestSecondsMean").Value
                .Should().Be(0.4);
        }

        [Theory]
        [InlineData("Http.ServerRequestSecondsMaximum")]
        [InlineData("Http.ServerRequestSecondsMean")]
        public void ATimingCheckSaysThatStreamsAreLeftOut(string key)
        {
            requests.Checks.Single(binding => binding.Check.Key == key).Check.Meaning
                .Should().Contain("Routes that hold a stream open are left out.");
        }
    }
}
