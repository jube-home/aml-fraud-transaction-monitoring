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
using System.Diagnostics;
using Jube.Dictionary;
using Jube.Engine.EntityAnalysisModelInvoke.Models;
using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload;
using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload.TasksPerformance;
using Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Models;
using Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Models.Models;
using Jube.RespMessageQueue.Models;
using Jube.Test.Infrastructure;
using Context = Jube.Engine.EntityAnalysisModelInvoke.Context.Context;
using EntityAnalysisModel = Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.EntityAnalysisModel;

namespace Jube.Test.Audit.Pipeline.Support
{
    public static class AuditElevationRangeContext
    {
        public static Context Create(double elevation, IEnumerable<EntityAnalysisModelResponseElevationRange> ranges,
            Dictionary<string, string>? settings = null)
        {
            var model = new EntityAnalysisModel { Instance = { TenantRegistryId = 7, Guid = Guid.NewGuid() } };
            model.ConcurrentQueues.PendingNotifications = TestRespMessageQueues.Queue<Notification>(
                RespMessageQueueName.Notification, new RespMessageQueueOwner(7, model.Instance.Guid));
            model.Services.CacheService = TestCacheService.Create(out _);
            var snapshot = new ModelSnapshotBuilder(model.Snapshot).Build();
            snapshot.EntityAnalysisModelResponseElevationRanges.AddRange(ranges);

            return new Context
            {
                EntityAnalysisModel = model,
                Snapshot = snapshot,
                EntityAnalysisModelInstanceEntryPayload = new EntityAnalysisModelInstanceEntryPayload
                {
                    Payload = new DictionaryNoBoxing<string>(),
                    Abstraction = new PooledDictionary<string, double>(),
                    EntityAnalysisModelInstanceEntryGuid = Guid.NewGuid(),
                    ReferenceDate = new DateTime(2024, 6, 1, 12, 0, 0, DateTimeKind.Utc),
                    ResponseElevation = new ResponseElevation { Value = elevation },
                    InvokeTaskPerformance = new InvokeTaskPerformance()
                },
                Environment = TestDynamicEnvironment.Create(settings ?? new Dictionary<string, string>()),
                Stopwatch = Stopwatch.StartNew(),
                Log = TestLog.NoOp
            };
        }

        public static EntityAnalysisModelResponseElevationRange NotifyingRange(int minimum = 1, int maximum = 100)
        {
            return new EntityAnalysisModelResponseElevationRange
            {
                Id = 1,
                Guid = Guid.NewGuid(),
                Name = "Range",
                Minimum = minimum,
                Maximum = maximum,
                EnableNotification = true,
                NotificationTypeId = 1,
                NotificationDestination = "ops@example.test",
                NotificationSubject = "S",
                NotificationBody = "B"
            };
        }
    }
}
