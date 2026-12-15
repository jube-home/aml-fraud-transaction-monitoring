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

using Jube.Data.Schema;
using LinqToDB.Mapping;
using MessagePack;

namespace Jube.Data.Poco
{
    [Table]
    [MessagePackObject]
    [TableComment(
        "One field of one completed form, broken out by name and value so it can be reported on without parsing the payload.")]
    [PrimaryKeyConstraint("PK_CaseWorkflowFormEntryValue")]
    [ForeignKeyConstraint("FK_CaseWorkflowFormEntryValue_CaseWorkflowFormEntryId_CaseWorkf",
        ["CaseWorkflowFormEntryId"], "CaseWorkflowFormEntry", ["Id"])]
    [TableIndex("IX_CaseWorkflowFormEntryValue_CaseWorkflowFormEntryId", ["CaseWorkflowFormEntryId DESC"])]
    public class CaseWorkflowFormEntryValue
    {
        [Column(Order = 1)]
        [ColumnType("bigint")]
        [NotNull]
        [PrimaryKey]
        [Identity]
        [ColumnIdentity(IdentityGeneration.Always)]
        [Key(0)]
        public int Id { get; set; }

        [Column(Order = 2)]
        [ColumnType("text")]
        [Nullable]
        [Key(1)]
        public string Name { get; set; }

        [Column(Order = 3)]
        [ColumnType("text")]
        [Nullable]
        [Key(2)]
        public string Value { get; set; }

        [Column(Order = 4)]
        [ColumnType("integer")]
        [Nullable]
        [Key(3)]
        public int? CaseWorkflowFormEntryId { get; set; }

        [Association(ThisKey = "CaseWorkflowFormEntryId", OtherKey = "Id", CanBeNull = true)]
        [Key(4)]
        public CaseWorkflowFormEntry CaseWorkflowsFormsEntry { get; set; }
    }
}