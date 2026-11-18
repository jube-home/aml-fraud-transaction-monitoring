/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

using System;
using Xunit;

namespace Jube.Test.Process
{
    public sealed class FactIfEngineAttribute : FactAttribute
    {
        public const string UrlVariable = "JubeProcessEngineUrl";
        public const string UserVariable = "JubeProcessEngineUser";
        public const string PasswordVariable = "JubeProcessEnginePassword";

        public FactIfEngineAttribute()
        {
            if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(UrlVariable))
                || string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(PasswordVariable)))
            {
                Skip = $"Set {UrlVariable} and {PasswordVariable} (and optionally {UserVariable}) to run the " +
                       "contract tests against a real Fluxnova engine.";
            }
        }
    }
}
