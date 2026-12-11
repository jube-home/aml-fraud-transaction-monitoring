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
using System.Linq;
using FluentAssertions;
using Jube.Data.Repository.Models;
using Jube.Dto.Query.PaymentHold;
using Jube.Resources;
using Jube.Service.Agent.ServiceToolCatalogue;
using Jube.Service.EntityApproval;
using Jube.Service.Query.PaymentHold;
using Jube.Validations.Query.PaymentHold;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace Jube.Test.Service.Query.PaymentHold
{
    [Trait("Category", "Unit")]
    public sealed class PaymentHoldRegistrationTests
    {
        private static readonly IStringLocalizer localiser =
            new ResourceManagerStringLocalizerFactory(Options.Create(new LocalizationOptions()),
                NullLoggerFactory.Instance).Create(typeof(PaymentHoldResources));

        [Fact]
        public void ARequestNeedsAModelAHeldTransactionAnActionAndAReason()
        {
            var result = new PaymentHoldRequestCreateDtoValidator(localiser)
                .Validate(new PaymentHoldRequestCreateDto { ActionId = 3, Reason = "  " });

            result.Errors.Select(e => e.ErrorCode).Should().BeEquivalentTo("EntityAnalysisModelIdInvalid",
                "EntityAnalysisModelInstanceEntryGuidNotEmpty", "ActionIdInvalid", "ReasonNotEmpty");
        }

        [Fact]
        public void AReasonOverAThousandCharactersIsRefused()
        {
            var result = new PaymentHoldRequestCreateDtoValidator(localiser).Validate(new PaymentHoldRequestCreateDto
            {
                EntityAnalysisModelId = 1, EntityAnalysisModelInstanceEntryGuid = Guid.NewGuid(), ActionId = 1,
                Reason = new string('a', 1001)
            });

            result.Errors.Should().ContainSingle().Which.ErrorCode.Should().Be("ReasonMaximumLength");
        }

        [Fact]
        public void BothNewKindsHaveAPlaceInTheApprovalOrder()
        {
            EntityApprovalPipelineOrder.Rank(EntityApprovalKind.EntityAnalysisModelReleaseHook).Should()
                .BeLessThan(int.MaxValue);
            EntityApprovalPipelineOrder.Rank(EntityApprovalKind.EntityAnalysisModelHoldDecision).Should()
                .BeLessThan(int.MaxValue);
        }

        [Fact]
        public void TheToolsThatCallTheBankSayThatMoneyMovesAndCarryTheApprovalPermission()
        {
            var tools = ServiceToolCatalogue.All.Where(w => w.Name.StartsWith("PaymentHold", StringComparison.Ordinal))
                .ToDictionary(k => k.Name);

            tools.Keys.Should().BeEquivalentTo("PaymentHoldList", "PaymentHoldRequest", "PaymentHoldApprove",
                "PaymentHoldReject", "PaymentHoldApply", "PaymentHoldRetract", "PaymentHoldResubmit");
            tools["PaymentHoldApprove"].Description.Should().Contain("moves money at once");
            tools["PaymentHoldRequest"].Description.Should().Contain("Moves nothing");
            PaymentHoldService.RequiredRequestPermissions.Should().Equal(92);
            PaymentHoldService.RequiredApprovePermissions.Should().Equal(44);
        }
    }
}
