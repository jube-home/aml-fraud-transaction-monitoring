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
using System.Diagnostics;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using Jube.Dictionary;
using Jube.Engine.EntityAnalysisModelInvoke.Context.Extensions.AbstractionRulesWithSearchKeys;
using Jube.Engine.EntityAnalysisModelManager.BackgroundTasks.TaskStarters.Reprocessing;
using Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Models.Models;
using Jube.Engine.EntityAnalysisModelInvoke.Simulation.Models;
using Jube.GraphRecallProtocol;
using Jube.HttpAdaptationProtocol;
using Jube.Parser;
using Jube.Svirfd;
using Jube.Parser.Compiler;
using Jube.Parser.Models;
using log4net;

namespace Jube.Engine.EntityAnalysisModelInvoke.Simulation
{
    public sealed record RuleRunResult(object Value, Exception Error, bool TimedOut, long DurationMicroseconds);

    public static class RuleRunner
    {
        private static readonly ILog log = LogManager.GetLogger(typeof(RuleRunner));
        public static RuleSandbox Sandbox { get; } = new();

        public static RuleRunInputs ToInputs(InvocationContext context, Dictionary<string, List<string>> lists)
        {
            ArgumentNullException.ThrowIfNull(context);

            var inputs = new RuleRunInputs { Lists = lists ?? new Dictionary<string, List<string>>() };

            foreach (var (name, json) in context.SvirfdRecords)
            {
                inputs.Svirfd[name] = SvirfdJson.Deserialize(json);
            }

            foreach (var value in context.Values.Values)
            {
                if (value.Value == null)
                {
                    continue;
                }

                var key = value.Field.Key;

                switch (value.Field.Namespace)
                {
                    case "Payload":
                        AddPayload(inputs.Data, key, value.Value);
                        break;
                    case "Dictionary":
                        inputs.Kvp[key] = Convert.ToDouble(value.Value, CultureInfo.InvariantCulture);
                        break;
                    case "TTLCounter":
                        inputs.TtlCounter[key] = Convert.ToDouble(value.Value, CultureInfo.InvariantCulture);
                        break;
                    case "Abstraction":
                        inputs.Abstraction[key] = Convert.ToDouble(value.Value, CultureInfo.InvariantCulture);
                        break;
                    case "AbstractionCalculation":
                        inputs.AbstractionCalculation[key] =
                            Convert.ToDouble(value.Value, CultureInfo.InvariantCulture);
                        break;
                    case "Sanction":
                        inputs.Sanction[key] = Convert.ToDouble(value.Value, CultureInfo.InvariantCulture);
                        break;
                    case "ExhaustiveAdaptation":
                        inputs.ExhaustiveAdaptation[key] = Convert.ToDouble(value.Value, CultureInfo.InvariantCulture);
                        break;
                    case "AdvancedAnalyticsAdaptation":
                        inputs.AdvancedAnalyticsAdaptation[key] =
                            Convert.ToDouble(value.Value, CultureInfo.InvariantCulture);
                        break;
                    case "Graph":
                        GraphEntityMembers.TryWrite(inputs.Graph, key, value.Value);
                        break;
                    case "Svirfd":
                        break;
                    case "HTTPAdaptation":
                        inputs.HttpAdaptation[key] = new Adaptation
                        {
                            Value = Convert.ToDouble(value.Value, CultureInfo.InvariantCulture)
                        };
                        break;
                    case "Activation":
                        if (value.Value is true)
                        {
                            inputs.Activation.Add(key);
                        }

                        break;
                    case "ThresholdBreach":
                        if (value.Value is true)
                        {
                            inputs.ThresholdBreach.Add(key);
                        }

                        break;
                }
            }

            return inputs;
        }

