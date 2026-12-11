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

namespace Jube.Engine.EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload.Logs
{
    using MessagePack;
    [MessagePackObject]
    public class InvocationLogEntry
    {
        [Key(0)]
        public long ElapsedMicroseconds { get; set; }
        [Key(1)]
        public long SinceLastEntryMicroseconds { get; set; }
        [Key(2)]
        public bool CapturedByInfoSampling { get; set; }
        [Key(3)]
        public bool CapturedByWarnThreshold { get; set; }
        [Key(4)]
        public int ThreadId { get; set; }
        [Key(5)]
        public string Message { get; set; }
    }
}