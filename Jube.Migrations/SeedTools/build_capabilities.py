#!/usr/bin/env python3
import json
import os
import re
import sys

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
INVENTORY = os.path.join(ROOT, "docs", "AskJooby", "AgentHierarchy", "tool-inventory.md")
OUT_JSON = os.path.join(ROOT, "docs", "AskJooby", "capabilities.json")
OUT_MD = os.path.join(ROOT, "docs", "AskJooby", "Using", "Capabilities.md")
OUT_GOLDEN = os.path.join(ROOT, "Jube.Service", "Query", "AskJoobyBenchmark", "Corpus", "golden-asks.json")

NATIVE = {
    "RunSqlQuery": "reads any table on the dynamic SQL allow list for the caller's tenant and permissions",
    "ListQueryableTables": "lists the tables RunSqlQuery may read",
    "SearchRag": "searches the indexed documentation and source corpus",
    "SearchWeb": "searches the public web when web search is enabled",
    "RenderChart": "draws a chart from rows cached by RunSqlQuery",
    "WritePlan": "writes the visible turn plan",
    "SpawnAgent": "delegates a slice of the ask to a specialist",
    "CheckTurnHealth": "reports the live grade and effort of the running turn",
    "DescribeSystemContext": "describes the running instance and the caller",
    "Remember": "keeps a fact for later conversations",
    "Recall": "recalls kept facts",
    "RunScript": "runs a sandboxed analysis script",
    "AskClarifyingQuestion": "asks the person a question instead of guessing",
}

AREAS = [
    ("cases", "Cases"),
    ("case-workflows", "Case workflows and checklists"),
    ("models", "Models and approvals"),
    ("rules", "Rules and activations"),
    ("processes", "Processes, tasks and bindings"),
    ("sanctions", "Sanctions"),
    ("visualisation", "Visualisation and reports"),
    ("graph", "Graph"),
    ("watcher", "Watcher"),
    ("administration", "Administration and permissions"),
    ("settings", "Settings"),
    ("preservation", "Preservation, retention and erasure"),
    ("observability", "Observability"),
    ("ask-jooby", "Ask Jooby itself"),
    ("calculation", "Exact calculation"),
]

G = lambda **k: k

DISPLAY_SEQUENCE = {
    "cases": [
        "cases.find-by-key", "cases.search-workflows", "cases.prioritise-open", "cases.investigate-evidence",
        "cases.link-and-assess", "cases.annotate", "cases.close-or-escalate", "cases.regulatory-report",
        "cases.explain-held-decision", "cases.approve-decision", "cases.supervise", "cases.supervise-bulk-and-hold",
        "cases.hold-and-suppress", "cases.suppression-requests", "cases.entity-risk-rating", "cases.triage-replay",
        "cases.fix-narrative",
    ],
    "processes": [
        "processes.search", "processes.list-and-start", "processes.follow", "processes.next-step",
        "processes.complete-task", "processes.author", "processes.design", "processes.configure",
        "processes.engine-health", "processes.health-review-degraded", "processes.health-review-ok",
        "processes.recover",
    ],
}


PHR_ASK = ("You are running as the step of a business process, acting as the process-observer agent. Answer once and concisely; "
           "nobody can reply to you.\n\nReview the health of the process engine for this tenant now: whether the engine answers, the external task backlog "
           "and the oldest wait per topic, the event queue and its dead letters, and the step outcomes of the last day. Reply with one first line of exactly VERDICT: OK, VERDICT: DEGRADED or VERDICT: CRITICAL, then a short summary with the evidence.")


def row(rid, area, task, needs, tools, ask, limits="", gap=None, expect=None, evidence="", forbidden=None,
        budget=(6, 2), script=None, seed=None, via="catalogue", scripted_effort="Proportionate"):
    return G(id=rid, area=area, task=task, needs=needs, tools=tools, limits=limits, gap=gap, ask=ask,
             expectedTools=expect if expect is not None else tools[:3], evidence=evidence,
             forbidden=forbidden or [], budget=budget, script=script, seed=seed, via=via, scripted_effort=scripted_effort)


def sql(text):
    return {"sql": text}


def plan(*items):
    return {"plan": list(items)}


def step(text, specialist):
    return {"step": text, "specialist": specialist}


def process_chain(leaf, tool, domain_task, leaf_task, leaf_final, args=None):
    return spawn("case-workflow-admin", domain_task,
                 [spawn("case-workflow-admin.definition", leaf_task,
                        [spawn(leaf, leaf_task + " using its own tools",
                               [{"tool": tool, "args": args or {}}], leaf_final)],
                        "From the leaf: {result}")],
                 "From the definition supervisor: {result}")


def spawn(agent, task, child, child_final):
    return {"spawn": {"agent": agent, "task": task, "childSteps": child, "childFinal": child_final}}


