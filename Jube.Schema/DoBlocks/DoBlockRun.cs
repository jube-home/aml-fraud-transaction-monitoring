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
using Jube.Schema.DoBlocks.Catalogue;
using Jube.Schema.DoBlocks.Evaluation;
using Jube.Schema.DoBlocks.Exceptions;
using Jube.Schema.DoBlocks.Interfaces;
using Jube.Schema.DoBlocks.Tree;
using Jube.Schema.DoBlocks.Values;

namespace Jube.Schema.DoBlocks
{
    internal sealed class DoBlockRun : IDisposable
    {
        private const int MaximumIterations = 100_000;

        private readonly IDoBlockHost host;
        private readonly Dictionary<string, object?> variables = new(StringComparer.Ordinal);
        private readonly Dictionary<string, JsonDocument> documents = new(StringComparer.Ordinal);
        private readonly List<string> executed = [];

        public DoBlockRun(IDoBlockHost host)
        {
            this.host = host;
        }

        private EvaluationScope Scope => new(variables, new VirtualCatalogue(host.Catalogue), null);

        public IReadOnlyList<string> Executed => executed;

        public void Dispose()
        {
            foreach (var document in documents.Values)
            {
                document.Dispose();
            }
        }

        public void Execute(PlFunction function)
        {
            variables["found"] = false;

            foreach (var variable in function.Variables)
            {
                variables[variable.Name] = Initial(variable);
            }

            Flow(function.Body);
        }

        private object? Initial(PlVariable variable)
        {
            if (variable.Default == null)
            {
                return null;
            }

            try
            {
                return Evaluate(variable.Default);
            }
            catch (NotEvaluableException exception)
            {
                return new PlUnknown(exception.Reason);
            }
        }

        private FlowSignal Flow(IEnumerable<PlStatement> body)
        {
            return body.Select(Statement).FirstOrDefault(signal => signal != FlowSignal.Next, FlowSignal.Next);
        }

        private FlowSignal Flow(PlBlock block)
        {
            return Flow(block.Body);
        }

        private FlowSignal Statement(PlStatement statement)
        {
            switch (statement)
            {
                case PlBlock block:
                    return Flow(block);
                case PlAssign assign:
                    variables[assign.Target] = Assigned(assign.Expression);

                    return FlowSignal.Next;
                case PlIf conditional:
                    return Conditional(conditional);
                case PlForQuery loop:
                    return ForQuery(loop);
                case PlForEach each:
                    return ForEach(each);
                case PlWhile loop:
                    return While(loop);
                case PlExecute execute:
                    return Dynamic(execute);
                case PlSql sql:
                    Sql(sql);

                    return FlowSignal.Next;
                case PlPerform:
                    return FlowSignal.Next;
                case PlDiagnostics diagnostics:
                    Forget(diagnostics.Targets);

                    return FlowSignal.Next;
                case PlRaise raise:
                    return raise.Level >= 21
                        ? throw new NotEvaluableException("The block raises an exception")
                        : FlowSignal.Next;
                case PlReturn:
                    return FlowSignal.Return;
                case PlExit exit:
                    return Exit(exit);
                case PlOpaqueLoop opaque:
                    throw new NotEvaluableException("The loop " + opaque.Kind + " is not supported");
                case PlUnsupported unsupported:
                    throw new NotEvaluableException("The statement " + unsupported.Kind + " is not supported");
                default:
                    throw new NotEvaluableException("The statement is not supported");
            }
        }

        private object? Assigned(string expression)
        {
            try
            {
                return Evaluate(expression);
            }
            catch (NotEvaluableException exception)
            {
                return new PlUnknown(exception.Reason);
            }
        }

        private FlowSignal Conditional(PlIf conditional)
        {
            if (Truth(conditional.Condition))
            {
                return Flow(conditional.Then);
            }

            foreach (var branch in conditional.ElseIfs)
            {
                if (Truth(branch.Condition))
                {
                    return Flow(branch.Body);
                }
            }

            return Flow(conditional.Else);
        }

        private bool Truth(string expression)
        {
            var value = Evaluate(expression);

            return value switch
            {
                null => false,
                bool flag => flag,
                _ => throw new NotEvaluableException("A condition did not evaluate to a boolean")
            };
        }

