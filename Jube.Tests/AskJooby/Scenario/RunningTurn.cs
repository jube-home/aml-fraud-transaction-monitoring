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
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Jube.Dto.AskJoobyConversation;
using Jube.Service.AskJoobyConversation;

namespace Jube.Test.AskJooby.Scenario
{
    public sealed class RunningTurn
    {
        private readonly List<AskJoobyStreamItemDto> items = [];
        private readonly Lock gate = new();

        private RunningTurn(AskJoobyConversationService service, int conversationId, string text)
        {
            Completion = Task.Run(async () =>
            {
                await foreach (var item in service.SendMessageAsync(conversationId, text, null, null,
                                   CancellationToken.None))
                {
                    lock (gate)
                    {
                        items.Add(item);
                    }
                }
            });
        }

        public Task Completion { get; }

        public IReadOnlyList<AskJoobyStreamItemDto> Items
        {
            get
            {
                lock (gate)
                {
                    return [.. items];
                }
            }
        }

        public string Text => string.Join("", Items.Where(w => w.Kind == "Text").Select(s => s.Text));

        public IReadOnlyList<string> Steps => [.. Items.Where(w => w.Kind == "Step").Select(s => s.Text)];

        public static RunningTurn Start(AskJoobyConversationService service, int conversationId, string text)
        {
            return new RunningTurn(service, conversationId, text);
        }
    }
}
