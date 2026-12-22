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
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Dictionary;
using Jube.Dto.Options;
using Jube.Engine.EntityAnalysisModelInvoke.Context.Extensions;
using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload;
using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload.TasksPerformance;
using Jube.Engine.EntityAnalysisModelInvoke.Response;
using Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Models.Models.EntityAnalysisModelInlineScript;
using Jube.Test.Infrastructure;
using Newtonsoft.Json.Linq;
using Xunit;
using Context = Jube.Engine.EntityAnalysisModelInvoke.Context.Context;
using EntityAnalysisModel = Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.EntityAnalysisModel;

namespace Jube.Test.Engine.EntityAnalysisModelInvoke.Response
{
    [Trait("Category", "Unit")]
    [Collection("WallClock")]
    public sealed class ResponseScriptRunnerTests
    {
        private const string PlatformJson =
            "{\"EntityInstanceEntryId\":\"T-9\",\"Payload\":{\"AccountId\":\"A1\",\"Amount\":125.50},\"Activation\":{\"Rule A\":{\"Visible\":true}}}";

        private static EntityAnalysisModelInlineScript Script(int id, int priority,
            Func<object, Context, Task<bool>> execute, EntityAnalysisModelInlineScriptEventTypeEnum type =
                EntityAnalysisModelInlineScriptEventTypeEnum.Response)
        {
            var script = new EntityAnalysisModelInlineScript
            {
                Id = id,
                Name = "Script" + id,
                InlineScriptCode = "S" + id,
                ActivatorDelegate = () => new object(),
                ExecuteAsyncDelegate = execute
            };

            script.EntityAnalysisModelInlineScriptEvents.Add(new EntityAnalysisModelInlineScriptEvent
            {
                EntityAnalysisModelInlineScriptEventType = type,
                Priority = priority
            });

            return script;
        }

        private static (Context Context, TestLog Log) NewContext(PayloadFormat format,
            params EntityAnalysisModelInlineScript[] scripts)
        {
            var model = new EntityAnalysisModel { Flags = { PayloadFormat = format } };
            model.Snapshot.EntityAnalysisModelInlineScripts.AddRange(scripts);
            var log = new TestLog();

            var context = new Context
            {
                EntityAnalysisModel = model,
                EntityAnalysisModelInstanceEntryPayload = new EntityAnalysisModelInstanceEntryPayload
                {
                    Payload = new DictionaryNoBoxing<string>(),
                    ArchiveKeys = [],
                    InvokeTaskPerformance = new InvokeTaskPerformance(),
                    EntityAnalysisModelInstanceEntryGuid = Guid.NewGuid(),
                    ResponseJson = Encoding.UTF8.GetBytes(PlatformJson),
                    ArchiveJson = [.. "{\"Archive\":true}"u8]
                },
                Log = log,
                Stopwatch = Stopwatch.StartNew(),
                LogSampled = true
            };

            return (context, log);
        }

        private static string Body(Context context)
        {
            return Encoding.UTF8.GetString(context.EntityAnalysisModelInstanceEntryPayload.ResponseBody);
        }

        [Fact]
        public async Task AScriptThatSetsABodyAndContentTypeReplacesThePlatformResponseAsync()
        {
            var script = Script(1, 0, (_, c) =>
            {
                c.SetResponse("{\"status\":\"OK\"}", "application/vnd.vendor+json");

                return Task.FromResult(true);
            });

            var (context, _) = NewContext(PayloadFormat.Json, script);

            await ResponseFinaliser.ApplyAsync(context);

            Body(context).Should().Be("{\"status\":\"OK\"}");
            context.EntityAnalysisModelInstanceEntryPayload.ResponseContentType.Should()
                .Be("application/vnd.vendor+json");
        }

        [Fact]
        public async Task AScriptThatSetsNoContentTypeGetsTheDefaultOfTheModelFormatAsync()
        {
            var script = Script(1, 0, (_, c) =>
            {
                c.SetResponse("<ok/>", null);

                return Task.FromResult(true);
            });

            var (xml, _) = NewContext(PayloadFormat.Xml, script);
            var (json, _) = NewContext(PayloadFormat.Json, script);

            await ResponseFinaliser.ApplyAsync(xml);
            await ResponseFinaliser.ApplyAsync(json);

            xml.EntityAnalysisModelInstanceEntryPayload.ResponseContentType.Should().Be("application/xml");
            json.EntityAnalysisModelInstanceEntryPayload.ResponseContentType.Should().Be("application/json");
        }

