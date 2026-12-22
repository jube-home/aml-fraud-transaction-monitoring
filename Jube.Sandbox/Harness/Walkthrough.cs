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
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Jube.Data.Repository.Models;
using Jube.Dictionary;
using Jube.Dto.Hold;
using Jube.Engine.Attributes.Events;
using Jube.Engine.EntityAnalysisModelInvoke.Context;
using Jube.Engine.EntityAnalysisModelInvoke.Context.Extensions;
using Jube.Engine.EntityAnalysisModelInvoke.Models;
using Jube.Engine.EntityAnalysisModelInvoke.Models.CaseManagement;
using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload;
using Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Models.Models;
using Jube.Engine.InlineScriptEvents;
using Jube.HttpAdaptationProtocol;
using Jube.Sandbox.Harness.Models;
using log4net;
using Svirfd;
using ActivationWatcher = Jube.Data.Poco.ActivationWatcher;

namespace Jube.Sandbox.Harness
{
    public static class Walkthrough
    {
        public static async Task<bool> RunAsync()
        {
            var log = LogManager.GetLogger(typeof(Walkthrough));
            var examples = ExampleCompiler.CompileAll(log);

            PrintExamples(examples);

            if (examples.Any(e => e.Errors.Count > 0))
            {
                return false;
            }

            var context = SandboxModel.CreateContext(examples, log);
            var payload = context.EntityAnalysisModelInstanceEntryPayload;

            Console.WriteLine();
            Console.WriteLine($"{"Event",-36}{"Item",-28}{"Before",-46}{"After",-46}Script");
            Console.WriteLine(new string('-', 200));

            var wrapped = "{\"envelope\":{\"body\":{\"AccountId\":\"GRP7-000123\"}}}"u8.ToArray();

            await RaiseAsync(context, InlineScriptEventKind.Request, EventPhase.Before, "Sandbox", wrapped,
                Encoding.UTF8.GetString);

            await StageAsync(context, InvokeStage.Parse, EventPhase.After,
                () => payload.Payload["Currency"].AsString());

            await RaiseAsync<IpResponse?>(context, InlineScriptEventKind.Svirfd, EventPhase.Before, "IP", null,
                _ => payload.Payload["IP"].AsString());

            await RealStageAsync("InlineFunction After", "AmountUsd", "no value",
                async () => await context.ExecuteInlineFunctionsAsync(),
                () => payload.Payload["AmountUsd"].AsDouble().ToString("0.##", CultureInfo.CurrentCulture));

            await RealStageAsync("Payload", "CustomerGroupId", "absent",
                async () => await context.ExecuteInlineScriptsAsync(),
                () => payload.Payload["CustomerGroupId"].AsString());

            await StageAsync(context, InvokeStage.Gateway, EventPhase.Before, () => "timer started");

            await RealStageAsync("GatewayRule After", "AllTransactions", "matched",
                async () => await context.ExecuteGatewayRulesAsync(),
                () => payload.MatchedGatewayRule ? "matched" : "not matched");

            await StageAsync(context, InvokeStage.Gateway, EventPhase.After,
                () => $"{payload.Payload["GatewayMilliseconds"].AsDouble():0.###} ms in payload");

            await StageAsync(context, InvokeStage.Sanctions, EventPhase.Before, () => "stage");

            await RaiseAsync<double?>(context, InlineScriptEventKind.Sanction, EventPhase.After, "BusinessName", 0d,
                v => v.HasValue ? $"distance {v}" : "no match");

            await RaiseAsync(context, InlineScriptEventKind.TtlCounter, EventPhase.After, "DeclinesByAccount", 2500d,
                v => v.ToString("0.##", CultureInfo.CurrentCulture));

            await RaiseAsync(context, InlineScriptEventKind.AbstractionRule, EventPhase.After, "VolumeIn24h", 75d,
                v => v.ToString("0.##", CultureInfo.CurrentCulture));

            await RealStageAsync("AbstractionCalculation After", "DeclineRatio", "NaN",
                async () => await context.ExecuteAbstractionCalculationsAsync(),
                () => payload.AbstractionCalculation["DeclineRatio"].ToString("0.##", CultureInfo.CurrentCulture));

            await RaiseAsync(context, InlineScriptEventKind.ExhaustiveAdaptation, EventPhase.After, "FraudScore",
                1.07d, v => v.ToString("0.##", CultureInfo.CurrentCulture));

            await RaiseAsync(context, InlineScriptEventKind.AdvancedAnalyticsAdaptation, EventPhase.Before,
                "Challenger", 0d, v => v.ToString("0.##", CultureInfo.CurrentCulture));

            await RaiseAsync<Adaptation?>(context, InlineScriptEventKind.HttpAdaptation, EventPhase.Before,
                "DeviceRisk", null, v => v == null ? "call the endpoint" : $"local score {v.Value}");

            payload.Payload["AccountType"] = new InternalValue("Staff");

            await RaiseAsync(context, InlineScriptEventKind.ActivationRule, EventPhase.After, "VelocityDecline",
                true, v => v ? "matched" : "not matched");

            await RaiseAsync(context, InlineScriptEventKind.ActivationRule, EventPhase.Before, "VelocityDecline",
                false, _ => "evaluate the rule");

            await RaiseAsync(context, InlineScriptEventKind.ResponseElevation, EventPhase.After, "VelocityDecline",
                new ResponseElevation { Value = 7 }, v => $"{v.Value}: {v.Content ?? "no content"}");

            payload.Payload["AccountType"] = new InternalValue("Test");

            await RaiseAsync(context, InlineScriptEventKind.ResponseElevationRange, EventPhase.After, "Decline",
                new EntityAnalysisModelResponseElevationRange { Name = "Decline" }, v => v.Name);

            await RaiseAsync(context, InlineScriptEventKind.Hold, EventPhase.After, "Decline",
                new ResponseHold { RangeName = "Decline", Elevation = 7 }, v => $"hold at {v.Elevation}");

            await RaiseAsync(context, InlineScriptEventKind.Notification, EventPhase.Before, "Decline",
                new Notification { NotificationDestination = "fraud@example.com", NotificationSubject = "Declined" },
                v => v.NotificationDestination);

            await RaiseAsync(context, InlineScriptEventKind.Webhook, EventPhase.Before, "Decline",
                new Webhook { Url = "https://hooks.example.com/decline" }, v => v.Url);

            await RaiseAsync(context, InlineScriptEventKind.ActivationWatcher, EventPhase.Before, "VelocityDecline",
                new ActivationWatcher { Latitude = 51.50735, Longitude = -0.12776 },
                v => $"{v.Latitude}, {v.Longitude}");

            payload.Payload["AccountType"] = new InternalValue("Personal");

            await RaiseAsync(context, InlineScriptEventKind.CreateCase, EventPhase.After, "VelocityDecline",
                new CreateCase { CaseKey = "AccountId", CaseKeyValue = "GRP7-000123" },
                v => $"{v.CaseKey} = {v.CaseKeyValue}");

            payload.Payload["Channel"] = new InternalValue("CardNotPresent");

            await RaiseAsync(context, InlineScriptEventKind.TtlCounterIncrement, EventPhase.Before, "VelocityDecline",
                1d, v => v.ToString("0.##", CultureInfo.CurrentCulture));

            await RaiseAsync(context, InlineScriptEventKind.Process, EventPhase.Before, "VelocityDecline",
                new ActivationProcess { ActivationRuleName = "VelocityDecline", ResponseElevation = 3 },
                v => $"start at elevation {v.ResponseElevation}");

            await StageAsync(context, InvokeStage.WriteResponse, EventPhase.Before,
                () => $"RulesetVersion {payload.Payload["RulesetVersion"].AsString()} in payload");

            await StageAsync(context, InvokeStage.BuildArchivePayload, EventPhase.After, () => "logged");

            await RaiseAsync<Exception>(context, InlineScriptEventKind.Error, EventPhase.After,
                nameof(InvalidOperationException), new InvalidOperationException("the cache is unavailable"),
                _ => context.Bag.TryGetValue("LastError", out var error) ? $"alarm: {error}" : "unhandled");

            return true;
        }

