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
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.App.Code.Waf;
using Jube.App.Code.Waf.Models;
using Jube.Data.Poco;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using Xunit;

namespace Jube.Test.Waf
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class WafSeededExceptionTests(DatabaseFixture fx)
    {
        private static WafInspector InspectorFor(List<WafSignature> signatures, List<WafException> exceptions)
        {
            var environment = TestDynamicEnvironment.Create(new Dictionary<string, string>
            {
                ["WafMaxInspectionMilliseconds"] = "10000"
            });

            return new WafInspector(WafTestRuleSets.RegistryFor(signatures, exceptions), environment);
        }

        private static WafInspectionRequest Request(string route, string field, string value)
        {
            return new WafInspectionRequest("Http", route, "PUT", "127.0.0.1", "tester", "c",
                [new WafFieldValue(field, value, WafTargetScope.Body)]);
        }

        [Fact]
        public async Task TheInstalledCaseArchiveJsonExceptionExemptsOnlyTheBracesSignatureOnTheJsonFieldOfTheCaseRouteAsync()
        {
            await using var dbContext = fx.GetDbContext();

            var signatures = await dbContext.GetTable<WafSignature>().Where(w => w.Active == 1).ToListAsync();
            var exceptions = await dbContext.GetTable<WafException>().Where(w => w.Active == 1).ToListAsync();

            var installed = exceptions.Single(s => s.Name == "Case archive json");
            installed.WafSignatureId.Should().Be(signatures.Single(s => s.Name == "OWASP-SSTI-BRACES").Id);

            var inspector = InspectorFor(signatures, exceptions);
            const string braces = "{\"hold\":{\"legs\":[{}]}}";

            inspector.Inspect(Request("/api/Case", "$.json", braces)).Blocked.Should().BeFalse();
            inspector.Inspect(Request("/api/Case", "$.note", braces)).Blocked.Should().BeTrue();
            inspector.Inspect(Request("/api/CaseNote", "$.json", braces)).Blocked.Should().BeTrue();
            inspector.Inspect(Request("/api/Case", "$.json", "<script>alert(1)</script>")).Blocked.Should().BeTrue();
        }
    }
}
