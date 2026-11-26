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
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Linq;
using FluentAssertions;
using Jube.Dictionary;
using Jube.Dto.Options;
using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload;
using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload.TasksPerformance;
using Jube.Engine.EntityAnalysisModelInvoke.Response;
using Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Context.Extensions;
using Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Models.Models.EntityAnalysisModelInlineScript;
using Jube.Parser;
using Jube.Test.Infrastructure;
using Newtonsoft.Json.Linq;
using Xunit;
using Context = Jube.Engine.EntityAnalysisModelInvoke.Context.Context;
using EntityAnalysisModel = Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.EntityAnalysisModel;

namespace Jube.Test.Engine.EntityAnalysisModelInvoke.Response
{
    [Trait("Category", "Unit")]
    public sealed class ResponseInlineScriptCompilationTests
    {
        private const string PlatformJson =
            "{\"EntityInstanceEntryId\":\"T-9\",\"ReferenceDate\":\"2026-11-22T10:00:00Z\",\"Payload\":{\"AccountId\":\"A1\",\"Amount\":125.50},\"Activation\":{\"BigSpend\":{\"Visible\":true}}}";

        private const string Header = """
                                      using System;
                                      using System.Linq;
                                      using System.Threading.Tasks;
                                      using System.Xml.Linq;
                                      using Newtonsoft.Json.Linq;
                                      using Jube.Engine.Attributes.Events;
                                      using Jube.Engine.EntityAnalysisModelInvoke.Context;
                                      using Jube.Engine.Interfaces;

                                      """;

        private static EntityAnalysisModelInlineScript Compile(int id, string code, byte languageId = 2)
        {
            var script = new EntityAnalysisModelInlineScript
            {
                Id = id,
                Name = "Compiled" + id,
                InlineScriptCode = code,
                LanguageId = languageId
            };

            var binaryPath = Path.GetDirectoryName(typeof(RuleParse).Assembly.Location)!;
            var frameworkPath = Path.GetDirectoryName(typeof(object).Assembly.Location)!;

            var compile = script.CompileAndConfigure(
                InlineScriptCompilationExtensions.BuildDependencyArray(binaryPath, frameworkPath, null),
                TestLog.NoOp);

            if (compile.Errors != null)
            {
                throw new InvalidOperationException("Did not compile: " + compile.ErrorsSummary);
            }

            return script;
        }

        private static Context NewContext(PayloadFormat format, params EntityAnalysisModelInlineScript[] scripts)
        {
            return NewContext(format, null, scripts);
        }

        private static Context NewContext(PayloadFormat format, TimeProvider? timeProvider,
            params EntityAnalysisModelInlineScript[] scripts)
        {
            var model = new EntityAnalysisModel { Flags = { PayloadFormat = format } };
            model.Snapshot.EntityAnalysisModelInlineScripts.AddRange(scripts);

            var payload = new DictionaryNoBoxing<string>();
            payload.TryAdd("AccountId", "A1");

            return new Context
            {
                EntityAnalysisModel = model,
                EntityAnalysisModelInstanceEntryPayload = new EntityAnalysisModelInstanceEntryPayload
                {
                    Payload = payload,
                    ArchiveKeys = [],
                    InvokeTaskPerformance = new InvokeTaskPerformance(),
                    EntityAnalysisModelInstanceEntryGuid = Guid.NewGuid(),
                    ResponseJson = Encoding.UTF8.GetBytes(PlatformJson),
                    ArchiveJson = Encoding.UTF8.GetBytes("{\"Archive\":true}")
                },
                Log = TestLog.NoOp,
                Stopwatch = Stopwatch.StartNew(),
                TimeProvider = timeProvider ?? TimeProvider.System,
                LogSampled = true
            };
        }

        private static string Body(Context context)
        {
            return Encoding.UTF8.GetString(context.EntityAnalysisModelInstanceEntryPayload.ResponseBody);
        }

        private static string Script(string body)
        {
            return Header + """
                            namespace Jube.Test.CompiledResponse
                            {
                                public class ResponseScript : IInlineScript
                                {
                                    [ResponseEvent]
                                    public async Task<bool> ExecuteAsync(Context context)
                                    {
                                        BODY
                                        await Task.CompletedTask;
                                        return true;
                                    }
                                }
                            }
                            """.Replace("BODY", body);
        }

