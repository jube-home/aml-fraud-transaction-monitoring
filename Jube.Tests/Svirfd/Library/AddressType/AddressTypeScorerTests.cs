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
using FluentAssertions;
using Svirfd.AddressType;
using Xunit;

namespace Jube.Test.Svirfd.Library.AddressType
{
    [Trait("Category", "Unit")]
    public sealed class AddressTypeScorerTests
    {
        private static AddressTypeBlock Score(AddressTypeFacts f, AddressTypeGate? gate = null)
        {
            return AddressTypeScorer.Score(in f, gate ?? AddressTypeGate.Open);
        }

        [Fact]
        public void NoEvidenceAtAll_IsUnknown_NotNo()
        {
            var b = Score(default);
            b.Type.Should().BeNull();
            b.Basis.Should().BeNull();
            (b.Residential, b.Mobile, b.Hosting, b.Business).Should().Be((null, null, null, null));
            b.Evidence.Should().BeEmpty();
            b.Model.Should().Be("at-1");
        }

        [Fact]
        public void Tor_HasNoWeight_BecauseExitsRunAtHomesToo()
        {
            typeof(AddressTypeFacts).GetProperties().Select(p => p.Name).Should().NotContain(n => n.Contains("Tor"));
        }

        [Fact]
        public void ACloudRange_IsHostingWithAListedBasis()
        {
            var b = Score(new AddressTypeFacts(CloudListed: true, CloudProvider: "AWS"));
            b.Type.Should().Be("hosting");
            b.Basis.Should().Be("listed");
            b.Hosting.Should().Be(0.98);
            b.Residential.Should().Be(0);
            b.Mobile.Should().Be(0);
            b.Business.Should().Be(0.02);
            b.Evidence.Should().ContainSingle().Which.Should()
                .Be(new AddressTypeEvidence("cloudList", "listed in AWS's published ranges", "hosting"));
        }

        [Fact]
        public void AVpnOperatorOrRelay_IsHosting_ButLessThanACloudRange()
        {
            var b = Score(new AddressTypeFacts(OperatorListed: true, ListProvider: "Mullvad"));
            b.Hosting.Should().Be(0.88);
            b.Type.Should().BeNull("an operator list alone does not reach 0.90");
            b.Residential.Should().Be(0.01);
            b.Mobile.Should().Be(0.01);
            b.Business.Should().Be(0.12);
        }

        [Fact]
        public void TheCommunityVpnAggregate_OnlyNudgesHosting()
        {
            var b = Score(new AddressTypeFacts(CommunityListed: true));
            b.Hosting.Should().Be(0.27);
            b.Residential.Should().Be(0.12);
            b.Type.Should().BeNull();
        }

        [Theory]
        [InlineData(AddressClass.Hosting, "hosting")]
        [InlineData(AddressClass.Residential, "residential")]
        [InlineData(AddressClass.Mobile, "mobile")]
        [InlineData(AddressClass.Business, "business")]
        public void ABlocksOwnHostnameClass_IsLabelledWithAHostnameBasis(AddressClass own, string name)
        {
            var b = Score(new AddressTypeFacts(own));
            b.Type.Should().Be(name);
            b.Basis.Should().Be("hostname");
            var scores = new[] { b.Residential, b.Mobile, b.Hosting, b.Business };
            scores[(int)own].Should().Be(0.92);
            scores.Count(s => s is not null && Math.Abs(s.Value - 0.03) < 0.0001).Should().Be(3);
            b.Evidence.Should().ContainSingle().Which.Supports.Should().Be(name);
        }

        [Fact]
        public void SampleAgreement_ScalesTheHostnameWeight_AndZeroMeansFullWeight()
        {
            var full = Score(new AddressTypeFacts(AddressClass.Hosting));
            var old = Score(new AddressTypeFacts(AddressClass.Hosting));
            old.Should().BeEquivalentTo(full, "an older feed's 0 of 0 reads as unknown, which is full weight");

            var two = Score(new AddressTypeFacts(AddressClass.Hosting, 2, 3));
            two.Hosting.Should().Be(0.73);
            two.Type.Should().BeNull("two samples of three are not enough for a label on a name alone");
            two.Evidence.Single().Detail.Should().Contain("2 of 3 samples");

            Score(new AddressTypeFacts(AddressClass.Hosting, 3, 3)).Hosting.Should().Be(0.92);
        }

