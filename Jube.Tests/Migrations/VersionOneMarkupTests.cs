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
using FluentAssertions;
using Jube.Migrations.Branches.VueVapor.Helpers.TemplateDialects;
using Jube.Service.Charts.Datasource.Exceptions;
using Jube.Service.Charts.Datasource.Template;
using Xunit;

namespace Jube.Test.Migrations
{
    [Trait("Category", "Unit")]
    public sealed class VersionOneMarkupTests
    {
        [Theory]
        [InlineData("Example Textbox Element: \n<br/>\n<input id='ExampleTextboxElement'/>")]
        [InlineData("<div style='font-size:30px'>[@Payload.AccountId@]</div>")]
        [InlineData("<p style='color:#336699'>Record.</p>\nSpoke: <input id='SpokeToCustomer'/>")]
        [InlineData("<select id='Outcome'><option value='Genuine'>Genuine</option></select>")]
        [InlineData("<div>Card [@Payload.CardBin@]</div>\n<img src='/images/card.png' alt='card'/>")]
        [InlineData("<p>[@CurrencyAmount@]</p>")]
        [InlineData("<p>Open paragraph")]
        [InlineData("<a href='https://example.com'>link</a>")]
        [InlineData("<script>alert(1)</script>")]
        [InlineData("<input name='Amount' type='hidden'>")]
        public void MarkupTheCurrentDialectRefusesIsVersionOne(string html)
        {
            VersionOneMarkup.IsVersionOne(html).Should().BeTrue();
            Refused(html).Should().BeTrue();
        }

        [Theory]
        [InlineData("<p>Plain words.</p>")]
        [InlineData("Just text")]
        [InlineData("<div class=\"text-3xl font-semibold\">[@Payload.AccountId@]</div><br/>")]
        [InlineData("<input name=\"Notes\"><select name=\"Outcome\"><option value=\"A\">A</option></select>")]
        public void MarkupTheCurrentDialectAcceptsIsLeftUnmarked(string html)
        {
            VersionOneMarkup.IsVersionOne(html).Should().BeFalse();
            Refused(html).Should().BeFalse();
        }

        private static bool Refused(string html)
        {
            try
            {
                DatasourceTemplate.CompileForm(html);

                return false;
            }
            catch (DatasourceChartException)
            {
                return true;
            }
        }
    }
}
