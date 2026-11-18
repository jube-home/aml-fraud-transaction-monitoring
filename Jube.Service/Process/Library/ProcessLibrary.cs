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

using Jube.Process.Abstractions.Models;

namespace Jube.Service.Process.Library
{
    public static class ProcessLibrary
    {
        public const string DecisionReviewKey = "decision-review";
        public const string DecisionTwoReviewsKey = "decision-two-reviews";
        public const string EscalateOnBreachKey = "escalate-on-breach";
        public const string RequestInformationKey = "request-information";
        public const string TriageNewCaseKey = "triage-new-case";
        public const string ReviewRoutingKey = "review_routing";
        public const string ApprovalReviewKey = "approval-review";
        public const string ReviewerRole = "Administrator";

        private static string RejectWhen(string task)
        {
            return $"${{!empty {task}_outcome &amp;&amp; {task}_outcome == 'reject'}}";
        }

        public static readonly IReadOnlyList<ProcessLibraryDefinition> Definitions =
        [
            new(DecisionReviewKey, "Review and decide",
                "One person other than the requester reviews a decision request and approves or rejects it. " +
                "Seven days without a review expires it. Works for every kind of decision.",
                DecisionReview(), ProcessDefinitionKind.Bpmn),
            new(DecisionTwoReviewsKey, "Two reviews then decide",
                "Two different people other than the requester review a decision request one after the other; " +
                "either can reject it, and both must approve before it is applied. Bind it with two required " +
                "approvers for the strongest check. Seven days without a review at either step expires it.",
                DecisionTwoReviews(), ProcessDefinitionKind.Bpmn),
            new(ApprovalReviewKey, "Approve a change",
                "One person other than the maker reviews a change to a model and approves or rejects it. The " +
                "approve step records the approval as each reviewer, through the ordinary approval service, so it " +
                "refuses a maker, someone without the approval permission and a stale version. Seven days " +
                "without a review ends the process and leaves the change waiting for ordinary approval.",
                ApprovalReview(), ProcessDefinitionKind.Bpmn),
            new(EscalateOnBreachKey, "Escalate on breach",
                "When a case checklist item misses its service level, a task for the Administrator role to review " +
                "the breach, due in four hours. Start it from the case checklist SLA breached event.",
                EscalateOnBreach(), ProcessDefinitionKind.Bpmn),
            new(RequestInformationKey, "Request information",
                "A task to ask for information about a case, then waiting for the reply: a message named " +
                "information-received starts a review of the reply, and three days of silence start a task to " +
                "chase it. Start it by hand on a case and correlate the message with a hook.",
                RequestInformation(), ProcessDefinitionKind.Bpmn),
            new(TriageNewCaseKey, "Triage a new case",
                "Looks up the review queue for a new case in the review_routing decision table, which routes by " +
                "priority, and creates a review task with a shorter due time for senior cases. Start it from the " +
                "case created event.",
                TriageNewCase(), ProcessDefinitionKind.Bpmn),
            new(ReviewRoutingKey, "Review routing",
                "A decision table that names the review queue for a case from its priority: 4 and above is senior, " +
                "everything else standard. Edit the table to match the tenant, then submit and approve it.",
                ReviewRouting(), ProcessDefinitionKind.Dmn)
        ];

        private static string Task(string id, string name, string due, bool differentPerson)
        {
            var different = differentPerson
                ? "<camunda:property name=\"jube.differentPerson\" value=\"true\"/>"
                : string.Empty;

            return $"<bpmn:userTask id=\"{id}\" name=\"{name}\" camunda:candidateGroups=\"{ReviewerRole}\">" +
                   "<bpmn:extensionElements><camunda:properties>" + different +
                   $"<camunda:property name=\"jube.due\" value=\"{due}\"/></camunda:properties>" +
                   "</bpmn:extensionElements></bpmn:userTask>";
        }

        private static string Service(string id, string name, string topic)
        {
            return $"<bpmn:serviceTask id=\"{id}\" name=\"{name}\" camunda:type=\"external\" camunda:topic=\"{topic}\"/>";
        }

        private static string Catch(string id, string host)
        {
            return $"<bpmn:boundaryEvent id=\"{id}\" attachedToRef=\"{host}\"><bpmn:errorEventDefinition/></bpmn:boundaryEvent>";
        }

