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
using System.Threading.Tasks;
using System.Xml;
using FluentAssertions;
using Jube.Dictionary;
using Jube.Engine.EntityAnalysisModelInvoke.Context.Extensions;
using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload;
using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload.TasksPerformance;
using Jube.Test.Infrastructure;
using Newtonsoft.Json.Linq;
using Xunit;
using EngineContext = Jube.Engine.EntityAnalysisModelInvoke.Context.Context;
using EngineModel = Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.EntityAnalysisModel;

namespace Jube.Test.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Context.Extensions
{
    [Trait("Category", "Unit")]
    public sealed class InlineScriptXmlDocumentCompilationTests
    {
        private const string Script = """
                                      using System;
                                      using System.Threading.Tasks;
                                      using System.Xml;
                                      using Jube.Engine.Attributes.Events;
                                      using Jube.Engine.Attributes.Properties;
                                      using Jube.Engine.EntityAnalysisModelInvoke.Context;
                                      using Jube.Engine.Interfaces;

                                      namespace Jube.Test.Compiled
                                      {
                                          public class XmlAwareInlineScript : IInlineScript
                                          {
                                              [ResponsePayload]
                                              public string Format { get; set; }

                                              public string Iban { get; set; }

                                              public int Lines { get; set; }

                                              [PayloadEvent]
                                              public async Task<bool> ExecuteAsync(Context context)
                                              {
                                                  var payload = context.EntityAnalysisModelInstanceEntryPayload;

                                                  if (payload.XmlDocument != null)
                                                  {
                                                      Format = "xml";
                                                      Iban = payload.XmlDocument.SelectSingleNode("/Transaction/Iban")?.InnerText;
                                                      Lines = payload.XmlDocument.SelectNodes("//Line").Count;
                                                  }
                                                  else if (payload.JObject != null)
                                                  {
                                                      Format = "json";
                                                      Iban = (string)payload.JObject["Iban"];
                                                  }
                                                  else
                                                  {
                                                      Format = "none";
                                                  }

                                                  await Task.CompletedTask;

                                                  return true;
                                              }
                                          }
                                      }
                                      """;

        private static EngineContext NewContext()
        {
            var model = new EngineModel();
            model.Snapshot.EntityAnalysisModelInlineScripts.Add(InlineScriptTestCompiler.CompileValid(31, Script));

            return new EngineContext
            {
                EntityAnalysisModel = model,
                EntityAnalysisModelInstanceEntryPayload = new EntityAnalysisModelInstanceEntryPayload
                {
                    Payload = new DictionaryNoBoxing<string>(),
                    ArchiveKeys = [],
                    InvokeTaskPerformance = new InvokeTaskPerformance(),
                    EntityAnalysisModelInstanceEntryGuid = Guid.NewGuid()
                },
                Log = TestLog.NoOp,
                Stopwatch = Stopwatch.StartNew(),
                LogSampled = true
            };
        }

        private static XmlDocument Document(string xml)
        {
            var document = new XmlDocument();
            document.LoadXml(xml);

            return document;
        }

        [Fact]
        public void AScriptThatUsesTheXmlDocumentCompilesWithTheReferencesTheEngineSupplies()
        {
            var act = () => InlineScriptTestCompiler.CompileValid(32, Script);

            act.Should().NotThrow();
        }

        [Fact]
        public async Task ACompiledScriptReadsTheXmlDocumentOfAnXmlRequestAsync()
        {
            var context = NewContext();
            context.EntityAnalysisModelInstanceEntryPayload.XmlDocument =
                Document("<Transaction><Iban>GB82WEST12345698765432</Iban><Line/><Line/><Line/></Transaction>");

            await context.ExecuteInlineScriptsAsync();

            var payload = context.EntityAnalysisModelInstanceEntryPayload.Payload;
            payload["Format"].AsString().Should().Be("xml");
            payload["Iban"].AsString().Should().Be("GB82WEST12345698765432");
            payload["Lines"].AsInt().Should().Be(3);
        }

        [Fact]
        public async Task ACompiledScriptReadsTheJObjectOfAJsonRequestAsync()
        {
            var context = NewContext();
            context.EntityAnalysisModelInstanceEntryPayload.JObject = JObject.Parse("{\"Iban\":\"GB82\"}");

            await context.ExecuteInlineScriptsAsync();

            var payload = context.EntityAnalysisModelInstanceEntryPayload.Payload;
            payload["Format"].AsString().Should().Be("json");
            payload["Iban"].AsString().Should().Be("GB82");
        }

        [Fact]
        public async Task ACompiledScriptSeesNeitherDocumentWhenTheBodyWasEmptyAsync()
        {
            var context = NewContext();

            await context.ExecuteInlineScriptsAsync();

            context.EntityAnalysisModelInstanceEntryPayload.Payload["Format"].AsString().Should().Be("none");
        }

        [Fact]
        public async Task ADeferredXmlDocumentIsParsedOnlyWhenTheCompiledScriptAsksForItAsync()
        {
            var context = NewContext();
            var parsed = 0;
            context.EntityAnalysisModelInstanceEntryPayload.DeferXmlDocument(() =>
            {
                parsed++;

                return Document("<Transaction><Iban>X</Iban></Transaction>");
            });

            await context.ExecuteInlineScriptsAsync();

            parsed.Should().Be(1);
            context.EntityAnalysisModelInstanceEntryPayload.Payload["Iban"].AsString().Should().Be("X");
        }

        [Fact]
        public async Task TheXmlDocumentIsGoneOnceTheCompiledScriptHasRunAsync()
        {
            var context = NewContext();
            context.EntityAnalysisModelInstanceEntryPayload.XmlDocument = Document("<Transaction/>");

            await context.ExecuteInlineScriptsAsync();

            context.EntityAnalysisModelInstanceEntryPayload.XmlDocument.Should().BeNull();
        }
    }
}
