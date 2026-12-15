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

using Jube.Engine.ModelSynchronisation.Interfaces;
using Jube.Engine.ModelSynchronisation.Models;
using Jube.Service.Observability;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Reactivity.Models;
using log4net;

namespace Jube.Service.Repository.EntityAnalysisModelSynchronisationSchedule
{
    public sealed class ServiceModelSynchronisationSignal(IServiceChangeBus serviceChangeBus, ILog log)
        : IModelSynchronisationSignal
    {
        public const string Area = "EntityAnalysisModelSynchronisationNodeStatusEntries";

        public const string Actor = "Engine";

        public ServiceModelSynchronisationSignal(IServiceChangeBus serviceChangeBus)
            : this(serviceChangeBus, LogManager.GetLogger(typeof(ServiceModelSynchronisationSignal)))
        {
        }

        public void Notify(int tenantRegistryId, ModelSynchronisationPhase phase)
        {
            ObservedChangePublish.FireAndForget(serviceChangeBus, new ServiceChangeEvent(Area, tenantRegistryId,
                    ServiceChangeKind.Updated, null, null, Actor, DateTimeOffset.UtcNow, phase.ToString()), log,
                $"{Area} {phase}");
        }
    }
}