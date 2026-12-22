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
        "The bytes of a Preservation package, one row for each piece. The content is the encrypted package exactly as it travels and is emptied when the package is emptied.")]
    [PrimaryKeyConstraint("PK_PreservationPackageChunk")]
    [ForeignKeyConstraint("FK_PreservationPackageChunk_PreservationPackage", ["PreservationPackageId"],
        "PreservationPackage", ["Id"])]
    [TableIndex("IX_PreservationPackageChunk_PackageId_Sequence", ["PreservationPackageId", "Sequence"], Unique = true)]
    public class PreservationPackageChunk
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
        [ColumnComment("The package the piece belongs to, matching PreservationPackage.Id.")]
        [Key(1)]
        public int PreservationPackageId { get; set; }

        [Column(Order = 3)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnComment("The position of the piece in the package, from 0.")]
        [Key(2)]
        public int Sequence { get; set; }

        [Column(Order = 4)]
        [ColumnType("bytea")]
        [NotNull]
        [ColumnComment("The bytes of the piece, or nothing once the package has been emptied.")]
        [Key(3)]
        public byte[] Content { get; set; }

        [Column(Order = 5)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnComment("The length of the piece when it was stored.")]
        [Key(4)]
        public int SizeBytes { get; set; }

        [Column(Order = 6)]
        [ColumnType("character varying(64)")]
        [NotNull]
        [ColumnComment(
            "The SHA-256 hash of the piece as lower case hexadecimal, so that a repeated send of the same piece is recognised.")]
        [Key(5)]
        public string Sha256 { get; set; }

        [Column(Order = 7)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [ColumnComment("UTC. When the piece was stored.")]
        [Key(6)]
        public DateTime CreatedDate { get; set; }

        [Column(Order = 8)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "1 once the piece has been logically deleted; null or 0 while it is live. The application database role has no DELETE grant, so a row is never removed physically by the application.")]
        [Key(7)]
        public byte? Deleted { get; set; }

        [Column(Order = 9)]
        [ColumnType("character varying(256)")]
        [Nullable]
        [ColumnComment("The user who logically deleted the piece.")]
        [Key(8)]
        public string DeletedUser { get; set; }

        [Column(Order = 10)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("UTC. When the piece was logically deleted.")]
        [Key(9)]
        public DateTime? DeletedDate { get; set; }
    }
}