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
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.Json;
using FluentAssertions;
using Svirfd;
using Svirfd.AddressType;
using Svirfd.Store;
using Xunit;

namespace Jube.Test.Svirfd.Library.AddressType
{
    [Trait("Category", "Unit")]
    public sealed class AddressTypeModelTests
    {
        private static readonly DateTime at = new(2026, 12, 16, 12, 0, 0, DateTimeKind.Utc);

        private static SnapshotBuilder PureHosting(int blocks = 4096)
        {
            var b = new SnapshotBuilder();
            OperatorFixture.Add(b, 20, 64500, "ACME Acme Networks", blocks, _ => "Hosting");
            return b;
        }

        private static SnapshotBuilder Muddled()
        {
            var b = new SnapshotBuilder();
            OperatorFixture.Add(b, 21, 64501, "MUDDLE Muddle Hosting Ltd", 4096,
                i => i % 10 < 7 ? "Hosting" : "Residential");
            return b;
        }

        [Fact]
        public void TheMix_CountsBlocksByClass_PerOriginOperator_AndSkipsTheRest()
        {
            var b = new SnapshotBuilder();
            OperatorFixture.Add(b, 20, 64500, "A", 30, i => i % 3 == 0 ? "Hosting" : i % 3 == 1 ? "Cdn" : "Satellite");
            OperatorFixture.Add(b, 21, 64501, "B", 5, _ => "Backbone");
            var model = AddressTypeModel.Build(b.Build(), at);
            model.Mix.Of(64500).Should()
                .Be(new OperatorCounts(0, 0, 20, 0), "Hosting and Cdn count, Satellite does not");
            model.Mix.Of(64501).Should().Be(default(OperatorCounts));
            model.Mix.Operators.Should().Be(1, "only operators with a counted block are stored");
        }

        [Fact]
        public void TheBlocksOwnCount_IsTakenOutOfTheMix_ForItsOwnLookup()
        {
            var eleven = new SnapshotBuilder();
            OperatorFixture.Add(eleven, 20, 64500, "A", 11, _ => "Residential");
            var s = OperatorFixture.Installed(eleven);
            var withMix = OperatorFixture.Resolve(s, "20.0.0.9").AddressType!;
            withMix.Evidence.Should().Contain(e => e.Signal == "operatorMix" && e.Detail.StartsWith("10 of 10 "),
                "the block's own count is not among the ten it is compared with");

            var ten = new SnapshotBuilder();
            OperatorFixture.Add(ten, 20, 64500, "A", 10, _ => "Residential");
            var t = OperatorFixture.Installed(ten);
            OperatorFixture.Resolve(t, "20.0.0.9").AddressType!.Evidence.Should().NotContain(
                e => e.Signal == "operatorMix",
                "nine other blocks are too few; counting itself would have made ten");
        }

        [Fact]
        public void AnAddressWithNoBlockOfItsOwn_IsComparedWithEveryBlockOfTheOperator()
        {
            var b = new SnapshotBuilder();
            OperatorFixture.Add(b, 20, 64500, "A", 10, _ => "Residential");
            var s = OperatorFixture.Installed(b);
            OperatorFixture.Resolve(s, "20.200.0.1").AddressType!.Evidence.Should()
                .Contain(e => e.Signal == "operatorMix" && e.Detail.StartsWith("10 of 10 "));
        }

        [Fact]
        public void HeldOutBlocks_AreAboutATenth_AndTheSameWhateverTheOrder()
        {
            var forward = PureHosting();
            var model = AddressTypeModel.Build(forward.Build(), at);
            model.Check.HeldOut.Should().BeInRange(330, 490, "one block in ten of 4,096");
            model.Check.HeldOutWithHostname.Should().Be(model.Check.HeldOut);

            var reversed = PureHosting();
            reversed.Ptrs.Reverse();
            AddressTypeModel.Build(reversed.Build(), at).Check.HeldOut.Should().Be(model.Check.HeldOut);
        }

        [Fact]
        public void AnOperatorWhoseBlocksAgreeWithTheirNames_OpensTheGate_AndTheLabelIsServedOnAnOperatorBasis()
        {
            var s = OperatorFixture.Installed(PureHosting());
            var row = s.AddressType!.Check.Agreement.Single(r => r.Class == "hosting");
            row.Labelled.Should().BeGreaterThanOrEqualTo(AddressTypeWeights.GateMinLabels);
            row.Agreement.Should().Be(1);
            row.Open.Should().BeTrue();
            s.AddressType.Check.Agreement.Where(r => r.Class != "hosting").Should()
                .OnlyContain(r => !r.Open && r.Labelled == 0);

            var unnamed = OperatorFixture.Resolve(s, "20.200.0.1").AddressType!;
            unnamed.Type.Should().Be("hosting");
            unnamed.Basis.Should().Be("operator");
            unnamed.Hosting.Should().BeGreaterThan(0.9);
        }

        [Fact]
        public void AnOperatorWhoseBlocksDisagreeWithTheirNames_ShutsTheGate_AndTheLabelIsWithheldButTheScoresShow()
        {
            var s = OperatorFixture.Installed(Muddled());
            var row = s.AddressType!.Check.Agreement.Single(r => r.Class == "hosting");
            row.Labelled.Should().BeGreaterThanOrEqualTo(AddressTypeWeights.GateMinLabels);
            row.Agreement.Should().BeLessThan(0.95);
            row.Open.Should().BeFalse();
            s.AddressType.Gate.Hosting.Should().BeFalse();

            var unnamed = OperatorFixture.Resolve(s, "21.200.0.1").AddressType!;
            unnamed.Hosting.Should().BeGreaterThan(0.9, "the operator's name and its mix both say hosting");
            unnamed.Type.Should().BeNull("but its blocks' own names disagree with that too often for a label");
            unnamed.Basis.Should().BeNull();
            unnamed.Evidence.Select(e => e.Signal).Should().Contain(["operatorName", "operatorMix"]);
        }

