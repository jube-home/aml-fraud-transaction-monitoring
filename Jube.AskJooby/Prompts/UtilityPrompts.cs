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


namespace Jube.AskJooby.Prompts
{
    public static class UtilityPrompts
    {
        public static string Title(string firstMessage)
        {
            return "Summarise the following message as a short chat title of four words or fewer, " +
                   "plain text, no quotes, no trailing punctuation:\n\n" + firstMessage;
        }

        public static string Suggestions(string replyTail)
        {
            return "Below is the end of a reply just given on a fraud/AML rules platform. Suggest " +
                   "2-3 short, concrete follow-up questions or actions the reader might want next. " +
                   "Each under 8 words, plain text, one per line, no numbering, no leading dashes " +
                   "or bullets, no quotes. If nothing sensible suggests itself (the reply was a " +
                   "decline, a closing remark, or a plain acknowledgement), reply with nothing at " +
                   "all.\n\n" + replyTail;
        }

        public static string Router(string options, string preceding, string previous, string task)
        {
            return "You are routing a task to the right specialist. Reply with ONLY the specialist's name " +
                   $"below, or the word \"general\" if none of them genuinely fit -- no other text.\n\n{options}" +
                   $"{preceding}{previous}\n\nTask: {task}";
        }
    }
}
