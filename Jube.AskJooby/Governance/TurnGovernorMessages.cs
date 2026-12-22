/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

using Jube.AskJooby.Governance.Models;

namespace Jube.AskJooby.Governance
{
    public static class TurnGovernorMessages
    {
        public const string RetrievalSteer =
            "You already hold retrieved documentation for this turn. If it answers the question, answer "
            + "directly from it now. Only call SpawnAgent again if the question genuinely needs live "
            + "platform data or an action that the documentation cannot give you, and say in your own "
            + "words why.";

        public static string Describe(TurnStopReason reason)
        {
            return reason switch
            {
                TurnStopReason.IterationCap => "the model-call limit for this turn",
                TurnStopReason.WallClock => "the time limit for this turn",
                TurnStopReason.Idle => "a long silence from the run",
                TurnStopReason.Budget => "the token budget for this turn",
                TurnStopReason.SpawnCap => "the limit on specialists sent out in this turn",
                TurnStopReason.ToolCap => "the tool-call limit for this turn",
                TurnStopReason.Depth => "the delegation depth limit",
                TurnStopReason.LoopDetected => "the same step being repeated",
                TurnStopReason.HandBackCap => "work being handed back too many times",
                TurnStopReason.Error => "an error part-way through",
                TurnStopReason.UserStopped => "a request to stop",
                TurnStopReason.Drift => "a point where the turn had moved away from the request and not come back",
                TurnStopReason.Cancelled => "the turn being cancelled",
                TurnStopReason.Abandoned => "the server running it going away",
                TurnStopReason.EvidenceGathered => "enough evidence to answer",
                _ => "a limit on this turn"
            };
        }

        public static string Steer(TurnStopReason reason)
        {
            if (reason == TurnStopReason.EvidenceGathered)
            {
                return "You have made several calls since you had enough to answer. Unless one specific thing "
                       + "the user asked for is still missing, stop gathering: answer now, or make the change "
                       + "that was asked for, using what you already hold.";
            }

            return reason == TurnStopReason.LoopDetected
                ? "You have repeated the same step several times without it changing anything. Stop "
                  + "repeating it. Use what you already have to answer, or say plainly what is missing "
                  + "and why you cannot get it."
                : "This turn is getting long -- you are close to " + Describe(reason) + ". You very likely "
                  + "have enough already. Answer now with what you have, and say plainly what you could "
                  + "not confirm rather than searching further.";
        }

        public static string WrapUp(TurnStopReason reason)
        {
            return reason switch
            {
                TurnStopReason.UserStopped =>
                    "The user asked you to stop, so no more tools are available. Using only what you have "
                    + "already retrieved and been told in this conversation, say what is established, what "
                    + "you could not verify, and the one thing you would have done next. Keep it short, do "
                    + "not ask the user to wait and do not attempt to call a tool.",
                TurnStopReason.Drift =>
                    "This turn moved away from what was asked and did not come back, so no more tools are "
                    + "available. Using only what you have already retrieved and been told in this "
                    + "conversation, answer the original request as well as you can. Be explicit about what "
                    + "is established, what you could not verify, and the one thing you would have done "
                    + "next. Do not ask the user to wait and do not attempt to call a tool.",
                _ => "This turn has reached " + Describe(reason) + ", so no more tools are available. Using "
                     + "only what you have already retrieved and been told in this conversation, give the "
                     + "best answer you can right now. Be explicit about what is established, what you "
                     + "could not verify, and the one thing you would have done next. Do not ask the user "
                     + "to wait and do not attempt to call a tool."
            };
        }

        public static string RefuseTool(TurnStopReason reason)
        {
            return "This turn has reached " + Describe(reason) + ". Do not call another tool and do not "
                   + "try this one again. Answer now from what you already have, and say plainly what is "
                   + "still outstanding.";
        }

        public static string RefuseSpawn(TurnStopReason reason)
        {
            return "This turn has reached " + Describe(reason) + ", so no further Joobriks can be sent out. "
                   + "Answer from what the ones already back have told you, and say plainly what is still "
                   + "outstanding. Nothing sent out earlier is still working in the background.";
        }

        public static string Banner(TurnStopReason reason)
        {
            return reason switch
            {
                TurnStopReason.UserStopped =>
                    "Stopped on request. Answered from the evidence gathered so far. "
                    + "Ask Jooby to carry on if you want it taken further.",
                TurnStopReason.Drift =>
                    "Answered from the evidence gathered so far because the turn moved away from the request "
                    + "and did not come back. Ask Jooby to carry on if you want it taken further.",
                _ => "Answered from the evidence gathered so far because of " + Describe(reason) + ". "
                     + "Ask Jooby to carry on if you want it taken further."
            };
        }
    }
}