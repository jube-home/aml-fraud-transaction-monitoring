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
using Jube.Engine.ModelSynchronisation.Models;
using log4net;

namespace Jube.Engine.ModelSynchronisation
{
    public static class ModelSynchronisationSignal
    {
        private static readonly ILog log = LogManager.GetLogger(typeof(ModelSynchronisationSignal));

        public static void Notify(int tenantRegistryId, ModelSynchronisationPhase phase)
        {
            var signal = ModelSynchronisationSignalRegistry.Current;

            if (signal == null)
            {
                return;
            }

            try
            {
                signal.Notify(tenantRegistryId, phase);
            }
            catch (Exception e) when (e is not OutOfMemoryException)
            {
                log.Warn($"Model synchronisation signal: the {phase} notice could not be published: {e.Message}");
            }
        }
    }
}