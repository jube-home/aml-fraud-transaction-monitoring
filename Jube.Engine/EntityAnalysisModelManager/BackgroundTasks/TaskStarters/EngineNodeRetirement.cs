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
using Jube.Data.Repository;
using log4net;

namespace Jube.Engine.EntityAnalysisModelManager.BackgroundTasks.TaskStarters
{
    public static class EngineNodeRetirement
    {
        public static async Task RetireAsync(string connectionString, ILog log, string instance)
        {
            try
            {
                await using var dbContext =
                    DataConnectionDbContext.GetResilientDbContextDataConnection(connectionString, log);

                var retired = await new EntityAnalysisModelSynchronisationNodeStatusEntryRepository(dbContext)
                    .RetireInstanceAsync(instance, DateTime.UtcNow).ConfigureAwait(false);

                if (log.IsInfoEnabled)
                {
                    log.Info(
                        $"EngineNodeRetirement: instance {instance} stopped cleanly and retired {retired} heartbeat rows.");
                }
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                log.Error($"EngineNodeRetirement: instance {instance} could not retire its heartbeat rows {ex}");
            }
        }
    }
}