        [Fact]
        public void AClassWithTooFewHeldOutLabels_IsGatedClosed_WhateverItsAgreement()
        {
            var s = OperatorFixture.Installed(PureHosting(1000));
            var row = s.AddressType!.Check.Agreement.Single(r => r.Class == "hosting");
            row.Labelled.Should().BeLessThan(AddressTypeWeights.GateMinLabels);
            row.Agreement.Should().Be(1);
            row.Open.Should().BeFalse();
        }

        [Fact]
        public void TheCheck_ScoresHeldOutBlocksWithoutTheirHostname_AndWithoutAnyHeldOutBlockInTheMix()
        {
            var model = AddressTypeModel.Build(PureHosting().Build(), at);
            var held = model.Check.Agreement.Single(r => r.Class == "hosting");
            held.HostnameBlocks.Should().Be(model.Check.HeldOutWithHostname);
            held.Agreed.Should().Be(held.Labelled);
            held.Coverage.Should().Be(1);
        }

        [Fact]
        public void BlocksInsideCloudRanges_AreCheckedForHostnamesThatSayHosting()
        {
            var b = new SnapshotBuilder();
            OperatorFixture.Add(b, 20, 64500, "A", 15, i => i < 10 ? "Hosting" : "Residential");
            b.Lists.Add(("20.0.0.0/8", [new ListEntry("20.0.0.0/8", "aws", "AWS", "cloud", "eu-west-1", "EC2")]));
            var model = AddressTypeModel.Build(b.Build(), at);
            model.Check.CloudRanges.Should().Be(new CloudHostnameCheck(15, 10, 0.6667));
        }

        [Fact]
        public void Coverage_CountsLabelledBlocksByBasis_AndWhatTheGateWithheld()
        {
            var open = AddressTypeModel.Build(PureHosting().Build(), at).Check.Coverage;
            open.PtrBlocks.Should().Be(4096);
            open.Routed.Should().Be(4096);
            open.Hostname.Should().Be(4096, "every block names itself hosting");
            open.Labelled.Should().Be(4096);
            open.Hosting.Should().Be(4096);
            open.Withheld.Should().Be(0);

            var muddled = AddressTypeModel.Build(Muddled().Build(), at).Check.Coverage;
            muddled.Labelled.Should().Be(muddled.Hostname + muddled.Listed + muddled.Operator);
            muddled.Operator.Should().Be(0, "the gate is shut for hosting");
        }

        [Fact]
        public void BuildingTwice_GivesTheSameModel_NoMatterTheOrderThePrefixesWereAdded()
        {
            var a = Muddled();
            var b = Muddled();
            b.Ptrs.Reverse();
            var one = AddressTypeModel.Build(a.Build(), at);
            var two = AddressTypeModel.Build(b.Build(), at);
            two.Check.Should().BeEquivalentTo(one.Check);
            two.Mix.Of(64501).Should().Be(one.Mix.Of(64501));
            AddressTypeModel.Build(a.Build(), at).Check.Should().BeEquivalentTo(one.Check);
        }

        [Fact]
        public void TheModelHoldsNoReferenceToTheSnapshot_SoReplacingTheSnapshotFreesTheOldIndex()
        {
            var (model, weak) = BuildAndDrop();
            for (var i = 0; i < 3; i++)
            {
                // codeql[cs/call-to-gc]
                GC.Collect();
                GC.WaitForPendingFinalizers();
            }

            weak.IsAlive.Should().BeFalse("the model keeps only counts");
            model.Mix.Operators.Should().Be(1);
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static (AddressTypeModel, WeakReference) BuildAndDrop()
        {
            var snapshot = PureHosting(300).Build();
            var model = AddressTypeModel.Build(snapshot, at);
            return (model, new WeakReference(snapshot));
        }

        [Fact]
        public void ASnapshotThatNoStoreHasInstalled_ScoresWithoutAMix_AndNeverClaimsAnOperatorLabel()
        {
            var s = PureHosting().Build();
            s.AddressType.Should().BeNull();
            var r = OperatorFixture.Resolve(s, "20.200.0.1").AddressType!;
            r.Should().NotBeNull();
            r.Type.Should().BeNull();
            r.Evidence.Should().BeEmpty();
        }

        [Theory]
        [InlineData("10.0.0.1")]
        [InlineData("100.64.1.1")]
        [InlineData("203.0.113.9")]
        public void BogonSpecialAndUnroutedAddresses_HaveNoBlock(string ip)
        {
            var s = OperatorFixture.Installed(PureHosting());
            OperatorFixture.Resolve(s, ip).AddressType.Should().BeNull();
        }

        [Fact]
        public void TheRecord_NeverImpliesAProxyVerdict()
        {
            var s = OperatorFixture.Installed(PureHosting());
            var r = OperatorFixture.Resolve(s, "20.0.0.9");
            r.Privacy.Proxy.Should().BeNull();
            JsonSerializer.Serialize(r.AddressType, ApiJsonContext.Default.IpResponse.Options).ToLowerInvariant()
                .Should().NotContain("proxy");
        }
    }
}