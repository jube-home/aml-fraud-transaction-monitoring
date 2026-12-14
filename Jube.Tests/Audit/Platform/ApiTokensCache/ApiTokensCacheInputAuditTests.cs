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
using FluentAssertions;
using Jube.Cache.Resp.CacheUserRegistryApiKey;
using Jube.Test.Infrastructure;
using Xunit;

namespace Jube.Test.Audit.Platform.ApiTokensCache
{
    [Trait("Category", "Unit")]
    public sealed class ApiTokensCacheInputAuditTests
    {
        public static IEnumerable<object?[]> Inputs()
        {
            yield return [null];
            yield return [""];
            yield return ["   "];
            yield return [new string('A', 100_000)];
        }

        [Theory]
        [MemberData(nameof(Inputs))]
        public void AnUnparseableKeyIsAParseErrorAndNeverANullReferenceOrAKeyNotFound(string? key)
        {
            var cacheService = TestCacheService.Create(out var resp);
            cacheService.CacheUserRegistryApiKeyRepository = new CacheUserRegistryApiKeyRepository(resp, TestLog.NoOp);
            var environment = TestDynamicEnvironment.Create(new Dictionary<string, string>
                { ["ApiHmacKey"] = "ZzTestHmacSecret0123456789" });
            var cache = new Jube.Service.ApiTokensCache.ApiTokensCache(TestLog.NoOp, environment, cacheService);

            var act = () => cache.ValidateApiKeyAndReturnAuthenticatedUser(key!);

            act.Should().Throw<Exception>().WithMessage("Parse Error.");
        }
    }
}