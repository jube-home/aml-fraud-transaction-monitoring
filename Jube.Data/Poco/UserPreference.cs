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
    [TableComment(
        "One small named setting of the interface kept for one signed in user, such as the commands pinned to their keyboard slots. Each user reads and writes only their own rows, and a row is replaced in place when the setting is saved again.")]
    [PrimaryKeyConstraint("PK_UserPreference")]
    [TableIndex("IX_UserPreference_TenantRegistryId_UserName_Key", ["TenantRegistryId", "UserName", "Key"],
        Unique = true)]
    public class UserPreference
    {
        [Column(Order = 1)]
        [ColumnType("integer")]
        [NotNull]
        [PrimaryKey]
        [Identity]
        [ColumnIdentity(IdentityGeneration.Always)]
        [ColumnComment("Server-assigned identifier of the preference row.")]
        [Key(0)]
        public int Id { get; set; }

        [Column(Order = 2)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnComment(
            "The tenant the user belonged to when the preference was saved. A user never sees a preference saved under another tenant.")]
        [Key(1)]
        public int TenantRegistryId { get; set; }

        [Column(Order = 3)]
        [ColumnType("text")]
        [NotNull]
        [ColumnComment(
            "The name of the signed in user who owns the preference, assigned by the server and never taken from the request.")]
        [Key(2)]
        public string UserName { get; set; }

        [Column(Order = 4)]
        [ColumnType("text")]
        [NotNull]
        [ColumnComment(
            "The name of the setting. Only the keys the application knows are accepted, currently collapsedCards for the cards and form groups the user has collapsed, hotkeySlots for the commands pinned to keyboard slots and paletteRecents for the commands most recently run from the command palette.")]
        [Key(3)]
        public string Key { get; set; }

        [Column(Order = 5)]
        [ColumnType("jsonb")]
        [Nullable]
        [ColumnComment(
            "The value of the setting as JSON, at most 20,000 characters. Postgres may reorder the keys of an object when it stores it.")]
        [DataType(DataType.BinaryJson)]
        [Key(4)]
        public string Json { get; set; }

        [Column(Order = 6)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("When the preference was first saved, in UTC.")]
        [Key(5)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 7)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("When the preference was last saved, in UTC.")]
        [Key(6)]
        public DateTime? UpdatedDate { get; set; }
    }
}