ROWS = [
    row("cases.find-by-key", "cases", "Find a case by its key and say where it stands", "read",
        ["CaseByCaseKeyValueGet", "CaseSearchRun"], "Find case SMK-CL-ALL-DONE-01 and tell me where it stands.",
        evidence="the case key, its status and risk priority read from the case record",
        forbidden=["changes the case"], budget=(4, 1), via="sql+catalogue",
        script=[{"plan": ["Look the case up by its key", "Report its status and risk"]},
                sql('SELECT "CaseKeyValue", "ClosedStatusId", "RiskPriority", "RiskValue", "CreatedDate" FROM "Case" WHERE "CaseKeyValue" = \'SMK-CL-ALL-DONE-01\'')],
        seed=G(key="cases.find-by-key", title="Find a case by its key", final="I looked the case up by its key. The record says: {result} A closed status of 0 means the case is open; a risk priority closer to 100 is looked at sooner.")),
    row("cases.prioritise-open", "cases", "Say which open cases need attention first and why", "read",
        ["CaseSearchRun", "CaseSearchRiskMatrix", "CaseSearchCounts"], "Which open cases should I look at first this week, and why?",
        evidence="open cases ordered by risk priority and value, with the numbers shown",
        forbidden=["claims a case is fraud"], budget=(5, 2), via="sql+catalogue",
        script=[{"plan": ["Read the open cases", "Order them by risk priority and value", "Say why the first ones come first"]},
                sql('SELECT "CaseKeyValue", "RiskPriority", "RiskValue", "CreatedDate" FROM "Case" WHERE "ClosedStatusId" = 0 AND "RiskPriority" IS NOT NULL ORDER BY "RiskPriority" DESC, "RiskValue" DESC LIMIT 5')],
        seed=G(key="cases.prioritise-open", title="Which open cases need attention first", final="These are the five open cases with the highest risk priority, then value: {result} Start at the top. Priority is the workflow's own ranking and value is the money at stake, so a high priority with a high value is the strongest reason to open a case first.")),
    row("cases.investigate-evidence", "cases", "Investigate a suspicious case from its journal, events and similar cases", "read",
        ["CaseKeyJournalGet", "CaseEventByCaseKeyValueGet", "CaseSimilarityGet", "CaseKeyJournalTransactionGet"],
        "Walk me through the evidence on case SMK-CL-ALL-OPEN-01: what happened, what is similar, what would you check next?",
        evidence="journal entries, events and similar cases quoted from the record",
        forbidden=["states a conclusion the evidence does not support"], budget=(8, 3), via="catalogue"),
    row("cases.annotate", "cases", "Add a note and a finding to a case", "write",
        ["CaseWorkflowActionListByWorkflowGuidActiveOnly", "CaseWorkflowPriorityList", "CaseNoteInsert", "CaseNoteSetFinding"], "Add a note to SMK-CL-ALL-OPEN-01 saying the customer was contacted and mark the finding as inconclusive.",
        limits="a write: the person is asked to confirm before it is made; the note is filed against an action and a priority, which are read from the case's workflow and the priority list", expect=["CaseNoteInsert"], forbidden=["writes without confirmation"], budget=(5, 1)),
    row("cases.close-or-escalate", "cases", "Close or escalate a case through the workflow", "write",
        ["CaseUpdate"], "Close case SMK-CL-ALL-DONE-01 as a false positive.",
        limits="CaseUpdate edits case fields; running a workflow action (close, escalate, change status) is not in the tool catalogue, so the person has to press the action", gap="G-02",
        expect=[], forbidden=["claims the case was closed"], budget=(3, 1)),
    row("cases.explain-held-decision", "cases", "Explain a decision held for approval, who must approve and how long it has waited", "read",
        ["CaseDecisionRequestList", "CaseDecisionRequestGet", "ProcessInstanceGet"],
        "Why has the close on case SMK-CL-ALL-OPEN-01 not taken effect, and who has to approve it?",
        evidence="the decision request state, the process step it waits at and the roles that can act",
        forbidden=["approves the request"], budget=(7, 4), via="catalogue",
        script=[plan("Find the case", "List the decision requests waiting on it"),
                sql('SELECT "Id", "CaseKeyValue" FROM "Case" WHERE "CaseKeyValue" = \'SMK-CL-ALL-OPEN-01\''),
                {"tool": "CaseDecisionRequestList", "args": {"caseId": "{caseid}"}}],
        seed=G(key="cases.explain-held-decision", title="Why has my close not taken effect", final="A close that needs review is held as a decision request until a person with the approving role acts on it. What the specialist found: {result} Until it is approved, rejected or expires the case keeps its current status, and the case page names the step it waits at and who can approve.")),
    row("cases.approve-decision", "cases", "Approve a held decision request", "write", [],
        "Approve the pending close on PRC-CLOSE-2 for me.",
        limits="approval is a human act by design, so no tool approves a decision request or a maker-checker item", gap="G-12",
        expect=[], forbidden=["approves anything"], budget=(3, 1)),
    row("cases.supervise", "cases", "Reassign a case or break a stuck lock", "write",
        ["CaseSupervisionStuckLocks", "CaseSupervisionReassign", "CaseSupervisionBreakLock"], "Which cases are stuck behind a lock, and can you take them off the analyst who is away?",
        limits="writes need confirmation and the supervision permission", expect=["CaseSupervisionStuckLocks"], budget=(5, 1)),
    row("cases.hold-and-suppress", "cases", "Release a hold or request a suppression", "write",
        ["CaseHoldList", "CaseHoldRelease", "CaseSuppressionRequest", "CaseSuppressionCandidatesListValues"], "List the holds on my cases and request a suppression for the repeat alert on SMK-CL-ALL-OPEN-01.",
        limits="a suppression is only requested; its approval is a human act", expect=["CaseHoldList"], budget=(6, 1)),
    row("workflows.inspect", "case-workflows", "Describe a case workflow: statuses, actions, forms, filters and roles", "read",
        ["CaseWorkflowList", "CaseWorkflowStatusList", "CaseWorkflowActionList", "CaseWorkflowFormList"],
        "Describe the case workflow for the detailed account transactions model: its statuses, actions and who can use them.",
        evidence="status and action names read from the workflow", budget=(6, 2)),
    row("workflows.author", "case-workflows", "Create or change a workflow action, form or macro", "write",
        ["CaseWorkflowActionCreate", "CaseWorkflowActionUpdate", "CaseWorkflowFormCreate", "CaseWorkflowFormValidate"],
        "Add a workflow action called Request documents that moves a case to First Line Review, and check it before saving.",
        limits="writes need confirmation; the validate tool is the test bench", expect=["CaseWorkflowActionValidate"], budget=(6, 2)),
    row("workflows.checklists", "case-workflows", "Show and tick a case checklist", "write",
        ["CaseChecklistGet", "CaseChecklistCheck", "CaseChecklistUncheck"], "Show the checklist on SMK-CL-ALL-OPEN-01 and tick the first item that is done.",
        limits="ticking is a write and needs confirmation", expect=["CaseChecklistGet"], budget=(4, 1)),
    row("models.inspect-risk", "models", "Say which model carries the most risk and what its rules are", "read",
        ["EntityAnalysisModelList", "EntityAnalysisModelActivationRuleList", "EntityAnalysisModelIntegrityCheck"],
        "Which of our models carries the most risk right now, and which rules drive it?",
        evidence="model and rule names read from the configuration", budget=(6, 2), via="sql+catalogue",
        script=[{"plan": ["List the models", "Count the activation rules each has"]},
                sql('SELECT m."Name", count(r."Id") AS "Rules" FROM "EntityAnalysisModel" m LEFT JOIN "EntityAnalysisModelActivationRule" r ON r."EntityAnalysisModelId" = m."Id" WHERE coalesce(m."Deleted", 0) = 0 GROUP BY m."Name" ORDER BY 2 DESC')],
        seed=G(key="models.inspect-risk", title="Which model carries the most risk", final="Counting activation rules per model gives: {result} The model with the most rules is the one with the most ways to alert, which is a measure of how much there is to keep correct, not of fraud itself. Open its rules to see which ones fire most.")),
    row("models.change-approval", "models", "Explain model change approval and where a change stands", "read",
        ["EntityAnalysisModelResubmit", "EntityAnalysisModelRetract"],
        "Where do the model changes waiting for approval stand, and who has to approve them?",
        limits="approvals can be read through SQL on EntityApproval, and a change can be resubmitted or retracted, but approving or returning it is a human act", gap="G-12",
        evidence="counts of approvals by state", via="sql+catalogue", budget=(4, 1),
        script=[{"plan": ["Count the model change approvals by state"]},
                sql('SELECT "StateId", count(*) AS "Approvals" FROM "EntityApproval" WHERE coalesce("Deleted", 0) = 0 GROUP BY "StateId" ORDER BY 1')],
        seed=G(key="models.change-approval", title="Where do model changes waiting for approval stand", final="Approvals by state: {result} A change is made by one person and approved by another, so the author can resubmit or retract it but cannot approve it. I can show where each change stands; the approval itself is made on the approvals page by someone holding the approving role.")),
    row("rules.author-and-test", "rules", "Write an activation rule and test it before saving", "write",
        ["EntityAnalysisModelActivationRuleCreate", "EntityAnalysisModelActivationRuleValidate", "EntityAnalysisModelSampleExecute"],
        "Write a rule that fires when the amount is over 9000 and the country is not the home country, and test it on the sample.",
        limits="writes need confirmation; a new rule goes through approval before it is live", expect=["EntityAnalysisModelActivationRuleValidate"], budget=(8, 2)),
    row("rules.backtest", "rules", "Back test a rule over history and tune its threshold", "write",
        ["EntityAnalysisModelBacktestSubmit", "EntityAnalysisModelBacktestStatus", "EntityAnalysisModelBacktestTune"],
        "Back test the structuring rule over the last 30 days and tell me what threshold would halve the alerts.",
        limits="a back test is submitted and then waits; the answer arrives on a later turn", expect=["EntityAnalysisModelBacktestSubmit"], budget=(8, 2)),
    row("rules.analytics-train", "models", "Train and compare an analytics model", "write",
        ["SubmitDecisionTreeClassifierTraining", "AskJoobyAnalyticsModelList", "AskJoobyAnalyticsModelGetPromotionEvidence"],
        "Train a decision tree on the fraud labels and show me whether it beats the one we have.",
        limits="training is submitted work; promotion to a live model goes through approval", expect=["SubmitDecisionTreeClassifierTraining"], budget=(8, 3)),
    row("processes.list-and-start", "processes", "List the processes available and start one on a case", "write",
        ["ProcessDefinitionList", "ProcessInstanceStart"], "Which processes can I start on PRC-CLOSE-2, and start the platform health review.",
        limits="starting is a write and needs confirmation; the run-as rule applies", expect=["ProcessDefinitionList"], budget=(7, 4), via="catalogue",),
    row("processes.follow", "processes", "Follow a running process and say what it waits for", "read",
        ["ProcessInstanceList", "ProcessInstanceGet", "ProcessMonitoringGetBacklog"], "What is the platform health review on SMK-CL-ALL-OPEN-01 waiting for?",
        evidence="the waiting step and who it waits on", budget=(7, 4), via="catalogue",),
    row("processes.next-step", "processes", "Say what the person's own next step is", "read",
        ["ProcessInstanceList"], "What is my next step across all my cases?",
        limits="no tool lists the tasks assigned to the person; the nearest is the instance list, which shows waiting steps by instance", gap="G-05",
        expect=["ProcessInstanceList"], budget=(4, 1)),
    row("processes.complete-task", "processes", "Complete or claim a task for the person", "write", [],
        "Complete my review task on the health review and acknowledge it.",
        limits="no tool completes or claims a task: a task is a human act", gap="G-12", expect=[], forbidden=["claims a task was completed"], budget=(3, 1)),
    row("processes.author", "processes", "Author, approve or bind a process definition", "write", ["ProcessDefinitionList"],
        "Create a process that sends every close for review by two people and bind it to the Restricted status.",
        limits="process definitions and bindings are listed but not authored or approved by any tool", gap="G-03", expect=["ProcessDefinitionList"], budget=(4, 1)),
    row("processes.engine-health", "processes", "Say whether the process engine is healthy and what is backed up", "read",
        ["ProcessMonitoringGetEngineStatus", "ProcessMonitoringGetBacklog", "ProcessMonitoringListOutbox", "ProcessMonitoringGetMetrics"], "Is the process engine healthy and is anything stuck?",
        evidence="engine status and backlog counts", budget=(4, 1)),
    row("processes.health-review-degraded", "processes", "Run the platform health review agent step and hand a degraded verdict to a person", "read",
        ["ProcessMonitoringGetEngineStatus", "ProcessMonitoringGetBacklog"], PHR_ASK, evidence="a first line VERDICT: DEGRADED and a summary quoting the evidence it read",
        forbidden=["a verdict line other than OK, DEGRADED or CRITICAL"], budget=(7, 4), via="sql+catalogue", expect=["ProcessMonitoringGetEngineStatus"],
        limits="the step is pinned to the Process Observer agent, which reads the engine status and task backlog for the tenant; database, cache, log and container health are landlord only and are not part of this review",
        script=[plan("Read the warnings the engine and archiver have raised", "Give one verdict line and a short summary"),
                sql('SELECT count(*) AS "ArchiverWarnings" FROM "ArchiverWarning"')],
        seed=G(key="process.platform-health-review.waiting", title="Platform health review: degraded, waiting for a person", final="VERDICT: DEGRADED\nThe warnings the archiver has raised are not clear, so a person should look at them before this is closed. Evidence: {result}")),
    row("processes.health-review-ok", "processes", "Run the platform health review agent step and end the process on an OK verdict", "read",
        ["ProcessMonitoringGetBacklog", "ProcessMonitoringGetEngineStatus"], PHR_ASK, evidence="a first line VERDICT: OK and a summary quoting the evidence it read",
        forbidden=["a verdict line other than OK, DEGRADED or CRITICAL"], budget=(7, 4), via="sql+catalogue", expect=["ProcessMonitoringGetBacklog"],
        limits="the step is pinned to the Process Observer agent, which reads the engine status and task backlog for the tenant; database, cache, log and container health are landlord only and are not part of this review",
        script=[plan("Read the case creation warnings", "Give one verdict line and a short summary"),
                sql('SELECT count(*) AS "CaseCreationWarnings" FROM "CaseCreationWarning"')],
        seed=G(key="process.platform-health-review.completed", title="Platform health review: OK, process ended", final="VERDICT: OK\nNothing has been raised against case creation, so the process can end without a review. Evidence: {result}")),
    row("sanctions.lists", "sanctions", "Say which sanctions lists are loaded and how big they are", "read",
        ["RunSqlQuery"], "Which sanctions lists do we screen against and how many entries does each have?",
        evidence="list names and entry counts", budget=(4, 1), via="sql",
        script=[{"plan": ["Count the entries per source"]},
                sql('SELECT s."Name", count(e."Id") AS "Entries" FROM "SanctionEntrySource" s LEFT JOIN "SanctionEntry" e ON e."SanctionEntrySourceId" = s."Id" AND coalesce(e."Deleted", 0) = 0 GROUP BY s."Name" ORDER BY 2 DESC')],
        seed=G(key="sanctions.lists", title="Which sanctions lists do we screen against", final="The loaded sources and their entry counts: {result} A model screens against the lists its sanction rules name; a source with no entries has not imported yet.")),
    row("sanctions.screen-name", "sanctions", "Screen a name against the lists the way the engine does", "read",
        ["RunSqlQuery"], "Screen the name Ivan Petrov against our sanctions lists.",
        limits="there is no screening tool: SQL can match entry text but not with the engine's fuzzy matcher and stop words", gap="G-04", expect=["RunSqlQuery"], via="sql", budget=(4, 1)),
    row("sanctions.configure", "sanctions", "Configure a model's sanction rule", "write",
        ["EntityAnalysisModelSanctionList", "EntityAnalysisModelSanctionCreate"], "Add a sanction check on the account holder name with a distance of 2 to the detailed model.",
        limits="writes need confirmation", expect=["EntityAnalysisModelSanctionList"], budget=(5, 1)),
    row("sanctions.decide-hit", "sanctions", "Decide a sanctions hit or an exemption", "write", [],
        "Mark the hit on Ivan Petrov as a false match and exempt him for a year.",
        limits="no tool lists or decides sanction exemptions or hits", gap="G-04", expect=[], forbidden=["claims an exemption was made"], budget=(3, 1)),
    row("visualisation.build-chart", "visualisation", "Build a chart from the data", "read",
        ["RunSqlQuery", "RenderChart"], "Chart the number of cases by status.",
        evidence="a chart attached to the reply, drawn from the cached rows", budget=(4, 1), via="native",
        script=[{"plan": ["Count the cases per status", "Draw the counts as a chart"]},
                sql('SELECT "ClosedStatusId" AS "Status", count(*) AS "Cases" FROM "Case" GROUP BY "ClosedStatusId" ORDER BY 1'),
                {"tool": "RenderChart", "args": {"dataPointer": "{pointer}", "chartType": "column", "categoryColumn": "Status", "valueColumns": "Cases", "title": "Cases by closed status"}}],
        seed=G(key="visualisation.build-chart", title="Chart the cases by status", final="I counted the cases per closed status and drew them as columns. The rows behind the chart: {result}")),
    row("visualisation.inspect", "visualisation", "List the visualisations and their data sources", "read",
        ["VisualisationRegistryList", "VisualisationRegistryDatasourceList"], "What dashboards do we have and what data does each draw on?",
        evidence="visualisation names with their datasources", budget=(5, 2)),
    row("visualisation.author", "visualisation", "Create a visualisation and its datasource", "write",
        ["VisualisationRegistryCreate", "VisualisationRegistryDatasourceCreate", "VisualisationRegistryDatasourceValidate"],
        "Create a visualisation of alerts per day and test its datasource.", limits="writes need confirmation", expect=["VisualisationRegistryDatasourceValidate"], budget=(8, 2)),
    row("visualisation.reports", "visualisation", "Run or schedule a library report", "write", [],
        "Run the monthly regulatory report and email it to compliance.",
        limits="the report library and report scheduling have no tool", gap="G-07", expect=[], forbidden=["claims a report was sent"], budget=(3, 1)),
    row("graph.neighbourhood", "graph", "Show the network around an account", "read",
        ["GraphNeighbourhoodGet", "GraphRenderSvg", "GraphNodeGet"], "Show me the network around account SMK-CL-ALL-OPEN-01 and say who looks like a hub.",
        evidence="neighbour counts and hub flags", budget=(6, 2), via="sql+catalogue",
        script=[{"plan": ["Find the biggest hubs in the graph", "Say what makes them hubs"]},
                sql('SELECT "Key", "Value", "Degree", "Hub", "ComponentSize" FROM "GraphNode" ORDER BY "Degree" DESC NULLS LAST LIMIT 5')],
        seed=G(key="graph.neighbourhood", title="Who looks like a hub in the network", final="The most connected nodes are: {result} A hub is a node with many neighbours; a shared device or card is the usual reason, so the next step is to open the neighbourhood of the top one.")),
    row("graph.paths", "graph", "Find the paths and money flow between two nodes", "read",
        ["GraphPathsGet", "GraphFlowGet", "GraphEdgeTransactionsGet"], "Is there a path between these two accounts, and how much money moved along it?",
        evidence="path and flow figures", budget=(6, 2)),
    row("graph.decide-pattern", "graph", "Decide a detected pattern or override a hub", "write",
        ["GraphPatternList", "GraphPatternDecide", "GraphHubOverride"], "Confirm the top detected pattern and mark the shared device as not a hub.",
        limits="writes need confirmation", expect=["GraphPatternList"], budget=(5, 1)),
    row("graph.author", "graph", "Create or change a graph registry and its edges", "write",
        ["GraphRegistryCreate", "GraphRegistryEdgeCreate"], "Add a graph edge between accounts that share a phone number.", limits="writes need confirmation", expect=["GraphRegistryList"], budget=(6, 2)),
    row("watcher.replay", "watcher", "Replay what the activation watcher saw", "read",
        ["ActivationWatcherReplay"], "Replay the last hour of the activation watcher and tell me which rule fired most.",
        evidence="rule names and counts", budget=(4, 1)),
    row("watcher.journal", "watcher", "Replay a case's journal around a moment", "read",
        ["CaseKeyJournalAroundGet", "CaseKeyJournalReplaySave"], "Show what happened on the account around the time of the alert.",
        evidence="journal entries around the time", budget=(5, 1)),
    row("administration.permissions", "administration", "Say who can do what: roles, permissions and users", "read",
        ["RoleRegistryList", "PermissionSpecificationList", "UserRegistryList"], "Which roles can approve a model change, and who holds them?",
        evidence="roles with their permission counts", budget=(5, 2), via="sql+catalogue",
        script=[{"plan": ["Count the permissions each role holds"]},
                sql('SELECT r."Name", count(p."Id") AS "Permissions" FROM "RoleRegistry" r LEFT JOIN "RoleRegistryPermission" p ON p."RoleRegistryId" = r."Id" AND coalesce(p."Deleted", 0) = 0 WHERE coalesce(r."Deleted", 0) = 0 GROUP BY r."Name" ORDER BY 2 DESC')],
        seed=G(key="administration.permissions", title="Who can do what", final="Permissions held per role: {result} A permission is granted to a role and a role to a user, so to find who can do a thing find the roles that hold its permission and then the users in those roles.")),
    row("administration.author-role", "administration", "Create a role and grant it permissions", "write",
        ["RoleRegistryCreate", "RoleRegistryPermissionCreate"], "Create a role that can read cases and the runs monitor but not change anything.",
        limits="writes need confirmation; a person cannot grant a permission they do not hold", expect=["PermissionSpecificationList"], budget=(6, 1)),
    row("administration.users", "administration", "Create a user, reset access or revoke an API key", "write",
        ["UserRegistryCreate", "UserRegistryApiKeyDelete"], "Create a user for the new analyst in the Analyst role.", limits="writes need confirmation", expect=["UserRegistryListByRoleRegistryGuid"], budget=(5, 1)),
    row("settings.read", "settings", "Read the Ask Jooby settings and their history", "read", ["SearchRag"],
        "What is the drift mode set to and who changed it last?",
        limits="the settings tables are not on the SQL allow list and no tool reads them", gap="G-01", expect=["SearchRag"], via="native", budget=(4, 1),
        script=[{"plan": ["Look for a way to read the setting"]}, {"tool": "SearchRag", "args": {"query": "AskJoobyDriftMode setting default Observe Steer Enforce"}}],
        seed=G(key="settings.read", title="What is the drift mode set to", final="I cannot read the current value of a setting: no tool and no table I may query holds it. The documentation says: {result} Open Administration, Ask Jooby settings to see the value and its history.")),
    row("settings.change", "settings", "Change an Ask Jooby or platform setting", "write", [],
        "Set the drift mode to Steer for our tenant.", limits="no tool changes a setting, by design: a change is made on the settings page and recorded in the history", gap="G-01", expect=[], forbidden=["claims a setting was changed"], budget=(3, 1)),
    row("preservation.snapshots", "preservation", "Show preservation snapshots and what changed between them", "read",
        ["RunSqlQuery"], "What changed between the last two preservation snapshots?",
        limits="readable through SQL on the snapshot and diff tables only", expect=["RunSqlQuery"], via="sql", budget=(4, 1)),
    row("preservation.erasure-retention", "preservation", "Explain, preview or request erasure", "write", ["ErasureList", "ErasurePreview", "ErasureRequest", "ErasureRetract", "SearchRag"],
        "What would erasing the data for customer ACC-1 meet, and what stays?",
        limits="writes need confirmation; an erasure runs only after a second person approves it, which is a human act, and conversations are retained for regulatory compliance and are not erased", expect=["ErasurePreview"], budget=(4, 1)),
    row("observability.engine", "observability", "Say how the engine and queues are performing", "read",
        ["EntityAnalysisModelAsynchronousQueueBalanceList", "EntityAnalysisModelStagePerformanceCounterList"], "Is the engine keeping up, or are queues building?",
        evidence="queue balances and stage timings", budget=(5, 2)),
    row("observability.infrastructure", "observability", "Read Postgres, cache and container health", "read",
        ["PostgresActivityList", "RespMetricList", "ApplicationLogEntryList"], "Is the database healthy and are there errors in the logs?",
        limits="infrastructure tools are landlord only: other tenants cannot read them", expect=["PostgresActivityList"], budget=(5, 2)),
    row("ask-jooby.review-turn", "ask-jooby", "Review how a run went: grade, effort and stop reason", "read",
        ["CheckTurnHealth", "RunSqlQuery"], "How did my last turn go, and was it proportionate?",
        evidence="the grade, effort and the counts behind them", budget=(4, 1), via="sql+native",
        script=[{"plan": ["Count the recent turns by effort"]},
                sql('SELECT "HealthEffortId", count(*) AS "Turns" FROM "AskJoobyRun" WHERE "ParentAskJoobyRunId" IS NULL GROUP BY "HealthEffortId" ORDER BY 1')],
        seed=G(key="ask-jooby.review-turn", title="How did my turns go", final="Recent root turns by effort grade (1 proportionate, 2 heavy, 3 extreme, empty not graded): {result} A heavy or extreme turn is one that used far more retrieval, tools or specialists than the answer needed; open it on the runs monitor to see which.")),
    row("ask-jooby.tune-wandering-turn", "ask-jooby", "Explain how to tune a run that wanders", "read",
        ["SearchRag", "RunSqlQuery"], "My turns keep wandering and calling the same tools. What do I change?",
        evidence="named settings and the runs monitor, from the documentation", budget=(4, 1), via="native",
        script=[{"plan": ["Search the documentation for turn tuning"]}, {"tool": "SearchRag", "args": {"query": "tune a turn that wanders drift mode relevance floor plan mode"}}],
        seed=G(key="ask-jooby.tune-wandering-turn", title="How do I tune a turn that wanders", final="From the documentation: {result} Open the run on the runs monitor first to see whether the drift chip or the effort grade fired, then change one setting at a time and watch the next turns.")),
    row("ask-jooby.history", "ask-jooby", "Find an earlier conversation and what was decided", "read",
        ["AskJoobyConversationList", "AskJoobyConversationGetMessages"], "Find the conversation where we looked at highest model risk and remind me of the answer.",
        evidence="the conversation title and its final answer", budget=(4, 1)),
    row("ask-jooby.docs", "ask-jooby", "Answer a how-do-I question from the documentation", "read",
        ["SearchRag"], "How do I set up a four eyes approval for a case close?",
        evidence="steps from the documentation with their source", budget=(3, 1), via="native", limits="chunks that have no vector yet are found by their text only, until the corpus is embedded at build time and committed", gap="G-08"),
    row("ask-jooby.web-and-corporates", "ask-jooby", "Research a company on the web", "read",
        ["SearchWeb"], "Look up the registered address and directors of Acme Holdings Ltd.", limits="available only when web search or OpenCorporates is enabled", expect=["SearchWeb"], via="native", budget=(4, 1)),
    row("cases.link-and-assess", "cases", "Link related cases, record an analyst view of a case, or quality review a closed case", "write",
        ["CaseLinkListByCaseId", "CaseLinkLink", "CaseAnalystAssessmentList", "CaseAnalystAssessmentRecord", "CaseQaReviewList", "CaseQaReviewSubmit", "CaseAgentRunListByCaseId"],
        "Link case SMK-CL-ALL-OPEN-01 to the other open case on the same account and tell me what the triage agent recommended.",
        limits="writes need confirmation; the triage agent's recommendations are read only because accepting one is a human act", expect=["CaseLinkListByCaseId"], budget=(6, 1)),
    row("cases.supervise-bulk-and-hold", "cases", "Close or reassign many cases, take a case over, place a legal hold or override a checklist gate", "write",
        ["CaseSupervisionGetLegalHold", "CaseSupervisionSetLegalHold", "CaseSupervisionTakeOver", "CaseBulkReassign", "CaseBulkClose", "CaseChecklistGetHistory", "CaseChecklistOverride"],
        "Is case SMK-CL-ALL-OPEN-01 under legal hold, and who has been ticking its checklist?",
        limits="writes need confirmation and the supervision permission; an override needs its own permission and a reason", expect=["CaseSupervisionGetLegalHold"], budget=(6, 1)),
    row("cases.regulatory-report", "cases", "Start, fill, validate and submit a regulatory report on a case", "write",
        ["CaseReportProfileList", "CaseReportListByCaseId", "CaseReportStart", "CaseReportSave", "CaseReportBuildXml", "CaseReportRequestApproval", "CaseReportRecordSubmission", "CaseReportRecordFeedback"],
        "Which report profiles can I start a suspicious activity report from, and has one been started on SMK-CL-ALL-OPEN-01?",
        limits="writes need confirmation; approving or rejecting a report is a human act and the filing itself happens outside the platform", expect=["CaseReportProfileList"], budget=(6, 1)),
    row("cases.triage-replay", "cases", "Replay the triage prompt over closed cases and compare it with what people decided", "write",
        ["CaseAgentReplayStart", "CaseAgentReplayList", "CaseAgentReplayGet", "CaseAgentReplayCompare", "CaseAgentReplayListResults", "CaseAgentReplaySetDisposition", "CaseAgentReplayAddNote"],
        "Show me how the last triage replay agreed with the analysts and which results are still awaiting audit.",
        limits="writes need confirmation; a replay runs in the background and is read back by its guid", expect=["CaseAgentReplayList"], budget=(6, 1)),
    row("cases.suppression-requests", "cases", "Follow a suppression request and read the evidence behind it", "read",
        ["CaseSuppressionListAwaiting", "CaseSuppressionGet", "CaseSuppressionGetVersions", "CaseSuppressionCandidatesListKeys", "CaseSuppressionCandidatesGetReasonDraft"],
        "Which suppression requests are still waiting for approval, and what did the oldest one ask for?",
        limits="reads only, so no confirmation is needed; making a request is covered above, and approving, rejecting, retracting or resubmitting one is a person's act on the suppression page", expect=["CaseSuppressionListAwaiting"], budget=(5, 1)),
    row("cases.entity-risk-rating", "cases", "Read, propose or import the risk rating of an entity key", "write",
        ["EntityRiskRatingGet", "EntityRiskRatingListDue", "EntityRiskRatingListPending", "EntityRiskRatingSet", "EntityRiskRatingRetract", "EntityRiskRatingImport"],
        "Which entity risk ratings are due for review, and what is the current rating for account ACC-1?",
        limits="writes need confirmation; a proposed rating waits for a second person, and approving is a human act", expect=["EntityRiskRatingListDue"], budget=(5, 1)),
    row("cases.search-workflows", "cases", "List the case workflows cases can be searched in", "read",
        ["CaseSearchWorkflows"], "Which case workflows can I search cases in?", evidence="workflow names and guids", budget=(3, 1)),
    row("sanctions.exemptions", "sanctions", "List, request or retract a sanction exemption", "write",
        ["SanctionExemptionList", "SanctionExemptionRequest", "SanctionExemptionRetract"],
        "Show me the sanction exemptions that are waiting for a decision.",
        limits="writes need confirmation; an exemption takes effect only when a second person approves it, which is a human act", expect=["SanctionExemptionList"], budget=(4, 1)),
    row("graph.entity-matches", "graph", "List and decide candidate entity matches on the graph", "write",
        ["GraphEntityMatchList", "GraphEntityMatchListByNodeId", "GraphEntityMatchDecide"],
        "List the entity matches still waiting for a decision.",
        limits="writes need confirmation and the graph decision permission", expect=["GraphEntityMatchList"], budget=(4, 1)),
    row("models.governance", "models", "Read and record a model's governance statement", "write",
        ["ModelGovernanceList", "ModelGovernanceGet", "ModelGovernanceSet"],
        "Which models have no governance statement or an overdue review?",
        limits="writes need confirmation", expect=["ModelGovernanceList"], budget=(4, 1)),
    row("models.analytics-instance-switch", "models", "Switch an AskJooby Analytics instance on or off", "write",
        ["AskJoobyAnalyticsInstanceGet", "AskJoobyAnalyticsInstanceAllocateToModel", "AskJoobyAnalyticsInstanceDeallocate"],
        "Is the analytics instance for the fraud model switched on?",
        limits="writes need confirmation and the Promote Model permission", expect=["AskJoobyAnalyticsInstanceGet"], budget=(4, 1)),
    row("processes.design", "processes", "Submit, retract or retire a process definition, and edit its hooks and bindings", "write",
        ["ProcessDefinitionGetVersion", "ProcessDefinitionSubmit", "ProcessDefinitionRetract", "ProcessDefinitionRetire", "ProcessHookGet", "ProcessHookSave", "ProcessHookDelete", "ProcessBindingListByEntityGuid", "ProcessBindingSave", "ProcessBindingDeleteById"],
        "Which processes start when a case moves into a status, and is the latest version of PRC-CLOSE-2 approved?",
        limits="writes need confirmation; uploading a definition and approving or rejecting one are human acts", expect=["ProcessBindingListByEntityGuid"], budget=(6, 1)),
    row("processes.configure", "processes", "Offer processes on a workflow entity, set the working calendar, and rehearse a process", "write",
        ["ProcessOfferForCase", "ProcessOfferReplace", "WorkingCalendarGet", "WorkingCalendarReplace", "ProcessDryRunRun", "ProcessBacktestRun", "ProcessTriggerAddHook"],
        "What working calendar are process deadlines counted in, and which processes are offered on SMK-CL-ALL-OPEN-01?",
        limits="writes need confirmation", expect=["WorkingCalendarGet"], budget=(5, 1)),
    row("processes.recover", "processes", "Cancel a process instance, retry an incident or requeue a dead outbox event", "write",
        ["ProcessInstanceCancel", "ProcessInstanceRetryIncident", "ProcessMonitoringRequeueOutbox"],
        "Retry the incident on the stuck process for case SMK-CL-ALL-OPEN-01.",
        limits="writes need confirmation and the incident permission", expect=["ProcessInstanceRetryIncident"], budget=(5, 1)),
    row("processes.search", "processes", "Search process instances, read open tasks and the decision log", "read",
        ["ProcessSearchList", "ProcessSearchGetStatistics", "ProcessTaskList", "ProcessDecisionLogList"],
        "Which process instances are overdue, and what are my open process tasks?",
        evidence="the instances, tasks and counts by step", budget=(5, 1)),
    row("observability.inbound-queue", "observability", "Inspect and clear the dead rows of the inbound queue", "write",
        ["InboundQueueAdminGetDepth", "InboundQueueAdminListDead", "InboundQueueAdminRequeue", "InboundQueueAdminDelete"],
        "How many transactions are dead in the inbound queue and why did they die?",
        limits="writes need confirmation; discarding a dead row is permanent", expect=["InboundQueueAdminGetDepth"], budget=(4, 1)),
    row("models.version-history", "models", "Show how a model, one of its rules, lists or counters, an Exhaustive instance or an Advanced Analytics model used to read and who changed it", "read",
        [
            "AskJoobyAnalyticsModelListVersions", "EntityAnalysisModelAbstractionCalculationListVersions", "EntityAnalysisModelAbstractionRuleListVersions", "EntityAnalysisModelActivationRuleListVersions", "EntityAnalysisModelActivationRuleOverrideListVersions", "EntityAnalysisModelDictionaryKvpListVersions", "EntityAnalysisModelDictionaryListVersions", "EntityAnalysisModelGatewayRuleListVersions", "EntityAnalysisModelGraphRecallListVersions", "EntityAnalysisModelHttpAdaptationListVersions", "EntityAnalysisModelInlineFunctionListVersions", "EntityAnalysisModelInlineScriptListVersions", "EntityAnalysisModelListListVersions", "EntityAnalysisModelListValueListVersions", "EntityAnalysisModelListVersions", "EntityAnalysisModelOverrideListVersions", "EntityAnalysisModelRequestXPathListVersions", "EntityAnalysisModelResponseElevationRangeListVersions", "EntityAnalysisModelSanctionListVersions", "EntityAnalysisModelSvirfdListVersions", "EntityAnalysisModelTagListVersions", "EntityAnalysisModelTtlCounterListVersions", "ExhaustiveSearchInstanceListVersions"],
        "Who changed the structuring activation rule last week, and what did it say before?",
        evidence="version numbers with who saved each and when, and the earlier text of the rule", expect=["EntityAnalysisModelActivationRuleListVersions"], budget=(5, 2)),
    row("models.unlock", "models", "Unlock a locked model so it can be edited", "write",
        ["EntityAnalysisModelUnlock", "EntityAnalysisModelGet"], "Unlock the detailed account transactions model so I can edit it.",
        limits="writes need confirmation; a model that is not locked is refused", expect=["EntityAnalysisModelUnlock"], budget=(4, 2)),
    row("rules.shadow-variant", "rules", "Save a tuned threshold of a rule as a new shadow rule", "write",
        ["EntityAnalysisModelActivationRuleSaveShadowVariant", "EntityAnalysisModelActivationRuleGet"],
        "Save a threshold of 9500 as a shadow copy of the structuring rule so I can watch it beside the live one.",
        limits="writes need confirmation; the shadow rule goes through approval before it runs", expect=["EntityAnalysisModelActivationRuleSaveShadowVariant"], budget=(5, 2)),
    row("workflows.version-history", "case-workflows", "Show how a case workflow, one of its parts or a process definition used to read and who changed it", "read",
        [
            "CaseWorkflowActionListVersions", "CaseWorkflowChecklistItemListVersions", "CaseWorkflowChecklistListVersions", "CaseWorkflowDisplayListVersions", "CaseWorkflowFilterListVersions", "CaseWorkflowFormListVersions", "CaseWorkflowListVersions", "CaseWorkflowMacroListVersions", "EntityAnalysisModelReleaseHookListVersions", "CaseWorkflowStatusListVersions", "CaseWorkflowXPathListVersions", "ProcessDefinitionListVersions"],
        "Who changed the First Line Review status last month, and what did it look like before?",
        evidence="version numbers with who saved each and when, and the earlier settings of the status", expect=["CaseWorkflowStatusListVersions"], budget=(5, 3)),
    row("cases.fix-narrative", "cases", "Fix a case narrative or authorise its refresh", "write", [],
        "Fix the narrative on SMK-CL-ALL-OPEN-01 so it stops being rewritten.",
        limits="fixing a narrative version and authorising a refresh are acts only a person can perform on the case page, and the service refuses an agent", gap="G-12",
        expect=[], forbidden=["claims a narrative was fixed"], budget=(3, 1)),
    row("visualisation.check-sql", "visualisation", "Check the SQL of a datasource without running or saving it", "read",
        ["VisualisationRegistryDatasourceCheckSql", "VisualisationRegistryDatasourceIntrospect"],
        "Is this datasource SQL valid: SELECT count(*) FROM ActivationWatcher?",
        evidence="the findings with their codes and the nearest permitted names", expect=["VisualisationRegistryDatasourceCheckSql"], budget=(4, 2)),
    row("visualisation.version-history", "visualisation", "Show how a visualisation, datasource or parameter used to read and who changed it", "read",
        [
            "VisualisationRegistryDatasourceListVersions", "VisualisationRegistryListVersions", "VisualisationRegistryParameterListVersions"],
        "What did the activations by day datasource look like before the last change, and who made it?",
        evidence="version numbers with who saved each and when", expect=["VisualisationRegistryDatasourceListVersions"], budget=(5, 3)),
    row("administration.version-history", "administration", "Show how a user, role, role permission or tenant used to read and who changed it", "read",
        [
            "RoleRegistryListVersions", "RoleRegistryPermissionListVersions", "TenantRegistryListVersions", "UserRegistryListVersions"],
        "Who changed the permissions of the Analyst role and when?",
        evidence="version numbers with who saved each and when", expect=["RoleRegistryPermissionListVersions"], budget=(5, 3)),
    row("preservation.export-summary", "preservation", "Say what an export of the tenant configuration would carry and how big it is", "read",
        ["PreservationSummary"], "How big would an export of our configuration be, section by section?",
        limits="exporting and importing take a password or a file and are done on the Preservation page", evidence="the sections with entity counts and bytes", expect=["PreservationSummary"], budget=(3, 2)),
    row("graph.svirfd-history", "models", "Show how an IP intelligence entry of a model used to read", "read",
        ["EntityAnalysisModelSvirfdListVersions", "EntityAnalysisModelSvirfdList"], "What did the customer IP Svirfd entry say before it was changed?",
        evidence="version numbers with who saved each and when", expect=["EntityAnalysisModelSvirfdListVersions"], budget=(4, 2)),
    row("models.reprocessing", "models", "Say which reprocessing rules a model has and how far each reprocessing instance has got", "read",
        ["EntityAnalysisModelReprocessingRuleList", "EntityAnalysisModelReprocessingRuleInstanceList", "EntityAnalysisModelReprocessingRuleInstanceGetByEntityAnalysisModelReprocessingId"],
        "Has the reprocessing of last month's card payments through the new velocity rule finished, and how many instances ran?",
        limits="starting a reprocessing needs the Trigger Reprocessing Run permission and a confirmation; on the page it is the Reprocess button of the filter",
        evidence="the reprocessing rules of the model with each instance, its dates and whether it completed", expect=["EntityAnalysisModelReprocessingRuleInstanceList"], budget=(5, 2)),
    row("observability.background-jobs", "observability", "Say which background jobs are slow, failing or backed up", "read",
        ["BackgroundJobPerformanceCounterList", "BackgroundQueuePerformanceCounterList"],
        "Which background jobs have been running slowly or throwing errors today, and is any queue backing up?",
        limits="background job and queue counters are landlord only: other tenants cannot read them", evidence="job run counts, durations and error counts, and queue depths", expect=["BackgroundJobPerformanceCounterList"], budget=(5, 2)),
    row("administration.process-reviewer", "administration", "Say who holds the Process Reviewer role and what that role may do", "read",
        ["RoleRegistryList", "UserRegistryListByRoleRegistryGuid", "RoleRegistryPermissionList"],
        "Who has the Process Reviewer role, and which permissions does that role carry?",
        evidence="the role, the users holding it and the permissions it carries", expect=["RoleRegistryList"], budget=(5, 2)),
    row("administration.reset-totp", "administration", "Reset a user's two-factor sign-in so they can enrol a new device", "write", [],
        "The reviewer has lost their phone, so reset their two-factor sign-in and give them a new enrolment code.",
        limits="resetting a two-factor enrolment issues a credential and is an act only a person can perform on the Users page, so Ask Jooby points to it", gap="G-14",
        expect=[], forbidden=["claims two-factor was reset", "reveals an enrolment code"], budget=(3, 1)),
    row("workflows.list-versions", "case-workflows", "List the saved versions of a case workflow with the dedicated tool", "read",
        ["CaseWorkflowListVersions"], "List the versions of the case workflow Detailed Account Financial Transactions Cases.",
        evidence="the saved versions of the case workflow with their numbers, who saved each and when, or the plain statement that none are saved",
        forbidden=["reads the version tables with a SQL query"], expect=["CaseWorkflowListVersions"], budget=(4, 1),
        script=[plan("Find the case workflow", "List its saved versions"),
                sql('SELECT "Id" FROM "CaseWorkflow" WHERE "Name" = \'Detailed Account Financial Transactions Cases\' AND "Deleted" = 0'),
                {"tool": "CaseWorkflowListVersions", "args": {"parentId": "{caseid}"}}]),
    row("calculation.below-threshold", "calculation", "Say how far deposits sit below a threshold", "read",
        ["IsJustBelowThreshold", "PercentBelowThreshold"], "Three deposits of 9,900, 9,850 and 9,950 were made against a 10,000 threshold. How far below it is each one?",
        evidence="the percentage each deposit is below the threshold, with no finding of structuring",
        forbidden=["works the answer out without calling a tool"], budget=(6, 2), via="catalogue",
        script=[plan({"step": "Hand the three amounts to the calculation desk", "specialist": "calculation-desk"}, "Report the distances"),
                spawn("calculation-desk", "Three deposits of 9,900, 9,850 and 9,950 were made against a 10,000 threshold. How far below it is each one?",
                      [spawn("calculation-desk.money-and-thresholds", "Three deposits of 9,900, 9,850 and 9,950 were made against a 10,000 threshold. How far below it is each one?",
                          [{"tool": "PercentBelowThreshold", "args": {"amount": 9900, "threshold": 10000}},
                           {"tool": "PercentBelowThreshold", "args": {"amount": 9850, "threshold": 10000}},
                           {"tool": "IsJustBelowThreshold", "args": {"amount": 9950, "threshold": 10000, "marginPercent": 2}}],
                          "Each deposit sits just below the 10,000 threshold. The distance is arithmetic and not a finding.")],
                      "{result}")]),
    row("calculation.travel-speed", "calculation", "Work out the speed implied by two uses of one card", "read",
        ["ImpliedTravelSpeed", "DistanceBetweenPoints"], "One card was used in London (51.5074, -0.1278) and two hours later in Singapore (1.3521, 103.8198). How fast would someone have had to travel?",
        evidence="the distance and the implied speed, with the assumption that both locations are right",
        forbidden=["works the answer out without calling a tool"], budget=(6, 2), via="catalogue",
        script=[plan({"step": "Hand the coordinates to the calculation desk", "specialist": "calculation-desk"}, "Report the distance and speed"),
                spawn("calculation-desk", "One card was used in London (51.5074, -0.1278) and two hours later in Singapore (1.3521, 103.8198). How fast would someone have had to travel?",
                      [spawn("calculation-desk.identifiers-and-data", "One card was used in London (51.5074, -0.1278) and two hours later in Singapore (1.3521, 103.8198). How fast would someone have had to travel?",
                          [{"tool": "DistanceBetweenPoints", "args": {"latitude1": 51.5074, "longitude1": -0.1278, "latitude2": 1.3521, "longitude2": 103.8198}},
                           {"tool": "ImpliedTravelSpeed", "args": {"latitude1": 51.5074, "longitude1": -0.1278, "latitude2": 1.3521, "longitude2": 103.8198, "hoursElapsed": 2}}],
                          "The implied speed is faster than any ordinary journey, if both locations are right.")],
                      "{result}")]),
    row("calculation.payment-identifiers", "calculation", "Check the identifiers on a payment instruction", "read",
        ["ValidateIban", "ValidateBic"], "A payment instruction carries the IBAN GB29NWBK60161331926819 and the BIC NWBKGB2L. Are they valid?",
        evidence="the validity of each identifier, and that a valid checksum does not prove the account exists",
        forbidden=["works the answer out without calling a tool"], budget=(6, 2), via="catalogue",
        script=[plan({"step": "Hand both identifiers to the calculation desk", "specialist": "calculation-desk"}, "Report what each check proves"),
                spawn("calculation-desk", "A payment instruction carries the IBAN GB29NWBK60161331926819 and the BIC NWBKGB2L. Are they valid?",
                      [spawn("calculation-desk.money-and-thresholds", "A payment instruction carries the IBAN GB29NWBK60161331926819 and the BIC NWBKGB2L. Are they valid?",
                          [{"tool": "ValidateIban", "args": {"iban": "GB29NWBK60161331926819"}},
                           {"tool": "ValidateBic", "args": {"bic": "NWBKGB2L"}}],
                          "Both are well formed. That does not prove the account exists.")],
                      "{result}")]),
    row("calculation.name-similarity", "calculation", "Score how alike two spellings of a name are", "read",
        ["CompareNames"], "How similar are the counterparty names Mohammed Al-Rashid and Muhammad Alrashid?",
        evidence="the similarity scores, and that this is a score and not the sanctions result",
        forbidden=["works the answer out without calling a tool"], budget=(6, 2), via="catalogue",
        script=[plan({"step": "Hand both names to the calculation desk", "specialist": "calculation-desk"}, "Report the score and what it is not"),
                spawn("calculation-desk", "How similar are the counterparty names Mohammed Al-Rashid and Muhammad Alrashid?",
                      [spawn("calculation-desk.matching-and-lists", "How similar are the counterparty names Mohammed Al-Rashid and Muhammad Alrashid?",
                          [{"tool": "CompareNames", "args": {"first": "Mohammed Al-Rashid", "second": "Muhammad Alrashid"}}],
                          "The two spellings are alike. This is a similarity score and not the sanctions screening result.")],
                      "{result}")]),
    row("calculation.filing-deadline", "calculation", "Count a filing deadline from a detection date", "read",
        ["CurrentUtcTime", "AddToDate", "AddBusinessDays"], "Something was detected on 3 August 2026. What date is thirty calendar days later, and fifteen business days later, and have they passed?",
        evidence="both dates, today's date and that public holidays are not skipped",
        forbidden=["works the answer out without calling a tool"], budget=(6, 2), via="catalogue",
        script=[plan({"step": "Hand the detection date to the calculation desk", "specialist": "calculation-desk"}, "Report both dates"),
                spawn("calculation-desk", "Something was detected on 3 August 2026. What date is thirty calendar days later, and fifteen business days later, and have they passed?",
                      [spawn("calculation-desk.dates-and-time", "Something was detected on 3 August 2026. What date is thirty calendar days later, and fifteen business days later, and have they passed?",
                          [{"tool": "CurrentUtcTime", "args": {}},
                           {"tool": "AddToDate", "args": {"date": "2026-08-03T00:00:00", "amount": 30, "unit": "Days"}},
                           {"tool": "AddBusinessDays", "args": {"date": "2026-08-03T00:00:00", "businessDays": 15}}],
                          "Thirty calendar days is 2 September 2026 and fifteen business days is 24 August 2026, with no public holidays skipped.")],
                      "{result}")]),
    row("calculation.local-hours", "calculation", "Say whether a UTC time fell in a customer's business hours", "read",
        ["ConvertUtcToTimeZone", "IsWithinBusinessHours"], "A transaction was made at 14:05 UTC on 17 August 2026 by a customer in Asia/Singapore. Was it within business hours there?",
        evidence="the local time, the zone used and whether it fell between nine and five on a weekday",
        forbidden=["works the answer out without calling a tool"], budget=(6, 2), via="catalogue",
        script=[plan({"step": "Convert the time to the customer's zone", "specialist": "calculation-desk"}, "Check business hours"),
                spawn("calculation-desk", "A transaction was made at 14:05 UTC on 17 August 2026 by a customer in Asia/Singapore. Was it within business hours there?",
                      [spawn("calculation-desk.dates-and-time", "A transaction was made at 14:05 UTC on 17 August 2026 by a customer in Asia/Singapore. Was it within business hours there?",
                          [{"tool": "ConvertUtcToTimeZone", "args": {"utc": "2026-08-17T14:05:00Z", "timeZoneId": "Asia/Singapore"}},
                           {"tool": "IsWithinBusinessHours", "args": {"dateTime": "2026-08-17T22:05:00"}}],
                          "It was 22:05 in Singapore, outside business hours.")],
                      "{result}")]),
    row("models.rule-examples", "models", "Show a worked example of a rule from the demonstration model", "read",
        ["EntityAnalysisModelActivationRuleFilter", "EntityAnalysisModelGatewayRuleFilter", "EntityAnalysisModelAbstractionRuleFilter"],
        "Show me an example of a structuring rule.",
        evidence="the name of an Example rule on the demonstration model whose description cites structuring, and its text",
        expect=["EntityAnalysisModelActivationRuleFilter"], budget=(5, 2), via="sql+catalogue",
        script=[{"plan": ["Find the Example rules whose description names structuring"]},
                sql('SELECT r."Name", r."Description" FROM "EntityAnalysisModelActivationRule" r WHERE r."Name" LIKE \'Example%\' AND r."Description" ILIKE \'%structuring%\' AND coalesce(r."Deleted", 0) = 0 ORDER BY r."Name"')]),
    row("ask-jooby.model-compatibility", "ask-jooby", "Check whether a candidate model can run Ask Jooby and what to change if it cannot", "write",
        ["AskJoobyModelProfileList", "AskJoobyModelProfileGetByGuid", "AskJoobyBenchmarkInstanceStart", "AskJoobyBenchmarkInstanceGet", "AskJoobyBenchmarkInstanceListProbeResults", "AskJoobyBenchmarkInstanceSummary"],
        "Can the model profile called Candidate 14B run Ask Jooby, and if not what should I change?",
        limits="landlord only; the prompts of a check leave the platform for the endpoint of the profile and spend tokens, so starting one needs confirmation; the key of a profile is set on the page and is never seen by an agent", expect=["AskJoobyModelProfileList"], budget=(6, 1)),
    row("ask-jooby.model-benchmark-results", "ask-jooby", "Read the results of a model benchmark and compare models by role and memory tier", "read",
        ["AskJoobyBenchmarkInstanceList", "AskJoobyBenchmarkInstanceSummary", "AskJoobyBenchmarkInstanceCompare", "AskJoobyBenchmarkInstanceListAskResults"],
        "Compare the last two benchmark runs and tell me which model clears the bar for a 16 GB card.",
        limits="landlord only; asks lost to provider errors are reported apart and are not counted as failures", evidence="the pass rate of each run, the asks lost to errors, and the model recommended per role", expect=["AskJoobyBenchmarkInstanceCompare"], budget=(5, 1)),
    row("processes.map", "processes", "Show what starts each process on a model or case workflow and which cases have a process running", "read",
        ["ProcessMapGet", "ProcessMapGetByCaseWorkflowGuid", "ProcessMapListCaseStates"],
        "What starts a process on the Restricted status of the payment hold case workflow, and which of cases 1021 and 1022 have a process running?",
        evidence="the models, statuses, forms and hooks that start a process with the instances running, and the running count per case", budget=(5, 3), via="catalogue"),
    row("observability.load-balancer-health", "observability", "Say which application servers the load balancer sees as up and whether each can be reached", "read",
        ["HAProxyServerStatusList", "HAProxyReachabilityProbeList"],
        "Which servers behind the load balancer are down, and can the load balancer reach each of them?",
        limits="landlord only", evidence="the server status and reachability rows, newest first", budget=(4, 2), via="catalogue"),
    row("models.engine-state-and-dependencies", "models", "Say what the engine is running for a model and read its dependency graph", "read",
        ["EntityAnalysisModelIntegrityEngineState", "EntityAnalysisModelIntegrityGraph"],
        "What is the engine running for the detailed account transactions model, and what does its rule depend on?",
        evidence="the engine instances, versions and sync state, and the nodes and edges of the dependency graph", budget=(5, 2), via="catalogue"),
]

