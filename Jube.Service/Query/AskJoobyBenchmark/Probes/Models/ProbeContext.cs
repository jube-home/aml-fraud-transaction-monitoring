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


using System.Collections.Generic;
using Jube.AskJooby.Reasoning.Models;
using Jube.Service.Query.AskJoobyBenchmark.Models;
using Microsoft.Extensions.AI;

namespace Jube.Service.Query.AskJoobyBenchmark.Probes.Models
{
    public sealed record ProbeContext(
        IChatClient Client,
        string Model,
        ThinkingDialect ThinkingDialect,
        bool EnableThinking,
        int ThinkingEffort,
        double? Temperature,
        int? MaxOutputTokens,
        int PlatformMaxOutputTokens,
        int? ContextWindowTokens,
        IReadOnlyList<AITool> Toolbox,
        string RootInstructions,
        string LeafInstructions,
        BenchmarkLimits Limits,
        ProbeTokenCounter Tokens);
}
