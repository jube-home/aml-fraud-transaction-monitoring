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

using MessagePack;
using System;
using System.Collections.Generic;
using System.Threading;

// ReSharper disable UnusedAutoPropertyAccessor.Global
namespace Jube.Engine.EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload.Logs
{
    [MessagePackObject]
    public class InvocationLog
    {
        private readonly Lock entriesLock = new();
        private readonly List<InvocationLogEntry> entries = [];

        public InvocationLog()
        {
        }

        [SerializationConstructor]
        public InvocationLog(DateTime anchorDate, IReadOnlyList<InvocationLogEntry> entries)
        {
            AnchorDate = anchorDate;

            if (entries != null)
            {
                this.entries.AddRange(entries);
            }
        }

        [Key(0)]
        public DateTime AnchorDate { get; set; }

        [Key(1)]
        public IReadOnlyList<InvocationLogEntry> Entries
        {
            get
            {
                lock (entriesLock)
                {
                    return [.. entries];
                }
            }
        }

        public void AddEntry(InvocationLogEntry entry)
        {
            lock (entriesLock)
            {
                entries.Add(entry);
            }
        }
    }
}