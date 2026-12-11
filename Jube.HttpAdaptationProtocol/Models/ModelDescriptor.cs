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
    public sealed record ModelDescriptor
    {
        [Key(0)]
        public string Name { get; init; }
        [Key(1)]
        public string Family { get; init; }
        [Key(2)]
        public string Version { get; init; }
        [Key(3)]
        public string ArtifactHash { get; init; }
        [Key(4)]
        public DateTime? TrainedDate { get; init; }
        [Key(5)]
        public int? FeatureCount { get; init; }
        [Key(6)]
        public ValidationDescriptor Validation { get; init; }
        [Key(7)]
        public int? BootstrapReplicates { get; init; }
        [Key(8)]
        public string LabelsVersion { get; init; }
        [Key(9)]
        public string LabelsHash { get; init; }
        [Key(10)]
        public string TopologyVersion { get; init; }
        [Key(11)]
        public string TopologyHash { get; init; }
        [Key(12)]
        public DateTime? TopologyDate { get; init; }
        [Key(13)]
        public string WeightsVersion { get; init; }
        [Key(14)]
        public string WeightsHash { get; init; }
        [Key(15)]
        public DateTime? WeightsDate { get; init; }
        [Key(16)]
        public string StructureLearning { get; init; }
        [Key(17)]
        public int? WhitelistedArcs { get; init; }
        [Key(18)]
        public int? BlacklistedArcs { get; init; }
        [Key(19)]
        public int? HiddenLayers { get; init; }
        [Key(20)]
        public int? ProcessingElements { get; init; }
    }
}