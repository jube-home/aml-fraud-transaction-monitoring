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
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Test.DefaultTemplates.Provision.Support;
using Jube.Test.Infrastructure.DatabaseFixture;
using Xunit;

namespace Jube.Test.DefaultTemplates.Provision
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class DefaultProvisionTamperingTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private DefaultProvisionScenario scenario = null!;

        public async Task InitializeAsync()
        {
            scenario = await DefaultProvisionScenario.CreateAsync(fx);
        }

        public async Task DisposeAsync()
        {
            await scenario.DisposeAsync();
        }

        [Fact]
        public async Task EveryIdentityAndAuditFieldOfACopyAndOfTheLatchIsServerAssignedAsync()
        {
            var before = DateTime.UtcNow.AddMinutes(-1);

            await using (var dbContext = fx.GetDbContext())
            {
                await (await scenario.ServiceAsync(dbContext, scenario.A.User)).ProvisionAsync(1);
            }

            var after = DateTime.UtcNow.AddMinutes(1);
            var copies = await scenario.CopiesAsync(scenario.A.TenantId);

            copies.Should().HaveCount(scenario.Templates.Count);

            foreach (var copy in copies)
            {
                copy.TenantRegistryId.Should().Be(scenario.A.TenantId);
                copy.CreatedUser.Should().Be(scenario.A.User);
                copy.CreatedDate.Should().NotBeNull().And.BeOnOrAfter(before).And.BeOnOrBefore(after);
                copy.Version.Should().Be(1);
                copy.Deleted.GetValueOrDefault().Should().Be(0);
                copy.ImportId.Should().BeNull();
                copy.Guid.Should().NotBe(Guid.Empty);
                scenario.Templates.Select(s => s.Guid).Should().NotContain(copy.Guid);
                scenario.Templates.Select(s => (Guid?)s.Guid).Should().Contain(copy.DefaultTemplateGuid);
            }

            copies.Select(s => s.Guid).Should().OnlyHaveUniqueItems();

            var latch = await scenario.LatchAsync(scenario.A.TenantId);

            latch.Should().NotBeNull();
            latch!.TenantRegistryId.Should().Be(scenario.A.TenantId);
            latch.ProvisionedUser.Should().Be(scenario.A.User);
            latch.CreatedUser.Should().Be(scenario.A.User);
            latch.ProvisionedDate.Should().BeOnOrAfter(before).And.BeOnOrBefore(after);
            latch.Guid.Should().NotBe(Guid.Empty);
        }

        [Fact]
        public async Task AForgedTemplateMarkerInAnotherTenantIsNeitherAdoptedNorTouchedByAResetAsync()
        {
            await using (var dbContext = fx.GetDbContext())
            {
                await (await scenario.ServiceAsync(dbContext, scenario.A.User)).ProvisionAsync(1);
            }

            var forgedGuid = Guid.NewGuid();
            var forgedName = scenario.NamePrefix + "Forged";
            var original = await scenario.CopyOfAsync(scenario.A.TenantId, scenario.Alpha);

            await scenario.ExecuteAsync("""
                                        INSERT INTO "VisualisationRegistry" ("Name", "CreatedUser", "Active", "Locked", "CreatedDate", "Deleted",
                                            "TenantRegistryId", "Columns", "ColumnWidth", "RowHeight", "Version", "Guid", "ContextKindId",
                                            "Description", "DefaultTemplateGuid", "ShowInDirectory")
                                        SELECT @name, 'forger', "Active", "Locked", "CreatedDate", 0, @tenant, "Columns", "ColumnWidth",
                                            "RowHeight", "Version", @guid, "ContextKindId", "Description", "DefaultTemplateGuid", "ShowInDirectory"
                                        FROM "VisualisationRegistry" WHERE "Id" = @id
                                        """, ("name", forgedName), ("tenant", scenario.B.TenantId),
                ("guid", forgedGuid), ("id", original.Id));

            await using (var dbContext = fx.GetDbContext())
            {
                await (await scenario.ServiceAsync(dbContext, scenario.A.User)).ResetAsync(1);
            }

            var forged = (await scenario.CopiesAsync(scenario.B.TenantId, includeDeleted: true))
                .Single(s => s.Guid == forgedGuid);

            forged.Name.Should().Be(forgedName);
            forged.CreatedUser.Should().Be("forger");
            forged.Deleted.GetValueOrDefault().Should().Be(0);
            forged.UpdatedUser.Should().BeNull();
            (await scenario.LatchAsync(scenario.B.TenantId)).Should().BeNull();
            (await scenario.CopiesAsync(scenario.A.TenantId)).Should().NotContain(c => c.Guid == forgedGuid);
        }
    }
}