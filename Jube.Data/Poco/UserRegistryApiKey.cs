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
        "An API key issued to a user, with the hashed key and a display fragment. The key itself is only ever shown once, at creation.")]
    [PrimaryKeyConstraint("PK_UserRegistryApiKey")]
    [ForeignKeyConstraint("FK_UserRegistryApiKey_UserRegistryId_UserRegistry_Id", ["UserRegistryId"], "UserRegistry",
        ["Id"])]
    [TableIndex("IX_UserRegistryApiKey_UserRegistryId", ["UserRegistryId"])]
    public class UserRegistryApiKey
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
        [ColumnType("uuid")]
        [Nullable]
        [Key(1)]
        public Guid Guid { get; set; }

        [Column(Order = 4)]
        [ColumnType("text")]
        [Nullable]
        [Key(2)]
        public string Name { get; set; }

        [Column(Order = 5)]
        [ColumnType("text")]
        [Nullable]
        [Key(3)]
        public string Description { get; set; }

        [Column(Order = 6)]
        [ColumnType("integer")]
        [Nullable]
        [Key(4)]
        public int? ApiKeyVersionId { get; set; }

        [Column(Order = 3)]
        [ColumnType("integer")]
        [Nullable]
        [Key(5)]
        public int? UserRegistryId { get; set; }

        [Column(Order = 7)]
        [ColumnType("text")]
        [Nullable]
        [Key(6)]
        public string ApiKey { get; set; }

        [Column(Order = 8)]
        [ColumnType("text")]
        [Nullable]
        [Key(7)]
        public string ApiKeyDisplay { get; set; }

        [Column(Order = 9)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(8)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 10)]
        [ColumnType("text")]
        [Nullable]
        [Key(9)]
        public string CreatedUser { get; set; }

        [Column(Order = 11)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test (\"Deleted\" = 0 OR \"Deleted\" IS NULL) for live rows; testing \"Deleted\" = 0 alone silently returns nothing on live data.")]
        [Key(10)]
        public byte? Deleted { get; set; }

        [Column(Order = 12)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(11)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 13)]
        [ColumnType("text")]
        [Nullable]
        [Key(12)]
        public string DeletedUser { get; set; }

        [Association(ThisKey = "UserRegistryId", OtherKey = "Id", CanBeNull = true)]
        [Column]
        [Nullable]
        [Key(13)]
        public UserRegistry UserRegistry { get; set; }
    }
}