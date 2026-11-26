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

namespace Jube.Data.Query.AppendCaseReportVersionQuery
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Context;
    using Dto.Options;
    using Helpers;
    using Poco;
    using Repository;

    public class AppendCaseReportVersionQuery(DbContext dbContext, int tenantRegistryId, string userName)
    {
        public async Task<bool> ExecuteAsync(CaseReport report, string dataJson, CancellationToken token = default)
        {
            var next = report.CurrentVersion + 1;

            await dbContext.BeginTransactionAsync(token).ConfigureAwait(false);

            try
            {
                await new CaseReportVersionRepository(dbContext).InsertAsync(new CaseReportVersion
                {
                    CaseReportId = report.Id, Version = next, SupersedesVersion = report.CurrentVersion,
                    DataJson = dataJson, CreatedUser = userName
                }, token).ConfigureAwait(false);

                if (await new CaseReportRepository(dbContext, tenantRegistryId).SetVersionAsync(report.Id,
                        report.StateId, (short)CaseReportState.Draft, next, userName, token).ConfigureAwait(false) == 0)
                {
                    await dbContext.RollbackTransactionAsync(CancellationToken.None).ConfigureAwait(false);

                    return false;
                }

                await dbContext.CommitTransactionAsync(token).ConfigureAwait(false);

                return true;
            }
            catch (Exception ex) when (UniqueViolationCheck.Is(ex))
            {
                await dbContext.RollbackTransactionAsync(CancellationToken.None).ConfigureAwait(false);

                return false;
            }
            catch
            {
                await dbContext.RollbackTransactionAsync(CancellationToken.None).ConfigureAwait(false);

                throw;
            }
        }
    }
}
