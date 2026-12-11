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

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Jube.Data.Context;
using Jube.Dto.Options;
using Jube.Service.Query.FirstResponder;
using Jube.Service.Query.FirstResponder.Interfaces;
using Jube.Service.Query.FirstResponder.Models;

namespace Jube.Test.Service.Query.Health
{
    public sealed class ProbeCheckSource(
        string name,
        double value = 1,
        TimeSpan? delay = null,
        bool throws = false,
        FirstResponderSeverity severity = FirstResponderSeverity.Alert,
        FirstResponderFamily family = FirstResponderFamily.Runtime,
        ProbeCounter? counter = null) : IFirstResponderCheckSource
    {
        private int calls;

        public int Calls => Volatile.Read(ref calls);

        public string Name => name;

        public IReadOnlyList<FirstResponderCheck> Checks =>
        [
            new($"{name}.Value", family, severity, FirstResponderComparison.Above, 0, "count", name, "A probe."),
            new($"{name}.Silent", family, severity, FirstResponderComparison.Above, 0, "count", name,
                "A probe that is never observed."),
            FirstResponderSourceChecks.Failed(name, family, name)
        ];

        public async Task<IReadOnlyList<FirstResponderObservation>> ObserveAsync(DbContext dbContext,
            FirstResponderWindow window, CancellationToken token = default)
        {
            Interlocked.Increment(ref calls);
            counter?.Enter();

            try
            {
                if (delay is not null)
                {
                    await Task.Delay(delay.Value, token);
                }

                if (throws)
                {
                    throw new InvalidOperationException("The probe could not be read.");
                }

                return [new FirstResponderObservation($"{name}.Value", "probe", value, 1)];
            }
            finally
            {
                counter?.Exit();
            }
        }
    }
}
