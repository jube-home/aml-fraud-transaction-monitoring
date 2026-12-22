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

using Jube.Data.Poco;
using Jube.Dto.Repository.FirstResponderInstance;
using Jube.Service.Query.FirstResponder;
using Microsoft.Extensions.Localization;

namespace Jube.Service.Repository.FirstResponderInstance
{
    internal static class FirstResponderInstanceMapper
    {
        internal static FirstResponderInstanceDto ToDto(Data.Poco.FirstResponderInstance model)
        {
            return new FirstResponderInstanceDto
            {
                Guid = model.Guid,
                StatusId = model.StatusId,
                WindowFromDate = model.WindowFromDate,
                WindowToDate = model.WindowToDate,
                ChecksEvaluated = model.ChecksEvaluated,
                AlertCount = model.AlertCount,
                NoteCount = model.NoteCount,
                SourcesFailed = model.SourcesFailed,
                ResultsDropped = model.ResultsDropped,
                CatalogueHash = model.CatalogueHash,
                ThresholdHash = model.ThresholdHash,
                Progress = model.Progress,
                Error = model.Error,
                CreatedUser = model.CreatedUser,
                CreatedDate = model.CreatedDate,
                StartedDate = model.StartedDate,
                CompletedDate = model.CompletedDate,
                ContrastFromDate = model.ContrastFromDate,
                ContrastToDate = model.ContrastToDate,
                NewAlertCount = model.NewAlertCount,
                CancelRequested = model.CancelRequested == 1
            };
        }

        internal static FirstResponderInstanceResultDto ToDto(FirstResponderResult model, IStringLocalizer catalogue)
        {
            var known = FirstResponderCatalogue.TryGet(model.CheckKey, out var check);

            return new FirstResponderInstanceResultDto
            {
                Id = model.Id,
                CheckKey = model.CheckKey,
                Title = known ? FirstResponderCatalogueText.Title(catalogue, check) : model.CheckKey,
                Meaning = known ? FirstResponderCatalogueText.Meaning(catalogue, check) : string.Empty,
                FamilyId = model.FamilyId,
                SeverityId = model.SeverityId,
                Subject = model.Subject,
                Value = model.Value,
                Threshold = model.Threshold,
                ComparisonId = model.ComparisonId,
                ThresholdSourceId = model.ThresholdSourceId,
                Unit = model.Unit,
                SampleCount = model.SampleCount,
                BaselineMean = model.BaselineMean,
                BaselineStandardDeviation = model.BaselineStandardDeviation,
                CreatedDate = model.CreatedDate,
                ContrastValue = model.ContrastValue,
                ContrastMatched = model.ContrastMatched is null ? null : model.ContrastMatched == 1
            };
        }
    }
}