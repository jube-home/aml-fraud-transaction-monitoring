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

using FluentAssertions;
using Jube.App.Wire;
using Microsoft.AspNetCore.Http;
using Xunit;

namespace Jube.Test.App.Wire
{
    [Trait("Category", "Unit")]
    public sealed class WireMediaTypeTests
    {
        [Theory]
        [InlineData("application/x-msgpack", true)]
        [InlineData("Application/X-MsgPack", true)]
        [InlineData("application/x-msgpack; charset=binary", true)]
        [InlineData("application/x-msgpack ASC  -- ", false)]
        [InlineData("application/x-msgpack' AND '1'='1", false)]
        [InlineData("application/x-msgpackx", false)]
        [InlineData("application/json", false)]
        [InlineData("", false)]
        [InlineData(null, false)]
        public void AMessagePackBodyIsRecognisedOnlyByItsExactMediaType(string? contentType, bool expected)
        {
            WireMediaType.IsMessagePack(contentType!).Should().Be(expected);
        }

        [Theory]
        [InlineData("application/x-jube-encrypted", true)]
        [InlineData("application/x-jube-encrypted ASC  -- ", false)]
        [InlineData("application/x-jube-encryptedx", false)]
        [InlineData(null, false)]
        public void AnEncryptedBodyIsRecognisedOnlyByItsExactMediaType(string? contentType, bool expected)
        {
            WireMediaType.IsEncrypted(contentType!).Should().Be(expected);
        }

        [Theory]
        [InlineData("application/x-msgpack, application/vnd.jube.columnar+json;q=0.95, application/json;q=0.9", true,
            true)]
        [InlineData("application/json", false, false)]
        [InlineData("application/x-msgpack;q=0, application/json", false, false)]
        [InlineData("application/x-msgpack ASC  -- ", false, false)]
        [InlineData("application/x-msgpackx, application/vnd.jube.columnar+jsonx", false, false)]
        public void AnAcceptedFormatIsRecognisedOnlyByItsExactMediaType(string accept, bool messagePack,
            bool columnarJson)
        {
            var context = new DefaultHttpContext();
            context.Request.Headers.Accept = accept;

            WireMediaType.AcceptsMessagePack(context.Request).Should().Be(messagePack);
            WireMediaType.AcceptsColumnarJson(context.Request).Should().Be(columnarJson);
        }
    }
}
