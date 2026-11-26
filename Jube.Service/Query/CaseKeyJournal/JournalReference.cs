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

using Jube.Data.Context;
using Jube.Data.Repository;
using Jube.Data.Query.GetCaseWorkflowXPathByCaseWorkflowIdQuery;
using LinqToDB;
using LinqToDB.Async;

namespace Jube.Service.Query.CaseKeyJournal
{
    public static class JournalReference
    {
        public static async Task<Dictionary<string, string>?> LoadAsync(DbContext dbContext, int? caseId,
            Guid workflow, IReadOnlyList<GetCaseWorkflowXPathByCaseWorkflowIdQueryDto> xPaths, CancellationToken token)
        {
            if (caseId is not > 0 || !xPaths.Any(xPath => xPath.BoldLineMatched))
            {
                return null;
            }

            var existing = await new CaseRepository(dbContext).GetByIdAsync(caseId.Value, token).ConfigureAwait(false);
            var caseJson = existing?.CaseWorkflowGuid == workflow ? existing.Json : null;

            return JournalLensReader.BoldReference(JournalRowBuilder.Parse(caseJson), xPaths);
        }
    }
}