        private FlowSignal ForQuery(PlForQuery loop)
        {
            var result = QueryEngine.Run(Select(loop.Query), Scope);

            foreach (var row in result.Rows)
            {
                variables[loop.Variable] = new PlRecord(result.Columns, row);

                var signal = Flow(loop.Body);

                if (signal is FlowSignal.Exit)
                {
                    break;
                }

                if (signal is FlowSignal.Return)
                {
                    return signal;
                }
            }

            return FlowSignal.Next;
        }

        private FlowSignal ForEach(PlForEach each)
        {
            if (Evaluate(each.Expression) is not PlArray array)
            {
                throw new NotEvaluableException("FOREACH needs an array that the model can compute");
            }

            foreach (var item in array.Items)
            {
                variables[each.Variable] = item;

                var signal = Flow(each.Body);

                if (signal is FlowSignal.Exit)
                {
                    break;
                }

                if (signal is FlowSignal.Return)
                {
                    return signal;
                }
            }

            return FlowSignal.Next;
        }

        private FlowSignal While(PlWhile loop)
        {
            for (var iteration = 0; Truth(loop.Condition); iteration++)
            {
                if (iteration >= MaximumIterations)
                {
                    throw new NotEvaluableException("A WHILE loop did not finish");
                }

                var signal = Flow(loop.Body);

                if (signal is FlowSignal.Exit)
                {
                    break;
                }

                if (signal is FlowSignal.Return)
                {
                    return signal;
                }
            }

            return FlowSignal.Next;
        }

        private FlowSignal Exit(PlExit exit)
        {
            if (exit.Condition != null && !Truth(exit.Condition))
            {
                return FlowSignal.Next;
            }

            return exit.IsExit ? FlowSignal.Exit : FlowSignal.Continue;
        }

        private FlowSignal Dynamic(PlExecute execute)
        {
            if (Evaluate(execute.Expression) is not string text)
            {
                throw new NotEvaluableException("EXECUTE needs a text statement that the model can compute");
            }

            Run(text);

            return FlowSignal.Next;
        }

        private void Sql(PlSql sql)
        {
            if (DoBlockStatementText.IsDataManipulation(sql.Sql))
            {
                Forget(sql.Targets);

                return;
            }

            if (DoBlockStatementText.IsSelect(sql.Sql))
            {
                if (sql.Targets.Count > 0)
                {
                    Lookup(sql);
                }

                return;
            }

            Run(sql.Sql);
        }

        private void Lookup(PlSql sql)
        {
            QueryResult result;

            try
            {
                result = QueryEngine.Run(Select(sql.Sql), Scope);
            }
            catch (NotEvaluableException)
            {
                Forget(sql.Targets);

                return;
            }

            for (var i = 0; i < sql.Targets.Count; i++)
            {
                variables[sql.Targets[i]] = result.Rows.Count > 0 && i < result.Columns.Count
                    ? result.Rows[0][i]
                    : null;
            }
        }

        private void Forget(IEnumerable<string> targets)
        {
            foreach (var target in targets)
            {
                variables[target] = new PlUnknown("it is read from data the model does not hold");
            }
        }

        private void Run(string sql)
        {
            executed.Add(sql);

            host.Execute(sql);
        }

        private object? Evaluate(string expression)
        {
            return new ExpressionEvaluator(Scope).Evaluate(Parsed("SELECT " + expression, true));
        }

        private JsonElement Select(string query)
        {
            return Parsed(query, false);
        }

        private JsonElement Parsed(string sql, bool expression)
        {
            if (!documents.TryGetValue(sql, out var document))
            {
                var parsed = PgSqlParser.Parser.Parse(sql);

                if (parsed.Error != null || parsed.Value == null || parsed.Value.Stmts.Count != 1)
                {
                    throw new NotEvaluableException("The text does not parse as one expression or query");
                }

                document = JsonDocument.Parse(parsed.Value.ToString());
                documents[sql] = document;
            }

            var statement = document.RootElement.GetProperty("stmts")[0].GetProperty("stmt");

            if (!statement.TryGetProperty("SelectStmt", out var select))
            {
                throw new NotEvaluableException("The text is not a query");
            }

            return expression
                ? select.GetProperty("targetList")[0].GetProperty("ResTarget").GetProperty("val")
                : select;
        }

        private enum FlowSignal
        {
            Next = 0,
            Continue = 1,
            Exit = 2,
            Return = 3
        }
    }
}