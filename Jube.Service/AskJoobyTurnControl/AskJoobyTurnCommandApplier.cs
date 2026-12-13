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

using System.Globalization;
using System.Text.Json;
using Jube.AskJooby.Control.Interfaces;
using Jube.AskJooby.Control.Models;
using Jube.Data.Poco;
using Jube.Data.Repository;
using Jube.Data.Repository.Models;

namespace Jube.Service.AskJoobyTurnControl
{
    public sealed class AskJoobyTurnCommandApplier(
        AskJoobyTurnCommandRepository commandRepository,
        AskJoobyTurnEventRepository eventRepository,
        int tenantRegistryId)
    {
        public async Task<bool> ApplyAsync(AskJoobyTurnCommand command, ILiveTurn live,
            CancellationToken token = default)
        {
            if (!await commandRepository.TryConsumeAsync(command.Id, token).ConfigureAwait(false))
            {
                return false;
            }

            if (command.AskJoobyRunId is { } aimedAt && aimedAt != live.RootRunId)
            {
                return true;
            }

            switch (command.KindId)
            {
                case (short)AskJoobyTurnCommandKind.Stop:
                {
                    var outcome = live.RequestStop();

                    await eventRepository.InsertAsync(tenantRegistryId, live.RootRunId,
                        AskJoobyTurnEventKind.UserStop,
                        JsonSerializer.Serialize(new { outcome = Describe(outcome), by = command.CreatedUser }),
                        command.CreatedUser, token).ConfigureAwait(false);

                    return true;
                }
                case (short)AskJoobyTurnCommandKind.Steer when !string.IsNullOrWhiteSpace(command.Text):
                {
                    live.Steer(command.Text);

                    await eventRepository.InsertAsync(tenantRegistryId, live.RootRunId,
                        AskJoobyTurnEventKind.UserSteer,
                        JsonSerializer.Serialize(new
                        {
                            by = command.CreatedUser,
                            characters = command.Text.Length.ToString(CultureInfo.InvariantCulture)
                        }), command.CreatedUser, token).ConfigureAwait(false);

                    break;
                }
            }

            return true;
        }

        private static string Describe(TurnStopOutcome outcome)
        {
            return outcome switch
            {
                TurnStopOutcome.Graceful => "graceful",
                TurnStopOutcome.Forced => "forced",
                _ => "alreadyForced"
            };
        }
    }
}