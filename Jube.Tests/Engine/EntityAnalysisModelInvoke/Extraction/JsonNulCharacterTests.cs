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

using System.IO;
using System.Linq;
using System.Text;
using FluentAssertions;
using Jube.Engine.EntityAnalysisModelInvoke.Extraction;
using Jube.Engine.EntityAnalysisModelInvoke.Extraction.Helpers;
using Jube.Service.Invoke;
using Newtonsoft.Json;
using Xunit;

namespace Jube.Test.Engine.EntityAnalysisModelInvoke.Extraction
{
    [Trait("Category", "Unit")]
    public sealed class JsonNulCharacterTests
    {
        [Theory]
        [InlineData("{\"a\":\"x\\u0000y\"}")]
        [InlineData("{\"a\\u0000\":\"x\"}")]
        [InlineData("{\"a\":\"\\\\\\u0000\"}")]
        [InlineData("{\"a\":\"\\u00000\"}")]
        public void AnEscapedNulIsFound(string json)
        {
            JsonNulCharacter.IsPresent(Encoding.UTF8.GetBytes(json)).Should().BeTrue();
        }

        [Fact]
        public void ARawNulByteIsFound()
        {
            JsonNulCharacter.IsPresent(new byte[] { (byte)'{', (byte)'"', 0, (byte)'"', (byte)'}' }).Should().BeTrue();
        }

        [Theory]
        [InlineData("{\"a\":\"x\"}")]
        [InlineData("{\"a\":\"\\\\u0000\"}")]
        [InlineData("{\"a\":\"\\u0001 u0000\"}")]
        public void TextThatOnlyLooksLikeANulIsNot(string json)
        {
            JsonNulCharacter.IsPresent(Encoding.UTF8.GetBytes(json)).Should().BeFalse();
        }

        [Fact]
        public void AUtf16BodyIsJudgedByItsCharactersNotItsZeroBytes()
        {
            var clean = Encoding.Unicode.GetPreamble().Concat(Encoding.Unicode.GetBytes("{\"a\":\"x\"}")).ToArray();
            var escaped = Encoding.Unicode.GetPreamble().Concat(Encoding.Unicode.GetBytes("{\"a\":\"x\\u0000\"}"))
                .ToArray();

            JsonNulCharacter.IsPresent(clean).Should().BeFalse();
            JsonNulCharacter.IsPresent(escaped).Should().BeTrue();
        }

        [Fact]
        public void TheInvokeReaderRefusesABodyHoldingANul()
        {
            var body = new MemoryStream("{\"AccountId\":\"a\\u0000\"}"u8.ToArray());

            var create = () => RequestJsonAccessor.Create(body);

            create.Should().Throw<JsonReaderException>();
        }

        [Fact]
        public void TheInboundQueueRefusesABodyHoldingANul()
        {
            InboundQueueService.IsJson("{\"AccountId\":\"a\\u0000\"}"u8.ToArray()).Should().BeFalse();
            InboundQueueService.IsJson("{\"AccountId\":\"a\"}"u8.ToArray()).Should().BeTrue();
        }
    }
}
