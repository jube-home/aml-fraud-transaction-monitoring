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
        "One request the web application firewall matched against a signature, with where it came from, what matched and what was done about it.")]
    [PrimaryKeyConstraint("PK_WafAttack")]
    [TableIndex("IX_WafAttack_Action", ["Action"])]
    [TableIndex("IX_WafAttack_Category", ["Category"])]
    [TableIndex("IX_WafAttack_Category_Trgm", ["(lower(\"Category\")) gin_trgm_ops"], Method = "gin")]
    [TableIndex("IX_WafAttack_CreatedDate", ["CreatedDate"])]
    [TableIndex("IX_WafAttack_MatchedField_Trgm", ["(lower(\"MatchedField\")) gin_trgm_ops"], Method = "gin")]
    [TableIndex("IX_WafAttack_MatchedValue_Trgm", ["(lower(\"MatchedValue\")) gin_trgm_ops"], Method = "gin")]
    [TableIndex("IX_WafAttack_RemoteIp", ["RemoteIp"])]
    [TableIndex("IX_WafAttack_RemoteIp_Trgm", ["(lower(\"RemoteIp\")) gin_trgm_ops"], Method = "gin")]
    [TableIndex("IX_WafAttack_Route_Trgm", ["(lower(\"Route\")) gin_trgm_ops"], Method = "gin")]
    [TableIndex("IX_WafAttack_SignatureName", ["SignatureName"])]
    [TableIndex("IX_WafAttack_SignatureName_Trgm", ["(lower(\"SignatureName\")) gin_trgm_ops"], Method = "gin")]
    [TableIndex("IX_WafAttack_Transport", ["Transport"])]
    [TableIndex("IX_WafAttack_UserName", ["UserName"])]
    [TableIndex("IX_WafAttack_UserName_Trgm", ["(lower(\"UserName\")) gin_trgm_ops"], Method = "gin")]
    public class WafAttack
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
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(1)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 3)]
        [ColumnType("text")]
        [Nullable]
        [Key(2)]
        public string Transport { get; set; }

        [Column(Order = 4)]
        [ColumnType("text")]
        [Nullable]
        [Key(3)]
        public string Route { get; set; }

        [Column(Order = 5)]
        [ColumnType("text")]
        [Nullable]
        [Key(4)]
        public string Method { get; set; }

        [Column(Order = 6)]
        [ColumnType("text")]
        [Nullable]
        [Key(5)]
        public string RemoteIp { get; set; }

        [Column(Order = 7)]
        [ColumnType("text")]
        [Nullable]
        [Key(6)]
        public string UserName { get; set; }

        [Column(Order = 8)]
        [ColumnType("integer")]
        [Nullable]
        [Key(7)]
        public int? WafSignatureId { get; set; }

        [Column(Order = 9)]
        [ColumnType("text")]
        [Nullable]
        [Key(8)]
        public string SignatureName { get; set; }

        [Column(Order = 10)]
        [ColumnType("text")]
        [Nullable]
        [Key(9)]
        public string Category { get; set; }

        [Column(Order = 11)]
        [ColumnType("text")]
        [Nullable]
        [Key(10)]
        public string MatchedField { get; set; }

        [Column(Order = 12)]
        [ColumnType("text")]
        [Nullable]
        [Key(11)]
        public string MatchedValue { get; set; }

        [Column(Order = 13)]
        [ColumnType("text")]
        [Nullable]
        [Key(12)]
        public string Action { get; set; }

        [Column(Order = 14)]
        [ColumnType("text")]
        [Nullable]
        [Key(13)]
        public string CorrelationId { get; set; }

        [Column(Order = 15)]
        [ColumnType("text")]
        [Nullable]
        [Key(14)]
        public string Instance { get; set; }
    }
}