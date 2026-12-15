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

using System.Linq;
using System.Text;
using System.Xml.Linq;
using FluentAssertions;
using Jube.Process.Abstractions.Models;
using Jube.Process.Guard;
using Jube.Service.Process.Library;
using Jube.Service.Process.Tools;
using Xunit;

namespace Jube.Test.Process
{
    [Trait("Category", "Unit")]
    public sealed class ProcessDocumentNeutralFormTests
    {
        private const string Jube = "xmlns:jube=\"http://jube.io/schema/process/1.0\"";

        private static readonly ProcessDefinitionGuard guard = new();

        private static GuardResult Inspect(string content)
        {
            return guard.Inspect(ProcessDocuments.Bpmn(ProcessDocuments.Process(content)));
        }

        private static string Flow(string condition)
        {
            return "<bpmn:exclusiveGateway id=\"g\"/><bpmn:sequenceFlow id=\"f\" sourceRef=\"g\" targetRef=\"g\">"
                   + $"<bpmn:conditionExpression>{condition}</bpmn:conditionExpression></bpmn:sequenceFlow>";
        }

        private static string Parameter(string element)
        {
            return "<bpmn:serviceTask id=\"t\" camunda:type=\"external\" camunda:topic=\"jube.step.x\">"
                   + $"<bpmn:extensionElements {Jube}><camunda:inputOutput>{element}</camunda:inputOutput>"
                   + "</bpmn:extensionElements></bpmn:serviceTask>"
                   + "<bpmn:boundaryEvent id=\"b\" attachedToRef=\"t\"><bpmn:errorEventDefinition/></bpmn:boundaryEvent>";
        }

        private static string Codes(GuardResult result)
        {
            return string.Join(",", result.Findings.Where(f => !f.IsWarning).Select(f => f.Code));
        }

        [Fact]
        public void TheEngineDocumentHoldsOnlyExpressionsTheServerPrintedAndTheStoredBytesAreUntouched()
        {
            var xml = ProcessDocuments.Process(
                Flow("not empty priority and priority eq 'high'")
                + Parameter("<camunda:inputParameter name=\"a\" jube:variable=\"caseId\"/>"
                            + "<camunda:inputParameter name=\"b\">literal [@b@]</camunda:inputParameter>"
                            + "<camunda:outputParameter name=\"c\" jube:variable=\"t_result\"/>"));

            var result = guard.Inspect(ProcessDocuments.Bpmn(xml));

            result.IsAccepted.Should().BeTrue(Codes(result));
            Encoding.UTF8.GetString(result.Definition!.Content).Should().Be(xml);

            var engine = Encoding.UTF8.GetString(result.Definition.EngineContent);
            var texts = XDocument.Parse(engine.TrimStart('﻿')).Descendants()
                .Where(e => e.Name.LocalName is "conditionExpression" or "inputParameter" or "outputParameter")
                .Select(e => e.Value);

            texts.Should().Equal("${((not (empty priority)) and (priority eq 'high'))}", "${caseId}",
                "literal [@b@]", "${t_result}");
            engine.Should().NotContain("jube:").And.NotContain("http://jube.io/schema/process/1.0");
        }

        [Theory]
        [InlineData("${priority eq 1}")]
        [InlineData("#{priority eq 1}")]
        [InlineData("&#36;&#123;priority}")]
        [InlineData("&#x24;&#x7B;priority}")]
        [InlineData("$<![CDATA[{]]>priority}")]
        [InlineData("<![CDATA[${priority}]]>")]
        [InlineData("$<!-- -->{priority}")]
        [InlineData("priority eq '{{'")]
        public void ADelimiterIsRefusedHoweverItIsWritten(string condition)
        {
            var result = Inspect(Flow(condition));

            result.Definition.Should().BeNull();
            Codes(result).Should().Contain("DelimiterNotAllowed");
            result.Findings.Should().OnlyContain(f => !f.Message.Contains('$') && !f.Message.Contains('{'));
        }

