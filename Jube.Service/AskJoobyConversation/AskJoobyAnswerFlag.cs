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

using System.Text.Json;
using Jube.Data.Context;
using Jube.Data.Repository;
using Jube.Data.Repository.Models;

namespace Jube.Service.AskJoobyConversation
{
    internal static class AskJoobyAnswerFlag
    {
        public const string Label = "NotWhatIAsked";

        public static async Task<bool> RecordAsync(DbContext dbContext, int tenantRegistryId, int rootRunId,
            int messageId, string? userName, CancellationToken token)
        {
            var events = new AskJoobyTurnEventRepository(dbContext);

            var existing = await events.ListByRunsAsync([rootRunId], token).ConfigureAwait(false);

            if (existing.Any(a => a.KindId == (short)AskJoobyTurnEventKind.UserFlag && Names(a.DetailJson, messageId)))
            {
                return false;
            }

            await events.InsertAsync(tenantRegistryId, rootRunId, AskJoobyTurnEventKind.UserFlag,
                    JsonSerializer.Serialize(new { messageId, label = Label }), userName ?? string.Empty, token)
                .ConfigureAwait(false);

            return true;
        }

        private static bool Names(string? detailJson, int messageId)
        {
            if (string.IsNullOrWhiteSpace(detailJson))
            {
                return false;
            }

            try
            {
                using var document = JsonDocument.Parse(detailJson);

                return document.RootElement.TryGetProperty("messageId", out var value)
                       && value.TryGetInt32(out var id) && id == messageId;
            }
            catch (JsonException)
            {
                return false;
            }
        }
    }
}