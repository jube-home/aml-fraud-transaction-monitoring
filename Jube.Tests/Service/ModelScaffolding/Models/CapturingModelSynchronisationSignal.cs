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

using System.Collections.Concurrent;
using Jube.Engine.ModelSynchronisation.Interfaces;
using Jube.Engine.ModelSynchronisation.Models;

namespace Jube.Test.Service.ModelScaffolding.Models
{
    public sealed class CapturingModelSynchronisationSignal : IModelSynchronisationSignal
    {
        public ConcurrentQueue<(int TenantRegistryId, ModelSynchronisationPhase Phase)> Notices { get; } = [];

        public void Notify(int tenantRegistryId, ModelSynchronisationPhase phase)
        {
            Notices.Enqueue((tenantRegistryId, phase));
        }
    }
}
