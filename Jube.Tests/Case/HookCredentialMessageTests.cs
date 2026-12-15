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

using System.Globalization;
using FluentAssertions;
using Jube.Resources;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace Jube.Test.Case
{
    [Trait("Category", "Unit")]
    public sealed class HookCredentialMessageTests
    {
        private static readonly IStringLocalizerFactory localizers =
            new ResourceManagerStringLocalizerFactory(Options.Create(new LocalizationOptions()),
                NullLoggerFactory.Instance);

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
        [InlineData("en")]
        public void TheCredentialMessageOfEveryLocaleNamesTheTenantPrefix(string locale)
        {
            var original = CultureInfo.CurrentUICulture;
            try
            {
                CultureInfo.CurrentUICulture = new CultureInfo(locale);

                localizers.Create(typeof(EntityAnalysisModelReleaseHookResources))[
                        EntityAnalysisModelReleaseHookResources.CredentialInvalid].Value
                    .Should().Contain("JUBE_HOOK_T");
                localizers.Create(typeof(EntityAnalysisModelResponseElevationRangeResources))[
                        EntityAnalysisModelResponseElevationRangeResources.HttpEndpointCredentialInvalid].Value
                    .Should().Contain("JUBE_HOOK_T");
            }
            finally
            {
                CultureInfo.CurrentUICulture = original;
            }
        }
    }
}