        private static string Timer(string id, string host, string duration)
        {
            return $"<bpmn:boundaryEvent id=\"{id}\" name=\"{duration}\" attachedToRef=\"{host}\"><bpmn:timerEventDefinition>" +
                   $"<bpmn:timeDuration>{duration}</bpmn:timeDuration></bpmn:timerEventDefinition></bpmn:boundaryEvent>";
        }

        private static string End(string id, string name)
        {
            return $"<bpmn:endEvent id=\"{id}\" name=\"{name}\"/>";
        }

        private static string Condition(string expression)
        {
            return $"<bpmn:conditionExpression xsi:type=\"bpmn:tFormalExpression\">{expression}</bpmn:conditionExpression>";
        }

        private static string DecisionReview()
        {
            return new LibraryDiagram("decision-review", "Review and decide")
                .Node("start", "startEvent", 0, 1, "<bpmn:startEvent id=\"start\" name=\"Requested\"/>")
                .Node("review", "userTask", 1, 1, Task("review", "Review the request", "P2D", true))
                .Boundary("timeout", "review", 0, Timer("timeout", "review", "P7D"))
                .Node("route", "exclusiveGateway", 2, 1, "<bpmn:exclusiveGateway id=\"route\" name=\"Rejected?\" default=\"toApply\"/>")
                .Node("apply", "serviceTask", 3, 0, Service("apply", "Apply", "jube.decision.apply"))
                .Boundary("applyFailed", "apply", 0, Catch("applyFailed", "apply"))
                .Node("reject", "serviceTask", 3, 2, Service("reject", "Reject", "jube.decision.reject"))
                .Boundary("rejectFailed", "reject", 0, Catch("rejectFailed", "reject"))
                .Node("expire", "serviceTask", 1, 3, Service("expire", "Expire", "jube.decision.expire"))
                .Boundary("expireFailed", "expire", 0, Catch("expireFailed", "expire"))
                .Node("doneApplied", "endEvent", 4, 0, End("doneApplied", "Applied"))
                .Node("doneRejected", "endEvent", 4, 2, End("doneRejected", "Rejected"))
                .Node("doneExpired", "endEvent", 2, 3, End("doneExpired", "Expired"))
                .Node("doneFailed", "endEvent", 4, 4, End("doneFailed", "Could not settle"))
                .Flow("toReview", "start", "review")
                .Flow("toRoute", "review", "route")
                .Flow("toReject", "route", "reject", Condition(RejectWhen("review")))
                .Flow("toApply", "route", "apply")
                .Flow("appliedEnd", "apply", "doneApplied")
                .Flow("rejectedEnd", "reject", "doneRejected")
                .Flow("toExpire", "timeout", "expire")
                .Flow("expiredEnd", "expire", "doneExpired")
                .Flow("applyToReject", "applyFailed", "reject")
                .Flow("rejectToFailed", "rejectFailed", "doneFailed")
                .Flow("expireToFailed", "expireFailed", "doneFailed")
                .Build();
        }

        private static string DecisionTwoReviews()
        {
            return new LibraryDiagram("decision-two-reviews", "Two reviews then decide")
                .Node("start", "startEvent", 0, 1, "<bpmn:startEvent id=\"start\" name=\"Requested\"/>")
                .Node("first", "userTask", 1, 1, Task("first", "First review", "P2D", true))
                .Boundary("firstTimeout", "first", 0, Timer("firstTimeout", "first", "P7D"))
                .Node("firstRoute", "exclusiveGateway", 2, 1, "<bpmn:exclusiveGateway id=\"firstRoute\" name=\"Rejected?\" default=\"toSecond\"/>")
                .Node("second", "userTask", 3, 1, Task("second", "Second review", "P2D", true))
                .Boundary("secondTimeout", "second", 0, Timer("secondTimeout", "second", "P7D"))
                .Node("secondRoute", "exclusiveGateway", 4, 1, "<bpmn:exclusiveGateway id=\"secondRoute\" name=\"Rejected?\" default=\"toApply\"/>")
                .Node("apply", "serviceTask", 5, 0, Service("apply", "Apply", "jube.decision.apply"))
                .Boundary("applyFailed", "apply", 0, Catch("applyFailed", "apply"))
                .Node("reject", "serviceTask", 5, 2, Service("reject", "Reject", "jube.decision.reject"))
                .Boundary("rejectFailed", "reject", 0, Catch("rejectFailed", "reject"))
                .Node("expire", "serviceTask", 2, 3, Service("expire", "Expire", "jube.decision.expire"))
                .Boundary("expireFailed", "expire", 0, Catch("expireFailed", "expire"))
                .Node("doneApplied", "endEvent", 6, 0, End("doneApplied", "Applied"))
                .Node("doneRejected", "endEvent", 6, 2, End("doneRejected", "Rejected"))
                .Node("doneExpired", "endEvent", 3, 3, End("doneExpired", "Expired"))
                .Node("doneFailed", "endEvent", 6, 4, End("doneFailed", "Could not settle"))
                .Flow("toFirst", "start", "first")
                .Flow("toFirstRoute", "first", "firstRoute")
                .Flow("firstToReject", "firstRoute", "reject", Condition(RejectWhen("first")))
                .Flow("toSecond", "firstRoute", "second")
                .Flow("toSecondRoute", "second", "secondRoute")
                .Flow("secondToReject", "secondRoute", "reject", Condition(RejectWhen("second")))
                .Flow("toApply", "secondRoute", "apply")
                .Flow("appliedEnd", "apply", "doneApplied")
                .Flow("rejectedEnd", "reject", "doneRejected")
                .Flow("firstExpires", "firstTimeout", "expire")
                .Flow("secondExpires", "secondTimeout", "expire")
                .Flow("expiredEnd", "expire", "doneExpired")
                .Flow("applyToReject", "applyFailed", "reject")
                .Flow("rejectToFailed", "rejectFailed", "doneFailed")
                .Flow("expireToFailed", "expireFailed", "doneFailed")
                .Build();
        }

