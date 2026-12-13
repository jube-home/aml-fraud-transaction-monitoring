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
using Jube.AskJooby.Routing.Models;

namespace Jube.AskJooby.Routing.Rules
{
    public static partial class ModelRoutingRules
    {
        public static readonly IReadOnlyList<RoutingDirectRule> All =
        [
            new("model-risk", ModelRisk()),
            new("model-admin", ModelAdmin()),
            new("model-support", ModelSupport())
        ];

        [GeneratedRegex(
            @"\bback ?tests?\b|\bexhaustive\b|\b(train|fit|build)\b.{0,40}\b(tree|classifier|regress\w*|forest|cluster\w*|neural|logistic)\b|\b(decision tree|logistic regression|random forest|k-means|anomaly detect\w*)\b|\bvariable importance\b|\bmodel performance\b|\bpromoted model\b|\bcarries the most risk\b|\briskiest model\b",
            RegexOptions.IgnoreCase)]
        private static partial Regex ModelRisk();

        [GeneratedRegex(
            @"\bmodel changes?\b.{0,60}\b(approval|approve|waiting|pending)\b|\b(write|add|create|edit|change|tune)\s+(a\s+|an\s+|the\s+)?(gateway |activation |abstraction |fraud )?rules?\b|\bttl counter\b|\babstraction (rules?|calculations?)\b|\bactivation rules?\b|\bgateway rules?\b|\brequest payload\b",
            RegexOptions.IgnoreCase)]
        private static partial Regex ModelAdmin();

        [GeneratedRegex(
            @"\bhigh risk countries\b|\bdictionar(y|ies)\b|\blist values?\b|\b(add|remove)\b.{0,40}\bto (the|a) list\b|\breprocess\w*\b|\bupload a csv\b",
            RegexOptions.IgnoreCase)]
        private static partial Regex ModelSupport();
    }
}