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

namespace Jube.Data.Query.GetCaseFieldCatalogueByEntityAnalysisModelIdQuery.Models
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.RegularExpressions;
    using Dto.Options;

    public sealed partial record CaseField(
        CaseFieldSourceKind Kind,
        Guid Guid,
        ExtractionSourceMember Member,
        string Id,
        string Group,
        string Key,
        int DataTypeId,
        byte ProcessingTypeId,
        IReadOnlyList<string> PathSegments,
        CaseFieldExtraction Extraction,
        bool IsArchiveKey,
        int? EncryptionId)
    {
        [GeneratedRegex("^[A-Za-z0-9_]+$", RegexOptions.CultureInvariant)]
        private static partial Regex Plain();

        public Guid? OwnerGuid { get; init; }

        public string OwnerSuffix { get; init; }

        public string SelectTokenPath => Extraction == CaseFieldExtraction.ArrayContains
            ? $"{Join(PathSegments.SkipLast(1))}[?(@ == '{Escape(PathSegments[^1])}')]"
            : Join(PathSegments);

        private static string Join(IEnumerable<string> segments)
        {
            return string.Concat(segments.Select((segment, index) => Segment(segment, index == 0)));
        }

        private static string Segment(string segment, bool first)
        {
            if (first || segment.StartsWith('['))
            {
                return segment;
            }

            return Plain().IsMatch(segment) ? $".{segment}" : $"['{Escape(segment)}']";
        }

        private static string Escape(string value)
        {
            return value.Replace("\\", "\\\\").Replace("'", "\\'");
        }
    }
}