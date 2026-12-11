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
using System.IO;
using System.Text;
using FluentAssertions;
using Jube.Test.DefaultTemplates.Process.Support;
using Xunit;

namespace Jube.Test.DefaultTemplates.Process
{
    [Trait("Category", "Unit")]
    public sealed class DefaultProcessTemplateCaptureTests
    {
        [Fact]
        public void TheCaptureWritesTheTemplateSeedFromTheLibraryWhenAnOutputPathIsGiven()
        {
            var rows = DefaultProcessTemplateSource.Rows();

            rows.Should().NotBeEmpty();

            var path = Environment.GetEnvironmentVariable(DefaultProcessTemplateSource.CaptureVariable);

            if (string.IsNullOrWhiteSpace(path))
            {
                return;
            }

            File.WriteAllText(path, DefaultProcessTemplateSql.Render(rows), new UTF8Encoding(false));
        }
    }
}
