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

using Jube.Dto.Options;
using Jube.Dto.Repository.Preservation;
using Jube.Resources;
using Jube.Service.Exceptions.Repository.Preservation;
using Jube.Service.Repository.PreservationOperation.Models;

namespace Jube.Service.Repository.PreservationOperation
{
    internal static class PreservationOperationOutcomes
    {
        public static PreservationOperationOutcome Of(Exception exception, bool nodeStopping, bool cancelRequested)
        {
            return exception switch
            {
                OperationCanceledException when nodeStopping =>
                    new PreservationOperationOutcome(PreservationOperationStatus.Pending),
                OperationCanceledException when cancelRequested =>
                    new PreservationOperationOutcome(PreservationOperationStatus.Cancelled),
                ForbiddenException e => Rejected(e.Message, "Forbidden"),
                NotAuthenticatedException e => Rejected(e.Message, "Forbidden"),
                InvalidPreservationFileException e => Rejected(e.Message, "InvalidFile"),
                PackageTooLargeException e => Rejected(e.Message, "TooLarge"),
                ProcessDefinitionRefusedPreservationException e => new PreservationOperationOutcome(
                    PreservationOperationStatus.Rejected,
                    new PreservationRefusalDto
                    {
                        Message = e.Message, DefinitionKey = e.DefinitionKey, Codes = [.. e.FindingCodes]
                    }),
                BeforeImportSnapshotFailedPreservationException e => Rejected(e.Message, e.Code),
                PackageScanRefusedPreservationException e => Rejected(e.Message, e.Code),
                ExportRefusedPreservationException e => Rejected(e.Message, e.Code, e.Reason.ToString(),
                    e.OptionKey),
                _ => new PreservationOperationOutcome(PreservationOperationStatus.Failed,
                    ErrorResource: PreservationResources.OperationFailed)
            };
        }

        private static PreservationOperationOutcome Rejected(string message, params string[] codes)
        {
            return new PreservationOperationOutcome(PreservationOperationStatus.Rejected,
                new PreservationRefusalDto { Message = message, Codes = [.. codes] });
        }
    }
}
