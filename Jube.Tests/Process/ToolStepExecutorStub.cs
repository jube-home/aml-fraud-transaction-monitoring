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
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Jube.Process.Abstractions.Interfaces;
using Jube.Process.Abstractions.Models;
using LinqToDB;
using LinqToDB.Async;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Jube.Test.Process
{
    internal sealed class ToolStepExecutorStub(string topic, StepIdentityMode mode) : IStepExecutor
    {
        public List<StepContext> Seen { get; } = [];

        public StepIdentityMode IdentityMode => mode;

        public bool Handles(string candidate)
        {
            return candidate == topic;
        }

        public Task<StepOutcome> ExecuteAsync(StepContext context, CancellationToken token)
        {
            Seen.Add(context);

            return Task.FromResult(StepOutcome.Completed(new Dictionary<string, object?> { ["sent"] = true }));
        }
    }
}
