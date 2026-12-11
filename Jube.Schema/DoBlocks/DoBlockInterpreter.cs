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

using Jube.Schema.DoBlocks.Exceptions;
using Jube.Schema.DoBlocks.Interfaces;
using Jube.Schema.DoBlocks.Models;
using Jube.Schema.DoBlocks.Tree;
using Jube.Schema.Fold.Models;

namespace Jube.Schema.DoBlocks
{
    public sealed class DoBlockInterpreter : IDoBlockInterpreter
    {
        public DoBlockEvaluation Interpret(PendingDoBlock block, IDoBlockHost host)
        {
            PlFunction function;

            try
            {
                function = PlpgsqlTreeReader.Read(block.Body);
            }
            catch (NotEvaluableException exception)
            {
                return new DoBlockEvaluation(DoBlockStatus.NotEvaluable, DoBlockTemplate.None, exception.Reason, []);
            }

            var template = DoBlockTemplates.Of(function);

            using var run = new DoBlockRun(host);

            try
            {
                run.Execute(function);
            }
            catch (NotEvaluableException exception)
            {
                return new DoBlockEvaluation(DoBlockStatus.NotEvaluable, template, exception.Reason, run.Executed);
            }

            return new DoBlockEvaluation(DoBlockStatus.Evaluated, template, null, run.Executed);
        }
    }
}