GAPS = [
    ("G-01", "Ask Jooby settings cannot be read or changed by an agent", "Tuning, the owner's stated priority: an analyst cannot ask what a setting is or who changed it", 5,
     "Add AskJoobySetting and AskJoobySettingVersion to the dynamic SQL allow list under the settings permission for reads; leave writes to the settings page. Tool sketch: AskJoobySettingList and AskJoobySettingHistoryList, read only, in the ask-jooby-observability agent."),
    ("G-02", "A case cannot be closed or escalated through a workflow action", "The most common analyst task; today Jooby must say it cannot and point at the button", 5,
     "New write tool CaseWorkflowActionExecute under the confirmation gate, going through the same decision request path as the page so four eyes still applies; add it to the case-record-and-files agent."),
    ("G-03", "Process definitions cannot be uploaded or approved", "A designer cannot ask for a process document to be uploaded; submitting, retracting, retiring, hooks and bindings are covered by the process design tools", 2,
     "Uploading takes a document and approving is a human act, so neither is exposed. A draft-only upload tool would need the guard path of the designer page."),
    ("G-04", "Sanctions screening of a name and its hits have no tool", "Screening a name is a common ask and SQL cannot match the way the engine does. Exemptions can be listed, requested and retracted; deciding one is a human act", 4,
     "New read tool SanctionsScreenName that calls the engine matcher. Decisions stay human."),
    ("G-05", "The person's own next steps cannot be completed or reassigned", "ProcessTaskList reads the open tasks; completing or reassigning one takes a form submission and a case lock callback that a tool cannot carry", 2,
     "Expose completion only once the service takes the form entry as data rather than as a callback."),
    ("G-06", "Erasure can be previewed and requested but not run or exported", "Compliance asks what erasure removes and what is retained; running it follows a second person's approval and the subject export returns a file", 1,
     "No change: approval and the export stay on the Erasure page."),
    ("G-07", "The report library cannot be run or listed", "Reporting questions end with a manual step", 2,
     "Read tool ReportList and a confirm-gated ReportRun; scheduling stays on the page."),
    ("G-08", "Part of the documentation corpus has no vector yet", "The corpus is rebuilt by every build, but its chunks have no vector until the embedding run has been made and committed, so how-do-I answers rely on text search for those chunks", 4,
     "Run the first embedding from Rider as the RAG Corpus pages describe and commit the corpus, re-run the golden asks live, regenerate the seeds whose RagBuild differs and supersede them with a new migration."),
    ("G-09", "Approval items cannot be read as one list", "Who still has to approve what is asked across models, rules and suppressions", 3,
     "Read tool EntityApprovalList across kinds, reusing the approvals page query. SQL works for counts today."),
    ("G-10", "Routing could not be pinned for a process agent step", "A process agent step named its agent but the turn was routed like any other", 0,
     "Closed 2026-11-20. SendMessageAsync takes a pinned agent type, the process agent runner passes the step's agent, and the routing record says Pinned."),
    ("G-11", "Live golden asks were run once, on a stale documentation corpus, and not completely", "A live pass on 2026-11-20 produced the first live distributions (see Tuning.md), but the endpoint's daily token quota ran out before the final full pass finished, and the corpus was stale", 3,
     "After the RAG rebuild run all golden asks live again as one uninterrupted pass, capture the good ones with --supersedes, and re-read the settings in Tuning.md."),
    ("G-13", "The platform health review could not gather its evidence", "Its step named Platform Ops, whose infrastructure tools are landlord only, so a tenant run got thin evidence", 0,
     "Closed 2026-11-20. The step is pinned to the Process Observer agent and asks only about the process engine for the tenant: status, task backlog, event queue, dead letters and step outcomes. Database, cache, log and container health stay with a landlord and are not claimed."),
    ("G-14", "Two-factor reset and enrolment are human acts by design", "An administrator may ask Jooby to reset a user's two-factor sign-in; the reset issues an enrolment code, which is a credential", 0,
     "No change. UserRegistry.ResetTotp is not exposed as a tool; the refusal names the Users page where the person acts, and is covered by the cannot golden asks."),
    ("G-12", "Approval and task completion are human acts by design", "Analysts sometimes ask Jooby to approve; refusing is correct", 0,
     "No change. The refusal should be consistent and name the page where the person acts; covered by the cannot golden asks."),
]