        private static void PrintExamples(List<CompiledExample> examples)
        {
            Console.WriteLine($"{"Example",-56}Events");
            Console.WriteLine(new string('-', 200));

            foreach (var example in examples)
            {
                var events = example.Script.Hooks
                    .Select(h =>
                        h.Kind == InlineScriptEventKind.Stage ? $"Stage {h.Stage} {h.Phase}" : $"{h.Kind} {h.Phase}")
                    .Concat(example.Script.EntityAnalysisModelInlineScriptEvents.Select(e =>
                        e.EntityAnalysisModelInlineScriptEventType.ToString()));

                Console.WriteLine($"{example.File,-56}{string.Join(", ", events)}");

                foreach (var error in example.Errors)
                {
                    Console.WriteLine($"    DOES NOT LOAD: {error}");
                }
            }
        }

        private static async Task RaiseAsync<T>(Context context, InlineScriptEventKind kind, EventPhase phase,
            string name, T value, Func<T, string> describe)
        {
            var before = describe(value);
            var scripts = Scripts(InlineScriptHookIndex.Of(context).For(kind, phase), name);
            var outcome = await context.RaiseAsync(kind, phase, 1, null, name, value);
            var after = outcome.Cancel ? $"cancelled, {describe(outcome.Value)}" : describe(outcome.Value);

            Print($"{kind} {phase}", name, before, after, scripts);
        }

        private static async Task StageAsync(Context context, InvokeStage stage, EventPhase phase,
            Func<string> describe)
        {
            var scripts = Scripts(InlineScriptHookIndex.Of(context).For(stage, phase), null);
            var cancel = false;

            if (phase == EventPhase.Before)
            {
                cancel = await context.StageBeforeAsync(stage);
            }
            else
            {
                await context.StageAfterAsync(stage);
            }

            Print($"Stage {stage} {phase}", stage.ToString(), "stage", cancel ? "skipped" : describe(), scripts);
        }

        private static async Task RealStageAsync(string eventName, string item, string before,
            Func<Task> stage, Func<string> describe)
        {
            await stage();

            Print(eventName, item, before, describe(), "ran through the real stage");
        }

        private static string Scripts(InlineScriptHook[]? hooks, string? name)
        {
            return hooks == null
                ? "no script"
                : string.Join(", ", hooks.Where(h => string.IsNullOrEmpty(h.Name) || h.Name == name)
                    .Select(h => $"{h.Script.Name}.{h.MethodName}"));
        }

        private static void Print(string eventName, string item, string before, string after, string scripts)
        {
            Console.WriteLine($"{eventName,-36}{item,-28}{Clip(before),-46}{Clip(after),-46}{scripts}");
        }

        private static string Clip(string text)
        {
            return text.Length <= 44 ? text : $"{text[..41]}...";
        }
    }
}