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

namespace Jube.Engine.BackgroundTasks.TaskStarters
{
    using System;
    using System.Text;
    using System.Threading.Tasks;
    using Context;
    using EntityAnalysisModelInvoke.Models;
    using Helpers;
    using Jube.BackgroundJobs;
    using Jube.BackgroundJobs.PlatformHold;
    using Newtonsoft.Json;
    using RabbitMQ.Client;
    using RabbitMQ.Client.Events;

    public class NotificationsViaAmqpStarter(Context context)
    {
        private readonly IModel channel = context.Services.RabbitMqConnection.CreateModel();

        private readonly AmqpConcurrencyLimiter limiter =
            AmqpConcurrencyLimiter.FromSetting(context.Services.DynamicEnvironment.AppSettings("AmqpPrefetch"),
                context.Services.Log);

        private readonly BackgroundJob job =
            context.Services.BackgroundJobs.Register("NotificationsViaAmqpTask", oneShot: true);

        private EventingBasicConsumer consumer;
        private string consumerTag;

        public Task StartAsync()
        {
            try
            {
                channel.QueueDeclare("jubeNotifications", false, false, false, null);

                if (!context.Services.DynamicEnvironment.AppSettings("EnableNotification")
                        .Equals("True", StringComparison.OrdinalIgnoreCase))
                {
                    return Task.CompletedTask;
                }

                if (context.Services.Log.IsDebugEnabled)
                {
                    context.Services.Log.Debug("Notification Dispatch: Starting the Notification Dispatch Routine.");
                }

                job.Started();

                var consumption = new PlatformHoldConsumption(Consume, Cancel,
                    ex => context.Services.Log.Error(
                        "Notification Dispatch: Error changing the RabbitMQ consumer for the platform hold: " + ex));

                consumption.Start();

                context.Services.TaskCoordinator.CancellationToken.Register(() =>
                {
                    try
                    {
                        context.Services.Log.Info("Cancellation StartNotificationsViaAmqp.");

                        consumption.Stop();
                        channel.Close();

                        context.Services.Log.Info("Graceful Cancellation StartNotificationsViaAmqp.");
                    }
                    catch (Exception ex) when (ex is not OutOfMemoryException)
                    {
                        context.Services.Log.Error("Error during RabbitMQ teardown: " + ex);
                    }
                });
            }
            catch (OperationCanceledException ex)
            {
                context.Services.Log.Info(
                    $"Graceful Cancellation StartNotificationsViaAmqp: has produced an error {ex}");
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                context.Services.Log.Error($"StartNotificationsViaAmqp: has produced an error {ex}");
            }

            return Task.CompletedTask;
        }

        private void Cancel()
        {
            channel.BasicCancel(consumerTag);
        }

        private void Consume()
        {
            consumer = new EventingBasicConsumer(channel);

            consumer.Shutdown += (_, e) =>
            {
                if (e.Initiator == ShutdownInitiator.Application)
                {
                    job.Ended(null, true);
                }
                else
                {
                    job.Ended(new InvalidOperationException($"The AMQP channel shut down: {e.ReplyText}"));
                }
            };

            consumer.Received += (o, ea) =>
            {
                if (context.Services.TaskCoordinator.CancellationToken.IsCancellationRequested)
                {
                    return;
                }

                _ = Task.Run(() => limiter.RunAsync(async () =>
                {
                    using var run = job.Start();

                    try
                    {
                        await PlatformHoldGate.WaitWithinRunAsync("NotificationsViaAmqpTask",
                            context.Services.TaskCoordinator.CancellationToken).ConfigureAwait(false);
                    }
                    catch (OperationCanceledException)
                    {
                        run.Skipped();

                        return;
                    }

                    try
                    {
                        var bodyString = Encoding.UTF8.GetString(ea.Body.ToArray());
                        var notification = JsonConvert.DeserializeObject<Notification>(bodyString);

                        await DispatchNotificationHelpers.DispatchNotificationAsync(
                                context,
                                notification,
                                run.Failed, token: context.Services.TaskCoordinator.CancellationToken)
                            .ConfigureAwait(false);

                        run.Items(1);
                    }
                    catch (Exception ex) when (ex is not OutOfMemoryException)
                    {
                        run.Failed(ex);
                        context.Services.Log.Error(
                            $"Notification Dispatch: Exception during async processing: {ex}");
                    }
                }, context.Services.TaskCoordinator.CancellationToken));
            };

            consumerTag = channel.BasicConsume("jubeNotifications", true, consumer);
        }
    }
}