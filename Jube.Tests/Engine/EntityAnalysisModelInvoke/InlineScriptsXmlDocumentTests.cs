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
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Xml;
using Context = Jube.Engine.EntityAnalysisModelInvoke.Context.Context;
using EntityAnalysisModel = Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.EntityAnalysisModel;
using FluentAssertions;
using Jube.Dictionary;
using Jube.Engine.EntityAnalysisModelInvoke.Context.Extensions;
using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload;
using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload.TasksPerformance;
using Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Models.Models.EntityAnalysisModelInlineScript;
using Jube.Test.Infrastructure;
using Newtonsoft.Json.Linq;
using Xunit;

namespace Jube.Test.Engine.EntityAnalysisModelInvoke
{
    [Trait("Category", "Unit")]
    public sealed class InlineScriptsXmlDocumentTests
    {
        private static Context NewContext(params EntityAnalysisModelInlineScript[] scripts)
        {
            var entityAnalysisModel = new EntityAnalysisModel();
            entityAnalysisModel.Snapshot.EntityAnalysisModelInlineScripts.AddRange(scripts);

            return new Context
            {
                EntityAnalysisModel = entityAnalysisModel,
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

        [Fact]
        public void ReadingTheDeferredJsonAndXmlFromManyThreadsAtOnceNeverFindsTheSourceGone()
        {
            for (var round = 0; round < 300; round++)
            {
                var payload = new EntityAnalysisModelInstanceEntryPayload();
                payload.DeferJObject(() => JObject.Parse("{\"a\":1}"));
                payload.DeferXmlDocument(() => Document("<a/>"));
                var failures = new ConcurrentBag<Exception>();

                Parallel.For(0, 16, new ParallelOptions
                    { MaxDegreeOfParallelism = 16 }, _ =>
                {
                    try
                    {
                        payload.JObject.Should().NotBeNull();
                        payload.XmlDocument.Should().NotBeNull();
                    }
                    catch (Exception ex) when (ex is not OutOfMemoryException)
                    {
                        failures.Add(ex);
                    }
                });

                failures.Should().BeEmpty();
            }
        }

        private static XmlDocument Document(string xml)
        {
            var document = new XmlDocument();
            document.LoadXml(xml);

            return document;
        }

        private static EntityAnalysisModelInlineScript PayloadScript(Func<object, Context, Task<bool>> execute)
        {
            var script = new EntityAnalysisModelInlineScript
            {
                Id = 1,
                Name = "S",
                InlineScriptCode = "S",
                ActivatorDelegate = () => new object(),
                ExecuteAsyncDelegate = execute
            };

            script.EntityAnalysisModelInlineScriptEvents.Add(new EntityAnalysisModelInlineScriptEvent
            {
                EntityAnalysisModelInlineScriptEventType = EntityAnalysisModelInlineScriptEventTypeEnum.Payload
            });

            return script;
        }

        [Fact]
        public async Task TheXmlDocumentIsClearedAfterInlineScriptsSoItCanBeCollectedAsync()
        {
            var context = NewContext();
            context.EntityAnalysisModelInstanceEntryPayload.XmlDocument = Document("<a/>");

            await context.ExecuteInlineScriptsAsync();

            context.EntityAnalysisModelInstanceEntryPayload.XmlDocument.Should().BeNull();
        }

        [Fact]
        public async Task ADeferredXmlDocumentIsClearedWithoutEverBeingParsedWhenNothingAskedForItAsync()
        {
            var context = NewContext();
            var parsed = false;
            context.EntityAnalysisModelInstanceEntryPayload.DeferXmlDocument(() =>
            {
                parsed = true;

                return Document("<a/>");
            });

            await context.ExecuteInlineScriptsAsync();

            parsed.Should().BeFalse();
            context.EntityAnalysisModelInstanceEntryPayload.XmlDocument.Should().BeNull();
        }

        [Fact]
        public async Task BothDocumentsAreClearedTogetherAsync()
        {
            var context = NewContext();
            context.EntityAnalysisModelInstanceEntryPayload.JObject = new JObject();
            context.EntityAnalysisModelInstanceEntryPayload.XmlDocument = Document("<a/>");

            await context.ExecuteInlineScriptsAsync();

            context.EntityAnalysisModelInstanceEntryPayload.JObject.Should().BeNull();
            context.EntityAnalysisModelInstanceEntryPayload.XmlDocument.Should().BeNull();
        }

        [Fact]
        public async Task AScriptSeesTheXmlDocumentWhileItRunsAndTheJObjectIsNullForAnXmlRequestAsync()
        {
            string? seen = null;
            var seenJObject = new JObject();

            var script = PayloadScript((_, context) =>
            {
                var payload = context.EntityAnalysisModelInstanceEntryPayload;
                seen = payload.XmlDocument?.SelectSingleNode("/Txn/TxnId")?.InnerText;
                seenJObject = payload.JObject;

                return Task.FromResult(true);
            });

            var context = NewContext(script);
            context.EntityAnalysisModelInstanceEntryPayload.XmlDocument = Document("<Txn><TxnId>T-5</TxnId></Txn>");

            await context.ExecuteInlineScriptsAsync();

            seen.Should().Be("T-5");
            seenJObject.Should().BeNull();
        }

        [Fact]
        public async Task AScriptInfersTheFormatFromWhichDocumentIsNotNullAsync()
        {
            var formats = new System.Collections.Generic.List<string>();

            var script = PayloadScript((_, context) =>
            {
                var payload = context.EntityAnalysisModelInstanceEntryPayload;
                formats.Add(payload.XmlDocument != null ? "xml" : payload.JObject != null ? "json" : "none");

                return Task.FromResult(true);
            });

            var xml = NewContext(script);
            xml.EntityAnalysisModelInstanceEntryPayload.XmlDocument = Document("<a/>");
            await xml.ExecuteInlineScriptsAsync();

            var json = NewContext(script);
            json.EntityAnalysisModelInstanceEntryPayload.JObject = new JObject();
            await json.ExecuteInlineScriptsAsync();

            formats.Should().Equal("xml", "json");
        }

        [Fact]
        public async Task AScriptThatThrowsStillLeavesTheXmlDocumentClearedAsync()
        {
            var script = PayloadScript((_, _) => throw new InvalidOperationException("boom"));
            var context = NewContext(script);
            context.EntityAnalysisModelInstanceEntryPayload.XmlDocument = Document("<a/>");

            await context.ExecuteInlineScriptsAsync();

            context.EntityAnalysisModelInstanceEntryPayload.XmlDocument.Should().BeNull();
        }

        [Fact]
        public void SettingTheXmlDocumentDropsAnyPendingDeferral()
        {
            var payload = new EntityAnalysisModelInstanceEntryPayload();
            payload.DeferXmlDocument(() => Document("<deferred/>"));

            payload.XmlDocument = null;

            payload.XmlDocument.Should().BeNull();
        }

        [Fact]
        public void ADeferredXmlDocumentIsParsedOnceOnFirstUseAndThenCached()
        {
            var payload = new EntityAnalysisModelInstanceEntryPayload();
            var calls = 0;
            payload.DeferXmlDocument(() =>
            {
                calls++;

                return Document("<a/>");
            });

            var first = payload.XmlDocument;
            var second = payload.XmlDocument;

            calls.Should().Be(1);
            second.Should().BeSameAs(first);
        }

        [Fact]
        public void TheXmlDocumentIsNeverWrittenIntoTheArchiveJson()
        {
            var payload = new EntityAnalysisModelInstanceEntryPayload { XmlDocument = Document("<secret>x</secret>") };

            Newtonsoft.Json.JsonConvert.SerializeObject(payload).Should().NotContain("secret").And
                .NotContain("XmlDocument");
        }
    }
}