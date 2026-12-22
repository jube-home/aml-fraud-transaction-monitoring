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

using Jube.Process.Abstractions;
using Jube.Process.Abstractions.Models;
using Jube.Service.Process.Library.Models;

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
        public const string AskJoobyQuestionDraftKey = "ask-jooby-question-draft";
        public const string FlaggedTransactionDraftKey = "flagged-transaction-check-draft";
        public const string PlatformHealthAgentTopic = "jube.agent.process-observer";

        public const string PlatformHealthPrompt =
            "Review the health of the process engine for this tenant now: whether the engine answers, the external task backlog and the oldest wait per topic, the event queue and its dead letters, and the step outcomes of the last day. Reply with one first line of exactly VERDICT: OK, VERDICT: DEGRADED or VERDICT: CRITICAL, then a short summary with the evidence.";

        public const string PlatformHealthStartFormGuid = "7d2f6b3e-4c19-4f0a-9a52-3b8e1d6c5a47";
        public const string PlatformHealthStartFormName = "Platform health review request";

        public const string PlatformHealthStartFormHtml =
            "<p>Who should be told if the review finds a problem?</p>\n<label for=\"to\">Email address or addresses to tell</label><br>\n<input type=\"text\" name=\"to\">";

        public const string ReviewerRole = "Administrator,Process Reviewer";

        private static string RejectWhen(string task)
        {
            return OutcomeIs(task, "reject");
        }

        private static string OutcomeIs(string task, string outcome)
        {
            return $"not empty {task}_outcome and {task}_outcome eq '{outcome}'";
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
                ApprovalReview(), ProcessDefinitionKind.Bpmn, ProcessTypeId: ProcessTypeRules.Approval),
            new(EscalateOnBreachKey, "Escalate on breach",
                "When a case checklist item misses its service level, a task for the Administrator or Process Reviewer role to review " +
                "the breach, due in four working hours. Start it from the case checklist SLA breached event.",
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
                "Asks the Process Observer agent for the health of the process engine as this tenant can see it. The agent's reply must begin with " +
                "VERDICT: OK, VERDICT: DEGRADED or VERDICT: CRITICAL, and anything else is treated as DEGRADED. " +
                "OK ends the process. Otherwise a task for the Administrator or Process Reviewer role to read the summary, due in " +
                "thirty minutes; CRITICAL also emails first. Silence for thirty minutes, or the escalate outcome, " +
                "emails and ends as Escalated. Start it from a case with Start a process, which asks for the email address " +
                "or addresses to tell and passes them to the process as the text variable to; the prompt to the agent is fixed in the diagram. Needs Ask Jooby enabled.",
                PlatformHealthReview(), ProcessDefinitionKind.Bpmn),
            new(ReviewRoutingKey, "Review routing",
                "A decision table that names the review queue for a case from its priority: 4 and above is senior, " +
                "everything else standard. Edit the table to match the tenant, then submit and approve it.",
                ReviewRouting(), ProcessDefinitionKind.Dmn, ProcessTypeId: null),
            .. ProcessScenarioLibrary.Definitions
        ];

        public static IReadOnlyList<ProcessLibraryDefinition> DemonstrationDrafts =>
        [
            new(AskJoobyQuestionDraftKey, "Ask Jooby a question draft",
                "A draft Ask Jooby process: one direct question to the language model about the health of the platform. " +
                "Submit it and have it approved before it can be started.",
                AskJoobyQuestionDraft(), ProcessDefinitionKind.Bpmn, ProcessTypeId: ProcessTypeRules.AskJooby),
            new(FlaggedTransactionDraftKey, "Flagged transaction check draft",
                "A draft Transaction process: a person checks a transaction that an activation rule matched. Submit it " +
                "and have it approved before a rule can start it.",
                FlaggedTransactionDraft(), ProcessDefinitionKind.Bpmn, ProcessTypeId: ProcessTypeRules.Transaction)
        ];

        private static string AskJoobyQuestionDraft()
        {
            return new LibraryDiagram(AskJoobyQuestionDraftKey, "Ask Jooby a question")
                .Purpose(ProcessScenarioElements.Purpose(
                    "Asks the language model one question and keeps the answer with the process.",
                    "A person starts it.",
                    "The answer saved with the process.",
                    "The person who started it."))
                .Node("start", "startEvent", 0, 0, ProcessScenarioElements.Start("start", "Asked"))
                .Node("ask", "serviceTask", 1, 0, ProcessScenarioElements.Tool("ask", "Ask the question", "LlmPrompt",
                    "Sends one request to the language model. The model has no tools and sees only what the request holds.",
                    ("prompt", "In two sentences, what should an operator check first when processes stop moving?")))
                .Boundary("askFailed", "ask", 0, ProcessScenarioElements.Catch("askFailed", "ask"))
                .Node("done", "endEvent", 2, 0, ProcessScenarioElements.End("done", "Answered"))
                .Node("doneNoAnswer", "endEvent", 2, 1,
                    ProcessScenarioElements.End("doneNoAnswer", "No answer could be written"))
                .Flow("toAsk", "start", "ask")
                .Flow("toDone", "ask", "done")
                .Flow("toNoAnswer", "askFailed", "doneNoAnswer")
                .Build();
        }

        private static string FlaggedTransactionDraft()
        {
            return new LibraryDiagram(FlaggedTransactionDraftKey, "Check a flagged transaction")
                .Purpose(ProcessScenarioElements.Purpose("A person looks at a transaction that a rule flagged.",
                    "An activation rule that matches starts it.",
                    "A completed check recorded with the process.",
                    "Analysts, within one day."))
                .Node("start", "startEvent", 0, 0, ProcessScenarioElements.Start("start", "Rule matched"))
                .Node("check", "userTask", 1, 0, ProcessScenarioElements.Person("check", "Check the transaction",
                    ProcessScenarioElements.Analysts, "P1D",
                    "Open the transaction the rule matched and decide whether anything more is needed, then press Done."))
                .Node("done", "endEvent", 2, 0, ProcessScenarioElements.End("done", "Checked"))
                .Flow("toCheck", "start", "check")
                .Flow("toDone", "check", "done")
                .Build();
        }

        private static string Task(
            string id, string name, string due, bool differentPerson, string instruction,
            string? outcomes = null, string? outcomesNeedingReason = null, bool workingHours = false)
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
                   $"<camunda:property name=\"{(workingHours ? ProcessTaskPolicies.DueBusinessProperty : ProcessTaskPolicies.DueProperty)}\" value=\"{due}\"/></camunda:properties>" +
                   "</bpmn:extensionElements></bpmn:userTask>";
        }

        private static string Note(string text)
        {
            return $"<bpmn:documentation>{System.Security.SecurityElement.Escape(text)}</bpmn:documentation>";
        }

        private static string Service(string id, string name, string topic, string note)
        {
            return
                $"<bpmn:serviceTask id=\"{id}\" name=\"{name}\" camunda:type=\"external\" camunda:topic=\"{topic}\">{Note(note)}</bpmn:serviceTask>";
        }

        private static string Gateway(string id, string name, string defaultFlow, string note)
        {
            return
                $"<bpmn:exclusiveGateway id=\"{id}\" name=\"{name}\" default=\"{defaultFlow}\">{Note(note)}</bpmn:exclusiveGateway>";
        }

        private static string Mapped(string id, string name, string topic, string note, params LibraryInput[] inputs)
        {
            var parameters = string.Concat(inputs.Select(i => i.ToXml()));

            return
                $"<bpmn:serviceTask id=\"{id}\" name=\"{name}\" camunda:type=\"external\" camunda:topic=\"{topic}\">" +
                Note(note) +
                $"<bpmn:extensionElements><camunda:inputOutput>{parameters}</camunda:inputOutput></bpmn:extensionElements>" +
                "</bpmn:serviceTask>";
        }

        private static string VariableIs(string variable, string value)
        {
            return $"not empty {variable} and {variable} eq '{value}'";
        }

        private static string Catch(string id, string host)
        {
            return
                $"<bpmn:boundaryEvent id=\"{id}\" attachedToRef=\"{host}\"><bpmn:errorEventDefinition/></bpmn:boundaryEvent>";
        }

        private static string Timer(string id, string host, string duration, string note)
        {
            return
                $"<bpmn:boundaryEvent id=\"{id}\" name=\"{duration}\" attachedToRef=\"{host}\">{Note(note)}<bpmn:timerEventDefinition>" +
                $"<bpmn:timeDuration>{duration}</bpmn:timeDuration></bpmn:timerEventDefinition></bpmn:boundaryEvent>";
        }

        private static string End(string id, string name)
        {
            return $"<bpmn:endEvent id=\"{id}\" name=\"{name}\"/>";
        }

        private static string Condition(string expression)
        {
            return
                $"<bpmn:conditionExpression xsi:type=\"bpmn:tFormalExpression\">{expression}</bpmn:conditionExpression>";
        }

        private static string DecisionReview()
        {
            return new LibraryDiagram("decision-review", "Review and decide")
                .Purpose(
                    "Purpose: One person other than the requester reviews a decision request and approves or rejects it.\n" +
                    "Starts when: A decision request is made on a case and a binding starts this process for it.\n" +
                    "Produces: The request is applied, rejected, expired after seven days without a review, or marked as could not settle.\n" +
                    "Owner: People holding the Administrator or Process Reviewer role review it.")
                .Node("start", "startEvent", 0, 1, "<bpmn:startEvent id=\"start\" name=\"Requested\"/>")
                .Node("review", "userTask", 1, 1, Task("review", "Review the request", "P2D", true,
                    "Read the request and its reason. Approve it if the action should go ahead, or reject it and say why."))
                .Boundary("timeout", "review", 0,
                    Timer("timeout", "review", "P7D",
                        "Waits seven days for the review. If nobody has reviewed the request by then it expires."))
                .Node("route", "exclusiveGateway", 2, 1,
                    Gateway("route", "Rejected?", "toApply",
                        "Decides whether the reviewer rejected the request. A rejection goes to Reject, anything else is applied."))
                .Node("apply", "serviceTask", 3, 0,
                    Service("apply", "Apply", "jube.decision.apply",
                        "Applies the requested decision to the case, once enough people other than the requester have approved it."))
                .Boundary("applyFailed", "apply", 0, Catch("applyFailed", "apply"))
                .Node("reject", "serviceTask", 3, 2,
                    Service("reject", "Reject", "jube.decision.reject",
                        "Rejects the request and tells the person who made it."))
                .Boundary("rejectFailed", "reject", 0, Catch("rejectFailed", "reject"))
                .Node("expire", "serviceTask", 1, 3,
                    Service("expire", "Expire", "jube.decision.expire",
                        "Expires the request because nobody reviewed it in time."))
                .Boundary("expireFailed", "expire", 0, Catch("expireFailed", "expire"))
                .Node("doneApplied", "endEvent", 4, 0, End("doneApplied", "Applied"))
                .Node("doneRejected", "endEvent", 4, 2, End("doneRejected", "Rejected"))
                .Node("doneExpired", "endEvent", 2, 3, End("doneExpired", "Expired"))
                .Node("doneFailed", "endEvent", 4, 4, End("doneFailed", "Could not settle"))
                .Flow("toReview", "start", "review")
                .Flow("toRoute", "review", "route")
                .Flow("toReject", "route", "reject", Condition(RejectWhen("review")), "Rejected")
                .Flow("toApply", "route", "apply", null, "Approved")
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
                .Purpose(
                    "Purpose: Two different people other than the requester review a decision request one after the other, and both must approve it.\n" +
                    "Starts when: A decision request is made on a case and a binding that asks for two approvers starts this process for it.\n" +
                    "Produces: The request is applied, rejected by either reviewer, expired after seven days without a review, or marked as could not settle.\n" +
                    "Owner: People holding the Administrator or Process Reviewer role review it.")
                .Node("start", "startEvent", 0, 1, "<bpmn:startEvent id=\"start\" name=\"Requested\"/>")
                .Node("first", "userTask", 1, 1, Task("first", "First review", "P2D", true,
                    "Read the request and its reason. Approve it if the action should go ahead, or reject it and say why. A second person reviews it after you."))
                .Boundary("firstTimeout", "first", 0,
                    Timer("firstTimeout", "first", "P7D",
                        "Waits seven days for the first review. If nobody has reviewed the request by then it expires."))
                .Node("firstRoute", "exclusiveGateway", 2, 1,
                    Gateway("firstRoute", "Rejected?", "toSecond",
                        "Decides whether the first reviewer rejected the request. A rejection goes to Reject, anything else goes to the second review."))
                .Node("second", "userTask", 3, 1, Task("second", "Second review", "P2D", true,
                    "Read the request and its reason. The first reviewer approved it. Approve it if the action should go ahead, or reject it and say why."))
                .Boundary("secondTimeout", "second", 0,
                    Timer("secondTimeout", "second", "P7D",
                        "Waits seven days for the second review. If nobody has reviewed the request by then it expires."))
                .Node("secondRoute", "exclusiveGateway", 4, 1,
                    Gateway("secondRoute", "Rejected?", "toApply",
                        "Decides whether the second reviewer rejected the request. A rejection goes to Reject, anything else is applied."))
                .Node("apply", "serviceTask", 5, 0,
                    Service("apply", "Apply", "jube.decision.apply",
                        "Applies the requested decision to the case, once both reviewers have approved it."))
                .Boundary("applyFailed", "apply", 0, Catch("applyFailed", "apply"))
                .Node("reject", "serviceTask", 5, 2,
                    Service("reject", "Reject", "jube.decision.reject",
                        "Rejects the request and tells the person who made it."))
                .Boundary("rejectFailed", "reject", 0, Catch("rejectFailed", "reject"))
                .Node("expire", "serviceTask", 2, 3,
                    Service("expire", "Expire", "jube.decision.expire",
                        "Expires the request because nobody reviewed it in time."))
                .Boundary("expireFailed", "expire", 0, Catch("expireFailed", "expire"))
                .Node("doneApplied", "endEvent", 6, 0, End("doneApplied", "Applied"))
                .Node("doneRejected", "endEvent", 6, 2, End("doneRejected", "Rejected"))
                .Node("doneExpired", "endEvent", 3, 3, End("doneExpired", "Expired"))
                .Node("doneFailed", "endEvent", 6, 4, End("doneFailed", "Could not settle"))
                .Flow("toFirst", "start", "first")
                .Flow("toFirstRoute", "first", "firstRoute")
                .Flow("firstToReject", "firstRoute", "reject", Condition(RejectWhen("first")),
                    "Rejected by the first reviewer")
                .Flow("toSecond", "firstRoute", "second", null, "Approved by the first reviewer")
                .Flow("toSecondRoute", "second", "secondRoute")
                .Flow("secondToReject", "secondRoute", "reject", Condition(RejectWhen("second")),
                    "Rejected by the second reviewer")
                .Flow("toApply", "secondRoute", "apply", null, "Approved by both reviewers")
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
                .Purpose(
                    "Purpose: One person other than the maker reviews a change to a model and approves or rejects it.\n" +
                    "Starts when: A change to a model is sent for approval and a binding on the model starts this process for it.\n" +
                    "Produces: The change is approved, rejected, or left for ordinary approval after seven days without a review.\n" +
                    "Owner: People holding the Administrator or Process Reviewer role review it.")
                .Node("start", "startEvent", 0, 1, "<bpmn:startEvent id=\"start\" name=\"Sent for approval\"/>")
                .Node("review", "userTask", 1, 1, Task("review", "Review the change", "P2D", true,
                    "Check the change and its version. Approve it if it should go live, or reject it and say why."))
                .Boundary("timeout", "review", 0,
                    Timer("timeout", "review", "P7D",
                        "Waits seven days for the review. If nobody has reviewed the change by then it is left for ordinary approval."))
                .Node("route", "exclusiveGateway", 2, 1,
                    Gateway("route", "Rejected?", "toApprove",
                        "Decides whether the reviewer rejected the change. A rejection goes to Reject, anything else is approved."))
                .Node("approve", "serviceTask", 3, 0,
                    Service("approve", "Approve", "jube.approval.approve",
                        "Records the approval as each reviewer, through the ordinary approval service, so a stale version or a maker is refused."))
                .Boundary("approveFailed", "approve", 0, Catch("approveFailed", "approve"))
                .Node("reject", "serviceTask", 3, 2,
                    Service("reject", "Reject", "jube.approval.reject",
                        "Rejects the change through the ordinary approval service."))
                .Boundary("rejectFailed", "reject", 0, Catch("rejectFailed", "reject"))
                .Node("doneApproved", "endEvent", 4, 0, End("doneApproved", "Approved"))
                .Node("doneRejected", "endEvent", 4, 2, End("doneRejected", "Rejected"))
                .Node("doneWaiting", "endEvent", 1, 3, End("doneWaiting", "Left for ordinary approval"))
                .Node("doneFailed", "endEvent", 4, 4, End("doneFailed", "Could not settle"))
                .Flow("toReview", "start", "review")
                .Flow("toRoute", "review", "route")
                .Flow("toReject", "route", "reject", Condition(RejectWhen("review")), "Rejected")
                .Flow("toApprove", "route", "approve", null, "Approved")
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
                .Purpose(
                    "Purpose: Makes sure someone looks at a case checklist item that has missed its service level.\n" +
                    "Starts when: A case checklist item breaches its service level and a hook starts this process.\n" +
                    "Produces: A recorded review that either resolved the breach or escalated it to a supervisor.\n" +
                    "Owner: People holding the Administrator or Process Reviewer role review it within four working hours.")
                .Node("start", "startEvent", 0, 0, "<bpmn:startEvent id=\"start\" name=\"Service level missed\"/>")
                .Node("review", "userTask", 1, 0, Task("review", "Review the breach", "PT4H", false,
                    "A case checklist item has missed its service level. Find out why, then choose Breach resolved if it is dealt with, or Escalate and say why a supervisor must take over.",
                    "resolved:Breach resolved|escalate:Escalate to a supervisor", "escalate", true))
                .Node("route", "exclusiveGateway", 2, 0,
                    Gateway("route", "Escalate?", "toDone",
                        "Decides whether the reviewer chose to escalate. Escalate goes to a supervisor, anything else ends as reviewed."))
                .Node("done", "endEvent", 3, 0, End("done", "Reviewed"))
                .Node("escalated", "endEvent", 3, 1, End("escalated", "Escalated"))
                .Flow("toReview", "start", "review")
                .Flow("toRoute", "review", "route")
                .Flow("toDone", "route", "done", null, "Resolved")
                .Flow("toEscalated", "route", "escalated", Condition(OutcomeIs("review", "escalate")), "Escalate")
                .Build();
        }

        private static string RequestInformation()
        {
            return new LibraryDiagram("request-information", "Request information")
                .Purpose(
                    "Purpose: Asks for information about a case and makes sure the reply is read, or chased if it never comes.\n" +
                    "Starts when: A person starts it by hand on a case. A hook that correlates the message information-received delivers the reply.\n" +
                    "Produces: A reviewed reply, or a chase task after three days of silence.\n" +
                    "Owner: The person who started it asks, and anyone holding the Administrator or Process Reviewer role reviews.")
                .Extra("<bpmn:message id=\"informationReceived\" name=\"information-received\"/>")
                .Node("start", "startEvent", 0, 0, "<bpmn:startEvent id=\"start\" name=\"Information needed\"/>")
                .Node("ask", "userTask", 1, 0, Task("ask", "Ask for the information", "P1D", false,
                    "Contact the person who holds the information, record what you asked for and when in a case note, then press Done."))
                .Node("wait", "eventBasedGateway", 2, 0,
                    "<bpmn:eventBasedGateway id=\"wait\" name=\"Reply?\">" +
                    Note(
                        "Waits for whichever happens first: the reply message arrives, or three days pass in silence.") +
                    "</bpmn:eventBasedGateway>")
                .Node("replied", "intermediateCatchEvent", 3, 0,
                    "<bpmn:intermediateCatchEvent id=\"replied\" name=\"Reply received\"><bpmn:messageEventDefinition messageRef=\"informationReceived\"/></bpmn:intermediateCatchEvent>")
                .Node("silence", "intermediateCatchEvent", 3, 1,
                    "<bpmn:intermediateCatchEvent id=\"silence\" name=\"3 days\">" +
                    Note("Waits three days for the reply. If none has arrived by then the information is chased.") +
                    "<bpmn:timerEventDefinition><bpmn:timeDuration>P3D</bpmn:timeDuration></bpmn:timerEventDefinition></bpmn:intermediateCatchEvent>")
                .Node("review", "userTask", 4, 0, Task("review", "Review the reply", "P2D", false,
                    "Read the reply that arrived as a case note and decide whether it answers the question, then choose one outcome.",
                    "satisfied:The reply answers the question|unsatisfied:It does not"))
                .Node("reviewRoute", "exclusiveGateway", 5, 0,
                    Gateway("reviewRoute", "Answered?", "repliedEnd",
                        "Decides whether the reply answers the question. If it does not, the information is chased."))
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
                .Flow("repliedEnd", "reviewRoute", "doneReplied", null, "Answered")
                .Flow("toChaseAgain", "reviewRoute", "chase", Condition(OutcomeIs("review", "unsatisfied")),
                    "Not answered")
                .Flow("chasedEnd", "chase", "doneChased")
                .Build();
        }

        private static string PlatformHealthReview()
        {
            return new LibraryDiagram(PlatformHealthReviewKey, "Platform health review")
                .Purpose(
                    "Purpose: Asks an Ask Jooby agent for the health of the platform and makes sure a person sees any problem.\n" +
                    "Starts when: A person starts it from a case with Start a process, naming who to tell if there is a problem.\n" +
                    "Produces: No action needed, an acknowledged or false alarm review, or an escalation emailed to engineering.\n" +
                    "Owner: People holding the Administrator or Process Reviewer role review any problem within thirty minutes.")
                .ProcessProperty(ProcessStartForm.FormProperty, PlatformHealthStartFormGuid)
                .ProcessProperty(ProcessStartForm.VariablesProperty, "to=to")
                .Node("start", "startEvent", 0, 1, "<bpmn:startEvent id=\"start\" name=\"Health check requested\"/>")
                .Node("assess", "serviceTask", 1, 1, Mapped("assess", "Assess the platform", PlatformHealthAgentTopic,
                    "Asks the Process Observer agent to review the engine, its task backlog, event queue and step outcomes, and to begin its reply with a verdict of OK, DEGRADED or CRITICAL.",
                    ("prompt", PlatformHealthPrompt)))
                .Boundary("assessFailed", "assess", 0, Catch("assessFailed", "assess"))
                .Node("route", "exclusiveGateway", 2, 1,
                    Gateway("route", "Verdict?", "toReview",
                        "Decides from the agent's verdict. OK ends the process, CRITICAL emails engineering first, and anything else goes to a person to review."))
                .Node("doneOk", "endEvent", 3, 0, End("doneOk", "No action needed"))
                .Node("tellCritical", "serviceTask", 3, 1, Mapped("tellCritical", "Tell engineering it is critical",
                    NotifyStepExecutor.EmailTopic,
                    "Emails the people named when the process was started to say the platform review found a critical problem.",
                    ("subject", "Jube platform health review: CRITICAL"),
                    ("body",
                        "The platform health review found a critical problem. Open My process tasks in Jube and read the summary.")))
                .Boundary("tellCriticalFailed", "tellCritical", 0, Catch("tellCriticalFailed", "tellCritical"))
                .Node("review", "userTask", 4, 2, Task("review", "Review the platform summary", "PT30M", false,
                    "Read the evidence. Fix what you can, then say what you did.",
                    "acknowledged:Acknowledged|escalate:Escalate to engineering|falsealarm:False alarm",
                    "escalate,falsealarm"))
                .Boundary("reviewTimeout", "review", 0,
                    Timer("reviewTimeout", "review", "PT30M",
                        "Waits thirty minutes for a person to review the summary. If nobody has, it is escalated."))
                .Node("reviewRoute", "exclusiveGateway", 5, 2,
                    Gateway("reviewRoute", "Escalate?", "toAcknowledged",
                        "Decides from the reviewer's outcome. Escalate emails engineering, false alarm ends as a false alarm, and anything else ends as acknowledged."))
                .Node("doneAcknowledged", "endEvent", 6, 2, End("doneAcknowledged", "Acknowledged"))
                .Node("doneFalseAlarm", "endEvent", 6, 3, End("doneFalseAlarm", "False alarm"))
                .Node("tellEscalated", "serviceTask", 6, 1, Mapped("tellEscalated", "Tell engineering it is escalated",
                    NotifyStepExecutor.EmailTopic,
                    "Emails the people named when the process was started to say the review was escalated or went unanswered.",
                    ("subject", "Jube platform health review escalated"),
                    ("body",
                        "A platform health review was escalated or went unanswered for thirty minutes. Open My process tasks in Jube and read the summary.")))
                .Boundary("tellEscalatedFailed", "tellEscalated", 0, Catch("tellEscalatedFailed", "tellEscalated"))
                .Node("doneEscalated", "endEvent", 7, 1, End("doneEscalated", "Escalated"))
                .Node("doneNotTold", "endEvent", 7, 0, End("doneNotTold", "Escalated but not emailed"))
                .Flow("toAssess", "start", "assess")
                .Flow("toRoute", "assess", "route")
                .Flow("assessToReview", "assessFailed", "review")
                .Flow("toOk", "route", "doneOk", Condition(VariableIs("assess_verdict", "OK")), "OK")
                .Flow("toCritical", "route", "tellCritical", Condition(VariableIs("assess_verdict", "CRITICAL")),
                    "Critical")
                .Flow("toReview", "route", "review", null, "Degraded or unclear")
                .Flow("criticalToReview", "tellCritical", "review")
                .Flow("criticalFailedToReview", "tellCriticalFailed", "review")
                .Flow("toTimeoutEscalation", "reviewTimeout", "tellEscalated")
                .Flow("toReviewRoute", "review", "reviewRoute")
                .Flow("toEscalate", "reviewRoute", "tellEscalated", Condition(OutcomeIs("review", "escalate")),
                    "Escalate")
                .Flow("toFalseAlarm", "reviewRoute", "doneFalseAlarm", Condition(OutcomeIs("review", "falsealarm")),
                    "False alarm")
                .Flow("toAcknowledged", "reviewRoute", "doneAcknowledged", null, "Acknowledged")
                .Flow("escalatedEnd", "tellEscalated", "doneEscalated")
                .Flow("escalatedFailedEnd", "tellEscalatedFailed", "doneNotTold")
                .Build();
        }

        private static string TriageNewCase()
        {
            return new LibraryDiagram("triage-new-case", "Triage a new case")
                .Purpose("Purpose: Makes sure every new case gets a review task, sooner for senior cases.\n" +
                         "Starts when: A case is created and a hook starts this process.\n" +
                         "Produces: A recorded review of the case by the right queue.\n" +
                         "Owner: People holding the Administrator or Process Reviewer role review it.")
                .Node("start", "startEvent", 0, 0, "<bpmn:startEvent id=\"start\" name=\"Case created\"/>")
                .Node("route", "businessRuleTask", 1, 0,
                    "<bpmn:businessRuleTask id=\"route\" name=\"Find the queue\" camunda:decisionRef=\"review_routing\" " +
                    "camunda:decisionRefBinding=\"latest\" camunda:mapDecisionResult=\"singleEntry\" camunda:resultVariable=\"queue\"/>")
                .Node("split", "exclusiveGateway", 2, 0,
                    Gateway("split", "Senior?", "toStandard",
                        "Decides from the review queue the routing table named. Senior goes to a senior review, anything else to a standard review."))
                .Node("senior", "userTask", 3, 0, Task("senior", "Senior review", "PT2H", false,
                    "This is a senior case. Review it now, decide what happens next and record the decision in a case note, then press Done."))
                .Node("standard", "userTask", 3, 1, Task("standard", "Review", "P1D", false,
                    "Review the case, decide what happens next and record the decision in a case note, then press Done."))
                .Node("doneSenior", "endEvent", 4, 0, End("doneSenior", "Reviewed"))
                .Node("doneStandard", "endEvent", 4, 1, End("doneStandard", "Reviewed"))
                .Flow("toRoute", "start", "route")
                .Flow("toSplit", "route", "split")
                .Flow("toSenior", "split", "senior", Condition("not empty queue and queue eq 'senior'"), "Senior")
                .Flow("toStandard", "split", "standard", null, "Standard")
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