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

using Jube.Data.Query.GetPreservationInFlightInstancesQuery;
using Jube.Preservation.Models;
using Newtonsoft.Json.Linq;

namespace Jube.Preservation
{
    public static class InFlightInstances
    {
        public static bool IsInFlight(int statusId)
        {
            return statusId is >= 0 and <= 15 or 18;
        }

        public static List<InFlightInstance> From(Payload? payload)
        {
            return
            [
                .. (payload?.EntityAnalysisModel ?? []).SelectMany(m => m.ExhaustiveSearchInstance ?? [])
                .Where(w => w.StatusId.HasValue && IsInFlight(w.StatusId.Value))
                .Select(s => new InFlightInstance { Name = s.Name ?? string.Empty, StatusId = s.StatusId!.Value })
            ];
        }

        public static List<InFlightInstance> From(IEnumerable<GetPreservationInFlightInstancesQueryDto> rows)
        {
            return
            [
                .. rows.Where(w => IsInFlight(w.StatusId))
                    .Select(s => new InFlightInstance { Name = s.Name, StatusId = (byte)s.StatusId })
            ];
        }

        public static List<InFlightInstance> From(JObject payload)
        {
            return
            [
                .. (payload["EntityAnalysisModel"] as JArray ?? []).OfType<JObject>()
                .SelectMany(m => (m["ExhaustiveSearchInstance"] as JArray ?? []).OfType<JObject>())
                .Where(w => (int?)w["StatusId"] is { } status && IsInFlight(status))
                .Select(s => new InFlightInstance
                {
                    Name = (string?)s["Name"] ?? string.Empty, StatusId = (byte)(int)s["StatusId"]!
                })
            ];
        }
    }
}