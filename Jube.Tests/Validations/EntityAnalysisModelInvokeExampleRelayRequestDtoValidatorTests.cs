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

using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Dto.Query.EntityAnalysisModelInvokeExample;
using Jube.Resources;
using Jube.Validations.Query.EntityAnalysisModelInvokeExample;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace Jube.Test.Validations
{
    [Trait("Category", "Unit")]
    public sealed class EntityAnalysisModelInvokeExampleRelayRequestDtoValidatorTests
    {
        private static readonly EntityAnalysisModelInvokeExampleRelayRequestDtoValidator validator = new(
            new ResourceManagerStringLocalizerFactory(Options.Create(new LocalizationOptions()),
                NullLoggerFactory.Instance).Create(typeof(EntityAnalysisModelInvokeExampleResources)));

        private static async Task<string[]> CodesAsync(string body, string? idempotencyKey = null)
        {
            var result = await validator.ValidateAsync(new EntityAnalysisModelInvokeExampleRelayRequestDto
            {
                Body = body, IdempotencyKey = idempotencyKey
            });

            return [.. result.Errors.Select(error => error.ErrorCode)];
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("a key with spaces ~!")]
        public async Task ABodyWithNoKeyOrAPrintableKeyIsAcceptedAsync(string? idempotencyKey)
        {
            (await CodesAsync("{}", idempotencyKey)).Should().BeEmpty();
        }

        [Fact]
        public async Task AnEmptyBodyIsRequiredAsync()
        {
            (await CodesAsync(string.Empty)).Should().Equal("BodyRequired");
        }

        [Fact]
        public async Task TheBodyLimitIsCountedInBytesAsync()
        {
            const int maximum = EntityAnalysisModelInvokeExampleRelayRequestDtoValidator.MaximumBodyBytes;

            (await CodesAsync(new string('a', maximum))).Should().BeEmpty();
            (await CodesAsync(new string('a', maximum + 1))).Should().Equal("BodyTooLarge");
            (await CodesAsync(new string('é', maximum / 2 + 1))).Should().Equal("BodyTooLarge");
        }

        [Theory]
        [InlineData("line\r\nX-Injected: 1")]
        [InlineData("tab\there")]
        [InlineData("é")]
        public async Task AKeyThatCannotBeAHeaderValueIsRefusedAsync(string idempotencyKey)
        {
            (await CodesAsync("{}", idempotencyKey)).Should().Equal("IdempotencyKeyInvalid");
        }

        [Fact]
        public async Task TheKeyLengthLimitIsInclusiveAsync()
        {
            const int maximum = EntityAnalysisModelInvokeExampleRelayRequestDtoValidator.MaximumIdempotencyKeyLength;

            (await CodesAsync("{}", new string('k', maximum))).Should().BeEmpty();
            (await CodesAsync("{}", new string('k', maximum + 1))).Should().Equal("IdempotencyKeyInvalid");
        }
    }
}