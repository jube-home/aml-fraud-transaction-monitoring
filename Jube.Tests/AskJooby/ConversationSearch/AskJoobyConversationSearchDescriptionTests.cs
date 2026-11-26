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
using System.ComponentModel;
using System.Reflection;
using FluentAssertions;
using Jube.Data.Query.SearchAskJoobyConversationsQuery.Models;
using Jube.Dto.Query.AskJoobyConversationSearch;
using Xunit;

namespace Jube.Test.AskJooby.ConversationSearch
{
    [Trait("Category", "Unit")]
    public sealed class AskJoobyConversationSearchDescriptionTests
    {
        [Fact]
        public void TheStateDescriptionNamesEveryValueTheServiceAcceptsAndNoOther()
        {
            var description = typeof(AskJoobyConversationSearchRequestDto)
                .GetProperty(nameof(AskJoobyConversationSearchRequestDto.State))!
                .GetCustomAttribute<DescriptionAttribute>()!.Description;

            foreach (var name in Enum.GetNames<AskJoobyConversationSearchState>())
            {
                description.Should().Contain(name);
            }

            description.Should().NotContain("Live").And.NotContain("All");
        }
    }
}
