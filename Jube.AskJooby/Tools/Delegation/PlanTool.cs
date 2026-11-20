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

using System.ComponentModel;
using System.Globalization;
using System.Text.Json;
using System.Threading.Channels;
using Jube.AskJooby.Agents.Basic;
using Jube.AskJooby.Agents.Models;
using Jube.AskJooby.Observability.Interfaces;
using Jube.AskJooby.Planning;
using Jube.AskJooby.Planning.Models;

namespace Jube.AskJooby.Tools.Delegation
{
    public sealed record PlanStep(
        [property: Description("What this step does, in one line.")]
        string Step,
        [property: Description(
            "The specialist agentType this step is handed to, or left empty if you will answer this step " +
            "yourself.")]
        string? Specialist,
        [property: Description(
            "How you will know this step worked -- a concrete result you can observe, not 'it is done'.")]
        string Check,
        [property: Description(
            "The stable (domain) that owns the specialist, such as model-risk or case-analyst. Left empty " +
            "it is filled in from the specialist; name it only when the specialist is not one of a stable's " +
            "own.")]
        string? Stable = null,
        [property: Description(
            "Where this step stands: pending, in_progress, done, blocked or skipped. Mark the step you are " +
            "on in_progress and a finished step done once its check has passed. Left empty it is pending.")]
        string? Status = null);

