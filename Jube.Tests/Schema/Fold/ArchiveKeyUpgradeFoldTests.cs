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

using System.Linq;
using FluentAssertions;
using Jube.Migrations.ArchiveKeyUpgrade;
using Jube.Migrations.Branches.VueVapor;
using Jube.Schema.Fold.Models;
using Jube.Schema.Recording.Models;
using Jube.Test.Schema.Recording;
using Xunit;

namespace Jube.Test.Schema.Fold
{
    [Trait("Category", "Unit")]
    [Collection("SchemaRecording")]
    public sealed class ArchiveKeyUpgradeFoldTests(SchemaRecordingFixture fx)
    {
        private const long Version = 2026120212000200;

        private static readonly string[] archiveKeyLookupIndexNames =
        [
            "IX_ArchiveKey_Key_KeyValueString", "IX_ArchiveKey_Key_KeyValueInteger", "IX_ArchiveKey_Key_KeyValueFloat",
            "IX_ArchiveKey_Key_KeyValueBoolean", "IX_ArchiveKey_Key_KeyValueDate", "IX_ArchiveKey_EntryGuid"
        ];

        [Fact]
        public void TheUpgradeMigrationRecordsTheDdlOfItsWorkerFromTheOneListTheWorkerExecutes()
        {
            var migration = fx.Oracled.Single(m => m.Version == Version);

            migration.Status.Should().Be(RecordingStatus.Partial);
            migration.Statements.Select(s => s.Origin).Should().OnlyContain(o => o == StatementOrigin.UpgradeWorker);

            migration.Statements.Select(s => s.Text).Should().Equal(
                WriteArchiveKeyHistoryAndMakeKeysUnique.WorkerStatements);

            migration.Statements.Select(s => s.Text).Should().Contain(ArchiveKeyUpgradeSchema.Statements)
                .And.Contain(ArchiveKeyUpgradeIdentity.Statements)
                .And.Contain(ArchiveKeyUpgradeLookupIndexes.Statements);

            migration.Limitations.Should().ContainSingle().Which.Kind.Should().Be(
                RecordingLimitationKind.WithConnectionDelegate,
                "the data work of the walk and the detected expression indexes cannot be described without a database");
        }

        [Fact]
        public void TheArchiveKeyReindexTableIsDescribedWithItsKeyIndexesAndComments()
        {
            var table = fx.Description.Relations.Single(r => r.Name == "ArchiveKeyReindex");

            table.Comment.Should().StartWith("One row per field flagged Archive Key");
            table.Columns.Should().HaveCount(35);
            table.Column("Id").Identity.Should().Be(IdentityKind.Always);
            table.Column("JsonPath").Type.Should().Be("text[]");
            table.Column("RequestedUser").Type.Should().Be("character varying(450)");
            table.Column("RunCount").Default.Should().Be("0");
            table.Columns.Should().OnlyContain(c => c.Comment != null);
            table.Constraints.Should()
                .ContainSingle(c => c.Name == "PK_ArchiveKeyReindex" && c.Kind == ConstraintKind.PrimaryKey);

            table.Indexes.Select(i => i.Name).Should().BeEquivalentTo("PK_ArchiveKeyReindex",
                "IX_ArchiveKeyReindex_Guid",
                "IX_ArchiveKeyReindex_Model_Kind_Source", "IX_ArchiveKeyReindex_StatusId",
                "IX_ArchiveKeyReindex_TenantRegistryId");

            table.Indexes.Single(i => i.Name == "IX_ArchiveKeyReindex_Model_Kind_Source").Predicate.Should()
                .Be("\"Deleted\" = 0");
        }

        [Fact]
        public void TheUniqueArchiveKeyIndexIsPartialAndNoEarlierRequestIndexIsBuilt()
        {
            var archiveKey = fx.Description.Relations.Single(r => r.Name == "ArchiveKey");

            var unique = archiveKey.Indexes.Single(i => i.Name == ArchiveKeyUpgradeIdentity.UniqueIndexName);

            unique.Unique.Should().BeTrue();
            unique.Predicate.Should().Be("\"Deleted\" = 0");

            unique.Keys.Select(k => k.Column).Should()
                .Equal("EntityAnalysisModelInstanceEntryGuid", "ProcessingTypeId", "Key");

            archiveKey.Indexes.Should().NotContain(i => i.Name == "IX_ArchiveKey_Entry_Request");
        }

        [Fact]
        public void EveryArchiveKeyLookupIndexKeepsTheEarlierOneAndGainsALiveRowsOneUnderANewName()
        {
            var archiveKey = fx.Description.Relations.Single(r => r.Name == "ArchiveKey");

            foreach (var name in archiveKeyLookupIndexNames)
            {
                archiveKey.Indexes.Single(i => i.Name == name).Predicate.Should().BeNullOrEmpty(name);
                archiveKey.Indexes.Single(i => i.Name == name + "_Partial").Predicate.Should()
                    .Be("\"Deleted\" = 0", name);
            }
        }

        [Theory]
        [InlineData("Case", "IX_Case_CaseWorkflowGuid")]
        [InlineData("AdvancedAnalyticsCache", "IX_AdvancedAnalyticsCache_ExpiryDate")]
        [InlineData("AdvancedAnalyticsCache", "IX_AdvancedAnalyticsCache_ExpiryDate_Live")]
        public void AnIndexThatAnUpgradedInstallationAlreadyHasIsStillThereAfterTheUpgrade(string table, string index)
        {
            fx.Description.Relations.Single(r => r.Name == table).Indexes.Should().Contain(i => i.Name == index);
        }

        [Fact]
        public void NoStatementOfTheUpgradeWorkerDropsAnIndex()
        {
            WriteArchiveKeyHistoryAndMakeKeysUnique.WorkerStatements.Should()
                .NotContain(s => s.Contains("DROP INDEX", System.StringComparison.OrdinalIgnoreCase));
        }
    }
}