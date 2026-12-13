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

using System.Text.RegularExpressions;

namespace Jube.Process.Guard
{
    internal static partial class GuardVocabulary
    {
        public const string BpmnModel = "http://www.omg.org/spec/BPMN/20100524/MODEL";
        public const string BpmnDi = "http://www.omg.org/spec/BPMN/20100524/DI";
        public const string DiagramCommon = "http://www.omg.org/spec/DD/20100524/DC";
        public const string DiagramInterchange = "http://www.omg.org/spec/DD/20100524/DI";
        public const string Camunda = "http://camunda.org/schema/1.0/bpmn";
        public const string CamundaDmn = "http://camunda.org/schema/1.0/dmn";
        public const string Fluxnova = "http://fluxnova.finos.org/schema/1.0/bpmn";
        public const string XmlSchemaInstance = "http://www.w3.org/2001/XMLSchema-instance";
        public const string XmlNamespaces = "http://www.w3.org/2000/xmlns/";
        public const string Jube = "http://jube.io/schema/process/1.0";
        public const string BoundVariable = "variable";
        public const string VariablesProperty = "jube.variables";
        public const string FormVariablesProperty = "jube.formVariables";
        public const int MaximumDeclaredVariables = 100;

        public const string ToolFamily = "tool";
        public const string DueProperty = "jube.due";
        public const string DueBusinessProperty = "jube.dueBusiness";
        public const int MaximumDueBusinessDays = 365;
        public const string StartFormProperty = "jube.startForm";
        public const string StartFormVariablesProperty = "jube.startFormVariables";
        public const int MaximumStartFormVariables = 20;
        public const int MaximumStartFormFieldCharacters = 100;

        public static readonly IReadOnlySet<string> DmnModels = new HashSet<string>(StringComparer.Ordinal)
        {
            "https://www.omg.org/spec/DMN/20191111/MODEL/",
            "http://www.omg.org/spec/DMN/20180521/MODEL/",
            "http://www.omg.org/spec/DMN/20151101/dmn.xsd"
        };

        public static readonly IReadOnlySet<string> DmnDiagramNamespaces = new HashSet<string>(StringComparer.Ordinal)
        {
            "https://www.omg.org/spec/DMN/20191111/DMNDI/",
            "http://www.omg.org/spec/DMN/20180521/DMNDI/",
            "http://www.omg.org/spec/DMN/20180521/DI/",
            "http://www.omg.org/spec/DMN/20180521/DC/",
            "https://www.omg.org/spec/DMN/20191111/DC/"
        };

        public static readonly IReadOnlySet<string> BpmnElements = new HashSet<string>(StringComparer.Ordinal)
        {
            "definitions", "process", "startEvent", "endEvent", "intermediateCatchEvent", "intermediateThrowEvent",
            "boundaryEvent", "serviceTask", "userTask", "businessRuleTask", "callActivity", "exclusiveGateway",
            "parallelGateway", "inclusiveGateway", "eventBasedGateway", "subProcess", "sequenceFlow", "incoming",
            "outgoing", "extensionElements", "documentation", "messageEventDefinition", "timerEventDefinition",
            "timeDuration", "timeDate", "timeCycle", "errorEventDefinition", "terminateEventDefinition", "message",
            "error", "laneSet", "lane", "flowNodeRef", "textAnnotation", "text", "association",
            "conditionExpression", "collaboration", "participant"
        };

        public static readonly IReadOnlySet<string> DmnElements = new HashSet<string>(StringComparer.Ordinal)
        {
            "definitions", "decision", "decisionTable", "input", "inputExpression", "inputValues", "output",
            "outputValues", "rule", "inputEntry", "outputEntry", "description", "informationRequirement",
            "requiredDecision", "requiredInput", "variable", "inputData", "text", "question", "allowedAnswers",
            "extensionElements", "literalExpression"
        };

        public static readonly IReadOnlySet<string> ExtensionElements = new HashSet<string>(StringComparer.Ordinal)
        {
            "properties", "property", "inputOutput", "inputParameter", "outputParameter", "in", "out"
        };