        [Fact]
        public async Task AScriptSeesThePlatformResponseAsAJObjectWhileItRunsAndItIsClearedAfterwardsAsync()
        {
            string? seen = null;

            var script = Script(1, 0, (_, c) =>
            {
                seen = (string?)c.ResponseJObject?["Payload"]?["AccountId"];
                c.SetResponse("x", null);

                return Task.FromResult(true);
            });

            var (context, _) = NewContext(PayloadFormat.Json, script);

            await ResponseFinaliser.ApplyAsync(context);

            seen.Should().Be("A1");
            context.ResponseJObject.Should().BeNull();
        }

        [Fact]
        public async Task AScriptCanReshapeThePlatformResponseAndSerialiseItAsync()
        {
            var script = Script(1, 0, (_, c) =>
            {
                var response = c.ResponseJObject
                               ?? throw new InvalidOperationException("The response is not available to the script.");

                var shaped = new JObject
                {
                    ["ref"] = response["EntityInstanceEntryId"],
                    ["amount"] = response["Payload"]?["Amount"],
                    ["decline"] = response["Activation"]?["Rule A"]?["Visible"]
                };

                c.SetResponse(shaped.ToString(Newtonsoft.Json.Formatting.None), "application/json");

                return Task.FromResult(true);
            });

            var (context, _) = NewContext(PayloadFormat.Json, script);

            await ResponseFinaliser.ApplyAsync(context);

            JObject.Parse(Body(context)).Should()
                .BeEquivalentTo(JObject.Parse("{\"ref\":\"T-9\",\"amount\":125.50,\"decline\":true}"));
        }

        [Fact]
        public async Task AResponseScriptKeepsTheFormatAnXmlModelSeesInTheContextAsync()
        {
            PayloadFormat? seen = null;

            var script = Script(1, 0, (_, c) =>
            {
                seen = c.ResponseFormat;
                c.SetResponse("<a/>", null);

                return Task.FromResult(true);
            });

            var (context, _) = NewContext(PayloadFormat.Xml, script);

            await ResponseFinaliser.ApplyAsync(context);

            seen.Should().Be(PayloadFormat.Xml);
        }

        [Fact]
        public async Task AScriptThatReturnsFalseLeavesThePlatformResponseAsync()
        {
            var script = Script(1, 0, (_, c) =>
            {
                c.SetResponse("replaced", null);

                return Task.FromResult(false);
            });

            var (context, _) = NewContext(PayloadFormat.Json, script);

            await ResponseFinaliser.ApplyAsync(context);

            Body(context).Should().Be(PlatformJson);
        }

        [Fact]
        public async Task AScriptThatThrowsLeavesThePlatformResponseAndIsLoggedAsAnErrorAsync()
        {
            var script = Script(7, 0, (_, _) => throw new InvalidOperationException("boom"));

            var (context, log) = NewContext(PayloadFormat.Json, script);

            await ResponseFinaliser.ApplyAsync(context);

            Body(context).Should().Be(PlatformJson);
            log.Entries.Should().Contain(e => e.Level == "ERROR" && e.Message.Contains("Response Inline Script 7")
                                                                 && e.Message.Contains("boom"));
        }

        [Fact]
        public async Task AScriptThatSetsNothingLeavesThePlatformResponseAsync()
        {
            var script = Script(1, 0, (_, _) => Task.FromResult(true));

            var (context, _) = NewContext(PayloadFormat.Json, script);

            await ResponseFinaliser.ApplyAsync(context);

            Body(context).Should().Be(PlatformJson);
        }

        [Fact]
        public async Task AScriptThatSetsAnEmptyBodyLeavesThePlatformResponseAsync()
        {
            var script = Script(1, 0, (_, c) =>
            {
                c.SetResponse(string.Empty, "text/plain");

                return Task.FromResult(true);
            });

            var (context, log) = NewContext(PayloadFormat.Json, script);

            await ResponseFinaliser.ApplyAsync(context);

            Body(context).Should().Be(PlatformJson);
            log.Entries.Should().Contain(e => e.Level == "ERROR" && e.Message.Contains("set no body"));
        }

        [Fact]
        public async Task AScriptThatSetsABodyOverTheLimitLeavesThePlatformResponseAsync()
        {
            var script = Script(1, 0, (_, c) =>
            {
                c.SetResponse(new byte[ResponseScriptRunner.MaximumBodyBytes + 1], "application/octet-stream");

                return Task.FromResult(true);
            });

            var (context, log) = NewContext(PayloadFormat.Json, script);

            await ResponseFinaliser.ApplyAsync(context);

            Body(context).Should().Be(PlatformJson);
            log.Entries.Should().Contain(e => e.Level == "ERROR" && e.Message.Contains("over the limit"));
        }