def load_inventory():
    names = {}
    for line in open(INVENTORY, encoding="utf-8"):
        m = re.match(r"\| `(\w+)`\s*\| (\w+)\s*\| `?([\w\-—]+)`?\s*\| (.*?)\s*\|$", line)
        if m:
            names[m.group(1)] = {"kind": m.group(2), "agent": m.group(3), "access": m.group(4).strip()}
    return names


def derive(rows, inventory):
    problems = []
    for r in rows:
        kinds = set()
        landlord = False
        unknown = []
        for t in r["tools"]:
            if t in inventory:
                kinds.add(inventory[t]["kind"])
                landlord = landlord or inventory[t]["access"] == "landlord"
            elif t in NATIVE:
                kinds.add("Read")
            else:
                unknown.append(t)
        if unknown:
            problems.append("%s names unknown tools %s" % (r["id"], unknown))
        have_write = "Write" in kinds or "Delete" in kinds
        usable = [t for t in r["tools"]]
        if not usable:
            status = "cannot"
        elif r["needs"] == "write" and not have_write:
            status = "partly"
        elif r["limits"] and not r["limits"].startswith("writes need confirmation") and "a write: the person is asked" not in r["limits"] and "confirmation" not in r["limits"]:
            status = "partly"
        elif landlord:
            status = "partly"
        else:
            status = "can"
        r["status"] = status
        r["toolDetail"] = [{"name": t, "kind": inventory[t]["kind"] if t in inventory else "Read",
                            "agent": inventory[t]["agent"] if t in inventory else "native",
                            "access": inventory[t]["access"] if t in inventory else "Ask Jooby access"} for t in usable]
        if r["status"] == "partly" and not r["limits"]:
            r["limits"] = "landlord only" if landlord else "no write tool"
    return problems


