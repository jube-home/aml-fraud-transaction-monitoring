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

namespace Jube.Dto.Query.CaseKeyJournal
{
    [Description("What a model produced for the transaction, with the full account of how.")]
    [MessagePackObject]
    public class CaseKeyJournalAdaptationDto
    {
        [Description("Where the adaptation comes from as an integer: 1 Exhaustive, 2 Advanced, 3 Http.")]
        [Key(0)]
        public int SourceId { get; set; }

        [Description("Name of the adaptation.")]
        [Key(1)]
        public string Name { get; set; } = string.Empty;

        [Description("The score the model produced. Null when it failed.")]
        [Key(2)]
        public double? Value { get; set; }

        [Description("Why the model produced no score, when it failed.")]
        [Key(3)]
        public string? Error { get; set; }

        [Description("A plain-language label for the adaptation, when the engine recorded one.")]
        [Key(4)]
        public string? HumanLabel { get; set; }

        [Description("The engine's sentence on what the score means, when it recorded one.")]
        [Key(5)]
        public string? Narrative { get; set; }

        [Description("The model as it was when it scored. Null when the engine recorded no detail.")]
        [Key(6)]
        public CaseKeyJournalAdaptationModelDto? Model { get; set; }

        [Description("Whether the score crossed the threshold. Null when the engine recorded no detail.")]
        [Key(7)]
        public CaseKeyJournalAdaptationResultDto? Result { get; set; }

        [Description("How far the score can be read as a probability. Null when the engine recorded none.")]
        [Key(8)]
        public CaseKeyJournalCalibrationDto? Calibration { get; set; }

        [Description("How much each input moved the score. Null when the engine recorded none.")]
        [Key(9)]
        public CaseKeyJournalContributionDto? Contribution { get; set; }

        [Description("The decision path, empty when the model has no path, as only tree and rule models do.")]
        [Key(10)]
        public List<CaseKeyJournalJourneyNodeDto> Journey { get; set; } = [];
    }
}