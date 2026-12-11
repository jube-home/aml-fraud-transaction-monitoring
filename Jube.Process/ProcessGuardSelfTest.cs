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

using System.Text;
using Jube.Process.Abstractions.Models;

namespace Jube.Process
{
    internal static class ProcessGuardSelfTest
    {
        private const string Header =
            "<?xml version=\"1.0\" encoding=\"UTF-8\"?>"
            + "<bpmn:definitions xmlns:bpmn=\"http://www.omg.org/spec/BPMN/20100524/MODEL\" "
            + "xmlns:camunda=\"http://camunda.org/schema/1.0/bpmn\" id=\"d\" "
            + "targetNamespace=\"http://jube.selftest/process\">";

        public static readonly ProcessDefinitionSubmission Benign = Submission("SelfTestBenign",
            Header
            + "<bpmn:process id=\"selftest\" isExecutable=\"true\" camunda:historyTimeToLive=\"7\">"
            + "<bpmn:startEvent id=\"s\"/>"
            + "<bpmn:serviceTask id=\"t\" camunda:type=\"external\" camunda:topic=\"jube.step.selftest\"/>"
            + "<bpmn:boundaryEvent id=\"b\" attachedToRef=\"t\"><bpmn:errorEventDefinition/></bpmn:boundaryEvent>"
            + "<bpmn:endEvent id=\"e\"/><bpmn:endEvent id=\"e2\"/>"
            + "<bpmn:sequenceFlow id=\"f3\" sourceRef=\"b\" targetRef=\"e2\"/>"
            + "<bpmn:sequenceFlow id=\"f1\" sourceRef=\"s\" targetRef=\"t\"/>"
            + "<bpmn:sequenceFlow id=\"f2\" sourceRef=\"t\" targetRef=\"e\">"
            + "<bpmn:conditionExpression>priority eq 1</bpmn:conditionExpression></bpmn:sequenceFlow>"
            + "</bpmn:process></bpmn:definitions>");

        public static readonly IReadOnlyList<ProcessDefinitionSubmission> Hostile =
        [
            Submission("SelfTestScriptTask",
                Header
                + "<bpmn:process id=\"p\" camunda:historyTimeToLive=\"7\"><bpmn:scriptTask id=\"t\" "
                + "scriptFormat=\"groovy\"><bpmn:script>1+1</bpmn:script></bpmn:scriptTask></bpmn:process>"
                + "</bpmn:definitions>"),
            Submission("SelfTestClass",
                Header
                + "<bpmn:process id=\"p\" camunda:historyTimeToLive=\"7\"><bpmn:serviceTask id=\"t\" "
                + "camunda:class=\"java.lang.Object\"/></bpmn:process></bpmn:definitions>"),
            Submission("SelfTestExpression",
                Header
                + "<bpmn:process id=\"p\" camunda:historyTimeToLive=\"7\"><bpmn:serviceTask id=\"t\" "
                + "camunda:expression=\"${1+1}\"/></bpmn:process></bpmn:definitions>"),
            Submission("SelfTestDelimiter",
                Header
                + "<bpmn:process id=\"p\" camunda:historyTimeToLive=\"7\"><bpmn:sequenceFlow id=\"f\">"
                + "<bpmn:conditionExpression>${priority == 1}</bpmn:conditionExpression></bpmn:sequenceFlow>"
                + "</bpmn:process></bpmn:definitions>"),
            Submission("SelfTestMethodCall",
                Header
                + "<bpmn:process id=\"p\" camunda:historyTimeToLive=\"7\"><bpmn:sequenceFlow id=\"f\">"
                + "<bpmn:conditionExpression>priority.getClass()</bpmn:conditionExpression></bpmn:sequenceFlow>"
                + "</bpmn:process></bpmn:definitions>"),
            Submission("SelfTestDoctype",
                "<?xml version=\"1.0\"?><!DOCTYPE d [<!ENTITY x \"x\">]>"
                + Header.Replace("<?xml version=\"1.0\" encoding=\"UTF-8\"?>", string.Empty)
                + "<bpmn:process id=\"p\" camunda:historyTimeToLive=\"7\"/></bpmn:definitions>")
        ];

        private static ProcessDefinitionSubmission Submission(string name, string xml)
        {
            return new ProcessDefinitionSubmission(1, ProcessDefinitionKind.Bpmn, name, Encoding.UTF8.GetBytes(xml));
        }
    }
}
