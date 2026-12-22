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

namespace Jube.App.Code.Authorization
{
    using System;
    using System.Collections.Generic;
    using Microsoft.AspNetCore.Builder;
    using Models;

    public static class PermissionEndpointExtensions
    {
        extension<TBuilder>(TBuilder builder) where TBuilder : IEndpointConventionBuilder
        {
            public TBuilder RequirePermission(IReadOnlyList<int> anyOf)
            {
                ArgumentNullException.ThrowIfNull(anyOf);
                ArgumentOutOfRangeException.ThrowIfZero(anyOf.Count, nameof(anyOf));

                var requirement = new PermissionRequirement([.. anyOf]);

                return builder.RequireAuthorization(policy =>
                    policy.RequireAuthenticatedUser().AddRequirements(requirement));
            }

            public TBuilder RequireLandlord()
            {
                return builder.RequireAuthorization(policy =>
                    policy.RequireAuthenticatedUser().AddRequirements(new LandlordRequirement()));
            }
        }
    }
}