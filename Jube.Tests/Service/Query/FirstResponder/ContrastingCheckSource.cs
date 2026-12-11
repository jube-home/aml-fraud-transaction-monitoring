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

namespace Jube.Test.Service.Query.FirstResponder
{
    public sealed class ContrastingCheckSource(DateTime windowFrom, bool throwOnContrast = false)
        : IFirstResponderCheckSource
    {
        public string Name => "Contrasting";

        public IReadOnlyList<FirstResponderCheck> Checks =>
        [
            new("Contrasting.Value", FirstResponderFamily.Runtime, FirstResponderSeverity.Alert,
                FirstResponderComparison.Above, 1, "count", "Contrasting", "A value that differs by window."),
            FirstResponderSourceChecks.Failed("Contrasting", FirstResponderFamily.Runtime, "contrasting")
        ];

        public Task<IReadOnlyList<FirstResponderObservation>> ObserveAsync(DbContext dbContext,
            FirstResponderWindow window, CancellationToken token = default)
        {
            if (Math.Abs((window.From - windowFrom).TotalMilliseconds) < 1)
            {
                return Task.FromResult<IReadOnlyList<FirstResponderObservation>>(
                [
                    new FirstResponderObservation("Contrasting.Value", "ongoing", 5, 1),
                    new FirstResponderObservation("Contrasting.Value", "risen", 5, 1),
                    new FirstResponderObservation("Contrasting.Value", "appeared", 5, 1)
                ]);
            }

            if (throwOnContrast)
            {
                throw new InvalidOperationException("The contrast window could not be read.");
            }

            return Task.FromResult<IReadOnlyList<FirstResponderObservation>>(
            [
                new FirstResponderObservation("Contrasting.Value", "ongoing", 4, 1),
                new FirstResponderObservation("Contrasting.Value", "risen", 0.5, 1)
            ]);
        }
    }
}
