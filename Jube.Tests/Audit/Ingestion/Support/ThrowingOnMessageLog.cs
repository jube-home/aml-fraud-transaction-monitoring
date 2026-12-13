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
using System.Reflection;
using System.Runtime.CompilerServices;
using log4net;

namespace Jube.Test.Audit.Ingestion.Support
{
    public class ThrowingOnMessageLog : DispatchProxy
    {
        private readonly ConcurrentQueue<(string Method, string Message)> calls = new();
        private string fragment = string.Empty;

        public IReadOnlyList<(string Method, string Message)> Calls => [.. calls];

        public static (ILog Log, ThrowingOnMessageLog Recorder) Create(string fragment)
        {
            var log = Create<ILog, ThrowingOnMessageLog>();
            var recorder = Unsafe.As<ThrowingOnMessageLog>(log);
            recorder.fragment = fragment;

            return (log, recorder);
        }

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            var name = targetMethod!.Name;

            if (name.StartsWith("get_Is", StringComparison.Ordinal))
            {
                return true;
            }

            var message = args is { Length: > 0 } ? args[0]?.ToString() ?? string.Empty : string.Empty;
            calls.Enqueue((name, message));

            if (name == "Info" && message.Contains(fragment, StringComparison.Ordinal))
            {
                throw new InvalidOperationException("The log was told to fail.");
            }

            return targetMethod.ReturnType.IsValueType && targetMethod.ReturnType != typeof(void)
                ? Activator.CreateInstance(targetMethod.ReturnType)
                : null;
        }
    }
}