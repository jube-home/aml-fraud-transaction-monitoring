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

using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Poco;
using Jube.Data.Seeding;
using Jube.Service.Query.AskJoobyRunMonitor;
using Jube.Process.Guard;
using Jube.Service.Process.Library;
using Jube.Service.Process.Tools;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using LinqToDB.Data;
using Xunit;

namespace Jube.Test.AskJooby.Golden
{
    [Trait("Category", "AskJooby")]
    [Collection("Database")]
    public sealed class SeededConversationTests(DatabaseFixture fx)
    {
        private static readonly IStringLocalizerFactory localizers =
            new ResourceManagerStringLocalizerFactory(Options.Create(new LocalizationOptions()),
                NullLoggerFactory.Instance);

        private const string Delimiter = "\"\"\"\"\"\"";
        private static readonly string[] seededUsers = ["Administrator", "Reviewer", "Supervisor", "Analyst"];

        private static IEnumerable<string> MigrationSql()
        {
            var directory = Path.Combine(GoldenCorpus.RepositoryRoot(), "Jube.Migrations", "Branches", "DemonstrationSeed");

            foreach (var file in Directory.GetFiles(directory, "SeedAskJoobyConversations*.cs").Order())
            {
                var parts = File.ReadAllText(file).Split(Delimiter);

                for (var i = 1; i < parts.Length; i += 2)
                {
                    yield return parts[i];
                }
            }
        }

        private async Task<List<AskJoobySeedProvenance>> SeedsAsync()
        {
            await using var db = fx.GetDbContext();

            return await db.AskJoobySeedProvenance.Where(w => w.Deleted == 0).OrderBy(o => o.Id).ToListAsync();
        }

        [Fact]
        public async Task EverySeededConversationRecordsItsModeAndCorpusBuildAndBelongsToTheDemonstrationTenantAsync()
        {
            var seeds = await SeedsAsync();

            seeds.Should().NotBeEmpty("the seed migrations place conversations in the demonstration tenant");

            await using var db = fx.GetDbContext();

            foreach (var seed in seeds)
            {
                seed.ModeId.Should().BeInRange(1, 3, seed.SeedKey);
                seed.RagBuild.Should().StartWith("rag-", seed.SeedKey);
                seed.Area.Should().NotBeNullOrWhiteSpace(seed.SeedKey);

                var conversation = await db.AskJoobyConversation.FirstAsync(f => f.Id == seed.AskJoobyConversationId);

                conversation.TenantRegistryId.Should().Be(seed.TenantRegistryId, seed.SeedKey);
                seededUsers.Should().Contain(conversation.CreatedUser, seed.SeedKey);
                conversation.Deleted.GetValueOrDefault().Should().Be(0, seed.SeedKey);

                if (seed.ModeId == 3)
                {
                    seed.Note.Should().Contain("Scripted", seed.SeedKey, "a scripted seed says so");
                }

                if (seed.ModeId == 1)
                {
                    seed.Note.Should().Contain("Live", seed.SeedKey, "a live seed says so");
                    seed.Note.Should().NotContain("Scripted", seed.SeedKey, "a live seed is never described as scripted");
                }
            }
        }

        [Fact]
        public async Task EverySeededConversationHasAPromptAnAnswerAndATurnTheRunsMonitorCanRenderAsync()
        {
            var seeds = await SeedsAsync();
            await using var db = fx.GetDbContext();

            foreach (var seed in seeds)
            {
                var messages = await db.AskJoobyMessage.Where(w => w.AskJoobyConversationId == seed.AskJoobyConversationId)
                    .OrderBy(o => o.Id).ToListAsync();

                messages.Should().NotBeEmpty(seed.SeedKey);
                messages.Should().Contain(c => c.RoleId == 1 && !string.IsNullOrEmpty(c.Content), seed.SeedKey);
                messages.Should().Contain(c => c.RoleId == 2 && !string.IsNullOrEmpty(c.Content), seed.SeedKey);

                var root = await db.AskJoobyRun.FirstAsync(f =>
                    f.AskJoobyConversationId == seed.AskJoobyConversationId && f.ParentAskJoobyRunId == null);

                root.TenantRegistryId.Should().Be(seed.TenantRegistryId, seed.SeedKey);
                root.StopReasonId.Should().NotBeNull(seed.SeedKey);

                var service = await AskJoobyRunMonitorService.CreateAsync(db, "Administrator", TestLog.NoOp, localizers,
                    audit: TestLog.NoOp);

                var detail = await service.GetAsync(root.Id);

                detail.Should().NotBeNull(seed.SeedKey);
                detail.Summary.RootRunId.Should().Be(root.Id, seed.SeedKey);
            }
        }