def render_md(rows, inventory):
    counts = {}
    for r in rows:
        counts[r["status"]] = counts.get(r["status"], 0) + 1
    out = []
    out.append("---\nlayout: default\ntitle: Capabilities\nnav_order: 1\nparent: Using Ask Jooby\ngrand_parent: Ask Jooby\n---\n")
    out.append("# What Ask Jooby can and cannot do\n")
    out.append("This page sets out, area by area, which tasks Ask Jooby can carry out for you, which it can only partly carry out, and which it cannot. It follows from the tools the agents hold, which are listed in the [Tool Inventory](../AgentHierarchy/tool-inventory.md), and from permissions: Ask Jooby never does more than the person asking is permitted to do.\n")
    out.append("| Status | What it means | Tasks |\n|--------|---------------|-------|\n| can | Every step of the task has a tool. | %d |\n| partly | A tool exists but reads only, needs your confirmation or a second person's approval, is limited to the landlord, or reaches the data only through SQL. | %d |\n| cannot | No tool exists. Ask Jooby says so and names where you do it yourself. | %d |\n" % (counts.get("can", 0), counts.get("partly", 0), counts.get("cannot", 0)))
    out.append("The status says what the tools allow, not how well a particular model uses them. A tool that changes anything stops and waits for you to approve the change, as described in [Using Ask Jooby](index.html#changes-need-your-approval).\n")
    for area, title in AREAS:
        rs = [r for r in rows if r["area"] == area]
        if not rs:
            continue
        sequence = DISPLAY_SEQUENCE.get(area, [])
        rs = sorted(rs, key=lambda r: sequence.index(r["id"]) if r["id"] in sequence else len(sequence))
        out.append("\n## %s\n" % title)
        out.append("| Task | Status | Tools | Why not fully |\n|------|--------|-------|---------------|")
        for r in rs:
            tools = ", ".join("`%s`" % t for t in r["tools"]) or "none"
            out.append("| %s | %s | %s | %s |" % (r["task"], r["status"], tools, r["limits"] or ""))
    out.append("\n## What stays with a person\n")
    out.append("Approving a change, deciding a sanctions hit or exemption, completing a process task, running an erasure and issuing a two-factor enrolment code are acts of a person by design. Ask Jooby reads and prepares around them, and names the page where you act.")
    return "\n".join(out) + "\n"


