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
using System.Reflection;
using System.Runtime.ExceptionServices;
using StackExchange.Redis;

namespace Jube.Test.Infrastructure
{
    public class InterceptingRespDatabase : DispatchProxy
    {
        private IDatabase inner = null!;
        private Func<string, object?[], Func<object?>, object?> intercept = null!;

        public static IDatabase Wrap(IDatabase inner, Func<string, object?[], Func<object?>, object?> intercept)
        {
            var proxy = Create<IDatabase, InterceptingRespDatabase>();
            // ReSharper disable once SuspiciousTypeConversion.Global
            var wrapper = (InterceptingRespDatabase)proxy;
            wrapper.inner = inner;
            wrapper.intercept = intercept;

            return proxy;
        }

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            return intercept(targetMethod!.Name, args!, () =>
            {
                try
                {
                    return targetMethod.Invoke(inner, args);
                }
                catch (TargetInvocationException ex) when (ex.InnerException != null)
                {
                    ExceptionDispatchInfo.Capture(ex.InnerException).Throw();

                    throw;
                }
            });
        }
    }
}