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

using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Jube.AskJooby.Prompts.Models;

namespace Jube.AskJooby.Prompts
{
    public sealed class PromptAdditionSet
    {
        public static readonly PromptAdditionSet Empty = new([]);

        public PromptAdditionSet(IReadOnlyList<AgentPromptAddition> items)
        {
            Items = items;
            Hash = items.Count == 0 ? null : ComputeHash(items);
        }

        public IReadOnlyList<AgentPromptAddition> Items { get; }

        public string? Hash { get; }

        public IReadOnlyList<string> For(string scope)
        {
            return
            [
                .. Items.Where(item => string.Equals(item.Scope, scope, StringComparison.Ordinal))
                    .Select(item => item.Body)
            ];
        }

        public string? HashFor(string scope)
        {
            var matching = Items.Where(item => string.Equals(item.Scope, scope, StringComparison.Ordinal)).ToList();

            return matching.Count == 0 ? null : ComputeHash(matching);
        }

        public string FoldInto(string stamp)
        {
            if (Hash is null)
            {
                return stamp;
            }

            var digest = SHA256.HashData(Encoding.UTF8.GetBytes(stamp + "|" + Hash));

            return Convert.ToHexString(digest, 0, 8).ToLowerInvariant();
        }

        private static string ComputeHash(IReadOnlyList<AgentPromptAddition> items)
        {
            var builder = new StringBuilder();

            foreach (var item in items)
            {
                builder.Append(item.Scope.Length.ToString(CultureInfo.InvariantCulture)).Append(':')
                    .Append(item.Scope).Append('\n')
                    .Append(item.Body.Length.ToString(CultureInfo.InvariantCulture)).Append(':')
                    .Append(item.Body).Append('\n');
            }

            var digest = SHA256.HashData(Encoding.UTF8.GetBytes(builder.ToString()));

            return Convert.ToHexString(digest, 0, 8).ToLowerInvariant();
        }
    }
}