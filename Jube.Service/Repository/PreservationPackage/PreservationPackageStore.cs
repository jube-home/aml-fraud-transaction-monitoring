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
using Jube.Dto.Options;
using Jube.Service.Repository.Preservation;
using PackageRow = Jube.Data.Poco.PreservationPackage;
using ChunkRow = Jube.Data.Poco.PreservationPackageChunk;

namespace Jube.Service.Repository.PreservationPackage
{
    internal sealed class PreservationPackageStore(DbContext dbContext)
    {
        private readonly PreservationPackageChunkRepository chunks = new(dbContext);
        private readonly PreservationPackageRepository packages = new(dbContext);

        public async Task<byte[]?> AssembleAsync(PackageRow package, CancellationToken token)
        {
            var content = new byte[checked((int)package.SizeBytes)];
            long offset = 0;

            for (var sequence = 0; sequence < package.ChunkCount; sequence++)
            {
                var chunk = await chunks.GetByPreservationPackageIdAndSequenceAsync(package.Id, sequence, token)
                    .ConfigureAwait(false);

                if (chunk is null || offset + chunk.Content.Length > content.Length)
                {
                    return null;
                }

                chunk.Content.CopyTo(content, offset);
                offset += chunk.Content.Length;
            }

            return offset == content.Length ? content : null;
        }

        public async Task<PackageRow> CreateExportAsync(int tenantRegistryId, string userName, string fileName,
            long sizeBytes, PreservationLimits limits, CancellationToken token)
        {
            return await packages.InsertAsync(new PackageRow
            {
                TenantRegistryId = tenantRegistryId,
                PreservationPackageSourceId = (byte)PreservationPackageSource.Export,
                StatusId = (byte)PreservationPackageStatus.Receiving,
                FileName = fileName,
                SizeBytes = sizeBytes,
                ChunkBytes = limits.UploadChunkBytes,
                ChunkCount = PreservationPackagePlan.ChunkCount(sizeBytes, limits.UploadChunkBytes),
                CreatedUser = userName,
                ExpiryDate = DateTime.UtcNow + limits.PackageRetention
            }, token).ConfigureAwait(false);
        }

        public async Task WriteAsync(PackageRow package, byte[] content, CancellationToken token)
        {
            for (var sequence = 0; sequence < package.ChunkCount; sequence++)
            {
                var length = PreservationPackagePlan.ChunkLength(package.SizeBytes, package.ChunkBytes, sequence);
                var piece = content.AsSpan(checked(sequence * package.ChunkBytes), length).ToArray();

                await AppendAsync(package.Id, sequence, piece, PreservationPackagePlan.Sha256Of(piece), token)
                    .ConfigureAwait(false);
            }

            await packages.UpdateReceivingToCompleteAsync(package.Id, token).ConfigureAwait(false);
        }

        public async Task<bool> AppendAsync(int packageId, int sequence, byte[] content, string sha256,
            CancellationToken token)
        {
            await dbContext.BeginTransactionAsync(token).ConfigureAwait(false);

            try
            {
                if (await packages.UpdateAppendedAsync(packageId, sequence, content.Length, token)
                        .ConfigureAwait(false) == 0)
                {
                    await dbContext.RollbackTransactionAsync(CancellationToken.None).ConfigureAwait(false);

                    return false;
                }

                await chunks.InsertAsync(new ChunkRow
                {
                    PreservationPackageId = packageId,
                    Sequence = sequence,
                    Content = content,
                    SizeBytes = content.Length,
                    Sha256 = sha256
                }, token).ConfigureAwait(false);

                await dbContext.CommitTransactionAsync(token).ConfigureAwait(false);

                return true;
            }
            catch
            {
                await dbContext.RollbackTransactionAsync(CancellationToken.None).ConfigureAwait(false);

                throw;
            }
        }

        public async Task EmptyAsync(int packageId, string userName, CancellationToken token)
        {
            await dbContext.BeginTransactionAsync(token).ConfigureAwait(false);

            try
            {
                await chunks.UpdateContentToEmptyAsync(packageId, userName, token).ConfigureAwait(false);
                await packages.UpdateToEmptiedAsync(packageId, token).ConfigureAwait(false);
                await dbContext.CommitTransactionAsync(token).ConfigureAwait(false);
            }
            catch
            {
                await dbContext.RollbackTransactionAsync(CancellationToken.None).ConfigureAwait(false);

                throw;
            }
        }
    }
}
