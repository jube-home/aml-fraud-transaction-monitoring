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

using Jube.Process.Abstractions.Models;

namespace Jube.Process.Abstractions
{
    public static class ProcessTypeRules
    {
        public const int Case = 1;
        public const int Approval = 2;
        public const int AskJooby = 3;
        public const int Transaction = 4;

        private static readonly string[] formMarkers = ["jube-case-form:", "jube.startForm"];

        private static readonly Dictionary<int, IReadOnlyList<string>> refusedTopicPrefixes =
            new()
            {
                [Case] = [ProcessTopicCatalogue.ApprovalPrefix],
                [Approval] = [ProcessTopicCatalogue.CasePrefix, ProcessTopicCatalogue.DecisionPrefix],
                [AskJooby] =
                [
                    ProcessTopicCatalogue.CasePrefix, ProcessTopicCatalogue.DecisionPrefix,
                    ProcessTopicCatalogue.ApprovalPrefix
                ],
                [Transaction] =
                [
                    ProcessTopicCatalogue.CasePrefix, ProcessTopicCatalogue.DecisionPrefix,
                    ProcessTopicCatalogue.ApprovalPrefix
                ]
            };

        public static bool IsDeclared(int type)
        {
            return refusedTopicPrefixes.ContainsKey(type);
        }

        public static IReadOnlyList<string> RefusedTopicPrefixes(int type)
        {
            return refusedTopicPrefixes.TryGetValue(type, out var prefixes) ? prefixes : [];
        }

        public static IReadOnlyList<string> RefusedTopics(int type, IEnumerable<string> topics)
        {
            var prefixes = RefusedTopicPrefixes(type);

            return
            [
                .. topics.Where(topic => prefixes.Any(prefix => topic.StartsWith(prefix, StringComparison.Ordinal)))
                    .Distinct(StringComparer.Ordinal)
                    .Order(StringComparer.Ordinal)
            ];
        }

        public static bool AllowsCaseForms(int type)
        {
            return type == Case;
        }

        public static bool UsesCaseForms(string content)
        {
            return formMarkers.Any(marker => content.Contains(marker, StringComparison.Ordinal));
        }

        public static int? Infer(IReadOnlyCollection<string> topics)
        {
            return topics.Any(t => t.StartsWith(ProcessTopicCatalogue.ApprovalPrefix, StringComparison.Ordinal))
                ? Approval
                : null;
        }

        public static IReadOnlyList<int> OfferedTo(ProcessOfferPlace place)
        {
            return place switch
            {
                ProcessOfferPlace.Case => [Case],
                ProcessOfferPlace.ModelApproval => [Approval],
                ProcessOfferPlace.ActivationRule => [Transaction],
                ProcessOfferPlace.Manual => [Case, Approval, AskJooby, Transaction],
                _ => []
            };
        }

        public static bool IsOffered(int? type, ProcessOfferPlace place)
        {
            return type is null ? place != ProcessOfferPlace.ModelApproval : OfferedTo(place).Contains(type.Value);
        }
    }
}
