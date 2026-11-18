/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

using Jube.Process.Abstractions.Interfaces;

namespace Jube.Service.Process
{
    public static class ProcessServiceRegistry
    {
        private static readonly object gate = new();
        private static IProcessEngine? engine;
        private static IProcessTenantMapper? tenantMapper;
        private static IProcessDefinitionGuard? guard;

        public static IProcessEngine? Engine
        {
            get
            {
                lock (gate)
                {
                    return engine;
                }
            }
        }

        public static IProcessTenantMapper? TenantMapper
        {
            get
            {
                lock (gate)
                {
                    return tenantMapper;
                }
            }
        }

        public static IProcessDefinitionGuard? Guard
        {
            get
            {
                lock (gate)
                {
                    return guard;
                }
            }
        }

        public static void Register(IProcessEngine processEngine, IProcessTenantMapper mapper,
            IProcessDefinitionGuard definitionGuard)
        {
            lock (gate)
            {
                engine = processEngine;
                tenantMapper = mapper;
                guard = definitionGuard;
            }
        }

        public static void Clear()
        {
            lock (gate)
            {
                engine = null;
                tenantMapper = null;
                guard = null;
            }
        }
    }
}
