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

using Jube.Service.Process.Library.Models;

namespace Jube.Service.Process.Library
{
    public static class ProcessScenarioCatalogue
    {
        public const string DemonstrationModelName = "Detailed Account Financial Transactions";
        public const string Sentinel = "PRC-SANCTIONS-1";

        public static readonly IReadOnlyList<ProcessScenarioCase> Cases =
        [
            new("PRC-SANCTIONS-1", "Supervisor Review"),
            new("PRC-FUNDS-1", "Supervisor Review"),
            new("PRC-EDD-1", "Supervisor Review"),
            new("PRC-MEDIA-1", "Supervisor Review"),
            new("PRC-KYC-1", "Supervisor Review"),
            new("PRC-SAR-1", "Supervisor Review", RegulatoryDeadline: true),
            new("PRC-CARD-1", "Supervisor Review"),
            new("PRC-CHARGEBACK-1", "Supervisor Review"),
            new("PRC-DORMANT-1", "Supervisor Review"),
            new("PRC-TUNING-1", "Supervisor Review"),
            new("PRC-QA-1", "Supervisor Review"),
            new("PRC-BACKLOG-1", "Supervisor Review"),
            new("PRC-INTAKE-1", "Supervisor Review"),
            new("PRC-SNAPSHOT-1", "Supervisor Review"),
            new("PRC-TRIAGE-1", "Supervisor Review"),
            new("PRC-TWOREVIEW-1", "Restricted"),
            new("PRC-HOLD-1", "Supervisor Review", true),
            new("PRC-HOLD-2", "Supervisor Review", true)
        ];

        public static readonly IReadOnlyList<ProcessScenarioStart> Starts =
        [
            new("PRC-SANCTIONS-1", ProcessScenarioLibrary.SanctionsHitKey, new Dictionary<string, object?>()),
            new("PRC-FUNDS-1", ProcessScenarioLibrary.SourceOfFundsKey, new Dictionary<string, object?>()),
            new("PRC-MEDIA-1", ProcessScenarioLibrary.AdverseMediaKey, new Dictionary<string, object?>()),
            new("PRC-SAR-1", ProcessScenarioLibrary.SuspiciousActivityReportKey, new Dictionary<string, object?>()),
            new("PRC-CARD-1", ProcessScenarioLibrary.CardFraudKey, new Dictionary<string, object?>()),
            new("PRC-QA-1", ProcessScenarioLibrary.CaseQaSamplingKey, new Dictionary<string, object?>()),
            new("PRC-BACKLOG-1", ProcessScenarioLibrary.AlertBacklogKey, new Dictionary<string, object?>()),
            new("PRC-SNAPSHOT-1", ProcessScenarioLibrary.EvidenceSnapshotKey, new Dictionary<string, object?>()),
            new("PRC-TRIAGE-1", ProcessLibrary.TriageNewCaseKey, new Dictionary<string, object?> { ["priority"] = 5L })
        ];

