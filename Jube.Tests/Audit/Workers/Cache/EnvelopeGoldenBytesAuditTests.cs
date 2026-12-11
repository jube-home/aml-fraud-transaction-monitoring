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
using FluentAssertions;
using Jube.Cache.Resp.Serialization;
using Jube.Cache.Resp.Serialization.DictionaryNoBoxing.MessagePack.Models;
using Jube.Dictionary;
using MessagePack;
using Xunit;

namespace Jube.Test.Audit.Workers.Cache
{
    [Trait("Category", "Unit")]
    [Collection("JubeCache")]
    public sealed class EnvelopeGoldenBytesAuditTests
    {
        private const string StringKeyedPlainHexNotAMasterDifferential =
            "0285A1692AA164CB3FF8000000000000A162C3A173A26869A174D348DC0B3F7ABFC080";

        private const string IntKeyedPlainHexNotAMasterDifferential = "0282012A02A26869";

        private static readonly DateTime instant = new(2024, 1, 2, 3, 4, 5, DateTimeKind.Utc);

        private static MessagePackSerializerOptions Options(bool compression) =>
            MessagePackSerializerOptionsHelper.EnveloperMessagePackSerializerWithCompressionOptions(compression);

        private static EnvelopeDictionaryNoBoxing<string> StringEnvelope()
        {
            var data = new DictionaryNoBoxing<string>();
            data.Add("i", 42);
            data.Add("d", 1.5d);
            data.Add("b", true);
            data.Add("s", "hi");
            data.Add("t", instant);

            return new EnvelopeDictionaryNoBoxing<string> { Version = 2, Data = data };
        }

        private static void AssertFiveEntries(EnvelopeDictionaryNoBoxing<string> envelope)
        {
            envelope.Version.Should().Be(2);
            envelope.Data.Count.Should().Be(5);
            envelope.Data.TryGetValue("i", out var i).Should().BeTrue();
            i.Type.Should().Be(InternalValue.ValueType.Int);
            i.AsInt().Should().Be(42);
            envelope.Data.TryGetValue("d", out var d).Should().BeTrue();
            d.Type.Should().Be(InternalValue.ValueType.Double);
            d.AsDouble().Should().Be(1.5d);
            envelope.Data.TryGetValue("b", out var b).Should().BeTrue();
            b.Type.Should().Be(InternalValue.ValueType.Bool);
            b.AsBool().Should().BeTrue();
            envelope.Data.TryGetValue("s", out var s).Should().BeTrue();
            s.Type.Should().Be(InternalValue.ValueType.String);
            s.AsString().Should().Be("hi");
            envelope.Data.TryGetValue("t", out var t).Should().BeTrue();
            t.Type.Should().Be(InternalValue.ValueType.DateTime);
            t.AsDateTime().Should().Be(instant);
            t.AsDateTime().Kind.Should().Be(DateTimeKind.Utc);
        }

        [Fact]
        public void BytesWrittenByTheMasterStringKeyedFormatterAreReadBackIntactNotAMasterDifferential()
        {
            var bytes = Convert.FromHexString(StringKeyedPlainHexNotAMasterDifferential);

            var envelope = MessagePackSerializer.Deserialize<EnvelopeDictionaryNoBoxing<string>>(bytes, Options(false));

            AssertFiveEntries(envelope);
        }

        [Fact]
        public void TheStringKeyedFormatterStillWritesTheBytesTheMasterFormatterWroteNotAMasterDifferential()
        {
            var bytes = MessagePackSerializer.Serialize(StringEnvelope(), Options(false));

            Convert.ToHexString(bytes).Should().Be(StringKeyedPlainHexNotAMasterDifferential);
        }

        [Fact]
        public void ACompressedStringKeyedEnvelopeRoundTripsToTheSameFiveEntries()
        {
            var bytes = MessagePackSerializer.Serialize(StringEnvelope(), Options(true));

            var envelope = MessagePackSerializer.Deserialize<EnvelopeDictionaryNoBoxing<string>>(bytes, Options(true));

            AssertFiveEntries(envelope);
        }

        [Fact]
        public void TheIntKeyedFormatterReadsAndWritesTheMasterBytesNotAMasterDifferential()
        {
            var bytes = Convert.FromHexString(IntKeyedPlainHexNotAMasterDifferential);

            var envelope = MessagePackSerializer.Deserialize<EnvelopeDictionaryNoBoxing<int>>(bytes, Options(false));

            envelope.Version.Should().Be(2);
            envelope.Data.Count.Should().Be(2);
            envelope.Data.TryGetValue(1, out var one).Should().BeTrue();
            one.Type.Should().Be(InternalValue.ValueType.Int);
            one.AsInt().Should().Be(42);
            envelope.Data.TryGetValue(2, out var two).Should().BeTrue();
            two.Type.Should().Be(InternalValue.ValueType.String);
            two.AsString().Should().Be("hi");

            var data = new DictionaryNoBoxing<int>();
            data.Add(1, 42);
            data.Add(2, "hi");
            var written = MessagePackSerializer.Serialize(
                new EnvelopeDictionaryNoBoxing<int> { Version = 2, Data = data }, Options(false));

            Convert.ToHexString(written).Should().Be(IntKeyedPlainHexNotAMasterDifferential);
        }
    }
}
