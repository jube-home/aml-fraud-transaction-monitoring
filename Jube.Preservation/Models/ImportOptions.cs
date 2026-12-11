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

namespace Jube.Preservation.Models
{
    public class ImportOptions
    {
        public string? Password { get; set; }
        public bool SkipInvalidProcessDefinitions { get; set; }
        public string? LegacySalt { get; set; }
        public bool LegacyFixedInitialisationVectorEnabled { get; set; } = true;
        public long MaximumDecompressedBytes { get; set; } = 1_073_741_824;
        public long MaximumSnapshotBytes { get; set; } = 104_857_600;
        public byte[]? KeyMaterial { get; set; }
        public Func<IReadOnlyList<ReadOnlyMemory<byte>>, CancellationToken, Task>? InspectFiles { get; set; }
    }
}