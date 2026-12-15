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
using System.Threading.Tasks;
using Jube.AskJooby.Delegation.Models;
using Jube.AskJooby.Drift.Models;
using Jube.AskJooby.Governance;
using Jube.AskJooby.Governance.Models;
using Jube.AskJooby.Observability;
using Jube.AskJooby.Planning.Models;

namespace Jube.Test.AskJooby.Drift.Models
{
    internal sealed class TurnGovernorDriftHarness
    {
        public TurnGovernorDriftHarness(DriftMode mode, int window = 4)
        {
            Ledger = new TurnActivityLedger();

            Governor = new TurnGovernor(
                new TurnGovernorOptions(Drift: new DriftOptions(mode, SteerWindowCalls: window)), Ledger, null,
                new ManualTimeProvider());

            Governor.AttachSink(new TurnEventSink(TurnGovernorDriftTests.Ask,
                (kind, json) =>
                {
                    Events.Add((kind, json));

                    return Task.CompletedTask;
                }, Steers.Add));
        }

        public TurnActivityLedger Ledger { get; }
        public TurnGovernor Governor { get; }
        public List<(DriftEventKind Kind, string Json)> Events { get; } = [];
        public List<string> Steers { get; } = [];

        public Task<DriftVerdict> CallAsync()
        {
            Governor.RecordModelCall();

            return Governor.EvaluateDriftAsync();
        }

        public void Plan(params PlanStepStatus[] statuses)
        {
            Ledger.PlanOf(null).Apply(
            [
                .. statuses.Select((status, index) => new PlanStepState(index + 1, $"Step {index + 1}", null,
                    null, "Check", status))
            ], null, 2);
        }

        public void Wander()
        {
            Governor.RecordSpawn("assistant-admin", SpawnAlignment.OffPlan, true);
            Governor.RecordToolOutcome("SpawnAgent", true, "report", false);
        }
    }
}