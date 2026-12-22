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

using Jube.Data.Query.GetFirstResponderAggregateObservationsQuery.Models;
using Jube.Dto.Options;
using Jube.Service.Query.FirstResponder.Models;

namespace Jube.Service.Query.FirstResponder.Sources
{
    public static class HttpChecks
    {
        public const string Source = "Http";

        private const string Streaming =
            "\"Tags\" ~ 'http\\.route=(/api/ServiceChange/Stream|/api/Watcher/Stream|/api/AskJoobyConversation/[^,]*/(Start|SendMessage)|/api/health)(,|$)'";

        public static AggregateCheckSource Create()
        {
            return new AggregateCheckSource(Source, FirstResponderFamily.Http, "HTTP counters", true,
            [
                new FirstResponderAggregateBinding(
                    new FirstResponderAggregate("HttpProcessingCounter", "CreatedDate", ["\"Instance\""],
                    [
                        new FirstResponderMeasure("all", FirstResponderMeasureKind.Sum, "\"All\""),
                        new FirstResponderMeasure("errors", FirstResponderMeasureKind.Sum, "\"Error\""),
                        new FirstResponderMeasure("callbacks", FirstResponderMeasureKind.Sum, "\"Callback\""),
                        new FirstResponderMeasure("callbackTimeouts", FirstResponderMeasureKind.Sum,
                            "\"CallbackTimeout\"")
                    ]),
                    [
                        new FirstResponderCheckBinding(
                            new FirstResponderCheck("Http.ErrorShare", FirstResponderFamily.Http,
                                FirstResponderSeverity.Alert, FirstResponderComparison.Above, 1, "percent",
                                "Requests are ending in errors",
                                "The share of the requests a node handled in the window that ended in an error. Evaluated only where there were at least fifty."),
                            m => FirstResponderEvaluator.ShareOf(m.Of("errors"), m.Of("all"), 50)),
                        new FirstResponderCheckBinding(
                            new FirstResponderCheck("Http.CallbackTimeoutShare", FirstResponderFamily.Http,
                                FirstResponderSeverity.Alert, FirstResponderComparison.Above, 5, "percent",
                                "Callbacks are timing out",
                                "The share of callback requests on a node in the window that waited for a result until they timed out. Evaluated only where there were at least ten."),
                            m => FirstResponderEvaluator.ShareOf(m.Of("callbackTimeouts"), m.Of("callbacks"), 10))
                    ]),
                new FirstResponderAggregateBinding(
                    new FirstResponderAggregate("OpenTelemetryMetric", "CreatedDate",
                        ["\"Instance\"", "COALESCE(substring(\"Tags\" from 'http\\.route=([^,]*)'), '(no route)')"],
                        [
                            new FirstResponderMeasure("maximum", FirstResponderMeasureKind.Maximum,
                                $"CASE WHEN {Streaming} THEN NULL ELSE \"Max\" END"),
                            new FirstResponderMeasure("sum", FirstResponderMeasureKind.Sum,
                                $"CASE WHEN {Streaming} THEN NULL ELSE \"Sum\" END"),
                            new FirstResponderMeasure("timedCount", FirstResponderMeasureKind.Sum,
                                $"CASE WHEN {Streaming} THEN NULL ELSE \"Count\" END"),
                            new FirstResponderMeasure("count", FirstResponderMeasureKind.Sum, "\"Count\""),
                            new FirstResponderMeasure("errors", FirstResponderMeasureKind.Sum,
                                "CASE WHEN \"Tags\" LIKE '%http.response.status_code=5%' THEN \"Count\" ELSE 0 END")
                        ], "\"MetricName\" = 'http.server.request.duration'"),
                    [
                        new FirstResponderCheckBinding(
                            new FirstResponderCheck("Http.ServerRequestSecondsMaximum", FirstResponderFamily.Http,
                                FirstResponderSeverity.Alert, FirstResponderComparison.Above, 1, "seconds",
                                "The web server itself took over a second to answer",
                                "The longest the web server of a node took to answer a request to a route in the window, measured by the server from the request arriving to the response being written. It needs no load balancer. Where callers time out and this stays low, the time is being lost before the request reaches the node or after the response has left it. Routes that hold a stream open are left out."),
                            m => m.Of("maximum")),
                        new FirstResponderCheckBinding(
                            new FirstResponderCheck("Http.ServerRequestSecondsMean", FirstResponderFamily.Http,
                                FirstResponderSeverity.Alert, FirstResponderComparison.Above, 0.25, "seconds",
                                "The web server is slow on average",
                                "The mean time the web server of a node took to answer a request to a route in the window, measured by the server. Evaluated only where there were at least twenty requests. Routes that hold a stream open are left out."),
                            m => m.Of("timedCount") is >= 20 ? m.Of("sum") / m.Of("timedCount") : null),
                        new FirstResponderCheckBinding(
                            new FirstResponderCheck("Http.ServerErrorShare", FirstResponderFamily.Http,
                                FirstResponderSeverity.Alert, FirstResponderComparison.Above, 1, "percent",
                                "A route is answering with server errors",
                                "The share of the requests to a route on a node in the window that the web server answered with a 5xx status. Evaluated only where there were at least fifty."),
                            m => FirstResponderEvaluator.ShareOf(m.Of("errors"), m.Of("count"), 50))
                    ]),
                new FirstResponderAggregateBinding(
                    new FirstResponderAggregate("OpenTelemetryMetric", "CreatedDate", ["\"Instance\""],
                    [
                        new FirstResponderMeasure("maximum", FirstResponderMeasureKind.Maximum, "\"Max\"")
                    ], "\"MetricName\" = 'kestrel.queued_connections'"),
                    [
                        new FirstResponderCheckBinding(
                            new FirstResponderCheck("Http.KestrelQueuedConnectionsMaximum", FirstResponderFamily.Http,
                                FirstResponderSeverity.Alert, FirstResponderComparison.Above, 5, "count",
                                "Connections queued at the web server",
                                "The most connections the web server of a node had accepted and not yet started serving, at a sample in the window. Connections queue here when the thread pool has no thread free to start them, which callers see as a slow response the server's own timings do not show."),
                            m => m.Of("maximum"))
                    ]),
                new FirstResponderAggregateBinding(
                    new FirstResponderAggregate("OpenTelemetryMetric", "CreatedDate", ["\"Instance\""],
                    [
                        new FirstResponderMeasure("maximum", FirstResponderMeasureKind.Maximum, "\"Max\"")
                    ], "\"MetricName\" = 'kestrel.queued_requests'"),
                    [
                        new FirstResponderCheckBinding(
                            new FirstResponderCheck("Http.KestrelQueuedRequestsMaximum", FirstResponderFamily.Http,
                                FirstResponderSeverity.Alert, FirstResponderComparison.Above, 5, "count",
                                "Requests queued at the web server",
                                "The most requests the web server of a node had received on open connections and not yet started serving, at a sample in the window."),
                            m => m.Of("maximum"))
                    ]),
                new FirstResponderAggregateBinding(
                    new FirstResponderAggregate("OpenTelemetryMetric", "CreatedDate", ["\"Instance\""],
                    [
                        new FirstResponderMeasure("maximum", FirstResponderMeasureKind.Maximum, "\"Max\"")
                    ], "\"MetricName\" = 'http.server.active_requests'"),
                    [
                        new FirstResponderCheckBinding(
                            new FirstResponderCheck("Http.ServerActiveRequestsMaximum", FirstResponderFamily.Http,
                                FirstResponderSeverity.Alert, FirstResponderComparison.Above, 200, "count",
                                "Many requests were in flight at once",
                                "The most requests the web server of a node was serving at the same moment, at a sample in the window."),
                            m => m.Of("maximum"))
                    ])
            ]);
        }
    }
}