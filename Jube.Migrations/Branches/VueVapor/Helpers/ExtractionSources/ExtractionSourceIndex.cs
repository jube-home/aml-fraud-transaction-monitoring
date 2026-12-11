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

using System;
using System.Collections.Generic;
using System.Linq;
using Jube.Data.Query.ArchiveKeyLookup;
using Jube.Migrations.Branches.VueVapor.Helpers.ExtractionSources.Models;

namespace Jube.Migrations.Branches.VueVapor.Helpers.ExtractionSources
{
    public sealed class ExtractionSourceIndex(IReadOnlyList<ExtractionSourcePath> paths)
    {
        private const string Payload = "payload";
        private const string Dictionary = "dictionary";

        public ExtractionSource Resolve(string xPath)
        {
            var segments = LegacyXPathSegments.Of(xPath);

            switch (segments.Count)
            {
                case 0:
                    return null;
                case 1:
                    return Find(Payload, segments) ?? Find(segments[0], []);
            }

            var rest = segments.Skip(1).ToList();
            var source = Find(Facet(segments[0]), rest);

            if (source is null && rest.Count > 1 && Facet(segments[0]) == Payload && Facet(rest[0]) == Dictionary)
            {
                return Find(Dictionary, [..rest.Skip(1)]);
            }

            return source;
        }

        private static string Facet(string segment)
        {
            if (segment.Equals("data", StringComparison.OrdinalIgnoreCase)
                || segment.Equals(Payload, StringComparison.OrdinalIgnoreCase))
            {
                return Payload;
            }

            return segment.Equals("kvp", StringComparison.OrdinalIgnoreCase)
                   || segment.Equals(Dictionary, StringComparison.OrdinalIgnoreCase)
                ? Dictionary
                : segment;
        }

        private ExtractionSource Find(string facet, IReadOnlyList<string> rest)
        {
            return paths
                .Where(p => p.Facet.Equals(facet, StringComparison.OrdinalIgnoreCase) && Matches(p, rest))
                .OrderBy(p => p.Inactive)
                .ThenBy(p => p.Precedence)
                .Select(p => p.Source)
                .FirstOrDefault();
        }

        private static bool Matches(ExtractionSourcePath path, IReadOnlyList<string> rest)
        {
            var nameLength = rest.Count - path.Tail.Count;

            if (path.Name is null ? nameLength != 0 : nameLength < 1)
            {
                return false;
            }

            if (!rest.Skip(nameLength).SequenceEqual(path.Tail, StringComparer.OrdinalIgnoreCase))
            {
                return false;
            }

            if (path.Name is null)
            {
                return true;
            }

            var name = string.Join(".", rest.Take(nameLength));

            return name == path.Name || name == ArchiveKeyKindDescriptor.KeyOf(path.Name);
        }
    }
}
