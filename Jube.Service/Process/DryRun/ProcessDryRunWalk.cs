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

using Jube.Process.Abstractions;
using Jube.Process.Abstractions.Interfaces;
using Jube.Process.Guard;
using Jube.Service.Process.DryRun.Models;
using Jube.Service.Process.Models;
using Jube.Service.Process.Tools;
using Newtonsoft.Json;

namespace Jube.Service.Process.DryRun
{
    internal sealed class ProcessDryRunWalk
    {
        private const string BoundaryPrefix = "boundary:";

        private readonly HashSet<string> decided = new(StringComparer.Ordinal);
        private readonly List<ProcessDryRunDecision> decisions = [];
        private readonly Dictionary<string, List<ProcessDiagramFlow>> incoming = new(StringComparer.Ordinal);
        private readonly Dictionary<string, int> arrivals = new(StringComparer.Ordinal);
        private readonly ProcessDryRunInput input;
        private readonly List<string> flowsTaken = [];
        private readonly ProcessDiagramModel model;
        private readonly Dictionary<string, ProcessDiagramNode> nodes;
        private readonly Dictionary<string, List<ProcessDiagramFlow>> outgoing = new(StringComparer.Ordinal);
        private readonly IReadOnlyDictionary<string, TaskPolicy> policies;
        private readonly Queue<string> queue = new();
        private readonly HashSet<string> seenStates = new(StringComparer.Ordinal);
        private readonly List<ProcessDryRunSimulated> simulated = [];
        private readonly List<ProcessDryRunStep> steps = [];
        private readonly IProcessToolCatalogue? tools;
        private readonly Dictionary<string, object?> variables = new(StringComparer.Ordinal);
        private readonly HashSet<string> visited = new(StringComparer.Ordinal);
        private string? outcome;
        private string? outcomeElementId;
        private ProcessDryRunProblem? problem;

        public ProcessDryRunWalk(ProcessDryRunPlan plan, ProcessDryRunInput input, IProcessToolCatalogue? tools)
        {
            model = plan.Model;
            policies = plan.Policies;
            this.input = input;
            this.tools = tools;

            nodes = model.Nodes.ToDictionary(n => n.Id, StringComparer.Ordinal);

            foreach (var flow in model.Flows)
            {
                if (!outgoing.TryGetValue(flow.Source, out var leaving))
                {
                    outgoing[flow.Source] = leaving = [];
                }

                leaving.Add(flow);

                if (!incoming.TryGetValue(flow.Target, out var arriving))
                {
                    incoming[flow.Target] = arriving = [];
                }

                arriving.Add(flow);
            }

            foreach (var (name, value) in input.Variables)
            {
                variables[name] = value;
            }
        }

        public ProcessDryRunResult Run()
        {
            var start = model.Nodes.FirstOrDefault(n => n is { Kind: "startEvent", EventKind: null })
                        ?? model.Nodes.FirstOrDefault(n => n.Kind == "startEvent");

            if (start is null)
            {
                problem = new ProcessDryRunProblem(null, "NoStart", "The process has no start event to begin from.");
            }
            else
            {
                queue.Enqueue(start.Id);
            }

            var iterations = 0;

            while (problem is null)
            {
                if (queue.Count == 0)
                {
                    if (ReleaseInclusiveJoin())
                    {
                        continue;
                    }

                    break;
                }

                if (++iterations > ProcessDryRunner.MaximumSteps)
                {
                    problem = new ProcessDryRunProblem(queue.Peek(), "TooManySteps",
                        $"The walk stopped after {ProcessDryRunner.MaximumSteps} steps without finishing, so the process may loop for ever.");

                    break;
                }

                if (!seenStates.Add(StateKey()))
                {
                    var repeated = nodes.GetValueOrDefault(queue.Peek());

                    problem = new ProcessDryRunProblem(queue.Peek(), "LoopDetected",
                        $"The process came back to '{repeated?.Label}' with nothing changed since the last time, so it would loop for ever.");

                    break;
                }

                var id = queue.Dequeue();

                if (!nodes.TryGetValue(id, out var node))
                {
                    problem = new ProcessDryRunProblem(id, "BrokenFlow",
                        $"An arrow points at '{id}', which is not a step.");

                    break;
                }

                Visit(node);
            }

            if (problem is not null)
            {
                return BuildResult();
            }

            var stuck = arrivals.Where(a => a.Value > 0 && nodes[a.Key].Kind == "parallelGateway").Select(a => a.Key)
                .FirstOrDefault();

            if (stuck is not null)
            {
                problem = new ProcessDryRunProblem(stuck, "JoinNeverCompletes",
                    $"'{nodes[stuck].Label}' waits for branches that never arrive, so the process would stand still there.");
            }

            return BuildResult();

            ProcessDryRunResult BuildResult()
            {
                return new ProcessDryRunResult(problem is null, outcome, outcomeElementId, problem, steps, flowsTaken,
                    [
                        .. variables.OrderBy(v => v.Key, StringComparer.Ordinal)
                            .Select(v => new ProcessDryRunVariable(v.Key, ProcessDryRunValues.Display(v.Value)))
                    ],
                    decisions, simulated,
                    [
                        .. model.Nodes.Where(n => !visited.Contains(n.Id))
                            .Select(n => new ProcessDryRunUnreached(n.Id, n.Label))
                    ]);
            }
        }

