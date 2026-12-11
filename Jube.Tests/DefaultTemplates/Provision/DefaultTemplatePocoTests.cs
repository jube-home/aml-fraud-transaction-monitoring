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
using System.Linq;
using System.Reflection;
using FluentAssertions;
using Jube.Data.Poco;
using MessagePack;
using Xunit;

namespace Jube.Test.DefaultTemplates.Provision
{
    [Trait("Category", "Unit")]
    public sealed class DefaultTemplatePocoTests
    {
        [Fact]
        public void TheMarkerOfTheRegistryHoldsTheNextUnusedKeyAsync()
        {
            AssertKeys(typeof(VisualisationRegistry), "DefaultTemplateGuid", 27);
        }

        [Fact]
        public void TheMarkerOfTheRegistryVersionHoldsTheNextUnusedKeyAsync()
        {
            AssertKeys(typeof(VisualisationRegistryVersion), "DefaultTemplateGuid", 19);
        }

        private static void AssertKeys(Type type, string marker, int markerKey)
        {
            var keys = type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Select(p => (p.Name, Key: p.GetCustomAttribute<KeyAttribute>()?.IntKey))
                .Where(p => p.Key.HasValue)
                .ToDictionary(p => p.Name, p => p.Key!.Value);

            keys[marker].Should().Be(markerKey);
            keys.Values.Should().OnlyHaveUniqueItems();
            keys.Values.Max().Should().Be(markerKey, "the marker is appended after every existing key");
        }
    }
}
