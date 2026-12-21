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
    public static partial class AdministrationRoutingRules
    {
        public static readonly IReadOnlyList<RoutingDirectRule> All =
        [
            new("role-registry-author", RoleRegistryAuthor()),
            new("user-registry-author", UserRegistryAuthor()),
            new("access-admin", AccessAdmin())
        ];

        [GeneratedRegex(
            @"\b(create|add|define)\s+(a\s+|an\s+|the\s+)?(new\s+)?role\b",
            RegexOptions.IgnoreCase)]
        private static partial Regex RoleRegistryAuthor();

        [GeneratedRegex(
            @"\b(create|add|invite)\s+(a\s+|an\s+|the\s+)?(new\s+)?user\b",
            RegexOptions.IgnoreCase)]
        private static partial Regex UserRegistryAuthor();

        [GeneratedRegex(
            @"\b(which|what)\s+roles?\b|\bwho holds\b|\bapi keys?\b|\bwhich tenant\b|\block (this|the) account\b|\bwho can see\b|\bpermissions? (does|for|on)\b",
            RegexOptions.IgnoreCase)]
        private static partial Regex AccessAdmin();
    }
}