        public static async Task<RuleRunResult> RunAsync(RuleParseResult parsed, int ruleParseType, bool reprocessing,
            RuleRunInputs inputs, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(parsed);
            ArgumentNullException.ThrowIfNull(inputs);

            var invocation = ruleParseType switch
            {
                RuleParse.GatewayRule when reprocessing =>
                    Bind(await Sandbox.GetDelegateAsync<EntityAnalysisModelRuleReprocessingInstance.Match>(parsed,
                            token).ConfigureAwait(false),
                        m => m(inputs.Data, inputs.Lists, new PooledDictionary<string, DictionaryNoBoxing<string>>(),
                            log)),

                RuleParse.GatewayRule =>
                    Bind(await Sandbox.GetDelegateAsync<EntityModelGatewayRule.Match>(parsed, token)
                        .ConfigureAwait(false), m => m(inputs.Data, inputs.Lists, inputs.Kvp, inputs.Svirfd, log)),

                RuleParse.AbstractionRule =>
                    Bind(await Sandbox.GetDelegateAsync<EntityAnalysisModelAbstractionRule.Match>(parsed, token)
                            .ConfigureAwait(false),
                        m => AbstractionCursorRunner.Single(m, new AbstractionCursor(), inputs.Data, inputs.Lists,
                            inputs.Kvp, inputs.Svirfd, log)),

                RuleParse.AbstractionCalculation =>
                    Bind(await Sandbox.GetDelegateAsync<EntityAnalysisModelAbstractionCalculation.Match>(parsed, token)
                            .ConfigureAwait(false),
                        m => m(inputs.Data, inputs.TtlCounter, inputs.Abstraction, inputs.Lists,
                            inputs.AbstractionCalculation, inputs.Sanction, inputs.Kvp, inputs.Svirfd, log)),

                RuleParse.ActivationRule =>
                    Bind(await Sandbox.GetDelegateAsync<EntityAnalysisModelActivationRule.Match>(parsed, token)
                            .ConfigureAwait(false),
                        m => m(inputs.Data, inputs.TtlCounter, inputs.Abstraction, inputs.HttpAdaptation,
                            inputs.ExhaustiveAdaptation, inputs.AdvancedAnalyticsAdaptation, inputs.Graph, inputs.Lists,
                            inputs.AbstractionCalculation, inputs.Sanction, inputs.Kvp, inputs.Activation,
                            inputs.ThresholdBreach, inputs.Svirfd, log)),

                RuleParse.InlineFunction =>
                    Bind(await Sandbox.GetDelegateAsync<EntityAnalysisModelInlineFunction.Match>(parsed, token)
                        .ConfigureAwait(false), m => m(inputs.Data, inputs.Lists, inputs.Kvp, inputs.Svirfd, log)),
                _ => throw new ArgumentOutOfRangeException(nameof(ruleParseType))
            };

            var stopwatch = Stopwatch.StartNew();

            try
            {
                var value = await Sandbox.RunAsync(invocation, token).ConfigureAwait(false);

                return new RuleRunResult(value, null, false, Microseconds(stopwatch));
            }
            catch (TimeoutException ex)
            {
                return new RuleRunResult(null, ex, true, Microseconds(stopwatch));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                return new RuleRunResult(null, ex, false, Microseconds(stopwatch));
            }
        }

        private static Func<object> Bind<TDelegate>(TDelegate match, Func<TDelegate, object> call)
            where TDelegate : Delegate
        {
            return () => call(match);
        }

        private static void AddPayload(DictionaryNoBoxing<string> data, string key, object value)
        {
            switch (value)
            {
                case string text:
                    data.TryAdd(key, text);
                    break;
                case int number:
                    data.TryAdd(key, number);
                    break;
                case double number:
                    data.TryAdd(key, number);
                    break;
                case DateTime date:
                    data.TryAdd(key, date);
                    break;
                case bool flag:
                    data.TryAdd(key, flag);
                    break;
                default:
                    data.TryAdd(key, value.ToString());
                    break;
            }
        }

        private static long Microseconds(Stopwatch stopwatch)
        {
            return (long)(stopwatch.ElapsedTicks * (1_000_000.0 / Stopwatch.Frequency));
        }
    }
}