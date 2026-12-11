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
using System.Threading.Tasks;
using Jube.Data.Context;
using Jube.Dto.Options;
using Jube.Service.Query.FirstResponder;
using Jube.Service.Query.FirstResponder.Interfaces;
using Jube.Service.Query.FirstResponder.Models;

namespace Jube.Test.Service.Query.FirstResponder
{
    public sealed class FixedCheckSource(int matches, string observedKey = "Fixed.Value") : IFirstResponderCheckSource
    {
        public string Name => "Fixed";

        public IReadOnlyList<FirstResponderCheck> Checks =>
        [
            new("Fixed.Value", FirstResponderFamily.Runtime, FirstResponderSeverity.Alert,
                FirstResponderComparison.Above, 0, "count", "Fixed", "A fixed value."),
            FirstResponderSourceChecks.Failed("Fixed", FirstResponderFamily.Runtime, "fixed")
        ];

        public Task<IReadOnlyList<FirstResponderObservation>> ObserveAsync(DbContext dbContext,
            FirstResponderWindow window, CancellationToken token = default)
        {
            IReadOnlyList<FirstResponderObservation> observations =
            [
                .. Enumerable.Range(1, matches).Select(i => new FirstResponderObservation(observedKey, $"s{i}", i, 1)),
                new(observedKey, "quiet", 0, 1)
            ];

            return Task.FromResult(observations);
        }
    }
}
