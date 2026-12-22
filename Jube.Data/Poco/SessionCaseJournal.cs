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
using Jube.Data.Schema;
using LinqToDB;
using LinqToDB.Mapping;
using MessagePack;

namespace Jube.Data.Poco
{
    [Table]
    [MessagePackObject]
    [TableComment("The case search a user last ran in a workflow, kept so the page can be returned to as it was left.")]
    [PrimaryKeyConstraint("PK_SessionCaseJournal")]
    [TableIndex("IX_SessionCaseJournal_CaseWorkflowGuid", ["CaseWorkflowGuid"])]
    [TableIndex("IX_SessionCaseJournal_CaseWorkflowGuid_CreatedUser", ["CaseWorkflowGuid", "CreatedUser"])]
    public class SessionCaseJournal
    {
        [Column(Order = 1)]
        [ColumnType("integer")]
        [NotNull]
        [PrimaryKey]
        [Identity]
        [ColumnIdentity(IdentityGeneration.Always)]
        [Key(0)]
        public int Id { get; set; }

        [Column(Order = 2)]
        [ColumnType("jsonb")]
        [Nullable]
        [DataType(DataType.BinaryJson)]
        [Key(1)]
        public string Json { get; set; }

        [Column(Order = 4)]
        [ColumnType("text")]
        [Nullable]
        [Key(2)]
        public string CreatedUser { get; set; }

        [Column(Order = 3)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(3)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 5)]
        [ColumnType("uuid")]
        [Nullable]
        [Key(4)]
        public Guid? CaseWorkflowGuid { get; set; }

        [Association(ThisKey = "CaseWorkflowGuid", OtherKey = "Guid", CanBeNull = true)]
        [Key(5)]
        public CaseWorkflow CaseWorkflow { get; set; }
    }
}