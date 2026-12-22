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
        "Superseded by AskJoobyPromptAddition, which is per tenant, versioned and edited in the application. The rows here were copied into the first tenant when that table was created. Nothing reads this table any more and it is kept for one release so the record of what the instance was told survives.")]
    [PrimaryKeyConstraint("PK_AskJoobyErrata")]
    public class AskJoobyErrata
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
        [ColumnType("character varying(255)")]
        [Nullable]
        [ColumnComment(
            "The agent type this erratum is for, matched exactly against the agent's own system name such as model-admin. Null means every agent receives it.")]
        [Key(1)]
        public string Affects { get; set; }

        [Column(Order = 3)]
        [ColumnType("character varying(4000)")]
        [NotNull]
        [ColumnComment(
            "The erratum itself, written as plain prompt text addressed to the model: what is wrong, what to do instead, and anything it must not assume.")]
        [Key(2)]
        public string Body { get; set; }

        [Column(Order = 4)]
        [ColumnType("boolean")]
        [NotNull]
        [ColumnDefault("true")]
        [ColumnComment(
            "True while the erratum is still in force and is rendered into every agent's prompt; false once the underlying problem is fixed.")]
        [Key(3)]
        public bool Active { get; set; }

        [Column(Order = 5)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(4)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 6)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [Key(5)]
        public string CreatedUser { get; set; }
    }
}