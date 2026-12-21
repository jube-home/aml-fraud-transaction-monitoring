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

using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Jube.Data.Poco;
using Newtonsoft.Json.Linq;

namespace Jube.Engine.BackgroundTasks.TaskStarters.Metrics
{
    public sealed class DockerHostMetricSampler(DockerProxyClient client)
    {
        public async Task<DockerHostMetric> SampleAsync(CancellationToken token = default)
        {
            var info = await client.GetInfoAsync(token).ConfigureAwait(false);

            if (info == null)
            {
                return null;
            }

            var version = await client.GetVersionAsync(token).ConfigureAwait(false);
            var systemDf = await client.GetSystemDfAsync(token).ConfigureAwait(false);

            return new DockerHostMetric
            {
                ContainersTotal = (int?)info["Containers"],
                ContainersRunning = (int?)info["ContainersRunning"],
                ContainersPaused = (int?)info["ContainersPaused"],
                ContainersStopped = (int?)info["ContainersStopped"],
                ImagesCount = (int?)info["Images"],
                NCpu = (int?)info["NCPU"],
                MemTotalBytes = (long?)info["MemTotal"],
                DockerVersion = (string)version?["Version"],
                ApiVersion = (string)version?["ApiVersion"],
                KernelVersion = (string)info["KernelVersion"],
                OperatingSystem = (string)info["OperatingSystem"],
                OsType = (string)info["OSType"],
                Architecture = (string)info["Architecture"],
                LayersSizeBytes = (long?)systemDf?["LayersSize"],
                ImagesSizeBytes = SumField(systemDf?["Images"], "Size"),
                ReclaimableImagesBytes = SumReclaimableImages(systemDf?["Images"]),
                ContainersDiskBytes = SumField(systemDf?["Containers"], "SizeRw"),
                VolumesSizeBytes = SumField(systemDf?["Volumes"], "UsageData", "Size"),
                BuildCacheSizeBytes = SumField(systemDf?["BuildCache"], "Size")
            };
        }

        private static long? SumField(JToken array, string field)
        {
            return array is JArray items ? items.Sum(item => (long?)item[field]) : null;
        }

        private static long? SumField(JToken array, string parentField, string field)
        {
            return array is JArray items ? items.Sum(item => (long?)item[parentField]?[field]) : null;
        }

        private static long? SumReclaimableImages(JToken array)
        {
            return array is JArray items
                ? items.Where(item => (long?)item["Containers"] == 0).Sum(item => (long?)item["Size"])
                : null;
        }
    }
}