        private static string ApprovalReview()
        {
            return new LibraryDiagram("approval-review", "Approve a change")
                .Node("start", "startEvent", 0, 1, "<bpmn:startEvent id=\"start\" name=\"Sent for approval\"/>")
                .Node("review", "userTask", 1, 1, Task("review", "Review the change", "P2D", true))
                .Boundary("timeout", "review", 0, Timer("timeout", "review", "P7D"))
                .Node("route", "exclusiveGateway", 2, 1, "<bpmn:exclusiveGateway id=\"route\" name=\"Rejected?\" default=\"toApprove\"/>")
                .Node("approve", "serviceTask", 3, 0, Service("approve", "Approve", "jube.approval.approve"))
                .Boundary("approveFailed", "approve", 0, Catch("approveFailed", "approve"))
                .Node("reject", "serviceTask", 3, 2, Service("reject", "Reject", "jube.approval.reject"))
                .Boundary("rejectFailed", "reject", 0, Catch("rejectFailed", "reject"))
                .Node("doneApproved", "endEvent", 4, 0, End("doneApproved", "Approved"))
                .Node("doneRejected", "endEvent", 4, 2, End("doneRejected", "Rejected"))
                .Node("doneWaiting", "endEvent", 1, 3, End("doneWaiting", "Left for ordinary approval"))
                .Node("doneFailed", "endEvent", 4, 4, End("doneFailed", "Could not settle"))
                .Flow("toReview", "start", "review")
                .Flow("toRoute", "review", "route")
                .Flow("toReject", "route", "reject", Condition(RejectWhen("review")))
                .Flow("toApprove", "route", "approve")
                .Flow("approvedEnd", "approve", "doneApproved")
                .Flow("rejectedEnd", "reject", "doneRejected")
                .Flow("toWaiting", "timeout", "doneWaiting")
                .Flow("approveToReject", "approveFailed", "reject")
                .Flow("rejectToFailed", "rejectFailed", "doneFailed")
                .Build();
        }

        private static string EscalateOnBreach()
        {
            return new LibraryDiagram("escalate-on-breach", "Escalate on breach")
                .Node("start", "startEvent", 0, 0, "<bpmn:startEvent id=\"start\" name=\"Service level missed\"/>")
                .Node("review", "userTask", 1, 0, Task("review", "Review the breach", "PT4H", false))
                .Node("done", "endEvent", 2, 0, End("done", "Reviewed"))
                .Flow("toReview", "start", "review")
                .Flow("toDone", "review", "done")
                .Build();
        }

