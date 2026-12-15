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
        "A template of a ready-made BPMN process or DMN decision table the platform ships: the product copy of a ProcessDefinition and of its first approved ProcessDefinitionVersion, copied into a tenant when its administrator provisions the default processes. Global, so it holds no tenant, and written only when the database is migrated. The outputs of the deployment guard are stored with the document because the copy is SQL and the guard is code. A copy into a tenant carries the Guid of its template in ProcessDefinition.DefaultTemplateGuid.")]
    [PrimaryKeyConstraint("PK_DefaultProcessDefinition")]
    [TableIndex("UX_DefaultProcessDefinition_Guid", ["Guid"], Unique = true)]
    [TableIndex("UX_DefaultProcessDefinition_Kind_Key", ["KindId", "Key"], Unique = true)]
    public class DefaultProcessDefinition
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
        [ColumnComment(
            "The stable identity of the template, the same on every install: the md5 of the template table name, the kind and the Key as a Guid, written as a literal in the seed.")]
        [Key(1)]
        public Guid Guid { get; set; }

        [Column(Order = 3)]
        [ColumnType("character varying(64)")]
        [NotNull]
        [ColumnComment(
            "The BPMN process id or DMN decision id the copy is known by, which other processes call it by, so it is never suffixed or translated. Also the stem of the localisation resource keys Key.Name and Key.Description.")]
        [Key(2)]
        public string Key { get; set; }

        [Column(Order = 4)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnComment("1 for a BPMN process, 2 for a DMN decision table. See ProcessDefinition.KindId.")]
        [Key(3)]
        public short KindId { get; set; }

        [Column(Order = 5)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "What the process is for. See ProcessDefinition.ProcessTypeId. Null for a process with no type.")]
        [Key(4)]
        public short? ProcessTypeId { get; set; }

        [Column(Order = 6)]
        [ColumnType("character varying(100)")]
        [NotNull]
        [ColumnComment(
            "The English name the copy takes in a tenant when no localised name applies. Up to 100 characters.")]
        [Key(5)]
        public string Name { get; set; }

        [Column(Order = 7)]
        [ColumnType("character varying(900)")]
        [NotNull]
        [ColumnComment(
            "The English description of what the process is for. The copy records it after the installer marker in the reason of its approved version. Up to 900 characters, so that with the installer marker it fits the reason column of a version.")]
        [Key(6)]
        public string Description { get; set; }

        [Column(Order = 8)]
        [ColumnType("text")]
        [NotNull]
        [ColumnComment("The BPMN or DMN document itself, as text, exactly as the deployment guard accepted it.")]
        [Key(7)]
        public string Content { get; set; }

        [Column(Order = 9)]
        [ColumnType("character varying(64)")]
        [NotNull]
        [ColumnComment(
            "SHA-256 of Content as lower case hex, as the deployment guard computed it. A copy whose version hash differs from this is out of date and a reset replaces it.")]
        [Key(8)]
        public string ContentHash { get; set; }

        [Column(Order = 10)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnComment("The version of the deployment guard that accepted the document when the template was written.")]
        [Key(9)]
        public int GuardVersion { get; set; }

        [Column(Order = 11)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment("How many days the engine keeps the history of the instances of a copy, as the guard reported.")]
        [Key(10)]
        public int? HistoryTimeToLiveDays { get; set; }

        [Column(Order = 12)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment("JSON array of the external task topics the document uses, as the guard reported.")]
        [Key(11)]
        public string TopicsJson { get; set; }

        [Column(Order = 13)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "JSON array of the process ids the document calls, as the guard reported. Every one is itself a template.")]
        [Key(12)]
        public string CalledKeysJson { get; set; }

        [Column(Order = 14)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "JSON array of the decision ids the document refers to, as the guard reported. Every one is itself a template.")]
        [Key(13)]
        public string DecisionKeysJson { get; set; }

        [Column(Order = 15)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [ColumnComment(
            "The Jube user the service tasks of a copy run as. Null for a decision table and for a process whose service tasks run as the person who started it.")]
        [Key(14)]
        public string RunAsUser { get; set; }

        [Column(Order = 16)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("The order the templates are listed and copied in, ascending.")]
        [Key(15)]
        public int SortOrder { get; set; }

        [Column(Order = 17)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [ColumnComment("UTC. When the template row was written by the migration.")]
        [Key(16)]
        public DateTime CreatedDate { get; set; }

        [Column(Order = 18)]
        [ColumnType("character varying(255)")]
        [NotNull]
        [ColumnComment("Always Administrator: templates are product data.")]
        [Key(17)]
        public string CreatedUser { get; set; }

        [Column(Order = 19)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment(
            "0 while the template is shipped, 1 once it has been withdrawn. A withdrawn template is not copied.")]
        [Key(18)]
        public byte Deleted { get; set; }

        [Column(Order = 20)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("When the template was withdrawn, in UTC.")]
        [Key(19)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 21)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [ColumnComment("Who withdrew the template.")]
        [Key(20)]
        public string DeletedUser { get; set; }
    }
}