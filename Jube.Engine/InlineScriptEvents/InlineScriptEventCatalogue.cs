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
    using System;
    using System.Collections.Generic;
    using Attributes.Events;
    using Dto.Hold;
    using EntityAnalysisModelInvoke.Models;
    using EntityAnalysisModelInvoke.Models.CaseManagement;
    using EntityAnalysisModelManager.EntityAnalysisModel.Models.Models;
    using HttpAdaptationProtocol;
    using global::Svirfd;
    using ActivationWatcher = Data.Poco.ActivationWatcher;
    using ResponseElevation =
        EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload.ResponseElevation;

    public static class InlineScriptEventCatalogue
    {
        private static readonly Dictionary<InlineScriptEventKind, InlineScriptEventDescriptor> descriptors = new()
        {
            [InlineScriptEventKind.Request] = Before<InlineScriptEvent<byte[]>>(false),
            [InlineScriptEventKind.Stage] = Both<InlineScriptEvent>(true),
            [InlineScriptEventKind.Svirfd] = Both<InlineScriptEvent<IpResponse>>(true),
            [InlineScriptEventKind.InlineFunction] = Both<InlineScriptEvent<object>>(true),
            [InlineScriptEventKind.GatewayRule] = Both<InlineScriptEvent<bool>>(true),
            [InlineScriptEventKind.Sanction] = Both<InlineScriptEvent<double?>>(false),
            [InlineScriptEventKind.TtlCounter] = Both<InlineScriptEvent<double>>(false),
            [InlineScriptEventKind.AbstractionRule] = Both<InlineScriptEvent<double>>(false),
            [InlineScriptEventKind.AbstractionCalculation] = Both<InlineScriptEvent<double>>(true),
            [InlineScriptEventKind.ExhaustiveAdaptation] = Both<InlineScriptEvent<double>>(true),
            [InlineScriptEventKind.AdvancedAnalyticsAdaptation] = Both<InlineScriptEvent<double>>(true),
            [InlineScriptEventKind.HttpAdaptation] = Both<InlineScriptEvent<Adaptation>>(true),
            [InlineScriptEventKind.ActivationRule] = Both<InlineScriptEvent<bool>>(true),
            [InlineScriptEventKind.ResponseElevation] = Both<InlineScriptEvent<ResponseElevation>>(true),
            [InlineScriptEventKind.ResponseElevationRange] =
                After<InlineScriptEvent<EntityAnalysisModelResponseElevationRange>>(true),
            [InlineScriptEventKind.Hold] = After<InlineScriptEvent<ResponseHold>>(true),
            [InlineScriptEventKind.Notification] = Before<InlineScriptEvent<Notification>>(true),
            [InlineScriptEventKind.Webhook] = Before<InlineScriptEvent<Webhook>>(true),
            [InlineScriptEventKind.ActivationWatcher] = Before<InlineScriptEvent<ActivationWatcher>>(true),
            [InlineScriptEventKind.CreateCase] = After<InlineScriptEvent<CreateCase>>(true),
            [InlineScriptEventKind.TtlCounterIncrement] = Before<InlineScriptEvent<double>>(true),
            [InlineScriptEventKind.Process] = Before<InlineScriptEvent<ActivationProcess>>(true),
            [InlineScriptEventKind.Error] = After<InlineScriptEvent<Exception>>(false)
        };

        public static IReadOnlyDictionary<InlineScriptEventKind, InlineScriptEventDescriptor> All => descriptors;

        public static InlineScriptEventDescriptor Of(InlineScriptEventKind kind)
        {
            return descriptors[kind];
        }

        public static EventPhase Normalise(InlineScriptEventKind kind, EventPhase phase)
        {
            var descriptor = descriptors[kind];

            if (descriptor.Before && descriptor.After)
            {
                return phase == EventPhase.Before ? EventPhase.Before : EventPhase.After;
            }

            return descriptor.Before ? EventPhase.Before : EventPhase.After;
        }

        private static InlineScriptEventDescriptor Both<T>(bool extractsProperties)
        {
            return new InlineScriptEventDescriptor(typeof(T), true, true, extractsProperties);
        }

        private static InlineScriptEventDescriptor Before<T>(bool extractsProperties)
        {
            return new InlineScriptEventDescriptor(typeof(T), true, false, extractsProperties);
        }

        private static InlineScriptEventDescriptor After<T>(bool extractsProperties)
        {
            return new InlineScriptEventDescriptor(typeof(T), false, true, extractsProperties);
        }
    }
}
