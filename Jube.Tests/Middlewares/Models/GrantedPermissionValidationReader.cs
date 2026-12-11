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
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Jube.App.Code.Authorization.Interfaces;
using Jube.Data.Security.Models;
using Jube.Service.Security;

namespace Jube.Test.Middlewares.Models
{
    public sealed class GrantedPermissionValidationReader(IReadOnlyDictionary<string, PermissionValidationDto> grants)
        : IPermissionValidationReader
    {
        public const string Unreadable = "unreadable";

        private int reads;

        public int Reads => Volatile.Read(ref reads);

        public Task<PermissionValidation> ReadAsync(string userName, CancellationToken token)
        {
            Interlocked.Increment(ref reads);

            if (userName == Unreadable)
            {
                throw new InvalidOperationException(Unreadable);
            }

            return Task.FromResult(new PermissionValidation(grants.GetValueOrDefault(userName)
                                                            ?? new PermissionValidationDto()));
        }
    }
}
