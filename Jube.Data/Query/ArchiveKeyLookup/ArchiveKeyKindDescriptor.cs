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
    using Dto.Options;
    using Naming;

    public sealed record ArchiveKeyKindDescriptor(
        ArchiveKeySourceKind Kind,
        ArchiveKeyProcessingType ProcessingType,
        string Facet,
        string TrailingSegment,
        ArchiveKeyExtraction Extraction,
        int? FixedDataTypeId,
        ArchiveKeyValueColumn? FixedColumn)
    {
        public static IReadOnlyList<ArchiveKeyKindDescriptor> All { get; } =
        [
            new(ArchiveKeySourceKind.EntityAnalysisModelRequestXPath, ArchiveKeyProcessingType.Payload, "payload",
                null, ArchiveKeyExtraction.Value, null, null),
            new(ArchiveKeySourceKind.EntityAnalysisModelInlineScript, ArchiveKeyProcessingType.Payload, "payload",
                null, ArchiveKeyExtraction.Value, null, null),
            new(ArchiveKeySourceKind.EntityAnalysisModelInlineFunction, ArchiveKeyProcessingType.InlineFunction,
                "payload", null, ArchiveKeyExtraction.Value, null, null),
            new(ArchiveKeySourceKind.EntityAnalysisModelAbstractionRule, ArchiveKeyProcessingType.AbstractionRule,
                "abstraction", null, ArchiveKeyExtraction.Value, 3, ArchiveKeyValueColumn.Float),
            new(ArchiveKeySourceKind.EntityAnalysisModelAbstractionCalculation,
                ArchiveKeyProcessingType.AbstractionCalculation, "abstractionCalculation", null,
                ArchiveKeyExtraction.Value, 3, ArchiveKeyValueColumn.Float),
            new(ArchiveKeySourceKind.EntityAnalysisModelTtlCounter, ArchiveKeyProcessingType.TtlCounter,
                "ttlCounter", null, ArchiveKeyExtraction.Value, 2, ArchiveKeyValueColumn.Long),
            new(ArchiveKeySourceKind.EntityAnalysisModelHttpAdaptation, ArchiveKeyProcessingType.HttpAdaptation,
                "httpAdaptation", "value", ArchiveKeyExtraction.Value, 3, ArchiveKeyValueColumn.Float),
            new(ArchiveKeySourceKind.EntityAnalysisModelActivationRule, ArchiveKeyProcessingType.ActivationRule,
                "activation", null, ArchiveKeyExtraction.Presence, 5, ArchiveKeyValueColumn.Boolean)
        ];

        public static ArchiveKeyKindDescriptor For(ArchiveKeySourceKind kind)
        {
            return TryFor(kind) ?? throw new ArgumentOutOfRangeException(nameof(kind), kind, null);
        }

        public static ArchiveKeyKindDescriptor TryFor(ArchiveKeySourceKind kind)
        {
            return All.FirstOrDefault(d => d.Kind == kind);
        }

        public static string KeyOf(string name)
        {
            return TokenName.Escape(name);
        }

        public byte ProcessingTypeId => (byte)ProcessingType;

        public int DataTypeId(int? declaredDataTypeId)
        {
            return FixedDataTypeId ?? declaredDataTypeId ?? 1;
        }

        public ArchiveKeyValueColumn ValueColumn(int? declaredDataTypeId)
        {
            return FixedColumn ?? ArchiveKeyPredicate.ColumnOf(declaredDataTypeId);
        }

        public IReadOnlyList<string> PathSegments(string name)
        {
            var key = KeyOf(name);

            return TrailingSegment is null ? [Facet, key] : [Facet, key, TrailingSegment];
        }
    }
}
