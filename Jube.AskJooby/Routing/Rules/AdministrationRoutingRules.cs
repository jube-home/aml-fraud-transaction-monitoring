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
    public static class AdministrationRoutingRules
    {
        private const RegexOptions Options = RegexOptions.IgnoreCase | RegexOptions.Compiled;

        public static readonly IReadOnlyList<RoutingDirectRule> All =
        [
            new("role-registry-author", new Regex(
                @"\b(create|add|define)\s+(a\s+|an\s+|the\s+)?(new\s+)?role\b",
                Options)),
            new("user-registry-author", new Regex(
                @"\b(create|add|invite)\s+(a\s+|an\s+|the\s+)?(new\s+)?user\b",
                Options)),
            new("access-admin", new Regex(
                @"\b(which|what)\s+roles?\b|\bwho holds\b|\bapi keys?\b|\bwhich tenant\b|\block (this|the) account\b|\bwho can see\b|\bpermissions? (does|for|on)\b",
                Options))
        ];
    }
}
