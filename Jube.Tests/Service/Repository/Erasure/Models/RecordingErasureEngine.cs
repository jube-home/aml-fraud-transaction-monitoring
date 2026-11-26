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
using Jube.Data.Helpers.Interfaces;
using LinqToDB;
using LinqToDB.Async;

namespace Jube.Test.Service.Repository.Erasure.Models
{
    internal sealed class RecordingErasureEngine : IProcessErasureEngine
    {
        public List<(int Tenant, IReadOnlyCollection<string> Ids)> Erased { get; } = [];
        public Exception? Failure { get; set; }

        public Task<int> EraseAsync(int tenantRegistryId, IReadOnlyCollection<string> engineInstanceIds,
            CancellationToken token = default)
        {
            if (Failure is not null)
            {
                throw Failure;
            }

            Erased.Add((tenantRegistryId, engineInstanceIds));

            return Task.FromResult(engineInstanceIds.Count);
        }
    }
}