        [Fact]
        public async Task AScriptThatSetsABodyExactlyAtTheLimitIsUsedAsync()
        {
            var script = Script(1, 0, (_, c) =>
            {
                c.SetResponse(new byte[ResponseScriptRunner.MaximumBodyBytes], "application/octet-stream");

                return Task.FromResult(true);
            });

            var (context, _) = NewContext(PayloadFormat.Json, script);

            await ResponseFinaliser.ApplyAsync(context);

            context.EntityAnalysisModelInstanceEntryPayload.ResponseBody.Length.Should()
                .Be(ResponseScriptRunner.MaximumBodyBytes);
        }

        [Theory]
        [InlineData("not a media type")]
        [InlineData("application/json\r\nX-Injected: 1")]
        [InlineData("application/json\nSet-Cookie: a=b")]
        [InlineData("text/html\0")]
        [InlineData("/json")]
        [InlineData("application/")]
        public async Task AnInvalidContentTypeLeavesThePlatformResponseAndNeverReachesAHeaderAsync(string contentType)
        {
            var script = Script(1, 0, (_, c) =>
            {
                c.SetResponse("body", contentType);

                return Task.FromResult(true);
            });

            var (context, log) = NewContext(PayloadFormat.Json, script);

            await ResponseFinaliser.ApplyAsync(context);

            Body(context).Should().Be(PlatformJson);
            context.EntityAnalysisModelInstanceEntryPayload.ResponseContentType.Should().Be("application/json");
            log.Entries.Should().Contain(e => e.Level == "ERROR" && e.Message.Contains("not a valid media type"));
        }

        [Theory]
        [InlineData("application/soap+xml; charset=utf-8; action=\"urn:x\"")]
        [InlineData("text/xml")]
        [InlineData("application/vnd.vendor.v2+json")]
        [InlineData("text/plain; charset=iso-8859-1")]
        [InlineData("application/x-www-form-urlencoded")]
        public async Task ValidContentTypesWithParametersAreUsedExactlyAsGivenAsync(string contentType)
        {
            var script = Script(1, 0, (_, c) =>
            {
                c.SetResponse("body", contentType);

                return Task.FromResult(true);
            });

            var (context, _) = NewContext(PayloadFormat.Json, script);

            await ResponseFinaliser.ApplyAsync(context);

            context.EntityAnalysisModelInstanceEntryPayload.ResponseContentType.Should().Be(contentType);
        }

        [Fact]
        public async Task AScriptThatRunsLongerThanTheTimeoutIsAbandonedAndThePlatformResponseIsSentAsync()
        {
            var script = Script(3, 0, async (_, c) =>
            {
                await Task.Delay(TimeSpan.FromSeconds(30));
                c.SetResponse("late", null);

                return true;
            });

            var (context, log) = NewContext(PayloadFormat.Json, script);

            var stopwatch = Stopwatch.StartNew();
            await ResponseFinaliser.ApplyAsync(context);
            stopwatch.Stop();

            Body(context).Should().Be(PlatformJson);
            stopwatch.Elapsed.Should().BeLessThan(TimeSpan.FromSeconds(10));
            log.Entries.Should().Contain(e =>
                e.Level == "ERROR" && e.Message.Contains("Response Inline Script 3 timed out"));
        }

        [Fact]
        public async Task TheTimeoutComesFromTheEnvironmentSettingWhenOneIsGivenAsync()
        {
            var script = Script(1, 0, async (_, c) =>
            {
                await Task.Delay(TimeSpan.FromSeconds(30));
                c.SetResponse("late", null);

                return true;
            });

            var (context, log) = NewContext(PayloadFormat.Json, script);
            var withSetting = new Context
            {
                EntityAnalysisModel = context.EntityAnalysisModel,
                EntityAnalysisModelInstanceEntryPayload = context.EntityAnalysisModelInstanceEntryPayload,
                Log = log,
                Stopwatch = Stopwatch.StartNew(),
                Environment = TestDynamicEnvironment.Create(new Dictionary<string, string>
                    { ["ResponseScriptTimeoutMilliseconds"] = "150" })
            };

            var stopwatch = Stopwatch.StartNew();
            await ResponseFinaliser.ApplyAsync(withSetting);
            stopwatch.Stop();

            stopwatch.Elapsed.Should().BeLessThan(TimeSpan.FromSeconds(2));
            log.Entries.Should().Contain(e => e.Message.Contains("timed out after 150 milliseconds"));
        }

