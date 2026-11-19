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
using Jube.AskJooby.Control.Interfaces;
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Data.Repository;
using Jube.Data.Repository.Models;
using Jube.Service.Reactivity.Interfaces;
using log4net;

namespace Jube.Service.AskJoobyTurnControl
{
    public sealed class AskJoobyTurnCommandDispatcher(
        DbContext dbContext,
        ILiveTurnRegistry? registry,
        IServiceChangeBus? serviceChangeBus,
        ILog log,
        int tenantRegistryId,
        string userName)
    {
        private readonly AskJoobyTurnCommandRepository commandRepository = new(dbContext);

        public async Task<AskJoobyTurnCommand> DispatchAsync(int conversationId, int? rootRunId,
            AskJoobyTurnCommandKind kind, string? text, CancellationToken token = default)
        {
            var command = await commandRepository.InsertAsync(new AskJoobyTurnCommand
            {
                TenantRegistryId = tenantRegistryId,
                AskJoobyConversationId = conversationId,
                AskJoobyRunId = rootRunId,
                KindId = (short)kind,
                Text = text,
                CreatedUser = userName
            }, token).ConfigureAwait(false);

            var live = registry?.FindByConversation(conversationId.ToString(CultureInfo.InvariantCulture));

            if (live is not null && (rootRunId is null || rootRunId == live.RootRunId))
            {
                var applier = new AskJoobyTurnCommandApplier(commandRepository,
                    new AskJoobyTurnEventRepository(dbContext), tenantRegistryId);

                await applier.ApplyAsync(command, live, token).ConfigureAwait(false);

                return command;
            }

            await AnnounceAsync(conversationId, token).ConfigureAwait(false);

            return command;
        }

        private async Task AnnounceAsync(int conversationId, CancellationToken token)
        {
            if (serviceChangeBus is null)
            {
                return;
            }

            try
            {
                await AskJoobyTurnCommandSignal.AnnounceAsync(serviceChangeBus, userName, tenantRegistryId,
                    conversationId, token).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"AskJoobyTurnCommand: wake-up signal failed, the poll will find it id={conversationId}",
                        ex);
                }
            }
        }
    }
}
