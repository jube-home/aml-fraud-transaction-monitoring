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

using System.Security;
using Jube.Service.Process.Library.Models;

namespace Jube.Service.Process.Library
{
    internal static class ProcessScenarioElements
    {
        public const string Reviewers = "Administrator";
        public const string Supervisors = "Process Supervisor,Administrator";
        public const string Analysts = "Process Analyst,Process Supervisor,Administrator";

        public const string InformationReceivedMessage =
            "<bpmn:message id=\"informationReceived\" name=\"information-received\"/>";

        public static string Start(string id, string name)
        {
            return $"<bpmn:startEvent id=\"{id}\" name=\"{Escape(name)}\"/>";
        }

        public static string End(string id, string name)
        {
            return $"<bpmn:endEvent id=\"{id}\" name=\"{Escape(name)}\"/>";
        }

        public static string Person(
            string id, string name, string groups, string due, string instruction, bool differentPerson = false,
            string? outcomes = null, string? outcomesNeedingReason = null, bool workingHours = false,
            string? formGuid = null, string? formVariables = null)
        {
            var properties =
                (differentPerson ? Property(ProcessTaskPolicies.DifferentPersonProperty, "true") : string.Empty)
                + (outcomes is null ? string.Empty : Property(ProcessTaskPolicies.OutcomesProperty, outcomes))
                + (outcomesNeedingReason is null
                    ? string.Empty
                    : Property(ProcessTaskPolicies.OutcomeNeedsReasonProperty, outcomesNeedingReason))
                + (formVariables is null ? string.Empty : Property(ProcessFormVariables.Property, formVariables))
                + Property(workingHours ? ProcessTaskPolicies.DueBusinessProperty : ProcessTaskPolicies.DueProperty,
                    due);

            var form = formGuid is null ? string.Empty : $" camunda:formKey=\"jube-case-form:{formGuid}\"";

            return $"<bpmn:userTask id=\"{id}\" name=\"{Escape(name)}\" camunda:candidateGroups=\"{groups}\"{form}>" +
                   $"<bpmn:documentation>{Escape(instruction)}</bpmn:documentation>" +
                   $"<bpmn:extensionElements><camunda:properties>{properties}</camunda:properties></bpmn:extensionElements>" +
                   "</bpmn:userTask>";
        }

        public static string Tool(string id, string name, string tool, string note, params LibraryInput[] inputs)
        {
            var parameters = string.Concat(inputs.Select(i => i.ToXml()));

            return
                $"<bpmn:serviceTask id=\"{id}\" name=\"{Escape(name)}\" camunda:type=\"external\" camunda:topic=\"jube.tool.{tool}\">" +
                Note(note) +
                $"<bpmn:extensionElements><camunda:inputOutput>{parameters}</camunda:inputOutput></bpmn:extensionElements>" +
                "</bpmn:serviceTask>";
        }

        public static string Topic(string id, string name, string topic, string note)
        {
            return
                $"<bpmn:serviceTask id=\"{id}\" name=\"{Escape(name)}\" camunda:type=\"external\" camunda:topic=\"{topic}\">{Note(note)}</bpmn:serviceTask>";
        }

        public static string Gateway(string id, string name, string defaultFlow, string note)
        {
            return
                $"<bpmn:exclusiveGateway id=\"{id}\" name=\"{Escape(name)}\" default=\"{defaultFlow}\">{Note(note)}</bpmn:exclusiveGateway>";
        }

        public static string WaitGateway(string id, string name, string note)
        {
            return $"<bpmn:eventBasedGateway id=\"{id}\" name=\"{Escape(name)}\">{Note(note)}</bpmn:eventBasedGateway>";
        }

        public static string MessageCatch(string id, string name)
        {
            return
                $"<bpmn:intermediateCatchEvent id=\"{id}\" name=\"{Escape(name)}\"><bpmn:messageEventDefinition messageRef=\"informationReceived\"/></bpmn:intermediateCatchEvent>";
        }

        public static string TimerCatch(string id, string name, string duration, string note)
        {
            return
                $"<bpmn:intermediateCatchEvent id=\"{id}\" name=\"{Escape(name)}\">{Note(note)}<bpmn:timerEventDefinition>" +
                $"<bpmn:timeDuration>{duration}</bpmn:timeDuration></bpmn:timerEventDefinition></bpmn:intermediateCatchEvent>";
        }

        public static string Catch(string id, string host)
        {
            return
                $"<bpmn:boundaryEvent id=\"{id}\" attachedToRef=\"{host}\"><bpmn:errorEventDefinition/></bpmn:boundaryEvent>";
        }

        public static string TimerBoundary(string id, string host, string duration, string note)
        {
            return
                $"<bpmn:boundaryEvent id=\"{id}\" name=\"{duration}\" attachedToRef=\"{host}\">{Note(note)}<bpmn:timerEventDefinition>" +
                $"<bpmn:timeDuration>{duration}</bpmn:timeDuration></bpmn:timerEventDefinition></bpmn:boundaryEvent>";
        }

        public static string Condition(string expression)
        {
            return
                $"<bpmn:conditionExpression xsi:type=\"bpmn:tFormalExpression\">{expression}</bpmn:conditionExpression>";
        }

        public static string OutcomeIs(string task, string outcome)
        {
            return Condition($"not empty {task}_outcome and {task}_outcome eq '{outcome}'");
        }

        public static string VariableIs(string variable, string value)
        {
            return Condition($"not empty {variable} and {variable} eq '{value}'");
        }

        public static string Purpose(string purpose, string starts, string produces, string owner)
        {
            return $"Purpose: {purpose}\nStarts when: {starts}\nProduces: {produces}\nOwner: {owner}";
        }

        // ReSharper disable once ConvertToExtensionBlock
        public static LibraryDiagram ToolStep(this LibraryDiagram diagram, string id, string name, int column, int row,
            string tool, string note, string onError, params LibraryInput[] inputs)
        {
            return diagram
                .Node(id, "serviceTask", column, row, Tool(id, name, tool, note, inputs))
                .Boundary(id + "Failed", id, 0, Catch(id + "Failed", id))
                .Flow(id + "Error", id + "Failed", onError);
        }

        // ReSharper disable once ConvertToExtensionBlock
        public static LibraryDiagram TopicStep(this LibraryDiagram diagram, string id, string name, int column, int row,
            string topic, string note, string onError)
        {
            return diagram
                .Node(id, "serviceTask", column, row, Topic(id, name, topic, note))
                .Boundary(id + "Failed", id, 0, Catch(id + "Failed", id))
                .Flow(id + "Error", id + "Failed", onError);
        }

        private static string Property(string name, string value)
        {
            return $"<camunda:property name=\"{name}\" value=\"{Escape(value)}\"/>";
        }

        private static string Note(string text)
        {
            return $"<bpmn:documentation>{Escape(text)}</bpmn:documentation>";
        }

        private static string Escape(string text)
        {
            return SecurityElement.Escape(text);
        }
    }
}