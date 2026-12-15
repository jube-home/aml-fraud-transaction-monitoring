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
        "Notes added to a case by a user, optionally carrying the action taken and the priority set at the time. ActionId and PriorityId are references to the workflow's own configured rows, not fixed enumerations.")]
    [PrimaryKeyConstraint("PK_CaseNote")]
    [ForeignKeyConstraint("FK_CaseNote_CaseId_Case_Id", ["CaseId"], "Case", ["Id"])]
    [TableIndex("IX_CaseNote_AskJoobyConversationId", ["AskJoobyConversationId"],
        Predicate = "\"AskJoobyConversationId\" IS NOT NULL")]
    [TableIndex("IX_CaseNote_CaseId_Fixed", ["CaseId"], Unique = true, Predicate = "\"FixedDate\" IS NOT NULL")]
    [TableIndex("IX_CaseNote_CaseId_Id", ["CaseId", "Id"])]
    [TableIndex("IX_CaseNote_CaseKey_CaseKeyValue", ["CaseKey", "CaseKeyValue"])]
    [TableIndex("IX_CaseNote_CaseKey_CaseKeyValue_KindId", ["CaseKey", "CaseKeyValue", "KindId"])]
    [TableIndex("UX_CaseNote_Narrative_CaseId_Version", ["CaseId", "Version"], Unique = true,
        Predicate = "\"KindId\" = 2")]
    public class CaseNote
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
        [ColumnType("text")]
        [Nullable]
        [Key(1)]
        public string Note { get; set; }

        [Column(Order = 3)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "Foreign key to CaseWorkflowAction.Id, not an enumeration. Actions are rows each tenant configures against a case workflow, so the meaning of a given integer differs between workflows and between tenants. Join to CaseWorkflowAction for the name.")]
        [Key(2)]
        public int? ActionId { get; set; }

        [Column(Order = 4)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Foreign key to CaseWorkflowPriority.Id, not an enumeration. Priorities are rows each tenant configures against a case workflow, so the meaning of a given integer differs between workflows and between tenants. Join to CaseWorkflowPriority for the name.")]
        [Key(3)]
        public int? PriorityId { get; set; }

        [Column(Order = 5)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(4)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 6)]
        [ColumnType("text")]
        [Nullable]
        [Key(5)]
        public string CaseKey { get; set; }

        [Column(Order = 7)]
        [ColumnType("text")]
        [Nullable]
        [Key(6)]
        public string CreatedUser { get; set; }

        [Column(Order = 8)]
        [ColumnType("text")]
        [Nullable]
        [Key(7)]
        public string CaseKeyValue { get; set; }

        [Column(Order = 9)]
        [ColumnType("integer")]
        [Nullable]
        [Key(8)]
        public int? CaseId { get; set; }

        [Column(Order = 10)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnDefault("1")]
        [ColumnComment(
            "Who wrote the note. 1 User (a person, through the Decide note or an upload), 2 System (written by Jube itself, for example the note created for each migrated document), 3 AskJooby (the hourly narrative or a research question). Only the server sets 2 and 3, never a caller.")]
        [Key(10)]
        public int SourceId { get; set; } = 1;

        [Column(Order = 11)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnDefault("1")]
        [ColumnComment(
            "What the note is. 1 Note (a person's note, which may carry files; the chat agent also writes these, flagged AskJooby), 2 Narrative (the AskJooby case narrative, one row per version), 4 Document (carries uploaded files). Research is its own record, CaseResearch.")]
        [Key(11)]
        public int KindId { get; set; } = 1;

        [Column(Order = 12)]
        [ColumnType("boolean")]
        [NotNull]
        [ColumnDefault("false")]
        [ColumnComment(
            "True when the author marked their own note as a finding, which later feeds report narratives as an analyst-verified fact.")]
        [Key(13)]
        public bool IsFinding { get; set; }

        [Column(Order = 13)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnDefault("1")]
        [ColumnComment(
            "Revision number within a Case for a Narrative note, starting at 1. Always 1 for any other kind. Unique per Case among Narrative notes.")]
        [Key(14)]
        public int Version { get; set; } = 1;

        [Column(Order = 14)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "The Id of the earlier Narrative note this revision replaces, forming the revision chain. Null for the first version and for every other kind.")]
        [Key(15)]
        public int? SupersedesNoteId { get; set; }

        [Column(Order = 15)]
        [ColumnType("character varying(64)")]
        [Nullable]
        [ColumnComment(
            "SHA-256 of the case facts (activations, journal transactions, notes other than those written by AskJooby, and status) a Narrative note was written from. A new Narrative is written only when the current hash differs from this one.")]
        [Key(16)]
        public string FactsHash { get; set; }

        [Column(Order = 16)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "The recorded AskJooby run a Narrative note was generated from, so the run can be audited and later linked from chat history. Null for every other note.")]
        [Key(19)]
        public int? AskJoobyConversationId { get; set; }

        [Column(Order = 17)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "The person who approved and fixed this Narrative version. Null when the version is not fixed and for every other kind of note. A fixed Narrative is stepped over by the narrative job before any new version is considered, and is the Narrative the regulatory report uses.")]
        [Key(20)]
        public string FixedUser { get; set; }

        [Column(Order = 18)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment(
            "When this Narrative version was fixed, in UTC. Null when the version is not fixed. At most one version of a case is fixed at a time, enforced by a partial unique index on CaseId.")]
        [Key(21)]
        public DateTime? FixedDate { get; set; }

        [Column(Order = 19)]
        [ColumnType("character varying(16)")]
        [Nullable]
        [ColumnComment(
            "For a case narrative written by Ask Jooby, the short fingerprint of the Narrative scoped prompt additions that were appended to its prompt. Null when there were none, and for every note that is not a generated narrative.")]
        [Key(22)]
        public string PromptAdditionsHash { get; set; }

        [Association(ThisKey = "CaseId", OtherKey = "Id", CanBeNull = true)]
        [Key(9)]
        public Case Case { get; set; }
    }
}