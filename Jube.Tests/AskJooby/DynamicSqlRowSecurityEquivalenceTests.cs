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
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Data.Reporting;
using Jube.Service.DynamicSql;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using LinqToDB.Data;
using PocoCase = Jube.Data.Poco.Case;
using Xunit;

namespace Jube.Test.AskJooby
{
    [Trait("Category", "AskJooby")]
    [Collection("Database")]
    public sealed class DynamicSqlRowSecurityEquivalenceTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private static readonly string[] roleTables =
        [
            "EntityAnalysisModelRole", "CaseWorkflowRole", "CaseWorkflowStatusRole", "VisualisationRegistryRole"
        ];

        private static HashSet<string>? tablesWithId;

        private readonly List<long> archiveIds = [];
        private readonly List<Guid> archiveGuids = [];
        private readonly List<int> caseIds = [];
        private readonly List<long> graphNodeIds = [];
        private readonly List<Guid> modelGuids = [];
        private readonly List<int> modelIds = [];
        private readonly List<int> roleIds = [];
        private readonly List<int> tenantIds = [];
        private readonly List<string> users = [];
        private readonly List<Guid> workflowGuids = [];
        private readonly List<Guid> statusGuids = [];
        private readonly List<int> workflowIds = [];
        private readonly List<int> statusIds = [];

        public Task InitializeAsync()
        {
            return Task.CompletedTask;
        }

        public async Task DisposeAsync()
        {
            await using var db = fx.GetDbContext();

            await db.GetTable<ArchiveKey>().Where(w => archiveGuids.Contains(w.EntityAnalysisModelInstanceEntryGuid))
                .DeleteAsync();
            await db.GetTable<Archive>().Where(w => archiveIds.Contains(w.Id)).DeleteAsync();
            await db.GetTable<CaseEvent>().Where(w => caseIds.Contains(w.CaseId ?? 0)).DeleteAsync();
            await db.CaseNote.Where(w => caseIds.Contains(w.CaseId ?? 0)).DeleteAsync();
            await db.Case.Where(w => caseIds.Contains(w.Id)).DeleteAsync();
            await db.GetTable<GraphNode>().Where(w => graphNodeIds.Contains(w.Id)).DeleteAsync();
            await db.GetTable<CaseWorkflowStatusRole>().Where(w => statusGuids.Contains(w.CaseWorkflowStatusGuid))
                .DeleteAsync();
            await db.GetTable<CaseWorkflowRole>().Where(w => workflowGuids.Contains(w.CaseWorkflowGuid)).DeleteAsync();
            await db.CaseWorkflowStatus.Where(w => statusIds.Contains(w.Id)).DeleteAsync();
            await db.CaseWorkflow.Where(w => workflowIds.Contains(w.Id)).DeleteAsync();
            await db.EntityAnalysisModelRole.Where(w => modelGuids.Contains(w.EntityAnalysisModelGuid)).DeleteAsync();
            await db.EntityAnalysisModel.Where(w => modelIds.Contains(w.Id)).DeleteAsync();
            await db.UserInTenant.Where(w => users.Contains(w.User)).DeleteAsync();
            await db.UserRegistry.Where(w => users.Contains(w.Name)).DeleteAsync();
            await db.RoleRegistry.Where(w => roleIds.Contains(w.Id)).DeleteAsync();
            await db.TenantRegistry.Where(w => tenantIds.Contains(w.Id)).DeleteAsync();
        }

        private static string Cap(string value, int length)
        {
            return value.Length <= length ? value : value[..length];
        }

        private static string NewTemplate(string table, string user)
        {
            return DynamicSqlTableAccess.BuildAllowedTables(user, _ => true)[table];
        }

        private static string OldTemplate(string table, string user)
        {
            return DynamicSqlRowSecurityFrozenTemplates.Previous[table]
                .Replace("{{ESCAPED_USER}}", PostgresSqlValidator.EscapeStringLiteral(user));
        }

