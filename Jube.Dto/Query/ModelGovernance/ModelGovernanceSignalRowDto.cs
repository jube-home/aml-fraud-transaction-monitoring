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

using System.ComponentModel;
using MessagePack;

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.Dto.Query.ModelGovernance
{
    [Description(
        "One signal of a model over the period or over one month of it: all transactions, one activation rule, or one score at its threshold, with how many transactions it fired on and how many of those carry each transaction tag.")]
    [MessagePackObject]
    public class ModelGovernanceSignalRowDto
    {
        [Description(
            "0 All transactions of the model, 1 Exhaustive adaptation score, 2 Advanced Analytics adaptation score, 3 HTTP Adaptation score, 5 Activation rule.")]
        [Key(0)]
        public int SourceId { get; set; }

        [Description("The name of the activation rule or score; empty for all transactions.")]
        [Key(1)]
        public string Name { get; set; } = string.Empty;

        [Description(
            "The month, as yyyy-MM, when the row is one month of the period; empty when it is the whole period.")]
        [Key(2)]
        public string Month { get; set; } = string.Empty;

        [Description(
            "Scores only: 2 Exhaustive adaptation, 3 Advanced Analytics trained model, 4 HTTP Adaptation; the kind of the governed model that produces the score.")]
        [Key(3)]
        public int? ModelKindId { get; set; }

        [Description("Scores only: Guid of the governed model that produces the score.")]
        [Key(4)]
        public Guid? ModelGuid { get; set; }

        [Description("Scores only: the approved monitoring threshold of the score, or 0.5.")]
        [Key(5)]
        public double? Threshold { get; set; }

        [Description("Transactions the model processed in the period or month.")]
        [Key(6)]
        public int Transactions { get; set; }

        [Description(
            "Transactions the signal was observed on: for a score, those that carry the score; otherwise the same as Transactions.")]
        [Key(7)]
        public int Observed { get; set; }

        [Description(
            "Transactions the signal fired on: all of them for all transactions, those an activation rule matched, or those whose score breached its threshold. A score breach is not an activation; only an activation rule activates.")]
        [Key(8)]
        public int Fired { get; set; }

        [Description("Of the fired transactions, those held for review when they were processed.")]
        [Key(9)]
        public int Held { get; set; }

        [Description("Of the fired transactions, those declined when they were processed.")]
        [Key(10)]
        public int Declined { get; set; }

        [Description("Of the fired transactions, those carrying no transaction tag.")]
        [Key(11)]
        public int Untagged { get; set; }

        [Description(
            "Of the fired transactions, how many carry each transaction tag, in the order of the Tags of the analysis. A transaction with several tags counts under each.")]
        [Key(12)]
        public List<int> TagCounts { get; set; } = [];
    }
}