        public static readonly IReadOnlySet<string> ExtensionAttributes = new HashSet<string>(StringComparer.Ordinal)
        {
            "historyTimeToLive", "type", "topic", "formKey", "candidateGroups", "decisionRef", "decisionRefBinding",
            "mapDecisionResult", "resultVariable", "calledElementBinding"
        };

        public static readonly IReadOnlySet<string> DeniedAttributes = new HashSet<string>(StringComparer.Ordinal)
        {
            "class", "delegateExpression", "expression", "scriptFormat", "resource", "implementation", "language",
            "variableMappingClass", "variableMappingDelegateExpression", "expressionLanguage"
        };

        public static readonly IReadOnlySet<string> DecisionTypes = new HashSet<string>(StringComparer.Ordinal)
        {
            "string", "integer", "long", "double", "boolean", "date"
        };

        public static readonly IReadOnlySet<string> HitPolicies = new HashSet<string>(StringComparer.Ordinal)
        {
            "UNIQUE", "FIRST", "ANY", "COLLECT", "RULE ORDER", "PRIORITY", "OUTPUT ORDER"
        };

        public static readonly IReadOnlySet<string> Aggregations = new HashSet<string>(StringComparer.Ordinal)
        {
            "SUM", "MIN", "MAX", "COUNT"
        };

        public static readonly Regex Duration = new(
            @"^P(?!$)(\d{1,6}Y)?(\d{1,6}M)?(\d{1,6}W)?(\d{1,6}D)?(T(?=\d)(\d{1,6}H)?(\d{1,6}M)?(\d{1,6}(\.\d{1,3})?S)?)?$",
            RegexOptions.Compiled, TimeSpan.FromSeconds(1));

        public static readonly Regex Date = new(
            @"^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}(:\d{2}(\.\d{1,7})?)?(Z|[+\-]\d{2}:?\d{2})?$",
            RegexOptions.Compiled, TimeSpan.FromSeconds(1));

        public static readonly Regex CyclePrefix = new(@"^R\d{0,6}/", RegexOptions.Compiled,
            TimeSpan.FromSeconds(1));

        public static readonly Regex Shown = new(@"^[A-Za-z_][A-Za-z0-9_.\-]{0,99}$", RegexOptions.Compiled,
            TimeSpan.FromSeconds(1));

        public static readonly IReadOnlySet<string> DecisionResultMappings = new HashSet<string>(StringComparer.Ordinal)
        {
            "singleEntry", "singleResult", "collectEntries", "resultList"
        };

        public static readonly IReadOnlySet<string> ErrorHandledTopicFamilies =
            new HashSet<string>(StringComparer.Ordinal)
            {
                "agent", "step", "case", "decision", "approval", "tool"
            };

        public static readonly Regex Name = NamePattern();
        public static readonly Regex Key = KeyPattern();
        public static readonly Regex Identifier = IdentifierPattern();

        public static readonly Regex Topic = TopicPattern();

        public static readonly Regex FormKey = FormKeyPattern();

        public static readonly Regex FormGuid = FormGuidPattern();

        public static readonly Regex StartFormVariable = StartFormVariablePattern();

        public static readonly Regex CandidateGroups = CandidateGroupsPattern();

        [GeneratedRegex(@"^[A-Za-z0-9][A-Za-z0-9 _.\-]{0,99}$")]
        private static partial Regex NamePattern();

        [GeneratedRegex(@"^[A-Za-z][A-Za-z0-9_\-]{0,63}$")]
        private static partial Regex KeyPattern();

        [GeneratedRegex("^[A-Za-z_][A-Za-z0-9_]{0,63}$")]
        private static partial Regex IdentifierPattern();

        [GeneratedRegex(@"^jube\.(?<family>agent|step|case|notify|decision|approval|tool)\.[A-Za-z0-9_.\-]{1,100}$")]
        private static partial Regex TopicPattern();

        [GeneratedRegex("^jube-case-form:[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}$")]
        private static partial Regex FormKeyPattern();

        [GeneratedRegex("^[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}$")]
        private static partial Regex FormGuidPattern();

        [GeneratedRegex("^[A-Za-z][A-Za-z0-9_]{0,63}$")]
        private static partial Regex StartFormVariablePattern();

        [GeneratedRegex(@"^[A-Za-z0-9 _.,\-]{1,200}$")]
        private static partial Regex CandidateGroupsPattern();
    }
}