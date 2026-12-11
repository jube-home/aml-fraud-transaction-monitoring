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


using Jube.AskJooby.Routing;
using Jube.Data.Context;
using Jube.Service.AskJoobyRagChunk.Interfaces;
using Jube.Service.Reactivity.Interfaces;
using log4net;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Localization;

namespace Jube.Service.Query.AskJoobyBenchmark.Models
{
    public sealed record BenchmarkRunServices(
        ConnectionStringSource ConnectionString,
        ILog Log,
        DynamicEnvironment.DynamicEnvironment Environment,
        IStringLocalizerFactory Localizers,
        IServiceChangeBus ChangeBus,
        IEmbeddingGenerator<string, Embedding<float>>? Embedder,
        IRagReranker? Reranker,
        BenchmarkLimits Limits);
}
