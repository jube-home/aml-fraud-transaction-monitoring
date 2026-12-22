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
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.AI;

namespace Jube.Test.AskJooby.Scenario
{
    public sealed class ScriptedModelClient : IChatClient
    {
        public const string WrapUpTrigger = "no more tools are available";
        public const string DefaultWrapUpText = "SCRIPTED-WRAP-UP";

        private readonly List<ModelCallRecord> calls = [];
        private readonly Lock gate = new();
        private readonly List<(Func<ModelCallRecord, bool> Condition, ScriptStep Step)> rules = [];
        private readonly Func<int, ModelCallRecord, ScriptStep> script;
        private readonly List<string> utilityPrompts = [];
        private readonly List<(string Marker, string? Reply, bool Hang, bool Throw)> utilityRules = [];
        private int callsWithoutTools;
        private int streamingCalls;
        private int toolCalls;

        public ScriptedModelClient(Func<int, ModelCallRecord, ScriptStep> script, string wrapUpText = DefaultWrapUpText,
            string utilityText = "general")
        {
            this.script = script;
            WrapUpText = wrapUpText;
            UtilityText = utilityText;
        }

        public string WrapUpText { get; }

        public bool WrapUpHangs { get; set; }

        public string UtilityText { get; }

        public int StreamingCalls => Volatile.Read(ref streamingCalls);

        public int CallsWithoutTools => Volatile.Read(ref callsWithoutTools);

        public IReadOnlyList<string> UtilityPrompts
        {
            get
            {
                lock (gate)
                {
                    return [.. utilityPrompts];
                }
            }
        }

        public IReadOnlyList<ModelCallRecord> Calls
        {
            get
            {
                lock (gate)
                {
                    return [.. calls];
                }
            }
        }

        public IReadOnlyList<ModelCallRecord> CallsWithTools => [.. Calls.Where(c => c.HadTools)];

        public static ScriptedModelClient FromSteps(params ScriptStep[] steps)
        {
            return new ScriptedModelClient((index, _) =>
                index <= steps.Length ? steps[index - 1] : new ScriptStep.Text("Scripted answer."));
        }

        public static ScriptedModelClient Repeating(Func<int, ScriptStep> step)
        {
            return new ScriptedModelClient((index, _) => step(index));
        }

        public static ScriptStep.ToolCall Sql(string sql)
        {
            return new ScriptStep.ToolCall("RunSqlQuery", new Dictionary<string, object?>
            {
                ["sql"] = sql, ["label"] = "scripted"
            });
        }

        public ScriptedModelClient WhenUtilitySaw(string marker, string reply)
        {
            utilityRules.Add((marker, reply, false, false));

            return this;
        }

        public ScriptedModelClient HangUtilityWhenSaw(string marker)
        {
            utilityRules.Add((marker, null, true, false));

            return this;
        }

        public ScriptedModelClient FailUtilityWhenSaw(string marker)
        {
            utilityRules.Add((marker, null, false, true));

            return this;
        }

        public ScriptedModelClient When(Func<ModelCallRecord, bool> condition, ScriptStep step)
        {
            rules.Add((condition, step));

            return this;
        }

        public ScriptedModelClient WhenSaw(string marker, ScriptStep step)
        {
            return When(call => call.Saw(marker), step);
        }

        public Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null,
            CancellationToken cancellationToken = default)
        {
            var all = string.Join("\n", messages.Select(m => m.Text));
            var wrapUp = all.Contains(WrapUpTrigger, StringComparison.Ordinal);

            lock (gate)
            {
                utilityPrompts.Add(all);
            }

            foreach (var (marker, reply, hang, fail) in utilityRules)
            {
                if (!all.Contains(marker, StringComparison.Ordinal))
                {
                    continue;
                }

                if (hang)
                {
                    return HangAsync(cancellationToken);
                }

                return fail
                    ? throw new InvalidOperationException("Scripted utility failure.")
                    : Task.FromResult(new ChatResponse(new ChatMessage(ChatRole.Assistant, reply)));
            }

            if (wrapUp && WrapUpHangs)
            {
                return HangAsync(cancellationToken);
            }

            return Task.FromResult(new ChatResponse(new ChatMessage(ChatRole.Assistant,
                wrapUp ? WrapUpText + ": the best answer from what was gathered." : UtilityText)));
        }

        private static async Task<ChatResponse> HangAsync(CancellationToken cancellationToken)
        {
            await Task.Delay(Timeout.Infinite, cancellationToken);

            return new ChatResponse();
        }

        public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
            IEnumerable<ChatMessage> messages, ChatOptions? options = null,
            [EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            Interlocked.Increment(ref streamingCalls);

            var hasTools = options?.Tools is { Count: > 0 };
            var snapshot = messages.ToList();

            if (!hasTools)
            {
                Interlocked.Increment(ref callsWithoutTools);

                lock (gate)
                {
                    calls.Add(new ModelCallRecord(calls.Count + 1, false, snapshot));
                }

                yield return new ChatResponseUpdate(ChatRole.Assistant, WrapUpText + " without tools.");

                yield break;
            }

            var index = Interlocked.Increment(ref toolCalls);
            var record = new ModelCallRecord(index, true, snapshot,
                [.. options!.Tools!.Select(t => t.Name)]);

            lock (gate)
            {
                calls.Add(record);
            }

            await Task.Yield();

            var step = rules.FirstOrDefault(r => r.Condition(record)).Step ?? script(index, record);

            while (step is ScriptStep.Gate gateStep)
            {
                await gateStep.Release.WaitAsync(cancellationToken);

                step = gateStep.Then;
            }

            switch (step)
            {
                case ScriptStep.Hang:
                    await Task.Delay(Timeout.Infinite, cancellationToken);

                    yield break;
                case ScriptStep.Stall:
                    await Task.Delay(Timeout.Infinite, CancellationToken.None);

                    yield break;
                case ScriptStep.Throw failure:
                    throw new InvalidOperationException(failure.Message);
                case ScriptStep.Text text:
                    yield return new ChatResponseUpdate(ChatRole.Assistant, text.Content);

                    yield break;
                case ScriptStep.ToolCall call:
                    var arguments = new Dictionary<string, object?>(call.Arguments);

                    if (arguments.TryGetValue("sql", out var sql) && sql is string text2)
                    {
                        arguments["sql"] = text2.Replace("{call}",
                            index.ToString(System.Globalization.CultureInfo.InvariantCulture));
                    }

                    yield return new ChatResponseUpdate(ChatRole.Assistant,
                        [new FunctionCallContent($"call-{index}", call.Tool, arguments)]);

                    break;
            }
        }

        public object? GetService(Type serviceType, object? serviceKey = null)
        {
            return null;
        }

        public void Dispose()
        {
        }
    }
}