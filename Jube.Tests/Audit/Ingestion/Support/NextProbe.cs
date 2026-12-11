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
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;

namespace Jube.Test.Audit.Ingestion.Support
{
    public sealed class NextProbe
    {
        private readonly Func<HttpContext, Task> behaviour;

        public NextProbe(Func<HttpContext, Task>? behaviour = null)
        {
            this.behaviour = behaviour ?? (_ => Task.CompletedTask);
        }

        public int Calls { get; private set; }

        public Task InvokeAsync(HttpContext context)
        {
            Calls++;

            return behaviour(context);
        }
    }
}
