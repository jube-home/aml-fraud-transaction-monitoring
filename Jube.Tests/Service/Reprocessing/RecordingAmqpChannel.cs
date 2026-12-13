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
using System.Collections.Concurrent;
using System.Reflection;
using Jube.Test.Service.Reprocessing.Models;
using RabbitMQ.Client;

namespace Jube.Test.Service.Reprocessing
{
    public class RecordingAmqpChannel : DispatchProxy
    {
        private ConcurrentQueue<AmqpPublish> published = new();

        public static IModel Create(ConcurrentQueue<AmqpPublish> published)
        {
            var proxy = Create<IModel, RecordingAmqpChannel>();
            // ReSharper disable once SuspiciousTypeConversion.Global
            ((RecordingAmqpChannel)(object)proxy).published = published;

            return proxy;
        }

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            if (targetMethod == null)
            {
                return null;
            }

            // ReSharper disable once ConvertIfStatementToSwitchStatement
            if (targetMethod.Name == "BasicPublish" && args is
                    [string exchange, string routingKey, _, _, ReadOnlyMemory<byte> body, ..])
            {
                published.Enqueue(new AmqpPublish(exchange, routingKey, body.ToArray()));

                return null;
            }

            if (targetMethod.Name == "CreateBasicProperties")
            {
                return RecordingAmqpProperties.Create();
            }

            return targetMethod.ReturnType == typeof(void) || !targetMethod.ReturnType.IsValueType
                ? null
                : Activator.CreateInstance(targetMethod.ReturnType);
        }
    }
}