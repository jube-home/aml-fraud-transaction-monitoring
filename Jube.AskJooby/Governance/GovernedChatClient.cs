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

using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Threading.Channels;
using Jube.AskJooby.Agents.Models;
using Jube.AskJooby.Drift.Models;
using Jube.AskJooby.Governance.Interfaces;
using Jube.AskJooby.Governance.Models;
using Microsoft.Extensions.AI;

namespace Jube.AskJooby.Governance
{
    public sealed class GovernedChatClient(
        IChatClient inner,
        ITurnGovernor governor,
        ChannelWriter<AgentStreamItem>? transcript = null,
        string? agentLabel = null) : DelegatingChatClient(inner)
    {
        private int wrapUpAnnounced;

        public override async Task<ChatResponse> GetResponseAsync(
            IEnumerable<ChatMessage> messages, ChatOptions? options = null,
            CancellationToken cancellationToken = default)
        {
            var (shapedMessages, shapedOptions) = await ShapeAsync(messages, options).ConfigureAwait(false);

            return await base.GetResponseAsync(shapedMessages, shapedOptions, cancellationToken)
                .ConfigureAwait(false);
        }

        public override async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
            IEnumerable<ChatMessage> messages, ChatOptions? options = null,
            [EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            var (shapedMessages, shapedOptions) = await ShapeAsync(messages, options).ConfigureAwait(false);

            await foreach (var update in base
                               .GetStreamingResponseAsync(shapedMessages, shapedOptions, cancellationToken)
                               .ConfigureAwait(false))
            {
                yield return update;
            }
        }

        private async Task<(IEnumerable<ChatMessage> Messages, ChatOptions? Options)> ShapeAsync(
            IEnumerable<ChatMessage> messages, ChatOptions? options)
        {
            governor.RecordModelCall();

            await governor.EvaluateDriftAsync().ConfigureAwait(false);

            await AnnounceHealthAsync().ConfigureAwait(false);

            var assessment = governor.Assess();

            if (assessment is { Level: TurnLevel.Hard, Reason: { } reason })
            {
                var stripped = options?.Clone() ?? new ChatOptions();
                stripped.Tools = null;
                stripped.ToolMode = null;

                if (Interlocked.CompareExchange(ref wrapUpAnnounced, 1, 0) == 0)
                {
                    await AnnounceAsync(
                            $"Wrapping up: {TurnGovernorMessages.Describe(reason)} has been reached.")
                        .ConfigureAwait(false);
                }

                return (messages.Append(new ChatMessage(ChatRole.User, TurnGovernorMessages.WrapUp(reason))),
                    stripped);
            }

            if (!governor.TryClaimSoftSteer(out var steer))
            {
                return (messages, options);
            }

            await AnnounceAsync("Nudged to answer with what it has.").ConfigureAwait(false);

            await governor.EmitAsync(DriftEventKind.SoftSteer, JsonSerializer.Serialize(new
            {
                reason = governor.LastSoftReason?.ToString()
            })).ConfigureAwait(false);

            return (messages.Append(new ChatMessage(ChatRole.User, steer)), options);
        }

        private async Task AnnounceHealthAsync()
        {
            if (transcript is null || !governor.HealthEnabled || !governor.TryTakeHealthChange(out var report))
            {
                return;
            }

            await transcript.WriteAsync(new AgentStreamItem(AgentStreamItemKind.Health, report.Summary,
                Health: report)).ConfigureAwait(false);
        }

        private async Task AnnounceAsync(string text)
        {
            if (transcript is null)
            {
                return;
            }

            var label = string.IsNullOrWhiteSpace(agentLabel) ? string.Empty : agentLabel + " ";

            if (label.Length > 0 && text.StartsWith("Nudged", StringComparison.Ordinal))
            {
                text = char.ToLowerInvariant(text[0]) + text[1..];
            }

            await transcript.WriteAsync(new AgentStreamItem(AgentStreamItemKind.Step, label + text))
                .ConfigureAwait(false);
        }
    }
}