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
using Jube.Data.Repository.Models;
using Jube.Dto.Repository.AskJoobyPromptAddition;
using PromptAdditionPoco = Jube.Data.Poco.AskJoobyPromptAddition;

namespace Jube.Service.Repository.AskJoobyPromptAddition
{
    internal static class AskJoobyPromptAdditionMapper
    {
        public static AskJoobyPromptAdditionViewDto ToViewDto(PromptAdditionPoco row)
        {
            return new AskJoobyPromptAdditionViewDto
            {
                Guid = row.Guid,
                Scope = row.Scope,
                Body = row.Body,
                Description = row.Description,
                Active = row.Active,
                Version = row.Version,
                CreatedUser = row.CreatedUser,
                CreatedDate = row.CreatedDate,
                UpdatedUser = row.UpdatedUser,
                UpdatedDate = row.UpdatedDate
            };
        }

        public static AskJoobyPromptAdditionVersionDto ToVersionDto(AskJoobyPromptAdditionVersion row)
        {
            return new AskJoobyPromptAdditionVersionDto
            {
                Version = row.Version,
                ActionId = row.ActionId,
                Scope = row.Scope,
                Body = row.Body,
                Description = row.Description,
                Active = row.Active,
                RevertedFromVersion = row.RevertedFromVersion,
                ChangeNote = row.ChangeNote,
                CreatedUser = row.CreatedUser,
                CreatedDate = row.CreatedDate
            };
        }
    }
}