        [Fact]
        public void TheOperatorsName_CountsOnlyWhereTheHostnameSaysNothing()
        {
            var host = Score(new AddressTypeFacts(NameHosting: true));
            host.Hosting.Should().Be(0.73);
            host.Type.Should().BeNull();
            Score(new AddressTypeFacts(NameMobile: true)).Mobile.Should().Be(0.62);

            var withHostname = Score(new AddressTypeFacts(AddressClass.Residential, NameHosting: true));
            withHostname.Hosting.Should().Be(0.03, "the block's own name wins over the operator's");
            withHostname.Evidence.Should().ContainSingle(e => e.Signal == "hostname");
        }

        [Fact]
        public void CarrierGradeNat_NudgesResidentialAndMobileOnly()
        {
            var b = Score(new AddressTypeFacts(Shared: true));
            b.Residential.Should().Be(0.27);
            b.Mobile.Should().Be(0.27);
            b.Hosting.Should().Be(0.12);
            b.Evidence.Single().Supports.Should().Be("residential,mobile");
        }

        [Fact]
        public void TheOperatorMix_NeedsAtLeastTenOtherBlocks()
        {
            Score(new AddressTypeFacts(Mix: new OperatorCounts(0, 0, 9, 0))).Evidence.Should().BeEmpty();
            var b = Score(new AddressTypeFacts(Mix: new OperatorCounts(0, 0, 10, 0)));
            b.Evidence.Should().ContainSingle(e => e.Signal == "operatorMix");
            b.Evidence.Single().Detail.Should().Be("10 of 10 other classified blocks of the operator read hosting");
        }

        [Fact]
        public void AStrongMajorityInTheMix_ReachesALabelAlone_WithAnOperatorBasis()
        {
            var b = Score(new AddressTypeFacts(Mix: new OperatorCounts(2, 0, 98, 0)));
            b.Type.Should().Be("hosting");
            b.Basis.Should().Be("operator");
            b.Hosting.Should().Be(0.92);
            b.Residential.Should().Be(0.03);
        }

        [Fact]
        public void AnEvenMix_ClaimsNothing()
        {
            var b = Score(new AddressTypeFacts(Mix: new OperatorCounts(25, 25, 25, 25)));
            b.Type.Should().BeNull();
            b.Residential.Should().Be(0.17);
        }

        [Fact]
        public void AWeakHint_DoesNotLetALabelTheOperatorMade_PastTheGate()
        {
            var mix = new OperatorCounts(200, 0, 0, 0);
            foreach (var facts in new[]
                     {
                         new AddressTypeFacts(Mix: mix, Shared: true),
                         new AddressTypeFacts(NameHosting: true, CommunityListed: true,
                             Mix: new OperatorCounts(0, 0, 200, 0))
                     })
            {
                var open = AddressTypeScorer.Score(in facts, AddressTypeGate.Open);
                open.Type.Should().NotBeNull();
                open.Basis.Should().Be("operator");
                AddressTypeScorer.Score(in facts, AddressTypeGate.Closed).Type.Should().BeNull();
            }
        }

        [Fact]
        public void TheMix_CountsForHalfBesideAHostnameOrAList()
        {
            var alone = Score(new AddressTypeFacts(Mix: new OperatorCounts(0, 0, 100, 0)));
            var beside = Score(new AddressTypeFacts(Mix: new OperatorCounts(0, 0, 100, 0), CommunityListed: true));
            alone.Hosting.Should().Be(0.92);
            beside.Hosting.Should().Be(0.78);
            var hostnameBeside =
                Score(new AddressTypeFacts(AddressClass.Residential, Mix: new OperatorCounts(0, 0, 100, 0)));
            hostnameBeside.Hosting.Should().Be(0.22);
        }

        [Fact]
        public void ACloudRange_BeatsAResidentialHostname_AsAConflictOfListedAgainstNamed()
        {
            var b = Score(new AddressTypeFacts(AddressClass.Residential, CloudListed: true));
            b.Hosting.Should().Be(0.92);
            b.Residential.Should().Be(0.18);
            b.Type.Should().Be("hosting");
            b.Basis.Should().Be("listed");
        }

