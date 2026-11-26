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

using Jube.Data.Context;
using Jube.Data.Query.GetModelGovernanceInventoryQuery;
using Jube.Data.Query.GetModelGovernanceSubjectQuery;
using Jube.Data.Repository;
using Jube.Dto.Options;
using Jube.Dto.Query.ModelGovernance;
using Jube.Service.Observability;
using Jube.Service.Query.ModelGovernance.Models;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Security;
using LinqToDB;
using LinqToDB.Async;
using log4net;
using CaseExceptions = Jube.Service.Exceptions.Repository.Case;

namespace Jube.Service.Query.ModelGovernance
{
    internal static class ModelGovernanceMapper
    {
        public static ModelGovernanceRecordDto ToDto(Jube.Data.Poco.ModelGovernanceRecord row)
        {
            return new ModelGovernanceRecordDto
            {
                KindId = row.KindId, ModelGuid = row.ModelGuid, Version = row.Version, OwnerUser = row.OwnerUser,
                IntendedPurpose = row.IntendedPurpose, RiskTierId = row.RiskTierId,
                HumanOversight = row.HumanOversight,
                NextReviewDate = row.NextReviewDate is null
                    ? null
                    : DateTime.SpecifyKind(row.NextReviewDate.Value, DateTimeKind.Utc),
                CreatedUser = row.CreatedUser, CreatedDate = DateTime.SpecifyKind(row.CreatedDate, DateTimeKind.Utc)
            };
        }
    }
}
