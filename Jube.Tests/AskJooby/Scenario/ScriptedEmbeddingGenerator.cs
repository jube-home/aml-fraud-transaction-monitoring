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
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Jube.AskJooby.Routing.Models;
using Microsoft.Extensions.AI;

namespace Jube.Test.AskJooby.Scenario
{
    public sealed class ScriptedEmbeddingGenerator : IEmbeddingGenerator<string, Embedding<float>>
    {
        public const int Dimensions = 1024;

        private const int OrthogonalAxis = Dimensions - 1;

        private readonly Dictionary<string, (string? Agent, double Score)> asks = new(StringComparer.Ordinal);
        private readonly Dictionary<string, int> exemplarAxes = new(StringComparer.Ordinal);

        public ScriptedEmbeddingGenerator()
        {
            for (var index = 0; index < RoutingRules.All.Count; index++)
            {
                foreach (var exemplar in RoutingRules.All[index].Exemplars)
                {
                    exemplarAxes[exemplar] = index;
                }
            }
        }

        public int Requests { get; private set; }

        public ScriptedEmbeddingGenerator Toward(string text, string? agentType, double score)
        {
            asks[text] = (agentType, score);

            return this;
        }

        public Task<GeneratedEmbeddings<Embedding<float>>> GenerateAsync(IEnumerable<string> values,
            EmbeddingGenerationOptions? options = null, CancellationToken cancellationToken = default)
        {
            Requests++;

            return Task.FromResult(new GeneratedEmbeddings<Embedding<float>>(
                values.Select(value => new Embedding<float>(Vector(value)))));
        }

        public object? GetService(Type serviceType, object? serviceKey = null)
        {
            return null;
        }

        public void Dispose()
        {
        }

        private float[] Vector(string text)
        {
            var vector = new float[Dimensions];

            if (asks.TryGetValue(text, out var ask) && ask.Agent is { } agent)
            {
                var axis = RoutingRules.All.ToList().FindIndex(r => r.AgentType == agent);

                vector[axis] = (float)ask.Score;
                vector[OrthogonalAxis] = (float)Math.Sqrt(1 - (ask.Score * ask.Score));
            }
            else if (exemplarAxes.TryGetValue(text, out var exemplarAxis))
            {
                vector[exemplarAxis] = 1;
            }
            else
            {
                vector[OrthogonalAxis] = 1;
            }

            return vector;
        }
    }
}