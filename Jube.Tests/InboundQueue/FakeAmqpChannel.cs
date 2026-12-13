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
using System.Linq;
using System.Reflection;
using RabbitMQ.Client;

namespace Jube.Test.InboundQueue
{
    public class FakeAmqpChannel : DispatchProxy
    {
        public ConcurrentQueue<IBasicConsumer> Consumers { get; set; } = new();
        public ConcurrentQueue<string> Cancelled { get; set; } = new();
        public int[] Counters { get; set; } = new int[2];

        public static (IModel Channel, FakeAmqpChannel Fake) Create()
        {
            var proxy = DispatchProxy.Create<IModel, FakeAmqpChannel>();

            // ReSharper disable once SuspiciousTypeConversion.Global
            return (proxy, (FakeAmqpChannel)proxy);
        }

        public int Acks => Counters[0];
        public int Nacks => Counters[1];

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            switch (targetMethod!.Name)
            {
                case "get_IsOpen":
                    return true;
                case "BasicConsume":
                    Consumers.Enqueue(args!.OfType<IBasicConsumer>().Single());

                    return "tag-" + Guid.NewGuid().ToString("N");
                case "BasicCancel":
                    Cancelled.Enqueue((string)args![0]!);

                    return null;
                case "BasicAck":
                    System.Threading.Interlocked.Increment(ref Counters[0]);

                    return null;
                case "BasicNack":
                    System.Threading.Interlocked.Increment(ref Counters[1]);

                    return null;
            }

            var returnType = targetMethod.ReturnType;

            return returnType == typeof(void) || !returnType.IsValueType ? null : Activator.CreateInstance(returnType);
        }
    }
}