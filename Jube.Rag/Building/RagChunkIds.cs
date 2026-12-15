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

namespace Jube.Rag.Building
{
    public static class RagChunkIds
    {
        public static readonly IReadOnlyDictionary<string, byte> Categories =
            new Dictionary<string, byte>(StringComparer.Ordinal)
            {
                ["Unknown"] = 0,
                ["Document"] = 1,
                ["Code"] = 2,
                ["Schema"] = 3,
                ["Infrastructure"] = 4
            };

        public static readonly IReadOnlyDictionary<string, byte> Kinds =
            new Dictionary<string, byte>(StringComparer.Ordinal)
            {
                ["Unknown"] = 0,
                ["TableRow"] = 1,
                ["ConfigBlock"] = 2,
                ["Page"] = 3,
                ["FrontMatter"] = 4,
                ["SectionGroup"] = 5,
                ["Section"] = 6,
                ["SectionPart"] = 7,
                ["File"] = 8,
                ["Type"] = 9,
                ["Method"] = 10,
                ["Constructor"] = 11,
                ["Destructor"] = 12,
                ["Operator"] = 13,
                ["ConversionOperator"] = 14,
                ["Property"] = 15,
                ["PropertyAccessor"] = 16,
                ["Indexer"] = 17,
                ["IndexerAccessor"] = 18,
                ["Event"] = 19,
                ["EventAccessor"] = 20,
                ["MemberBlock"] = 21,
                ["Table"] = 22,
                ["View"] = 23,
                ["Infrastructure"] = 24,
                ["InfrastructureFile"] = 25
            };

        public static readonly IReadOnlyDictionary<string, byte> RoutingDomains =
            new Dictionary<string, byte>(StringComparer.Ordinal)
            {
                ["model-admin"] = 1,
                ["model-risk"] = 2,
                ["model-support"] = 3,
                ["case-analyst"] = 4,
                ["case-workflow-admin"] = 5,
                ["data-analyst"] = 6,
                ["access-admin"] = 7,
                ["platform-ops"] = 8,
                ["calculation-desk"] = 9,
                ["assistant-admin"] = 10,
                ["researcher"] = 11
            };

        public static bool TryCategory(string category, out byte id)
        {
            return Categories.TryGetValue(category, out id);
        }

        public static bool TryKind(string kind, out byte id)
        {
            return Kinds.TryGetValue(kind, out id);
        }

        public static bool TryRoutingDomain(string? domain, out byte id)
        {
            id = 0;

            return domain is not null && RoutingDomains.TryGetValue(domain, out id);
        }
    }
}