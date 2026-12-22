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
using System.Threading.Tasks;
using Jube.Data.Query.Models;
using Jube.Engine.EntityAnalysisModelInvoke.Simulation;
using Jube.Parser;
using Jube.Parser.Models;
using Jube.Test.Infrastructure;

namespace Jube.Test.RuleParser
{
    internal static class RuleLanguageRunner
    {
        public static RuleParseResult Parse(string text, int type, RuleParseEnvironmentDto? environment = null)
        {
            return RuleParse.Execute(text, type, environment ?? RuleLanguageEnvironment.Create(), TestLog.NoOp,
                RuleParse.DefaultReferences());
        }

        public static RuleParseResult ParseForEngine(string text, int type,
            RuleParseEnvironmentDto? environment = null)
        {
            return RuleParse.Execute(text, type, environment ?? RuleLanguageEnvironment.Create(), TestLog.NoOp,
                RuleParse.EngineReferences(type), engineWrap: true);
        }

#pragma warning disable AsyncFixer01
        public static async Task<RuleRunResult> RunAsync(string text, int type,
#pragma warning restore AsyncFixer01
            IReadOnlyDictionary<string, string> values, Dictionary<string, List<string>>? lists = null,
            RuleParseEnvironmentDto? environment = null)
        {
            environment ??= RuleLanguageEnvironment.Create();

            var parsed = ParseForEngine(text, type, environment);

            if (!parsed.Compiled)
            {
                throw new InvalidOperationException(text + " did not compile: " + parsed.Message + " " +
                                                    string.Join(" | ", parsed.ErrorSpans.Select(s => s.Message)));
            }

            var fields = values.Keys.Select(name => new InvocationContextField(name, name[..name.IndexOf('.')],
                DataType(name, environment))).ToList();

            var context = InvocationContextBuilder.Blank(1, fields, [], false, DateTime.UtcNow);
            var errors = InvocationContextBuilder.Overlay(context, values);

            if (errors.Count > 0)
            {
                throw new InvalidOperationException(string.Join("; ", errors));
            }

            var inputs = RuleRunner.ToInputs(context, lists ?? new Dictionary<string, List<string>>
            {
                ["HighRiskTerms"] = ["GB", "FR"], ["HighRisk"] = ["IR", "KP"]
            });

            return await RuleRunner.RunAsync(parsed, type, false, inputs);
        }

        public static string DataType(string name, RuleParseEnvironmentDto environment)
        {
            var root = name[..name.IndexOf('.')];
            var key = name[(name.IndexOf('.') + 1)..];

            if (root is "Activation" or "ThresholdBreach")
            {
                return "boolean";
            }

            if (root != "Payload")
            {
                return "double";
            }

            return environment.RequestXPaths.TryGetValue(key, out var field)
                ? field.DataTypeId switch
                {
                    1 => "string",
                    2 => "integer",
                    4 => "datetime",
                    5 => "boolean",
                    _ => "double"
                }
                : "string";
        }
    }
}