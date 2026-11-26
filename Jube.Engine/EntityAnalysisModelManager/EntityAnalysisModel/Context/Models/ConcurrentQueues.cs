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

namespace Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Context.Models
{
    using System;
    using System.Collections.Concurrent;
    using System.Threading.Tasks;
    using Cache.Resp.Callback;
    using Data.Poco;
    using EntityAnalysisModelInvoke.Context;
    using EntityAnalysisModelInvoke.Models;
    using Jube.Engine.BackgroundTasks.TaskStarters.Models;

    public class ConcurrentQueues
    {
        public ConcurrentQueue<Context> PendingEntityInvoke = new ConcurrentQueue<Context>();

        public ConcurrentQueue<ActivationWatcher> PersistToActivationWatcherAsync { get; set; } =
            new ConcurrentQueue<ActivationWatcher>();

        public ConcurrentQueue<TagMessage> PendingTagging { get; } = new ConcurrentQueue<TagMessage>();
        public ConcurrentQueue<Notification> PendingNotifications { get; set; } = new ConcurrentQueue<Notification>();
        public ConcurrentQueue<Webhook> PendingWebhooks { get; set; } = new ConcurrentQueue<Webhook>();
        public ConcurrentQueue<ActivationProcess> PendingProcesses { get; set; } = new ConcurrentQueue<ActivationProcess>();

        public ConcurrentDictionary<Guid, TaskCompletionSource<Callback>> Callbacks { get; set; } =
            new ConcurrentDictionary<Guid, TaskCompletionSource<Callback>>();
    }
}