        [Fact]
        public async Task OnlyTheFirstOfSeveralResponseScriptsIsUsedInRegistrationOrderAsync()
        {
            var ran = new List<int>();

            var (context, log) = NewContext(PayloadFormat.Json, Script(5, 0, Make(5)), Script(6, 9, Make(6)),
                Script(4, 3, Make(4)));

            await ResponseFinaliser.ApplyAsync(context);

            ran.Should().Equal(4);
            Body(context).Should().Be("from 4");
            log.Entries.Should().Contain(e => e.Level == "WARN" && e.Message.Contains("3 Response Inline Scripts")
                                                                && e.Message.Contains("Id 4"));

            return;

            Func<object, Context, Task<bool>> Make(int id) => (_, c) =>
            {
                ran.Add(id);
                c.SetResponse("from " + id, null);

                return Task.FromResult(true);
            };
        }

        [Fact]
        public async Task PayloadScriptsAreNeverRunByTheResponseHookAsync()
        {
            var ran = false;

            var payloadOnly = Script(1, 0, (_, _) =>
            {
                ran = true;

                return Task.FromResult(true);
            }, EntityAnalysisModelInlineScriptEventTypeEnum.Payload);

            var (context, _) = NewContext(PayloadFormat.Json, payloadOnly);

            await ResponseFinaliser.ApplyAsync(context);

            ran.Should().BeFalse();
            Body(context).Should().Be(PlatformJson);
        }

        [Fact]
        public async Task ResponseScriptsAreNeverRunByThePayloadEventAsync()
        {
            var ran = false;

            var responseOnly = Script(1, 0, (_, _) =>
            {
                ran = true;

                return Task.FromResult(true);
            });

            var (context, _) = NewContext(PayloadFormat.Json, responseOnly);

            await context.ExecuteInlineScriptsAsync();

            ran.Should().BeFalse();
        }

        [Fact]
        public async Task TheArchiveAndThePlatformResponseJsonAreNeverTouchedByAResponseScriptAsync()
        {
            var script = Script(1, 0, (_, c) =>
            {
                c.SetResponse("replaced", "text/plain");

                return Task.FromResult(true);
            });

            var (context, _) = NewContext(PayloadFormat.Json, script);
            var payload = context.EntityAnalysisModelInstanceEntryPayload;
            var archive = payload.ArchiveJson;
            var response = payload.ResponseJson;

            await ResponseFinaliser.ApplyAsync(context);

            payload.ArchiveJson.Should().BeSameAs(archive);
            payload.ResponseJson.Should().BeSameAs(response);
            Encoding.UTF8.GetString(payload.ResponseJson).Should().Be(PlatformJson);
        }

        [Fact]
        public async Task TheScriptedBodyIsWhatEveryChannelReadsThroughResolveAsync()
        {
            var script = Script(1, 0, (_, c) =>
            {
                c.SetResponse("<soap/>", "application/soap+xml");

                return Task.FromResult(true);
            });

            var (context, _) = NewContext(PayloadFormat.Xml, script);

            await ResponseFinaliser.ApplyAsync(context);

            var (body, contentType) = ResponseFinaliser.Resolve(context);

            Encoding.UTF8.GetString(body).Should().Be("<soap/>");
            contentType.Should().Be("application/soap+xml");
        }

        [Fact]
        public async Task TheImplicitAsynchronousTimeoutResponseIsNotChangedByAScriptAsync()
        {
            var script = Script(1, 0, (_, c) =>
            {
                c.SetResponse("scripted", "text/plain");

                return Task.FromResult(true);
            });

            var (context, _) = NewContext(PayloadFormat.Json, script);
            context.ImplicitAsyncTimedOut = true;
            context.ImplicitAsyncTimeoutResponseJson = [.. "{\"ImplicitAsyncTimedOut\":true}"u8];

            await ResponseFinaliser.ApplyAsync(context);

            var (body, contentType) = ResponseFinaliser.Resolve(context);

            Encoding.UTF8.GetString(body).Should().Be("{\"ImplicitAsyncTimedOut\":true}");
            contentType.Should().Be("application/json");
        }

        [Fact]
        public async Task WithNoResponseScriptTheResultIsExactlyTheApplyResultAsync()
        {
            var (context, _) = NewContext(PayloadFormat.Xml);
            var (other, _) = NewContext(PayloadFormat.Xml);

            await ResponseFinaliser.ApplyAsync(context);
            Action<Context> apply = ResponseFinaliser.Apply;
            apply(other);

            context.EntityAnalysisModelInstanceEntryPayload.ResponseBody.Should()
                .Equal(other.EntityAnalysisModelInstanceEntryPayload.ResponseBody);
        }

