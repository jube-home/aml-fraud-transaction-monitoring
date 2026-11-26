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

namespace Jube.Engine.InlineScriptEvents
{
    public enum InlineScriptEventKind
    {
        Request = 1,
        Stage = 2,
        Svirfd = 3,
        InlineFunction = 4,
        GatewayRule = 5,
        Sanction = 6,
        TtlCounter = 7,
        AbstractionRule = 8,
        AbstractionCalculation = 9,
        ExhaustiveAdaptation = 10,
        AdvancedAnalyticsAdaptation = 11,
        HttpAdaptation = 12,
        ActivationRule = 13,
        ResponseElevation = 14,
        ResponseElevationRange = 15,
        Hold = 16,
        Notification = 17,
        Webhook = 18,
        ActivationWatcher = 19,
        CreateCase = 20,
        TtlCounterIncrement = 21,
        Process = 22,
        Error = 23
    }
}
