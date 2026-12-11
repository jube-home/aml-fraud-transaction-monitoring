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

namespace Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Models
{
    using System;
    using System.Collections.Concurrent;
    using System.Threading.Tasks;
    using Data.Poco;
    using EntityAnalysisModelInvoke.Models;
    using EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload;
    using Jube.Cache.Resp.Callback;
    using Jube.Engine.BackgroundTasks.TaskStarters.Models;
    using Jube.RespMessageQueue;

    public class ConcurrentQueues
    {
        public ConcurrentDictionary<Guid, TaskCompletionSource<Callback>> Callbacks;
        public RespMessageQueue<AsyncInvokeMessage> PendingEntityInvoke { get; set; }
        public RespMessageQueue<TagMessage> PendingTagging { get; set; }
        public RespMessageQueue<Notification> PendingNotifications { get; set; }
        public RespMessageQueue<Webhook> PendingWebhooks { get; set; }
        public RespMessageQueue<ActivationProcess> PendingProcesses { get; set; }

        public RespMessageQueue<ActivationWatcher> PersistToActivationWatcherAsync { get; set; }

        public RespMessageQueue<EntityAnalysisModelInstanceEntryPayload> PersistToDatabaseAsync { get; set; }

        public ConcurrentQueue<ResponseElevation> ResponseElevationEntries { get; } = new();

        // ReSharper disable once CollectionNeverUpdated.Global
        public ConcurrentQueue<DateTime> ActivationWatcherCountJournal { get; } = new();
        public ConcurrentQueue<DateTime> BillingResponseElevationJournal { get; } = new();
    }
}