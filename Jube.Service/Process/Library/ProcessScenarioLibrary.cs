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
using static Jube.Service.Process.Library.ProcessScenarioElements;

namespace Jube.Service.Process.Library
{
    public static class ProcessScenarioLibrary
    {
        public const string SanctionsHitKey = "sanctions-hit-adjudication";
        public const string SourceOfFundsKey = "source-of-funds-request";
        public const string EnhancedDueDiligenceKey = "enhanced-due-diligence";
        public const string AdverseMediaKey = "adverse-media-and-pep-review";
        public const string PeriodicKycKey = "periodic-kyc-refresh";
        public const string SuspiciousActivityReportKey = "suspicious-activity-report-filing";
        public const string CardFraudKey = "card-fraud-customer-confirmation";
        public const string ChargebackKey = "chargeback-handling";
        public const string DormantAccountKey = "dormant-account-reactivation";
        public const string ModelChangeControlKey = "model-change-control";
        public const string RuleTuningKey = "rule-tuning-approval";
        public const string CaseQaSamplingKey = "case-qa-sampling";
        public const string AlertBacklogKey = "alert-backlog-escalation";
        public const string PaymentHoldKey = "payment-hold-decision";
        public const string IntakeFormKey = "intake-form-routing";
        public const string EvidenceSnapshotKey = "case-evidence-snapshot";
        public const string LanguageModelSummaryKey = "case-summary-by-language-model";

        public const string IntakeFormGuid = "3c8a5f17-92b4-4d6e-8e21-6a0d4b7c9e53";
        public const string IntakeFormName = "Alert intake form";

        public const string IntakeFormHtml =
            "<p>Record what you learned at intake.</p>\n<label for=\"contacted\">Was the customer reached?</label><br>\n<select name=\"contacted\"><option value=\"yes\">Yes</option><option value=\"no\">No</option></select><br>\n<label for=\"urgency\">How urgent is it?</label><br>\n<select name=\"urgency\"><option value=\"routine\">Routine</option><option value=\"urgent\">Urgent</option></select><br>\n<label for=\"summary\">Summary of the intake</label><br>\n<textarea name=\"summary\" rows=\"4\"></textarea>";

        private const string Runner = ProcessLibraryInstaller.Installer;

        private static ProcessLibraryDefinition Entry(string key, string name, string description, string xml,
            int processTypeId = ProcessTypeRules.Case)
        {
            return new ProcessLibraryDefinition(key, name, description, xml, ProcessDefinitionKind.Bpmn, Runner,
                processTypeId);
        }

        public static readonly IReadOnlyList<ProcessLibraryDefinition> Definitions =
        [
            Entry(SanctionsHitKey, "Adjudicate a sanctions hit",
                "A person decides whether a possible sanctions match is real. A confirmed match is checked by a second person, and a request for more information is recorded. Start it by hand on a case that carries a screening hit.",
                SanctionsHit()),
            Entry(SourceOfFundsKey, "Request the source of funds",
                "Asks the customer to evidence where funds came from, waits for the reply or chases after five days, then a person assesses whether the source is explained. A case note wakes it through the Information received hook.",
                SourceOfFunds()),
            Entry(EnhancedDueDiligenceKey, "Enhanced due diligence",
                "Collects extra evidence about a high risk customer, assesses the risk and decides to keep, restrict or exit the relationship, with senior sign-off before an exit.",
                EnhancedDueDiligence()),
            Entry(AdverseMediaKey, "Review adverse media and PEP findings",
                "A person reviews screening findings for adverse media or political exposure, assesses how serious they are and obtains senior approval where they are serious.",
                AdverseMedia()),
            Entry(PeriodicKycKey, "Refresh customer details periodically",
                "Asks for refreshed documents when a review date is reached, waits or chases after fourteen days, then a person updates the profile and, if the risk changed, a supervisor chooses a rating that is proposed to the entity risk register.",
                PeriodicKyc()),
            Entry(SuspiciousActivityReportKey, "File a suspicious activity report",
                "A person drafts a report, a second person approves it for filing, sends it back or decides not to file, and the filing is recorded within a day.",
                SuspiciousActivityReport()),
            Entry(CardFraudKey, "Confirm card fraud with the customer",
                "A person contacts the cardholder about a flagged card transaction. A denial blocks the card, no answer is retried after two hours and a confirmation clears the case.",
                CardFraud()),
            Entry(ChargebackKey, "Handle a chargeback",
                "A person decides whether to accept or dispute a chargeback, assembles evidence, waits for the merchant's response and decides on the outcome.",
                Chargeback()),
            Entry(DormantAccountKey, "Reactivate a dormant account",
                "A person verifies the customer's identity after activity on a dormant account and a supervisor approves or declines reactivation.",
                DormantAccount()),
            Entry(ModelChangeControlKey, "Control a model change",
                "A technical review and then a risk sign-off by two different people before a change to a model is approved through the ordinary approval service. Attach it to a model in place of Approve a change.",
                ModelChangeControl(), ProcessTypeRules.Approval),
            Entry(RuleTuningKey, "Approve a rule tuning",
                "Records the backtest evidence for a proposed change to a rule threshold, then a supervisor approves, rejects or approves a trial, and the change is made under the ordinary approval rules.",
                RuleTuning()),
            Entry(CaseQaSamplingKey, "Sample a case for quality",
                "A supervisor scores a sampled case against the standard and, where it falls short, the case is corrected or the coaching given is recorded.",
                CaseQaSampling()),
            Entry(AlertBacklogKey, "Escalate an alert nobody has picked up",
                "An alert must be picked up within two minutes in this training copy. After thirty minutes a supervisor reassigns it or escalates it.",
                AlertBacklog()),
            Entry(PaymentHoldKey, "Decide on a held payment",
                "Lists the held payments of the case, then two different people review the request to release or refuse the payment and both must approve before it is applied. Bind it to payment hold release and refusal with two reviewers needed.",
                PaymentHold()),
            Entry(IntakeFormKey, "Intake form then route",
                "A person completes an intake form on the case. The answers become process variables and decide whether the case goes to an urgent review within an hour or a routine review within a day.",
                IntakeForm()),
            Entry(EvidenceSnapshotKey, "Take an evidence snapshot",
                "Reads the case summary and looks for similar cases without any person involved, so a case carries a record of what Jube knew when it ran. It ends by itself within seconds.",
                EvidenceSnapshot()),
            Entry(LanguageModelSummaryKey, "Summarise a case with the language model",
                "Asks the language model for a short summary and an urgency for a new case and gives a supervisor the urgent ones. Attach it to the Case created case event; where the model cannot be asked it ends saying so.",
                LanguageModelSummary())
        ];

        private static string LanguageModelSummary()
        {
            return new LibraryDiagram(LanguageModelSummaryKey, "Summarise a case with the language model")
                .Purpose(Purpose(
                    "Writes a short summary of a new case with one direct request to the language model and routes on the urgency it reports.",
                    "The Case created case event starts it, which supplies the case key value, status and priority.",
                    "A summary saved with the process, a supervisor task for an urgent case, or an end saying no summary could be written.",
                    "Supervisors read an urgent summary within two working hours."))
                .Node("start", "startEvent", 0, 1, Start("start", "Case created"))
                .ToolStep("gather", "Read the case summary", 1, 1, "CaseSummaryGet",
                    "Reads the summary of the case, so the facts on record when the request was made are kept with the process.",
                    "ask",
                    LibraryInput.Bound("caseId"))
                .ToolStep("ask", "Ask for a summary", 2, 1, "LlmPrompt",
                    "Sends one request to the language model with the case key value, status and priority placed in it, and reads back a summary and an urgency. The model has no tools and sees only what the request holds.",
                    "doneNoSummary",
                    ("prompt",
                        "Summarise case [@caseKeyValue@] for a supervisor. Its status is [@status@] and its priority is [@priority@]. Reply with a JSON object with two names: summary, up to three sentences, and urgency, one of low, medium or high."),
                    ("responseFormat", "json"), ("responseFields", "summary,urgency"),
                    LibraryInput.Bound("caseKeyValue"), LibraryInput.Bound("status"), LibraryInput.Bound("priority"))
                .Node("route", "exclusiveGateway", 3, 1, Gateway("route", "Urgent?", "toRecorded",
                    "Decides from the urgency in the answer. High goes to a supervisor, and anything else keeps the summary and ends."))
                .Node("review", "userTask", 4, 0, Person("review", "Read the urgent summary", Supervisors, "PT2H",
                    "The language model judged this case urgent. Open the process instance, read the summary under its variables, check it against the case itself before acting on it, then press Done.",
                    workingHours: true))
                .Node("doneReviewed", "endEvent", 5, 0, End("doneReviewed", "Urgent summary read"))
                .Node("doneRecorded", "endEvent", 4, 1, End("doneRecorded", "Summary recorded"))
                .Node("doneNoSummary", "endEvent", 4, 2, End("doneNoSummary", "No summary could be written"))
                .Flow("toGather", "start", "gather")
                .Flow("toAsk", "gather", "ask")
                .Flow("toRoute", "ask", "route")
                .Flow("toReview", "route", "review", VariableIs("ask_result_urgency", "high"), "High")
                .Flow("toRecorded", "route", "doneRecorded", null, "Not high")
                .Flow("toReviewed", "review", "doneReviewed")
                .Build();
        }

