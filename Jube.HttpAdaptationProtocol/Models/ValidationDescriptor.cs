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

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.HttpAdaptationProtocol.Models
{
    using MessagePack;
    using System;

    [MessagePackObject]
    public sealed record ValidationDescriptor
    {
        [Key(0)]
        public DateTime? Date { get; init; }
        [Key(1)]
        public int? Sample { get; init; }
        [Key(2)]
        public double? Auc { get; init; }
        [Key(3)]
        public double? Gini { get; init; }
        [Key(4)]
        public double? Ks { get; init; }
        [Key(5)]
        public double? Brier { get; init; }
        [Key(6)]
        public double? PopulationStabilityIndex { get; init; }
        [Key(7)]
        public DateTime? NextReviewDate { get; init; }
        [Key(8)]
        public bool? Stale { get; init; }
    }
}