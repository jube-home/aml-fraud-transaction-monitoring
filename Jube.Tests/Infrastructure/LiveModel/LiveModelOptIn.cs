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
using System.Collections;
using System.Linq;
using System.Runtime.CompilerServices;

namespace Jube.Test.Infrastructure.LiveModel
{
    public static class LiveModelOptIn
    {
        public const string Variable = "JubeTestLiveModel";

        public static bool Enabled => IsEnabled(Environment.GetEnvironmentVariable(Variable));

        public static bool IsEnabled(string? value)
        {
            return value == "1";
        }

        public static bool IsModelKey(string name)
        {
            return name.StartsWith("AskJooby", StringComparison.OrdinalIgnoreCase)
                   && name.EndsWith("ApiKey", StringComparison.OrdinalIgnoreCase);
        }

        [ModuleInitializer]
        internal static void WithholdModelKeys()
        {
            if (Enabled)
            {
                return;
            }

            var names = Environment.GetEnvironmentVariables()
                .Cast<DictionaryEntry>()
                .Select(entry => (string)entry.Key)
                .Where(IsModelKey)
                .ToArray();

            foreach (var name in names)
            {
                Environment.SetEnvironmentVariable(name, null);
            }
        }
    }
}