        private static string SanctionsHit()
        {
            return new LibraryDiagram(SanctionsHitKey, "Adjudicate a sanctions hit")
                .Purpose(Purpose(
                    "Decides whether a possible sanctions match is real, with a second person confirming any match.",
                    "A person starts it by hand on a case that carries a screening hit.",
                    "A cleared hit, a confirmed match handed to compliance, or a request for more information.",
                    "Analysts adjudicate within four working hours and a supervisor confirms any match."))
                .Node("start", "startEvent", 0, 1, Start("start", "Hit raised"))
                .ToolStep("gather", "Read the case summary", 1, 1, "CaseSummaryGet",
                    "Reads the summary of the case so the adjudicator starts with the facts in front of them.",
                    "adjudicate",
                    LibraryInput.Bound("caseId"))
                .Node("adjudicate", "userTask", 2, 1, Person("adjudicate", "Adjudicate the hit", Analysts, "PT4H",
                    "Compare the name, date of birth and country on the hit with the customer on the case. Choose Not the sanctioned party if they differ, Confirmed match if they agree, or Need more information, and say why.",
                    outcomes: "clear:Not the sanctioned party|match:Confirmed match|more:Need more information",
                    outcomesNeedingReason: "clear,match,more", workingHours: true))
                .Node("route", "exclusiveGateway", 3, 1, Gateway("route", "Decision?", "toCleared",
                    "Decides from the adjudicator's choice. A confirmed match goes to a second person, a request for more information ends the process, and anything else is cleared."))
                .Node("confirm", "userTask", 4, 0, Person("confirm", "Confirm the match", Supervisors, "PT2H",
                    "A colleague has confirmed a sanctions match. Check their reasoning and the evidence on the case, then choose Match confirmed or Not a match, and say why. You must be a different person from the adjudicator.",
                    differentPerson: true, outcomes: "confirmed:Match confirmed|overturned:Not a match",
                    outcomesNeedingReason: "confirmed,overturned"))
                .Node("confirmRoute", "exclusiveGateway", 5, 0, Gateway("confirmRoute", "Confirmed?", "toConfirmed",
                    "Decides whether the second person agreed. Overturned ends as cleared, anything else is a confirmed match."))
                .Node("doneConfirmed", "endEvent", 6, 0, End("doneConfirmed", "Match confirmed, hand to compliance"))
                .Node("doneOverturned", "endEvent", 6, 1, End("doneOverturned", "Cleared after a second look"))
                .Node("doneCleared", "endEvent", 4, 1, End("doneCleared", "Cleared as not the sanctioned party"))
                .Node("doneMore", "endEvent", 4, 2, End("doneMore", "More information needed"))
                .Flow("toGather", "start", "gather")
                .Flow("toAdjudicate", "gather", "adjudicate")
                .Flow("toRoute", "adjudicate", "route")
                .Flow("toConfirm", "route", "confirm", OutcomeIs("adjudicate", "match"), "Confirmed match")
                .Flow("toMore", "route", "doneMore", OutcomeIs("adjudicate", "more"), "Need more information")
                .Flow("toCleared", "route", "doneCleared", null, "Not the sanctioned party")
                .Flow("toConfirmRoute", "confirm", "confirmRoute")
                .Flow("toOverturned", "confirmRoute", "doneOverturned", OutcomeIs("confirm", "overturned"),
                    "Not a match")
                .Flow("toConfirmed", "confirmRoute", "doneConfirmed", null, "Match confirmed")
                .Build();
        }

        private static string SourceOfFunds()
        {
            return new LibraryDiagram(SourceOfFundsKey, "Request the source of funds")
                .Purpose(Purpose(
                    "Asks the customer to evidence where funds came from and makes sure the reply is assessed or chased.",
                    "A person starts it by hand on a case. A case note wakes it through the Information received hook.",
                    "An accepted source of funds, a referral to the reporting officer, or a chase task after five days of silence.",
                    "Analysts ask and chase, and a supervisor assesses the evidence."))
                .Extra(InformationReceivedMessage)
                .Node("start", "startEvent", 0, 0, Start("start", "Source of funds needed"))
                .Node("ask", "userTask", 1, 0, Person("ask", "Send the request", Analysts, "P1D",
                    "Write to the customer asking for evidence of where the funds came from, such as payslips, a sale contract or statements. Record what you asked for and when in a case note, then press Done."))
                .Node("wait", "eventBasedGateway", 2, 0,
                    WaitGateway("wait", "Reply?",
                        "Waits for whichever happens first: a case note records the reply, or five days pass in silence."))
                .Node("replied", "intermediateCatchEvent", 3, 0, MessageCatch("replied", "Evidence received"))
                .Node("silence", "intermediateCatchEvent", 3, 2,
                    TimerCatch("silence", "5 days", "P5D",
                        "Waits five days for the evidence. If none has arrived by then the customer is chased."))
                .ToolStep("similar", "Look for similar cases", 4, 0, "CaseSimilarityGet",
                    "Finds cases that look like this one so the assessor can see how earlier ones were settled.",
                    "assess",
                    LibraryInput.Bound("caseId"))
                .Node("assess", "userTask", 5, 0, Person("assess", "Assess the evidence", Supervisors, "PT8H",
                    "Read the evidence recorded on the case and the similar cases. Choose Source explained if it accounts for the funds, or Not explained and say what is missing.",
                    outcomes: "explained:Source explained|unexplained:Not explained",
                    outcomesNeedingReason: "unexplained", workingHours: true))
                .Node("assessRoute", "exclusiveGateway", 6, 0, Gateway("assessRoute", "Explained?", "toAccepted",
                    "Decides whether the evidence explained the funds. If it did not, the case is referred to the reporting officer."))
                .Node("chase", "userTask", 4, 2, Person("chase", "Chase the customer", Analysts, "P1D",
                    "The customer has not replied in five days. Contact them again, record it in a case note, then press Done."))
                .Node("doneAccepted", "endEvent", 7, 0, End("doneAccepted", "Source of funds accepted"))
                .Node("doneReferred", "endEvent", 7, 1,
                    End("doneReferred", "Not explained, referred to the reporting officer"))
                .Node("doneChased", "endEvent", 5, 2, End("doneChased", "Chased"))
                .Flow("toAsk", "start", "ask")
                .Flow("toWait", "ask", "wait")
                .Flow("toReplied", "wait", "replied")
                .Flow("toSilence", "wait", "silence")
                .Flow("toSimilar", "replied", "similar")
                .Flow("toAssess", "similar", "assess")
                .Flow("toAssessRoute", "assess", "assessRoute")
                .Flow("toAccepted", "assessRoute", "doneAccepted", null, "Source explained")
                .Flow("toReferred", "assessRoute", "doneReferred", OutcomeIs("assess", "unexplained"), "Not explained")
                .Flow("toChase", "silence", "chase")
                .Flow("toChased", "chase", "doneChased")
                .Build();
        }