        private static string RequestInformation()
        {
            return new LibraryDiagram("request-information", "Request information")
                .Extra("<bpmn:message id=\"informationReceived\" name=\"information-received\"/>")
                .Node("start", "startEvent", 0, 0, "<bpmn:startEvent id=\"start\" name=\"Information needed\"/>")
                .Node("ask", "userTask", 1, 0, Task("ask", "Ask for the information", "P1D", false))
                .Node("wait", "eventBasedGateway", 2, 0, "<bpmn:eventBasedGateway id=\"wait\" name=\"Reply?\"/>")
                .Node("replied", "intermediateCatchEvent", 3, 0, "<bpmn:intermediateCatchEvent id=\"replied\" name=\"Reply received\"><bpmn:messageEventDefinition messageRef=\"informationReceived\"/></bpmn:intermediateCatchEvent>")
                .Node("silence", "intermediateCatchEvent", 3, 1, "<bpmn:intermediateCatchEvent id=\"silence\" name=\"3 days\"><bpmn:timerEventDefinition><bpmn:timeDuration>P3D</bpmn:timeDuration></bpmn:timerEventDefinition></bpmn:intermediateCatchEvent>")
                .Node("review", "userTask", 4, 0, Task("review", "Review the reply", "P2D", false))
                .Node("chase", "userTask", 4, 1, Task("chase", "Chase the information", "P1D", false))
                .Node("doneReplied", "endEvent", 5, 0, End("doneReplied", "Reviewed"))
                .Node("doneChased", "endEvent", 5, 1, End("doneChased", "Chased"))
                .Flow("toAsk", "start", "ask")
                .Flow("toWait", "ask", "wait")
                .Flow("toReplied", "wait", "replied")
                .Flow("toSilence", "wait", "silence")
                .Flow("toReview", "replied", "review")
                .Flow("toChase", "silence", "chase")
                .Flow("repliedEnd", "review", "doneReplied")
                .Flow("chasedEnd", "chase", "doneChased")
                .Build();
        }

        private static string TriageNewCase()
        {
            return new LibraryDiagram("triage-new-case", "Triage a new case")
                .Node("start", "startEvent", 0, 0, "<bpmn:startEvent id=\"start\" name=\"Case created\"/>")
                .Node("route", "businessRuleTask", 1, 0,
                    "<bpmn:businessRuleTask id=\"route\" name=\"Find the queue\" camunda:decisionRef=\"review_routing\" " +
                    "camunda:decisionRefBinding=\"latest\" camunda:mapDecisionResult=\"singleEntry\" camunda:resultVariable=\"queue\"/>")
                .Node("split", "exclusiveGateway", 2, 0, "<bpmn:exclusiveGateway id=\"split\" name=\"Senior?\" default=\"toStandard\"/>")
                .Node("senior", "userTask", 3, 0, Task("senior", "Senior review", "PT2H", false))
                .Node("standard", "userTask", 3, 1, Task("standard", "Review", "P1D", false))
                .Node("doneSenior", "endEvent", 4, 0, End("doneSenior", "Reviewed"))
                .Node("doneStandard", "endEvent", 4, 1, End("doneStandard", "Reviewed"))
                .Flow("toRoute", "start", "route")
                .Flow("toSplit", "route", "split")
                .Flow("toSenior", "split", "senior", Condition("${!empty queue &amp;&amp; queue == 'senior'}"))
                .Flow("toStandard", "split", "standard")
                .Flow("seniorEnd", "senior", "doneSenior")
                .Flow("standardEnd", "standard", "doneStandard")
                .Build();
        }

        private static string ReviewRouting()
        {
            return """
                   <?xml version="1.0" encoding="UTF-8"?>
                   <definitions xmlns="https://www.omg.org/spec/DMN/20191111/MODEL/"
                     xmlns:camunda="http://camunda.org/schema/1.0/dmn" id="review-routing" name="Review routing"
                     namespace="http://jube.io/process/library">
                     <decision id="review_routing" name="Review routing" camunda:historyTimeToLive="90">
                       <decisionTable id="reviewRoutingTable" hitPolicy="FIRST">
                         <input id="priorityInput" label="Priority">
                           <inputExpression id="priorityExpression" typeRef="integer"><text>priority</text></inputExpression>
                         </input>
                         <output id="queueOutput" name="queue" typeRef="string"/>
                         <rule id="senior"><inputEntry id="seniorInput"><text>&gt;= 4</text></inputEntry>
                           <outputEntry id="seniorOutput"><text>"senior"</text></outputEntry></rule>
                         <rule id="standard"><inputEntry id="standardInput"><text></text></inputEntry>
                           <outputEntry id="standardOutput"><text>"standard"</text></outputEntry></rule>
                       </decisionTable>
                     </decision>
                   </definitions>
                   """;
        }
    }
}
