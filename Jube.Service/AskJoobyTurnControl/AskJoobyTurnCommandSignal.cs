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

using Jube.AskJooby.Control.Interfaces;
using System.Globalization;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Reactivity.Models;

namespace Jube.Service.AskJoobyTurnControl
{
    public static class AskJoobyTurnCommandSignal
    {
        public const string CommandArea = "AskJoobyTurnCommand";

        public static IDisposable Attach(IServiceChangeBus serviceChangeBus, ILiveTurnRegistry registry)
        {
            return serviceChangeBus.Subscribe(change =>
            {
                if (string.Equals(change.Area, CommandArea, StringComparison.Ordinal) && change.EntityId is { } id)
                {
                    registry.Wake(id.ToString(CultureInfo.InvariantCulture));
                }

                return Task.CompletedTask;
            });
        }

        public static Task AnnounceAsync(IServiceChangeBus serviceChangeBus, string actor, int tenantRegistryId,
            int conversationId, CancellationToken token = default)
        {
            return serviceChangeBus.PublishAsync(new ServiceChangeEvent(CommandArea, tenantRegistryId,
                ServiceChangeKind.Created, conversationId, null, actor, DateTimeOffset.UtcNow,
                Guid.NewGuid().ToString("N")), token);
        }
    }
}