        private static string EnhancedDueDiligence()
        {
            return new LibraryDiagram(EnhancedDueDiligenceKey, "Enhanced due diligence")
                .Purpose(Purpose(
                    "Collects extra evidence about a high risk customer and decides whether to keep, restrict or exit the relationship.",
                    "A person starts it by hand on a case about a high risk customer.",
                    "A kept relationship, a restricted one, or an exit agreed by senior management.",
                    "Analysts collect and assess, and a supervisor signs off any exit."))
                .Node("start", "startEvent", 0, 1, Start("start", "Enhanced due diligence triggered"))
                .ToolStep("gather", "Read the case summary", 1, 1, "CaseSummaryGet",
                    "Reads the summary of the case so the review starts from what Jube already knows.", "collect",
                    LibraryInput.Bound("caseId"))
                .Node("collect", "userTask", 2, 1, Person("collect", "Collect the extra evidence", Analysts, "PT24H",
                    "Gather source of wealth, beneficial ownership and the purpose of the relationship, and attach each document to the case with a note, then press Done.",
                    workingHours: true))
                .Node("assess", "userTask", 3, 1, Person("assess", "Assess the customer risk", Supervisors, "PT8H",
                    "Read the evidence. Choose Keep the relationship if the risk is acceptable, Keep with restrictions if it needs controls, or Exit the relationship, and say why for the last two.",
                    outcomes: "keep:Keep the relationship|restrict:Keep with restrictions|exit:Exit the relationship",
                    outcomesNeedingReason: "restrict,exit", workingHours: true))
                .Node("route", "exclusiveGateway", 4, 1, Gateway("route", "Outcome?", "toKept",
                    "Decides from the assessment. An exit needs senior sign-off, restrictions end as restricted, and anything else keeps the relationship."))
                .Node("signoff", "userTask", 5, 0, Person("signoff", "Senior sign-off of the exit", Supervisors, "PT4H",
                    "The assessor wants to exit the relationship. Agree only if the evidence supports it, and say why. You must be a different person from the assessor.",
                    differentPerson: true, outcomes: "agreed:Agree to exit|declined:Do not exit",
                    outcomesNeedingReason: "agreed,declined", workingHours: true))
                .Node("signoffRoute", "exclusiveGateway", 6, 0, Gateway("signoffRoute", "Agreed?", "toExit",
                    "Decides whether senior management agreed to the exit. If not, the relationship is kept with restrictions."))
                .Node("doneKept", "endEvent", 5, 1, End("doneKept", "Relationship kept"))
                .Node("doneRestricted", "endEvent", 5, 2, End("doneRestricted", "Kept with restrictions"))
                .Node("doneExit", "endEvent", 7, 0, End("doneExit", "Exit agreed"))
                .Node("doneDeclined", "endEvent", 7, 1, End("doneDeclined", "Exit declined, kept with restrictions"))
                .Flow("toGather", "start", "gather")
                .Flow("toCollect", "gather", "collect")
                .Flow("toAssess", "collect", "assess")
                .Flow("toRoute", "assess", "route")
                .Flow("toSignoff", "route", "signoff", OutcomeIs("assess", "exit"), "Exit the relationship")
                .Flow("toRestricted", "route", "doneRestricted", OutcomeIs("assess", "restrict"),
                    "Keep with restrictions")
                .Flow("toKept", "route", "doneKept", null, "Keep the relationship")
                .Flow("toSignoffRoute", "signoff", "signoffRoute")
                .Flow("toDeclined", "signoffRoute", "doneDeclined", OutcomeIs("signoff", "declined"), "Do not exit")
                .Flow("toExit", "signoffRoute", "doneExit", null, "Agree to exit")
                .Build();
        }

        private static string AdverseMedia()
        {
            return new LibraryDiagram(AdverseMediaKey, "Review adverse media and PEP findings")
                .Purpose(Purpose(
                    "Makes sure a person reviews screening findings for adverse media or political exposure and that serious ones get senior approval.",
                    "A person starts it by hand on a case that carries screening findings.",
                    "Nothing adverse, a noted minor finding, or a senior decision to keep or decline the relationship.",
                    "Analysts review and a supervisor approves any serious finding or political exposure."))
                .Node("start", "startEvent", 0, 1, Start("start", "Findings to review"))
                .ToolStep("similar", "Look for similar cases", 1, 1, "CaseSimilarityGet",
                    "Finds cases that look like this one so the reviewer can see how earlier findings were treated.",
                    "screen",
                    LibraryInput.Bound("caseId"))
                .Node("screen", "userTask", 2, 1, Person("screen", "Review the media and PEP findings", Analysts,
                    "PT8H",
                    "Read each finding and its source. Choose Nothing adverse if none applies, Adverse media found for negative coverage, or Politically exposed person, and say why for the last two.",
                    outcomes: "none:Nothing adverse|adverse:Adverse media found|pep:Politically exposed person",
                    outcomesNeedingReason: "adverse,pep", workingHours: true))
                .Node("route", "exclusiveGateway", 3, 1, Gateway("route", "Finding?", "toNothing",
                    "Decides from the reviewer's choice. Adverse media goes to a seriousness check, political exposure goes straight to senior approval, and anything else ends with nothing adverse."))
                .Node("seriousness", "userTask", 4, 0, Person("seriousness", "Assess how serious the finding is",
                    Analysts, "PT4H",
                    "Judge how recent, reliable and relevant the coverage is. Choose Minor, note it, or Serious, escalate, and say why for the second.",
                    outcomes: "minor:Minor, note it|serious:Serious, escalate", outcomesNeedingReason: "serious",
                    workingHours: true))
                .Node("seriousRoute", "exclusiveGateway", 5, 0, Gateway("seriousRoute", "Serious?", "toNoted",
                    "Decides whether the finding is serious. A serious one goes to senior approval, anything else is noted."))
                .Node("approval", "userTask", 6, 1, Person("approval", "Senior approval of the relationship",
                    Supervisors, "PT4H",
                    "Read the findings and decide whether the relationship may continue. You must be a different person from the reviewer.",
                    differentPerson: true,
                    outcomes: "continue:Continue the relationship|decline:Decline the relationship",
                    outcomesNeedingReason: "continue,decline", workingHours: true))
                .Node("doneNothing", "endEvent", 4, 2, End("doneNothing", "Nothing adverse"))
                .Node("doneNoted", "endEvent", 6, 0, End("doneNoted", "Minor finding noted"))
                .Node("doneContinue", "endEvent", 7, 1, End("doneContinue", "Relationship continues"))
                .Node("doneDecline", "endEvent", 7, 2, End("doneDecline", "Relationship declined"))
                .Node("approvalRoute", "exclusiveGateway", 7, 0, Gateway("approvalRoute", "Continue?", "toContinue",
                    "Decides whether senior management allowed the relationship to continue."))
                .Flow("toSimilar", "start", "similar")
                .Flow("toScreen", "similar", "screen")
                .Flow("toRoute", "screen", "route")
                .Flow("toSeriousness", "route", "seriousness", OutcomeIs("screen", "adverse"), "Adverse media found")
                .Flow("toApproval", "route", "approval", OutcomeIs("screen", "pep"), "Politically exposed person")
                .Flow("toNothing", "route", "doneNothing", null, "Nothing adverse")
                .Flow("toSeriousRoute", "seriousness", "seriousRoute")
                .Flow("toApprovalSerious", "seriousRoute", "approval", OutcomeIs("seriousness", "serious"), "Serious")
                .Flow("toNoted", "seriousRoute", "doneNoted", null, "Minor")
                .Flow("toApprovalRoute", "approval", "approvalRoute")
                .Flow("toDecline", "approvalRoute", "doneDecline", OutcomeIs("approval", "decline"),
                    "Decline the relationship")
                .Flow("toContinue", "approvalRoute", "doneContinue", null, "Continue the relationship")
                .Build();
        }

