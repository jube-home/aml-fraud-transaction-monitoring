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
using FluentAssertions;
using Jube.Test.Schema.PocoSchema.Probe;
using LinqToDB;
using Xunit;

namespace Jube.Test.Schema.PocoSchema
{
    [Trait("Category", "Service")]
    public sealed class Linq2dbSchemaAttributeBehaviourTests
    {
        private static readonly string[] writeAndKeyedReadOperations =
        [
            "Insert", "InsertWithInt32Identity", "Update", "SelectAll", "SelectById", "BulkCopy", "BulkCopyMultipleRows"
        ];

        private static void SameStatements(Dictionary<string, string> left, Dictionary<string, string> right,
            params string[] operations)
        {
            foreach (var operation in operations)
            {
                right[operation].Should().Be(left[operation],
                    $"the {operation} statement and its parameter types must not change");
            }
        }

        [Fact]
        public void TheHouseAttributesAndLinq2dbOrderAndNullabilityChangeNoWriteStatementAndNoKeyedReadAtRunTime()
        {
            var baseline = ProbeOperations.Run<ProbeBase>();
            var house = ProbeOperations.Run<ProbeHouse>();

            SameStatements(baseline, house, writeAndKeyedReadOperations);
            SameStatements(baseline, house, "SelectByName", "SelectByFlag");

            baseline["Insert"].Should().Contain("INSERT INTO").And.NotContain("\"Id\"");
            baseline["InsertWithInt32Identity"].Should().Contain("RETURNING");
            baseline["Update"].Should().Contain("UPDATE");
        }

        [Fact]
        public void LinqToDbOrderChangesOnlyTheColumnOrderOfCreateTableAndNeverAnInsertUpdateOrSelectStatement()
        {
            var baseline = ProbeOperations.Run<ProbeBase>();
            var ordered = ProbeOperations.Run<ProbeOrdered>();

            SameStatements(baseline, ordered, writeAndKeyedReadOperations);
            SameStatements(baseline, ordered, "SelectByName", "SelectByFlag", "SelectByNoteNull");

            ordered["CreateTable"].Should().NotBe(baseline["CreateTable"]);
            ordered["CreateTable"].IndexOf("\"Payload\"", StringComparison.Ordinal).Should().BeLessThan(
                ordered["CreateTable"].IndexOf("\"Name\"", StringComparison.Ordinal));
        }

        [Fact]
        public void LinqToDbNotNullAndNullableChangeNoWriteStatementButChangeHowAComparisonWithANullParameterIsWritten()
        {
            var baseline = ProbeOperations.Run<ProbeBase>();
            var strict = ProbeOperations.Run<ProbeNullability>();

            SameStatements(baseline, strict, writeAndKeyedReadOperations);

            baseline["SelectByNoteNull"].Should().Contain("\"Note\" IS NULL");
            strict["SelectByNoteNull"].Should().Contain("1 = 0").And.NotContain("IS NULL");
            strict["CreateTable"].Should().NotBe(baseline["CreateTable"]);
        }

        [Fact]
        public void
            LinqToDbDbTypeChangesTheParameterTypeAndTheLiteralsOfBulkCopySoItIsNotUsedAndTheHouseColumnTypeAttributeCarriesTheExactType()
        {
            var baseline = ProbeOperations.Run<ProbeBase>();
            var linq = ProbeOperations.Run<ProbeLinqDbType>();
            var house = ProbeOperations.Run<ProbeHouse>();

            baseline["Insert"].Should().Contain("Name:Text");
            linq["Insert"].Should().Contain("Name:Varchar").And.NotContain("Name:Text");
            linq["SelectByName"].Should().NotBe(baseline["SelectByName"]);
            linq["BulkCopy"].Should().NotBe(baseline["BulkCopy"]);
            linq["CreateTable"].Should().Contain("character varying(255)");

            house["Insert"].Should().Contain("Name:Text");
            house["SelectByName"].Should().Be(baseline["SelectByName"]);
            house["BulkCopy"].Should().Be(baseline["BulkCopy"]);
        }

        [Fact]
        public void WithoutPrimaryKeyAndIdentityAnEntityCannotBeUpdatedOrInsertedAndWithThemItCan()
        {
            var baseline = ProbeOperations.Run<ProbeBase>();
            var bare = ProbeOperations.Run<ProbeNoKey>();

            baseline["Insert"].Should().NotContain("EXCEPTION");
            baseline["Update"].Should().NotContain("EXCEPTION").And.Contain("WHERE");
            baseline["InsertWithInt32Identity"].Should().NotContain("EXCEPTION");

            bare["Insert"].Should().Contain("\"Id\"").And.Contain("EXCEPTION PostgresException");
            bare["InsertWithInt32Identity"].Should().Contain("EXCEPTION LinqToDBException");
            bare["Update"].Should().Contain("EXCEPTION LinqToDBException");
            bare["BulkCopy"].Should().Contain("\"Id\"");
        }

        [Fact]
        public void ANotNullDeclarationOnAColumnThatHoldsNullIsNotCheckedWhenReadSoTheFactMustComeFromTheDatabase()
        {
            using var database = new ProbeDatabase();

            database.Execute(
                $"INSERT INTO {ProbeDatabase.Schema}.\"Probe\" (\"Name\", \"RowGuid\") VALUES ('n', '{ProbeOperations.FixedGuid}')");

            using var connection = ProbeDatabase.Open([]);

            var row = connection.GetTable<ProbeNullability>().Single();

            row.Note.Should().BeNull();
            row.Amount.Should().BeNull();
        }
    }
}