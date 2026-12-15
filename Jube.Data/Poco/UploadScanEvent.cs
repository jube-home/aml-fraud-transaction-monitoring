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
        "One upload refused by the optional upload scan, or one reachability probe of the scanner that failed. Clean scans are not stored. No content and no file name is ever recorded.")]
    [PrimaryKeyConstraint("PK_UploadScanEvent")]
    [TableIndex("IX_UploadScanEvent_CreatedDate", ["CreatedDate"])]
    public class UploadScanEvent
    {
        [Column(Order = 1)]
        [ColumnType("bigint")]
        [NotNull]
        [PrimaryKey]
        [Identity]
        [ColumnIdentity(IdentityGeneration.Always)]
        [Key(0)]
        public long Id { get; set; }

        [Column(Order = 2)]
        [ColumnType("uuid")]
        [NotNull]
        [ColumnComment("The public identity of the row.")]
        [Key(1)]
        public Guid Guid { get; set; }

        [Column(Order = 3)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [ColumnComment("UTC. When the upload was refused or the probe failed.")]
        [Key(2)]
        public DateTime CreatedDate { get; set; }

        [Column(Order = 4)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "The tenant of the user whose upload was refused. Null for the sanctions loader and for the probe.")]
        [Key(3)]
        public int? TenantRegistryId { get; set; }

        [Column(Order = 5)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment("The user whose upload was refused. Null for the sanctions loader and for the probe.")]
        [Key(4)]
        public string CreatedUser { get; set; }

        [Column(Order = 6)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnComment(
            "Where the content came from: 1 case file, 2 Ask Jooby file, 3 Exhaustive dataset, 4 sanctions list upload, 5 sanctions list download, 6 sanctions directory file, 7 preservation package, 8 List CSV, 9 Dictionary CSV, 10 process definition, 11 reachability probe.")]
        [Key(5)]
        public short SourceId { get; set; }

        [Column(Order = 7)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnComment(
            "Why it was refused: 2 infected, 3 blocked by the gateway without a named threat, 4 scanner unavailable, 5 timed out, 6 too large to be scanned, 7 scanner error. 1 means clean and is never stored.")]
        [Key(6)]
        public short OutcomeId { get; set; }

        [Column(Order = 8)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnComment("The scanner protocol in use: 1 ClamAv (clamd), 2 Icap.")]
        [Key(7)]
        public short ProviderId { get; set; }

        [Column(Order = 9)]
        [ColumnType("character varying(128)")]
        [Nullable]
        [ColumnComment("The name the scanner gave the threat, when it gave one.")]
        [Key(8)]
        public string SignatureName { get; set; }

        [Column(Order = 10)]
        [ColumnType("character(64)")]
        [Nullable]
        [ColumnComment(
            "The SHA-256 of the refused content in hexadecimal. Null for the probe and for content too large to be sent.")]
        [Key(9)]
        public string ContentSha256 { get; set; }

        [Column(Order = 11)]
        [ColumnType("bigint")]
        [Nullable]
        [ColumnComment("The size of the refused content in bytes. Null for the probe.")]
        [Key(10)]
        public long? SizeBytes { get; set; }

        [Column(Order = 12)]
        [ColumnType("character varying(16)")]
        [Nullable]
        [ColumnComment("The file extension only. The file name is never recorded.")]
        [Key(11)]
        public string Extension { get; set; }

        [Column(Order = 13)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnComment("How long the scan or the probe took.")]
        [Key(12)]
        public int DurationMilliseconds { get; set; }

        [Column(Order = 14)]
        [ColumnType("text")]
        [NotNull]
        [ColumnComment("The host name of the node that made the scan.")]
        [Key(13)]
        public string Instance { get; set; }
    }
}