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

namespace Jube.Engine.CaseServiceLevel
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Data.Context;
    using Data.Poco;
    using Data.Repository;
    using Dto.Options;
    using Jube.Data.Query.GetCaseServiceLevelBreachCandidatesQuery;
    using Jube.Data.Query.GetCaseWorkflowSupervisorUserNamesQuery;

    public static class CaseServiceLevelSweep
    {
        public const int SupervisionPermission = 18;

        private static readonly short[] dimensions =
        [
            CaseServiceLevelBreachRepository.FirstView,
            CaseServiceLevelBreachRepository.Ownership,
            CaseServiceLevelBreachRepository.Resolution,
            CaseServiceLevelBreachRepository.StatusDwell
        ];

        public static async Task<int> RunAsync(DbContext dbContext, int batchSize, CancellationToken token)
        {
            var breaches = new CaseServiceLevelBreachRepository(dbContext);
            var notifications = new UserNotificationRepository(dbContext);
            var recorded = 0;

            foreach (var dimension in dimensions)
            {
                var candidates = await new GetCaseServiceLevelBreachCandidatesQuery(dbContext)
                    .ExecuteAsync(dimension, batchSize, token)
                    .ConfigureAwait(false);

                foreach (var candidate in candidates)
                {
                    token.ThrowIfCancellationRequested();

                    await dbContext.BeginTransactionAsync(token).ConfigureAwait(false);

                    try
                    {
                        if (await breaches.InsertAsync(
                                new CaseServiceLevelBreach { CaseId = candidate.CaseId, DimensionId = dimension },
                                token).ConfigureAwait(false) == null)
                        {
                            await dbContext.RollbackTransactionAsync(CancellationToken.None).ConfigureAwait(false);

                            continue;
                        }

                        await NotifyAsync(dbContext, notifications, candidate, dimension, token)
                            .ConfigureAwait(false);

                        await dbContext.CommitTransactionAsync(token).ConfigureAwait(false);
                    }
                    catch
                    {
                        await dbContext.RollbackTransactionAsync(CancellationToken.None).ConfigureAwait(false);

                        throw;
                    }

                    recorded++;
                }
            }

            return recorded;
        }

        private static async Task NotifyAsync(DbContext dbContext, UserNotificationRepository notifications,
            GetCaseServiceLevelBreachCandidatesQueryDto candidate, short dimension, CancellationToken token)
        {
            var recipients = new HashSet<string>(StringComparer.Ordinal);

            if (!string.IsNullOrWhiteSpace(candidate.LockedUser))
            {
                recipients.Add(candidate.LockedUser);
            }

            foreach (var supervisor in await new GetCaseWorkflowSupervisorUserNamesQuery(dbContext)
                         .ExecuteAsync(candidate.TenantRegistryId, candidate.CaseWorkflowGuid,
                             SupervisionPermission, token)
                         .ConfigureAwait(false))
            {
                recipients.Add(supervisor);
            }

            foreach (var recipient in recipients)
            {
                await notifications.InsertIfNewAsync(new UserNotification
                {
                    Guid = Guid.NewGuid(),
                    TenantRegistryId = candidate.TenantRegistryId,
                    RecipientUser = recipient,
                    KindId = (short)NotificationKind.CaseServiceLevelBreached,
                    PriorityId = (short)(dimension == CaseServiceLevelBreachRepository.Resolution
                        ? NotificationPriority.High
                        : NotificationPriority.Normal),
                    CaseId = candidate.CaseId,
                    ArgumentsJson = $"{{\"dimension\":{dimension}}}",
                    DedupeKey = $"case-sla:{candidate.CaseId}:{dimension}",
                    CreatedDate = DateTime.UtcNow
                }, token).ConfigureAwait(false);
            }
        }
    }
}
