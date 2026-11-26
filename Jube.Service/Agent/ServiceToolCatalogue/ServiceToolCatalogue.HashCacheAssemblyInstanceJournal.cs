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


using Jube.Service.Agent.Models;
using Jube.Service.HashCacheAssemblyInstanceJournal;

namespace Jube.Service.Agent.ServiceToolCatalogue
{
    public static partial class ServiceToolCatalogue
    {
        static partial void AddHashCacheAssemblyInstanceJournal(List<ServiceToolDescriptor> tools)
        {
            tools.Add(
                new ServiceToolDescriptor(
                    "HashCacheAssemblyInstanceJournalList", OperationKind.Read, true, false,
                    "Lists hash cache assembly journal rows -- one row per node per observation of how many compiled "
                    + "hash-cache assemblies (script hashes) the node holds and how many bytes they occupy -- most recent "
                    + "first. A count that only ever grows points at assemblies that are never released. Not scoped to any "
                    + "tenant. Supports optional date-range and search filters, not scoped to any tenant. Also accepts "
                    + "samplePercentage (0-100) to draw an unbiased random subset of matching rows instead of the most "
                    + "recent ones.", HashCacheAssemblyInstanceJournalService.RequiredPermissions,
                    HashCacheAssemblyInstanceJournalService.RequiresLandlord));
        }
    }
}
