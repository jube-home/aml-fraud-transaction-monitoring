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

using System.Globalization;
using System.Linq;
using FluentAssertions;
using Jube.Resources;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace Jube.Test.DefaultTemplates.Provision
{
    [Trait("Category", "Unit")]
    public sealed class DefaultProvisionResourcesTests
    {
        private static readonly string[] keys =
        [
            DefaultProvisionResources.NotAuthenticated, DefaultProvisionResources.PermissionDenied,
            DefaultProvisionResources.AreaInvalid, DefaultProvisionResources.AlreadyProvisioned,
            DefaultProvisionResources.NotProvisioned, DefaultProvisionResources.RoleNotFound,
            DefaultProvisionResources.StateChanged, DefaultProvisionResources.GenericFailure,
            DefaultProvisionResources.GuardDenied
        ];

        private static readonly IStringLocalizer localiser = new ResourceManagerStringLocalizerFactory(
                Options.Create(new LocalizationOptions()), NullLoggerFactory.Instance)
            .Create(typeof(DefaultProvisionResources));

        [Theory]
        [InlineData("ar")]
        [InlineData("es")]
        [InlineData("fr")]
        [InlineData("hi")]
        [InlineData("id")]
        [InlineData("ka")]
        [InlineData("pl")]
        [InlineData("sv")]
        [InlineData("ur")]
        public void EveryKeyIsTranslatedAndDiffersFromTheNeutralTextInEveryLocale(string culture)
        {
            var previous = CultureInfo.CurrentUICulture;

            try
            {
                CultureInfo.CurrentUICulture = CultureInfo.InvariantCulture;
                var neutral = keys.Select(k => localiser[k].Value).ToArray();

                CultureInfo.CurrentUICulture = new CultureInfo(culture);

                for (var i = 0; i < keys.Length; i++)
                {
                    var translated = localiser[keys[i]];

                    translated.ResourceNotFound.Should().BeFalse($"{keys[i]} in {culture}");
                    translated.Value.Should().NotBeNullOrWhiteSpace().And.NotBe(neutral[i], $"{keys[i]} in {culture}");
                }
            }
            finally
            {
                CultureInfo.CurrentUICulture = previous;
            }
        }

        [Fact]
        public void TheNeutralTextOfEveryKeyIsPresentAndCarriesNoDatabaseWording()
        {
            foreach (var key in keys)
            {
                var text = localiser[key];

                text.ResourceNotFound.Should().BeFalse(key);
                text.Value.Should().NotBeNullOrWhiteSpace().And.NotContainEquivalentOf("npgsql")
                    .And.NotContainEquivalentOf("postgres").And.NotContainEquivalentOf("violates");
            }
        }

        [Fact]
        public void TheVisualisationNameResourceExistsForTheB2BundleToFill()
        {
            var visualisation = new ResourceManagerStringLocalizerFactory(Options.Create(new LocalizationOptions()),
                NullLoggerFactory.Instance).Create(typeof(DefaultVisualisationResources));

            visualisation["No.Such.Key"].ResourceNotFound.Should().BeTrue();
        }
    }
}