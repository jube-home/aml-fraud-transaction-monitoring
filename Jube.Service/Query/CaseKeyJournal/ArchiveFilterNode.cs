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

using System.Globalization;
using Jube.Service.Query.CaseKeyJournal.Models;
using Newtonsoft.Json.Linq;

namespace Jube.Service.Query.CaseKeyJournal
{
    internal sealed record ArchiveFilterNode(
        string? Condition,
        List<ArchiveFilterNode> Children,
        string? Id,
        string? Operator,
        ArchiveFilterLeaf? Leaf)
    {
        public JToken ToToken()
        {
            if (Leaf is null)
            {
                return new JObject
                {
                    ["condition"] = Condition,
                    ["rules"] = new JArray(Children.Select(child => child.ToToken()))
                };
            }

            var raw = Leaf.Value switch
            {
                DateTime moment => moment.ToString("yyyy-MM-ddTHH:mm:ss.fffffff", CultureInfo.InvariantCulture),
                bool flag => flag ? "True" : "False",
                IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture),
                var other => other.ToString()
            };

            return new JObject { ["id"] = Id, ["operator"] = Operator, ["value"] = raw };
        }

        public string Sql(List<object> tokens)
        {
            if (Leaf is null)
            {
                var parts = Children.Select(child => child.Sql(tokens)).ToList();

                return parts.Count == 0
                    ? "1 = 1"
                    : "(" + string.Join(Condition == "OR" ? " or " : " and ", parts) + ")";
            }

            tokens.Add(Leaf.Value);

            var position = $"(@{tokens.Count})";
            var path = Leaf.Field.Sql;

            return Leaf.Operator switch
            {
                "equal" => $"{path} = {position}",
                "not_equal" => $"{path} <> {position}",
                "less" => $"{path} < {position}",
                "less_or_equal" => $"{path} <= {position}",
                "greater" => $"{path} > {position}",
                "greater_or_equal" => $"{path} >= {position}",
                "like" => $"{path} like {position}",
                "not_like" => $"{path} not like {position}",
                _ => throw new InvalidOperationException("The operator is not supported.")
            };
        }
    }
}