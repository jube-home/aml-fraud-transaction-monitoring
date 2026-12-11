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
using System.Threading.Tasks;
using Jube.Data.Context;
using LinqToDB.Data;

namespace Jube.Test.Service.Repository.Preservation.Models
{
    internal sealed class RefusingTrigger : IAsyncDisposable
    {
        public const string Refusal = "zztest refused row";

        private readonly DbContext dbContext;
        private readonly string name;
        private readonly string table;

        private RefusingTrigger(DbContext dbContext, string table, string name)
        {
            this.dbContext = dbContext;
            this.table = table;
            this.name = name;
        }

        public static async Task<RefusingTrigger> CreateAsync(DbContext dbContext, string table, string condition,
            bool atCommit = false)
        {
            var name = $"zztest_refuse_{Guid.NewGuid():N}";

            await dbContext.ExecuteAsync(
                $"CREATE FUNCTION {name}() RETURNS trigger LANGUAGE plpgsql AS " +
                $"$$ BEGIN RAISE EXCEPTION '{Refusal}'; END $$");

            await dbContext.ExecuteAsync(atCommit
                ? $"CREATE CONSTRAINT TRIGGER {name} AFTER INSERT ON \"{table}\" DEFERRABLE INITIALLY DEFERRED " +
                  $"FOR EACH ROW WHEN ({condition}) EXECUTE FUNCTION {name}()"
                : $"CREATE TRIGGER {name} BEFORE INSERT ON \"{table}\" FOR EACH ROW WHEN ({condition}) " +
                  $"EXECUTE FUNCTION {name}()");

            return new RefusingTrigger(dbContext, table, name);
        }

        public async ValueTask DisposeAsync()
        {
            await dbContext.ExecuteAsync($"DROP TRIGGER {name} ON \"{table}\"");
            await dbContext.ExecuteAsync($"DROP FUNCTION {name}()");
            await dbContext.DisposeAsync();
        }
    }
}