        private string StateKey()
        {
            return string.Join('\u001f', queue) + "\u001e" + string.Join('\u001f',
                variables.OrderBy(v => v.Key, StringComparer.Ordinal)
                    .Select(v => v.Key + "=" + ProcessDryRunValues.Display(v.Value)));
        }

        private List<ProcessDiagramFlow> Leaving(string id)
        {
            return outgoing.TryGetValue(id, out var flows) ? flows : [];
        }

        private void Take(ProcessDiagramFlow flow)
        {
            flowsTaken.Add(flow.Id);
            queue.Enqueue(flow.Target);
        }

        private void Continue(ProcessDiagramNode node)
        {
            foreach (var flow in Leaving(node.Id))
            {
                Take(flow);
            }
        }

        private void Record(ProcessDiagramNode node, string sentence, string? flowId = null)
        {
            steps.Add(new ProcessDryRunStep(steps.Count + 1, node.Id, node.Label, node.Kind, sentence, flowId));
        }

        private void Stop(ProcessDiagramNode node, string code, string message)
        {
            problem = new ProcessDryRunProblem(node.Id, code, message);
        }

        private void Visit(ProcessDiagramNode node)
        {
            visited.Add(node.Id);

            switch (node.Kind)
            {
                case "startEvent":
                    Record(node, $"The process starts at '{node.Label}'.");
                    Continue(node);

                    break;
                case "endEvent":
                    End(node);

                    break;
                case "userTask":
                    UserTask(node);

                    break;
                case "exclusiveGateway":
                    Exclusive(node);

                    break;
                case "inclusiveGateway":
                    Inclusive(node);

                    break;
                case "parallelGateway":
                    Parallel(node);

                    break;
                case "eventBasedGateway":
                    EventBased(node);

                    break;
                case "intermediateCatchEvent":
                    Record(node, Waiting(node) + " The simulation lets it happen straight away.");
                    Continue(node);

                    break;
                case "intermediateThrowEvent":
                    Record(node, $"'{node.Label}' would raise an event. Nothing is sent.");
                    Continue(node);

                    break;
                case "boundaryEvent":
                    Record(node, $"'{node.Label}' fires.");
                    Continue(node);

                    break;
                default:
                    Service(node);

                    break;
            }
        }

        private void End(ProcessDiagramNode node)
        {
            Record(node, $"The process ends at '{node.Label}'.");

            if (outcome is null)
            {
                outcome = node.Label;
                outcomeElementId = node.Id;
            }

            if (node.EventKind == "terminate")
            {
                queue.Clear();
            }
        }

        private static string Waiting(ProcessDiagramNode node)
        {
            return node.EventKind switch
            {
                "timer" => $"It would wait for the timer {node.EventDetail}.",
                "message" => $"It would wait for the message '{node.EventDetail}'.",
                _ => "It would wait for an event."
            };
        }

        private string? Chosen(string key)
        {
            return input.Choices.GetValueOrDefault(key);
        }

