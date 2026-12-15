/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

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
        "A process offered to people working a case in one case workflow status, or in a case workflow as the default for every status that offers nothing of its own. The offered processes are the only ones that can be started by hand on a case in that status. Keyed by the stable guid of the status or workflow. When nothing is offered for a case, none can be started by hand unless the ProcessOfferAnyWhenNoneConfigured setting is True.")]
    [PrimaryKeyConstraint("PK_ProcessOffer")]
    [TableIndex("UX_ProcessOffer_Entity_DefinitionKey",
        ["TenantRegistryId", "EntityKindId", "EntityGuid", "DefinitionKey"], Unique = true,
        Predicate = "\"Deleted\" = 0")]
    public class ProcessOffer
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
        [ColumnComment("The stable identifier of the offer.")]
        [Key(1)]
        public Guid Guid { get; set; }

        [Column(Order = 3)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnComment("The tenant the offer belongs to.")]
        [Key(2)]
        public int TenantRegistryId { get; set; }

        [Column(Order = 4)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnComment(
            "What the offer is attached to: 3 a case workflow status, 4 a case workflow (the default for statuses that offer nothing).")]
        [Key(3)]
        public short EntityKindId { get; set; }

        [Column(Order = 5)]
        [ColumnType("uuid")]
        [NotNull]
        [ColumnComment("The guid of the status or case workflow the process is offered on.")]
        [Key(4)]
        public Guid EntityGuid { get; set; }

        [Column(Order = 6)]
        [ColumnType("character varying(64)")]
        [NotNull]
        [ColumnComment("The key of the approved BPMN process offered, the same key a process definition carries.")]
        [Key(5)]
        public string DefinitionKey { get; set; }

        [Column(Order = 7)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnComment("The position of the process in the list shown to people, lowest first.")]
        [Key(6)]
        public int SortOrder { get; set; }

        [Column(Order = 8)]
        [ColumnType("character varying(200)")]
        [Nullable]
        [ColumnComment("The user who saved the list of offers this row belongs to.")]
        [Key(7)]
        public string CreatedUser { get; set; }

        [Column(Order = 9)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("When the offer was saved.")]
        [Key(8)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 10)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment(
            "0 while the row is in use, 1 once it has been logically deleted. The application database role has no DELETE grant, so nothing in this table is ever removed physically except by erasure; every read filters on Deleted = 0.")]
        [Key(9)]
        public byte Deleted { get; set; }

        [Column(Order = 11)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("When the row was logically deleted, in UTC.")]
        [Key(10)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 12)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [ColumnComment(
            "The user who logically deleted the row, or the user who ran the Preservation import that cleared it.")]
        [Key(11)]
        public string DeletedUser { get; set; }

        [Column(Order = 13)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "The Preservation import that logically deleted the row as the first step of replacing the tenant's process configuration, or that created it, so a rolled back or restored import can find what it touched. Null for a row neither created nor deleted by an import.")]
        [Key(12)]
        public int? ImportId { get; set; }
    }
}