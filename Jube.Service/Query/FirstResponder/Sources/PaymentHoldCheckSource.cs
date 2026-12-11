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

using Jube.Data.Context;
using Jube.Data.Query.GetFirstResponderOverdueHoldObservationsQuery;
using Jube.Dto.Options;
using Jube.Service.Query.FirstResponder.Interfaces;
using Jube.Service.Query.FirstResponder.Models;

namespace Jube.Service.Query.FirstResponder.Sources
{
    public sealed class PaymentHoldCheckSource : IFirstResponderCheckSource
    {
        public const string Source = "PaymentHolds";
        public const string Overdue = "PaymentHolds.PastDueTime";

        private static readonly IReadOnlyList<FirstResponderCheck> checks =
        [
            new(Overdue, FirstResponderFamily.Engine, FirstResponderSeverity.Alert,
                FirstResponderComparison.Above, 0, "count", "Held payments past their due time",
                "The number of payments of a model still held although the hold period of the range that held them had passed by the end of the window. Nothing releases or refuses them by itself. The subject is the model."),
            FirstResponderSourceChecks.Failed(Source, FirstResponderFamily.Engine, "held payments")
        ];

        public string Name => Source;

        public IReadOnlyList<FirstResponderCheck> Checks => checks;

        public static IReadOnlyList<FirstResponderObservation> Observe(
            IEnumerable<GetFirstResponderOverdueHoldObservationsQueryDto> rows)
        {
            return
            [
                .. rows.Select(row => new FirstResponderObservation(Overdue,
                    row.EntityAnalysisModelGuid.ToString(), row.Overdue, row.Overdue))
            ];
        }

        public async Task<IReadOnlyList<FirstResponderObservation>> ObserveAsync(DbContext dbContext,
            FirstResponderWindow window, CancellationToken token = default)
        {
            return Observe(await new GetFirstResponderOverdueHoldObservationsQuery(dbContext)
                .ExecuteAsync(window.To, token).ConfigureAwait(false));
        }
    }
}