        [Fact]
        public async Task TheSeedMigrationsCanBeAppliedAgainWithoutAddingAnythingAsync()
        {
            var before = await CountsAsync();
            var statements = MigrationSql().Where(w => !w.Contains("$supersede$")).ToList();

            statements.Should().NotBeEmpty();

            await using var db = fx.GetApplicationDbContext();

            await db.ExecuteAsync(SeedAnchors.Sql);

            foreach (var statement in statements)
            {
                await db.ExecuteAsync(statement);
            }

            (await CountsAsync()).Should().Be(before, "a seed finds the conversation it already placed and does nothing");
        }

        [Fact]
        public void NoSeedMigrationHardWritesAnEmailOrASecretAndEveryOneIsRetainedNotErased()
        {
            foreach (var statement in MigrationSql())
            {
                Regex.IsMatch(statement, "[A-Za-z0-9._%+-]+@(?!example\\.(invalid|com|org))[A-Za-z0-9.-]+\\.[a-z]{2,}")
                    .Should().BeFalse("a seed carries no real address");
                statement.Should().NotContainEquivalentOf("password=").And.NotContain("Bearer ");
                statement.Should().NotContain("DELETE FROM", "the application role has no DELETE");
            }
        }

        [Fact]
        public async Task TheHealthReviewSeederLinksBothSeededRunsToTheirProcessInstancesAndCanBeRunAgainAsync()
        {
            await using var admin = fx.GetDbContext();

            var tenant = await admin.ExecuteAsync<int?>("""
                select m."TenantRegistryId" from "EntityAnalysisModel" m
                where m."Guid" = '90c425fd-101a-420b-91d1-cb7a24a969cc'::uuid and coalesce(m."Deleted", 0) = 0
                """);

            tenant.Should().NotBeNull("the seed anchors resolve the example model's tenant on every database; none was found, so the seed was not applied");

            await new ProcessLibraryInstaller(admin, new ProcessDefinitionGuard(tools: ProcessToolRegistry.Default),
                TestLog.NoOp).InstallTenantAsync(tenant!.Value);

            var defined = await admin.ProcessDefinition.AnyAsync(a => a.DefinitionKey == "platform-health-review");
            var cases = await admin.Case.CountAsync(c => c.CaseKeyValue == AskJoobyHealthReviewSeeder.WaitingCase
                                                         || c.CaseKeyValue == AskJoobyHealthReviewSeeder.CompletedCase);

            defined.Should().BeTrue("the process library installer installs the platform health review definition for the tenant");
            cases.Should().Be(2, "the smoke seed creates the two cases the health review runs are linked to on every database");

            await using var db = fx.GetApplicationDbContext();

            await new AskJoobyHealthReviewSeeder(db).SeedAsync();
            await new AskJoobyHealthReviewSeeder(db).SeedAsync();

            var instances = await admin.ProcessInstance
                .Where(w => w.DedupKey == AskJoobyHealthReviewSeeder.WaitingDedupKey
                            || w.DedupKey == AskJoobyHealthReviewSeeder.CompletedDedupKey).ToListAsync();

            instances.Should().HaveCount(2, "running the seeder again adds nothing");
            instances.Single(s => s.DedupKey == AskJoobyHealthReviewSeeder.WaitingDedupKey).StateId.Should().Be(1);
            instances.Single(s => s.DedupKey == AskJoobyHealthReviewSeeder.WaitingDedupKey).WaitingOnName.Should().NotBeNullOrEmpty();
            instances.Single(s => s.DedupKey == AskJoobyHealthReviewSeeder.CompletedDedupKey).StateId.Should().Be(2);

            foreach (var instance in instances)
            {
                var linked = await admin.AskJoobyRun.CountAsync(c => c.ProcessInstanceId == instance.Id);

                linked.Should().Be(1, "the governed run of the agent step points back at its process instance");
            }
        }

        private async Task<(int Conversations, int Messages, int Runs, int Provenance)> CountsAsync()
        {
            await using var db = fx.GetDbContext();

            return (await db.AskJoobyConversation.CountAsync(), await db.AskJoobyMessage.CountAsync(),
                await db.AskJoobyRun.CountAsync(), await db.AskJoobySeedProvenance.CountAsync());
        }
    }
}
