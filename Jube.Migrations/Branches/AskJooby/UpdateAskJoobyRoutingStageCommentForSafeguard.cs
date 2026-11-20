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

using FluentMigrator;

namespace Jube.Migrations.Branches.AskJooby
{
    [Migration(2026112010100000)]
    public class UpdateAskJoobyRoutingStageCommentForSafeguard : Migration
    {
        public override void Up()
        {
            Execute.Sql("COMMENT ON COLUMN public.\"AskJoobyRouting\".\"Stage\" IS 'Which tier of the router decided. 1 Pattern, a regular expression matched and nothing was called. 2 Embedding, similarity against the routing exemplars settled it. 3 Model, both cheaper tiers declined and a model was asked. 4 Default, nothing decided and the generalist was used. 5 NoCandidates, the caller''s permissions left no routable domain at all. 6 Continuity, a graph directed workflow in this conversation still had steps outstanding, so the agent carrying it kept the turn. 7 Conversation, the message read as a follow up to the previous turn, because it was short, referred back to it or was close in meaning to what that agent handles, and nothing clearly pointed to another subject, so the agent that answered the previous turn kept it without a model being asked. 8 Pinned, the caller named the agent, as a process agent step does, so no routing was done. 9 Safeguard, the model chose an agent but another agent was far closer in meaning to the question, so the closer agent was used instead.'");
        }

        public override void Down()
        {
        }
    }
}