        private void UserTask(ProcessDiagramNode node)
        {
            var policy = policies.GetValueOrDefault(node.Id);
            var options = (policy?.Outcomes ?? []).Select(item => new ProcessDryRunOption(item.Key, item.Label))
                .ToList();

            options.AddRange(model.Nodes.Where(n => n.Kind == "boundaryEvent" && n.AttachedTo == node.Id
                                                                              && n.EventKind is "timer" or "message")
                .Select(boundary => new ProcessDryRunOption(BoundaryPrefix + boundary.Id,
                    $"{(boundary.EventKind == "timer" ? "Time runs out" : "Message arrives")}: {boundary.Label}")));

            if (options.Count == 0)
            {
                options.Add(new ProcessDryRunOption("done", "Done"));
            }

            var used = Chosen(node.Id) ?? options[0].Key;

            if (decided.Add(node.Id))
            {
                decisions.Add(new ProcessDryRunDecision(node.Id, node.Label, "task", options, used));
            }

            var picked = options.FirstOrDefault(o => o.Key == used);

            if (picked is null)
            {
                Stop(node, "ChoiceNotOffered",
                    $"'{used}' is not something '{node.Label}' offers. It offers: {string.Join(", ", options.Select(o => o.Key))}.");

                return;
            }

            var who = string.IsNullOrWhiteSpace(node.CandidateGroups)
                ? "a person"
                : $"a person in {node.CandidateGroups}";
            var instruction = string.IsNullOrWhiteSpace(policy?.Documentation)
                ? string.Empty
                : $" Instruction: {policy.Documentation}";

            if (used.StartsWith(BoundaryPrefix, StringComparison.Ordinal))
            {
                var boundary = nodes[used[BoundaryPrefix.Length..]];

                Record(node,
                    $"'{node.Label}' would wait for {who}, but the simulation lets it time out or be interrupted by '{boundary.Label}'.{instruction}");
                visited.Add(boundary.Id);
                Record(boundary, $"'{boundary.Label}' fires.");
                Continue(boundary);

                return;
            }

            variables[ProcessVariableNames.Prefix(node.Id, "completedBy")] = "(simulated)";

            if (policy is { Outcomes.Count: > 0 })
            {
                variables[ProcessVariableNames.Prefix(node.Id, "outcome")] = used;

                if (policy.Outcomes.First(o => o.Key == used).NeedsReason)
                {
                    variables[ProcessVariableNames.Prefix(node.Id, "reason")] = "(simulated reason)";
                }

                Record(node,
                    $"'{node.Label}' asks {who} to choose an outcome. The simulation chose '{picked.Label}'.{instruction}");
            }
            else
            {
                Record(node, $"'{node.Label}' asks {who} to do the work and press Done.{instruction}");
            }

            Continue(node);
        }

        private string Condition(ProcessDiagramFlow flow, out bool? result)
        {
            result = null;

            if (string.IsNullOrWhiteSpace(flow.Condition))
            {
                return string.Empty;
            }

            var evaluation = ProcessExpressionEvaluator.EvaluateCondition(flow.Condition, variables);

            if (!evaluation.Succeeded)
            {
                return evaluation.Problem ?? "it could not be worked out";
            }

            result = (bool)evaluation.Value!;

            return string.Empty;
        }

        private List<ProcessDiagramFlow>? Matching(ProcessDiagramNode node, bool firstOnly)
        {
            var matched = new List<ProcessDiagramFlow>();

            foreach (var flow in Leaving(node.Id).Where(f => f.Id != node.DefaultFlow))
            {
                var reason = Condition(flow, out var result);

                if (reason.Length > 0)
                {
                    Stop(node, "ConditionNotEvaluated",
                        $"The condition on '{flow.Label}' leaving '{node.Label}' could not be worked out: {reason}. Condition: {flow.Condition}");

                    return null;
                }

                if (result is false)
                {
                    continue;
                }

                matched.Add(flow);

                if (firstOnly)
                {
                    break;
                }
            }

            return matched;
        }

