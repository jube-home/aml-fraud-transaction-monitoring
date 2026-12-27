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
using System.Threading.Tasks;
using FluentAssertions;
using Jube.AskJooby.Agents;
using Jube.AskJooby.Agents.Models;
using Jube.AskJooby.Guidance;
using Jube.AskJooby.Observability;
using Jube.Service.AskJoobyConversation;
using Jube.Service.AskJoobyConversation.Models;
using Jube.Test.AskJooby.Attachments.Models;
using Microsoft.Extensions.AI;
using Xunit;
using static Jube.Test.AskJooby.Attachments.AskJoobyAttachmentFixtures;

namespace Jube.Test.AskJooby.Attachments
{
    [Trait("Category", "Unit")]
    public sealed class AttachmentContentSurvivesChatPipelineTests
    {
        [Fact]
        public async Task TheImageReachesTheModelOnTheFirstCallAndAfterASteerAsync()
        {
            var guidance = new AgentGuidanceExchange();
            var budget = new TokenBudget(1_000_000);
            var model = new ImageCapturingChatClient(() => guidance.Send("1", "look at the corner"));

            var context = new RunContext(null, "1", null, _ => true, TokenBudget: budget,
                TurnActivity: new TurnActivityLedger(budget), GuidanceExchange: guidance);

            var (agent, _) = await AgentFactory.CreateAsync("general", new UserQueryGuardChatClient(model), null!,
                null!, null!, "what is this", 0, context);

            var picture = Png(2, 2);
            var message = AskJoobyAttachmentContextBuilder.ToUserMessage("what is this",
                [new AskJoobyAttachmentImage("Image a.png", "image/png", picture)]);

            await foreach (var _ in agent.RunStreamingAsync([message]))
            {
                continue;
            }

            model.Calls.Should().HaveCountGreaterThanOrEqualTo(2);
            model.Calls[1].Should().Contain(m => m.Text.Contains(GuidanceInjectingChatClient.Preamble));

            foreach (var call in model.Calls)
            {
                call.SelectMany(m => m.Contents).OfType<DataContent>().Should().ContainSingle()
                    .Which.Data.ToArray().Should().Equal(picture);
            }
        }
    }
}