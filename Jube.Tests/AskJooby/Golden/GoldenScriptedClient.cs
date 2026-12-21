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
using System.Text.RegularExpressions;
using Jube.Test.AskJooby.Planning;
using Jube.Test.AskJooby.Scenario;
using Microsoft.Extensions.AI;
using Newtonsoft.Json.Linq;
using Jube.Service.Query.AskJoobyBenchmark.Models;

namespace Jube.Test.AskJooby.Golden
{
    public static partial class GoldenScriptedClient
    {
        private const string ChildMarker = "Your slice of it is:";
        private const int ResultCharacters = 700;

        [GeneratedRegex("(?:data_?pointer|pointer)[\"']?\\s*[:=]\\s*[\"']?([A-Za-z0-9_\\-:.]+)",
            RegexOptions.IgnoreCase)]
        private static partial Regex Pointer();

        [GeneratedRegex("\\s+")]
        private static partial Regex Whitespace();

        [GeneratedRegex("data_pointer: \"[^\"]*\"\\. ?")]
        private static partial Regex DataPointerClause();

        [GeneratedRegex("\\bId=([0-9]+)")]
        private static partial Regex Identifier();

        public static ScriptedModelClient Build(GoldenAsk ask)
        {
            var script = ask.Script!;
            var rootSteps = Expand(script.Steps);
            var spawns = Spawns(rootSteps).OrderBy(Depth).ToList();

            return new ScriptedModelClient((_, call) =>
            {
                var seen = ResultsSeen(call);

                if (!call.Saw(ChildMarker))
                {
                    return seen < rootSteps.Count
                        ? ToStep(rootSteps[seen], call)
                        : new ScriptStep.Text(Fill(script.Final, call));
                }

                var candidates = spawns.Where(spawn => call.Saw(spawn["task"]!.Value<string>()!)).ToList();
                var matched = candidates.FirstOrDefault(spawn => CanRun(spawn, call)) ?? candidates.FirstOrDefault();

                if (matched is null)
                {
                    return new ScriptStep.Text("The specialist has nothing to add.");
                }

                var childSteps = matched["childSteps"]!.Children<JObject>().ToList();

                return seen < childSteps.Count
                    ? ToStep(childSteps[seen], call)
                    : new ScriptStep.Text(Fill(matched["childFinal"]!.Value<string>()!, call));
            });
        }

        private static List<JObject> Expand(IEnumerable<JObject> steps)
        {
            var expanded = new List<JObject>();

            foreach (var step in steps)
            {
                if (step["sql"] is not null)
                {
                    expanded.Add(new JObject
                        { ["tool"] = "ValidateSqlQuery", ["args"] = new JObject { ["sql"] = step["sql"] } });
                    expanded.Add(step);
                }
                else if (step["spawn"] is JObject spawn)
                {
                    var copy = (JObject)spawn.DeepClone();
                    copy["childSteps"] = new JArray(Expand(copy["childSteps"]!.Children<JObject>()));
                    expanded.Add(new JObject { ["spawn"] = copy });
                }
                else
                {
                    expanded.Add(step);
                }
            }

            return expanded;
        }

        private static IEnumerable<JObject> Spawns(IEnumerable<JObject> steps)
        {
            foreach (var step in steps)
            {
                if (step["spawn"] is not JObject spawn)
                {
                    continue;
                }

                yield return spawn;

                foreach (var inner in Spawns(spawn["childSteps"]!.Children<JObject>()))
                {
                    yield return inner;
                }
            }
        }

        private static bool CanRun(JObject spawn, ModelCallRecord call)
        {
            if (call.ToolNames is null)
            {
                return true;
            }

            return spawn["childSteps"]!.Children<JObject>()
                .Select(step => step["spawn"] is not null ? "SpawnAgent" : step["tool"]?.Value<string>())
                .Where(name => name is not null)
                .All(name => call.ToolNames.Contains(name!));
        }

        private static int Depth(JObject spawn)
        {
            return 1 + spawn["childSteps"]!.Children<JObject>().Select(c => c["spawn"] is JObject s ? Depth(s) : 0)
                .DefaultIfEmpty(0).Max();
        }

        private static ScriptStep.ToolCall ToStep(JObject step, ModelCallRecord call)
        {
            if (step["plan"] is JArray plan)
            {
                return PlanScripts.WritePlanMixed([
                    .. plan.Select(p => p.Type == JTokenType.String
                        ? (p.Value<string>()!, "pending", null)
                        : (p["step"]!.Value<string>()!, "pending", p["specialist"]?.Value<string>()))
                ]);
            }

            if (step["sql"] is not null)
            {
                return ScriptedModelClient.Sql(step["sql"]!.Value<string>()!);
            }

            if (step["spawn"] is JObject spawn)
            {
                return PlanScripts.Spawn(spawn["agent"]!.Value<string>()!, spawn["task"]!.Value<string>()!);
            }

            var arguments = new Dictionary<string, object?>();

            foreach (var property in ((JObject)step["args"]!).Properties())
            {
                if (property.Value.Type != JTokenType.String)
                {
                    arguments[property.Name] = property.Value.ToObject<object>();

                    continue;
                }

                var filled = Fill(property.Value.Value<string>()!, call);

                arguments[property.Name] = long.TryParse(filled, out var number) ? number : filled;
            }

            return new ScriptStep.ToolCall(step["tool"]!.Value<string>()!, arguments);
        }

        private static string Fill(string text, ModelCallRecord call)
        {
            var results = call.Messages.SelectMany(m => m.Contents.OfType<FunctionResultContent>())
                .Select(r => r.Result?.ToString() ?? string.Empty).ToList();
            var last = results.LastOrDefault() ?? string.Empty;

            var excerpt = Whitespace().Replace(last, " ").Trim();
            excerpt = DataPointerClause().Replace(excerpt, string.Empty);

            var tail = excerpt.IndexOf(" Use InspectDataSchema", StringComparison.Ordinal);

            if (tail > 0)
            {
                excerpt = excerpt[..tail];
            }

            if (excerpt.Length > ResultCharacters)
            {
                excerpt = excerpt[..ResultCharacters] + "...";
            }

            var found = results.Select(r => Pointer().Match(r)).LastOrDefault(m => m.Success);

            var identifier = results.Select(r => Identifier().Match(r)).LastOrDefault(m => m.Success);

            return text.Replace("{result}", excerpt).Replace("{pointer}", found?.Groups[1].Value ?? string.Empty)
                .Replace("{caseid}", identifier?.Groups[1].Value ?? string.Empty);
        }

        private static int ResultsSeen(ModelCallRecord call)
        {
            return call.Messages.SelectMany(m => m.Contents.OfType<FunctionResultContent>()).Count();
        }
    }
}