        private void Exclusive(ProcessDiagramNode node)
        {
            var leaving = Leaving(node.Id);

            switch (leaving.Count)
            {
                case 0:
                    Record(node, $"'{node.Label}' has nothing leaving it.");

                    return;
                case 1 when string.IsNullOrWhiteSpace(leaving[0].Condition):
                    Record(node, $"'{node.Label}' passes straight on along '{leaving[0].Label}'.", leaving[0].Id);
                    Take(leaving[0]);

                    return;
            }

            var matched = Matching(node, true);

            if (matched is null)
            {
                return;
            }

            var chosen = matched.FirstOrDefault();
            var because = chosen is null
                ? string.Empty
                : string.IsNullOrWhiteSpace(chosen.Condition)
                    ? " because it has no condition"
                    : $" because {chosen.Condition} was true";

            if (chosen is null)
            {
                chosen = leaving.FirstOrDefault(f => f.Id == node.DefaultFlow);
                because = " because no condition was true, so it is the default";
            }

            if (chosen is null)
            {
                Stop(node, "NoBranchTaken",
                    $"No condition leaving '{node.Label}' was true and it has no default arrow, so the process would be stuck there.");

                return;
            }

            Record(node, $"'{node.Label}' chose '{chosen.Label}'{because}.", chosen.Id);
            Take(chosen);
        }

        private void Inclusive(ProcessDiagramNode node)
        {
            var arriving = incoming.TryGetValue(node.Id, out var inbound) ? inbound.Count : 0;

            if (arriving > 1)
            {
                arrivals[node.Id] = arrivals.GetValueOrDefault(node.Id) + 1;

                if (arrivals[node.Id] < arriving && queue.Count > 0)
                {
                    return;
                }

                arrivals[node.Id] = 0;
            }

            FireInclusive(node);
        }

        private void FireInclusive(ProcessDiagramNode node)
        {
            var matched = Matching(node, false);

            if (matched is null)
            {
                return;
            }

            if (matched.Count == 0 && Leaving(node.Id).FirstOrDefault(f => f.Id == node.DefaultFlow) is { } fallback)
            {
                matched.Add(fallback);
            }

            if (matched.Count == 0)
            {
                Stop(node, "NoBranchTaken",
                    $"No condition leaving '{node.Label}' was true and it has no default arrow, so the process would be stuck there.");

                return;
            }

            Record(node,
                $"'{node.Label}' took every branch whose condition was true: {string.Join(", ", matched.Select(f => $"'{f.Label}'"))}.");

            foreach (var flow in matched)
            {
                Take(flow);
            }
        }

        private bool ReleaseInclusiveJoin()
        {
            var waiting = arrivals.Where(a => a.Value > 0 && nodes[a.Key].Kind == "inclusiveGateway")
                .Select(a => a.Key).FirstOrDefault();

            if (waiting is null)
            {
                return false;
            }

            arrivals[waiting] = 0;
            FireInclusive(nodes[waiting]);

            return true;
        }

        private void Parallel(ProcessDiagramNode node)
        {
            var arriving = incoming.TryGetValue(node.Id, out var inbound) ? inbound.Count : 0;

            if (arriving > 1)
            {
                arrivals[node.Id] = arrivals.GetValueOrDefault(node.Id) + 1;

                if (arrivals[node.Id] < arriving)
                {
                    return;
                }

                arrivals[node.Id] = 0;
                Record(node,
                    $"'{node.Label}' waited for all {arriving} branches to arrive and lets the process go on.");
            }
            else
            {
                Record(node, $"'{node.Label}' starts every branch leaving it at once.");
            }

            Continue(node);
        }

        private void EventBased(ProcessDiagramNode node)
        {
            var targets = Leaving(node.Id).Select(f => (Flow: f, Target: nodes.GetValueOrDefault(f.Target)))
                .Where(t => t.Target is not null).ToList();

            if (targets.Count == 0)
            {
                Record(node, $"'{node.Label}' has nothing leaving it.");

                return;
            }

            var options = targets.Select(t => new ProcessDryRunOption(t.Target!.Id,
                    $"{t.Target.Label} ({t.Target.EventKind switch
                    {
                        "timer" => "timer " + t.Target.EventDetail,
                        "message" => "message " + t.Target.EventDetail,
                        _ => t.Target.Kind
                    }})"))
                .ToList();

            var used = Chosen(node.Id) ?? options[0].Key;

            if (decided.Add(node.Id))
            {
                decisions.Add(new ProcessDryRunDecision(node.Id, node.Label, "wait", options, used));
            }

            var picked = targets.FirstOrDefault(t => t.Target!.Id == used);

            if (picked.Flow is null)
            {
                Stop(node, "ChoiceNotOffered",
                    $"'{used}' is not something '{node.Label}' waits for. It waits for: {string.Join(", ", options.Select(o => o.Key))}.");

                return;
            }

            Record(node,
                $"'{node.Label}' would wait for whichever happens first: {string.Join("; ", options.Select(o => o.Label))}. The simulation took '{picked.Target!.Label}'.",
                picked.Flow.Id);
            Take(picked.Flow);
        }

