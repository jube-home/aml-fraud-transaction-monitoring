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
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Dto.ExhaustiveInstanceDataset;
using Jube.Dto.Options;
using Jube.Service.Query.ExhaustiveInstanceDatasetUpload;
using Jube.Service.Repository.ExhaustiveInstanceDataset;
using LinqToDB;
using LinqToDB.Async;

namespace Jube.Test.Infrastructure
{
    internal static class DatasetUploads
    {
        private const int WaitSeconds = 60;

        private static readonly string connectionString =
            Environment.GetEnvironmentVariable("JubeTestConnectionString")
            ?? Environment.GetEnvironmentVariable("ConnectionString")
            ??
            "Host=localhost;Port=5432;Database=postgres;Username=postgres;Password=SuperSecretPasswordToChangeForPg;Pooling=true;Minimum Pool Size=0;Maximum Pool Size=100;";

        extension(Task<ExhaustiveInstanceDatasetUploadDto> queued)
        {
            public async Task<ExhaustiveInstanceDatasetUploadDto> ReadAsync(ExhaustiveInstanceDatasetService service)
            {
#pragma warning disable VSTHRD003
                var upload = await queued;
#pragma warning restore VSTHRD003
                int id;

                await using (var db = DataConnectionDbContext.GetResilientDbContextDataConnection(connectionString,
                                 TestLog.NoOp))
                {
                    id = await db.ExhaustiveInstanceDatasetUpload.Where(w => w.Guid == upload.Guid).Select(s => s.Id)
                        .FirstAsync();
                }

                await new ExhaustiveInstanceDatasetUploadJob(connectionString, TestLog.NoOp, service.Limits)
                    .RunAsync(id, "test");

                return (await service.GetUploadAsync(upload.Guid, WaitSeconds))!;
            }

            public async Task<ExhaustiveInstanceDatasetDto> StoredAsync(ExhaustiveInstanceDatasetService service)
            {
#pragma warning disable VSTHRD003
                var upload = await queued.ReadAsync(service);
#pragma warning restore VSTHRD003

                await RemoveAsync(upload.Guid);

                if (upload.StatusId != (byte)ExhaustiveInstanceDatasetUploadStatus.Succeeded)
                {
                    throw new DatasetUploadNotStoredException(upload);
                }

                return (await service.GetByIdAsync(Enum.Parse<DatasetKind>(upload.Kind!), upload.DatasetId!.Value))!;
            }
        }

        public static async Task RemoveAsync(Guid guid)
        {
            await using var db = DataConnectionDbContext.GetResilientDbContextDataConnection(connectionString,
                TestLog.NoOp);

            var ids = await db.ExhaustiveInstanceDatasetUpload.Where(w => w.Guid == guid).Select(s => s.Id)
                .ToListAsync();

            await db.ExhaustiveInstanceDatasetUploadFile
                .Where(w => ids.Contains(w.ExhaustiveInstanceDatasetUploadId)).DeleteAsync();

            await db.ExhaustiveInstanceDatasetUpload.Where(w => ids.Contains(w.Id)).DeleteAsync();
        }
    }
}