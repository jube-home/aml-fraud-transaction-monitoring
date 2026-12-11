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
    public static class AssistantRoutingRules
    {
        private const RegexOptions Options = RegexOptions.IgnoreCase | RegexOptions.Compiled;

        public static readonly IReadOnlyList<RoutingDirectRule> All =
        [
            new("ask-jooby-observability", new Regex(
                @"\b(find|show|list|remind me of)\b.{0,40}\bconversations?\b|\bconversations? (have|we had|where)\b|\bwhat conversations\b",
                Options)),
            new("ask-jooby-model-benchmark", new Regex(
                @"\bmodel profiles?\b|\bbenchmark (runs?|results?)\b|\b(models?|candidates?)\b.{0,60}\brun ask jooby\b|\bmodel\b.{0,60}\b(8|16|24) ?gb\b|\bmodel compatibility\b",
                Options)),
            new("general", new Regex(
                @"\b(drift mode|sticky routing|ask jooby settings?|jooby settings?|turn limits?|effort thresholds?)\b",
                Options))
        ];
    }
}
