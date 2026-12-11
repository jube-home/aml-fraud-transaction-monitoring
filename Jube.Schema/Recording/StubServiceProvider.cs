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

using System.Runtime.CompilerServices;
using log4net;

namespace Jube.Schema.Recording
{
    public sealed class StubServiceProvider : IServiceProvider
    {
        private readonly Dictionary<Type, object> instances = new();

        public object? GetService(Type serviceType)
        {
            if (serviceType == typeof(ILog))
            {
                return LogManager.GetLogger(typeof(StubServiceProvider));
            }

            if (!serviceType.IsClass || serviceType.IsAbstract || serviceType.IsArray ||
                serviceType == typeof(string))
            {
                return null;
            }

            if (instances.TryGetValue(serviceType, out var existing))
            {
                return existing;
            }

            var created = serviceType == typeof(DynamicEnvironment.DynamicEnvironment)
                ? StubDynamicEnvironment.Create()
                : RuntimeHelpers.GetUninitializedObject(serviceType);

            instances[serviceType] = created;

            return created;
        }
    }
}
