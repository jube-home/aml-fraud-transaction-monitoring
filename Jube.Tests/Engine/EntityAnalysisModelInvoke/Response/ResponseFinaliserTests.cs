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
using System.Text;
using FluentAssertions;
using Jube.Dto.Options;
using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload;
using Jube.Engine.EntityAnalysisModelInvoke.Response;
using Xunit;
using Context = Jube.Engine.EntityAnalysisModelInvoke.Context.Context;
using EntityAnalysisModel = Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.EntityAnalysisModel;

namespace Jube.Test.Engine.EntityAnalysisModelInvoke.Response
{
    [Trait("Category", "Unit")]
    public sealed class ResponseFinaliserTests
    {
        private const string PlatformJson = "{\"Payload\":{\"AccountId\":\"A1\",\"Amount\":12.5}}";

        private static Context NewContext(PayloadFormat format, string responseJson = PlatformJson,
            string archiveJson = "{\"Archive\":true}")
        {
            return new Context
            {
                EntityAnalysisModel = new EntityAnalysisModel { Flags = { PayloadFormat = format } },
                EntityAnalysisModelInstanceEntryPayload = new EntityAnalysisModelInstanceEntryPayload
                {
                    ResponseJson = responseJson == null ? null : Encoding.UTF8.GetBytes(responseJson),
                    ArchiveJson = archiveJson == null ? null : Encoding.UTF8.GetBytes(archiveJson)
                }
            };
        }

        private static string Text(byte[] bytes)
        {
            return Encoding.UTF8.GetString(bytes);
        }

        [Fact]
        public void AJsonModelKeepsThePlatformJsonByteForByteAndTheJsonContentType()
        {
            var context = NewContext(PayloadFormat.Json);

            ResponseFinaliser.Apply(context);

            var payload = context.EntityAnalysisModelInstanceEntryPayload;
            payload.ResponseBody.Should().BeSameAs(payload.ResponseJson);
            payload.ResponseContentType.Should().Be("application/json");
        }

        [Fact]
        public void AnXmlModelTranscodesThePlatformJsonAndSetsTheXmlContentType()
        {
            var context = NewContext(PayloadFormat.Xml);

            ResponseFinaliser.Apply(context);

            var payload = context.EntityAnalysisModelInstanceEntryPayload;
            Text(payload.ResponseBody).Should().Contain("<Response><Payload><AccountId>A1</AccountId><Amount>12.5</Amount></Payload></Response>");
            payload.ResponseContentType.Should().Be("application/xml");
        }

        [Fact]
        public void TheArchiveJsonIsNeverTouchedWhateverTheFormat()
        {
            var context = NewContext(PayloadFormat.Xml);
            var archive = context.EntityAnalysisModelInstanceEntryPayload.ArchiveJson;
            var copy = (byte[])archive.Clone();

            ResponseFinaliser.Apply(context);

            context.EntityAnalysisModelInstanceEntryPayload.ArchiveJson.Should().BeSameAs(archive);
            archive.Should().Equal(copy);
        }

        [Fact]
        public void ThePlatformResponseJsonIsNeverTouchedWhateverTheFormat()
        {
            var context = NewContext(PayloadFormat.Xml);
            var response = context.EntityAnalysisModelInstanceEntryPayload.ResponseJson;

            ResponseFinaliser.Apply(context);

            Text(context.EntityAnalysisModelInstanceEntryPayload.ResponseJson).Should().Be(PlatformJson);
            context.EntityAnalysisModelInstanceEntryPayload.ResponseJson.Should().BeSameAs(response);
        }

        [Theory]
        [InlineData(PayloadFormat.Json)]
        [InlineData(PayloadFormat.Xml)]
        public void AnEmptyResponseFallsBackToTheArchiveJsonAsTheOtherChannelsDo(PayloadFormat format)
        {
            var context = NewContext(format, string.Empty);

            ResponseFinaliser.Apply(context);

            Text(context.EntityAnalysisModelInstanceEntryPayload.ResponseBody).Should()
                .Contain(format == PayloadFormat.Xml ? "<Response><Archive>true</Archive></Response>" : "{\"Archive\":true}");
        }

        [Fact]
        public void ResolveReturnsTheAppliedBodyAndItsContentType()
        {
            var context = NewContext(PayloadFormat.Xml);
            ResponseFinaliser.Apply(context);

            var (body, contentType) = ResponseFinaliser.Resolve(context);

            body.Should().BeSameAs(context.EntityAnalysisModelInstanceEntryPayload.ResponseBody);
            contentType.Should().Be("application/xml");
        }

        [Fact]
        public void ResolveAppliesLazilyWhenNothingHasBeenAppliedYet()
        {
            var context = NewContext(PayloadFormat.Xml);

            var (body, contentType) = ResponseFinaliser.Resolve(context);

            Text(body).Should().Contain("<Response>");
            contentType.Should().Be("application/xml");
        }

        [Fact]
        public void ResolveUsesTheImplicitAsyncTimeoutBodyWhenTheInvocationTimedOut()
        {
            var context = NewContext(PayloadFormat.Xml);
            ResponseFinaliser.Apply(context);
            context.ImplicitAsyncTimedOut = true;
            context.ImplicitAsyncTimeoutResponseBody = Encoding.UTF8.GetBytes("<Response>timeout</Response>");

            var (body, contentType) = ResponseFinaliser.Resolve(context);

            Text(body).Should().Be("<Response>timeout</Response>");
            contentType.Should().Be("application/xml");
        }

