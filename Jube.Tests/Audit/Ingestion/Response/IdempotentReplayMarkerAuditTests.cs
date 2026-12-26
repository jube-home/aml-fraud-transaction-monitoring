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

using System.Linq;
using System.Text;
using System.Xml.Linq;
using FluentAssertions;
using Jube.Engine.EntityAnalysisModelInvoke.Response;
using Xunit;

namespace Jube.Test.Audit.Ingestion.Response
{
    [Trait("Category", "Unit")]
    public sealed class IdempotentReplayMarkerAuditTests
    {
        private static string Mark(string body, string contentType)
        {
            return Encoding.UTF8.GetString(IdempotentReplayMarker.Mark(Encoding.UTF8.GetBytes(body), contentType));
        }

        [Theory]
        [InlineData("{}", "{\"IdempotentReplayed\":true}")]
        [InlineData("{ }", "{ \"IdempotentReplayed\":true}")]
        [InlineData("{\"a\":1}", "{\"a\":1,\"IdempotentReplayed\":true}")]
        [InlineData(" {\"a\":\"}\"} \n", " {\"a\":\"}\",\"IdempotentReplayed\":true} \n")]
        [InlineData("[1]", "[1]")]
        [InlineData("\"text\"", "\"text\"")]
        [InlineData("{\"a\":1} x", "{\"a\":1} x")]
        public void AJsonObjectIsMarkedBeforeItsClosingBraceAndAnythingElseIsReturnedUnchanged(string body,
            string expected)
        {
            Mark(body, "application/json; charset=utf-8").Should().Be(expected);
            Mark(body, "application/problem+json").Should().Be(expected);
        }

        [Theory]
        [InlineData("text/plain")]
        [InlineData(null)]
        public void ANonJsonContentTypeIsReturnedAsTheSameInstance(string contentType)
        {
            var body = "{\"a\":1}"u8.ToArray();

            IdempotentReplayMarker.Mark(body, contentType).Should().BeSameAs(body);
        }

        [Fact]
        public void AnEmptyOrNullBodyIsReturnedAsGiven()
        {
            var empty = System.Array.Empty<byte>();

            IdempotentReplayMarker.Mark(empty, "application/json").Should().BeSameAs(empty);
            IdempotentReplayMarker.Mark(null, "application/json").Should().BeNull();
        }

        [Theory]
        [InlineData("<?xml version=\"1.0\" encoding=\"utf-8\"?><Response><A>1</A></Response>",
            "<?xml version=\"1.0\" encoding=\"utf-8\"?><Response><A>1</A><IdempotentReplayed>true</IdempotentReplayed></Response>")]
        [InlineData("<Response/>", "<Response/>")]
        [InlineData("<Response><A>1</A></Response>\n",
            "<Response><A>1</A><IdempotentReplayed>true</IdempotentReplayed></Response>\n")]
        [InlineData("text", "text")]
        public void AnXmlResponseIsMarkedBeforeItsClosingRootAndLoadsAsXml(string body, string expected)
        {
            foreach (var marked in new[] { "application/xml", "application/soap+xml" }.Select(contentType => Mark(body, contentType)))
            {

                marked.Should().Be(expected);

                if (expected != body)
                {
                    XDocument.Parse(marked).Should().NotBeNull();
                }
            }
        }
    }
}