        private List<ProcessDryRunVariable> Arguments(ProcessDiagramNode node)
        {
            var arguments = new List<ProcessDryRunVariable>();

            foreach (var parameter in node.Inputs)
            {
                string shown;

                if (parameter.Variable is null)
                {
                    shown = parameter.Value;
                }
                else
                {
                    var evaluation = ProcessExpressionEvaluator.EvaluateVariable(parameter.Variable, variables);

                    shown = evaluation.Succeeded
                        ? ProcessDryRunValues.Display(evaluation.Value)
                        : $"(could not be worked out: {evaluation.Problem})";
                }

                arguments.Add(new ProcessDryRunVariable(parameter.Name, shown));
            }

            return arguments;
        }

        private void Service(ProcessDiagramNode node)
        {
            if (input.FailingSteps.Contains(node.Id))
            {
                Fail(node);

                return;
            }

            switch (node.Kind)
            {
                case "callActivity":
                    Record(node,
                        $"'{node.Label}' would start the process '{node.CalledElement}' and wait for it to finish. It is not entered here.");
                    Continue(node);

                    return;
                case "subProcess":
                    Record(node, $"'{node.Label}' is an embedded sub process. Its inner steps are not walked.");
                    Continue(node);

                    return;
                case "businessRuleTask":
                    DecisionTable(node);

                    return;
            }

            var topic = node.Topic ?? string.Empty;
            var arguments = Arguments(node);
            var text = input.Results.GetValueOrDefault(node.Id);
            var result = string.IsNullOrWhiteSpace(text) ? "{}" : text;
            object? value;

            try
            {
                value = ProcessDryRunValues.FromJson(result);
            }
            catch (JsonException)
            {
                Stop(node, "SimulatedResultInvalid", $"The simulated result for '{node.Label}' is not valid JSON.");

                return;
            }

            var shown = arguments.Count == 0
                ? "no inputs"
                : string.Join(", ", arguments.Select(a => $"{a.Name} = {a.Value}"));

            if (topic.StartsWith(ProcessTopicCatalogue.ToolPrefix, StringComparison.Ordinal))
            {
                var tool = topic[ProcessTopicCatalogue.ToolPrefix.Length..];
                var spec = tools?.Find(tool);
                var access = spec is null ? "Unknown" : spec.IsWrite ? "Write" : "Read";

                simulated.Add(new ProcessDryRunSimulated(node.Id, node.Label, "tool", tool, access, arguments, result));
                variables[ProcessVariableNames.Prefix(node.Id, "ok")] = true;
                variables[ProcessVariableNames.Prefix(node.Id, "result")] = value;

                if (tool == ProcessNativeTools.LlmPromptName)
                {
                    ApplyAnswer(node, arguments, result, value);
                }

                Record(node, $"'{node.Label}' would call the tool {tool} ({access switch
                {
                    "Write" => "it changes data",
                    "Read" => "it only reads",
                    _ => "not in the catalogue"
                }}) with {shown}. Nothing is run; the simulated result is {ProcessDryRunValues.Display(value)}.");
            }
            else if (topic.StartsWith(ProcessTopicCatalogue.NotifyPrefix, StringComparison.Ordinal))
            {
                simulated.Add(
                    new ProcessDryRunSimulated(node.Id, node.Label, "notify", topic, "Write", arguments, "{}"));

                Record(node, $"'{node.Label}' would send a notice ({topic}) with {shown}. Nothing is sent.");
            }
            else if (topic.StartsWith(ProcessTopicCatalogue.AgentPrefix, StringComparison.Ordinal))
            {
                simulated.Add(
                    new ProcessDryRunSimulated(node.Id, node.Label, "agent", topic, "Read", arguments, result));
                ApplyObject(node, value);

                Record(node,
                    $"'{node.Label}' would ask the agent {topic[ProcessTopicCatalogue.AgentPrefix.Length..]} with {shown}. Nothing is asked; the simulated answer is {ProcessDryRunValues.Display(value)}.");
            }
            else
            {
                simulated.Add(
                    new ProcessDryRunSimulated(node.Id, node.Label, "step", topic, "Write", arguments, result));
                ApplyObject(node, value);

                Record(node,
                    $"'{node.Label}' would run the step {(topic.Length == 0 ? "(no topic)" : topic)} with {shown}. Nothing is run.");
            }

