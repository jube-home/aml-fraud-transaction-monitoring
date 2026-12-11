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

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.Engine.EntityAnalysisModelManager.BackgroundTasks.Context.Models
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.Linq;
    using Data.Repository.Models;
    using RespMessageQueue.Models;
    using EntityAnalysisModel;
    using EntityAnalysisModel.Models.Models.EntityAnalysisModelInlineScript;

    public class EntityAnalysisModels
    {
        public List<EntityAnalysisModelInlineScript> InlineScripts { get; } = [];
        public ConcurrentDictionary<int, EntityAnalysisModel> ActiveEntityAnalysisModels { get; } = new();
        public bool EntityModelsHasLoadedForStartup { get; set; }
        public Guid EntityAnalysisInstanceGuid { get; set; }

        public IReadOnlyList<EntityAnalysisModelQueueOwner> QueueOwners
        {
            get => queueOwners;
            set
            {
                queueOwners = value;
                respMessageQueueOwners =
                [
                    .. value.Select(s => new RespMessageQueueOwner(s.TenantRegistryId, s.Guid)).Distinct()
                ];
                tenantRespMessageQueueOwners =
                [
                    .. value.Select(s => new RespMessageQueueOwner(s.TenantRegistryId, null)).Distinct()
                ];
            }
        }

        public IReadOnlyList<RespMessageQueueOwner> RespMessageQueueOwners => respMessageQueueOwners;

        public IReadOnlyList<RespMessageQueueOwner> TenantRespMessageQueueOwners => tenantRespMessageQueueOwners;

        public IReadOnlyList<RespMessageQueueOwner> AsyncInvokeRespMessageQueueOwners =>
        [
            .. queueOwners
                .GroupBy(g => new RespMessageQueueOwner(g.TenantRegistryId, g.Guid))
                .Where(w => w.All(a => a.Deleted) || w.Any(a =>
                    ActiveEntityAnalysisModels.TryGetValue(a.Id, out var model) && model.Started))
                .Select(s => s.Key)
        ];

        private volatile IReadOnlyList<EntityAnalysisModelQueueOwner> queueOwners = [];
        private volatile RespMessageQueueOwner[] respMessageQueueOwners = [];
        private volatile RespMessageQueueOwner[] tenantRespMessageQueueOwners = [];
    }
}