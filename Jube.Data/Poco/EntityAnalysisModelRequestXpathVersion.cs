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
        "Audit history for EntityAnalysisModelRequestXpath. On update the superseded EntityAnalysisModelRequestXpath row is copied here before the live row is overwritten, so this holds previous states and never the current one, and the live row carries a Version one ahead of the newest row here. EntityAnalysisModelRequestXpathId points back at the live row. See EntityAnalysisModelRequestXpath for what the columns mean.")]
    [PrimaryKeyConstraint("PK_EntityAnalysisModelRequestXpathVersion")]
    [ForeignKeyConstraint("FK_EntityAnalysisModelRequestXpathVersion_EntityAnalysisModelRe",
        ["EntityAnalysisModelRequestXpathId"], "EntityAnalysisModelRequestXpath", ["Id"])]
    public class EntityAnalysisModelRequestXpathVersion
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
        [Nullable]
        [Key(1)]
        public int? EntityAnalysisModelRequestXpathId { get; set; }

        [Column(Order = 3)]
        [ColumnType("integer")]
        [Nullable]
        [Key(2)]
        public int? EntityAnalysisModelId { get; set; }

        [Column(Order = 4)]
        [ColumnType("text")]
        [Nullable]
        [Key(3)]
        public string Name { get; set; }

        [Column(Order = 5)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Datatype the value extracted from the request payload is treated as, which governs what rules may predicate on it. 1=String, 2=Integer, 3=Float, 4=Date, 5=Boolean, 6=Latitude, 7=Longitude, 8=IP. Latitude and Longitude are Float in effect; IP is String in effect and is looked up for IP intelligence when a Svirfd entry of the model names it.")]
        [Key(4)]
        public int? DataTypeId { get; set; }

        [Column(Order = 6)]
        [ColumnType("text")]
        [Nullable]
        [Key(5)]
        public string XPath { get; set; }

        [Column(Order = 7)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Whether the entry participates at runtime. Nullable smallint, not a boolean: 1 is active, 0 is inactive, and NULL means it was never set and is treated as inactive. Independent of \"Deleted\" -- an active row can still be deleted, and a live row can be inactive.")]
        [Key(6)]
        public byte? Active { get; set; }

        [Column(Order = 8)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Whether the entry is locked against editing in the user interface. Nullable smallint, not a boolean: 1 is locked, 0 or NULL is editable. Has no effect on runtime behaviour.")]
        [Key(7)]
        public byte? Locked { get; set; }

        [Column(Order = 9)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Whether this field is a search key, meaning values are indexed and cached for lookup by that key. Nullable smallint, not a boolean: 1 is a search key, 0 or NULL is not.")]
        [Key(8)]
        public byte? SearchKey { get; set; }

        [Column(Order = 10)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(9)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 11)]
        [ColumnType("text")]
        [Nullable]
        [Key(10)]
        public string CreatedUser { get; set; }

        [Column(Order = 12)]
        [ColumnType("integer")]
        [Nullable]
        [Key(11)]
        public int? InheritedId { get; set; }

        [Column(Order = 13)]
        [ColumnType("integer")]
        [Nullable]
        [Key(12)]
        public int? Version { get; set; }

        [Column(Order = 14)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(13)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 15)]
        [ColumnType("text")]
        [Nullable]
        [Key(14)]
        public string DeletedUser { get; set; }

        [Column(Order = 16)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test (\"Deleted\" = 0 OR \"Deleted\" IS NULL) for live rows; testing \"Deleted\" = 0 alone silently returns nothing on live data.")]
        [Key(15)]
        public byte? Deleted { get; set; }

        [Column(Order = 17)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(16)]
        public byte? SearchKeyCache { get; set; }

        [Column(Order = 18)]
        [ColumnType("text")]
        [Nullable]
        [Key(17)]
        public string SearchKeyCacheInterval { get; set; }

        [Column(Order = 19)]
        [ColumnType("integer")]
        [Nullable]
        [Key(18)]
        public int? SearchKeyCacheValue { get; set; }

        [Column(Order = 20)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Whether this entry's value is returned in the real-time response payload of an invocation. Nullable smallint, not a boolean: 1 returns it, 0 or NULL withholds it.")]
        [Key(19)]
        public byte? ResponsePayload { get; set; }

        [Column(Order = 32)]
        [ColumnType("text")]
        [Nullable]
        [Key(20)]
        public string SearchKeyTtlInterval { get; set; }

        [Column(Order = 33)]
        [ColumnType("text")]
        [Nullable]
        [Key(21)]
        public int? SearchKeyTtlIntervalValue { get; set; }

        [Column(Order = 21)]
        [ColumnType("text")]
        [Nullable]
        [Key(22)]
        public string SearchKeyCacheTtlInterval { get; set; }

        [Column(Order = 22)]
        [ColumnType("integer")]
        [Nullable]
        [Key(23)]
        public int? SearchKeyCacheTtlValue { get; set; }

        [Column(Order = 24)]
        [ColumnType("integer")]
        [Nullable]
        [Key(24)]
        public int? SearchKeyCacheFetchLimit { get; set; }

        [Column(Order = 25)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "Whether this entry's value is written to the reporting/archive table for later analysis. Nullable smallint, not a boolean: 1 writes it, 0 or NULL does not.")]
        [Key(25)]
        public byte? ReportTable { get; set; }

        [Column(Order = 26)]
        [ColumnType("integer")]
        [Nullable]
        [Key(26)]
        public byte? SearchKeyCacheSample { get; set; }

        [Column(Order = 28)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(27)]
        public byte? EnableOverride { get; set; }

        [Column(Order = 27)]
        [ColumnType("text")]
        [Nullable]
        [Key(28)]
        public string DefaultValue { get; set; }

        [Column(Order = 34)]
        [ColumnType("integer")]
        [Nullable]
        [Key(29)]
        public int? SearchKeyFetchLimit { get; set; }

        [Column(Order = 29)]
        [ColumnType("uuid")]
        [Nullable]
        [Key(30)]
        public Guid Guid { get; set; }

        [Column(Order = 35)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Whether values for this field are cached. Nullable smallint, not a boolean: 1 caches, 0 or NULL does not.")]
        [Key(31)]
        public byte? Cache { get; set; }

        [Column(Order = 36)]
        [ColumnType("integer")]
        [Nullable]
        [Key(33)]
        public int? CacheIndexId { get; set; }

        [Column(Order = 37)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Field level encryption applied before the value is stored and archived. 0=None, 1=Deterministic (equal plaintexts encrypt alike, so the value stays searchable and groupable), 2=Random (not searchable). NULL behaves as 0.")]
        [Key(34)]
        public byte? EncryptionId { get; set; }

        [Column(Order = 38)]
        [ColumnType("character varying(500)")]
        [Nullable]
        [ColumnComment(
            "The Description the Request X Path carried at the moment this superseded version was copied out of the live row in EntityAnalysisModelRequestXpath.")]
        [Key(35)]
        public string Description { get; set; }

        [Column(SkipOnInsert = true, SkipOnUpdate = true, Order = 23)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Where in the request the value is taken from. 1=Body, the JSON post body. Shares its numbering with ReferenceDatePayloadLocationTypeId on EntityAnalysisModel.")]
        [IgnoreMember]
        public byte? PayloadLocationTypeId { get; set; }

        [Column(SkipOnInsert = true, SkipOnUpdate = true, Order = 30)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [IgnoreMember]
        public DateTime? UpdatedDate { get; set; }

        [Column(SkipOnInsert = true, SkipOnUpdate = true, Order = 31)]
        [ColumnType("text")]
        [Nullable]
        [IgnoreMember]
        public string UpdatedUser { get; set; }
    }
}