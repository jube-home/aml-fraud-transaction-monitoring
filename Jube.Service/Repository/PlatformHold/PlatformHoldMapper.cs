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

using Jube.Data.Query;
using Jube.Dto.Repository.PlatformHold;

namespace Jube.Service.Repository.PlatformHold
{
    internal static class PlatformHoldMapper
    {
        internal static PlatformHoldDto ToDto(Data.Poco.PlatformHold model,
            IEnumerable<Data.Poco.PlatformHoldNode> nodes, DateTime now)
        {
            return new PlatformHoldDto
            {
                Held = model.Held,
                Reason = model.Reason,
                Version = model.Version,
                UpdatedDate = model.UpdatedDate,
                UpdatedUser = model.UpdatedUser,
                Nodes = [.. nodes.Select(s => ToDto(s, now))]
            };
        }

        internal static PlatformHoldNodeDto ToDto(Data.Poco.PlatformHoldNode model, DateTime now)
        {
            return new PlatformHoldNodeDto
            {
                Instance = model.Instance,
                ReportedDate = model.ReportedDate,
                AppliedVersion = model.AppliedVersion,
                Held = model.Held,
                InvokeInFlight = model.InvokeInFlight,
                JobsRunning = model.JobsRunning,
                RequestsInFlight = model.RequestsInFlight,
                Quiesced = model.Quiesced,
                Stopped = model.Stopped,
                NotResponding = !model.Stopped && model.ReportedDate <= EngineInstanceLiveness.CutoffFrom(now)
            };
        }

        internal static PlatformHoldVersionDto ToDto(Data.Poco.PlatformHoldVersion model)
        {
            return new PlatformHoldVersionDto
            {
                Held = model.Held,
                Reason = model.Reason,
                Version = model.Version,
                CreatedDate = model.CreatedDate,
                CreatedUser = model.CreatedUser
            };
        }
    }
}
