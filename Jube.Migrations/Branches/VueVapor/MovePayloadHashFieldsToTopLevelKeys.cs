/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

namespace Jube.Migrations.Branches.VueVapor
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Announcements;
    using Cache;
    using Data.Context;
    using DynamicEnvironment;
    using FluentMigrator;
    using Helpers;
    using log4net;
    using StackExchange.Redis;

    [Migration(2026120212000400)]
    public class MovePayloadHashFieldsToTopLevelKeys(
        CacheService cacheService,
        DynamicEnvironment dynamicEnvironment,
        ILog log) : AnnouncedMigration
    {
        protected override bool WorksDuringUp => true;

        public override void Up()
        {
            if ("True".Equals(dynamicEnvironment.AppSettings("RespHsetOffloadToPostgres"),
                    StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            var multiplexer = cacheService.ConnectionMultiplexer;

            if (multiplexer == null)
            {
                return;
            }

            var database = multiplexer.GetDatabase();
            var connectionString = dynamicEnvironment.AppSettings("ConnectionString");

            using var dbContext =
                DataConnectionDbContext.GetResilientDbContextDataConnection(
                    connectionString, log);

            var keys = dbContext.EntityAnalysisModel
                .Select(s => new
                {
                    s.TenantRegistryId,
                    s.Guid
                })
                .ToList()
                .Distinct()
                .Select(s => $"Payload:{s.TenantRegistryId}:{s.Guid:N}")
                .ToList();

            var idempotencyKeys = TopLevelKeyMove.IdempotencyKeys(dbContext);

            new MigrationPlatformHold(connectionString, log, Write).Run(
                TopLevelKeyMove.HoldReason,
                () => keys.Any(key => database.KeyExists(key)),
                () => Move(database, keys),
                () => idempotencyKeys.Any(key => database.KeyExists(key)));
        }

        private void Move(IDatabase database, IReadOnlyList<string> keys)
        {
            var models = 0;
            var total = 0L;

            foreach (var key in keys)
            {
                var moved = RespHashFieldMover.Move(database, key,
                    soFar => Progress($"{soFar} fields of {key} moved so far."));

                if (moved == 0)
                {
                    continue;
                }

                models++;
                total += moved;
                Write($"{moved} fields of {key} moved to their own keys.");
            }

            Write($"{total} payload fields of {models} models moved to their own keys.");
        }

        public override void Down()
        {
        }
    }
}
