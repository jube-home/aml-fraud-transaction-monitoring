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
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Jube.Data.Context;
using Jube.Data.Poco;
using LinqToDB;
using LinqToDB.Async;

namespace Jube.Data.Repository
{
    public class ExhaustiveInstanceDatasetUploadFileRepository(DbContext dbContext)
    {
        public async Task<ExhaustiveInstanceDatasetUploadFile> InsertAsync(ExhaustiveInstanceDatasetUploadFile model,
            CancellationToken token = default)
        {
            model.CreatedDate = DateTime.UtcNow;
            model.Id = await dbContext.InsertWithInt32IdentityAsync(model, token: token).ConfigureAwait(false);

            return model;
        }

        public Task<List<ExhaustiveInstanceDatasetUploadFile>> GetByExhaustiveInstanceDatasetUploadIdsAsync(
            IReadOnlyCollection<int> exhaustiveInstanceDatasetUploadIds, CancellationToken token = default)
        {
            return dbContext.ExhaustiveInstanceDatasetUploadFile
                .Where(w => exhaustiveInstanceDatasetUploadIds.Contains(w.ExhaustiveInstanceDatasetUploadId)
                            && (w.Deleted == 0 || w.Deleted == null))
                .OrderBy(o => o.Id).ToListAsync(token);
        }

        public async Task<int> InsertImportedAsync(ExhaustiveInstanceDatasetUploadFile model,
            CancellationToken token = default)
        {
            return await dbContext.InsertWithInt32IdentityAsync(model, token: token).ConfigureAwait(false);
        }

        public Task<ExhaustiveInstanceDatasetUploadFile> GetByExhaustiveInstanceDatasetUploadIdAsync(
            int exhaustiveInstanceDatasetUploadId, CancellationToken token = default)
        {
            return dbContext.ExhaustiveInstanceDatasetUploadFile.FirstOrDefaultAsync(
                w => w.ExhaustiveInstanceDatasetUploadId == exhaustiveInstanceDatasetUploadId
                     && (w.Deleted == 0 || w.Deleted == null), token);
        }

        public Task<int> UpdateContentToEmptyAsync(int exhaustiveInstanceDatasetUploadId,
            CancellationToken token = default)
        {
            return dbContext.ExhaustiveInstanceDatasetUploadFile
                .Where(w => w.ExhaustiveInstanceDatasetUploadId == exhaustiveInstanceDatasetUploadId)
                .Set(s => s.Content, []).UpdateAsync(token);
        }

        public Task<int> LogicallyDeleteByExhaustiveInstanceDatasetUploadIdsAsync(
            IReadOnlyCollection<int> exhaustiveInstanceDatasetUploadIds, string deletedUser,
            CancellationToken token = default)
        {
            return dbContext.ExhaustiveInstanceDatasetUploadFile
                .Where(w => exhaustiveInstanceDatasetUploadIds.Contains(w.ExhaustiveInstanceDatasetUploadId)
                            && (w.Deleted == 0 || w.Deleted == null))
                .Set(s => s.Content, [])
                .Set(s => s.Deleted, Convert.ToByte(1))
                .Set(s => s.DeletedDate, DateTime.UtcNow)
                .Set(s => s.DeletedUser, deletedUser)
                .UpdateAsync(token);
        }
    }
}
