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

using Jube.Data.Poco;

namespace Jube.Preservation
{
    public static class PreservationCoverage
    {
        public static readonly string[] CoveredPrefixes =
            [
                "ExhaustiveSearchInstance", "ExhaustiveInstance", "AdvancedAnalytics", "AskJoobyAnalytics", "Process",
                "WorkingCalendar", "CaseDecisionRequest"
            ];

        public static readonly IReadOnlyDictionary<Type, string> Excluded = new Dictionary<Type, string>
        {
            [typeof(AdvancedAnalyticsCache)] =
                "Transient. An expiring pointer store of packed input arrays: rows expire within the configured time to live, " +
                "are rebuilt on demand from the source data and are not a definition of the tenant's models.",
            [typeof(ExhaustiveSearchInstanceVersion)] =
                "Audit history. A copy of the instance row taken on each update, in the same way as the other Version tables, " +
                "which the export does not carry either.",
            [typeof(AskJoobyAnalyticsInstanceVersion)] =
                "Audit history. A copy of the instance row taken on each update, like the other Version tables. The approval " +
                "history itself is carried and replays against the preserved current version; an entity whose current version " +
                "was awaiting approval at export time imports still awaiting approval, without the superseded row copies.",
            [typeof(ProcessInstance)] =
                "Runtime data. A running or finished process of a case, tied to the engine's instance ids and the " +
                "environment's own case keys; meaningless in another environment and rebuilt as cases flow.",
            [typeof(ProcessStepLedger)] =
                "Runtime data. The ledger of the steps an instance ran, with agent answers and step output, belonging " +
                "to the instances of one environment.",
            [typeof(ProcessOutbox)] =
                "Runtime data. Events waiting to start or correlate processes, referring to the environment's own " +
                "cases; carrying them would fire stale events in the target.",
            [typeof(ProcessEmission)] =
                "Runtime data. The record of events a process emitted, referring to the environment's own cases.",
            [typeof(ProcessDecisionLog)] =
                "Runtime data. The inputs, outputs and matched rules of each decision evaluated for a case of the " +
                "source environment, tied to its case ids and engine instance ids; meaningless in another environment and " +
                "built again as processes run.",
            [typeof(ProcessTaskClaim)] =
                "Runtime data. Who holds a person task right now, keyed by an engine task id that exists only in the " +
                "source environment.",
            [typeof(ProcessTaskCompletion)] =
                "Runtime data. Who completed an engine task and when, keyed by engine task ids of the source environment.",
            [typeof(ProcessTaskEmail)] =
                "Runtime data. Which staff user was emailed about which engine task, keyed by engine task ids of the " +
                "source environment.",
            [typeof(CaseDecisionRequest)] =
                "Runtime data. A decision a process asked a person to make about a live case, with the case payload " +
                "and who decided; belongs to the cases of one environment."
        };
    }
}