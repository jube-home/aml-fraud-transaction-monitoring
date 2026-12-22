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
using FluentAssertions;
using MessagePack;
using Svirfd.Feed;
using Svirfd.Store;
using Xunit;

namespace Jube.Test.Svirfd.Library.AddressType
{
    [Trait("Category", "Unit")]
    public sealed class AddressTypeFeedTests
    {
        public sealed class OldPtr
        {
            public string HostName { get; set; } = "";
            public string? NetworkType { get; set; }
            public string SampledFrom { get; set; } = "";
            public string? City { get; set; }
            public int NamedSamples { get; set; }
        }

        [Fact]
        public void AnOldPayloadWithoutTheFields_ReadsAsUnknownAgreement()
        {
            var bytes = MessagePackSerializer.Serialize(
                new OldPtr { HostName = "x.example", NetworkType = "Hosting", SampledFrom = "1.2.3.4" },
                FeedCodec.Options);
            var ptr = MessagePackSerializer.Deserialize<PtrInfo>(bytes, FeedCodec.Options);
            ptr.HostName.Should().Be("x.example");
            ptr.NetworkType.Should().Be("Hosting");
            ptr.TypeVotes.Should().Be(0);
            ptr.TypeSamples.Should().Be(0);
        }

        [Fact]
        public void TheVotes_RoundTripThroughTheFeed()
        {
            var b = new SnapshotBuilder();
            b.Routes.Add(("20.0.0.0/8", SnapshotBuilder.Route("20.0.0.0/8", 64500)));
            b.Ptrs.Add(("20.1.0.0/24", new PtrInfo("x.example", "Hosting", "20.1.0.1", TypeVotes: 2, TypeSamples: 3)));
            var bytes = MessagePackSerializer.Serialize(FeedCodec.ToDto(b.Build()), FeedCodec.Options);
            var s = FeedCodec.FromDto(MessagePackSerializer.Deserialize<SnapshotDto>(bytes, FeedCodec.Options));
            s.Ptr4.Entries().Single().Value.Should().Match<PtrInfo>(p => p.TypeVotes == 2 && p.TypeSamples == 3);
        }

        [Fact]
        public void TheNewFields_ComeLastInTheRecord_SoNoExistingFieldMoves()
        {
            var names = typeof(PtrInfo).GetProperties()
                .Where(p => p.DeclaringType == typeof(PtrInfo) && p.Name != "EqualityContract").Select(p => p.Name)
                .ToArray();
            names[^2..].Should().Equal("TypeVotes", "TypeSamples");
            names[..^2].Should().Equal("HostName", "NetworkType", "SampledFrom", "City", "CityCountry", "Lat", "Lon",
                "NameCountry", "NamedSamples", "SampledAt", "CityKind");
        }

        [Fact]
        public void TheLocalLibraryAndTheService_GiveTheSameBlock_ForTheSameFeed()
        {
            var b = new SnapshotBuilder();
            OperatorFixture.Add(b, 20, 64500, "ACME Acme Hosting", 400, i => i % 25 == 0 ? "Residential" : "Hosting");
            b.Lists.Add(("20.0.0.0/12", [new ListEntry("20.0.0.0/12", "aws", "AWS", "cloud", "eu-west-1", "EC2")]));

            var service = new IndexStore();
            var serviceSnapshot = b.Build();
            service.Set(serviceSnapshot);
            var bytes = MessagePackSerializer.Serialize(FeedCodec.ToDto(b.Build()), FeedCodec.Options);
            var library = new IndexStore();
            library.Set(FeedCodec.FromDto(MessagePackSerializer.Deserialize<SnapshotDto>(bytes, FeedCodec.Options)));

            foreach (var ip in new[] { "20.0.0.1", "20.0.25.7", "20.1.100.1", "20.200.0.1" })
            {
                var api = OperatorFixture.Resolve(service.Current!, ip).AddressType;
                var local = OperatorFixture.Resolve(library.Current!, ip).AddressType;
                api.Should().NotBeNull(ip);
                local.Should().BeEquivalentTo(api, ip);
            }

            library.Current!.AddressType!.Check.Should().BeEquivalentTo(service.Current!.AddressType!.Check);
        }
    }
}