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

using Jube.Data.Context;
using Jube.Data.Process;
using Jube.Process.Abstractions;
using Jube.Process.Abstractions.Interfaces;
using Jube.Process.Abstractions.Models;

namespace Jube.Service.Process
{
    public sealed class ProcessOutboxEventSink(DbContext dbContext) : IProcessEventSink
    {
        public async Task EmitAsync(ProcessEvent processEvent, CancellationToken token = default)
        {
            if (!ProcessEventCatalogue.IsDeclared(processEvent.Kind))
            {
                throw new ArgumentException($"The event kind {processEvent.Kind} is not declared.",
                    nameof(processEvent));
            }

            if (string.IsNullOrWhiteSpace(processEvent.BusinessKey)
                || processEvent.BusinessKey.Length > ProcessEventCatalogue.MaximumBusinessKeyCharacters)
            {
                throw new ArgumentException(
                    $"The business key must be 1 to {ProcessEventCatalogue.MaximumBusinessKeyCharacters} characters.",
                    nameof(processEvent));
            }

            var allowed = ProcessEventCatalogue.Variables(processEvent.Kind);

            var exposed = processEvent.Variables
                .Where(pair => allowed.Contains(pair.Key, StringComparer.Ordinal))
                .Take(ProcessEventCatalogue.MaximumVariables)
                .ToDictionary(pair => pair.Key, pair => pair.Value, StringComparer.Ordinal);

            await ProcessEventEmitter.WriteAsync(dbContext, processEvent with { Variables = exposed }, token)
                .ConfigureAwait(false);
        }
    }
}
