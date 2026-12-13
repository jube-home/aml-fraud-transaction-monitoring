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

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using FluentAssertions;
using FluentMigrator;
using Jube.Data.Naming;
using Jube.Data.Poco;
using Jube.Data.Seeding;
using Jube.Migrations.Branches.VueVapor;
using Jube.Migrations.Branches.VueVapor.Helpers.TokenNames;
using Jube.Migrations.Branches.VueVapor.Helpers.TokenNames.Models;
using Jube.Test.Infrastructure.DatabaseFixture;
using Jube.Test.RuleParser;
using Jube.Test.Security.PenTest;
using LinqToDB;
using LinqToDB.Async;
using Newtonsoft.Json.Linq;
using Xunit;

namespace Jube.Test.Migrations
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class StoredTokenNameDataTests(DatabaseFixture fx)
    {
        private async Task<int> ModelAsync(Data.Context.DbContext db)
        {
            var tenantRegistryId = await db.UserInTenant.Where(w => w.User == fx.Seed.UserWithPermission)
                .Select(s => s.TenantRegistryId).FirstAsync();

            return await db.InsertWithInt32IdentityAsync(new EntityAnalysisModel
            {
                Name = $"{DatabaseFixture.Prefix}Escape{Guid.NewGuid():N}"[..40],
                Guid = Guid.NewGuid(),
                TenantRegistryId = tenantRegistryId,
                Active = 1,
                Locked = 0,
                Deleted = 0,
                Version = 1,
                CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            });
        }

        private static Task<int> TagAsync(Data.Context.DbContext db, int modelId, string name, byte deleted = 0)
        {
            return db.InsertWithInt32IdentityAsync(new EntityAnalysisModelTag
            {
                EntityAnalysisModelId = modelId,
                Name = name,
                Guid = Guid.NewGuid(),
                Active = 1,
                Locked = 0,
                Deleted = deleted,
                Version = 1,
                CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            });
        }

        private static async Task<string> TagNameAsync(Data.Context.DbContext db, int id)
        {
            return (await db.GetTable<EntityAnalysisModelTag>().FirstAsync(w => w.Id == id)).Name;
        }

        private static void Apply(Data.Context.DbContext db)
        {
            StoredTokenNameData.Apply(db.OpenDbConnection(), db.Transaction, _ => { });
        }

        private static Task<int> ParameterAsync(Data.Context.DbContext db, int registryId, string name)
        {
            return db.InsertWithInt32IdentityAsync(new VisualisationRegistryParameter
            {
                VisualisationRegistryId = registryId,
                Name = name,
                Guid = Guid.NewGuid(),
                Active = 1,
                Locked = 0,
                Deleted = 0,
                Version = 1,
                DataTypeId = 1,
                CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            });
        }

        [Fact]
        public async Task AReferenceIsStoredAsTheTokenTheSharedFixtureGivesItAsync()
        {
            await using var db = fx.GetDbContext();
            await db.BeginTransactionAsync();

            var path = Path.Combine(BuilderOperatorCatalogueSnapshotTests.VueTestsDirectory(), "..", "..", "naming",
                "__tests__", "tokenNameFixture.json");

            var cases = ((JArray)JObject.Parse(await File.ReadAllTextAsync(path))["cases"]!)
                .Select(c => c.Value<string>("input")!)
                .Where(input => input.Length > 0 && !input.Contains('\0')).Distinct().ToList();

            cases.Should().NotBeEmpty();

            var modelId = await ModelAsync(db);
            var model = await db.EntityAnalysisModel.FirstAsync(w => w.Id == modelId);
            var ids = new Dictionary<string, int>();

            foreach (var input in cases)
            {
                ids[input] = await db.InsertWithInt32IdentityAsync(new EntityAnalysisModelOverride
                {
                    EntityAnalysisModelGuid = model.Guid,
                    OverrideKey = input,
                    OverrideKeyValue = "v",
                    Guid = Guid.NewGuid(),
                    InheritedId = 0,
                    Deleted = 0,
                    Version = 1,
                    CreatedDate = DateTime.UtcNow,
                    CreatedUser = DatabaseFixture.Prefix
                });
            }

            Apply(db);

            foreach (var (input, id) in ids)
            {
                var stored = (await db.GetTable<EntityAnalysisModelOverride>().FirstAsync(w => w.Id == id)).OverrideKey;
                var token = TokenName.Escape(input);

                stored.Should().Be(token.Length == 0 ? input : token, $"input '{input}'");
            }

            await db.RollbackTransactionAsync();
        }

        [Fact]
        public async Task ANameIsStoredAsItsTokenAndATokenAlreadyHeldIsLeftAloneAsync()
        {
            await using var db = fx.GetDbContext();
            await db.BeginTransactionAsync();

            var model = await ModelAsync(db);
            var spaced = await TagAsync(db, model, "Txn Amount");
            var hyphenated = await TagAsync(db, model, "Billing-Country");
            var token = await TagAsync(db, model, "Already_Token");
            var leadingDigit = await TagAsync(db, model, "1st");

            Apply(db);

            (await TagNameAsync(db, spaced)).Should().Be("Txn_Amount");
            (await TagNameAsync(db, hyphenated)).Should().Be("Billing_Country");
            (await TagNameAsync(db, token)).Should().Be("Already_Token");
            (await TagNameAsync(db, leadingDigit)).Should().Be("_1st");

            await db.RollbackTransactionAsync();
        }

        [Fact]
        public async Task TwoNamesWithTheSameTokenKeepTheFirstByIdAndTheLaterOnesGetADuplicateSuffixAsync()
        {
            await using var db = fx.GetDbContext();
            await db.BeginTransactionAsync();

            var model = await ModelAsync(db);
            var first = await TagAsync(db, model, "Txn Amount");
            var second = await TagAsync(db, model, "Txn-Amount");
            var third = await TagAsync(db, model, "Txn.Amount");

            Apply(db);

            (await TagNameAsync(db, first)).Should().Be("Txn_Amount");
            (await TagNameAsync(db, second)).Should().Be($"Txn_Amount__dup_{second}_");
            (await TagNameAsync(db, third)).Should().Be($"Txn_Amount__dup_{third}_");

            TokenName.IsToken(await TagNameAsync(db, second)).Should().BeTrue();

            await db.RollbackTransactionAsync();
        }

        [Fact]
        public async Task ANameThatAlreadyIsTheTokenKeepsItAndTheRawNameBeforeItTakesTheSuffixAsync()
        {
            await using var db = fx.GetDbContext();
            await db.BeginTransactionAsync();

            var model = await ModelAsync(db);
            var raw = await TagAsync(db, model, "Txn Amount");
            var token = await TagAsync(db, model, "Txn_Amount");

            Apply(db);

            (await TagNameAsync(db, token)).Should().Be("Txn_Amount");
            (await TagNameAsync(db, raw)).Should().Be($"Txn_Amount__dup_{raw}_");

            await db.RollbackTransactionAsync();
        }

        [Fact]
        public async Task TheSameNameInAnotherModelOrOnASoftDeletedRowIsNotACollisionAsync()
        {
            await using var db = fx.GetDbContext();
            await db.BeginTransactionAsync();

            var model = await ModelAsync(db);
            var other = await ModelAsync(db);
            var live = await TagAsync(db, model, "Txn Amount");
            var elsewhere = await TagAsync(db, other, "Txn Amount");
            var deleted = await TagAsync(db, model, "Txn-Amount", 1);

            Apply(db);

            (await TagNameAsync(db, live)).Should().Be("Txn_Amount");
            (await TagNameAsync(db, elsewhere)).Should().Be("Txn_Amount");
            (await TagNameAsync(db, deleted)).Should().Be("Txn_Amount");

            await db.RollbackTransactionAsync();
        }

        [Fact]
        public async Task ASecondRunChangesNothingAsync()
        {
            await using var db = fx.GetDbContext();
            await db.BeginTransactionAsync();

            var model = await ModelAsync(db);
            var ids = new List<int>
            {
                await TagAsync(db, model, "Txn Amount"),
                await TagAsync(db, model, "Txn-Amount"),
                await TagAsync(db, model, "Txn_Amount"),
                await TagAsync(db, model, "Clé de recherche")
            };

            Apply(db);

            var after = new List<string>();

            foreach (var id in ids)
            {
                after.Add(await TagNameAsync(db, id));
            }

            Apply(db);

            var again = new List<string>();

            foreach (var id in ids)
            {
                again.Add(await TagNameAsync(db, id));
            }

            again.Should().Equal(after);

            var plan = StoredNamePlanner.Plan(
                [.. after.Select((name, index) => new StoredNameRow(ids[index], model, name, true))], false, null);

            plan.Should().BeEmpty();

            await db.RollbackTransactionAsync();
        }

        [Fact]
        public async Task ANameWhoseTokenCollidesIgnoringCaseUnderAUniqueIndexIsSuffixedSoTheIndexHoldsAsync()
        {
            await using var db = fx.GetDbContext();
            await db.BeginTransactionAsync();

            var tenantRegistryId = await db.UserInTenant.Where(w => w.User == fx.Seed.UserWithPermission)
                .Select(s => s.TenantRegistryId).FirstAsync();

            var registry = await db.InsertWithInt32IdentityAsync(new VisualisationRegistry
            {
                Name = $"{DatabaseFixture.Prefix}Esc{Guid.NewGuid():N}"[..30],
                TenantRegistryId = tenantRegistryId,
                Guid = Guid.NewGuid(),
                Active = 1,
                Locked = 0,
                Deleted = 0,
                Version = 1,
                CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            });

            var token = await ParameterAsync(db, registry, "from_date");
            var raw = await ParameterAsync(db, registry, "From Date");
            var other = await ParameterAsync(db, registry, "To Date");

            // ReSharper disable once AccessToDisposedClosure
            var act = () => Apply(db);

            act.Should().NotThrow();

            var names = await db.GetTable<VisualisationRegistryParameter>()
                .Where(w => w.VisualisationRegistryId == registry).ToDictionaryAsync(k => k.Id, v => v.Name);

            names[token].Should().Be("from_date");
            names[raw].Should().Be($"From_Date__dup_{raw}_");
            names[other].Should().Be("To_Date");

            await db.RollbackTransactionAsync();
        }

        [Fact]
        public async Task TheFieldsThatNameAnotherNameAreStoredAsTokensAndRuleCodeIsNotTouchedAsync()
        {
            await using var db = fx.GetDbContext();
            await db.BeginTransactionAsync();

            var model = await ModelAsync(db);

            var counter = await db.InsertWithInt32IdentityAsync(new EntityAnalysisModelTtlCounter
            {
                EntityAnalysisModelId = model,
                Name = "Debit Count",
                TtlCounterDataName = "Account Id",
                TtlCounterDataValue = "Txn-Amount",
                Guid = Guid.NewGuid(),
                Active = 1,
                Locked = 0,
                Deleted = 0,
                Version = 1,
                CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            });

            var rule = await db.InsertWithInt32IdentityAsync(new EntityAnalysisModelGatewayRule
            {
                EntityAnalysisModelId = model,
                Name = "Rule With Spaces",
                CoderRuleScript = "Return = Payload.Txn Amount > 0",
                BuilderRuleScript = "Payload.Txn Amount",
                Guid = Guid.NewGuid(),
                Active = 1,
                Deleted = 0,
                Version = 1,
                CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            });

            Apply(db);

            var stored = await db.GetTable<EntityAnalysisModelTtlCounter>().FirstAsync(w => w.Id == counter);

            stored.Name.Should().Be("Debit_Count");
            stored.TtlCounterDataName.Should().Be("Account_Id");
            stored.TtlCounterDataValue.Should().Be("Txn_Amount");

            var gateway = await db.GetTable<EntityAnalysisModelGatewayRule>().FirstAsync(w => w.Id == rule);

            gateway.Name.Should().Be("Rule With Spaces");
            gateway.CoderRuleScript.Should().Be("Return = Payload.Txn Amount > 0");
            gateway.BuilderRuleScript.Should().Be("Payload.Txn Amount");

            await db.RollbackTransactionAsync();
        }

        [Theory]
        [InlineData("Large Cash Rule", "Large_Cash_Rule")]
        [InlineData(" Large-Cash Rule ", "Large_Cash_Rule")]
        [InlineData("Large_Cash_Rule", "Large_Cash_Rule")]
        [InlineData("1st Rule", "_1st_Rule")]
        public async Task TheActivationRuleNameOfAnOverrideIsStoredAsTheTokenOfTheRuleAsync(string input,
            string expected)
        {
            await using var db = fx.GetDbContext();
            await db.BeginTransactionAsync();

            var modelId = await ModelAsync(db);
            var model = await db.EntityAnalysisModel.FirstAsync(w => w.Id == modelId);

            var id = await db.InsertWithInt32IdentityAsync(new EntityAnalysisModelActivationRuleOverride
            {
                EntityAnalysisModelGuid = model.Guid,
                OverrideKey = "Account Id",
                OverrideKeyValue = "v",
                EntityAnalysisModelActivationRuleName = input,
                Guid = Guid.NewGuid(),
                InheritedId = 0,
                Deleted = 0,
                Version = 1,
                CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            });

            Apply(db);

            var stored = await db.GetTable<EntityAnalysisModelActivationRuleOverride>().FirstAsync(w => w.Id == id);

            stored.EntityAnalysisModelActivationRuleName.Should().Be(expected);
            stored.OverrideKey.Should().Be("Account_Id");

            await db.RollbackTransactionAsync();
        }

        [Fact]
        public async Task TheSeededGatewayRuleOfTheExampleModelIsRenamedAndNoOtherModelIsTouchedAsync()
        {
            await using var db = fx.GetDbContext();
            await db.BeginTransactionAsync();

            var example =
                await db.EntityAnalysisModel.FirstAsync(w => w.Guid == Guid.Parse(SeedAnchors.ExampleModelGuid));
            var rules = db.GetTable<EntityAnalysisModelGatewayRule>()
                .Where(w => w.EntityAnalysisModelId == example.Id && (w.Deleted == 0 || w.Deleted == null)
                                                                  && (w.Name == StoredTokenNameData.GatewayRuleName
                                                                      || w.Name == StoredTokenNameData
                                                                          .GatewayRuleOldName));

            var seeded = await rules.OrderBy(o => o.Id).FirstAsync();

            await db.GetTable<EntityAnalysisModelGatewayRule>().Where(w => w.Id == seeded.Id)
                .Set(s => s.Name, StoredTokenNameData.GatewayRuleOldName).UpdateAsync();

            var otherModel = await ModelAsync(db);

            var elsewhere = await db.InsertWithInt32IdentityAsync(new EntityAnalysisModelGatewayRule
            {
                EntityAnalysisModelId = otherModel,
                Name = StoredTokenNameData.GatewayRuleOldName,
                Guid = Guid.NewGuid(),
                Active = 1,
                Deleted = 0,
                Version = 1,
                CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            });

            Apply(db);

            (await rules.ToListAsync()).Should().ContainSingle().Which.Name.Should()
                .Be(StoredTokenNameData.GatewayRuleName);

            (await db.GetTable<EntityAnalysisModelGatewayRule>().FirstAsync(w => w.Id == elsewhere)).Name.Should()
                .Be(StoredTokenNameData.GatewayRuleOldName);

            await db.RollbackTransactionAsync();
        }

        [Fact]
        public void TheDatabaseMigrationThatStoresTheNamesRunsBeforeTheSeedLooksTheGatewayRuleUp()
        {
            var source = File.ReadAllText(Path.Combine(PenTestPaths.RepositoryRoot, "Jube.Migrations", "Branches",
                "VueVapor", "DatabaseMigration.cs"));

            source.Should().Contain("StoredTokenNameData.EscapeStoredNames(this);");
            typeof(DatabaseMigration).GetCustomAttribute<MigrationAttribute>()!.Version.Should()
                .BeLessThan(typeof(SeedDemonstration).GetCustomAttribute<MigrationAttribute>()!.Version);
        }

        [Fact]
        public void TheSeedsAndTheMigrationAgreeOnTheGatewayRuleName()
        {
            JArray.Parse(ExampleModelDefinition.Json)
                .Where(e => (string?)e["t"] == "EntityAnalysisModelGatewayRule")
                .Select(e => (string?)e["k"]).Should().Contain(StoredTokenNameData.GatewayRuleName);

            TokenName.IsToken(StoredTokenNameData.GatewayRuleName).Should().BeTrue();
            TokenName.IsToken(StoredTokenNameData.GatewayRuleOldName).Should().BeFalse();
        }

        [Fact]
        public async Task NoInlineScriptAttachedToAModelOfTheSeededDatabaseHasAPropertyWhoseArchiveKeyWouldChangeAsync()
        {
            await using var db = fx.GetDbContext();

            var scripts = await db.GetTable<EntityAnalysisInlineScript>().Where(w => w.Code != null)
                .Select(s => new { s.Name, s.Code, s.LanguageId }).ToListAsync();

            scripts.Should().NotBeEmpty();

            foreach (var script in scripts)
            {
                InlineScriptPropertyNames.ThatAreNotTokens(script.Code, script.LanguageId == 2)
                    .Should().BeEmpty($"script '{script.Name}'");
            }
        }

        [Fact]
        public async Task
            TheReportCountsThePropertiesOfAnAttachedInlineScriptWhoseArchiveKeyWouldChangeAndWritesNothingAsync()
        {
            await using var db = fx.GetDbContext();
            await db.BeginTransactionAsync();

            var modelId = await ModelAsync(db);

            var scriptId = await db.InsertWithInt32IdentityAsync(new EntityAnalysisInlineScript
            {
                Name = $"{DatabaseFixture.Prefix}Script{Guid.NewGuid():N}"[..40],
                Code =
                    "public class Example { public string A\u203Fa { get; set; } public string B\u203Fb { get; set; } public string Fine { get; set; } }",
                LanguageId = 2
            });

            await db.InsertWithInt32IdentityAsync(new EntityAnalysisModelInlineScript
            {
                EntityAnalysisModelId = modelId,
                EntityAnalysisInlineScriptId = scriptId,
                Name = $"{DatabaseFixture.Prefix}Reg{Guid.NewGuid():N}"[..40],
                Guid = Guid.NewGuid(),
                Active = 1,
                Locked = 0,
                Deleted = 0,
                Version = 1,
                CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            });

            var announced = new List<string>();

            StoredTokenNameData.ReportInlineScriptPropertyNames(db.OpenDbConnection(), db.Transaction, announced.Add);
            StoredTokenNameData.ReportInlineScriptPropertyNames(db.OpenDbConnection(), db.Transaction, announced.Add);

            announced.Should().HaveCount(2);
            announced.Should().OnlyContain(m =>
                m.Contains("2 public properties in 1 inline scripts") && !m.Contains("A\u203Fa"));
            (await db.GetTable<EntityAnalysisInlineScript>().FirstAsync(w => w.Id == scriptId)).Code
                .Should().Contain("A\u203Fa");

            await db.RollbackTransactionAsync();
        }
    }
}