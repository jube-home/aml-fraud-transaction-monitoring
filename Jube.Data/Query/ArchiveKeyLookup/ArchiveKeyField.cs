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

namespace Jube.Data.Query.ArchiveKeyLookup
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.RegularExpressions;
    using Dto.Options;

    public sealed partial record ArchiveKeyField(
        ArchiveKeySourceKind Kind,
        Guid Guid,
        string Name,
        int DataTypeId,
        ArchiveKeyValueColumn Column,
        byte ProcessingTypeId,
        IReadOnlyList<string> PathSegments,
        ArchiveKeyExtraction Extraction,
        bool IsArchiveKey,
        int? EncryptionId)
    {
        [GeneratedRegex("^[A-Za-z0-9_]+$", RegexOptions.CultureInvariant)]
        private static partial Regex Plain();

        public string DisplayName
        {
            get => field ?? Name;
            init;
        }

        public bool IsEntryKey => Kind == ArchiveKeySourceKind.EntryKey;

        public bool AllowsRange => ArchiveKeyPredicate.AllowsRange(Column);

        public string Facet => PathSegments[0];

        public string JsonPath => string.Join(".", PathSegments);

        public string SelectTokenPath => PathSegments[0] + string.Concat(PathSegments.Skip(1).Select(Segment));

        public bool Matches(string key)
        {
            return string.Equals(Name, key, StringComparison.Ordinal)
                   || string.Equals(DisplayName, key, StringComparison.Ordinal)
                   || (!IsEntryKey && key is not null
                                   && string.Equals(Name, ArchiveKeyKindDescriptor.KeyOf(key),
                                       StringComparison.Ordinal));
        }

        public static ArchiveKeyField Of(ArchiveKeySourceKind kind, Guid guid, string name, int? declaredDataTypeId,
            bool isArchiveKey, int? encryptionId)
        {
            var descriptor = ArchiveKeyKindDescriptor.For(kind);

            return new ArchiveKeyField(kind, guid, ArchiveKeyKindDescriptor.KeyOf(name),
                descriptor.DataTypeId(declaredDataTypeId), descriptor.ValueColumn(declaredDataTypeId),
                descriptor.ProcessingTypeId, descriptor.PathSegments(name), descriptor.Extraction, isArchiveKey,
                encryptionId) { DisplayName = name };
        }

        public static ArchiveKeyField ForEntryKey(Guid guid, string name)
        {
            return new ArchiveKeyField(ArchiveKeySourceKind.EntryKey, guid, name, 1, ArchiveKeyValueColumn.String, 0,
                ["payload", name], ArchiveKeyExtraction.Value, true, null);
        }

        private static string Segment(string segment)
        {
            return Plain().IsMatch(segment)
                ? $".{segment}"
                : $"['{segment.Replace("\\", "\\\\").Replace("'", "\\'")}']";
        }
    }
}