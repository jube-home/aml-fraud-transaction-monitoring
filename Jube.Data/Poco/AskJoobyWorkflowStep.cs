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
        "An agent's own statement about where a graph-directed workflow has got to, scoped to the conversation rather than to a run, because a workflow outlives the turn that began it: a build stopped at step four by a spent budget has to restart at step five, and a run ends with the turn. Append only -- a correction is a later row, not an edit -- so the sequence of what an agent believed, and when, survives for an audit.")]
    [PrimaryKeyConstraint("PK_AskJoobyWorkflowStep")]
    [TableIndex("IX_AskJoobyWorkflowStep_AskJoobyConversationId_WorkflowId", ["AskJoobyConversationId", "WorkflowId"])]
    public class AskJoobyWorkflowStep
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
        public int? AskJoobyConversationId { get; set; }

        [Column(Order = 3)]
        [ColumnType("integer")]
        [Nullable]
        [Key(2)]
        public int? TenantRegistryId { get; set; }

        [Column(Order = 4)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [ColumnComment(
            "The graph this step belongs to, as GraphWorkflow.Id -- for example velocity-and-volume. Not a foreign key: the workflows are compiled into the binary rather than stored, so the id is resolved against RuleTaxonomyWorkflows and PlatformOpsWorkflows at read time and a row naming a workflow that no longer exists is reported as such rather than silently dropped.")]
        [Key(3)]
        public string WorkflowId { get; set; }

        [Column(Order = 5)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [ColumnComment(
            "The step within that graph, as GraphWorkflowNode.Id. Resolved the same way as WorkflowId and with the same consequence when a graph is re-cut and a node is renamed: the row stays, and says plainly that it refers to a step that is no longer in the graph.")]
        [Key(4)]
        public string NodeId { get; set; }

        [Column(Order = 6)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "1 where the agent states the step is done, 0 where it states it is not. The zero case is the reason this column exists rather than the row's presence being the signal: completion is also inferred, by matching the node's catalogued operations against the tool calls the conversation actually made, and an agent must be able to overrule a wrong inference. A stated value always wins over an inferred one, in either direction.")]
        [Key(5)]
        public short? Completed { get; set; }

        [Column(Order = 7)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "Why the agent said what it said, in its own words. Carried because the interesting rows are the corrections -- a step the tool calls suggest was done and the agent says was not -- and a correction with no reason on it is indistinguishable from a mistake.")]
        [Key(6)]
        public string Note { get; set; }

        [Column(Order = 8)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(7)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 9)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [Key(8)]
        public string CreatedUser { get; set; }
    }
}