        [Fact]
        public void ResolveTranscodesTheTimeoutJsonWhenOnlyTheJsonWasStored()
        {
            var context = NewContext(PayloadFormat.Xml);
            context.ImplicitAsyncTimedOut = true;
            context.ImplicitAsyncTimeoutResponseJson = Encoding.UTF8.GetBytes("{\"ImplicitAsyncTimedOut\":true}");

            var (body, _) = ResponseFinaliser.Resolve(context);

            Text(body).Should().Contain("<Response><ImplicitAsyncTimedOut>true</ImplicitAsyncTimedOut></Response>");
        }

        [Fact]
        public void AJsonTimeoutResponseStaysJson()
        {
            var context = NewContext(PayloadFormat.Json);
            context.ImplicitAsyncTimedOut = true;
            context.ImplicitAsyncTimeoutResponseJson = Encoding.UTF8.GetBytes("{\"ImplicitAsyncTimedOut\":true}");

            var (body, contentType) = ResponseFinaliser.Resolve(context);

            Text(body).Should().Be("{\"ImplicitAsyncTimedOut\":true}");
            contentType.Should().Be("application/json");
        }

        [Fact]
        public void ALaterBackgroundCompletionCannotChangeAnAlreadyTakenTimeoutBody()
        {
            var context = NewContext(PayloadFormat.Xml);
            context.ImplicitAsyncTimedOut = true;
            context.ImplicitAsyncTimeoutResponseBody = Encoding.UTF8.GetBytes("<Response>timeout</Response>");

            context.EntityAnalysisModelInstanceEntryPayload.ResponseJson = Encoding.UTF8.GetBytes("{\"Late\":1}");
            ResponseFinaliser.Apply(context);

            Text(ResponseFinaliser.Resolve(context).Body).Should().Be("<Response>timeout</Response>");
        }

        [Fact]
        public void TheCompletedResponseIsPublishedEvenWhenTheCallerWasAnsweredWithTheTimeoutPlaceholder()
        {
            var context = NewContext(PayloadFormat.Json);
            context.ImplicitAsyncTimedOut = true;
            context.ImplicitAsyncTimeoutResponseBody = Encoding.UTF8.GetBytes("{\"ImplicitAsyncTimedOut\":true}");
            ResponseFinaliser.Apply(context);

            var (placeholder, _) = ResponseFinaliser.Resolve(context);
            var (body, contentType) = ResponseFinaliser.ResolveCompleted(context);

            Text(placeholder).Should().Be("{\"ImplicitAsyncTimedOut\":true}");
            Text(body).Should().Be(PlatformJson);
            contentType.Should().Be("application/json");
        }

        [Fact]
        public void TheCompletedResponseOfAnXmlModelKeepsItsXmlFormWhenTheCallerWasAnsweredWithTheTimeoutPlaceholder()
        {
            var context = NewContext(PayloadFormat.Xml);
            context.ImplicitAsyncTimedOut = true;
            context.ImplicitAsyncTimeoutResponseBody = Encoding.UTF8.GetBytes("<Response>timeout</Response>");
            ResponseFinaliser.Apply(context);

            var (body, contentType) = ResponseFinaliser.ResolveCompleted(context);

            Text(body).Should().Contain("<AccountId>A1</AccountId>").And.NotContain("timeout");
            contentType.Should().Be("application/xml");
        }

        [Theory]
        [InlineData(PayloadFormat.Json, "application/json")]
        [InlineData(PayloadFormat.Xml, "application/xml")]
        public void TheDefaultContentTypeFollowsTheModelFormat(PayloadFormat format, string expected)
        {
            ResponseFinaliser.DefaultContentType(NewContext(format)).Should().Be(expected);
        }

        [Fact]
        public void ToWireOfAJsonModelReturnsTheSameInstance()
        {
            var bytes = Encoding.UTF8.GetBytes(PlatformJson);

            ResponseFinaliser.ToWire(NewContext(PayloadFormat.Json), bytes).Should().BeSameAs(bytes);
        }

        [Fact]
        public void ToWireOfNullIsNullForEitherFormat()
        {
            ResponseFinaliser.ToWire(NewContext(PayloadFormat.Json), null).Should().BeNull();
            ResponseFinaliser.ToWire(NewContext(PayloadFormat.Xml), null).Should().BeNull();
        }

        [Fact]
        public void TheAsynchronousCallbackTokenResponseIsTranscodedLikeAnyOther()
        {
            var context = NewContext(PayloadFormat.Xml, "{\"EntityAnalysisModelInstanceEntryGuid\":\"8b3f1c4e-0000-4000-8000-0000000000aa\"}");

            ResponseFinaliser.Apply(context);

            Text(context.EntityAnalysisModelInstanceEntryPayload.ResponseBody).Should().Contain(
                "<Response><EntityAnalysisModelInstanceEntryGuid>8b3f1c4e-0000-4000-8000-0000000000aa</EntityAnalysisModelInstanceEntryGuid></Response>");
        }

        [Fact]
        public void ApplyCalledTwiceGivesTheSameBodyAndNeverDoubleTranscodes()
        {
            var context = NewContext(PayloadFormat.Xml);

            ResponseFinaliser.Apply(context);
            var first = Text(context.EntityAnalysisModelInstanceEntryPayload.ResponseBody);
            ResponseFinaliser.Apply(context);

            Text(context.EntityAnalysisModelInstanceEntryPayload.ResponseBody).Should().Be(first);
        }
    }
}