        [Theory]
        [InlineData("<bpmn:startEvent id=\"s\" name=\"${x}\"/>")]
        [InlineData("<bpmn:startEvent id=\"s\"><bpmn:documentation>a {{b}}</bpmn:documentation></bpmn:startEvent>")]
        [InlineData("<bpmn:userTask id=\"u\" camunda:candidateGroups=\"${groups}\"/>")]
        [InlineData("<bpmn:startEvent id=\"s\"><!-- ${x} --></bpmn:startEvent>")]
        public void ADelimiterIsRefusedInEveryTextAttributeAndComment(string content)
        {
            Codes(Inspect(content)).Should().Contain("DelimiterNotAllowed");
        }

        [Theory]
        [InlineData("mystery eq 1", "VariableNotDeclared")]
        [InlineData("execution eq 1", "VariableReserved")]
        [InlineData("priority.size", "ConditionNotAllowed")]
        [InlineData("'x'", "ConditionNotBoolean")]
        [InlineData("", "ConditionNotAllowed")]
        public void AConditionOutsideTheLanguageIsRefused(string condition, string code)
        {
            var result = Inspect(Flow(condition));

            result.Definition.Should().BeNull();
            Codes(result).Should().Contain(code);
        }

        [Fact]
        public void ADeclaredVariableIsAcceptedFromEverySource()
        {
            const string properties =
                "<bpmn:extensionElements><camunda:properties>"
                + "<camunda:property name=\"jube.variables\" value=\"outside|other\"/>"
                + "<camunda:property name=\"jube.startFormVariables\" value=\"started=Field\"/>"
                + "</camunda:properties></bpmn:extensionElements>";

            const string steps =
                "<bpmn:userTask id=\"review-it\"/>"
                + "<bpmn:businessRuleTask id=\"d\" camunda:decisionRef=\"x\" camunda:resultVariable=\"queue\"/>";

            var result = Inspect(properties + steps + Flow(
                "outside or other or started or queue or review_it_outcome or priority or caseId"));

            result.IsAccepted.Should().BeTrue(Codes(result));
        }

        [Theory]
        [InlineData("execution")]
        [InlineData("jubeThing")]
        [InlineData("a b")]
        [InlineData("a.b")]
        [InlineData("eq")]
        public void TheVariablesOfTheProcessMustBePlainUnreservedNames(string name)
        {
            var result = Inspect("<bpmn:extensionElements><camunda:properties>"
                                 + $"<camunda:property name=\"jube.variables\" value=\"{name}\"/>"
                                 + "</camunda:properties></bpmn:extensionElements>");

            Codes(result).Should().Contain("VariablesPropertyNotAllowed");
        }

        [Theory]
        [InlineData("<camunda:inputParameter name=\"a\" jube:variable=\"execution\"/>", "VariableReserved")]
        [InlineData("<camunda:inputParameter name=\"a\" jube:variable=\"a}${b\"/>", "BindingNotAllowed")]
        [InlineData("<camunda:inputParameter name=\"a\" jube:variable=\"caseId\">text</camunda:inputParameter>",
            "BindingNotAllowed")]
        [InlineData("<camunda:inputParameter name=\"a\" jube:other=\"caseId\"/>", "BindingNotAllowed")]
        [InlineData("<camunda:inputParameter name=\"a\" jube:variable=\"mystery\"/>", "VariableNotDeclared")]
        [InlineData("<camunda:inputParameter name=\"a\">${caseId}</camunda:inputParameter>", "DelimiterNotAllowed")]
        public void ABindingIsOnlyEverOneDeclaredVariableName(string parameter, string code)
        {
            Codes(Inspect(Parameter(parameter))).Should().Contain(code);
        }

        [Fact]
        public void ABindingBelongsOnAParameterOnly()
        {
            Codes(Inspect($"<bpmn:startEvent id=\"s\" {Jube} jube:variable=\"caseId\"/>"))
                .Should().Contain("BindingNotAllowed");
        }