        private static string NewTenantTemplate(string table, int tenantId)
        {
            return DynamicSqlTableAccess.BuildTenantAllowedTables(tenantId)[table];
        }

        private static string OldTenantTemplate(string table, int tenantId)
        {
            var members = "IN (SELECT jm.\"User\" FROM \"UserInTenant\" jm WHERE jm.\"TenantRegistryId\" = " +
                          tenantId.ToString(CultureInfo.InvariantCulture) + ")";

            return DynamicSqlRowSecurityFrozenTemplates.Previous[table].Replace("= {{ESCAPED_USER}}", members);
        }

        private static async Task<string> KeysAsync(DbContext db, string table, string template)
        {
            tablesWithId ??= (await db.QueryToListAsync<string>(
                "SELECT table_name::text FROM information_schema.columns WHERE table_schema = current_schema() " +
                "AND column_name = 'Id'", CancellationToken.None)).ToHashSet(StringComparer.Ordinal);

            var sql = tablesWithId.Contains(table)
                ? $"SELECT count(*)::text || '|' || coalesce(md5(string_agg(q.\"Id\"::text, ',' ORDER BY q.\"Id\")), 'empty') FROM ({template}) q"
                : $"SELECT count(*)::text || '|' || coalesce(md5(string_agg(md5(q::text), ',' ORDER BY md5(q::text))), 'empty') FROM ({template}) q";

            return (await db.QueryToListAsync<string>(sql, CancellationToken.None)).Single();
        }

        private static Task<List<long>> IdsAsync(DbContext db, string template)
        {
            return db.QueryToListAsync<long>($"SELECT q.\"Id\"::bigint FROM ({template}) q ORDER BY 1",
                CancellationToken.None);
        }

        [Fact]
        public void EveryConvertedTableIsStillRegisteredAndItsTemplateNoLongerCorrelatesAnyRoleCheckToTheLargeTable()
        {
            DynamicSqlRowSecurityFrozenTemplates.Previous.Count.Should().BeGreaterThan(50);

            foreach (var table in DynamicSqlRowSecurityFrozenTemplates.Previous.Keys)
            {
                DynamicSqlTableAccess.RegisteredTables.Should().Contain(table);

                var template = NewTemplate(table, "someone");

                template.Should().NotBe(OldTemplate(table, "someone"), $"{table} was converted");
                template.Should().Contain("ANY (ARRAY(SELECT", $"{table} filters by an uncorrelated scope");
                template.Should().NotContain("MATERIALIZED", $"{table} must not materialise a secured table");
                template.Should().NotContain("OFFSET", $"{table} must not carry a planner fence");
                template.Should().NotContain("{{", $"{table} must have no unresolved token");

                foreach (var roleTable in roleTables)
                {
                    Regex.IsMatch(template, "\"" + roleTable + "\"\\.\"\\w+\" = t\\d").Should().BeFalse(
                        $"{table}: a {roleTable} check that references a joined alias of the large table is a " +
                        "correlated predicate and is what produced the one row estimates");
                }
            }
        }

        [Fact]
        public void TheTenantVariantStillReplacesEveryUserComparisonOfEveryConvertedTemplateWithAMembershipList()
        {
            foreach (var table in DynamicSqlRowSecurityFrozenTemplates.Previous.Keys)
            {
                var template = NewTenantTemplate(table, 7);

                template.Should().NotContain("{{", $"{table} tenant variant has an unresolved token");
                template.Should().NotContain("= '", $"{table} tenant variant must not compare to a single user");
                template.Should().Contain("IN (SELECT jm.\"User\" FROM \"UserInTenant\" jm WHERE " +
                                          "jm.\"TenantRegistryId\" = 7)", $"{table} tenant variant");
            }
        }

