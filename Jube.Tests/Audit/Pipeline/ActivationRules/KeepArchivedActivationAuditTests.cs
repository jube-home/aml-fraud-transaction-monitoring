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

using System.Collections.Generic;
using FluentAssertions;
using FluentAssertions.Execution;
using Jube.Engine.EntityAnalysisModelInvoke.Context.Extensions.ActivationRules;
using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload;
using Jube.Engine.EntityAnalysisModelInvoke.Replay;
using Jube.Test.Audit.Pipeline.Support;
using Xunit;
using Context = Jube.Engine.EntityAnalysisModelInvoke.Context.Context;

namespace Jube.Test.Audit.Pipeline.ActivationRules
{
    [Trait("Category", "Unit")]
    public sealed class KeepArchivedActivationAuditTests
    {
        private static Context ReplayContext(ReplayArchivedTransaction archived)
        {
            var context = AuditContextBuilder.Create(0.1, 7);
            context.EntityAnalysisModelInstanceEntryPayload.ArchivedTransaction = archived;

            return context;
        }

        [Fact]
        public void AnArchivedShadowActivationOfARuleNotFlaggedForReprocessingIsKeptAsAShadowAndNotCounted()
        {
            var context = ReplayContext(new ReplayArchivedTransaction
            {
                ShadowActivation = new Dictionary<string, ReplayArchivedActivation>
                {
                    ["R"] = new(true, false)
                }
            });
            var rule = AuditContextBuilder.Rule("R", true);
            rule.EnableReprocessing = false;
            var highWaterMark = 0d;
            var count = 0;
            int? prevailingId = null;
            string prevailingName = null!;

            context.KeepArchivedActivation(rule, ref highWaterMark, ref count, ref prevailingId, ref prevailingName);

            using var scope = new AssertionScope();
            context.EntityAnalysisModelInstanceEntryPayload.ShadowActivation.Should().ContainKey("R");
            context.EntityAnalysisModelInstanceEntryPayload.Activation.Should().NotContainKey("R");
            context.EntityAnalysisModelInstanceEntryPayload.ArchiveKeys.Should().BeEmpty();
            count.Should().Be(0);
            prevailingId.Should().BeNull();
        }

        [Fact]
        public void ARuleNoLongerActiveKeepsItsArchivedActivationTheCountThePrevailingRuleAndTheArchivedElevationFloor()
        {
            var archived = new ReplayArchivedTransaction
            {
                Activation = new Dictionary<string, ReplayArchivedActivation>
                {
                    ["Gone"] = new(true, false),
                    ["Kept"] = new(true, false)
                },
                PrevailingActivationRuleId = 99,
                PrevailingActivationRuleName = "Gone",
                ResponseElevation = new ReplayArchivedElevation(8, "archived", "https://archived.test", "#fa", "#ba")
            };
            var context = ReplayContext(archived);
            var kept = AuditContextBuilder.Rule("Kept", true);
            context.Snapshot.ModelActivationRules.Add(kept);
            context.EntityAnalysisModelInstanceEntryPayload.Activation["Kept"] =
                new EntityModelActivationRulePayload { Visible = true };
            context.EntityAnalysisModelInstanceEntryPayload.ResponseElevation.Value = 3;
            var highWaterMark = 3d;
            var count = 1;
            int? prevailingId = kept.Id;
            var prevailingName = "Kept";

            context.KeepArchivedActivationsOfRulesNoLongerActive(ref highWaterMark, ref count, ref prevailingId,
                ref prevailingName);

            var elevation = context.EntityAnalysisModelInstanceEntryPayload.ResponseElevation;
            using var scope = new AssertionScope();
            context.EntityAnalysisModelInstanceEntryPayload.Activation.Keys.Should().BeEquivalentTo("Kept", "Gone");
            count.Should().Be(2);
            prevailingId.Should().Be(99);
            prevailingName.Should().Be("Gone");
            elevation.Value.Should().Be(8);
            elevation.Content.Should().Be("archived");
            elevation.Redirect.Should().Be("https://archived.test");
            elevation.ForeColor.Should().Be("#fa");
            elevation.BackColor.Should().Be("#ba");
        }

        [Theory]
        [InlineData(4)]
        [InlineData(0)]
        public void AnArchivedFloorNeverLowersAHigherMarkAndZeroNeverApplies(double archivedElevation)
        {
            var context = ReplayContext(new ReplayArchivedTransaction
            {
                ResponseElevation = new ReplayArchivedElevation(archivedElevation, "archived", "r", "f", "b")
            });
            var elevation = context.EntityAnalysisModelInstanceEntryPayload.ResponseElevation;
            elevation.Value = 9;
            elevation.Content = "rule";
            var highWaterMark = 9d;

            context.ApplyArchivedResponseElevation(ref highWaterMark);

            using var scope = new AssertionScope();
            highWaterMark.Should().Be(9);
            elevation.Value.Should().Be(9);
            elevation.Content.Should().Be("rule");
        }

        [Fact]
        public void AnArchivedFloorAtOrAboveTheMarkReplacesTheValueAndAllFourPresentationFields()
        {
            var context = ReplayContext(new ReplayArchivedTransaction
            {
                ResponseElevation = new ReplayArchivedElevation(9, "archived", "r", "f", "b")
            });
            var elevation = context.EntityAnalysisModelInstanceEntryPayload.ResponseElevation;
            elevation.Value = 9;
            elevation.Content = "rule";
            var highWaterMark = 9d;

            context.ApplyArchivedResponseElevation(ref highWaterMark);

            elevation.Content.Should().Be("archived");
        }
    }
}
