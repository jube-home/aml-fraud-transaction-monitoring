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
using Jube.Data.Reporting.Check;
using log4net;
using Npgsql;

namespace Jube.App.Code
{
    public sealed class ConnectionStringChangeReaction(
        ILog log,
        Action clearPools,
        Action resolveApplicationSchema,
        Action invalidateSchemaSnapshots)
    {
        public static readonly IReadOnlyList<string> ConsumedKeys = ["ConnectionString", "ReportConnectionString"];

        public static ConnectionStringChangeReaction Attach(DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
            ILog log)
        {
            var reaction = new ConnectionStringChangeReaction(log, NpgsqlConnection.ClearAllPools,
                () => ApplicationSchemaStartup.Refresh(dynamicEnvironment), SqlSchemaSnapshotCache.Invalidate);

            dynamicEnvironment.Changed += reaction.OnChanged;

            return reaction;
        }

        public void OnChanged(IReadOnlyCollection<string> changedKeys)
        {
            var matched = ConsumedKeys.Where(w => changedKeys.Contains(w, StringComparer.Ordinal)).ToList();

            if (matched.Count == 0)
            {
                return;
            }

            if (log.IsInfoEnabled)
            {
                log.Info(
                    $"The Postgres connection string setting changed ({string.Join(", ", matched)}); the connection pools are cleared and the next database connection uses the new value.");
            }

            Run(clearPools, "clearing the connection pools");
            Run(resolveApplicationSchema, "resolving the application schema");
            Run(invalidateSchemaSnapshots, "invalidating the schema snapshots");
        }

        private void Run(Action reaction, string description)
        {
            try
            {
                reaction();
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                log.Error($"The Postgres connection string change reaction failed while {description}.", ex);
            }
        }
    }
}