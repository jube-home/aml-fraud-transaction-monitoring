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

using System.Reflection;
using System.Runtime.CompilerServices;

namespace Jube.Schema.Recording
{
    public static class StubDynamicEnvironment
    {
        public const string PasswordHashingKey = "recording-stub-password-hashing-key-0000000000000000000000000000";

        public static object Create()
        {
            var instance = RuntimeHelpers.GetUninitializedObject(typeof(DynamicEnvironment.DynamicEnvironment));

            var field = typeof(DynamicEnvironment.DynamicEnvironment).GetField("appSettings",
                BindingFlags.Instance | BindingFlags.NonPublic);

            field?.SetValue(instance, new Dictionary<string, string>
            {
                { "PasswordHashingKey", PasswordHashingKey }
            });

            return instance;
        }
    }
}