        private static string PeriodicKyc()
        {
            return new LibraryDiagram(PeriodicKycKey, "Refresh customer details periodically")
                .Purpose(Purpose(
                    "Asks a customer for refreshed documents when a review date is reached and keeps the profile and risk rating current.",
                    "A person starts it by hand on a case when a review date is reached. A case note wakes it through the Information received hook.",
                    "A confirmed unchanged profile, an updated profile, or a proposed change of rating.",
                    "Analysts request and update, and a supervisor re-rates the risk."))
                .Extra(InformationReceivedMessage)
                .Node("start", "startEvent", 0, 0, Start("start", "Review date reached"))
                .Node("request", "userTask", 1, 0, Person("request", "Request refreshed documents", Analysts, "P2D",
                    "Ask the customer for current identification, proof of address and confirmation of the nature of their business. Record the request and date in a case note, then press Done."))
                .Node("wait", "eventBasedGateway", 2, 0,
                    WaitGateway("wait", "Documents?",
                        "Waits for whichever happens first: a case note records the documents arriving, or fourteen days pass in silence."))
                .Node("received", "intermediateCatchEvent", 3, 0, MessageCatch("received", "Documents received"))
                .Node("silence", "intermediateCatchEvent", 3, 2,
                    TimerCatch("silence", "14 days", "P14D",
                        "Waits fourteen days for the documents. If none have arrived by then the customer is chased."))
                .Node("update", "userTask", 4, 0, Person("update", "Update the customer profile", Analysts, "P2D",
                    "Compare the documents with the profile. Choose Nothing has changed, Details changed once you have updated the profile, or Risk rating changed if the change affects the risk, and say why for the last.",
                    outcomes: "unchanged:Nothing has changed|changed:Details changed|risk:Risk rating changed",
                    outcomesNeedingReason: "risk"))
                .Node("route", "exclusiveGateway", 5, 0, Gateway("route", "Risk changed?", "toUnchanged",
                    "Decides from the update. A change to the risk rating goes to a supervisor, a changed profile ends as updated, and anything else ends as unchanged."))
                .Node("rerate", "userTask", 6, 0, Person("rerate", "Re-rate the customer", Supervisors, "PT8H",
                    "Read the changes and choose the rating that policy gives, with the reason. The choice is proposed to the entity risk register, where a second person approves it before it takes effect. Choose No change to keep the present rating.",
                    outcomes: "low:Low|medium:Medium|high:High|keep:No change",
                    outcomesNeedingReason: "low,medium,high", workingHours: true))
                .Node("tierRoute", "exclusiveGateway", 7, 0, Gateway("tierRoute", "Which rating?", "toKept",
                    "Sends the supervisor's choice to the matching proposal. No change ends the process."))
                .ToolStep("proposeLow", "Propose Low", 8, 0, "EntityRiskRatingProposeForCase",
                    "Proposes Low for the key of the case, in the name of the person the process runs as. It waits for a second person.",
                    "proposalFailed",
                    LibraryInput.Bound("caseId"), ("tierId", "1"), LibraryInput.Bound("rerate_reason", "reason"))
                .ToolStep("proposeMedium", "Propose Medium", 8, 1, "EntityRiskRatingProposeForCase",
                    "Proposes Medium for the key of the case, in the name of the person the process runs as. It waits for a second person.",
                    "proposalFailed",
                    LibraryInput.Bound("caseId"), ("tierId", "2"), LibraryInput.Bound("rerate_reason", "reason"))
                .ToolStep("proposeHigh", "Propose High", 8, 2, "EntityRiskRatingProposeForCase",
                    "Proposes High for the key of the case, in the name of the person the process runs as. It waits for a second person.",
                    "proposalFailed",
                    LibraryInput.Bound("caseId"), ("tierId", "3"), LibraryInput.Bound("rerate_reason", "reason"))
                .Node("proposalFailed", "userTask", 9, 1, Person("proposalFailed", "Propose the rating by hand",
                    Supervisors, "PT8H",
                    "The rating proposal was refused, for example because one is already waiting for this key. Check the entity risk register, propose the rating there if it is still needed, then press Done."))
                .Node("doneKept", "endEvent", 8, 3, End("doneKept", "Rating kept"))
                .Node("doneByHand", "endEvent", 10, 1, End("doneByHand", "Handled by hand"))
                .Node("chase", "userTask", 4, 2, Person("chase", "Chase the customer for the documents", Analysts,
                    "P1D",
                    "The documents are overdue. Contact the customer again and record it in a case note, then press Done."))
                .Node("doneUnchanged", "endEvent", 6, 1, End("doneUnchanged", "Profile confirmed unchanged"))
                .Node("doneChanged", "endEvent", 6, 2, End("doneChanged", "Profile updated"))
                .Node("doneRerated", "endEvent", 9, 0, End("doneRerated", "Rating proposed"))
                .Node("doneChased", "endEvent", 5, 2, End("doneChased", "Chased"))
                .Flow("toRequest", "start", "request")
                .Flow("toWait", "request", "wait")
                .Flow("toReceived", "wait", "received")
                .Flow("toSilence", "wait", "silence")
                .Flow("toUpdate", "received", "update")
                .Flow("toRoute", "update", "route")
                .Flow("toRerate", "route", "rerate", OutcomeIs("update", "risk"), "Risk rating changed")
                .Flow("toChanged", "route", "doneChanged", OutcomeIs("update", "changed"), "Details changed")
                .Flow("toUnchanged", "route", "doneUnchanged", null, "Nothing has changed")
                .Flow("toTierRoute", "rerate", "tierRoute")
                .Flow("toLow", "tierRoute", "proposeLow", OutcomeIs("rerate", "low"), "Low")
                .Flow("toMedium", "tierRoute", "proposeMedium", OutcomeIs("rerate", "medium"), "Medium")
                .Flow("toHigh", "tierRoute", "proposeHigh", OutcomeIs("rerate", "high"), "High")
                .Flow("toKept", "tierRoute", "doneKept", null, "No change")
                .Flow("toLowDone", "proposeLow", "doneRerated")
                .Flow("toMediumDone", "proposeMedium", "doneRerated")
                .Flow("toHighDone", "proposeHigh", "doneRerated")
                .Flow("toByHandDone", "proposalFailed", "doneByHand")
                .Flow("toChase", "silence", "chase")
                .Flow("toChased", "chase", "doneChased")
                .Build();
        }

        private static string SuspiciousActivityReport()
        {
            return new LibraryDiagram(SuspiciousActivityReportKey, "File a suspicious activity report")
                .Purpose(Purpose(
                    "Takes a confirmed suspicion through drafting, approval and filing, and escalates a filing that is at risk of missing its deadline.",
                    "A person starts it by hand on a case where suspicion has been confirmed.",
                    "A filed report with its reference recorded, a decision not to file, or an escalation because the filing is late.",
                    "Analysts draft, and a supervisor acting as reporting officer approves and files."))
                .Node("start", "startEvent", 0, 1, Start("start", "Suspicion confirmed"))
                .Node("draft", "userTask", 1, 1, Person("draft", "Draft the report", Analysts, "PT8H",
                    "Write the narrative, name the parties and list the transactions on the case, attach the draft with a case note, then press Done.",
                    workingHours: true))
                .Node("approve", "userTask", 2, 1, Person("approve", "Approve the report for filing", Supervisors,
                    "PT4H",
                    "Read the draft. Choose Approve for filing, Send back for rework or Decide not to file, and say why for the last two. You must be a different person from the author.",
                    differentPerson: true,
                    outcomes: "file:Approve for filing|rework:Send back for rework|nofile:Decide not to file",
                    outcomesNeedingReason: "rework,nofile", workingHours: true))
                .Node("route", "exclusiveGateway", 3, 1, Gateway("route", "Decision?", "toFile",
                    "Decides from the approver's choice. Rework returns to the draft, a decision not to file ends the process, and anything else goes to filing."))
                .Node("file", "userTask", 4, 0, Person("file", "File the report with the authority", Supervisors,
                    "PT24H",
                    "Submit the approved report to the financial intelligence unit, then record the reference number in a case note and press Done.",
                    workingHours: true))
                .Boundary("fileLate", "file", 0,
                    TimerBoundary("fileLate", "file", "P2D",
                        "Waits two days for the filing to be recorded. If it has not been by then the filing is escalated."))
                .Node("doneFiled", "endEvent", 5, 0, End("doneFiled", "Report filed"))
                .Node("doneNoFile", "endEvent", 4, 2, End("doneNoFile", "Decided not to file"))
                .Node("doneLate", "endEvent", 5, 1, End("doneLate", "Escalated, filing at risk"))
                .Flow("toDraft", "start", "draft")
                .Flow("toApprove", "draft", "approve")
                .Flow("toRoute", "approve", "route")
                .Flow("toRework", "route", "draft", OutcomeIs("approve", "rework"), "Send back for rework")
                .Flow("toNoFile", "route", "doneNoFile", OutcomeIs("approve", "nofile"), "Decide not to file")
                .Flow("toFile", "route", "file", null, "Approve for filing")
                .Flow("toFiled", "file", "doneFiled")
                .Flow("toLate", "fileLate", "doneLate")
                .Build();
        }

