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

using System.Text;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Dictionary;
using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload;
using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload;
using Jube.Engine.Helpers;
using Svirfd;
using Xunit;
using Svirfd.AddressType;
using MessagePack.Resolvers;
using MessagePack;
using Jube.Svirfd;
using Jube.Engine.Helpers.RespMessageQueueSerialization;

namespace Jube.Test.Engine.Svirfd
{
    [Trait("Category", "Unit")]
    public sealed class SvirfdArchiveSerialisationTests
    {
        [Fact]
        public async Task TheArchiveWritesOnlyTheReportTableRecordsAsCamelCaseWireJsonAsync()
        {
            var record = await Jube.Test.Svirfd.SvirfdFixture.RecordAsync("37.30.56.54");
            var other = await Jube.Test.Svirfd.SvirfdFixture.RecordAsync("185.220.101.151");

            var payload = new EntityAnalysisModelInstanceEntryPayload
            {
                Svirfd = new PooledDictionary<string, IpResponse> { ["IP"] = record, ["Other"] = other },
                SvirfdArchiveNames = ["IP"]
            };

            var json = Encoding.UTF8.GetString(BuildJsonResponses.BuildFullJson(payload,
                new JsonSerializationHelper().ArchiveJsonSerializer));

            using var document = System.Text.Json.JsonDocument.Parse(json);

            var svirfd = document.RootElement.GetProperty("svirfd");
            svirfd.TryGetProperty("Other", out _).Should().BeFalse();
            svirfd.GetProperty("IP").GetProperty("asn").GetProperty("name").GetString().Should()
                .Be("T-Mobile Polska S.A.");
        }

        [Fact]
        public async Task ARecordArchivedBeforeAddressTypesOpensWithoutOneAsync()
        {
            var record = await Jube.Test.Svirfd.SvirfdFixture.RecordAsync("37.30.56.54");
            var node = System.Text.Json.Nodes.JsonNode.Parse(SvirfdJson.Serialize(record))!.AsObject();
            node.Remove("addressType");
            node["location"]!.AsObject().Remove("decision");

            var restored = SvirfdJson.Deserialize(node.ToJsonString())!;

            restored.AddressType.Should().BeNull();
            restored.Location.Decision.Should().BeNull();
            SvirfdDrift.Compare(restored, record).Should().BeEmpty();
        }

        [Fact]
        public async Task TheAddressTypeSurvivesTheQueueAsync()
        {
            var record = await Jube.Test.Svirfd.SvirfdFixture.RecordAsync("37.30.56.54") with
            {
                AddressType = new AddressTypeBlock("mobile", "name", 0.1, 0.95, null, 0.02,
                    [new AddressTypeEvidence("signal", "detail", "mobile")], "at-1")
            };
            var options = MessagePackSerializerOptions.Standard.WithResolver(CompositeResolver.Create(
                SvirfdMessagePackResolver.Instance, StandardResolver.Instance));

            var restored = MessagePackSerializer.Deserialize<IpResponse>(
                MessagePackSerializer.Serialize(record, options), options);

            restored.AddressType.Should().BeEquivalentTo(record.AddressType);
        }
    }
}