        [Fact]
        public async Task OldAndNewReturnIdenticalKeysForEveryExistingUserAndTenantInTheDatabaseAsync()
        {
            await using var db = fx.GetDbContext();

            var names = await db.UserRegistry.Select(s => s.Name).ToListAsync();
            names.Add("nobody" + Guid.NewGuid().ToString("N"));
            names.Add("O'Brien\"; DROP TABLE \"Case\";--");

            var tenantsWithMembers = await db.UserInTenant.Select(s => s.TenantRegistryId).Distinct().ToListAsync();
            var tenantsWithout = await db.TenantRegistry.Where(w => !tenantsWithMembers.Contains(w.Id))
                .OrderBy(o => o.Id).Take(3).Select(s => s.Id).ToListAsync();

            foreach (var table in DynamicSqlRowSecurityFrozenTemplates.Previous.Keys.OrderBy(o => o,
                         StringComparer.Ordinal))
            {
                foreach (var name in names)
                {
                    (await KeysAsync(db, table, NewTemplate(table, name))).Should()
                        .Be(await KeysAsync(db, table, OldTemplate(table, name)), $"{table} for user {name}");
                }

                foreach (var tenantId in tenantsWithMembers.Concat(tenantsWithout))
                {
                    (await KeysAsync(db, table, NewTenantTemplate(table, tenantId))).Should()
                        .Be(await KeysAsync(db, table, OldTenantTemplate(table, tenantId)),
                            $"{table} for the members of tenant {tenantId}");
                }
            }
        }

        private async Task<int> InsertTenantAsync(DbContext db, string name, byte deleted = 0)
        {
            var id = await db.InsertWithInt32IdentityAsync(new TenantRegistry
            {
                Name = Cap($"{DatabaseFixture.Prefix}RowSec{name}{Guid.NewGuid():N}", 60), Active = 1, Locked = 0,
                Deleted = deleted, Landlord = 0, Version = 1, CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            });
            tenantIds.Add(id);

            return id;
        }

        private async Task<Guid> InsertRoleAsync(DbContext db, int tenantId, string name)
        {
            var guid = Guid.NewGuid();
            roleIds.Add(await db.InsertWithInt32IdentityAsync(new RoleRegistry
            {
                Guid = guid, Name = Cap($"{DatabaseFixture.Prefix}RowSec{name}{Guid.NewGuid():N}", 60), Active = 1,
                Locked = 0, Deleted = 0, TenantRegistryId = tenantId, Version = 1, CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            }));

            return guid;
        }

        private async Task<string> InsertUserAsync(DbContext db, string name, Guid roleGuid, params int[] inTenants)
        {
            var user = Cap($"{DatabaseFixture.Prefix}RowSec{name}{Guid.NewGuid():N}", 60);
            users.Add(user);

            await db.InsertAsync(new UserRegistry
            {
                Guid = Guid.NewGuid(), RoleRegistryGuid = roleGuid, Name = user,
                Email = $"{user}@example.invalid", Password = "not-used-by-permission-checks", Active = 1,
                PasswordLocked = 0, Deleted = 0, Version = 1, CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            });

            foreach (var tenantId in inTenants)
            {
                await db.InsertAsync(new UserInTenant { User = user, TenantRegistryId = tenantId });
            }

            return user;
        }

        private async Task<(int Id, Guid Guid)> InsertModelAsync(DbContext db, int tenantId, string name,
            byte deleted = 0)
        {
            var guid = Guid.NewGuid();
            var id = await db.InsertWithInt32IdentityAsync(new EntityAnalysisModel
            {
                Guid = guid, Name = Cap($"{DatabaseFixture.Prefix}RowSec{name}{Guid.NewGuid():N}", 40), Active = 1,
                Locked = 0, Deleted = deleted, TenantRegistryId = tenantId
            });
            modelIds.Add(id);
            modelGuids.Add(guid);

            return (id, guid);
        }

        private static Task<int> GrantModelAsync(DbContext db, Guid modelGuid, Guid roleGuid, byte deleted = 0)
        {
            return db.InsertAsync(new EntityAnalysisModelRole
            {
                Guid = Guid.NewGuid(), EntityAnalysisModelGuid = modelGuid, RoleRegistryGuid = roleGuid,
                Deleted = deleted, Version = 1, CreatedDate = DateTime.UtcNow, CreatedUser = DatabaseFixture.Prefix
            });
        }

