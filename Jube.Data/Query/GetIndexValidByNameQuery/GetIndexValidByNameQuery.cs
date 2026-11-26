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
using System.Threading;
using System.Threading.Tasks;
using Jube.Data.Context;
using LinqToDB;
using LinqToDB.Data;

namespace Jube.Data.Query.GetIndexValidByNameQuery
{
    public class GetIndexValidByNameQuery(DbContext dbContext)
    {
        private const string Sql =
            "select coalesce((select i.indisvalid from pg_index i join pg_class c on c.oid = i.indexrelid " +
            "where c.relname = @name limit 1), false)";

        public Task<bool> ExecuteAsync(string name, CancellationToken token = default)
        {
            return dbContext.ExecuteAsync<bool>(Sql, token, new DataParameter("name", name, DataType.Text));
        }
    }
}
