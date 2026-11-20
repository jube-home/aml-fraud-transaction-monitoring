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

using System.Text.Json;
using Jube.AskJooby.Governance.Interfaces;
using Jube.AskJooby.Tools.Delegation;
using Jube.AskJooby.Tools.Health;
using Microsoft.Extensions.AI;

namespace Jube.AskJooby.Drift
{
    public sealed class DriftObservingAiFunction(AIFunction inner, ITurnGovernor governor) : AIFunction
    {
        private static readonly IReadOnlySet<string> spawnTools = new HashSet<string>(StringComparer.Ordinal)
        {
            "SpawnAgent",
            "SpawnAgents"
        };

        public override string Name => inner.Name;
        public override string Description => inner.Description;
        public override JsonElement JsonSchema => inner.JsonSchema;
        public override JsonElement? ReturnJsonSchema => inner.ReturnJsonSchema;
        public override IReadOnlyDictionary<string, object?> AdditionalProperties => inner.AdditionalProperties;
        public override JsonSerializerOptions JsonSerializerOptions => inner.JsonSerializerOptions;

        protected override async ValueTask<object?> InvokeCoreAsync(AIFunctionArguments arguments,
            CancellationToken cancellationToken)
        {
            if (Name == PlanTool.ToolName || Name == CheckTurnHealthTool.ToolName)
            {
                return await inner.InvokeAsync(arguments, cancellationToken).ConfigureAwait(false);
            }

            if (DriftExemptions.IsWorkflowTool(Name) || NamesTrainingAgent(arguments))
            {
                governor.ExemptFromDrift();
            }

            try
            {
                var result = await inner.InvokeAsync(arguments, cancellationToken).ConfigureAwait(false);

                governor.RecordToolOutcome(Name, spawnTools.Contains(Name), Text(result), false);

                return result;
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception)
            {
                governor.RecordToolOutcome(Name, spawnTools.Contains(Name), null, true);

                throw;
            }
        }

        private bool NamesTrainingAgent(AIFunctionArguments arguments)
        {
            if (!spawnTools.Contains(Name))
            {
                return false;
            }

            try
            {
                return DriftExemptions.IsTrainingAgent(JsonSerializer.Serialize(arguments));
            }
            catch (NotSupportedException)
            {
                return false;
            }
        }

        private static string? Text(object? result)
        {
            return result switch
            {
                null => null,
                string text => text,
                _ => result.ToString()
            };
        }
    }
}
