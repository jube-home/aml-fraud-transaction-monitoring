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

namespace Jube.Data.Repository
{
    using Poco;

    internal static class EntityAnalysisModelActivationRuleOverrideVersionMapper
    {
        public static EntityAnalysisModelActivationRuleOverrideVersion ToVersion(
            EntityAnalysisModelActivationRuleOverride source)
        {
            return new EntityAnalysisModelActivationRuleOverrideVersion
            {
                Id = source.Id,
                EntityAnalysisModelGuid = source.EntityAnalysisModelGuid,
                CreatedDate = source.CreatedDate,
                CreatedUser = source.CreatedUser,
                Version = source.Version,
                DeletedDate = source.DeletedDate,
                DeletedUser = source.DeletedUser,
                Deleted = source.Deleted,
                OverrideKey = source.OverrideKey,
                OverrideKeyValue = source.OverrideKeyValue,
                EntityAnalysisModelActivationRuleName = source.EntityAnalysisModelActivationRuleName,
                InheritedId = source.InheritedId,
                DeleteExpiryDate = source.DeleteExpiryDate,
                OverrideKind = source.OverrideKind
            };
        }

        public static EntityAnalysisModelActivationRuleOverride ToEntity(
            EntityAnalysisModelActivationRuleOverrideVersion version)
        {
            return new EntityAnalysisModelActivationRuleOverride
            {
                EntityAnalysisModelGuid = version.EntityAnalysisModelGuid,
                CreatedDate = version.CreatedDate,
                CreatedUser = version.CreatedUser,
                Version = version.Version,
                DeletedDate = version.DeletedDate,
                DeletedUser = version.DeletedUser,
                Deleted = version.Deleted,
                OverrideKey = version.OverrideKey,
                OverrideKeyValue = version.OverrideKeyValue,
                EntityAnalysisModelActivationRuleName = version.EntityAnalysisModelActivationRuleName,
                InheritedId = version.InheritedId.GetValueOrDefault(),
                DeleteExpiryDate = version.DeleteExpiryDate,
                OverrideKind = version.OverrideKind
            };
        }
    }
}