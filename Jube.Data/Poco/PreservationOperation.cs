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
        "One row for each Preservation import preview, import or export run as a background job, carrying its status and outcome. The password is never stored; the key of the one package is held wrapped only while the operation is pending or running.")]
    [PrimaryKeyConstraint("PK_PreservationOperation")]
    [ForeignKeyConstraint("FK_PreservationOperation_TenantRegistry", ["TenantRegistryId"], "TenantRegistry", ["Id"])]
    [ForeignKeyConstraint("FK_PreservationOperation_PreservationPackage", ["PreservationPackageId"],
        "PreservationPackage", ["Id"])]
    [TableIndex("IX_PreservationOperation_Guid", ["Guid"], Unique = true, Predicate = "COALESCE(\"Deleted\", 0) = 0")]
    [TableIndex("IX_PreservationOperation_StatusId", ["StatusId"])]
    [TableIndex("IX_PreservationOperation_TenantRegistryId_StatusId", ["TenantRegistryId", "StatusId"])]
    public class PreservationOperation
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
        [ColumnType("uuid")]
        [NotNull]
        [ColumnComment("The public identity of the operation.")]
        [Key(1)]
        public Guid Guid { get; set; }

        [Column(Order = 3)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnComment("The tenant the operation acts on.")]
        [Key(2)]
        public int TenantRegistryId { get; set; }

        [Column(Order = 4)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnComment("Enumeration (PreservationOperationKind): 1 ImportPreview; 2 Import; 3 Export.")]
        [Key(3)]
        public byte PreservationOperationKindId { get; set; }

        [Column(Order = 5)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnComment(
            "Enumeration (PreservationOperationStatus): 1 Pending; 2 Running; 3 Succeeded; 4 Rejected, the package or the request was refused and nothing changed; 5 Failed, it could not be completed; 6 Cancelled.")]
        [Key(4)]
        public byte StatusId { get; set; }

        [Column(Order = 6)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "The uploaded package that is read, or the package an export produced, matching PreservationPackage.Id.")]
        [Key(5)]
        public int? PreservationPackageId { get; set; }

        [Column(Order = 7)]
        [ColumnType("jsonb")]
        [Nullable]
        [ColumnComment(
            "The options of the operation: whether invalid process definitions are skipped, or the export switches and the package header. Never a password.")]
        [DataType(DataType.BinaryJson)]
        [Key(6)]
        public string OptionsJson { get; set; }

        [Column(Order = 8)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "The key of the one package, wrapped under a server secret and bound to this operation. Empty as soon as the operation is no longer pending or running.")]
        [Key(7)]
        public string ProtectedKey { get; set; }

        [Column(Order = 9)]
        [ColumnType("character varying(32)")]
        [Nullable]
        [ColumnComment("The language of the user who started the operation, in which its sentences are written.")]
        [Key(8)]
        public string Culture { get; set; }

        [Column(Order = 10)]
        [ColumnType("jsonb")]
        [Nullable]
        [ColumnComment("The result of a succeeded operation, or the refusal of a rejected one.")]
        [DataType(DataType.BinaryJson)]
        [Key(9)]
        public string ResultJson { get; set; }

        [Column(Order = 11)]
        [ColumnType("character varying(256)")]
        [Nullable]
        [ColumnComment("For a failed operation, a plain sentence saying why. Never database error text.")]
        [Key(10)]
        public string ErrorMessage { get; set; }

        [Column(Order = 12)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment("1 when the user has asked a running operation to stop.")]
        [Key(11)]
        public byte? CancelRequested { get; set; }

        [Column(Order = 13)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment("The Import row the operation wrote, matching Import.Id, when there is one.")]
        [Key(12)]
        public int? ImportId { get; set; }

        [Column(Order = 14)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment("The Export row the operation wrote, matching Export.Id, when there is one.")]
        [Key(13)]
        public int? ExportId { get; set; }

        [Column(Order = 15)]
        [ColumnType("character varying(256)")]
        [NotNull]
        [ColumnComment("The user who started the operation, as whom it runs.")]
        [Key(14)]
        public string CreatedUser { get; set; }

        [Column(Order = 16)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [ColumnComment("UTC. When the operation was started.")]
        [Key(15)]
        public DateTime CreatedDate { get; set; }

        [Column(Order = 17)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("UTC. When a node began the operation.")]
        [Key(16)]
        public DateTime? StartDate { get; set; }

        [Column(Order = 18)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("UTC. When the operation ended, whatever the outcome.")]
        [Key(17)]
        public DateTime? EndDate { get; set; }

        [Column(Order = 19)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment(
            "UTC. The last time the node running the operation reported that it was alive; a running operation whose heartbeat is old is failed as stale.")]
        [Key(18)]
        public DateTime? HeartbeatDate { get; set; }

        [Column(Order = 20)]
        [ColumnType("character varying(450)")]
        [Nullable]
        [ColumnComment("The node that claimed the operation.")]
        [Key(19)]
        public string ClaimedBy { get; set; }

        [Column(Order = 21)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "1 once the operation has been logically deleted; null or 0 while it is live. The application database role has no DELETE grant, so a row is never removed physically by the application.")]
        [Key(20)]
        public byte? Deleted { get; set; }

        [Column(Order = 22)]
        [ColumnType("character varying(256)")]
        [Nullable]
        [ColumnComment("The user who logically deleted the operation.")]
        [Key(21)]
        public string DeletedUser { get; set; }

        [Column(Order = 23)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("UTC. When the operation was logically deleted.")]
        [Key(22)]
        public DateTime? DeletedDate { get; set; }
    }
}