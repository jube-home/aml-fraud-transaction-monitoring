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

namespace Jube.HttpAdaptationProtocol
{
    using MessagePack;
    using Calibration;
    using Contribution;
    using Journey;
    using Models;
    using Newtonsoft.Json;

    [MessagePackObject]
    public sealed record Adaptation
    {
        [Key(0)]
        public double? Value { get; init; }
        [Key(1)]
        public string Error { get; init; }
        [Key(2)]
        public string Narrative { get; init; }
        [Key(3)]
        public string HumanLabel { get; init; }
        [Key(4)]
        public string ProtocolVersion { get; init; }
        [Key(5)]
        public ModelDescriptor Model { get; init; }
        [Key(6)]
        public ResultDescriptor Result { get; init; }
        [Key(7)]
        public CalibrationDescriptor Calibration { get; init; }
        [Key(8)]
        public ContributionSet Contribution { get; init; }
        [Key(9)]
        public JourneyDescriptor Journey { get; init; }

        [JsonIgnore]
        [IgnoreMember]
        public bool IsSuppressed => Value is null || !string.IsNullOrEmpty(Error);

        public static implicit operator double?(Adaptation adaptation)
        {
            return adaptation?.Value;
        }
    }
}