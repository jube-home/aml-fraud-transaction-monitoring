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
using System.Linq;
using System.Threading.Tasks;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB.Async;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Jube.Service.Query.AskJoobyBenchmark.Models;

namespace Jube.Test.AskJooby.Golden
{
    public static class GoldenCaptureWriter
    {
        public const string Format = "askjooby-capture/1";

        private static readonly JsonSerializer serializer = JsonSerializer.Create(new JsonSerializerSettings
        {
            DateFormatString = "yyyy-MM-dd'T'HH:mm:ss.fff", NullValueHandling = NullValueHandling.Include
        });

        public static async Task<JObject> CaptureAsync(DatabaseFixture fx, int conversationId, GoldenSeed seed,
            string mode, string ragBuild, string goldenAskId, string note)
        {
            await using var db = fx.GetDbContext();

            var conversation = await db.AskJoobyConversation.FirstAsync(f => f.Id == conversationId);
            var tenant = await db.TenantRegistry.FirstAsync(f => f.Id == conversation.TenantRegistryId);
            var runs = await db.AskJoobyRun.Where(w => w.AskJoobyConversationId == conversationId).OrderBy(o => o.Id)
                .ToListAsync();
            var runIds = runs.Select(s => s.Id).ToList();

            conversation.Title = seed.Title;

            return new JObject
            {
                ["format"] = Format,
                ["seedKey"] = seed.Key + ".r1",
                ["title"] = seed.Title,
                ["area"] = seed.Area,
                ["mode"] = mode,
                ["ragBuild"] = ragBuild,
                ["goldenAskId"] = goldenAskId,
                ["note"] = note,
                ["tenantId"] = conversation.TenantRegistryId,
                ["tenantName"] = tenant.Name,
                ["userName"] = conversation.CreatedUser,
                ["capturedAt"] = DateTime.UtcNow.ToString("O"),
                ["conversation"] = JObject.FromObject(conversation, serializer),
                ["runs"] = JArray.FromObject(runs, serializer),
                ["messages"] = JArray.FromObject(
                    await db.AskJoobyMessage.Where(w => w.AskJoobyConversationId == conversationId).OrderBy(o => o.Id)
                        .ToListAsync(), serializer),
                ["files"] = JArray.FromObject(
                    await db.AskJoobyFile.Where(w => w.AskJoobyConversationId == conversationId).OrderBy(o => o.Id)
                        .ToListAsync(), serializer),
                ["routings"] = JArray.FromObject(
                    await db.AskJoobyRouting.Where(w => w.AskJoobyConversationId == conversationId).OrderBy(o => o.Id)
                        .ToListAsync(), serializer),
                ["toolCalls"] = JArray.FromObject(
                    await db.AskJoobyToolCall.Where(w => runIds.Contains(w.AskJoobyRunId!.Value)).OrderBy(o => o.Id)
                        .ToListAsync(), serializer),
                ["modelCalls"] = JArray.FromObject(
                    await db.AskJoobyModelCall.Where(w => runIds.Contains(w.AskJoobyRunId!.Value)).OrderBy(o => o.Id)
                        .ToListAsync(), serializer),
                ["turnCosts"] = JArray.FromObject(
                    await db.AskJoobyTurnCost.Where(w => runIds.Contains(w.AskJoobyRunId!.Value)).OrderBy(o => o.Id)
                        .ToListAsync(), serializer),
                ["turnEvents"] = JArray.FromObject(
                    await db.AskJoobyTurnEvent.Where(w => runIds.Contains(w.AskJoobyRunId)).OrderBy(o => o.Id)
                        .ToListAsync(), serializer)
            };
        }
    }
}