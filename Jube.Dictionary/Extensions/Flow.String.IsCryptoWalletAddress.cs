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

namespace Jube.Dictionary.Extensions
{
    public static partial class Extensions
    {
        extension(Flow<string?> flow)
        {
            [Description(
                "True when: a well formed cryptocurrency wallet address. Decides matched if so; otherwise continues.")]
            public Flow<string?> MatchIsCryptoWalletAddress()
            {
                return flow.IsDecided
                    ? flow
                    : flow.Apply(FlowKind.Match, FlowPredicates.StringIsCryptoWalletAddress(flow.Value));
            }

            [Description(
                "True when: a well formed cryptocurrency wallet address. Decides rejected if so; otherwise continues.")]
            public Flow<string?> RejectIsCryptoWalletAddress()
            {
                return flow.IsDecided
                    ? flow
                    : flow.Apply(FlowKind.Reject, FlowPredicates.StringIsCryptoWalletAddress(flow.Value));
            }

            [Description(
                "True when: a well formed cryptocurrency wallet address. Decides broken if so; otherwise continues.")]
            public Flow<string?> BreakIsCryptoWalletAddress()
            {
                return flow.IsDecided
                    ? flow
                    : flow.Apply(FlowKind.Break, FlowPredicates.StringIsCryptoWalletAddress(flow.Value));
            }

            [Description(
                "True when: a well formed cryptocurrency wallet address. Continues if so; otherwise decides rejected.")]
            public Flow<string?> RequireIsCryptoWalletAddress()
            {
                return flow.IsDecided
                    ? flow
                    : flow.Apply(FlowKind.Require, FlowPredicates.StringIsCryptoWalletAddress(flow.Value));
            }

            [Description(
                "True when: a well formed cryptocurrency wallet address. Continues if so; otherwise decides broken.")]
            public Flow<string?> EnsureIsCryptoWalletAddress()
            {
                return flow.IsDecided
                    ? flow
                    : flow.Apply(FlowKind.Ensure, FlowPredicates.StringIsCryptoWalletAddress(flow.Value));
            }
        }

        extension(string? value)
        {
            [Description(
                "Begins a pipeline from the value. True when: a well formed cryptocurrency wallet address. Decides matched if so; otherwise continues.")]
            public Flow<string?> MatchIsCryptoWalletAddress()
            {
                return value.Start().MatchIsCryptoWalletAddress();
            }

            [Description(
                "Begins a pipeline from the value. True when: a well formed cryptocurrency wallet address. Decides rejected if so; otherwise continues.")]
            public Flow<string?> RejectIsCryptoWalletAddress()
            {
                return value.Start().RejectIsCryptoWalletAddress();
            }

            [Description(
                "Begins a pipeline from the value. True when: a well formed cryptocurrency wallet address. Decides broken if so; otherwise continues.")]
            public Flow<string?> BreakIsCryptoWalletAddress()
            {
                return value.Start().BreakIsCryptoWalletAddress();
            }

            [Description(
                "Begins a pipeline from the value. True when: a well formed cryptocurrency wallet address. Continues if so; otherwise decides rejected.")]
            public Flow<string?> RequireIsCryptoWalletAddress()
            {
                return value.Start().RequireIsCryptoWalletAddress();
            }

            [Description(
                "Begins a pipeline from the value. True when: a well formed cryptocurrency wallet address. Continues if so; otherwise decides broken.")]
            public Flow<string?> EnsureIsCryptoWalletAddress()
            {
                return value.Start().EnsureIsCryptoWalletAddress();
            }
        }
    }
}