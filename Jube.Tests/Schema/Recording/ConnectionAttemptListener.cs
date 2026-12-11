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

using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Diagnostics.Tracing;

namespace Jube.Test.Schema.Recording
{
    public sealed class ConnectionAttemptListener : EventListener
    {
        private readonly List<string> attempts = [];
        private long probeThread = -1;

        public ConnectionAttemptListener()
        {
            foreach (var source in EventSource.GetSources())
            {
                Enable(source);
            }

            ThreadProbeEventSource.Log.Mark();
        }

        public IReadOnlyList<string> Attempts
        {
            get
            {
                lock (attempts)
                {
                    return [.. attempts];
                }
            }
        }

        protected override void OnEventSourceCreated(EventSource eventSource)
        {
            Enable(eventSource);
        }

        protected override void OnEventWritten(EventWrittenEventArgs eventData)
        {
            if (eventData.EventSource.Name == "Jube-Test-ThreadProbe")
            {
                Interlocked.CompareExchange(ref probeThread, eventData.OSThreadId, -1);

                return;
            }

            if (eventData.OSThreadId != Interlocked.Read(ref probeThread))
            {
                return;
            }

            if (eventData.EventName is not ("ConnectStart" or "ResolutionStart"))
            {
                return;
            }

            lock (attempts)
            {
                attempts.Add($"{eventData.EventSource.Name}.{eventData.EventName}");
            }
        }

        private void Enable(EventSource source)
        {
            if (source.Name is "System.Net.Sockets" or "System.Net.NameResolution" or "Jube-Test-ThreadProbe")
            {
                EnableEvents(source, EventLevel.Informational, EventKeywords.All);
            }
        }
    }
}
