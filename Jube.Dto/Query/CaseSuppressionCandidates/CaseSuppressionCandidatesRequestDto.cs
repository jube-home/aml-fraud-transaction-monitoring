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

using System.ComponentModel;
using MessagePack;

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.Dto.Query.CaseSuppressionCandidates
{
    [MessagePackObject]
    public class CaseSuppressionCandidatesRequestDto
    {
        [Description("Identifier of the case the candidates are read for. Required.")]
        [Key(0)]
        public int CaseId { get; set; }

        [Description(
            "The override key: the name of a request XPath flagged Enable Override. Required when listing values and transactions; not used when listing what is in force.")]
        [Key(1)]
        public string? Key { get; set; }

        [Description(
            "The value of the key to list transactions for. May be left empty when the key is the case key; not used by the other reads.")]
        [Key(2)]
        public string? Value { get; set; }

        [Description(
            "The merged journal keys the case page shows, as a JSON array of key and value pairs, at most three. Optional.")]
        [Key(3)]
        public string? Merge { get; set; }
    }
}