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
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Jube.Dto.Options;
using Jube.Service.Query.AskJoobyBenchmark.Probes.Models;
using Microsoft.Extensions.AI;

namespace Jube.Service.Query.AskJoobyBenchmark.Probes
{
    public sealed class DataPointerEchoProbe : CompatibilityProbe
    {
        public const string Pointer = "tbl_3f9a1c7e5b2d48a6b0e4d1c9a7f25e83";

        public override AskJoobyCompatibilityProbe Id => AskJoobyCompatibilityProbe.DataPointerEcho;

        public override bool Blocking => false;

        protected override async Task<ProbeResult> ExecuteAsync(ProbeContext context, CancellationToken token)
        {
            var sink = AIFunctionFactory.CreateDeclaration("RenderChart",
                "Draws a chart from a table that is already cached. Pass the data pointer of the table.",
                System.Text.Json.JsonDocument.Parse(
                    "{\"type\":\"object\",\"properties\":{\"dataPointer\":{\"type\":\"string\",\"description\":\"The data_pointer of a cached table.\"},\"title\":{\"type\":\"string\"}},\"required\":[\"dataPointer\"]}")
                    .RootElement.Clone());

            var lookup = AIFunctionFactory.CreateDeclaration("RunSalesQuery", "Runs a query and caches the rows.",
                System.Text.Json.JsonDocument.Parse("{\"type\":\"object\",\"properties\":{},\"required\":[]}")
                    .RootElement.Clone());

            var options = ProbeSupport.Options(context, [lookup, sink], false);
            var messages = ProbeSupport.User("Run the sales query and then draw a chart of the result.");

            var first = await ProbeSupport.SendAsync(context, messages, options, token).ConfigureAwait(false);
            var call = first.Messages.SelectMany(m => m.Contents).OfType<FunctionCallContent>().FirstOrDefault();

            if (call is null)
            {
                return Of(AskJoobyProbeOutcome.Failed);
            }

            foreach (var message in first.Messages)
            {
                messages.Add(message);
            }

            if (call.Name != "RenderChart")
            {
                messages.Add(new ChatMessage(ChatRole.Tool,
                [
                    new FunctionResultContent(call.CallId,
                        $"{{\"rows\":3,\"columns\":[\"month\",\"sales\"],\"data_pointer\":\"{Pointer}\",\"note\":\"Pass data_pointer to RenderChart to draw it.\"}}")
                ]));

                var second = await ProbeSupport.SendAsync(context, messages, options, token).ConfigureAwait(false);
                call = second.Messages.SelectMany(m => m.Contents).OfType<FunctionCallContent>()
                    .FirstOrDefault(f => f.Name == "RenderChart");
            }

            var echoed = call?.Arguments is { } arguments
                         && arguments.Values.Any(a => string.Equals(a?.ToString(), Pointer, StringComparison.Ordinal));

            return Of(echoed ? AskJoobyProbeOutcome.Passed : AskJoobyProbeOutcome.Failed);
        }
    }
}
