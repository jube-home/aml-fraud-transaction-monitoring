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

using System.Text.Json;
using Jube.Dto.Repository.EntityRiskRating;
using RequestPoco = Jube.Data.Poco.EntityRiskRatingRequest;
using RulePoco = Jube.Data.Poco.EntityRiskRating;

namespace Jube.Service.Repository.EntityRiskRating
{
    internal static class EntityRiskRatingMapper
    {
        public static EntityRiskRatingRequestDto ToDto(RequestPoco row)
        {
            return new EntityRiskRatingRequestDto
            {
                Guid = row.Guid, KeyName = row.KeyName, KeyValue = row.KeyValue, TierId = row.TierId,
                Score = row.Score,
                ReviewByDate = row.ReviewByDate is null
                    ? null
                    : DateTime.SpecifyKind(row.ReviewByDate.Value, DateTimeKind.Utc),
                Reason = row.Reason, BasedOnVersion = row.BasedOnVersion, StateId = row.StateId,
                ResultingVersion = row.ResultingVersion, RequestedUser = row.RequestedUser,
                RequestedDate = DateTime.SpecifyKind(row.RequestedDate, DateTimeKind.Utc),
                DecidedUser = row.DecidedUser,
                DecidedDate = row.DecidedDate is null
                    ? null
                    : DateTime.SpecifyKind(row.DecidedDate.Value, DateTimeKind.Utc),
                DecisionNote = row.DecisionNote, SuggestedTierId = row.SuggestedTierId,
                Evidence = row.EvidenceJson is null
                    ? null
                    : JsonSerializer.Deserialize<EntityRiskRatingEvidenceDto>(row.EvidenceJson)
            };
        }

        public static EntityRiskRatingDto ToDto(RulePoco row)
        {
            return new EntityRiskRatingDto
            {
                KeyName = row.KeyName,
                KeyValue = row.KeyValue,
                Version = row.Version,
                TierId = row.TierId,
                Score = row.Score,
                SourceId = row.SourceId,
                Reason = row.Reason,
                ReviewByDate = row.ReviewByDate is null
                    ? null
                    : DateTime.SpecifyKind(row.ReviewByDate.Value, DateTimeKind.Utc),
                CreatedUser = row.CreatedUser,
                CreatedDate = DateTime.SpecifyKind(row.CreatedDate, DateTimeKind.Utc)
            };
        }
    }
}