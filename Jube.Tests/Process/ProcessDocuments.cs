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

namespace Jube.Test.Process
{
    public static class ProcessDocuments
    {
        public const string BpmnHeader =
            "<?xml version=\"1.0\" encoding=\"UTF-8\"?>"
            + "<bpmn:definitions xmlns:bpmn=\"http://www.omg.org/spec/BPMN/20100524/MODEL\" "
            + "xmlns:camunda=\"http://camunda.org/schema/1.0/bpmn\" "
            + "xmlns:fluxnova=\"http://fluxnova.finos.org/schema/1.0/bpmn\" "
            + "xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\" "
            + "xmlns:jube=\"http://jube.io/schema/process/1.0\" id=\"defs\" "
            + "targetNamespace=\"http://jube.test/process\">";

        public const string BpmnFooter = "</bpmn:definitions>";

        public static string Process(string content, string id = "demo",
            string attributes = "camunda:historyTimeToLive=\"7\"")
        {
            return BpmnHeader + $"<bpmn:process id=\"{id}\" isExecutable=\"true\" {attributes}>"
                              + "<bpmn:documentation>Purpose: A test process.</bpmn:documentation>" + content
                              + "</bpmn:process>" + BpmnFooter;
        }

        public static string Plain(string topic = "jube.step.demo", string id = "demo")
        {
            return Process(
                "<bpmn:startEvent id=\"s\"/>"
                + $"<bpmn:serviceTask id=\"t\" camunda:type=\"external\" camunda:topic=\"{topic}\">"
                + "<bpmn:documentation>Does the demonstration step.</bpmn:documentation></bpmn:serviceTask>"
                + "<bpmn:userTask id=\"u\" camunda:candidateGroups=\"analysts\">"
                + "<bpmn:documentation>Review the case and press Done.</bpmn:documentation></bpmn:userTask>"
                + "<bpmn:boundaryEvent id=\"b\" attachedToRef=\"t\"><bpmn:errorEventDefinition/></bpmn:boundaryEvent>"
                + "<bpmn:endEvent id=\"e\" name=\"Done\"/><bpmn:endEvent id=\"e2\" name=\"Failed\"/>"
                + "<bpmn:sequenceFlow id=\"f4\" sourceRef=\"b\" targetRef=\"e2\"/>"
                + "<bpmn:sequenceFlow id=\"f1\" sourceRef=\"s\" targetRef=\"t\"/>"
                + "<bpmn:sequenceFlow id=\"f2\" sourceRef=\"t\" targetRef=\"u\"/>"
                + "<bpmn:sequenceFlow id=\"f3\" sourceRef=\"u\" targetRef=\"e\"/>", id);
        }

        public const string Dmn =
            "<?xml version=\"1.0\" encoding=\"UTF-8\"?>"
            + "<definitions xmlns=\"https://www.omg.org/spec/DMN/20191111/MODEL/\" "
            + "xmlns:camunda=\"http://camunda.org/schema/1.0/dmn\" id=\"d\" name=\"d\" "
            + "namespace=\"http://jube.test/dmn\">"
            + "<decision id=\"risk_band\" name=\"Risk band\" camunda:historyTimeToLive=\"7\"><decisionTable id=\"t\" hitPolicy=\"FIRST\">"
            + "<input id=\"i\" label=\"Score\"><inputExpression id=\"ie\" typeRef=\"integer\"><text>score</text>"
            + "</inputExpression></input><output id=\"o\" name=\"band\" typeRef=\"string\"/>"
            + "<rule id=\"r1\"><inputEntry id=\"r1i\"><text>&gt;= 80</text></inputEntry>"
            + "<outputEntry id=\"r1o\"><text>\"HIGH\"</text></outputEntry></rule>"
            + "<rule id=\"r2\"><inputEntry id=\"r2i\"><text></text></inputEntry>"
            + "<outputEntry id=\"r2o\"><text>\"LOW\"</text></outputEntry></rule>"
            + "</decisionTable></decision></definitions>";

        public static ProcessDefinitionSubmission Bpmn(string xml, string name = "Demo", int tenant = 1)
        {
            return new ProcessDefinitionSubmission(tenant, ProcessDefinitionKind.Bpmn, name,
                Encoding.UTF8.GetBytes(xml));
        }

        public static ProcessDefinitionSubmission DmnSubmission(string xml, string name = "Risk", int tenant = 1)
        {
            return new ProcessDefinitionSubmission(tenant, ProcessDefinitionKind.Dmn, name,
                Encoding.UTF8.GetBytes(xml));
        }
    }
}