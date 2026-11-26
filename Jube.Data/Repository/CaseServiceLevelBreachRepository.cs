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

namespace Jube.Data.Repository
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Context;
    using LinqToDB;
    using LinqToDB.Data;
    using Npgsql;
    using Poco;
    using Jube.Data.Repository.Models;

    public class CaseServiceLevelBreachRepository(DbContext dbContext)
    {
        public const short FirstView = 1;
        public const short Ownership = 2;
        public const short Resolution = 3;
        public const short StatusDwell = 4;

        public async Task<CaseServiceLevelBreach> InsertAsync(CaseServiceLevelBreach model,
            CancellationToken token = default)
        {
            try
            {
                model.BreachedDate = DateTime.UtcNow;

                await dbContext.InsertAsync(model, token: token).ConfigureAwait(false);

                return model;
            }
            catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UniqueViolation)
            {
                return null;
            }
        }
    }
}
