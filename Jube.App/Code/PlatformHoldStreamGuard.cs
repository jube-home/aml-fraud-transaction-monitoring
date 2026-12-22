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

using Jube.BackgroundJobs.PlatformHold;
using log4net;

namespace Jube.App.Code
{
    public static class PlatformHoldStreamGuard
    {
        public static bool EndsTheStream(ILog log, string stream, string connectionId)
        {
            if (!PlatformHoldGate.IsHeld())
            {
                return false;
            }

            if (log.IsInfoEnabled)
            {
                log.Info(
                    $"{stream}: connection {connectionId} ended cleanly because the platform is held and the stores may be away.");
            }

            return true;
        }
    }
}