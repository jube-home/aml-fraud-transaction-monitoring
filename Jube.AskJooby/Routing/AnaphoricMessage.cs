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

using System.Text.RegularExpressions;

namespace Jube.AskJooby.Routing
{
    public static partial class AnaphoricMessage
    {
        public const int MaxReferentWords = 12;

        private static readonly HashSet<string> referents = new(StringComparer.OrdinalIgnoreCase)
        {
            "it", "them", "those", "these", "same", "above", "previous", "earlier", "again", "former", "latter"
        };

        public static bool IsAnaphoric(string? message)
        {
            if (string.IsNullOrWhiteSpace(message))
            {
                return false;
            }

            if (LeadingContinuation().IsMatch(message) || ReferringPhrase().IsMatch(message))
            {
                return true;
            }

            var words = WordPattern().Matches(message);

            return words.Count <= MaxReferentWords && words.Any(word => referents.Contains(word.Value));
        }

        [GeneratedRegex(
            @"^\W*(yes|yeah|yep|yup|ok|okay|sure|alright|go ahead|go on|please do|do it|do that|do this|proceed|continue|carry on|keep going|and|also|then|so|but|what about|how about|why|how come)\b",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
        private static partial Regex LeadingContinuation();

        [GeneratedRegex(
            @"(^\W*(that|this)\b)|(\b(do|try|apply|use|run|repeat|fix|explain|show|change|undo|redo) (that|this)\b)|(\b(that|this) one\b)",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
        private static partial Regex ReferringPhrase();

        [GeneratedRegex(@"[A-Za-z']+")]
        private static partial Regex WordPattern();
    }
}