        private async Task<Guid> InsertWorkflowAsync(DbContext db, int modelId, string name, byte deleted = 0)
        {
            var guid = Guid.NewGuid();
            workflowIds.Add(await db.InsertWithInt32IdentityAsync(new CaseWorkflow
            {
                Name = Cap($"{DatabaseFixture.Prefix}RowSec{name}{Guid.NewGuid():N}", 40), Guid = guid,
                EntityAnalysisModelId = modelId, Active = 1, Locked = 0, Deleted = deleted,
                CreatedUser = DatabaseFixture.Prefix, CreatedDate = DateTime.UtcNow
            }));
            workflowGuids.Add(guid);

            return guid;
        }

        private async Task<Guid> InsertStatusAsync(DbContext db, Guid workflowGuid, string name, byte deleted = 0)
        {
            var workflowId = await db.CaseWorkflow.Where(w => w.Guid == workflowGuid).Select(s => s.Id).FirstAsync();
            var guid = Guid.NewGuid();
            statusIds.Add(await db.InsertWithInt32IdentityAsync(new CaseWorkflowStatus
            {
                Name = Cap($"{DatabaseFixture.Prefix}RowSec{name}{Guid.NewGuid():N}", 40), Guid = guid,
                CaseWorkflowId = workflowId, Active = 1, Locked = 0, Deleted = deleted, Priority = 1,
                CreatedUser = DatabaseFixture.Prefix, CreatedDate = DateTime.UtcNow
            }));
            statusGuids.Add(guid);

            return guid;
        }

        private static Task<int> GrantWorkflowAsync(DbContext db, Guid workflowGuid, Guid roleGuid, byte deleted = 0)
        {
            return db.InsertAsync(new CaseWorkflowRole
            {
                CaseWorkflowGuid = workflowGuid, Guid = Guid.NewGuid(), RoleRegistryGuid = roleGuid,
                CreatedUser = DatabaseFixture.Prefix, CreatedDate = DateTime.UtcNow, Deleted = deleted
            });
        }

        private static Task<int> GrantStatusAsync(DbContext db, Guid statusGuid, Guid roleGuid, byte deleted = 0)
        {
            return db.InsertAsync(new CaseWorkflowStatusRole
            {
                CaseWorkflowStatusGuid = statusGuid, Guid = Guid.NewGuid(), RoleRegistryGuid = roleGuid,
                CreatedUser = DatabaseFixture.Prefix, CreatedDate = DateTime.UtcNow, Deleted = deleted
            });
        }

        private async Task<int> InsertCaseAsync(DbContext db, Guid workflowGuid, Guid statusGuid, string label)
        {
            var id = await db.InsertWithInt32IdentityAsync(new PocoCase
            {
                CaseWorkflowGuid = workflowGuid, CaseWorkflowStatusGuid = statusGuid, CaseKey = "RowSecKey",
                CaseKeyValue = label, Json = "{}", CreatedDate = DateTime.UtcNow
            });
            caseIds.Add(id);

            for (var i = 0; i < 2; i++)
            {
                await db.InsertAsync(new CaseEvent
                {
                    CaseId = id, CaseEventTypeId = 1, CreatedUser = DatabaseFixture.Prefix,
                    CreatedDate = DateTime.UtcNow, CaseKey = "RowSecKey", CaseKeyValue = label
                });
            }

            await db.InsertAsync(new CaseNote
            {
                CaseId = id, Note = label, CreatedUser = DatabaseFixture.Prefix, CreatedDate = DateTime.UtcNow,
                CaseKey = "RowSecKey", CaseKeyValue = label
            });

            return id;
        }

