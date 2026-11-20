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

using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using Jube.AskJooby.Governance.Interfaces;
using Jube.AskJooby.Guidance;
using Jube.AskJooby.Observability.Interfaces;
using Jube.AskJooby.Planning.Models;
using Jube.AskJooby.Resume;
using Jube.AskJooby.Resume.Models;
using Microsoft.Extensions.AI;

namespace Jube.AskJooby.Planning
{
    public sealed class TurnAnchorChatClient(
        IChatClient inner,
        ITurnActivityLedger ledger,
        PlanningOptions options,
        string? ownerStable,
        bool isRoot,
        string ask,
        ITurnGovernor? governor = null,
        IRunRecorder? recorder = null,
        string? runId = null,
        ResumeContext? resume = null) : IChatClient
    {
        public const string Marker = "[Turn anchor";

        private int calls;
        private bool anchored;

        public async Task<ChatResponse> GetResponseAsync(
            IEnumerable<ChatMessage> messages, ChatOptions? chatOptions = null,
            CancellationToken cancellationToken = default)
        {
            return await inner.GetResponseAsync(await WithAnchorAsync(messages, cancellationToken)
                .ConfigureAwait(false), chatOptions, cancellationToken).ConfigureAwait(false);
        }

        public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
            IEnumerable<ChatMessage> messages, ChatOptions? chatOptions = null,
            [EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            var withAnchor = await WithAnchorAsync(messages, cancellationToken).ConfigureAwait(false);

            await foreach (var update in inner
                               .GetStreamingResponseAsync(withAnchor, chatOptions, cancellationToken)
                               .ConfigureAwait(false))
            {
                yield return update;
            }
        }

        public object? GetService(Type serviceType, object? serviceKey = null)
        {
            return inner.GetService(serviceType, serviceKey);
        }

        public void Dispose()
        {
            inner.Dispose();
        }

        private async Task<IEnumerable<ChatMessage>> WithAnchorAsync(IEnumerable<ChatMessage> messages,
            CancellationToken token)
        {
            var call = Interlocked.Increment(ref calls);

            if (call == 1 && resume is not null)
            {
                return await WithResumeAsync(messages, call, resume, token).ConfigureAwait(false);
            }

            if (options.Anchor == AnchorMode.Off || call < 2
                || ledger.PlanOf(ownerStable).Current is not { } plan)
            {
                return messages;
            }

            var history = messages as IList<ChatMessage> ?? messages.ToList();
            var steered = history.Count > 0 && IsGuidance(history[^1]);
            var delegated = LastBatchWasDelegation(history);

            string? reason = null;

            if (steered)
            {
                reason = "steer";
            }
            else if (delegated)
            {
                reason = "delegation";
            }
            else if (options.Anchor == AnchorMode.Always)
            {
                reason = !anchored ? "first" : (call - 1) % options.AnchorEveryModelCalls == 0 ? "cadence" : null;
            }

            if (reason is null)
            {
                return messages;
            }

            anchored = true;

            var text = Build(plan, call);
            var anchor = new ChatMessage(ChatRole.User, text);
            var result = new List<ChatMessage>(history.Count + 1);

            result.AddRange(steered ? history.Take(history.Count - 1) : history);
            result.Add(anchor);

            if (steered)
            {
                result.Add(history[^1]);
            }

            await RecordAsync(call, reason, text.Length, token).ConfigureAwait(false);

            return result;
        }

        private async Task<IEnumerable<ChatMessage>> WithResumeAsync(IEnumerable<ChatMessage> messages, int call,
            ResumeContext context, CancellationToken token)
        {
            anchored = true;

            var text = ResumeBrief.Build(context, options.AnchorMaxAskCharacters);
            var history = messages as IList<ChatMessage> ?? messages.ToList();
            var result = new List<ChatMessage>(history.Count + 1);

            result.AddRange(history);
            result.Add(new ChatMessage(ChatRole.User, text));

            await RecordAsync(call, "resume", text.Length, token).ConfigureAwait(false);

            return result;
        }

        private string Build(PlanSnapshot plan, int call)
        {
            var quoted = ask.Length > options.AnchorMaxAskCharacters
                ? ask[..options.AnchorMaxAskCharacters].TrimEnd() + "..."
                : ask;

            var builder = new StringBuilder();

            builder.AppendLine($"{Marker}, added by the platform for this call only, not said by anyone]");
            builder.AppendLine(isRoot ? "The caller asked, verbatim:" : "Your assignment, verbatim:");
            builder.AppendLine(quoted);
            builder.AppendLine($"Your plan, revision {plan.Revision.ToString(CultureInfo.InvariantCulture)}:");
            builder.AppendLine(PlanText.RenderCompact(plan, 100));

            builder.AppendLine(plan.Current is { } current
                ? $"You are on step {current.Number.ToString(CultureInfo.InvariantCulture)}. Mark a step done when its check passes, and change the steps only with a stated reason."
                : "Every step is settled. Answer the caller now.");

            builder.Append(Budget(call));

            return builder.ToString();
        }

        private string Budget(int call)
        {
            var modelCalls = governor?.ModelCalls ?? call;

            var modelLimit = governor is null
                ? string.Empty
                : $" of {governor.Options.MaxModelCalls.ToString(CultureInfo.InvariantCulture)}";

            var toolLimit = governor is null
                ? string.Empty
                : $" of {governor.Options.MaxToolCalls.ToString(CultureInfo.InvariantCulture)}";

            return $"Used so far: {modelCalls.ToString(CultureInfo.InvariantCulture)}{modelLimit} model calls, "
                   + $"{ledger.ToolCalls.ToString(CultureInfo.InvariantCulture)}{toolLimit} tool calls, "
                   + $"{ledger.EvidenceItems.ToString(CultureInfo.InvariantCulture)} evidence items.";
        }

        private async Task RecordAsync(int call, string reason, int characters, CancellationToken token)
        {
            if (!isRoot || recorder is null || runId is null)
            {
                return;
            }

            await recorder.RecordTurnEventAsync(runId, (int)PlanEventKind.Anchored, JsonSerializer.Serialize(new
            {
                call,
                reason,
                characters
            }), token).ConfigureAwait(false);
        }

        private static bool IsGuidance(ChatMessage message)
        {
            return message.Role == ChatRole.User
                   && (message.Text ?? string.Empty).StartsWith(GuidanceInjectingChatClient.Preamble,
                       StringComparison.Ordinal);
        }

        private static bool LastBatchWasDelegation(IList<ChatMessage> history)
        {
            for (var i = history.Count - 1; i >= 0; i--)
            {
                var message = history[i];

                if (message.Role == ChatRole.Tool || IsGuidance(message))
                {
                    continue;
                }

                return message.Role == ChatRole.Assistant
                       && message.Contents.OfType<FunctionCallContent>()
                           .Any(c => c.Name is "SpawnAgent" or "SpawnAgents");
            }

            return false;
        }
    }
}