        private static string CardFraud()
        {
            return new LibraryDiagram(CardFraudKey, "Confirm card fraud with the customer")
                .Purpose(Purpose(
                    "Gets a flagged card transaction confirmed or denied by the cardholder quickly and blocks the card on a denial.",
                    "A person starts it by hand on a case about a flagged card transaction.",
                    "A transaction cleared by the cardholder, a blocked card, or an escalation when the cardholder cannot be reached.",
                    "Analysts contact the cardholder within an hour."))
                .Node("start", "startEvent", 0, 1, Start("start", "Card transaction flagged"))
                .ToolStep("gather", "Read the transaction details", 1, 1, "CaseSummaryGet",
                    "Reads the summary of the case so the caller can quote the amount, merchant and time to the cardholder.",
                    "contact",
                    LibraryInput.Bound("caseId"))
                .Node("contact", "userTask", 2, 1, Person("contact", "Contact the cardholder", Analysts, "PT1H",
                    "Call the cardholder on the number held on file and quote the transaction. Choose Cardholder confirms it was them, Cardholder denies it, or No answer.",
                    outcomes: "genuine:Cardholder confirms it was them|fraud:Cardholder denies it|noanswer:No answer"))
                .Node("route", "exclusiveGateway", 3, 1, Gateway("route", "Answer?", "toCleared",
                    "Decides from the call. A denial blocks the card, no answer waits and tries again, and anything else clears the case."))
                .Node("block", "userTask", 4, 0, Person("block", "Block the card and raise a dispute", Analysts, "PT1H",
                    "The cardholder denies the transaction. Block the card in the card system, raise a dispute and record both in a case note, then press Done."))
                .Node("wait", "intermediateCatchEvent", 4, 2,
                    TimerCatch("wait", "2 hours", "PT2H", "Waits two hours before the cardholder is tried again."))
                .Node("retry", "userTask", 5, 2, Person("retry", "Try the cardholder again", Analysts, "PT1H",
                    "Try the cardholder again, by text message or a second number if you can. Choose Cardholder confirms it was them, Cardholder denies it, or Escalate to a supervisor.",
                    outcomes:
                    "genuine:Cardholder confirms it was them|fraud:Cardholder denies it|escalate:Escalate to a supervisor"))
                .Node("retryRoute", "exclusiveGateway", 6, 2, Gateway("retryRoute", "Answer?", "toClearedAfterRetry",
                    "Decides from the second call. A denial blocks the card, escalation ends with a supervisor, and anything else clears the case."))
                .Node("doneBlocked", "endEvent", 5, 0, End("doneBlocked", "Card blocked"))
                .Node("doneCleared", "endEvent", 4, 1, End("doneCleared", "Cleared by the cardholder"))
                .Node("doneClearedLater", "endEvent", 7, 2,
                    End("doneClearedLater", "Cleared by the cardholder on the second try"))
                .Node("doneEscalated", "endEvent", 7, 3, End("doneEscalated", "Cardholder unreachable, escalated"))
                .Flow("toGather", "start", "gather")
                .Flow("toContact", "gather", "contact")
                .Flow("toRoute", "contact", "route")
                .Flow("toBlock", "route", "block", OutcomeIs("contact", "fraud"), "Cardholder denies it")
                .Flow("toWait", "route", "wait", OutcomeIs("contact", "noanswer"), "No answer")
                .Flow("toCleared", "route", "doneCleared", null, "Cardholder confirms it was them")
                .Flow("toBlocked", "block", "doneBlocked")
                .Flow("toRetry", "wait", "retry")
                .Flow("toRetryRoute", "retry", "retryRoute")
                .Flow("retryToBlock", "retryRoute", "block", OutcomeIs("retry", "fraud"), "Cardholder denies it")
                .Flow("toEscalated", "retryRoute", "doneEscalated", OutcomeIs("retry", "escalate"),
                    "Escalate to a supervisor")
                .Flow("toClearedAfterRetry", "retryRoute", "doneClearedLater", null, "Cardholder confirms it was them")
                .Build();
        }

        private static string Chargeback()
        {
            return new LibraryDiagram(ChargebackKey, "Handle a chargeback")
                .Purpose(Purpose(
                    "Takes a chargeback from receipt to a decision, with the evidence assembled in time and the merchant's response waited for.",
                    "A person starts it by hand on a case about a chargeback. A case note wakes it through the Information received hook.",
                    "An accepted chargeback, a won dispute, or a lost dispute.",
                    "Analysts assess and assemble evidence, and a supervisor decides the outcome."))
                .Extra(InformationReceivedMessage)
                .Node("start", "startEvent", 0, 1, Start("start", "Chargeback received"))
                .ToolStep("gather", "Read the case summary", 1, 1, "CaseSummaryGet",
                    "Reads the summary of the case so the assessor starts from the original transaction.", "assess",
                    LibraryInput.Bound("caseId"))
                .Node("assess", "userTask", 2, 1, Person("assess", "Assess the chargeback", Analysts, "PT8H",
                    "Compare the chargeback reason with the original transaction and any delivery or authorisation evidence. Choose Dispute it if there is a defence, or Accept the chargeback, and say why for a dispute.",
                    outcomes: "dispute:Dispute it|accept:Accept the chargeback", outcomesNeedingReason: "dispute",
                    workingHours: true))
                .Node("route", "exclusiveGateway", 3, 1, Gateway("route", "Dispute?", "toAccepted",
                    "Decides from the assessment. A dispute goes to evidence gathering, anything else accepts the chargeback."))
                .Node("evidence", "userTask", 4, 0, Person("evidence", "Assemble the evidence", Analysts, "PT24H",
                    "Gather proof of authorisation, delivery and customer contact, attach each to the case with a note, submit the dispute to the card scheme and press Done.",
                    workingHours: true))
                .Node("wait", "eventBasedGateway", 5, 0,
                    WaitGateway("wait", "Response?",
                        "Waits for whichever happens first: a case note records the scheme's response, or fourteen days pass."))
                .Node("response", "intermediateCatchEvent", 6, 0, MessageCatch("response", "Response received"))
                .Node("silence", "intermediateCatchEvent", 6, 1,
                    TimerCatch("silence", "14 days", "P14D",
                        "Waits fourteen days for the scheme to respond. If it has not by then the case is treated as lost."))
                .Node("decide", "userTask", 7, 0, Person("decide", "Decide the outcome", Supervisors, "PT8H",
                    "Read the scheme's response on the case. Choose Dispute won or Dispute lost, and say why.",
                    outcomes: "won:Dispute won|lost:Dispute lost", outcomesNeedingReason: "won,lost",
                    workingHours: true))
                .Node("decideRoute", "exclusiveGateway", 8, 0, Gateway("decideRoute", "Won?", "toWon",
                    "Decides from the outcome recorded. A lost dispute ends as lost, anything else ends as won."))
                .Node("doneAccepted", "endEvent", 4, 2, End("doneAccepted", "Chargeback accepted"))
                .Node("doneWon", "endEvent", 9, 0, End("doneWon", "Dispute won"))
                .Node("doneLost", "endEvent", 9, 1, End("doneLost", "Dispute lost"))
                .Node("doneSilent", "endEvent", 7, 1, End("doneSilent", "No response, treated as lost"))
                .Flow("toGather", "start", "gather")
                .Flow("toAssess", "gather", "assess")
                .Flow("toRoute", "assess", "route")
                .Flow("toEvidence", "route", "evidence", OutcomeIs("assess", "dispute"), "Dispute it")
                .Flow("toAccepted", "route", "doneAccepted", null, "Accept the chargeback")
                .Flow("toWait", "evidence", "wait")
                .Flow("toResponse", "wait", "response")
                .Flow("toSilence", "wait", "silence")
                .Flow("toDecide", "response", "decide")
                .Flow("toSilent", "silence", "doneSilent")
                .Flow("toDecideRoute", "decide", "decideRoute")
                .Flow("toLost", "decideRoute", "doneLost", OutcomeIs("decide", "lost"), "Dispute lost")
                .Flow("toWon", "decideRoute", "doneWon", null, "Dispute won")
                .Build();
        }

