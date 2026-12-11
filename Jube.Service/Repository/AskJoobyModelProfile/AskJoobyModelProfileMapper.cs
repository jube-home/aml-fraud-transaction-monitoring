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
using Jube.Dto.Repository.AskJoobyModelProfile;

namespace Jube.Service.Repository.AskJoobyModelProfile
{
    internal static class AskJoobyModelProfileMapper
    {
        internal static AskJoobyModelProfileDto ToDto(Data.Poco.AskJoobyModelProfile model)
        {
            return new AskJoobyModelProfileDto
            {
                Id = model.Id,
                Guid = model.Guid,
                Name = model.Name,
                Description = model.Description,
                Endpoint = model.Endpoint,
                Model = model.Model,
                ApiKeySet = !string.IsNullOrEmpty(model.ProtectedApiKey),
                ThirdParty = model.ThirdParty == 1,
                ThinkingDialectId = model.ThinkingDialectId,
                EnableThinking = model.EnableThinking == 1,
                ThinkingEffort = model.ThinkingEffort,
                PlanningCallThinking = model.PlanningCallThinking == 1,
                Temperature = model.Temperature,
                MaxOutputTokens = model.MaxOutputTokens,
                ContextWindowTokens = model.ContextWindowTokens,
                MemoryTierId = model.MemoryTierId,
                ParameterBillions = model.ParameterBillions,
                InputPricePerMillion = model.InputPricePerMillion,
                OutputPricePerMillion = model.OutputPricePerMillion,
                Baseline = model.Baseline == 1,
                Active = model.Active == 1,
                Version = model.Version,
                CreatedDate = Utc(model.CreatedDate),
                CreatedUser = model.CreatedUser,
                UpdatedDate = model.UpdatedDate is { } updated ? Utc(updated) : null,
                UpdatedUser = model.UpdatedUser
            };
        }

        internal static Data.Poco.AskJoobyModelProfile ToPoco(AskJoobyModelProfileDto dto)
        {
            return new Data.Poco.AskJoobyModelProfile
            {
                Name = dto.Name?.Trim() ?? string.Empty,
                Description = string.IsNullOrWhiteSpace(dto.Description) ? null : dto.Description.Trim(),
                Endpoint = dto.Endpoint?.Trim() ?? string.Empty,
                Model = dto.Model?.Trim() ?? string.Empty,
                ThirdParty = (short)(dto.ThirdParty ? 1 : 0),
                ThinkingDialectId = (short)dto.ThinkingDialectId,
                EnableThinking = (short)(dto.EnableThinking ? 1 : 0),
                ThinkingEffort = (short)dto.ThinkingEffort,
                PlanningCallThinking = (short)(dto.PlanningCallThinking ? 1 : 0),
                Temperature = dto.Temperature,
                MaxOutputTokens = dto.MaxOutputTokens,
                ContextWindowTokens = dto.ContextWindowTokens,
                MemoryTierId = (short)dto.MemoryTierId,
                ParameterBillions = dto.ParameterBillions,
                InputPricePerMillion = dto.InputPricePerMillion,
                OutputPricePerMillion = dto.OutputPricePerMillion,
                Baseline = (short)(dto.Baseline ? 1 : 0),
                Active = (short)(dto.Active ? 1 : 0),
                Version = dto.Version
            };
        }

        private static DateTimeOffset Utc(DateTime value)
        {
            return new DateTimeOffset(DateTime.SpecifyKind(value, DateTimeKind.Utc));
        }
    }
}
