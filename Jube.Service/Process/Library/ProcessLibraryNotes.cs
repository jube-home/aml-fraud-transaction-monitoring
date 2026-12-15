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

using System.Collections.Frozen;

namespace Jube.Service.Process.Library
{
    internal static class ProcessLibraryNotes
    {
        public const string StepFailed =
            "If this step fails, the process takes this route instead of stopping, so the failure is handled rather than left as an incident.";

        private static readonly FrozenDictionary<string, string> notes =
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["case-summary-by-language-model/doneReviewed"] = "A supervisor read the urgent summary.",
                ["case-summary-by-language-model/doneRecorded"] =
                    "The summary is kept with the process and nothing more is asked of anyone.",
                ["case-summary-by-language-model/doneNoSummary"] =
                    "The language model could not be asked or its answer was not accepted, so the process ends without a summary.",
                ["approval-review/doneApproved"] = "The change was approved and is now in force.",
                ["approval-review/doneRejected"] = "The change was rejected and stays as it was.",
                ["approval-review/doneWaiting"] =
                    "Nobody reviewed the change in seven days, so the process ends and the change waits for ordinary approval.",
                ["approval-review/doneFailed"] =
                    "The rejection could not be recorded, so the process stops here and an incident is raised for someone to retry.",
                ["request-information/replied"] =
                    "The process carries on as soon as the reply arrives, which is the information-received message sent when a note is added to the case.",
                ["request-information/doneReplied"] = "The reply was checked and no further chase is needed.",
                ["request-information/doneChased"] =
                    "Three days passed without a reply and the chase task was done, so the process ends.",
                ["enhanced-due-diligence/doneKept"] = "The review concluded that the relationship stays as it is.",
                ["enhanced-due-diligence/doneRestricted"] =
                    "The relationship continues, with restrictions on the account.",
                ["enhanced-due-diligence/doneExit"] = "A supervisor agreed that the relationship should end.",
                ["enhanced-due-diligence/doneDeclined"] =
                    "A supervisor did not agree to exit, so the relationship continues with restrictions.",
                ["triage-new-case/route"] =
                    "Looks the case priority up in the review routing decision table to find which queue should review it.",
                ["triage-new-case/doneSenior"] = "The senior review was done.",
                ["triage-new-case/doneStandard"] = "The standard review was done.",
                ["sanctions-hit-adjudication/doneConfirmed"] =
                    "The match was confirmed by a second person and the case is handed to compliance.",
                ["sanctions-hit-adjudication/doneOverturned"] =
                    "A second person looked again and found it is not a match, so the hit is cleared.",
                ["sanctions-hit-adjudication/doneCleared"] =
                    "The analyst decided the customer is not the sanctioned party, so the hit is cleared.",
                ["sanctions-hit-adjudication/doneMore"] =
                    "The analyst could not decide and asked for more information on the case.",
                ["source-of-funds-request/replied"] =
                    "The process carries on as soon as the customer sends the evidence.",
                ["source-of-funds-request/doneAccepted"] =
                    "The source of funds was explained to the satisfaction of the reviewer.",
                ["source-of-funds-request/doneReferred"] =
                    "The source of funds was not explained, so the case is referred to the reporting officer.",
                ["source-of-funds-request/doneChased"] =
                    "No evidence arrived in time and the customer was chased, so the process ends.",
                ["adverse-media-and-pep-review/doneNothing"] = "The search found nothing adverse.",
                ["adverse-media-and-pep-review/doneNoted"] =
                    "A minor finding was recorded on the case and nothing more is needed.",
                ["adverse-media-and-pep-review/doneContinue"] = "A supervisor approved continuing the relationship.",
                ["adverse-media-and-pep-review/doneDecline"] =
                    "A supervisor decided the relationship should be declined.",
                ["periodic-kyc-refresh/received"] =
                    "The process carries on as soon as the customer sends the documents.",
                ["periodic-kyc-refresh/doneUnchanged"] =
                    "The reviewer confirmed that nothing about the customer has changed.",
                ["periodic-kyc-refresh/doneChanged"] = "The customer details were updated.",
                ["periodic-kyc-refresh/doneRerated"] = "The chosen rating was proposed and waits for a second person.",
                ["periodic-kyc-refresh/doneKept"] = "The supervisor kept the present rating.",
                ["periodic-kyc-refresh/doneByHand"] = "The proposal was refused and was dealt with by hand.",
                ["periodic-kyc-refresh/proposeLowFailed"] = "The proposal was refused, so a person takes it on.",
                ["periodic-kyc-refresh/proposeMediumFailed"] = "The proposal was refused, so a person takes it on.",
                ["periodic-kyc-refresh/proposeHighFailed"] = "The proposal was refused, so a person takes it on.",
                ["periodic-kyc-refresh/doneChased"] =
                    "No documents arrived in time and the customer was chased, so the process ends.",
                ["escalate-on-breach/done"] = "The reviewer found the breach resolved, so nothing more is needed.",
                ["escalate-on-breach/escalated"] = "The reviewer escalated the breach.",
                ["rule-tuning-approval/doneApplied"] = "The tuning was approved and made.",
                ["rule-tuning-approval/doneTrial"] =
                    "The tuning is running in shadow so its effect can be seen before it goes live.",
                ["rule-tuning-approval/doneRejected"] = "The tuning was rejected and nothing changed.",
                ["alert-backlog-escalation/donePicked"] = "An analyst picked the alert up.",
                ["alert-backlog-escalation/doneReassigned"] = "The alert was given to an analyst to work.",
                ["alert-backlog-escalation/doneEscalated"] =
                    "The alert was escalated to the head of fraud because nobody had picked it up.",
                ["case-evidence-snapshot/doneTaken"] = "The evidence snapshot was taken in full.",
                ["case-evidence-snapshot/donePartial"] =
                    "The snapshot was taken without the similar cases because that lookup failed.",
                ["case-evidence-snapshot/doneFailed"] =
                    "The snapshot could not be taken, so an incident is raised for someone to retry.",
                ["decision-review/doneApplied"] = "The request was approved and applied to the case.",
                ["decision-review/doneRejected"] = "The request was rejected and the person who made it was told.",
                ["decision-review/doneExpired"] = "Nobody reviewed the request in seven days, so it expired.",
                ["decision-review/doneFailed"] =
                    "The request could not be settled, so the process stops here and an incident is raised for someone to retry.",
                ["decision-two-reviews/doneApplied"] =
                    "Both reviewers approved and the request was applied to the case.",
                ["decision-two-reviews/doneRejected"] =
                    "A reviewer rejected the request and the person who made it was told.",
                ["decision-two-reviews/doneExpired"] = "Nobody reviewed the request in time, so it expired.",
                ["decision-two-reviews/doneFailed"] =
                    "The request could not be settled, so the process stops here and an incident is raised for someone to retry.",
                ["suspicious-activity-report-filing/doneFiled"] = "The report was filed with the authority.",
                ["suspicious-activity-report-filing/doneNoFile"] =
                    "The decision was not to file, and the reason stays on the case.",
                ["suspicious-activity-report-filing/doneLate"] = "Filing was late, so it was escalated.",
                ["card-fraud-customer-confirmation/doneBlocked"] = "The card was blocked and a dispute was raised.",
                ["card-fraud-customer-confirmation/doneCleared"] = "The cardholder confirmed the payments were theirs.",
                ["card-fraud-customer-confirmation/doneClearedLater"] =
                    "The cardholder confirmed the payments on the second try.",
                ["card-fraud-customer-confirmation/doneEscalated"] =
                    "The cardholder could not be reached, so a supervisor takes over.",
                ["dormant-account-reactivation/doneReactivated"] = "The account was reactivated.",
                ["dormant-account-reactivation/doneDormant"] = "The account stays dormant.",
                ["dormant-account-reactivation/doneUnverified"] =
                    "The customer could not be verified, so the account stays dormant.",
                ["model-change-control/doneApproved"] = "The change was approved and is now in force.",
                ["model-change-control/doneRejected"] = "The change was rejected and stays as it was.",
                ["model-change-control/doneWaiting"] =
                    "Nobody reviewed the change in time, so it is left for ordinary approval.",
                ["model-change-control/doneFailed"] =
                    "The rejection could not be recorded, so the process stops here and an incident is raised for someone to retry.",
                ["case-qa-sampling/donePassed"] = "The case meets the quality standard.",
                ["case-qa-sampling/doneCorrected"] = "The case was corrected.",
                ["case-qa-sampling/doneCoached"] = "The case passed and coaching was recorded for the analyst.",
                ["intake-form-routing/doneUrgent"] = "The urgent review was done.",
                ["intake-form-routing/doneRoutine"] = "The routine review was done.",
                ["chargeback-handling/response"] = "The process carries on as soon as the response arrives.",
                ["chargeback-handling/doneAccepted"] = "The chargeback was accepted without a dispute.",
                ["chargeback-handling/doneWon"] = "The dispute was won.",
                ["chargeback-handling/doneLost"] = "The dispute was lost.",
                ["chargeback-handling/doneSilent"] =
                    "No response came in fourteen days, so the dispute is treated as lost.",
                ["payment-hold-decision/doneApplied"] = "The decision was applied and the payment hold was dealt with.",
                ["payment-hold-decision/doneRejected"] =
                    "The request was rejected and the person who made it was told.",
                ["payment-hold-decision/doneExpired"] = "Nobody reviewed the request in time, so it expired.",
                ["payment-hold-decision/doneFailed"] =
                    "The request could not be settled, so the process stops here and an incident is raised for someone to retry.",
                ["platform-health-review/doneOk"] = "The platform is healthy, so no action is needed.",
                ["platform-health-review/doneAcknowledged"] = "The summary was read and acknowledged.",
                ["platform-health-review/doneFalseAlarm"] = "The summary was read and judged a false alarm.",
                ["platform-health-review/doneEscalated"] = "The review was escalated and engineering was told.",
                ["platform-health-review/doneNotTold"] = "The review was escalated but the email could not be sent."
            }.ToFrozenDictionary(StringComparer.Ordinal);

        public static string? For(string processId, string elementId)
        {
            return notes.GetValueOrDefault($"{processId}/{elementId}");
        }
    }
}