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
using LinqToDB.Mapping;
using MessagePack;

namespace Jube.Data.Poco
{
    [Table]
    [MessagePackObject]
    [TableComment(
        "The bytes of a sanctions file uploaded for import, held only while its import is pending or running. When the import ends the content is emptied and the row is kept.")]
    [PrimaryKeyConstraint("PK_SanctionEntryImportFile")]
    [ForeignKeyConstraint("FK_SanctionEntryImportFile_SanctionEntryImport", ["SanctionEntryImportId"],
        "SanctionEntryImport", ["Id"])]
    [TableIndex("IX_SanctionEntryImportFile_SanctionEntryImportId", ["SanctionEntryImportId"], Unique = true)]
    public class SanctionEntryImportFile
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
        [ColumnType("integer")]
        [NotNull]
        [ColumnComment("The import the file belongs to, matching SanctionEntryImport.Id.")]
        [Key(1)]
        public int SanctionEntryImportId { get; set; }

        [Column(Order = 3)]
        [ColumnType("bytea")]
        [NotNull]
        [ColumnComment("The uploaded file as it was received, or nothing once its import has ended.")]
        [Key(2)]
        public byte[] Content { get; set; }

        [Column(Order = 4)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [ColumnComment("UTC. When the file was uploaded.")]
        [Key(3)]
        public DateTime CreatedDate { get; set; }
    }
}