        private async Task<long> InsertArchiveAsync(DbContext db, int modelId, string label)
        {
            var guid = Guid.NewGuid();
            var id = await db.InsertWithInt64IdentityAsync(new Archive
            {
                Json = "{}", EntityAnalysisModelInstanceEntryGuid = guid, EntityAnalysisModelId = modelId,
                EntryKeyValue = label, ResponseElevation = 0, ActivationRuleCount = 0, CreatedDate = DateTime.UtcNow,
                ReferenceDate = DateTime.UtcNow, Version = 1
            });
            archiveIds.Add(id);
            archiveGuids.Add(guid);

            await db.InsertAsync(new ArchiveKey
            {
                ProcessingTypeId = 1, Key = "RowSecKey", KeyValueString = label,
                EntityAnalysisModelInstanceEntryGuid = guid, Version = 1, Deleted = 0
            });
            await db.InsertAsync(new ArchiveKey
            {
                ProcessingTypeId = 1, Key = "RowSecKeyGone", KeyValueString = label + "-gone",
                EntityAnalysisModelInstanceEntryGuid = guid, Version = 1, Deleted = 1
            });

            return id;
        }

        [Fact]
        public async Task AdversarialTenantsRolesWorkflowsAndCasesGiveTheSameVisibilityAndTheExpectedRowsAsync()
        {
            await using var db = fx.GetDbContext();

            var t1 = await InsertTenantAsync(db, "T1");
            var t2 = await InsertTenantAsync(db, "T2");
            var t3Deleted = await InsertTenantAsync(db, "T3Deleted", 1);

            var roleFull = await InsertRoleAsync(db, t1, "Full");
            var roleNone = await InsertRoleAsync(db, t1, "None");
            var roleWorkflowOnly = await InsertRoleAsync(db, t1, "WfOnly");
            var roleStatusOnly = await InsertRoleAsync(db, t1, "StOnly");
            var roleTenant2 = await InsertRoleAsync(db, t2, "Two");

            var full = await InsertUserAsync(db, "Full", roleFull, t1);
            var none = await InsertUserAsync(db, "None", roleNone, t1);
            var workflowOnly = await InsertUserAsync(db, "WfOnly", roleWorkflowOnly, t1);
            var statusOnly = await InsertUserAsync(db, "StOnly", roleStatusOnly, t1);
            var twoTenants = await InsertUserAsync(db, "Multi", roleFull, t1, t2);
            var outsider = await InsertUserAsync(db, "Out", roleFull);
            var tenant2User = await InsertUserAsync(db, "Two", roleTenant2, t2);

            var open = await InsertModelAsync(db, t1, "Open");
            var closed = await InsertModelAsync(db, t1, "Closed");
            await GrantModelAsync(db, closed.Guid, roleFull);
            var softRoles = await InsertModelAsync(db, t1, "Soft");
            await GrantModelAsync(db, softRoles.Guid, roleNone, 1);
            var deletedModel = await InsertModelAsync(db, t1, "DelModel", 1);
            var modelTenant2 = await InsertModelAsync(db, t2, "ModelT2");
            var modelDeletedTenant = await InsertModelAsync(db, t3Deleted, "ModelT3");

            var w1 = await InsertWorkflowAsync(db, open.Id, "W1");
            await GrantWorkflowAsync(db, w1, roleFull);
            await GrantWorkflowAsync(db, w1, roleWorkflowOnly);
            await GrantWorkflowAsync(db, w1, roleNone, 1);
            var s1A = await InsertStatusAsync(db, w1, "S1A");
            await GrantStatusAsync(db, s1A, roleFull);
            await GrantStatusAsync(db, s1A, roleStatusOnly);
            var s1B = await InsertStatusAsync(db, w1, "S1B");
            await GrantStatusAsync(db, s1B, roleFull);
            var s1NoRoles = await InsertStatusAsync(db, w1, "S1C");
            var s1Deleted = await InsertStatusAsync(db, w1, "S1D", 1);
            await GrantStatusAsync(db, s1Deleted, roleFull);
            var s1SoftRole = await InsertStatusAsync(db, w1, "S1E");
            await GrantStatusAsync(db, s1SoftRole, roleFull, 1);

            var w2 = await InsertWorkflowAsync(db, open.Id, "W2");
            await GrantWorkflowAsync(db, w2, roleFull);
            await GrantWorkflowAsync(db, w2, roleStatusOnly);
            var s2A = await InsertStatusAsync(db, w2, "S2A");
            await GrantStatusAsync(db, s2A, roleFull);
            await GrantStatusAsync(db, s2A, roleStatusOnly);

            var w3 = await InsertWorkflowAsync(db, deletedModel.Id, "W3");
            await GrantWorkflowAsync(db, w3, roleFull);
            var s3A = await InsertStatusAsync(db, w3, "S3A");
            await GrantStatusAsync(db, s3A, roleFull);

            var w4 = await InsertWorkflowAsync(db, modelTenant2.Id, "W4");
            await GrantWorkflowAsync(db, w4, roleFull);
            await GrantWorkflowAsync(db, w4, roleTenant2);
            var s4A = await InsertStatusAsync(db, w4, "S4A");
            await GrantStatusAsync(db, s4A, roleFull);
            await GrantStatusAsync(db, s4A, roleTenant2);

            var w5 = await InsertWorkflowAsync(db, modelDeletedTenant.Id, "W5");
            await GrantWorkflowAsync(db, w5, roleFull);
            var s5A = await InsertStatusAsync(db, w5, "S5A");
            await GrantStatusAsync(db, s5A, roleFull);

            var wDeleted = await InsertWorkflowAsync(db, open.Id, "WDel", 1);
            await GrantWorkflowAsync(db, wDeleted, roleFull);
            var sDeleted = await InsertStatusAsync(db, wDeleted, "SDel");
            await GrantStatusAsync(db, sDeleted, roleFull);

            var cases = new Dictionary<string, int>
            {
                ["1A"] = await InsertCaseAsync(db, w1, s1A, "rs1A"),
                ["1B"] = await InsertCaseAsync(db, w1, s1B, "rs1B"),
                ["1NoRoles"] = await InsertCaseAsync(db, w1, s1NoRoles, "rs1NoRoles"),
                ["1DeletedStatus"] = await InsertCaseAsync(db, w1, s1Deleted, "rs1DeletedStatus"),
                ["1SoftRole"] = await InsertCaseAsync(db, w1, s1SoftRole, "rs1SoftRole"),
                ["2A"] = await InsertCaseAsync(db, w2, s2A, "rs2A"),
                ["DeletedModel"] = await InsertCaseAsync(db, w3, s3A, "rsDeletedModel"),
                ["Tenant2"] = await InsertCaseAsync(db, w4, s4A, "rsTenant2"),
                ["DeletedTenant"] = await InsertCaseAsync(db, w5, s5A, "rsDeletedTenant"),
                ["DeletedWorkflow"] = await InsertCaseAsync(db, wDeleted, sDeleted, "rsDeletedWorkflow"),
                ["StatusOfAnotherWorkflowA"] = await InsertCaseAsync(db, w1, s2A, "rsCrossA"),
                ["StatusOfAnotherWorkflowB"] = await InsertCaseAsync(db, w2, s1A, "rsCrossB"),
                ["UnknownGuids"] = await InsertCaseAsync(db, Guid.NewGuid(), Guid.NewGuid(), "rsUnknown")
            };

            var archives = new Dictionary<string, long>
            {
                ["Open"] = await InsertArchiveAsync(db, open.Id, "raOpen"),
                ["Closed"] = await InsertArchiveAsync(db, closed.Id, "raClosed"),
                ["SoftRoles"] = await InsertArchiveAsync(db, softRoles.Id, "raSoft"),
                ["DeletedModel"] = await InsertArchiveAsync(db, deletedModel.Id, "raDeleted"),
                ["Tenant2"] = await InsertArchiveAsync(db, modelTenant2.Id, "raTenant2"),
                ["DeletedTenant"] = await InsertArchiveAsync(db, modelDeletedTenant.Id, "raDeletedTenant")
            };

            foreach (var tenantId in new[] { t1, t2, t3Deleted })
            {
                graphNodeIds.Add(await db.InsertWithInt64IdentityAsync(new GraphNode
                {
                    TenantRegistryId = tenantId, Key = "RowSecKey", Value = "rowsec" + tenantId,
                    FirstSeen = DateTime.UtcNow,
                    LastSeen = DateTime.UtcNow
                }));
            }

            var subjects = new[] { full, none, workflowOnly, statusOnly, twoTenants, outsider, tenant2User };

            foreach (var table in DynamicSqlRowSecurityFrozenTemplates.Previous.Keys.OrderBy(o => o,
                         StringComparer.Ordinal))
            {
                foreach (var user in subjects)
                {
                    (await KeysAsync(db, table, NewTemplate(table, user))).Should()
                        .Be(await KeysAsync(db, table, OldTemplate(table, user)), $"{table} for {user}");
                }

                foreach (var tenantId in new[] { t1, t2, t3Deleted })
                {
                    (await KeysAsync(db, table, NewTenantTemplate(table, tenantId))).Should()
                        .Be(await KeysAsync(db, table, OldTenantTemplate(table, tenantId)),
                            $"{table} for the members of tenant {tenantId}");
                }
            }

            var expectedCases = new Dictionary<string, string[]>
            {
                [full] = ["1A", "1B", "2A"],
                [none] = [],
                [workflowOnly] = [],
                [statusOnly] = ["2A"],
                [twoTenants] = ["1A", "1B", "2A"],
                [outsider] = [],
                [tenant2User] = ["Tenant2"]
            };

            var expectedArchives = new Dictionary<string, string[]>
            {
                [full] = ["Open", "Closed", "SoftRoles"],
                [none] = ["Open", "SoftRoles"],
                [workflowOnly] = ["Open", "SoftRoles"],
                [statusOnly] = ["Open", "SoftRoles"],
                [twoTenants] = ["Open", "Closed", "SoftRoles", "Tenant2"],
                [outsider] = [],
                [tenant2User] = ["Tenant2"]
            };

            foreach (var user in subjects)
            {
                var expectedCaseIds = expectedCases[user].Select(s => (long)cases[s]).Order().ToList();
                var expectedArchiveIds = expectedArchives[user].Select(s => archives[s]).Order().ToList();

                foreach (var (label, template) in new[]
                             { ("new", NewTemplate("Case", user)), ("old", OldTemplate("Case", user)) })
                {
                    var visible = (await IdsAsync(db, template)).Where(w => cases.ContainsValue((int)w)).ToList();
                    visible.Should().Equal(expectedCaseIds, $"{label} Case template for {user}");
                }

                foreach (var childTable in new[] { "CaseEvent", "CaseNote" })
                {
                    var childIds = (await IdsAsync(db, NewTemplate(childTable, user))).Count;
                    var oldChildIds = (await IdsAsync(db, OldTemplate(childTable, user))).Count;
                    childIds.Should().Be(oldChildIds, $"{childTable} for {user}");
                }

                foreach (var (label, template) in new[]
                             { ("new", NewTemplate("Archive", user)), ("old", OldTemplate("Archive", user)) })
                {
                    var visible = (await IdsAsync(db, template)).Where(archives.ContainsValue).ToList();
                    visible.Should().Equal(expectedArchiveIds, $"{label} Archive template for {user}");
                }

                var keyCount = (await IdsAsync(db, NewTemplate("ArchiveKey", user)))
                    .Count(w => w > 0);
                var oldKeyCount = (await IdsAsync(db, OldTemplate("ArchiveKey", user))).Count(w => w > 0);
                keyCount.Should().Be(oldKeyCount, $"ArchiveKey for {user}");
            }

            (await IdsAsync(db, NewTemplate("ArchiveKey", full))).Count(_ => true).Should().BeGreaterThan(0);
        }
    }
}