        [Fact]
        public void TheResponseEventAttributeIsRegisteredAsAResponseEventWithItsArguments()
        {
            var script = Compile(1, Header + """
                                             namespace Jube.Test.CompiledResponse
                                             {
                                                 public class Attributed : IInlineScript
                                                 {
                                                     [ResponseEvent(Guid = "2f0a1c3e-5b6d-4e7f-8a9b-0c1d2e3f4a5b", Name = "Vendor", Priority = 7)]
                                                     public async Task<bool> ExecuteAsync(Context context)
                                                     {
                                                         await Task.CompletedTask;
                                                         return true;
                                                     }
                                                 }
                                             }
                                             """);

            var response = script.EntityAnalysisModelInlineScriptEvents.Should().ContainSingle().Subject;
            response.EntityAnalysisModelInlineScriptEventType.Should()
                .Be(EntityAnalysisModelInlineScriptEventTypeEnum.Response);
            response.Guid.Should().Be(Guid.Parse("2f0a1c3e-5b6d-4e7f-8a9b-0c1d2e3f4a5b"));
            response.Name.Should().Be("Vendor");
            response.Priority.Should().Be(7);
        }

        [Fact]
        public void AMethodCanCarryThePayloadAndTheResponseEventTogether()
        {
            var script = Compile(1, Header + """
                                             using Jube.Engine.Attributes.Events;
                                             namespace Jube.Test.CompiledResponse
                                             {
                                                 public class Both : IInlineScript
                                                 {
                                                     [PayloadEvent]
                                                     [ResponseEvent]
                                                     public async Task<bool> ExecuteAsync(Context context)
                                                     {
                                                         await Task.CompletedTask;
                                                         return true;
                                                     }
                                                 }
                                             }
                                             """);

            script.EntityAnalysisModelInlineScriptEvents.Select(e => e.EntityAnalysisModelInlineScriptEventType)
                .Should().BeEquivalentTo(
                [
                    EntityAnalysisModelInlineScriptEventTypeEnum.Payload,
                    EntityAnalysisModelInlineScriptEventTypeEnum.Response
                ]);
        }

        [Fact]
        public async Task AFixedShapeJsonResponseCanBeBuiltFromThePlatformResponseAsync()
        {
            var script = Compile(1, Script("""
                                           var shaped = new JObject
                                           {
                                               ["transactionReference"] = context.ResponseJObject["EntityInstanceEntryId"],
                                               ["account"] = context.ResponseJObject["Payload"]["AccountId"],
                                               ["approved"] = !(bool)context.ResponseJObject["Activation"]["BigSpend"]["Visible"]
                                           };
                                           context.SetResponse(shaped.ToString(Newtonsoft.Json.Formatting.None), "application/vnd.vendor+json");
                                           """));

            var context = NewContext(PayloadFormat.Json, script);

            await ResponseFinaliser.ApplyAsync(context);

            JObject.Parse(Body(context)).Should().BeEquivalentTo(
                JObject.Parse("{\"transactionReference\":\"T-9\",\"account\":\"A1\",\"approved\":false}"));
            context.EntityAnalysisModelInstanceEntryPayload.ResponseContentType.Should().Be("application/vnd.vendor+json");
        }

        [Fact]
        public async Task ASoapEnvelopeCanBeBuiltWithXDocumentForAnXmlModelAsync()
        {
            var script = Compile(1, Script("""
                                           XNamespace soap = "http://www.w3.org/2003/05/soap-envelope";
                                           XNamespace vendor = "urn:vendor:fraud";
                                           var envelope = new XDocument(
                                               new XElement(soap + "Envelope",
                                                   new XAttribute(XNamespace.Xmlns + "s", soap),
                                                   new XElement(soap + "Body",
                                                       new XElement(vendor + "Decision",
                                                           new XAttribute("ref", (string)context.ResponseJObject["EntityInstanceEntryId"]),
                                                           new XElement(vendor + "Account", (string)context.ResponseJObject["Payload"]["AccountId"]),
                                                           new XElement(vendor + "Decline", (bool)context.ResponseJObject["Activation"]["BigSpend"]["Visible"])))));
                                           context.SetResponse(envelope.ToString(SaveOptions.DisableFormatting), "application/soap+xml; charset=utf-8");
                                           """));

            var context = NewContext(PayloadFormat.Xml, script);

            await ResponseFinaliser.ApplyAsync(context);

            var parsed = XDocument.Parse(Body(context));
            XNamespace vendorNs = "urn:vendor:fraud";
            var decision = parsed.Descendants(vendorNs + "Decision").Single();
            decision.Attribute("ref")!.Value.Should().Be("T-9");
            decision.Element(vendorNs + "Account")!.Value.Should().Be("A1");
            decision.Element(vendorNs + "Decline")!.Value.Should().Be("true");
            context.EntityAnalysisModelInstanceEntryPayload.ResponseContentType.Should()
                .Be("application/soap+xml; charset=utf-8");
        }

