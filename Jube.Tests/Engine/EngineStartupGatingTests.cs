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
using System.IO;
using System.Text.RegularExpressions;
using FluentAssertions;
using Xunit;

namespace Jube.Test.Engine
{
    [Trait("Category", "Unit")]
    public sealed class EngineStartupGatingTests
    {
        private static string EngineSource()
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);

            while (directory != null && !File.Exists(Path.Combine(directory.FullName, "Jube.Engine", "Engine.cs")))
            {
                directory = directory.Parent;
            }

            return File.ReadAllText(Path.Combine(directory!.FullName, "Jube.Engine", "Engine.cs"));
        }

        private static string SettingGating(string method)
        {
            var match = Regex.Match(EngineSource(),
                @"private void " + method +
                """\(\)\s*\{\s*if \(!Context\.Services\.DynamicEnvironment\.AppSettings\("(?<setting>\w+)"\)""");

            match.Success.Should().BeTrue();

            return match.Groups["setting"].Value;
        }

        [Theory]
        [InlineData("StartNotificationsViaAmqp", "EnableNotification")]
        [InlineData("StartWebhooksViaAmqp", "EnableNotification")]
        [InlineData("StartProcessesViaAmqp", "EnableProcess")]
        public void EachAmqpConsumerIsGatedOnTheSettingThatNamesItAndNotOnTheCallbackSetting(string method,
            string setting)
        {
            SettingGating(method).Should().Be(setting);
        }
    }
}