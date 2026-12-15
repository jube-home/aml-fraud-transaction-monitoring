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
    public class RecordingAmqpConnection : DispatchProxy
    {
        private ConcurrentQueue<AmqpPublish> published = new();

        public static IConnection Create(ConcurrentQueue<AmqpPublish> published)
        {
            var proxy = Create<IConnection, RecordingAmqpConnection>();
            // ReSharper disable once SuspiciousTypeConversion.Global
            ((RecordingAmqpConnection)(object)proxy).published = published;

            return proxy;
        }

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            return targetMethod?.Name switch
            {
                "get_IsOpen" => true,
                "CreateModel" => RecordingAmqpChannel.Create(published),
                _ => targetMethod == null || targetMethod.ReturnType == typeof(void) ||
                     !targetMethod.ReturnType.IsValueType
                    ? null
                    : Activator.CreateInstance(targetMethod.ReturnType)
            };
        }
    }
}