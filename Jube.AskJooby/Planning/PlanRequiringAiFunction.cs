/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.
 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.
 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

using System.Text.Json;
using Jube.AskJooby.Observability.Interfaces;
using Jube.AskJooby.Planning.Models;
using Jube.AskJooby.Tools.Delegation;
using Jube.AskJooby.Tools.Health;
using Microsoft.Extensions.AI;

namespace Jube.AskJooby.Planning
{
    public sealed class PlanRequiringAiFunction(
        AIFunction inner,
        ITurnActivityLedger ledger,
        IRunRecorder? recorder = null,
        string? runId = null) : AIFunction
    {
        public const string Refusal =
            "No plan has been written for this turn, so this is not done yet. Call WritePlan first with 2 to 6 "
            + "steps, each naming the specialist it goes to (or none), how you will know it worked, and where it "
            + "stands, and mark the step you are on in_progress. Then carry on. If one retrieval or one call "
            + "answers the question, answer directly instead.";

        public const int PlanlessToolCalls = 2;

        public override string Name => inner.Name;
        public override string Description => inner.Description;
        public override JsonElement JsonSchema => inner.JsonSchema;
        public override JsonElement? ReturnJsonSchema => inner.ReturnJsonSchema;
        public override IReadOnlyDictionary<string, object?> AdditionalProperties => inner.AdditionalProperties;

        protected override async ValueTask<object?> InvokeCoreAsync(AIFunctionArguments arguments,
            CancellationToken cancellationToken)
        {
            if (!ledger.HasPlan && Name != PlanTool.ToolName && Name != CheckTurnHealthTool.ToolName
                && DueForPlan(ledger.NotePlanlessToolCall()) && ledger.TryClaimPlanRefusal())
            {
                if (recorder is not null && runId is not null)
                {
                    await recorder.RecordTurnEventAsync(runId, (int)PlanEventKind.Refusal,
                        JsonSerializer.Serialize(new { reason = "PlanRequired", tool = Name }), cancellationToken)
                        .ConfigureAwait(false);
                }

                return Refusal;
            }

            return await inner.InvokeAsync(arguments, cancellationToken).ConfigureAwait(false);
        }

        private bool DueForPlan(int attempt)
        {
            return Name is "SpawnAgent" or "SpawnAgents" || attempt > PlanlessToolCalls;
        }
    }
}
