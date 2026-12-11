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

using Jube.Service.Agent.Models;
using Jube.Service.Query.PaymentHold;

namespace Jube.Service.Agent.ServiceToolCatalogue
{
    public static partial class ServiceToolCatalogue
    {
        static partial void AddPaymentHold(List<ServiceToolDescriptor> tools)
        {
            tools.AddRange(
            [
                new ServiceToolDescriptor(
                    "PaymentHoldList", OperationKind.Read, true, false,
                    "Lists the held, declined, released and refused payments of a model, oldest first and capped, " +
                    "filtered by state, dates, key value, due, request or range, with any open request to release or " +
                    "refuse each outside a case.",
                    PaymentHoldService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "PaymentHoldRequest", OperationKind.Write, false, false,
                    "Asks for a held payment to be released or refused outside a case. Moves nothing: another user " +
                    "must approve the request.",
                    PaymentHoldService.RequiredRequestPermissions),
                new ServiceToolDescriptor(
                    "PaymentHoldApprove", OperationKind.Write, false, false,
                    "Approves a request to release or refuse a held payment. The final approval calls the bank and " +
                    "moves money at once.",
                    PaymentHoldService.RequiredApprovePermissions),
                new ServiceToolDescriptor(
                    "PaymentHoldReject", OperationKind.Write, false, false,
                    "Rejects a request to release or refuse a held payment. Nothing is called.",
                    PaymentHoldService.RequiredApprovePermissions),
                new ServiceToolDescriptor(
                    "PaymentHoldApply", OperationKind.Write, false, false,
                    "Applies again an approved request whose release hook failed. Calls the bank and moves money at once.",
                    PaymentHoldService.RequiredApplyPermissions),
                new ServiceToolDescriptor(
                    "PaymentHoldRetract", OperationKind.Write, false, false,
                    "Retracts a request that has not been applied. Nothing is called.",
                    PaymentHoldService.RequiredRequestPermissions),
                new ServiceToolDescriptor(
                    "PaymentHoldResubmit", OperationKind.Write, false, false,
                    "Resubmits a rejected request for approval. Nothing is called.",
                    PaymentHoldService.RequiredRequestPermissions)
            ]);
        }
    }
}
