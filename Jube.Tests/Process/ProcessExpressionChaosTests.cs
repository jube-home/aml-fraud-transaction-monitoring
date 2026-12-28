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
using System.Linq;
using System.Security;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Xml.Linq;
using FluentAssertions;
using Jube.Process.Guard;
using Jube.Process.Guard.Exceptions;
using Jube.Process.Guard.Models;
using Xunit;

namespace Jube.Test.Process
{
    [Trait("Category", "Unit")]
    public sealed class ProcessExpressionChaosTests
    {
        private const int Iterations = 5_000;

        private static readonly TimeSpan hang = TimeSpan.FromSeconds(5);
        private static readonly ProcessDefinitionGuard guard = new();
        private static readonly string[] declared = ["a", "b", "c", "x", "priority", "status", "review_outcome"];

        private static readonly Regex engineShape = new(@"^\$\{[A-Za-z0-9_ ()'.:/@+,\-\p{L}\p{Nd}]*\}$",
            RegexOptions.Compiled, TimeSpan.FromSeconds(2));

        private static async Task<T> BoundedAsync<T>(Func<T> action, int iteration, string input)
        {
            try
            {
                return await Task.Run(action).WaitAsync(hang);
            }
            catch (Exception exception) when (exception is not OutOfMemoryException)
            {
                throw new InvalidOperationException(
                    $"Iteration {iteration} raised {exception.GetType().Name} for {ProcessChaos.Escaped(input)}",
                    exception);
            }
        }

        private static string Context(int iteration, string input)
        {
            return $"iteration {iteration}, input {ProcessChaos.Escaped(input)}";
        }

        private static ExpressionNode? Parse(string input)
        {
            try
            {
                return ConditionParser.Parse(input);
            }
            catch (ExpressionRefusedException)
            {
                return null;
            }
        }

        [Fact]
        public async Task TheParserAndPrinterHoldTheirPropertiesUnderChaosAsync()
        {
            var chaos = new ProcessChaos();
            var accepted = 0;

            for (var iteration = 0; iteration < Iterations; iteration++)
            {
                var input = chaos.Input();
                var tree = await BoundedAsync(() => Parse(input), iteration, input);

                (tree is not null).Should().Be(ConditionOracle.Accepts(input), Context(iteration, input));

                if (tree is null)
                {
                    continue;
                }

                accepted++;

                var engine = ExpressionPrinter.ToEngine(tree);

                engineShape.IsMatch(engine).Should().BeTrue(Context(iteration, input));
                engine.IndexOf("${", 2, StringComparison.Ordinal).Should().Be(-1, Context(iteration, input));
                engine.IndexOf('}').Should().Be(engine.Length - 1, Context(iteration, input));
                engine.Should().NotContain("#{", Context(iteration, input));

                var neutral = ExpressionPrinter.ToNeutral(tree);

                if (neutral.Length > ExpressionVocabulary.MaximumConditionCharacters)
                {
                    continue;
                }

                var again = Parse(neutral);

                again.Should().Be(tree, Context(iteration, input));
                ExpressionPrinter.ToEngine(again!).Should().Be(engine, Context(iteration, input));
            }

            accepted.Should().BeGreaterThan(100, "the mutators must still produce sentences of the language");
        }

        [Fact]
        public async Task TheDecisionCellParserRaisesOnlyItsOwnRefusalUnderChaosAsync()
        {
            var chaos = new ProcessChaos();

            for (var iteration = 0; iteration < Iterations; iteration++)
            {
                var input = chaos.Input();

                var accepted = await BoundedAsync(() =>
                {
                    var count = 0;

                    foreach (var parse in new[]
                             {
                                 () => DecisionCellParser.InputExpression(input),
                                 () => DecisionCellParser.InputEntry(input),
                                 () => DecisionCellParser.AllowedValues(input),
                                 () => DecisionCellParser.Literal(input, true)
                             })
                    {
                        try
                        {
                            parse();
                            count++;
                        }
                        // codeql[cs/empty-catch-block]
                        catch (ExpressionRefusedException)
                        {
                        }
                    }

                    return count;
                }, iteration, input);

                if (accepted > 0)
                {
                    TemplateDelimiters.All.Where(d => d != "}}").Should()
                        .OnlyContain(d => !input.Contains(d, StringComparison.Ordinal), Context(iteration, input));
                }
            }
        }

