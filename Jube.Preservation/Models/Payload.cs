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

using Jube.Data.Poco;
using MessagePack;

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.Preservation.Models
{
    [MessagePackObject]
    public class Payload
    {
        [Key(0)] public IEnumerable<EntityAnalysisModel>? EntityAnalysisModel { get; set; }
        [Key(1)] public IEnumerable<VisualisationRegistry>? VisualisationRegistry { get; set; }
        [Key(2)] public EntityPermission? EntityPermission { get; set; }
        [Key(3)] public IEnumerable<RoleRegistry>? RoleRegistry { get; set; }
        [Key(4)] public AdvancedAnalyticsPayload? AdvancedAnalytics { get; set; }
        [Key(5)] public IEnumerable<ExhaustiveInstanceCsvExport>? ExhaustiveInstanceCsv { get; set; }
        [Key(6)] public IEnumerable<ExhaustiveInstanceJsonExport>? ExhaustiveInstanceJson { get; set; }
        [Key(7)] public IEnumerable<EntityApproval>? EntityApproval { get; set; }
        [Key(8)] public ProcessPayload? Process { get; set; }
        [Key(9)] public IEnumerable<GraphRegistry>? GraphRegistry { get; set; }
        [Key(10)] public IEnumerable<ExhaustiveInstanceDatasetUpload>? ExhaustiveInstanceDatasetUpload { get; set; }

        [Key(11)]
        public IEnumerable<ExhaustiveInstanceDatasetUploadFile>? ExhaustiveInstanceDatasetUploadFile { get; set; }
    }
}