        public static readonly IReadOnlyList<ProcessScenario> All =
        [
            new("four-eyes-close", "Four eyes close",
                "A second person must approve a close before it is applied, and a rejection leaves the case open.",
                [ProcessLibrary.DecisionReviewKey], "PRC-CLOSE-1", ["PRC-CLOSE-1", "PRC-CLOSE-2"],
                ["Administrator", "Reviewer"]),
            new("reopen-review", "Reopen review", "Reopening a closed case is a request that a second person approves.",
                [ProcessLibrary.DecisionReviewKey], "PRC-REOPEN-1", ["PRC-REOPEN-1", "PRC-REOPEN-2"],
                ["Administrator", "Reviewer"]),
            new("request-information-reply", "Request information and wait for the reply",
                "A task asks, a case note wakes the process, and a reviewer decides whether the reply answers.",
                [ProcessLibrary.RequestInformationKey], "PRC-CLOSE-3", ["PRC-CLOSE-3"], ["Administrator"]),
            new("breach-escalation", "Breach escalation",
                "A checklist breach becomes a task with a due time and an overdue badge.",
                [ProcessLibrary.EscalateOnBreachKey], "PRC-CLOSE-4", ["PRC-CLOSE-4"], ["Administrator"]),
            new("two-reviews-then-decide", "Two reviews then decide",
                "A binding with two reviewers needed makes two different people approve before a status move is applied.",
                [ProcessLibrary.DecisionTwoReviewsKey], "PRC-TWOREVIEW-1", ["PRC-TWOREVIEW-1"],
                ["Supervisor", "Administrator", "Reviewer"]),
            new("model-change-approval", "A model change approved by a process",
                "A change to a model is approved through a process in the Models page.",
                [ProcessLibrary.ApprovalReviewKey], DemonstrationModelName, [], ["Administrator", "Reviewer"]),
            new("triage-with-a-decision-table", "Triage with a decision table",
                "A decision table routes a new case to a senior or standard review by priority.",
                [ProcessLibrary.TriageNewCaseKey, ProcessLibrary.ReviewRoutingKey], "PRC-TRIAGE-1", ["PRC-TRIAGE-1"],
                ["Administrator"]),
            new("offered-processes-per-status", "Offered processes per status",
                "A status offers only the processes a designer chose, with a default for the workflow.",
                [ProcessLibrary.RequestInformationKey, ProcessLibrary.EscalateOnBreachKey], "PRC-CLOSE-2",
                ["PRC-CLOSE-2"], ["Administrator"]),
            new("platform-health-review", "Platform health review",
                "A process asks an Ask Jooby agent for a verdict and routes on it.",
                [ProcessLibrary.PlatformHealthReviewKey], "PRC-CLOSE-2", ["PRC-CLOSE-2"], ["Administrator"]),
            new("supervisor-view", "The supervisor's view of every process",
                "The Process instances page filters running, overdue, finished and failed work.",
                [ProcessScenarioLibrary.AlertBacklogKey, ProcessScenarioLibrary.EvidenceSnapshotKey], "PRC-BACKLOG-1",
                ["PRC-BACKLOG-1", "PRC-SNAPSHOT-1"], ["Supervisor"]),
            new("sanctions-hit-adjudication", "Sanctions hit adjudication",
                "An adjudicator decides a hit and a second person confirms any match.",
                [ProcessScenarioLibrary.SanctionsHitKey], "PRC-SANCTIONS-1", ["PRC-SANCTIONS-1"],
                ["Analyst", "Supervisor"]),
            new("source-of-funds-request", "Source of funds request",
                "Ask, wait for a reply that a case note delivers, and assess the evidence.",
                [ProcessScenarioLibrary.SourceOfFundsKey], "PRC-FUNDS-1", ["PRC-FUNDS-1"], ["Analyst", "Supervisor"]),
            new("enhanced-due-diligence", "Enhanced due diligence",
                "Collect evidence, assess the risk and get senior sign-off before an exit.",
                [ProcessScenarioLibrary.EnhancedDueDiligenceKey], "PRC-EDD-1", ["PRC-EDD-1"],
                ["Analyst", "Supervisor", "Administrator"]),
            new("adverse-media-and-pep-review", "Adverse media and PEP review",
                "A finding is assessed and a serious one needs senior approval.",
                [ProcessScenarioLibrary.AdverseMediaKey], "PRC-MEDIA-1", ["PRC-MEDIA-1"], ["Analyst", "Supervisor"]),
            new("periodic-kyc-refresh", "Periodic KYC refresh",
                "Request documents, wait or chase, update the profile and re-rate if the risk moved.",
                [ProcessScenarioLibrary.PeriodicKycKey], "PRC-KYC-1", ["PRC-KYC-1"], ["Analyst", "Supervisor"]),
            new("suspicious-activity-report-filing", "Suspicious activity report filing",
                "Draft, approve by a second person and file, with a timer that escalates a late filing.",
                [ProcessScenarioLibrary.SuspiciousActivityReportKey], "PRC-SAR-1", ["PRC-SAR-1"],
                ["Analyst", "Supervisor"]),
            new("card-fraud-customer-confirmation", "Card fraud confirmation with the customer",
                "A call decides between clearing, blocking and trying again after a timer.",
                [ProcessScenarioLibrary.CardFraudKey], "PRC-CARD-1", ["PRC-CARD-1"], ["Analyst"]),
            new("chargeback-handling", "Chargeback handling",
                "Accept or dispute, gather evidence, wait for the scheme and decide.",
                [ProcessScenarioLibrary.ChargebackKey], "PRC-CHARGEBACK-1", ["PRC-CHARGEBACK-1"],
                ["Analyst", "Supervisor"]),
            new("dormant-account-reactivation", "Dormant account reactivation",
                "Identity is verified and a different person approves reactivation.",
                [ProcessScenarioLibrary.DormantAccountKey], "PRC-DORMANT-1", ["PRC-DORMANT-1"],
                ["Analyst", "Supervisor"]),
            new("model-change-control", "Model change control",
                "Two reviewers, a technical review then a risk sign-off, for a change to a model.",
                [ProcessScenarioLibrary.ModelChangeControlKey], DemonstrationModelName, [],
                ["Administrator", "Reviewer"]),
            new("rule-tuning-approval", "Rule tuning approval",
                "Evidence is recorded and a different person approves, trials or rejects a rule change.",
                [ProcessScenarioLibrary.RuleTuningKey], "PRC-TUNING-1", ["PRC-TUNING-1"], ["Analyst", "Supervisor"]),
            new("case-qa-sampling", "Case QA sampling",
                "A sampled case is scored and failures are corrected or coached.",
                [ProcessScenarioLibrary.CaseQaSamplingKey], "PRC-QA-1", ["PRC-QA-1"], ["Supervisor", "Analyst"]),
            new("alert-backlog-escalation", "Alert backlog escalation",
                "An unclaimed alert becomes overdue and goes to a supervisor.",
                [ProcessScenarioLibrary.AlertBacklogKey], "PRC-BACKLOG-1", ["PRC-BACKLOG-1"],
                ["Analyst", "Supervisor"]),
            new("payment-hold-decision", "Payment hold release or refusal",
                "Two different people review a request to release or refuse a held payment.",
                [ProcessScenarioLibrary.PaymentHoldKey], "PRC-HOLD-1", ["PRC-HOLD-1", "PRC-HOLD-2"],
                ["Supervisor", "Administrator", "Reviewer"]),
            new("intake-form-routing", "Form collects then routes",
                "A case form's answers become variables that a gateway routes on.",
                [ProcessScenarioLibrary.IntakeFormKey], "PRC-INTAKE-1", ["PRC-INTAKE-1"], ["Analyst", "Supervisor"]),
            new("case-evidence-snapshot", "Automatic evidence snapshot",
                "A process with no person in it that reads two tools and finishes by itself.",
                [ProcessScenarioLibrary.EvidenceSnapshotKey], "PRC-SNAPSHOT-1", ["PRC-SNAPSHOT-1"], ["Administrator"]),
            new("language-model-case-summary", "A case summary from the language model",
                "One direct request to the language model, with tokens, a JSON answer to route on and an error path.",
                [ProcessScenarioLibrary.LanguageModelSummaryKey], "PRC-SNAPSHOT-1", ["PRC-SNAPSHOT-1"],
                ["Administrator"])
        ];

        public static IReadOnlyList<string> LibraryKeys { get; } =
        [
            ProcessScenarioLibrary.SanctionsHitKey,
            ProcessScenarioLibrary.SourceOfFundsKey,
            ProcessScenarioLibrary.EnhancedDueDiligenceKey,
            ProcessScenarioLibrary.AdverseMediaKey,
            ProcessScenarioLibrary.PeriodicKycKey,
            ProcessScenarioLibrary.SuspiciousActivityReportKey,
            ProcessScenarioLibrary.CardFraudKey,
            ProcessScenarioLibrary.ChargebackKey,
            ProcessScenarioLibrary.DormantAccountKey,
            ProcessScenarioLibrary.RuleTuningKey,
            ProcessScenarioLibrary.CaseQaSamplingKey,
            ProcessScenarioLibrary.AlertBacklogKey,
            ProcessScenarioLibrary.IntakeFormKey,
            ProcessScenarioLibrary.EvidenceSnapshotKey,
            ProcessScenarioLibrary.PaymentHoldKey,
            ProcessScenarioLibrary.ModelChangeControlKey,
            ProcessScenarioLibrary.LanguageModelSummaryKey
        ];
    }
}