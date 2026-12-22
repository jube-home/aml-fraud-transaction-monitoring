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
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Context;
using Jube.Data.Helpers;
using Jube.Data.Poco;
using Jube.Data.Query.GetCaseFieldCatalogueByEntityAnalysisModelIdQuery;
using Jube.Data.Query.GetCaseFieldCatalogueByEntityAnalysisModelIdQuery.Models;
using Jube.Dto.Options;
using Jube.Migrations.Branches.VueVapor.Helpers.ExtractionSources;
using Jube.Test.Infrastructure.DatabaseFixture;
using Jube.Test.Infrastructure.Transient;
using LinqToDB;
using LinqToDB.Async;
using Npgsql;
using Xunit;

namespace Jube.Test.Migrations
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class CaseWorkflowXPathSourceMigrationTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private readonly string name = $"{DatabaseFixture.Prefix}XPathSource{Guid.NewGuid():N}"[..40];
        private int modelId;
        private Guid modelGuid;
        private int workflowId;
        private int inlineScriptId;
        private string scriptProperty = null!;

        public async Task InitializeAsync()
        {
            await using var db = fx.GetDbContext();

            var tenantRegistryId = await db.UserInTenant.Where(w => w.User == fx.Seed.UserWithPermission)
                .Select(s => s.TenantRegistryId).FirstAsync();

            var script = (await db.EntityAnalysisInlineScript.Where(w => w.Code != null).ToListAsync())
                .Select(s => new
                {
                    s.Id,
                    Properties = SyntaxTreeHelpers.GetPublicProperties(s.Code, s.LanguageId == 2)
                })
                .First(s => s.Properties.Count != 0);
            inlineScriptId = script.Id;
            scriptProperty = script.Properties.First().Key;

            modelGuid = Guid.NewGuid();
            modelId = await db.InsertWithInt32IdentityAsync(new EntityAnalysisModel
            {
                Name = name, Guid = modelGuid, TenantRegistryId = tenantRegistryId, EntryName = "TxnId",
                ReferenceDateName = "TxnDateTime", Active = 1, Deleted = 0, CreatedDate = DateTime.UtcNow
            });

            await RequestXPathAsync(db, "AccountId", 1);
            await RequestXPathAsync(db, "Account Name", 1);
            await RequestXPathAsync(db, "Retired", 0);
            await db.InsertAsync(new EntityAnalysisModelInlineFunction
            {
                EntityAnalysisModelId = modelId, Name = "Doubled", Active = 1, Deleted = 0, Guid = Guid.NewGuid()
            });
            await db.InsertAsync(new EntityAnalysisModelInlineScript
            {
                EntityAnalysisModelId = modelId, EntityAnalysisInlineScriptId = inlineScriptId, Name = "Script",
                Active = 1, Deleted = 0, Guid = Guid.NewGuid()
            });
            await db.InsertAsync(new EntityAnalysisModelAbstractionRule
            {
                EntityAnalysisModelId = modelId, Name = "Velocity", Active = 1, Deleted = 0, Guid = Guid.NewGuid()
            });
            await db.InsertAsync(new EntityAnalysisModelAbstractionCalculation
            {
                EntityAnalysisModelId = modelId, Name = "Ratio", Active = 1, Deleted = 0, Guid = Guid.NewGuid()
            });
            await db.InsertAsync(new EntityAnalysisModelTtlCounter
            {
                EntityAnalysisModelId = modelId, Name = "Counter", Active = 1, Deleted = 0, Guid = Guid.NewGuid()
            });
            await db.InsertAsync(new EntityAnalysisModelHttpAdaptation
            {
                EntityAnalysisModelId = modelId, Name = "Remote Score", Active = 1, Deleted = 0, Guid = Guid.NewGuid()
            });
            await db.InsertAsync(new EntityAnalysisModelActivationRule
            {
                EntityAnalysisModelId = modelId, Name = "Raised", Active = 1, Deleted = 0, Guid = Guid.NewGuid()
            });
            await db.InsertAsync(new EntityAnalysisModelActivationRule
            {
                EntityAnalysisModelId = modelId, Name = "Dormant", Active = 0, Deleted = 0, Guid = Guid.NewGuid()
            });
            await db.InsertAsync(new EntityAnalysisModelDictionary
            {
                EntityAnalysisModelGuid = modelGuid, Name = "Limit", Active = 1, Deleted = 0, Guid = Guid.NewGuid()
            });
            await db.InsertAsync(new EntityAnalysisModelSanction
            {
                EntityAnalysisModelId = modelId, Name = "Watch", Active = 1, Deleted = 0, Guid = Guid.NewGuid()
            });
            await db.InsertAsync(new ExhaustiveSearchInstance
            {
                EntityAnalysisModelId = modelId, Name = "Neural", Active = 1, Deleted = 0, Guid = Guid.NewGuid()
            });
            await db.InsertAsync(new EntityAnalysisModelTag
            {
                EntityAnalysisModelId = modelId, Name = "Fraud", Active = 1, Deleted = 0, Guid = Guid.NewGuid()
            });
            await db.InsertAsync(new EntityAnalysisModelGraphRecall
            {
                EntityAnalysisModelId = modelId, Name = "AccountId", RequestXPathName = "AccountId", Active = 1,
                Locked = 0, ResponsePayload = 0, ReportTable = 0, Deleted = 0, Guid = Guid.NewGuid()
            });
            await db.InsertAsync(new EntityAnalysisModelSvirfd
            {
                EntityAnalysisModelId = modelId, Name = "IP", RequestXPathName = "AccountId", Active = 1,
                Locked = 0, ResponsePayload = 0, ReportTable = 0, Narrative = 0, Deleted = 0, Guid = Guid.NewGuid()
            });

            workflowId = await db.InsertWithInt32IdentityAsync(new CaseWorkflow
            {
                Name = name, EntityAnalysisModelId = modelId, TenantRegistryId = tenantRegistryId,
                Guid = Guid.NewGuid(), Active = 1, Deleted = 0, CreatedDate = DateTime.UtcNow
            });
        }

        public async Task DisposeAsync()
        {
            await using var db = fx.GetDbContext();

            await db.CaseWorkflowXPath.Where(w => w.CaseWorkflowId == workflowId).DeleteAsync();
            await db.CaseWorkflow.Where(w => w.Id == workflowId).DeleteAsync();
            await db.EntityAnalysisModelRequestXpath.Where(w => w.EntityAnalysisModelId == modelId).DeleteAsync();
            await db.EntityAnalysisModelInlineFunction.Where(w => w.EntityAnalysisModelId == modelId).DeleteAsync();
            await db.EntityAnalysisModelInlineScript.Where(w => w.EntityAnalysisModelId == modelId).DeleteAsync();
            await db.EntityAnalysisModelAbstractionRule.Where(w => w.EntityAnalysisModelId == modelId).DeleteAsync();
            await db.EntityAnalysisModelAbstractionCalculation.Where(w => w.EntityAnalysisModelId == modelId)
                .DeleteAsync();
            await db.EntityAnalysisModelTtlCounter.Where(w => w.EntityAnalysisModelId == modelId).DeleteAsync();
            await db.EntityAnalysisModelHttpAdaptation.Where(w => w.EntityAnalysisModelId == modelId).DeleteAsync();
            await db.EntityAnalysisModelActivationRule.Where(w => w.EntityAnalysisModelId == modelId).DeleteAsync();
            await db.EntityAnalysisModelDictionary.Where(w => w.EntityAnalysisModelGuid == modelGuid).DeleteAsync();
            await db.EntityAnalysisModelSanction.Where(w => w.EntityAnalysisModelId == modelId).DeleteAsync();
            await db.ExhaustiveSearchInstance.Where(w => w.EntityAnalysisModelId == modelId).DeleteAsync();
            await db.EntityAnalysisModelTag.Where(w => w.EntityAnalysisModelId == modelId).DeleteAsync();
            await db.EntityAnalysisModelGraphRecall.Where(w => w.EntityAnalysisModelId == modelId).DeleteAsync();
            await db.EntityAnalysisModelSvirfd.Where(w => w.EntityAnalysisModelId == modelId).DeleteAsync();
            await db.EntityAnalysisModel.Where(w => w.Id == modelId).DeleteAsync();
        }

        [Fact]
        public async Task EveryCatalogueFieldPathNamesTheSameSourceAsTheCatalogueAsync()
        {
            await using var db = fx.GetDbContext();
            await using var connection = new NpgsqlConnection(fx.ConnectionString);
            await TransientStep.OpenAsync(connection);
            var reader = new ExtractionSourceIndexReader(connection, null);

            var models = await db.EntityAnalysisModel
                .Where(m => (m.Deleted == null || m.Deleted == 0) && m.TenantRegistryId != null)
                .Select(m => m.Id).ToListAsync();
            var kinds = new HashSet<CaseFieldSourceKind>();

            foreach (var id in models)
            {
                var catalogue = await new GetCaseFieldCatalogueByEntityAnalysisModelIdQuery(db).ExecuteAsync(id);
                var index = reader.Read(id);

                foreach (var path in catalogue.GroupBy(f => f.SelectTokenPath))
                {
                    foreach (var form in new[] { path.Key, $"$.{path.Key}" })
                    {
                        var source = index.Resolve(form);

                        source.Should().NotBeNull($"model {id} offers {form}");
                        path.Select(f => (f.Kind, f.Guid, f.Member)).Should()
                            .Contain((source!.Kind, source.Guid, source.Member), $"model {id} offers {form}");
                    }
                }

                if (id == modelId)
                {
                    kinds.UnionWith(catalogue.Select(f => f.Kind));
                }
            }

            kinds.Should().BeEquivalentTo(Enum.GetValues<CaseFieldSourceKind>());
        }

        [Fact]
        public async Task LegacyRowsAreNamedAndUnmatchedRowsDeactivatedAsync()
        {
            await using var db = fx.GetDbContext();
            var catalogue = await new GetCaseFieldCatalogueByEntityAnalysisModelIdQuery(db).ExecuteAsync(modelId);

            var expected = new Dictionary<string, string>
            {
                ["payload.AccountId"] = "Payload.AccountId",
                ["$.AccountId"] = "Payload.AccountId",
                ["AccountId"] = "Payload.AccountId",
                ["data.AccountId"] = "Payload.AccountId",
                ["PAYLOAD['Account Name']"] = "Payload.Account Name",
                ["payload.Account_Name"] = "Payload.Account Name",
                ["payload.TxnId"] = "Payload.TxnId",
                ["payload.Doubled"] = "Payload.Doubled",
                [$"payload.{scriptProperty}"] = $"Payload.{scriptProperty}",
                ["Abstraction.Velocity"] = "Abstraction.Velocity",
                ["$.abstractionCalculation.Ratio"] = "AbstractionCalculation.Ratio",
                ["TTLCounter.Counter"] = "TTLCounter.Counter",
                ["httpAdaptation.Remote_Score"] = "HTTPAdaptation.Remote Score",
                ["HTTPAdaptation.Remote_Score.value"] = "HTTPAdaptation.Remote Score",
                ["httpAdaptation.Remote_Score.error"] = "HTTPAdaptation.Remote Score.Error",
                ["activation.Raised"] = "Activation.Raised",
                ["activation.Raised.Visible"] = "Activation.Raised.Visible",
                ["activation['Raised']['forced']"] = "Activation.Raised.Forced",
                ["shadowActivation.Raised"] = "ShadowActivation.Raised",
                ["activation.Dormant"] = "Activation.Dormant",
                ["kvp.Limit"] = "Dictionary.Limit",
                ["payload.kvp.Limit"] = "Dictionary.Limit",
                ["dictionary.Limit"] = "Dictionary.Limit",
                ["sanction.Watch"] = "Sanction.Watch",
                ["ExhaustiveAdaptation.Neural"] = "ExhaustiveAdaptation.Neural",
                ["tag.Fraud"] = "Tag.Fraud",
                ["thresholdBreach.Neural"] = "ThresholdBreach.Neural",
                ["graph.AccountId.edge.count"] = "Graph.AccountId.Edge.Count",
                ["$.responseElevation.value"] = "Model.ResponseElevationValue",
                ["referenceDate"] = "Model.ReferenceDate"
            };
            string[] unmatched =
            [
                "payload.Nothing", "list.Fraud", "payload.Retired.deeper", "abstraction.AccountId", "payload[", ""
            ];

            var rows = new Dictionary<string, int>();

            foreach (var xPath in expected.Keys.Concat(unmatched))
            {
                rows[xPath] = await ExtractionAsync(db, xPath);
            }

            var composed = await ExtractionAsync(db, "payload.AccountId", compositionKindId: 1);
            var composedUnmatched = await ExtractionAsync(db, "payload.Nothing", compositionKindId: 1);
            var named = Guid.NewGuid();
            var alreadyNamed = await ExtractionAsync(db, "payload.AccountId", named);
            var deleted = await ExtractionAsync(db, "payload.Nothing", deleted: 1);

            await using var connection = new NpgsqlConnection(fx.ConnectionString);
            await TransientStep.OpenAsync(connection);
            await using var transaction = await connection.BeginTransactionAsync();
            var announced = new List<string>();

            CaseWorkflowXPathSourceData.Apply(connection, transaction, announced.Add, false);
            var named0 = await ReadAsync(connection, transaction);
            CaseWorkflowXPathSourceData.Apply(connection, transaction, announced.Add, true);
            var first = await ReadAsync(connection, transaction);
            CaseWorkflowXPathSourceData.Apply(connection, transaction, announced.Add, true);
            var second = await ReadAsync(connection, transaction);
            await transaction.RollbackAsync();

            foreach (var (xPath, id) in expected)
            {
                var field = Field(catalogue, id);

                first[rows[xPath]].Should().Be((xPath, (short)field.Kind, field.Guid,
                    (short)field.Member, 1), xPath);
            }

            foreach (var xPath in unmatched)
            {
                first[rows[xPath]].Should().Be((xPath, null, null, 0, 0), xPath);
            }

            named0.Values.Should().OnlyContain(r => r.Active == 1);
            named0.Values.Count(r => r.Source != null).Should().Be(expected.Count + 1);
            first[composed].Source.Should().BeNull();
            first[composed].Active.Should().Be(1);
            first[composedUnmatched].Active.Should().Be(1);
            first[alreadyNamed].Source.Should().Be(named);
            first[deleted].Active.Should().Be(1);
            second.Should().BeEquivalentTo(first);
            announced.Should().ContainSingle();
        }

        private static CaseField Field(IEnumerable<CaseField> catalogue, string id)
        {
            return catalogue.First(f => f.Id == id);
        }

        private static async Task<Dictionary<int, (string XPath, short? Kind, Guid? Source, short Member, byte Active)>>
            ReadAsync(NpgsqlConnection connection, NpgsqlTransaction transaction)
        {
            var rows = new Dictionary<int, (string, short?, Guid?, short, byte)>();

            await using var command = new NpgsqlCommand("""
                                                        SELECT "Id", "XPath", "SourceKindId", "SourceGuid", "SourceMemberId", "Active" FROM "CaseWorkflowXPath"
                                                        WHERE "Name" LIKE 'XPathSource%'
                                                        """, connection, transaction);
            await using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                rows[reader.GetInt32(0)] = (reader.GetString(1),
                    await reader.IsDBNullAsync(2) ? null : reader.GetInt16(2),
                    await reader.IsDBNullAsync(3) ? null : reader.GetGuid(3), reader.GetInt16(4),
                    (byte)reader.GetInt16(5));
            }

            return rows;
        }

        private Task<int> ExtractionAsync(DbContext db, string xPath, Guid? sourceGuid = null,
            byte compositionKindId = 0, byte deleted = 0)
        {
            return db.InsertWithInt32IdentityAsync(new CaseWorkflowXPath
            {
                CaseWorkflowId = workflowId, Name = $"XPathSource{Guid.NewGuid():N}", XPath = xPath, Active = 1,
                Deleted = deleted, Guid = Guid.NewGuid(), SourceGuid = sourceGuid,
                CompositionKindId = compositionKindId, CreatedDate = DateTime.UtcNow
            });
        }

        private Task<int> RequestXPathAsync(DbContext db, string field, byte active)
        {
            return db.InsertAsync(new EntityAnalysisModelRequestXpath
            {
                EntityAnalysisModelId = modelId, Name = field, DataTypeId = 1, Active = active, Deleted = 0,
                Guid = Guid.NewGuid()
            });
        }
    }
}