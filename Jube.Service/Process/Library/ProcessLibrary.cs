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
        public const string PlatformHealthReviewKey = "platform-health-review";
        public const string PlatformHealthAgentTopic = "jube.agent.platform-ops";
        public const string PlatformHealthPrompt = "Review the health of the platform now: the engine and its backlog, the database, the cache, the logs and the containers. Reply with one first line of exactly VERDICT: OK, VERDICT: DEGRADED or VERDICT: CRITICAL, then a short summary with the evidence.";
        public const string PlatformHealthStartFormGuid = "7d2f6b3e-4c19-4f0a-9a52-3b8e1d6c5a47";
        public const string PlatformHealthStartFormName = "Platform health review request";
        public const string PlatformHealthStartFormHtml = "<p>Who should be told if the review finds a problem?</p>\n<label for=\"to\">Email address or addresses to tell</label><br>\n<input type=\"text\" name=\"to\">";
        public const string ReviewerRole = "Administrator";

        private static string RejectWhen(string task)
        {
            return OutcomeIs(task, "reject");
        }

        private static string OutcomeIs(string task, string outcome)
        {
            return $"${{!empty {task}_outcome &amp;&amp; {task}_outcome == '{outcome}'}}";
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
            new(PlatformHealthReviewKey, "Platform health review",
                "Asks the Platform Ops agent for the health of the platform. The agent's reply must begin with " +
                "VERDICT: OK, VERDICT: DEGRADED or VERDICT: CRITICAL, and anything else is treated as DEGRADED. " +
                "OK ends the process. Otherwise a task for the Administrator role to read the summary, due in " +
                "thirty minutes; CRITICAL also emails first. Silence for thirty minutes, or the escalate outcome, " +
                "emails and ends as Escalated. Start it from a case with Start a process, which asks for the email address " +
                "or addresses to tell and passes them to the process as the text variable to; the prompt to the agent is fixed in the diagram. Needs Ask Jooby enabled.",
                PlatformHealthReview(), ProcessDefinitionKind.Bpmn),
            new(ReviewRoutingKey, "Review routing",
                "A decision table that names the review queue for a case from its priority: 4 and above is senior, " +
                "everything else standard. Edit the table to match the tenant, then submit and approve it.",
                ReviewRouting(), ProcessDefinitionKind.Dmn)
        ];

        private static string Task(
            string id, string name, string due, bool differentPerson, string instruction,
            string? outcomes = null, string? outcomesNeedingReason = null)
        {
            var different = differentPerson
                ? "<camunda:property name=\"jube.differentPerson\" value=\"true\"/>"
                : string.Empty;

            var declared = outcomes is null
                ? string.Empty
                : $"<camunda:property name=\"{ProcessTaskPolicies.OutcomesProperty}\" value=\"{outcomes}\"/>"
                  + (outcomesNeedingReason is null
                      ? string.Empty
                      : $"<camunda:property name=\"{ProcessTaskPolicies.OutcomeNeedsReasonProperty}\" " +
                        $"value=\"{outcomesNeedingReason}\"/>");

            return $"<bpmn:userTask id=\"{id}\" name=\"{name}\" camunda:candidateGroups=\"{ReviewerRole}\">" +
                   $"<bpmn:documentation>{instruction}</bpmn:documentation>" +
                   "<bpmn:extensionElements><camunda:properties>" + different + declared +
                   $"<camunda:property name=\"jube.due\" value=\"{due}\"/></camunda:properties>" +
                   "</bpmn:extensionElements></bpmn:userTask>";
        }

        private static string Service(string id, string name, string topic)
        {
            return $"<bpmn:serviceTask id=\"{id}\" name=\"{name}\" camunda:type=\"external\" camunda:topic=\"{topic}\"/>";
        }

        private static string Mapped(string id, string name, string topic, params (string Name, string Value)[] inputs)
        {
            var parameters = string.Concat(inputs.Select(i =>
                $"<camunda:inputParameter name=\"{i.Name}\">{System.Security.SecurityElement.Escape(i.Value)}</camunda:inputParameter>"));

            return $"<bpmn:serviceTask id=\"{id}\" name=\"{name}\" camunda:type=\"external\" camunda:topic=\"{topic}\">" +
                   $"<bpmn:extensionElements><camunda:inputOutput>{parameters}</camunda:inputOutput></bpmn:extensionElements>" +
                   "</bpmn:serviceTask>";
        }

        private static string VariableIs(string variable, string value)
        {
            return $"${{!empty {variable} &amp;&amp; {variable} == '{value}'}}";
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
                .Node("review", "userTask", 1, 1, Task("review", "Review the request", "P2D", true,
                    "Read the request and its reason. Approve it if the action should go ahead, or reject it and say why."))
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
                .Node("first", "userTask", 1, 1, Task("first", "First review", "P2D", true,
                    "Read the request and its reason. Approve it if the action should go ahead, or reject it and say why. A second person reviews it after you."))
                .Boundary("firstTimeout", "first", 0, Timer("firstTimeout", "first", "P7D"))
                .Node("firstRoute", "exclusiveGateway", 2, 1, "<bpmn:exclusiveGateway id=\"firstRoute\" name=\"Rejected?\" default=\"toSecond\"/>")
                .Node("second", "userTask", 3, 1, Task("second", "Second review", "P2D", true,
                    "Read the request and its reason. The first reviewer approved it. Approve it if the action should go ahead, or reject it and say why."))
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
                .Node("review", "userTask", 1, 1, Task("review", "Review the change", "P2D", true,
                    "Check the change and its version. Approve it if it should go live, or reject it and say why."))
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
                .Node("review", "userTask", 1, 0, Task("review", "Review the breach", "PT4H", false,
                    "A case checklist item has missed its service level. Find out why, then choose Breach resolved if it is dealt with, or Escalate and say why a supervisor must take over.",
                    "resolved:Breach resolved|escalate:Escalate to a supervisor", "escalate"))
                .Node("route", "exclusiveGateway", 2, 0, "<bpmn:exclusiveGateway id=\"route\" name=\"Escalate?\" default=\"toDone\"/>")
                .Node("done", "endEvent", 3, 0, End("done", "Reviewed"))
                .Node("escalated", "endEvent", 3, 1, End("escalated", "Escalated"))
                .Flow("toReview", "start", "review")
                .Flow("toRoute", "review", "route")
                .Flow("toDone", "route", "done")
                .Flow("toEscalated", "route", "escalated", Condition(OutcomeIs("review", "escalate")))
                .Build();
        }

        private static string RequestInformation()
        {
            return new LibraryDiagram("request-information", "Request information")
                .Extra("<bpmn:message id=\"informationReceived\" name=\"information-received\"/>")
                .Node("start", "startEvent", 0, 0, "<bpmn:startEvent id=\"start\" name=\"Information needed\"/>")
                .Node("ask", "userTask", 1, 0, Task("ask", "Ask for the information", "P1D", false,
                    "Contact the person who holds the information, record what you asked for and when in a case note, then press Done."))
                .Node("wait", "eventBasedGateway", 2, 0, "<bpmn:eventBasedGateway id=\"wait\" name=\"Reply?\"/>")
                .Node("replied", "intermediateCatchEvent", 3, 0, "<bpmn:intermediateCatchEvent id=\"replied\" name=\"Reply received\"><bpmn:messageEventDefinition messageRef=\"informationReceived\"/></bpmn:intermediateCatchEvent>")
                .Node("silence", "intermediateCatchEvent", 3, 1, "<bpmn:intermediateCatchEvent id=\"silence\" name=\"3 days\"><bpmn:timerEventDefinition><bpmn:timeDuration>P3D</bpmn:timeDuration></bpmn:timerEventDefinition></bpmn:intermediateCatchEvent>")
                .Node("review", "userTask", 4, 0, Task("review", "Review the reply", "P2D", false,
                    "Read the reply that arrived as a case note and decide whether it answers the question, then choose one outcome.",
                    "satisfied:The reply answers the question|unsatisfied:It does not"))
                .Node("reviewRoute", "exclusiveGateway", 5, 0, "<bpmn:exclusiveGateway id=\"reviewRoute\" name=\"Answered?\" default=\"repliedEnd\"/>")
                .Node("chase", "userTask", 6, 1, Task("chase", "Chase the information", "P1D", false,
                    "The reply is overdue. Contact the person again and record it in a case note, then press Done."))
                .Node("doneReplied", "endEvent", 6, 0, End("doneReplied", "Reviewed"))
                .Node("doneChased", "endEvent", 7, 1, End("doneChased", "Chased"))
                .Flow("toAsk", "start", "ask")
                .Flow("toWait", "ask", "wait")
                .Flow("toReplied", "wait", "replied")
                .Flow("toSilence", "wait", "silence")
                .Flow("toReview", "replied", "review")
                .Flow("toChase", "silence", "chase")
                .Flow("toReviewRoute", "review", "reviewRoute")
                .Flow("repliedEnd", "reviewRoute", "doneReplied")
                .Flow("toChaseAgain", "reviewRoute", "chase", Condition(OutcomeIs("review", "unsatisfied")))
                .Flow("chasedEnd", "chase", "doneChased")
                .Build();
        }

        private static string PlatformHealthReview()
        {
            return new LibraryDiagram(PlatformHealthReviewKey, "Platform health review")
                .ProcessProperty(ProcessStartForm.FormProperty, PlatformHealthStartFormGuid)
                .ProcessProperty(ProcessStartForm.VariablesProperty, "to=to")
                .Node("start", "startEvent", 0, 1, "<bpmn:startEvent id=\"start\" name=\"Health check requested\"/>")
                .Node("assess", "serviceTask", 1, 1, Mapped("assess", "Assess the platform", PlatformHealthAgentTopic,
                    ("prompt", PlatformHealthPrompt)))
                .Boundary("assessFailed", "assess", 0, Catch("assessFailed", "assess"))
                .Node("route", "exclusiveGateway", 2, 1, "<bpmn:exclusiveGateway id=\"route\" name=\"Verdict?\" default=\"toReview\"/>")
                .Node("doneOk", "endEvent", 3, 0, End("doneOk", "No action needed"))
                .Node("tellCritical", "serviceTask", 3, 1, Mapped("tellCritical", "Tell engineering it is critical",
                    NotifyStepExecutor.EmailTopic,
                    ("subject", "Jube platform health review: CRITICAL"),
                    ("body", "The platform health review found a critical problem. Open My process tasks in Jube and read the summary.")))
                .Boundary("tellCriticalFailed", "tellCritical", 0, Catch("tellCriticalFailed", "tellCritical"))
                .Node("review", "userTask", 4, 2, Task("review", "Review the platform summary", "PT30M", false,
                    "Read the evidence. Fix what you can, then say what you did.",
                    "acknowledged:Acknowledged|escalate:Escalate to engineering|falsealarm:False alarm",
                    "escalate,falsealarm"))
                .Boundary("reviewTimeout", "review", 0, Timer("reviewTimeout", "review", "PT30M"))
                .Node("reviewRoute", "exclusiveGateway", 5, 2, "<bpmn:exclusiveGateway id=\"reviewRoute\" name=\"Escalate?\" default=\"toAcknowledged\"/>")
                .Node("doneAcknowledged", "endEvent", 6, 2, End("doneAcknowledged", "Acknowledged"))
                .Node("doneFalseAlarm", "endEvent", 6, 3, End("doneFalseAlarm", "False alarm"))
                .Node("tellEscalated", "serviceTask", 6, 1, Mapped("tellEscalated", "Tell engineering it is escalated",
                    NotifyStepExecutor.EmailTopic,
                    ("subject", "Jube platform health review escalated"),
                    ("body", "A platform health review was escalated or went unanswered for thirty minutes. Open My process tasks in Jube and read the summary.")))
                .Boundary("tellEscalatedFailed", "tellEscalated", 0, Catch("tellEscalatedFailed", "tellEscalated"))
                .Node("doneEscalated", "endEvent", 7, 1, End("doneEscalated", "Escalated"))
                .Node("doneNotTold", "endEvent", 7, 0, End("doneNotTold", "Escalated but not emailed"))
                .Flow("toAssess", "start", "assess")
                .Flow("toRoute", "assess", "route")
                .Flow("assessToReview", "assessFailed", "review")
                .Flow("toOk", "route", "doneOk", Condition(VariableIs("verdict", "OK")))
                .Flow("toCritical", "route", "tellCritical", Condition(VariableIs("verdict", "CRITICAL")))
                .Flow("toReview", "route", "review")
                .Flow("criticalToReview", "tellCritical", "review")
                .Flow("criticalFailedToReview", "tellCriticalFailed", "review")
                .Flow("toTimeoutEscalation", "reviewTimeout", "tellEscalated")
                .Flow("toReviewRoute", "review", "reviewRoute")
                .Flow("toEscalate", "reviewRoute", "tellEscalated", Condition(OutcomeIs("review", "escalate")))
                .Flow("toFalseAlarm", "reviewRoute", "doneFalseAlarm", Condition(OutcomeIs("review", "falsealarm")))
                .Flow("toAcknowledged", "reviewRoute", "doneAcknowledged")
                .Flow("escalatedEnd", "tellEscalated", "doneEscalated")
                .Flow("escalatedFailedEnd", "tellEscalatedFailed", "doneNotTold")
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
                .Node("senior", "userTask", 3, 0, Task("senior", "Senior review", "PT2H", false,
                    "This is a senior case. Review it now, decide what happens next and record the decision in a case note, then press Done."))
                .Node("standard", "userTask", 3, 1, Task("standard", "Review", "P1D", false,
                    "Review the case, decide what happens next and record the decision in a case note, then press Done."))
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
