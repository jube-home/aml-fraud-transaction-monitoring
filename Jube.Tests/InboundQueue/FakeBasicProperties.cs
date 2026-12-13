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

using System.Collections.Generic;
using System.Reflection;
using RabbitMQ.Client;

namespace Jube.Test.InboundQueue
{
    public class FakeBasicProperties : DispatchProxy
    {
        public IDictionary<string, object>? Headers { get; set; }

        public static IBasicProperties Create(IDictionary<string, object> headers)
        {
            var proxy = DispatchProxy.Create<IBasicProperties, FakeBasicProperties>();
            // ReSharper disable once SuspiciousTypeConversion.Global
            ((FakeBasicProperties)proxy).Headers = headers;

            return proxy;
        }

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            if (targetMethod!.Name == "get_Headers")
            {
                return Headers;
            }

            var returnType = targetMethod.ReturnType;

            return returnType == typeof(void) || !returnType.IsValueType
                ? null
                : System.Activator.CreateInstance(returnType);
        }
    }
}