        [Fact]
        public void AHostnameAndAnOperatorMixThatDisagree_GiveNoLabel()
        {
            var b = Score(new AddressTypeFacts(AddressClass.Residential, Mix: new OperatorCounts(0, 0, 0, 100)));
            b.Residential.Should().Be(0.85);
            b.Business.Should().Be(0.22);
            b.Type.Should().BeNull("the operator's habit pulls the block's own name below the bar");
        }

        [Fact]
        public void TwoClassesThatTie_GiveNoLabel()
        {
            Score(new AddressTypeFacts(Mix: new OperatorCounts(50, 50, 0, 0))).Type.Should().BeNull();
        }

        [Fact]
        public void TheGate_WithholdsAnOperatorBasisLabel_ButKeepsTheScores()
        {
            var facts = new AddressTypeFacts(Mix: new OperatorCounts(0, 0, 100, 0));
            var open = Score(facts);
            var closed = Score(facts, AddressTypeGate.Closed);
            open.Type.Should().Be("hosting");
            closed.Type.Should().BeNull();
            closed.Basis.Should().BeNull();
            closed.Hosting.Should().Be(open.Hosting);
            closed.Evidence.Should().BeEquivalentTo(open.Evidence);
        }

        [Fact]
        public void TheGate_NeverWithholdsAListedOrHostnameLabel()
        {
            Score(new AddressTypeFacts(CloudListed: true), AddressTypeGate.Closed).Type.Should().Be("hosting");
            Score(new AddressTypeFacts(AddressClass.Mobile), AddressTypeGate.Closed).Type.Should().Be("mobile");
        }

        [Fact]
        public void TheBasis_IsTheStrongestKindOfEvidenceForTheLabel()
        {
            var b = Score(new AddressTypeFacts(AddressClass.Hosting, CloudListed: true,
                Mix: new OperatorCounts(0, 0, 100, 0)));
            b.Basis.Should().Be("listed");
            Score(new AddressTypeFacts(AddressClass.Hosting, Mix: new OperatorCounts(0, 0, 100, 0))).Basis.Should()
                .Be("hostname");
        }

        [Fact]
        public void TheEvidence_IsAtMostFive_StrongestFirst()
        {
            var b = Score(new AddressTypeFacts(AddressClass.Mobile, CloudListed: true, OperatorListed: true,
                Shared: true,
                Mix: new OperatorCounts(0, 100, 0, 0)));
            b.Evidence.Length.Should().BeLessThanOrEqualTo(5);
            b.Evidence[0].Signal.Should().Be("cloudList");
            b.Evidence.Select(e => e.Signal).Should().OnlyHaveUniqueItems();
        }

        [Fact]
        public void TheScores_AreTwoDecimalsBetweenZeroAndOne()
        {
            var b = Score(new AddressTypeFacts(AddressClass.Hosting, 2, 3, CloudListed: true, Shared: true,
                Mix: new OperatorCounts(3, 4, 5, 6)));
            foreach (var s in new[] { b.Residential, b.Mobile, b.Hosting, b.Business })
            {
                s!.Value.Should().BeInRange(0, 1);
                Math.Round(s.Value, 2).Should().Be(s.Value);
            }
        }

        [Fact]
        public void ScoringTheSameFactsTwice_GivesTheSameBlock()
        {
            var facts = new AddressTypeFacts(AddressClass.Business, 2, 2, OperatorListed: true, NameHosting: true,
                Shared: true, Mix: new OperatorCounts(9, 1, 20, 4));
            Score(facts).Should().BeEquivalentTo(Score(facts));
        }

        [Fact]
        public void TheNetworkTypes_MapToTheFourClasses_AndTheRestCountForNothing()
        {
            AddressClasses.FromNetworkType("Hosting").Should().Be(AddressClass.Hosting);
            AddressClasses.FromNetworkType("Cdn").Should().Be(AddressClass.Hosting);
            AddressClasses.FromNetworkType("Residential").Should().Be(AddressClass.Residential);
            AddressClasses.FromNetworkType("Mobile").Should().Be(AddressClass.Mobile);
            foreach (var t in new[] { "Education", "Research", "Enterprise", "Government", "Military", "Broadcast" })
            {
                AddressClasses.FromNetworkType(t).Should().Be(AddressClass.Business, t);
            }

            foreach (var t in new[] { "Satellite", "Backbone", "Exchange", "Tor", "Unknown", null })
            {
                AddressClasses.FromNetworkType(t).Should().BeNull(t ?? "null");
            }
        }
    }
}