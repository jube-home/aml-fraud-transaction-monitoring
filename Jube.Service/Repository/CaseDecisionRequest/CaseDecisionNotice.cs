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
using Jube.Data.Poco;
using Jube.Data.Repository;
using Jube.Dto.Options;
using Newtonsoft.Json;
using RequestRow = Jube.Data.Poco.CaseDecisionRequest;
using UserNotificationPoco = Jube.Data.Poco.UserNotification;

namespace Jube.Service.Repository.CaseDecisionRequest
{
    public static class CaseDecisionNotice
    {
        public const string DedupePrefix = "decision:";
        public const int MaximumDetailCharacters = 300;

        public static Task<bool> SendAsync(
            DbContext dbContext, RequestRow request, CaseDecisionState state, string? detail,
            CancellationToken token = default)
        {
            var text = detail is { Length: > MaximumDetailCharacters } ? detail[..MaximumDetailCharacters] : detail;

            return new UserNotificationRepository(dbContext).InsertIfNewAsync(new UserNotificationPoco
            {
                Guid = Guid.NewGuid(),
                TenantRegistryId = request.TenantRegistryId,
                RecipientUser = request.Requester,
                KindId = (short)NotificationKind.DecisionSettled,
                PriorityId = (short)NotificationPriority.Normal,
                CaseId = request.CaseId,
                ArgumentsJson = JsonConvert.SerializeObject(new
                {
                    caseId = request.CaseId,
                    kind = (int)request.KindId,
                    state = (int)state,
                    detail = text ?? string.Empty
                }),
                DedupeKey = $"{DedupePrefix}{request.Id}:{(int)state}",
                CreatedDate = DateTime.UtcNow
            }, token);
        }
    }
}
