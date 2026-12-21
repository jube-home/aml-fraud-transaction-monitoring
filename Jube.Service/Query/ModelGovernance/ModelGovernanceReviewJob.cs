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
using Jube.Data.Poco;
using Jube.Data.Query.GetModelGovernanceOverdueCountsQuery;
using Jube.Data.Query.GetUserNamesByTenantRegistryIdAndPermissionSpecificationIdQuery;
using Jube.Data.Repository;
using Jube.Dto.Options;

namespace Jube.Service.Query.ModelGovernance
{
    public static class ModelGovernanceReviewJob
    {
        public static async Task<int> RunOnceAsync(DbContext dbContext, DateTime now,
            CancellationToken token = default)
        {
            var holders = new GetUserNamesByTenantRegistryIdAndPermissionSpecificationIdQuery(dbContext);
            var notifications = new UserNotificationRepository(dbContext);
            var notified = 0;

            var overdue = await new GetModelGovernanceOverdueCountsQuery(dbContext)
                .ExecuteAsync(now, token).ConfigureAwait(false);

            foreach (var tenant in overdue.GroupBy(row => row.TenantRegistryId))
            {
                var users = await holders.ExecuteAsync(tenant.Key, ModelGovernanceService.ModelPermission, token)
                    .ConfigureAwait(false);

                foreach (var (user, count) in ModelGovernanceReviewRecipients.Resolve(tenant, users))
                {
                    if (await notifications.InsertIfNewAsync(new UserNotification
                        {
                            Guid = Guid.NewGuid(),
                            TenantRegistryId = tenant.Key,
                            RecipientUser = user,
                            KindId = (short)NotificationKind.ModelReviewDue,
                            PriorityId = (short)NotificationPriority.Normal,
                            ArgumentsJson = JsonSerializer.Serialize(new { count }),
                            DedupeKey = $"model-governance-review:{tenant.Key}:{now:yyyyMMdd}",
                            CreatedDate = now
                        }, token).ConfigureAwait(false))
                    {
                        notified++;
                    }
                }
            }

            return notified;
        }
    }
}