        [Fact]
        public async Task TheGuardAlwaysAnswersAndNeverLetsAnUnprintedExpressionThroughUnderChaosAsync()
        {
            var chaos = new ProcessChaos();
            var accepted = 0;

            for (var iteration = 0; iteration < Iterations; iteration++)
            {
                var input = chaos.Input();
                var raw = chaos.Next(2) == 0;
                var value = raw ? input : SecurityElement.Escape(input);
                var position = chaos.Next(4);
                var submission = position == 3
                    ? ProcessDocuments.DmnSubmission(
                        ProcessDocuments.Dmn.Replace("<text>\"HIGH\"</text>", $"<text>{value}</text>"))
                    : ProcessDocuments.Bpmn(Document(position, value));

                var result = await BoundedAsync(() => guard.Inspect(submission), iteration, input);

                if (!result.IsAccepted)
                {
                    result.Definition.Should().BeNull(Context(iteration, input));
                    result.Findings.Should().NotBeEmpty(Context(iteration, input));
                    result.Findings.Should().OnlyContain(
                        f => f.Message.All(c => char.IsAscii(c) && "${}#<>%\\`".IndexOf(c) < 0),
                        Context(iteration, input));

                    continue;
                }

                accepted++;

                var engine = Encoding.UTF8.GetString(result.Definition!.EngineContent).TrimStart('﻿');
                var values = XDocument.Parse(engine).Descendants()
                    .SelectMany(e => e.Attributes().Select(a => a.Value)
                        .Append(string.Concat(e.Nodes().OfType<XText>().Select(t => t.Value))))
                    .ToList();
                var printed = position is 0 or 1 ? 2 : 0;

                values.Sum(v => v.Split("${").Length - 1).Should().Be(printed, Context(iteration, input));

                foreach (var delimiter in new[] { "#{", "{{", "}}", "<%", "%>" })
                {
                    values.Should().OnlyContain(v => !v.Contains(delimiter, StringComparison.Ordinal),
                        Context(iteration, input));
                }

                if (position != 0)
                {
                    continue;
                }

                var condition = XDocument.Parse(Encoding.UTF8.GetString(submission.Content)).Descendants()
                    .Single(e => e.Name.LocalName == "conditionExpression").Value;
                var tree = Parse(condition);

                tree.Should().NotBeNull(Context(iteration, input));
                ConditionOracle.Accepts(condition).Should().BeTrue(Context(iteration, input));
                tree!.Variables().Should().OnlyContain(v => declared.Contains(v), Context(iteration, input));
            }

            accepted.Should().BeGreaterThan(100, "the mutators must still produce acceptable documents");
        }

        private static string Document(int position, string value)
        {
            var condition = position == 0 ? value : "priority eq 1";
            var binding = position == 1 ? value : "caseId";
            var name = position == 2 ? value : "Yes";

            return ProcessDocuments.Process(
                "<bpmn:extensionElements><camunda:properties>"
                + $"<camunda:property name=\"jube.variables\" value=\"{string.Join('|', declared)}\"/>"
                + "</camunda:properties></bpmn:extensionElements>"
                + "<bpmn:serviceTask id=\"t\" camunda:type=\"external\" camunda:topic=\"jube.step.x\">"
                + "<bpmn:extensionElements xmlns:jube=\"http://jube.io/schema/process/1.0\"><camunda:inputOutput>"
                + (position == 2
                    ? "<camunda:inputParameter name=\"a\">literal</camunda:inputParameter>"
                    : $"<camunda:inputParameter name=\"a\" jube:variable=\"{binding}\"/>")
                + "</camunda:inputOutput></bpmn:extensionElements></bpmn:serviceTask>"
                + "<bpmn:boundaryEvent id=\"b\" attachedToRef=\"t\"><bpmn:errorEventDefinition/></bpmn:boundaryEvent>"
                + "<bpmn:exclusiveGateway id=\"g\"/>"
                + $"<bpmn:sequenceFlow id=\"f\" sourceRef=\"g\" targetRef=\"g\" name=\"{name}\">"
                + (position == 2 ? string.Empty : $"<bpmn:conditionExpression>{condition}</bpmn:conditionExpression>")
                + "</bpmn:sequenceFlow>");
        }
    }
}