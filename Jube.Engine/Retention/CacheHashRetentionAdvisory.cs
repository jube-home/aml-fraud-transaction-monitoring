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
using System;
using log4net;

namespace Jube.Engine.Retention
{
    public static class CacheHashRetentionAdvisory
    {
        public const string Message = "RespHsetOffloadToPostgres is True, but the retention purge is not deleting " +
                                      "for real (EnableRetentionPurge is not True, or RetentionPurgeDryRun is " +
                                      "True). Cache hash rows that are logically deleted are never removed from " +
                                      "CacheSetHash, so the table grows without bound and reads of the cache by " +
                                      "key slow down. Set EnableRetentionPurge to True and RetentionPurgeDryRun to " +
                                      "False.";

        public static bool Applies(DynamicEnvironment.DynamicEnvironment environment)
        {
            return environment.AppSettings("RespHsetOffloadToPostgres")
                       .Equals("True", StringComparison.OrdinalIgnoreCase)
                   && (!environment.AppSettings("EnableRetentionPurge")
                           .Equals("True", StringComparison.OrdinalIgnoreCase)
                       || environment.AppSettings("RetentionPurgeDryRun")
                           .Equals("True", StringComparison.OrdinalIgnoreCase));
        }

        public static void WarnWhenApplicable(DynamicEnvironment.DynamicEnvironment environment, ILog log)
        {
            if (Applies(environment) && log.IsWarnEnabled)
            {
                log.Warn(Message);
            }
        }
    }
}
