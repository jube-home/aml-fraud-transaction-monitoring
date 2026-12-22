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
    public static class EngineChecks
    {
        public const string Source = "Engine";

        public static AggregateCheckSource Create()
        {
            return new AggregateCheckSource(Source, FirstResponderFamily.Engine, "engine model counters", false,
            [
                new FirstResponderAggregateBinding(
                    new FirstResponderAggregate("EntityAnalysisModelProcessingCounter", "CreatedDate",
                        ["\"Instance\"", "\"EntityAnalysisModelGuid\"::text"],
                        [
                            new FirstResponderMeasure("invokes", FirstResponderMeasureKind.Sum, "\"ModelInvoke\""),
                            new FirstResponderMeasure("implicit", FirstResponderMeasureKind.Sum,
                                "\"ImplicitAsyncInvoke\""),
                            new FirstResponderMeasure("timeouts", FirstResponderMeasureKind.Sum,
                                "\"ImplicitAsyncTimeout\""),
                            new FirstResponderMeasure("faulted", FirstResponderMeasureKind.Sum,
                                "\"ImplicitAsyncFaultedAfterTimeout\""),
                            new FirstResponderMeasure("maximum", FirstResponderMeasureKind.Maximum,
                                "\"MaxResponseTimeMicroseconds\""),
                            new FirstResponderMeasure("total", FirstResponderMeasureKind.Sum,
                                "\"ModelTotalResponseTime\"")
                        ]),
                    [
                        new FirstResponderCheckBinding(
                            new FirstResponderCheck("Engine.ImplicitAsyncTimeoutShare", FirstResponderFamily.Engine,
                                FirstResponderSeverity.Alert, FirstResponderComparison.Above, 5, "percent",
                                "Invocations are passing the implicit asynchronous timeout",
                                "The share of the invocations of a model on a node in the window that passed the implicit asynchronous timeout and were answered with a head record. Evaluated only where there were at least twenty."),
                            m => FirstResponderEvaluator.ShareOf(m.Of("timeouts"), m.Of("implicit"), 20)),
                        new FirstResponderCheckBinding(
                            new FirstResponderCheck("Engine.ImplicitAsyncFaultedAfterTimeout",
                                FirstResponderFamily.Engine,
                                FirstResponderSeverity.Alert, FirstResponderComparison.Above, 0, "count",
                                "Invocations failed after their caller had been answered",
                                "The number of invocations of a model on a node in the window that timed out for the caller and then failed in the background, so the transaction was not processed."),
                            m => m.Of("faulted")),
                        new FirstResponderCheckBinding(
                            new FirstResponderCheck("Engine.MaximumResponseMilliseconds", FirstResponderFamily.Engine,
                                FirstResponderSeverity.Alert, FirstResponderComparison.Above, 1000, "milliseconds",
                                "A model invocation was very slow",
                                "The longest a single invocation of a model took on a node in the window, measured inside the engine."),
                            m => m.Of("maximum") / 1000d),
                        new FirstResponderCheckBinding(
                            new FirstResponderCheck("Engine.MeanResponseMilliseconds", FirstResponderFamily.Engine,
                                FirstResponderSeverity.Alert, FirstResponderComparison.Above, 250, "milliseconds",
                                "Model invocations are slow on average",
                                "The mean time an invocation of a model took on a node in the window, measured inside the engine. Evaluated only where there were at least twenty."),
                            m => m.Of("invokes") is >= 20 ? m.Of("total") / m.Of("invokes") / 1000d : null)
                    ]),
                new FirstResponderAggregateBinding(
                    new FirstResponderAggregate("ModelInvokeWarning", "CreatedDate",
                        ["\"Instance\"", "\"EntityAnalysisModelName\""],
                        [
                            new FirstResponderMeasure("warnings", FirstResponderMeasureKind.Count)
                        ]),
                    [
                        new FirstResponderCheckBinding(
                            new FirstResponderCheck("Engine.InvokeWarnings", FirstResponderFamily.Engine,
                                FirstResponderSeverity.Alert, FirstResponderComparison.Above, 10, "count",
                                "Invocations logged slow steps",
                                "The number of times a step of an invocation of a model on a node took longer than its warning threshold in the window."),
                            m => m.Of("warnings"))
                    ]),
                new FirstResponderAggregateBinding(
                    new FirstResponderAggregate("EntityAnalysisAsynchronousQueueBalance", "CreatedDate",
                        ["\"Instance\""],
                        [
                            new FirstResponderMeasure("invoke", FirstResponderMeasureKind.Latest,
                                "\"AsynchronousInvoke\""),
                            new FirstResponderMeasure("overdue", FirstResponderMeasureKind.Maximum,
                                "\"AsynchronousImplicitAsyncOverdue\""),
                            new FirstResponderMeasure("cases", FirstResponderMeasureKind.Latest, "\"CaseCreation\""),
                            new FirstResponderMeasure("notifications", FirstResponderMeasureKind.Latest,
                                "\"Notification\""),
                            new FirstResponderMeasure("webhooks", FirstResponderMeasureKind.Latest, "\"Webhook\""),
                            new FirstResponderMeasure("tagging", FirstResponderMeasureKind.Latest, "\"Tagging\"")
                        ]),
                    [
                        new FirstResponderCheckBinding(
                            new FirstResponderCheck("Engine.AsynchronousInvokeBacklog", FirstResponderFamily.Engine,
                                FirstResponderSeverity.Alert, FirstResponderComparison.AtOrAbove, 1000, "count",
                                "Asynchronous invocations are backing up",
                                "The number of asynchronous invocations waiting on a node at the last sample in the window."),
                            m => m.Of("invoke")),
                        new FirstResponderCheckBinding(
                            new FirstResponderCheck("Engine.ImplicitAsyncOverdueMaximum", FirstResponderFamily.Engine,
                                FirstResponderSeverity.Alert, FirstResponderComparison.Above, 50, "count",
                                "Many timed out invocations were still running",
                                "The most invocations a node had running in the background after timing out for their caller, at a sample in the window. A node that is not keeping up accumulates them."),
                            m => m.Of("overdue")),
                        new FirstResponderCheckBinding(
                            new FirstResponderCheck("Engine.CaseCreationBacklog", FirstResponderFamily.Engine,
                                FirstResponderSeverity.Alert, FirstResponderComparison.AtOrAbove, 1000, "count",
                                "Case creation is backing up",
                                "The number of cases waiting to be created on a node at the last sample in the window."),
                            m => m.Of("cases")),
                        new FirstResponderCheckBinding(
                            new FirstResponderCheck("Engine.NotificationBacklog", FirstResponderFamily.Engine,
                                FirstResponderSeverity.Alert, FirstResponderComparison.AtOrAbove, 1000, "count",
                                "Notifications are backing up",
                                "The number of notifications waiting to be sent on a node at the last sample in the window."),
                            m => m.Of("notifications")),
                        new FirstResponderCheckBinding(
                            new FirstResponderCheck("Engine.WebhookBacklog", FirstResponderFamily.Engine,
                                FirstResponderSeverity.Alert, FirstResponderComparison.AtOrAbove, 1000, "count",
                                "Webhooks are backing up",
                                "The number of webhooks waiting to be sent on a node at the last sample in the window."),
                            m => m.Of("webhooks")),
                        new FirstResponderCheckBinding(
                            new FirstResponderCheck("Engine.TaggingBacklog", FirstResponderFamily.Engine,
                                FirstResponderSeverity.Alert, FirstResponderComparison.AtOrAbove, 1000, "count",
                                "Tagging is backing up",
                                "The number of tags waiting to be written on a node at the last sample in the window."),
                            m => m.Of("tagging"))
                    ])
            ]);
        }
    }
}