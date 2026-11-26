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
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using RabbitMQ.Client;
using Context = Jube.Engine.EntityAnalysisModelInvoke.Context.Context;
using EntityAnalysisModel = Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.EntityAnalysisModel;

namespace Jube.Test.Engine.EntityAnalysisModelInvoke.Models
{
    public class ActivationRuleProcessExtensionsChannelRecorder : DispatchProxy
    {
        private List<(string, string, byte[])> published = [];

        public static IModel Create(List<(string Exchange, string RoutingKey, byte[] Body)> published)
        {
            var proxy = Create<IModel, ActivationRuleProcessExtensionsChannelRecorder>();
            ((ActivationRuleProcessExtensionsChannelRecorder)(object)proxy).published = published;

            return proxy;
        }

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            if (targetMethod?.Name == "BasicPublish" && args is { Length: >= 5 } && args[0] is string exchange
                && args[1] is string routingKey && args[4] is ReadOnlyMemory<byte> body)
            {
                published.Add((exchange, routingKey, body.ToArray()));
            }

            return null;
        }
    }
}