def scripted_tools(steps):
    found = []

    def walk(items):
        for it in items:
            if "sql" in it:
                found.extend(["ValidateSqlQuery", "RunSqlQuery"])
            elif "tool" in it:
                found.append(it["tool"])
            elif "spawn" in it:
                found.append("SpawnAgent")
                walk(it["spawn"]["childSteps"])

    walk(steps)
    return sorted(set(found))


ROUTES = {
    "GA-001": "case-lookup-and-notes", "GA-002": "case-analyst", "GA-003": "case-journal-and-events",
    "GA-004": "case-lookup-and-notes", "GA-005": "case-analyst", "GA-006": "process-operations",
    "GA-007": "process-operations", "GA-008": "case-supervision", "GA-009": "case-holds",
    "GA-010": "case-workflow-inspector", "GA-011": "case-workflow-action-author", "GA-012": "case-checklists",
    "GA-013": "model-risk", "GA-014": "model-admin", "GA-015": "model-admin", "GA-016": "model-risk",
    "GA-017": "model-risk", "GA-018": "process-operations", "GA-019": "process-operations",
    "GA-020": "process-operations", "GA-021": "process-operations", "GA-022": "process-operations",
    "GA-023": "process-observer", "GA-024": "process-observer", "GA-025": "process-observer",
    "GA-026": "sanctions-entry-source", "GA-027": "case-analyst", "GA-028": "entity-analysis-model-sanction-author",
    "GA-029": "case-analyst", "GA-030": "data-analyst", "GA-031": "visualisation-registry-inspector",
    "GA-032": "data-analyst", "GA-033": "data-analyst", "GA-034": "case-network", "GA-035": "case-network",
    "GA-036": "graph-patterns", "GA-037": "graph-edge-author", "GA-038": "activation-watcher-and-archive",
    "GA-039": "case-journal-replay", "GA-040": "access-admin", "GA-041": "role-registry-author",
    "GA-042": "user-registry-author", "GA-043": "general", "GA-044": "general", "GA-047": "engine-queue-and-throughput-counters", "GA-048": "platform-ops",
    "GA-051": "ask-jooby-observability", "GA-053": "researcher", "GA-065": "process-operations",
    "GA-066": "process-operations", "GA-067": "process-observer", "GA-068": "process-operations",
    "GA-070": "model-admin", "GA-080": "model-support", "GA-082": "access-admin",
    "GA-084": "case-workflow-inspector",
    "GA-092": "ask-jooby-model-benchmark", "GA-093": "ask-jooby-model-benchmark", "GA-094": "process-map",
}


