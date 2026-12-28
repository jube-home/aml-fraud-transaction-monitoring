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

using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Reactivity.Models;
using Jube.BackgroundJobs;
using Jube.BackgroundJobs.PlatformHold;
using log4net;

namespace Jube.Service.Observability
{
    public static class ObservedChangePublish
    {
        public static void FireAndForget(IServiceChangeBus bus, ServiceChangeEvent change, ILog? log, string source)
        {
            if (PlatformHoldGate.IsHeld())
            {
                return;
            }

            FireAndForget(bus.BackgroundJobs.Register("ServiceChangePublish", oneShot: true), bus, change, log, source);
        }

        public static void FireAndForget(BackgroundJob job, IServiceChangeBus bus, ServiceChangeEvent change, ILog? log,
            string source)
        {
            if (PlatformHoldGate.IsHeld())
            {
                return;
            }

            // ReSharper disable AccessToDisposedClosure
            var run = job.Start();

            try
            {
                var published = bus.PublishAsync(change);

                if (published.IsCompletedSuccessfully)
                {
                    run.Items(1);
                    // codeql[cs/dispose-not-called-on-throw]
                    run.Dispose();

                    return;
                }

                _ = published.ContinueWith(task =>
                {
                    if (task.IsFaulted)
                    {
                        run.Failed(task.Exception!);

                        if (log is { IsWarnEnabled: true })
                        {
                            log.Warn($"{source}: a change-event publish failed after it had started", task.Exception);
                        }
                    }
                    else
                    {
                        run.Items(1);
                    }

                    run.Dispose();
                }, CancellationToken.None, TaskContinuationOptions.None, TaskScheduler.Default);
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                run.Failed(ex);
                run.Dispose();

                if (log is { IsWarnEnabled: true })
                {
                    log.Warn($"{source}: a change-event publish failed", ex);
                }
            }
            // ReSharper restore AccessToDisposedClosure
        }
    }
}