        [Theory]
        [InlineData("timeDuration", "PT8H", true)]
        [InlineData("timeDuration", "P7D", true)]
        [InlineData("timeDate", "2026-12-01T10:00:00Z", true)]
        [InlineData("timeCycle", "R3/PT1H", true)]
        [InlineData("timeCycle", "R/P1D", true)]
        [InlineData("timeDuration", "tomorrow", false)]
        [InlineData("timeDuration", "P", false)]
        [InlineData("timeDate", "now()", false)]
        [InlineData("timeCycle", "0 0/5 * * * ?", false)]
        public void ATimerIsAnIsoValue(string element, string value, bool accepted)
        {
            var result = Inspect("<bpmn:intermediateCatchEvent id=\"w\"><bpmn:timerEventDefinition>"
                                 + $"<bpmn:{element}>{value}</bpmn:{element}>"
                                 + "</bpmn:timerEventDefinition></bpmn:intermediateCatchEvent>");

            Codes(result).Contains("TimerNotAllowed").Should().Be(!accepted);
        }

        [Fact]
        public void EveryDecisionCellOfTheEngineDocumentSaysItsLanguage()
        {
            var result = guard.Inspect(ProcessDocuments.DmnSubmission(ProcessDocuments.Dmn));

            result.IsAccepted.Should().BeTrue(Codes(result));

            var cells = XDocument.Parse(Encoding.UTF8.GetString(result.Definition!.EngineContent).TrimStart('﻿'))
                .Descendants()
                .Where(e => e.Name.LocalName is "inputExpression" or "inputEntry" or "outputEntry")
                .ToList();

            cells.Should().NotBeEmpty()
                .And.OnlyContain(e => (string?)e.Attribute("expressionLanguage") == "feel");
        }

        [Theory]
        [InlineData("<text>score</text>", "<text>score.size</text>")]
        [InlineData("<text>&gt;= 80</text>", "<text>date(\"2026-01-01\")</text>")]
        [InlineData("<text>\"HIGH\"</text>", "<text>score + 1</text>")]
        [InlineData("<text>\"HIGH\"</text>", "{a:1}")]
        [InlineData("typeRef=\"integer\"", "typeRef=\"anything\"")]
        [InlineData("hitPolicy=\"FIRST\"", "hitPolicy=\"SOMETIMES\"")]
        public void ADecisionTableOutsideTheSubsetIsRefused(string from, string to)
        {
            var result = guard.Inspect(ProcessDocuments.DmnSubmission(ProcessDocuments.Dmn.Replace(from, to)));

            result.Definition.Should().BeNull();
            Codes(result).Should().Contain("DecisionCellNotAllowed");
        }

        [Fact]
        public void TheWriterFailsClosedOnAnExpressionItDidNotPrint()
        {
            var smuggled = ProcessDocuments.Process("<bpmn:documentation>${x}</bpmn:documentation>");

            ProcessDocumentWriter.TryWrite(Encoding.UTF8.GetBytes(smuggled), ProcessDefinitionKind.Bpmn)
                .Should().BeNull();
        }

        [Fact]
        public void EveryLibraryDefinitionIsInTheNeutralFormAndAccepted()
        {
            var library = new ProcessDefinitionGuard(tools: ProcessToolRegistry.Default);

            foreach (var definition in ProcessLibrary.Definitions.Concat(ProcessLibrary.DemonstrationDrafts))
            {
                TemplateDelimiters.Contains(definition.Xml).Should().BeFalse(definition.Key);

                var result = library.Inspect(new ProcessDefinitionSubmission(1, definition.Kind, definition.Name,
                    Encoding.UTF8.GetBytes(definition.Xml)));

                result.IsAccepted.Should().BeTrue(definition.Key + ": "
                                                                 + string.Join("; ",
                                                                     result.Findings.Where(f => !f.IsWarning)
                                                                         .Select(f => f.Message)));
            }
        }
    }
}