        [Fact]
        public async Task AScriptCanReadThePayloadTheEngineBuiltAsync()
        {
            var script = Compile(1, Script("""
                                           var account = context.EntityAnalysisModelInstanceEntryPayload.Payload["AccountId"].AsString();
                                           context.SetResponse("account=" + account, "text/plain");
                                           """));

            var context = NewContext(PayloadFormat.Json, script);

            await ResponseFinaliser.ApplyAsync(context);

            Body(context).Should().Be("account=A1");
        }

        [Fact]
        public async Task AScriptThatUsesTheResponseFormatCanServeBothFormatsFromOneScriptAsync()
        {
            var script = Compile(1, Script("""
                                           if (context.ResponseFormat == Jube.Dto.Options.PayloadFormat.Xml)
                                           {
                                               context.SetResponse("<r>" + (string)context.ResponseJObject["EntityInstanceEntryId"] + "</r>", null);
                                           }
                                           else
                                           {
                                               context.SetResponse("{\"r\":\"" + (string)context.ResponseJObject["EntityInstanceEntryId"] + "\"}", null);
                                           }
                                           """));

            var xml = NewContext(PayloadFormat.Xml, script);
            var json = NewContext(PayloadFormat.Json, script);

            await ResponseFinaliser.ApplyAsync(xml);
            await ResponseFinaliser.ApplyAsync(json);

            Body(xml).Should().Be("<r>T-9</r>");
            xml.EntityAnalysisModelInstanceEntryPayload.ResponseContentType.Should().Be("application/xml");
            Body(json).Should().Be("{\"r\":\"T-9\"}");
            json.EntityAnalysisModelInstanceEntryPayload.ResponseContentType.Should().Be("application/json");
        }

        [Fact]
        public async Task ACompiledScriptThatThrowsLeavesThePlatformResponseAsync()
        {
            var script = Compile(1, Script("""
                                           var missing = (string)context.ResponseJObject["NoSuch"]["Deeper"];
                                           context.SetResponse(missing, null);
                                           """));

            var context = NewContext(PayloadFormat.Json, script);

            await ResponseFinaliser.ApplyAsync(context);

            Body(context).Should().Be(PlatformJson);
        }

        [Fact]
        public async Task AVisualBasicResponseScriptIsRunAndUsedAsync()
        {
            var script = Compile(1, """
                                    Imports System
                                    Imports System.Threading.Tasks
                                    Imports Jube.Engine.Attributes.Events
                                    Imports Jube.Engine.EntityAnalysisModelInvoke.Context
                                    Imports Jube.Engine.Interfaces

                                    Namespace Jube.Test.CompiledVb
                                        Public Class VbResponseScript
                                            Implements IInlineScript

                                            <ResponseEvent>
                                            Public Async Function ExecuteAsync(context As Context) As Task(Of Boolean) Implements IInlineScript.ExecuteAsync
                                                context.SetResponse("vb-ok:" & CStr(context.ResponseJObject("EntityInstanceEntryId")), "text/plain")
                                                Await Task.CompletedTask
                                                Return True
                                            End Function
                                        End Class
                                    End Namespace
                                    """, 1);

            var context = NewContext(PayloadFormat.Json, new SteppedTimerTimeProvider(), script);

            await ResponseFinaliser.ApplyAsync(context);

            Body(context).Should().Be("vb-ok:T-9");
        }

        [Fact]
        public void TheEngineReferenceListIncludesTheXmlAssembliesAScriptNeeds()
        {
            var binaryPath = Path.GetDirectoryName(typeof(RuleParse).Assembly.Location)!;
            var frameworkPath = Path.GetDirectoryName(typeof(object).Assembly.Location)!;

            var references = InlineScriptCompilationExtensions.BuildDependencyArray(binaryPath, frameworkPath, null)
                .Select(Path.GetFileName).ToList();

            references.Should().Contain("System.Private.Xml.dll");
            references.Should().Contain(r => r!.StartsWith("System.Private.Xml.Linq") || r.StartsWith("System.Xml.Linq"));
        }

        [Fact]
        public async Task ManyInvocationsOfOneCompiledScriptEachGetTheirOwnBodyAsync()
        {
            var script = Compile(1, Script("""
                                           context.SetResponse("id=" + (string)context.ResponseJObject["EntityInstanceEntryId"], null);
                                           """));

            var contexts = Enumerable.Range(0, 100).Select(i =>
            {
                var context = NewContext(PayloadFormat.Json, script);
                context.EntityAnalysisModelInstanceEntryPayload.ResponseJson =
                    Encoding.UTF8.GetBytes("{\"EntityInstanceEntryId\":\"n" + i + "\"}");

                return context;
            }).ToList();

            await Task.WhenAll(contexts.Select(c => ResponseFinaliser.ApplyAsync(c)));

            for (var i = 0; i < contexts.Count; i++)
            {
                Body(contexts[i]).Should().Be("id=n" + i);
            }
        }
    }
}