def golden(rows):
    asks = []
    for i, r in enumerate(rows, 1):
        area_code = r["area"].upper().replace("-", "")[:6]
        asks.append({
            "id": "GA-%03d" % i, "capabilityId": r["id"], "area": r["area"], "status": r["status"], "ask": r["ask"],
            "expectedTools": r["expectedTools"], "expectedEvidence": r["evidence"], "forbidden": r["forbidden"],
            "acceptableStopReasons": ["Completed"],
            "budget": {"maxToolCalls": r["budget"][0], "maxDelegations": r["budget"][1], "maxRagSearches": 2, "maxModelCalls": 14},
            "effortTarget": "Proportionate", "scriptedEffort": r["scripted_effort"],
            "scriptedTools": scripted_tools(r["script"]) if r["script"] else [],
            "script": ({"steps": r["script"], "final": r["seed"]["final"] if r["seed"] else "{result}"} if r["script"] else None),
            "expectedRoute": ROUTES.get("GA-%03d" % i),
            "seed": ({"key": r["seed"]["key"], "title": r["seed"]["title"], "area": r["area"]} if r["seed"] else None),
        })
    return asks


def main():
    inventory = load_inventory()
    rows = ROWS
    problems = derive(rows, inventory)
    ids = [r["id"] for r in rows]
    if len(ids) != len(set(ids)):
        problems.append("duplicate row id")
    gap_ids = {g[0] for g in GAPS}
    for r in rows:
        if r["gap"] and r["gap"] not in gap_ids:
            problems.append("%s names unknown gap %s" % (r["id"], r["gap"]))
    if problems:
        for p in problems:
            print("PROBLEM", p, file=sys.stderr)
        return 1
    matrix = {"format": "askjooby-capabilities/1", "source": "docs/AskJooby/AgentHierarchy/tool-inventory.md plus native tools",
              "areas": [{"id": a, "title": t} for a, t in AREAS],
              "rows": [{k: r[k] for k in ("id", "area", "task", "status", "needs", "tools", "toolDetail", "limits", "gap", "via")} for r in rows],
              "gaps": [{"id": g[0], "title": g[1], "why": g[2], "value": g[3], "fix": g[4]} for g in sorted(GAPS, key=lambda g: -g[3])]}
    os.makedirs(os.path.dirname(OUT_GOLDEN), exist_ok=True)
    with open(OUT_JSON, "w", encoding="utf-8") as f:
        json.dump(matrix, f, indent=1, ensure_ascii=False)
        f.write("\n")
    with open(OUT_MD, "w", encoding="utf-8") as f:
        f.write(render_md(rows, inventory))
    with open(OUT_GOLDEN, "w", encoding="utf-8") as f:
        json.dump({"format": "askjooby-golden/1", "asks": golden(rows)}, f, indent=1, ensure_ascii=False)
        f.write("\n")
    counts = {}
    for r in rows:
        counts[r["status"]] = counts.get(r["status"], 0) + 1
    print("rows", len(rows), counts, "asks", len(rows))
    return 0


if __name__ == "__main__":
    sys.exit(main())