        private static string DormantAccount()
        {
            return new LibraryDiagram(DormantAccountKey, "Reactivate a dormant account")
                .Purpose(Purpose(
                    "Makes sure a dormant account is only reactivated after the customer's identity is verified and a supervisor approves.",
                    "A person starts it by hand on a case raised by activity on a dormant account.",
                    "A reactivated account, an account kept dormant, or an account kept dormant because identity could not be verified.",
                    "Analysts verify identity and a supervisor approves reactivation."))
                .Node("start", "startEvent", 0, 1, Start("start", "Dormant account active"))
                .ToolStep("gather", "Read the case checklist", 1, 1, "CaseChecklistGet",
                    "Reads the checklist of the case so the verifier sees which checks are already done.", "verify",
                    LibraryInput.Bound("caseId"))
                .Node("verify", "userTask", 2, 1, Person("verify", "Verify the customer's identity", Analysts, "PT4H",
                    "Contact the customer and verify their identity against the file. Choose Identity verified, or Could not verify and say why.",
                    outcomes: "verified:Identity verified|failed:Could not verify", outcomesNeedingReason: "failed",
                    workingHours: true))
                .Node("route", "exclusiveGateway", 3, 1, Gateway("route", "Verified?", "toApprove",
                    "Decides from the verification. If identity could not be verified the account stays dormant, anything else goes to approval."))
                .Node("approve", "userTask", 4, 0, Person("approve", "Approve reactivation", Supervisors, "PT4H",
                    "Read the verification and the activity that triggered this. Choose Reactivate or Keep dormant, and say why for the second. You must be a different person from the verifier.",
                    differentPerson: true, outcomes: "reactivate:Reactivate the account|dormant:Keep dormant",
                    outcomesNeedingReason: "dormant", workingHours: true))
                .Node("approveRoute", "exclusiveGateway", 5, 0, Gateway("approveRoute", "Reactivate?", "toReactivated",
                    "Decides whether the supervisor approved. If not, the account stays dormant."))
                .Node("doneReactivated", "endEvent", 6, 0, End("doneReactivated", "Account reactivated"))
                .Node("doneDormant", "endEvent", 6, 1, End("doneDormant", "Kept dormant"))
                .Node("doneUnverified", "endEvent", 4, 2, End("doneUnverified", "Identity not verified, kept dormant"))
                .Flow("toGather", "start", "gather")
                .Flow("toVerify", "gather", "verify")
                .Flow("toRoute", "verify", "route")
                .Flow("toUnverified", "route", "doneUnverified", OutcomeIs("verify", "failed"), "Could not verify")
                .Flow("toApprove", "route", "approve", null, "Identity verified")
                .Flow("toApproveRoute", "approve", "approveRoute")
                .Flow("toDormant", "approveRoute", "doneDormant", OutcomeIs("approve", "dormant"), "Keep dormant")
                .Flow("toReactivated", "approveRoute", "doneReactivated", null, "Reactivate the account")
                .Build();
        }

        private static string ModelChangeControl()
        {
            return new LibraryDiagram(ModelChangeControlKey, "Control a model change")
                .Purpose(Purpose(
                    "Puts a change to a model through a technical review and a risk sign-off by two different people before it is approved.",
                    "A change to a model is sent for approval and a binding on the model starts this process for it.",
                    "The change is approved, rejected by either reviewer, or left for ordinary approval after seven days without a review.",
                    "People holding the Administrator role review it."))
                .Node("start", "startEvent", 0, 1, Start("start", "Sent for approval"))
                .Node("technical", "userTask", 1, 1, Person("technical", "Technical review", Reviewers, "P2D",
                    "Check what the change does, its version and its effect on the rest of the model. Approve it if it is sound, or reject it and say why.",
                    differentPerson: true))
                .Boundary("technicalTimeout", "technical", 0,
                    TimerBoundary("technicalTimeout", "technical", "P7D",
                        "Waits seven days for the technical review. If nobody has reviewed the change by then it is left for ordinary approval."))
                .Node("technicalRoute", "exclusiveGateway", 2, 1, Gateway("technicalRoute", "Rejected?", "toRisk",
                    "Decides whether the technical reviewer rejected the change. A rejection goes to Reject, anything else goes to the risk sign-off."))
                .Node("risk", "userTask", 3, 1, Person("risk", "Risk sign-off", Reviewers, "P2D",
                    "Check the change against the risk appetite and the model's purpose. Approve it if it may go live, or reject it and say why. You must be a different person from the technical reviewer.",
                    differentPerson: true))
                .Boundary("riskTimeout", "risk", 0,
                    TimerBoundary("riskTimeout", "risk", "P7D",
                        "Waits seven days for the risk sign-off. If nobody has signed it off by then it is left for ordinary approval."))
                .Node("riskRoute", "exclusiveGateway", 4, 1, Gateway("riskRoute", "Rejected?", "toApprove",
                    "Decides whether the risk reviewer rejected the change. A rejection goes to Reject, anything else is approved."))
                .ToolStep("approve", "Approve the change", 5, 0, "ApprovalApprove",
                    "Records the approval as each reviewer through the ordinary approval service, so a maker, a stale version or too few reviewers is refused.",
                    "reject",
                    ("requiredApprovers", "2"))
                .ToolStep("reject", "Reject the change", 5, 2, "ApprovalReject",
                    "Rejects the change through the ordinary approval service with the reviewer's reason.",
                    "doneFailed")
                .Node("doneApproved", "endEvent", 6, 0, End("doneApproved", "Approved"))
                .Node("doneRejected", "endEvent", 6, 2, End("doneRejected", "Rejected"))
                .Node("doneWaiting", "endEvent", 2, 3, End("doneWaiting", "Left for ordinary approval"))
                .Node("doneFailed", "endEvent", 6, 3, End("doneFailed", "Could not settle"))
                .Flow("toTechnical", "start", "technical")
                .Flow("toTechnicalRoute", "technical", "technicalRoute")
                .Flow("technicalToReject", "technicalRoute", "reject", OutcomeIs("technical", "reject"),
                    "Rejected by the technical reviewer")
                .Flow("toRisk", "technicalRoute", "risk", null, "Approved by the technical reviewer")
                .Flow("technicalWaits", "technicalTimeout", "doneWaiting")
                .Flow("toRiskRoute", "risk", "riskRoute")
                .Flow("riskToReject", "riskRoute", "reject", OutcomeIs("risk", "reject"),
                    "Rejected by the risk reviewer")
                .Flow("toApprove", "riskRoute", "approve", null, "Approved by both reviewers")
                .Flow("riskWaits", "riskTimeout", "doneWaiting")
                .Flow("approvedEnd", "approve", "doneApproved")
                .Flow("rejectedEnd", "reject", "doneRejected")
                .Build();
        }

