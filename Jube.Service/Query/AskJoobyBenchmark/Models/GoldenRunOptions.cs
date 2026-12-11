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
using Jube.AskJooby.Routing;
using Jube.AskJooby.Settings;
using Jube.Data.Repository.Models;
using Jube.Service.AskJoobyRagChunk.Interfaces;
using Jube.Service.Reactivity.Interfaces;
using log4net;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Localization;

namespace Jube.Service.Query.AskJoobyBenchmark.Models
{
    public record GoldenRunOptions(
        string UserName,
        IChatClient ChatClient,
        IChatClient? ValidationChatClient,
        IEmbeddingGenerator<string, Embedding<float>>? Embedder,
        ExemplarEmbeddingCache ExemplarCache,
        AskJoobySettingsSnapshot? Settings,
        DynamicEnvironment.DynamicEnvironment DynamicEnvironment,
        string ConnectionString,
        ILog Log,
        IStringLocalizerFactory Localizers,
        IServiceChangeBus ChangeBus,
        IRagReranker? Reranker,
        AskJoobyConversationOrigin Origin,
        string Mode,
        int? ExistingConversationId);
}
