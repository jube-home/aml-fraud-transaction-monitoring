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

using Jube.AskJooby.Settings;

namespace Jube.Service.Repository.AskJoobySetting
{
    public static class AskJoobyStartupSettings
    {
        public static string? Read(DynamicEnvironment.DynamicEnvironment dynamicEnvironment, string key)
        {
            var definition = AskJoobySettingCatalogue.Get(key);

            return dynamicEnvironment.AppSettings(definition.Key);
        }

        public static bool Flag(DynamicEnvironment.DynamicEnvironment dynamicEnvironment, string key)
        {
            return "True".Equals(Read(dynamicEnvironment, key), StringComparison.OrdinalIgnoreCase);
        }

        public static bool FlagDefaultTrue(DynamicEnvironment.DynamicEnvironment dynamicEnvironment, string key)
        {
            return !"False".Equals(Read(dynamicEnvironment, key), StringComparison.OrdinalIgnoreCase);
        }
    }
}
