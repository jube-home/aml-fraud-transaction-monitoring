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
using System.Threading;
using System.Threading.Tasks;
using Jube.Data.Context;
using Jube.Data.Poco;
using LinqToDB;
using LinqToDB.Async;

namespace Jube.Data.Repository
{
    public class PreservationPackageChunkRepository(DbContext dbContext)
    {
        public async Task<PreservationPackageChunk> InsertAsync(PreservationPackageChunk model,
            CancellationToken token = default)
        {
            model.CreatedDate = DateTime.UtcNow;
            model.Id = await dbContext.InsertWithInt32IdentityAsync(model, token: token).ConfigureAwait(false);

            return model;
        }

        public Task<PreservationPackageChunk> GetByPreservationPackageIdAndSequenceAsync(int preservationPackageId,
            int sequence, CancellationToken token = default)
        {
            return dbContext.PreservationPackageChunk.FirstOrDefaultAsync(
                w => w.PreservationPackageId == preservationPackageId && w.Sequence == sequence
                                                                      && (w.Deleted == 0 || w.Deleted == null), token);
        }

        public Task<string> GetSha256Async(int preservationPackageId, int sequence, CancellationToken token = default)
        {
            return dbContext.PreservationPackageChunk
                .Where(w => w.PreservationPackageId == preservationPackageId && w.Sequence == sequence
                                                                             && (w.Deleted == 0 || w.Deleted == null))
                .Select(s => s.Sha256).FirstOrDefaultAsync(token);
        }

        public Task<int> UpdateContentToEmptyAsync(int preservationPackageId, string deletedUser,
            CancellationToken token = default)
        {
            return dbContext.PreservationPackageChunk
                .Where(w => w.PreservationPackageId == preservationPackageId
                            && (w.Deleted == 0 || w.Deleted == null))
                .Set(s => s.Content, [])
                .Set(s => s.Deleted, Convert.ToByte(1))
                .Set(s => s.DeletedDate, DateTime.UtcNow)
                .Set(s => s.DeletedUser, deletedUser)
                .UpdateAsync(token);
        }
    }
}