        private static string RuleTuning()
        {
            return new LibraryDiagram(RuleTuningKey, "Approve a rule tuning")
                .Purpose(Purpose(
                    "Makes sure a change to a rule threshold is backed by evidence and approved by someone other than its proposer.",
                    "A person starts it by hand on a case that records a proposed rule change.",
                    "An approved tuning that is then made, an approved trial in shadow, or a rejected proposal.",
                    "Analysts record the evidence and a supervisor decides."))
                .Node("start", "startEvent", 0, 1, Start("start", "Tuning proposed"))
                .ToolStep("gather", "Read the case summary", 1, 1, "CaseSummaryGet",
                    "Reads the summary of the case so the evidence is recorded against what the proposal says.",
                    "evidence",
                    LibraryInput.Bound("caseId"))
                .Node("evidence", "userTask", 2, 1, Person("evidence", "Record the backtest evidence", Analysts, "P2D",
                    "Run a backtest of the proposed threshold on the model, then record the alerts it would have added and removed, and the fraud it would have caught or missed, in a case note. Press Done.",
                    workingHours: false))
                .Node("decide", "userTask", 3, 1, Person("decide", "Decide on the tuning", Supervisors, "P1D",
                    "Read the evidence. Choose Approve the tuning, Approve a trial in shadow, or Reject the tuning, and say why for the last two. You must be a different person from the proposer.",
                    differentPerson: true,
                    outcomes: "approved:Approve the tuning|trial:Approve a trial in shadow|rejected:Reject the tuning",
                    outcomesNeedingReason: "trial,rejected"))
                .Node("route", "exclusiveGateway", 4, 1, Gateway("route", "Decision?", "toApply",
                    "Decides from the supervisor's choice. A trial goes to a shadow trial, a rejection ends the process, and anything else is made."))
                .Node("apply", "userTask", 5, 0, Person("apply", "Make the change", Analysts, "P1D",
                    "Make the approved change to the rule under the ordinary approval rules, note the version in a case note and press Done."))
                .Node("shadow", "userTask", 5, 1, Person("shadow", "Run the trial in shadow", Analysts, "P7D",
                    "Put the proposed rule in shadow beside the live one, watch it for a week and record what you saw in a case note. Press Done.",
                    workingHours: false))
                .Node("doneApplied", "endEvent", 6, 0, End("doneApplied", "Tuning made"))
                .Node("doneTrial", "endEvent", 6, 1, End("doneTrial", "Trial run in shadow"))
                .Node("doneRejected", "endEvent", 5, 2, End("doneRejected", "Tuning rejected"))
                .Flow("toGather", "start", "gather")
                .Flow("toEvidence", "gather", "evidence")
                .Flow("toDecide", "evidence", "decide")
                .Flow("toRoute", "decide", "route")
                .Flow("toShadow", "route", "shadow", OutcomeIs("decide", "trial"), "Approve a trial in shadow")
                .Flow("toRejected", "route", "doneRejected", OutcomeIs("decide", "rejected"), "Reject the tuning")
                .Flow("toApply", "route", "apply", null, "Approve the tuning")
                .Flow("toApplied", "apply", "doneApplied")
                .Flow("toTrial", "shadow", "doneTrial")
                .Build();
        }

        private static string CaseQaSampling()
        {
            return new LibraryDiagram(CaseQaSamplingKey, "Sample a case for quality")
                .Purpose(Purpose(
                    "Scores a sampled case against the quality standard and makes sure a shortfall is corrected or coached.",
                    "A person starts it by hand on a case chosen for quality sampling.",
                    "A case that meets the standard, a corrected case, or a recorded piece of coaching.",
                    "A supervisor scores within three working days."))
                .Node("start", "startEvent", 0, 1, Start("start", "Case sampled"))
                .ToolStep("gather", "Read the case summary", 1, 1, "CaseSummaryGet",
                    "Reads the summary of the case so the scorer sees what was decided and why.", "score",
                    LibraryInput.Bound("caseId"))
                .Node("score", "userTask", 2, 1, Person("score", "Score the case", Supervisors, "PT24H",
                    "Read the notes, the evidence and the decision. Choose Meets the standard, Pass with coaching, or Fails the standard, and say what was wrong for the last two.",
                    outcomes: "pass:Meets the standard|coaching:Pass with coaching|fail:Fails the standard",
                    outcomesNeedingReason: "coaching,fail", workingHours: true))
                .Node("route", "exclusiveGateway", 3, 1, Gateway("route", "Score?", "toPassed",
                    "Decides from the score. A failure goes back for correction, coaching is recorded, and anything else passes."))
                .Node("correct", "userTask", 4, 0, Person("correct", "Correct the case", Analysts, "P1D",
                    "The case failed the standard. Correct what the scorer found wrong, record it in a case note and press Done."))
                .Node("coach", "userTask", 4, 2, Person("coach", "Record the coaching", Supervisors, "P3D",
                    "Talk the analyst through what could be better, record what you said in a case note and press Done."))
                .Node("donePassed", "endEvent", 4, 1, End("donePassed", "Meets the standard"))
                .Node("doneCorrected", "endEvent", 5, 0, End("doneCorrected", "Corrected"))
                .Node("doneCoached", "endEvent", 5, 2, End("doneCoached", "Passed with coaching"))
                .Flow("toGather", "start", "gather")
                .Flow("toScore", "gather", "score")
                .Flow("toRoute", "score", "route")
                .Flow("toCorrect", "route", "correct", OutcomeIs("score", "fail"), "Fails the standard")
                .Flow("toCoach", "route", "coach", OutcomeIs("score", "coaching"), "Pass with coaching")
                .Flow("toPassed", "route", "donePassed", null, "Meets the standard")
                .Flow("toCorrected", "correct", "doneCorrected")
                .Flow("toCoached", "coach", "doneCoached")
                .Build();
        }

        private static string AlertBacklog()
        {
            return new LibraryDiagram(AlertBacklogKey, "Escalate an alert nobody has picked up")
                .Purpose(Purpose("Makes sure an alert that nobody has picked up is reassigned or escalated.",
                    "A person starts it by hand on a case, or a hook starts it from a case event.",
                    "An alert picked up in time, or one reassigned or escalated by a supervisor after thirty minutes.",
                    "Analysts pick up, and a supervisor deals with what is left. The two minute pick up time is a training setting."))
                .Node("start", "startEvent", 0, 1, Start("start", "Alert waiting"))
                .Node("pickup", "userTask", 1, 1, Person("pickup", "Pick up the alert", Analysts, "PT2M",
                    "Take the alert, read it and begin work on it, then press Done to say it has been picked up."))
                .Boundary("late", "pickup", 0,
                    TimerBoundary("late", "pickup", "PT30M",
                        "Waits thirty minutes for someone to pick the alert up. If nobody has by then it goes to a supervisor."))
                .Node("escalate", "userTask", 2, 2, Person("escalate", "Reassign or escalate the alert", Supervisors,
                    "PT1H",
                    "Nobody has picked this alert up. Give it to an analyst with capacity, or escalate it to the head of fraud, and say what you did.",
                    outcomes: "reassigned:Reassigned to an analyst|escalated:Escalated to the head of fraud",
                    outcomesNeedingReason: "escalated"))
                .Node("donePicked", "endEvent", 2, 1, End("donePicked", "Picked up"))
                .Node("doneReassigned", "endEvent", 3, 2, End("doneReassigned", "Reassigned"))
                .Node("doneEscalated", "endEvent", 3, 3, End("doneEscalated", "Escalated"))
                .Node("route", "exclusiveGateway", 3, 1, Gateway("route", "Escalated?", "toReassigned",
                    "Decides from the supervisor's choice. Escalation ends as escalated, anything else as reassigned."))
                .Flow("toPickup", "start", "pickup")
                .Flow("toPicked", "pickup", "donePicked")
                .Flow("toEscalate", "late", "escalate")
                .Flow("toRoute", "escalate", "route")
                .Flow("toEscalated", "route", "doneEscalated", OutcomeIs("escalate", "escalated"),
                    "Escalated to the head of fraud")
                .Flow("toReassigned", "route", "doneReassigned", null, "Reassigned to an analyst")
                .Build();
        }

