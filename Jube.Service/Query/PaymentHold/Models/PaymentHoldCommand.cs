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
using Jube.Dto.Options;
using CaseRow = Jube.Data.Poco.Case;

namespace Jube.Service.Query.PaymentHold.Models
{
    internal sealed record PaymentHoldCommand(
        bool Release,
        int EntityAnalysisModelId,
        Guid EntityAnalysisModelInstanceEntryGuid,
        EntityAnalysisModelReleaseHook? Hook,
        IReadOnlyDictionary<string, string?> Payload,
        string? RangeName,
        int Elevation,
        string Reason,
        string Actor,
        HoldDecisionOrigin Origin,
        CaseRow? Case = null,
        int? RequestId = null,
        List<string>? Approvers = null);
}
