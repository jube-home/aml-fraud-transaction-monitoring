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
using System.Collections.Generic;
using Jube.HttpAdaptationProtocol;
using Svirfd;

namespace Jube.Engine.EntityAnalysisModelInvoke.Replay
{
    public sealed class ReplayArchivedTransaction
    {
        public Guid EntityAnalysisModelInstanceEntryGuid { get; init; }
        public DateTime ReferenceDate { get; init; }
        public DateTime CreatedDate { get; init; }
        public DateTime? ResponseElevationCreatedDate { get; init; }
        public DateTime? ArchivedDate { get; init; }
        public string[] Tag { get; init; } = [];
        public IReadOnlyDictionary<string, double> TtlCounter { get; init; } = new Dictionary<string, double>();

        public IReadOnlyDictionary<string, Adaptation> HttpAdaptation { get; init; } =
            new Dictionary<string, Adaptation>();

        public IReadOnlyDictionary<string, IpResponse> Svirfd { get; init; } = new Dictionary<string, IpResponse>();

        public IReadOnlyDictionary<string, double> Abstraction { get; init; } = new Dictionary<string, double>();

        public IReadOnlyDictionary<string, ReplayArchivedActivation> Activation { get; init; } =
            new Dictionary<string, ReplayArchivedActivation>();

        public IReadOnlyDictionary<string, ReplayArchivedActivation> ShadowActivation { get; init; } =
            new Dictionary<string, ReplayArchivedActivation>();

        public ReplayArchivedElevation ResponseElevation { get; init; } = new(0, null, null, null, null);
        public int? PrevailingActivationRuleId { get; init; }
        public string PrevailingActivationRuleName { get; init; }
        public int ActivationRuleCount { get; init; }
    }
}