            foreach (var output in node.Outputs)
            {
                variables[output.Name] = output.Variable is null
                    ? output.Value
                    : ProcessExpressionEvaluator.EvaluateVariable(output.Variable, variables).Value;
            }

            Continue(node);
        }

        private void ApplyAnswer(ProcessDiagramNode node, List<ProcessDryRunVariable> arguments, string answer,
            object? value)
        {
            variables[ProcessVariableNames.Prefix(node.Id, LlmStepExecutor.AnswerVariable)] =
                value as string ?? answer;

            var fields = LlmPromptOutputs.Fields(
                arguments.FirstOrDefault(a => a.Name == LlmPromptTemplate.ResponseFieldsVariable)?.Value) ?? [];
            var parsed = value as Newtonsoft.Json.Linq.JObject ?? new Newtonsoft.Json.Linq.JObject();

            foreach (var field in fields)
            {
                variables[ProcessVariableNames.Prefix(node.Id, LlmPromptOutputs.VariableName(field))] =
                    LlmPromptOutputs.FieldValue(parsed, field);
            }
        }

        private void ApplyObject(ProcessDiagramNode node, object? value)
        {
            if (value is Newtonsoft.Json.Linq.JObject properties)
            {
                foreach (var property in properties.Properties())
                {
                    variables[ProcessVariableNames.Prefix(node.Id, property.Name)] =
                        ProcessDryRunValues.FromToken(property.Value);
                }
            }
            else if (value is not null)
            {
                variables[ProcessVariableNames.Prefix(node.Id, "result")] = value;
            }
        }

        private void DecisionTable(ProcessDiagramNode node)
        {
            var text = input.Results.GetValueOrDefault(node.Id);
            var target = node.ResultVariable;
            var supplied = !string.IsNullOrWhiteSpace(text);

            simulated.Add(new ProcessDryRunSimulated(node.Id, node.Label, "decision-table",
                node.Decision ?? string.Empty,
                "Read", [], supplied ? text! : string.Empty));

            if (supplied)
            {
                object? answer;

                try
                {
                    answer = ProcessDryRunValues.FromJson(text!);
                }
                catch (JsonException)
                {
                    Stop(node, "SimulatedResultInvalid", $"The simulated answer for '{node.Label}' is not valid JSON.");

                    return;
                }

                if (answer is Newtonsoft.Json.Linq.JObject { Count: 1 } single)
                {
                    answer = ProcessDryRunValues.FromToken(single.Properties().First().Value);
                }

                if (!string.IsNullOrEmpty(target))
                {
                    variables[target] = answer;
                }

                Record(node,
                    $"'{node.Label}' would look up the decision table '{node.Decision}'. The simulation supplied {ProcessDryRunValues.Display(answer)} for '{target}'.");
            }
            else
            {
                Record(node,
                    $"'{node.Label}' would look up the decision table '{node.Decision}'. No answer was supplied, so '{target}' stays unset.");
            }

            Continue(node);
        }

        private void Fail(ProcessDiagramNode node)
        {
            var catcher = model.Nodes.FirstOrDefault(n => n.Kind == "boundaryEvent" && n.AttachedTo == node.Id
                && n.EventKind == "error");

            if (catcher is null)
            {
                Record(node, $"'{node.Label}' fails, as you asked, and nothing catches the error.");
                Stop(node, "StepFailed",
                    $"'{node.Label}' fails and it has no error event attached, so the process would stop there with an incident.");

                return;
            }

            Record(node, $"'{node.Label}' fails, as you asked. Its error event '{catcher.Label}' catches it.");
            visited.Add(catcher.Id);
            Record(catcher, $"'{catcher.Label}' fires.");
            Continue(catcher);
        }
    }
}