    public sealed class PlanTool(
        ITurnActivityLedger ledger,
        string? ownerStable = null,
        PlanningOptions? options = null,
        IRunRecorder? recorder = null,
        string? runId = null,
        ChannelWriter<AgentStreamItem>? channel = null)
    {
        public const string ToolName = "WritePlan";

        private static readonly IReadOnlySet<string> stables =
            new HashSet<string>(AgentDefinitions.HierarchyDomainOf.Values, StringComparer.OrdinalIgnoreCase);

        private readonly PlanningOptions planning = options ?? PlanningOptions.Default;

        [Description(
            "Keeps the plan for this turn, and resends it each time it changes. List every step in the order " +
            "it will run with the specialist it goes to (or none, if you answer it yourself), the stable " +
            "that owns that specialist, how you will know it worked, and where it stands: pending, " +
            "in_progress, done, blocked or skipped. The first call writes the plan; each later call sends " +
            "the whole list again with the statuses brought up to date. Mark the step you are on " +
            "in_progress and a step done when its check passes. Changing the steps themselves is a replan, " +
            "which needs a reason and is allowed only a couple of times a turn. Sending Joobriks to more " +
            "than one stable at once is refused until a plan exists, and once a plan exists a handover to a " +
            "stable it does not name is refused.")]
        public async Task<string> WritePlan(
            [Description("The turn's plan, in the order its steps will run, each with its current status.")]
            List<PlanStep> steps,
            [Description("Why the steps changed, when this call replaces earlier steps. Leave empty when only " +
                         "statuses changed.")]
            string? reason = null,
            CancellationToken token = default)
        {
            if (steps.Count < 1 || steps.Count > planning.MaxSteps)
            {
                throw new ArgumentException(
                    $"WritePlan needs between 1 and {planning.MaxSteps} steps, and was given {steps.Count}.");
            }

            if (steps.Any(step => string.IsNullOrWhiteSpace(step.Step) || string.IsNullOrWhiteSpace(step.Check)))
            {
                throw new ArgumentException(
                    "Every step needs a description of what it does and a check that shows it worked.");
            }

            var resolved = steps.Select(Resolve).ToList();

            if (ownerStable is not null)
            {
                var foreign = resolved.FirstOrDefault(r =>
                    !string.IsNullOrWhiteSpace(r.Step.Specialist)
                    && !string.Equals(r.Stable, ownerStable, StringComparison.OrdinalIgnoreCase));

                if (foreign.Step is not null)
                {
                    throw new ArgumentException(
                        $"{foreign.Step.Specialist} is not one of this stable's own specialists. Hand that step " +
                        "back to Jooby rather than planning it here.");
                }
            }

            var states = new List<PlanStepState>();

            for (var i = 0; i < resolved.Count; i++)
            {
                var (step, stable) = resolved[i];

                if (!PlanText.TryParseStatus(step.Status, out var status))
                {
                    throw new ArgumentException(
                        $"{step.Status} is not a status. Use pending, in_progress, done, blocked or skipped.");
                }

                states.Add(new PlanStepState(i + 1, step.Step.Trim(),
                    string.IsNullOrWhiteSpace(step.Specialist) ? null : step.Specialist.Trim(), stable,
                    step.Check.Trim(), status));
            }

            var cleanReason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();

            var result = ledger.PlanOf(ownerStable).Apply(states, cleanReason, planning.MaxReplansPerTurn);

            if (result.Outcome == PlanApplyOutcome.Refused)
            {
                await RecordEventAsync(PlanEventKind.Refusal, JsonSerializer.Serialize(new
                {
                    reason = "ReplanCap",
                    replans = result.Replans,
                    current = result.Snapshot.Current?.Number
                }), token).ConfigureAwait(false);

                return RefuseReplan(result);
            }

            await AnnounceAsync(result, cleanReason, token).ConfigureAwait(false);

            return Describe(result);
        }

        private async Task AnnounceAsync(PlanApplyResult result, string? reason, CancellationToken token)
        {
            if (ownerStable is not null)
            {
                return;
            }

            var json = PlanText.ToJson(result.Snapshot, reason, result.Changes,
                result.Outcome == PlanApplyOutcome.Replanned);

            await RecordEventAsync(
                result.Outcome == PlanApplyOutcome.Created ? PlanEventKind.PlanWritten : PlanEventKind.PlanUpdated,
                json, token).ConfigureAwait(false);

            if (channel is not null)
            {
                await channel.WriteAsync(new AgentStreamItem(
                    AgentStreamItemKind.Plan,
                    $"Plan: {result.Snapshot.DoneCount.ToString(CultureInfo.InvariantCulture)} of "
                    + $"{result.Snapshot.Steps.Count.ToString(CultureInfo.InvariantCulture)} steps done",
                    Detail: json), token).ConfigureAwait(false);
            }
        }

        private async Task RecordEventAsync(PlanEventKind kind, string json, CancellationToken token)
        {
            if (ownerStable is not null || recorder is null || runId is null)
            {
                return;
            }

            await recorder.RecordTurnEventAsync(runId, (int)kind, json, token).ConfigureAwait(false);
        }

        private static string Describe(PlanApplyResult result)
        {
            var plan = PlanText.Render(result.Snapshot);

            return result.Outcome switch
            {
                PlanApplyOutcome.Created =>
                    "Plan recorded for this turn. Carry it out in order, mark the step you are on in_progress, "
                    + "and check each step before the next.\n" + plan,
                PlanApplyOutcome.Replanned =>
                    $"Plan changed (revision {result.Snapshot.Revision.ToString(CultureInfo.InvariantCulture)}). "
                    + "Carry on from the step marked in_progress.\n" + plan,
                _ =>
                    $"Plan updated (revision {result.Snapshot.Revision.ToString(CultureInfo.InvariantCulture)}). "
                    + CurrentLine(result.Snapshot) + "\n" + plan
            };
        }

        private static string CurrentLine(PlanSnapshot snapshot)
        {
            return snapshot.Current is { } current
                ? $"You are on step {current.Number.ToString(CultureInfo.InvariantCulture)}: {current.Step}."
                : "Every step is settled, so answer the caller now.";
        }

        private static string RefuseReplan(PlanApplyResult result)
        {
            var current = result.Snapshot.Current is { } step
                ? $"You are on step {step.Number.ToString(CultureInfo.InvariantCulture)}: {step.Step}. "
                : string.Empty;

            return $"The plan has already been changed {result.Replans.ToString(CultureInfo.InvariantCulture)} "
                   + "time(s) this turn, which is as many as are allowed, so it stays as it is. "
                   + current
                   + "Carry on with it and mark each step done when its check passes, or answer now with what you have.";
        }

        private static (PlanStep Step, string? Stable) Resolve(PlanStep step)
        {
            if (string.IsNullOrWhiteSpace(step.Specialist))
            {
                return (step, null);
            }

            var owner = AgentDefinitions.HierarchyDomainOf.GetValueOrDefault(step.Specialist);

            if (owner is not null)
            {
                if (!string.IsNullOrWhiteSpace(step.Stable)
                    && !string.Equals(step.Stable, owner, StringComparison.OrdinalIgnoreCase))
                {
                    throw new ArgumentException(
                        $"{step.Specialist} belongs to the {owner} stable, not {step.Stable}. Correct the step's stable.");
                }

                return (step, owner);
            }

            if (string.IsNullOrWhiteSpace(step.Stable))
            {
                return (step, null);
            }

            if (!stables.Contains(step.Stable))
            {
                throw new ArgumentException(
                    $"{step.Stable} is not a stable. Name one of: {string.Join(", ", stables.Order())}.");
            }

            return (step, step.Stable);
        }
    }
}
