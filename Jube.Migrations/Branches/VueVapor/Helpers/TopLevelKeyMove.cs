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

namespace Jube.Migrations.Branches.VueVapor.Helpers
{
    using System.Collections.Generic;
    using System.Linq;
    using Data.Context;

    public static class TopLevelKeyMove
    {
        public const string HoldReason =
            "Migration 2026120212000400 is moving cached payloads and invoke idempotency records to their own keys";

        public static List<string> PayloadKeys(DbContext dbContext)
        {
            return
            [
                .. dbContext.EntityAnalysisModel
                    .Select(s => new
                    {
                        s.TenantRegistryId,
                        s.Guid
                    })
                    .ToList()
                    .Distinct()
                    .Select(s => $"Payload:{s.TenantRegistryId}:{s.Guid:N}")
            ];
        }

        public static List<string> IdempotencyKeys(DbContext dbContext)
        {
            return
            [
                .. dbContext.EntityAnalysisModel
                    .Select(s => new
                    {
                        s.TenantRegistryId,
                        s.Guid
                    })
                    .ToList()
                    .Distinct()
                    .SelectMany(s => new[]
                    {
                        $"InvokeIdempotency:{s.TenantRegistryId}:{s.Guid:N}",
                        $"InvokeIdempotencyKey:{s.TenantRegistryId}:{s.Guid:N}"
                    })
            ];
        }
    }
}