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
using System.IO;
using System.Text;
using System.Threading.Tasks;
using FluentAssertions;
using FluentAssertions.Execution;
using Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Models.Models;
using Jube.Test.Audit.Pipeline.Support;
using Jube.Test.Infrastructure;
using Xunit;
using PipelineInvoke = Jube.Engine.EntityAnalysisModelInvoke.EntityAnalysisModelInvoke;

namespace Jube.Test.Audit.Pipeline.Invoke
{
    [Trait("Category", "Unit")]
    public sealed class PipelineGatewayGateAuditTests
    {
        [RespFact]
        public async Task
            ATransactionThatMatchesNoGatewayRuleRunsNoLaterStageButStillWritesAZeroElevationResponseAsync()
        {
            var abstractionRan = false;
            var activationRan = false;
            var model = AuditPipelineModel.Create((_, _, _, _, _) => false, TestLog.NoOp, out _);
            model.Snapshot.ModelAbstractionRules.Add(new EntityAnalysisModelAbstractionRule
            {
                Id = 1,
                Name = "Recorded",
                AbstractionRuleCompileDelegate = (_, _, _, _, _, _) =>
                {
                    abstractionRan = true;

                    return true;
                }
            });
            model.Snapshot.ModelActivationRules.Add(new EntityAnalysisModelActivationRule
            {
                Id = 1,
                Guid = Guid.NewGuid(),
                Name = "Recorded",
                Visible = true,
                ActivationSample = 1,
                EnableResponseElevation = true,
                ResponseElevation = 9,
                ActivationRuleCompileDelegate = (_, _, _, _, _, _, _, _, _, _, _, _, _, _, _) =>
                {
                    activationRan = true;

                    return true;
                }
            });
            AuditPipelineModel.Publish(model);

            using var body = new MemoryStream(Encoding.UTF8.GetBytes(AuditPipelineModel.Body));
            var context = await PipelineInvoke.InvokeAsync(model, body);

            var payload = context.EntityAnalysisModelInstanceEntryPayload;
            using var scope = new AssertionScope();
            payload.MatchedGatewayRule.Should().BeFalse();
            abstractionRan.Should().BeFalse();
            activationRan.Should().BeFalse();
            context.PendingReadTasks.Should().BeEmpty();
            payload.Activation.Should().BeEmpty();
            payload.Abstraction.Should().BeEmpty();
            payload.ResponseElevation.Value.Should().Be(0);
            payload.ResponseBody.Should().NotBeNullOrEmpty();
        }

        [RespFact]
        public async Task ATransactionThatMatchesAGatewayRuleRunsTheLaterStagesAsync()
        {
            var activationRan = false;
            var model = AuditPipelineModel.Create((_, _, _, _, _) => true, TestLog.NoOp, out _);
            model.Snapshot.ModelActivationRules.Add(new EntityAnalysisModelActivationRule
            {
                Id = 1,
                Guid = Guid.NewGuid(),
                Name = "Recorded",
                Visible = true,
                ActivationSample = 1,
                ActivationRuleCompileDelegate = (_, _, _, _, _, _, _, _, _, _, _, _, _, _, _) =>
                {
                    activationRan = true;

                    return true;
                }
            });
            AuditPipelineModel.Publish(model);

            using var body = new MemoryStream(Encoding.UTF8.GetBytes(AuditPipelineModel.Body));
            var context = await PipelineInvoke.InvokeAsync(model, body);

            using var scope = new AssertionScope();
            context.EntityAnalysisModelInstanceEntryPayload.MatchedGatewayRule.Should().BeTrue();
            activationRan.Should().BeTrue();
            context.EntityAnalysisModelInstanceEntryPayload.Activation.Should().ContainKey("Recorded");
        }
    }
}