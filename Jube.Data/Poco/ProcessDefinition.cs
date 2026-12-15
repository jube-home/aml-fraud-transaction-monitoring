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
        "A BPMN process or DMN decision table a tenant has put in the catalogue, identified by its kind and its process or decision id (DefinitionKey). The catalogue, not the process engine, is the source of truth for definitions: the engine holds only what was deployed from here, and a rebuilt engine is repopulated from the approved versions. One row per key; every edit is a new ProcessDefinitionVersion.")]
    [PrimaryKeyConstraint("PK_ProcessDefinition")]
    [TableIndex("UX_ProcessDefinition_Tenant_Kind_Key", ["TenantRegistryId", "KindId", "DefinitionKey"], Unique = true,
        Predicate = "\"Deleted\" = 0")]
    public class ProcessDefinition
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
        [Key(1)]
        public Guid Guid { get; set; }

        [Column(Order = 3)]
        [ColumnType("integer")]
        [NotNull]
        [Key(2)]
        public int TenantRegistryId { get; set; }

        [Column(Order = 4)]
        [ColumnType("character varying(64)")]
        [NotNull]
        [ColumnComment("The BPMN process id or DMN decision id the definition is known by.")]
        [Key(3)]
        public string DefinitionKey { get; set; }

        [Column(Order = 5)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnComment("1 for a BPMN process, 2 for a DMN decision table.")]
        [Key(4)]
        public byte KindId { get; set; }

        [Column(Order = 6)]
        [ColumnType("character varying(100)")]
        [NotNull]
        [Key(5)]
        public string Name { get; set; }

        [Column(Order = 7)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(6)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 8)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [Key(7)]
        public string CreatedUser { get; set; }

        [Column(Order = 9)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment(
            "0 while the row is in use, 1 once it has been logically deleted. The application database role has no DELETE grant, so nothing in this table is ever removed physically except by erasure; every read filters on Deleted = 0.")]
        [Key(8)]
        public byte Deleted { get; set; }

        [Column(Order = 10)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("When the row was logically deleted, in UTC.")]
        [Key(9)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 11)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [ColumnComment(
            "The user who logically deleted the row, or the user who ran the Preservation import that cleared it.")]
        [Key(10)]
        public string DeletedUser { get; set; }

        [Column(Order = 12)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "The Preservation import that logically deleted the row as the first step of replacing the tenant's process configuration, or that created it, so a rolled back or restored import can find what it touched. Null for a row neither created nor deleted by an import.")]
        [Key(11)]
        public int? ImportId { get; set; }

        [Column(Order = 13)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "What the process is for, which decides where it is offered and which steps it may use: 1 a case (case events, case forms, case and decision steps), 2 the approval of a change to a model (approval steps), 3 Ask Jooby (agent steps, no case and no forms), 4 a transaction matched by an activation rule (no case and no forms). Null for a process with no type, which is offered everywhere except to a model approval. Set when the process is first saved and never changed.")]
        [Key(12)]
        public short? ProcessTypeId { get; set; }

        [Column(Order = 14)]
        [ColumnType("uuid")]
        [Nullable]
        [ColumnComment(
            "The Guid of the DefaultProcessDefinition template this definition was copied from or adopted into when the default processes were provisioned or reset. Non-null means the definition is a default of the platform; NULL means a person authored it. Never changed by editing the definition and never shown in the form.")]
        [Key(13)]
        public Guid? DefaultTemplateGuid { get; set; }
    }
}