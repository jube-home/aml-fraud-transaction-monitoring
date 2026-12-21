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
using System.Collections.Generic;
using Jube.Data.Schema;
using LinqToDB.Mapping;
using MessagePack;

namespace Jube.Data.Poco
{
    [Table]
    [MessagePackObject]
    [TableComment(
        "A named graph configuration of a tenant: which kinds of edge are derived from the archived report keys, and how the graph is shown by default. It is a standalone tool, listed in the Graph directory, and a Case Workflow may reference one so that the case page shows the network around the case key. Mirrors VisualisationRegistry.")]
    [PrimaryKeyConstraint("PK_GraphRegistry")]
    [TableIndex("IX_GraphRegistry_Guid", ["Guid"])]
    [TableIndex("IX_GraphRegistry_TenantRegistryId_Deleted", ["TenantRegistryId", "Deleted"])]
    public class GraphRegistry
    {
        [Column(Order = 1)]
        [ColumnType("integer")]
        [NotNull]
        [PrimaryKey]
        [Identity]
        [ColumnIdentity(IdentityGeneration.Always)]
        [ColumnComment("Server-assigned identity of the graph registry.")]
        [Key(0)]
        public int Id { get; set; }

        [Column(Order = 2)]
        [ColumnType("uuid")]
        [Nullable]
        [ColumnComment("Globally unique identifier used by Case Workflows and role grants to address the registry.")]
        [Key(1)]
        public Guid Guid { get; set; }

        [Column(Order = 3)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment("The tenant the registry belongs to.")]
        [Key(2)]
        public int? TenantRegistryId { get; set; }

        [Column(Order = 4)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment("Display name, unique per tenant (case-insensitive).")]
        [Key(3)]
        public string Name { get; set; }

        [Column(Order = 5)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment("1 when the registry is in use: its edges are built and it can be shown.")]
        [Key(4)]
        public byte? Active { get; set; }

        [Column(Order = 6)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment("1 when the registry is read-only.")]
        [Key(5)]
        public byte? Locked { get; set; }

        [Column(Order = 7)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment("Where the registry is shown, as VisualisationContextKind: 1 Directory, 2 Case.")]
        [Key(6)]
        public byte? ContextKindId { get; set; }

        [Column(Order = 8)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment("Layout the canvas opens with, as GraphLayout: 1 Force, 2 Radial, 3 Flow, 4 Hierarchy.")]
        [Key(7)]
        public byte? DefaultLayoutId { get; set; }

        [Column(Order = 9)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment("How many hops the neighbourhood opens with, 1 to 3.")]
        [Key(8)]
        public byte? DefaultHops { get; set; }

        [Column(Order = 10)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "Calculated by the application from DefaultWindowInterval and DefaultWindowValue on every write; kept for queries. The time window in days the canvas opens with.")]
        [Key(9)]
        public int? DefaultWindowDays { get; set; }

        [Column(Order = 11)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment("The most nodes drawn before clusters collapse into one node; at most 150.")]
        [Key(10)]
        public int? RenderCap { get; set; }

        [Column(Order = 12)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment("How hubs are treated on the canvas, as GraphHubPolicy: 1 Hidden, 2 Collapsed.")]
        [Key(11)]
        public byte? HubPolicyId { get; set; }

        [Column(Order = 13)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(12)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 14)]
        [ColumnType("text")]
        [Nullable]
        [Key(13)]
        public string CreatedUser { get; set; }

        [Column(Order = 15)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(14)]
        public DateTime? UpdatedDate { get; set; }

        [Column(Order = 16)]
        [ColumnType("text")]
        [Nullable]
        [Key(15)]
        public string UpdatedUser { get; set; }

        [Column(Order = 17)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(16)]
        public byte? Deleted { get; set; }

        [Column(Order = 18)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(17)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 19)]
        [ColumnType("text")]
        [Nullable]
        [Key(18)]
        public string DeletedUser { get; set; }

        [Column(Order = 20)]
        [ColumnType("integer")]
        [Nullable]
        [Key(19)]
        public int? Version { get; set; }

        [Column(Order = 21)]
        [ColumnType("integer")]
        [Nullable]
        [Key(20)]
        public int? InheritedId { get; set; }

        [Column(Order = 22)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "The Preservation import that created the row, or that logically deleted it as the first step of replacing the configuration, so a rolled back or restored import can find what it touched. Null for a row neither created nor deleted by an import.")]
        [Key(21)]
        public int? ImportId { get; set; }

        [Association(ThisKey = "TenantRegistryId", OtherKey = "Id", CanBeNull = true)]
        [Key(22)]
        public TenantRegistry TenantRegistry { get; set; }

        [Association(ThisKey = "Id", OtherKey = "GraphRegistryId", CanBeNull = true)]
        [Key(23)]
        public IEnumerable<GraphRegistryEdge> GraphRegistryEdge { get; set; }

        [Association(ThisKey = "Guid", OtherKey = "GraphRegistryGuid", CanBeNull = true)]
        [Key(24)]
        public IEnumerable<GraphRegistryRole> GraphRegistryRole { get; set; }

        [Column(Order = 23)]
        [ColumnType("character varying(500)")]
        [Nullable]
        [ColumnComment(
            "Optional free text the user enters to describe what this Graph Registry is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.")]
        [Key(25)]
        public string Description { get; set; }

        [Column(Order = 24)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "Unit of the time window the canvas opens with: d days, m months of 30 days, y years of 365 days. Read with DefaultWindowValue.")]
        [Key(26)]
        public string DefaultWindowInterval { get; set; }

        [Column(Order = 25)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "How many DefaultWindowInterval units the time window the canvas opens with lasts. Null means 30 days.")]
        [Key(27)]
        public int? DefaultWindowValue { get; set; }
    }
}