        [Fact]
        public async Task AScriptThatWritesTheBodyAsBytesIsUsedByteForByteAsync()
        {
            var bytes = new byte[] { 0x01, 0x02, 0xFF, 0x00, 0x7F };

            var script = Script(1, 0, (_, c) =>
            {
                c.SetResponse(bytes, "application/octet-stream");

                return Task.FromResult(true);
            });

            var (context, _) = NewContext(PayloadFormat.Json, script);

            await ResponseFinaliser.ApplyAsync(context);

            context.EntityAnalysisModelInstanceEntryPayload.ResponseBody.Should().Equal(bytes);
        }

        [Fact]
        public async Task AScriptThatWritesNonAsciiTextProducesUtf8Async()
        {
            var script = Script(1, 0, (_, c) =>
            {
                c.SetResponse("caf\u00E9 \u20AC \uD83D\uDE00", "text/plain; charset=utf-8");

                return Task.FromResult(true);
            });

            var (context, _) = NewContext(PayloadFormat.Json, script);

            await ResponseFinaliser.ApplyAsync(context);

            Body(context).Should().Be("caf\u00E9 \u20AC \uD83D\uDE00");
        }

        [Fact]
        public async Task TheScriptCanReadThePayloadOfTheInvocationAsWellAsTheResponseAsync()
        {
            var script = Script(1, 0, (_, c) =>
            {
                c.SetResponse(c.EntityAnalysisModelInstanceEntryPayload.EntityAnalysisModelInstanceEntryGuid.ToString(),
                    null);

                return Task.FromResult(true);
            });

            var (context, _) = NewContext(PayloadFormat.Json, script);

            await ResponseFinaliser.ApplyAsync(context);

            Body(context).Should().Be(context.EntityAnalysisModelInstanceEntryPayload
                .EntityAnalysisModelInstanceEntryGuid.ToString());
        }

        [Fact]
        public async Task AResponseScriptThatRunsAfterAFailedOneInAnEarlierInvocationStartsFromACleanContextAsync()
        {
            var calls = 0;

            var script = Script(1, 0, (_, c) =>
            {
                calls++;

                if (calls == 1)
                {
                    throw new InvalidOperationException("first fails");
                }

                c.SetResponse("second works", null);

                return Task.FromResult(true);
            });

            var (first, _) = NewContext(PayloadFormat.Json, script);
            var (second, _) = NewContext(PayloadFormat.Json, script);

            await ResponseFinaliser.ApplyAsync(first);
            await ResponseFinaliser.ApplyAsync(second);

            Body(first).Should().Be(PlatformJson);
            Body(second).Should().Be("second works");
        }

        [Fact]
        public async Task ManyConcurrentInvocationsEachGetTheirOwnScriptedBodyAsync()
        {
            var script = Script(1, 0, (_, c) =>
            {
                c.SetResponse("ref=" + (string?)c.ResponseJObject?["EntityInstanceEntryId"], null);

                return Task.FromResult(true);
            });

            var contexts = Enumerable.Range(0, 200).Select(i =>
            {
                var (context, _) = NewContext(PayloadFormat.Json, script);
                context.EntityAnalysisModelInstanceEntryPayload.ResponseJson =
                    Encoding.UTF8.GetBytes("{\"EntityInstanceEntryId\":\"id-" + i + "\"}");

                return context;
            }).ToList();

            await Task.WhenAll(contexts.Select(ResponseFinaliser.ApplyAsync));

            for (var i = 0; i < contexts.Count; i++)
            {
                Body(contexts[i]).Should().Be("ref=id-" + i);
            }
        }

        [Theory]
        [InlineData(null, "application/json", false)]
        [InlineData("", "application/json", false)]
        [InlineData("   ", "application/json", false)]
        [InlineData("text/plain", "text/plain", false)]
        public void TryAcceptAppliesTheDefaultContentTypeOnlyWhenNoneWasSet(string given, string expected, bool unused)
        {
            ResponseScriptRunner.TryAccept([1], given, "application/json", out var accepted, out _)
                .Should().BeTrue();
            accepted.Should().Be(expected);
            unused.Should().BeFalse();
        }

        [Fact]
        public void TryAcceptRefusesANullBodyWithAReason()
        {
            ResponseScriptRunner.TryAccept(null, "text/plain", "application/json", out var accepted, out var reason)
                .Should().BeFalse();
            accepted.Should().BeNull();
            reason.Should().NotBeNullOrEmpty();
        }
    }
}