        private static string PaymentHold()
        {
            return new LibraryDiagram(PaymentHoldKey, "Decide on a held payment")
                .Purpose(Purpose(
                    "Makes sure a payment held for review is released or refused only after two different people have looked at it.",
                    "Someone asks to release or refuse a held payment and a binding on the case workflow starts this process for it.",
                    "The release or refusal is applied, rejected by either reviewer, expired after eight hours, or marked as could not settle.",
                    "People holding the Administrator role review it within an hour each."))
                .Node("start", "startEvent", 0, 1, Start("start", "Hold decision requested"))
                .ToolStep("list", "List the held payments", 1, 1, "CaseHoldList",
                    "Lists the payments held on the case, with the range that held each and its deadline, so both reviewers see the same facts.",
                    "first",
                    LibraryInput.Bound("caseId"))
                .Node("first", "userTask", 2, 1, Person("first", "First review", Reviewers, "PT1H",
                    "Read the held payment, its deadline and the reason given. Approve if the decision should go ahead, or reject it and say why. A second person reviews it after you.",
                    differentPerson: true))
                .Boundary("firstTimeout", "first", 0,
                    TimerBoundary("firstTimeout", "first", "PT8H",
                        "Waits eight hours for the first review. If nobody has reviewed the request by then it expires and the payment stays held."))
                .Node("firstRoute", "exclusiveGateway", 3, 1, Gateway("firstRoute", "Rejected?", "toSecond",
                    "Decides whether the first reviewer rejected the request. A rejection goes to Reject, anything else goes to the second review."))
                .Node("second", "userTask", 4, 1, Person("second", "Second review", Reviewers, "PT1H",
                    "The first reviewer approved the request. Read the held payment again and approve if it should go ahead, or reject it and say why.",
                    differentPerson: true))
                .Boundary("secondTimeout", "second", 0,
                    TimerBoundary("secondTimeout", "second", "PT8H",
                        "Waits eight hours for the second review. If nobody has reviewed the request by then it expires and the payment stays held."))
                .Node("secondRoute", "exclusiveGateway", 5, 1, Gateway("secondRoute", "Rejected?", "toApply",
                    "Decides whether the second reviewer rejected the request. A rejection goes to Reject, anything else is applied."))
                .ToolStep("apply", "Apply the decision", 6, 0, "DecisionApply",
                    "Applies the release or refusal to the held payment once two people other than the requester have approved it.",
                    "reject",
                    ("requiredApprovers", "2"))
                .ToolStep("reject", "Reject the request", 6, 2, "DecisionReject",
                    "Rejects the request and tells the person who made it. The payment stays held.", "doneFailed")
                .TopicStep("expire", "Expire the request", 3, 3, "jube.decision.expire",
                    "Expires the request because nobody reviewed it in time. The payment stays held.", "doneFailed")
                .Node("doneApplied", "endEvent", 7, 0, End("doneApplied", "Applied"))
                .Node("doneRejected", "endEvent", 7, 2, End("doneRejected", "Rejected"))
                .Node("doneExpired", "endEvent", 4, 3, End("doneExpired", "Expired"))
                .Node("doneFailed", "endEvent", 7, 3, End("doneFailed", "Could not settle"))
                .Flow("toList", "start", "list")
                .Flow("toFirst", "list", "first")
                .Flow("toFirstRoute", "first", "firstRoute")
                .Flow("firstToReject", "firstRoute", "reject", OutcomeIs("first", "reject"),
                    "Rejected by the first reviewer")
                .Flow("toSecond", "firstRoute", "second", null, "Approved by the first reviewer")
                .Flow("toSecondRoute", "second", "secondRoute")
                .Flow("secondToReject", "secondRoute", "reject", OutcomeIs("second", "reject"),
                    "Rejected by the second reviewer")
                .Flow("toApply", "secondRoute", "apply", null, "Approved by both reviewers")
                .Flow("firstExpires", "firstTimeout", "expire")
                .Flow("secondExpires", "secondTimeout", "expire")
                .Flow("appliedEnd", "apply", "doneApplied")
                .Flow("rejectedEnd", "reject", "doneRejected")
                .Flow("expiredEnd", "expire", "doneExpired")
                .Build();
        }

        private static string IntakeForm()
        {
            return new LibraryDiagram(IntakeFormKey, "Intake form then route")
                .Purpose(Purpose(
                    "Collects the facts of an intake on a case form and routes the case by what was recorded.",
                    "A person starts it by hand on a case.",
                    "An urgent review within an hour or a routine review within a day, chosen from the form.",
                    "Analysts complete the intake, and a supervisor takes an urgent review."))
                .Node("start", "startEvent", 0, 1, Start("start", "Intake needed"))
                .Node("intake", "userTask", 1, 1, Person("intake", "Complete the intake form", Analysts, "PT4H",
                    "Open the form, record whether you reached the customer and how urgent the case is, summarise what you learned, and submit it.",
                    formGuid: IntakeFormGuid, formVariables: "contacted=contacted|urgency=urgency", workingHours: true))
                .Node("route", "exclusiveGateway", 2, 1, Gateway("route", "Urgent?", "toRoutine",
                    "Decides from the urgency recorded on the form. Urgent goes to an urgent review, anything else to a routine review."))
                .Node("urgent", "userTask", 3, 0, Person("urgent", "Urgent review", Supervisors, "PT1H",
                    "The intake form says this case is urgent. Review it now, decide what happens next and record the decision in a case note, then press Done."))
                .Node("routine", "userTask", 3, 2, Person("routine", "Routine review", Analysts, "P1D",
                    "Review the case, decide what happens next and record the decision in a case note, then press Done."))
                .Node("doneUrgent", "endEvent", 4, 0, End("doneUrgent", "Urgent review done"))
                .Node("doneRoutine", "endEvent", 4, 2, End("doneRoutine", "Routine review done"))
                .Flow("toIntake", "start", "intake")
                .Flow("toRoute", "intake", "route")
                .Flow("toUrgent", "route", "urgent", VariableIs("urgency", "urgent"), "Urgent")
                .Flow("toRoutine", "route", "routine", null, "Routine")
                .Flow("urgentEnd", "urgent", "doneUrgent")
                .Flow("routineEnd", "routine", "doneRoutine")
                .Build();
        }

        private static string EvidenceSnapshot()
        {
            return new LibraryDiagram(EvidenceSnapshotKey, "Take an evidence snapshot")
                .Purpose(Purpose("Records what Jube knew about a case at the moment it ran, without any person's help.",
                    "A person starts it by hand on a case, or a hook starts it from a case event.",
                    "A snapshot taken, a partial snapshot, or a note that the snapshot could not be taken.",
                    "Nobody: the process runs by itself and ends within seconds."))
                .Node("start", "startEvent", 0, 0, Start("start", "Snapshot requested"))
                .ToolStep("summary", "Read the case summary", 1, 0, "CaseSummaryGet",
                    "Reads the summary of the case so the snapshot records its state.", "doneFailed",
                    LibraryInput.Bound("caseId"))
                .ToolStep("similar", "Look for similar cases", 2, 0, "CaseSimilarityGet",
                    "Finds cases that look like this one so the snapshot records what was alike.", "donePartial",
                    LibraryInput.Bound("caseId"))
                .Node("doneTaken", "endEvent", 3, 0, End("doneTaken", "Snapshot taken"))
                .Node("donePartial", "endEvent", 3, 1, End("donePartial", "Partial snapshot"))
                .Node("doneFailed", "endEvent", 3, 2, End("doneFailed", "Snapshot could not be taken"))
                .Flow("toSummary", "start", "summary")
                .Flow("toSimilar", "summary", "similar")
                .Flow("toTaken", "similar", "doneTaken")
                .Build();
        }
    }
}