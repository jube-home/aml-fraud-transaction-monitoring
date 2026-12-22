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
using Jube.Data.Poco;
using Jube.Data.Repository;
using Jube.Service.Query.AskJoobyBenchmark.Models;

namespace Jube.Service.Query.AskJoobyBenchmark
{
    internal sealed class LoadRunStore(BenchmarkRunServices services, long instanceId)
    {
        public async Task<List<AskJoobyBenchmarkLoadResult>> GetRecordedAsync(CancellationToken token)
        {
            await using var dbContext = Open();

            return await new AskJoobyBenchmarkLoadResultRepository(dbContext).GetByInstanceAsync(instanceId, token)
                .ConfigureAwait(false);
        }

        public async Task StartAsync(int planned, CancellationToken token)
        {
            await using var dbContext = Open();

            await new AskJoobyBenchmarkInstanceRepository(dbContext)
                .UpdateStartedAsync(instanceId, planned, 0, string.Empty, string.Empty, string.Empty, token)
                .ConfigureAwait(false);
        }

        public async Task InsertAsync(AskJoobyBenchmarkLoadResult result, CancellationToken token)
        {
            await using var dbContext = Open();

            await new AskJoobyBenchmarkLoadResultRepository(dbContext).InsertAsync(result, token)
                .ConfigureAwait(false);
        }

        public async Task ProgressAsync(int planned, int done, int errored, long inputTokens, long outputTokens,
            CancellationToken token)
        {
            await using var dbContext = Open();

            await new AskJoobyBenchmarkInstanceRepository(dbContext).UpdateProgressAsync(instanceId,
                    done / (double)planned, done, done - errored, errored, 0, 0, 0, inputTokens, outputTokens, token)
                .ConfigureAwait(false);
        }

        private DbContext Open()
        {
            return DataConnectionDbContext.GetResilientDbContextDataConnection(services.ConnectionString,
                services.Log);
        }
    }
}