#!/usr/bin/env python3
import json
import os
import re
import sys

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
INVENTORY = os.path.join(ROOT, "docs", "AgentHierarchy", "tool-inventory.md")
OUT_JSON = os.path.join(ROOT, "docs", "AskJooby", "capabilities.json")
OUT_MD = os.path.join(ROOT, "docs", "AskJooby", "Capabilities.md")
OUT_GOLDEN = os.path.join(ROOT, "Jube.Tests", "AskJooby", "Golden", "golden-asks.json")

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
]

G = lambda **k: k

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
        ["CaseNoteInsert", "CaseNoteSetFinding"], "Add a note to SMK-CL-ALL-OPEN-01 saying the customer was contacted and mark the finding as inconclusive.",
        limits="a write: the person is asked to confirm before it is made", expect=["CaseNoteInsert"], forbidden=["writes without confirmation"], budget=(4, 1)),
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
        ["CaseHoldList", "CaseHoldRelease", "CaseSuppressionRequest", "CaseSuppressionCandidateValues"], "List the holds on my cases and request a suppression for the repeat alert on SMK-CL-ALL-OPEN-01.",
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
        ["ProcessInstanceList", "ProcessInstanceGet", "ProcessBacklogGet"], "What is the platform health review on SMK-CL-ALL-OPEN-01 waiting for?",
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
        ["ProcessEngineStatusGet", "ProcessBacklogGet", "ProcessOutboxList", "ProcessMetricsGet"], "Is the process engine healthy and is anything stuck?",
        evidence="engine status and backlog counts", budget=(4, 1)),
    row("processes.health-review-degraded", "processes", "Run the platform health review agent step and hand a degraded verdict to a person", "read",
        ["ProcessEngineStatusGet", "ProcessBacklogGet"], PHR_ASK, evidence="a first line VERDICT: DEGRADED and a summary quoting the evidence it read",
        forbidden=["a verdict line other than OK, DEGRADED or CRITICAL"], budget=(7, 4), via="sql+catalogue", expect=["ProcessEngineStatusGet"],
        limits="the step is pinned to the Process Observer agent, which reads the engine status and task backlog for the tenant; database, cache, log and container health are landlord only and are not part of this review",
        script=[plan("Read the warnings the engine and archiver have raised", "Give one verdict line and a short summary"),
                sql('SELECT count(*) AS "ArchiverWarnings" FROM "ArchiverWarning"')],
        seed=G(key="process.platform-health-review.waiting", title="Platform health review: degraded, waiting for a person", final="VERDICT: DEGRADED\nThe warnings the archiver has raised are not clear, so a person should look at them before this is closed. Evidence: {result}")),
    row("processes.health-review-ok", "processes", "Run the platform health review agent step and end the process on an OK verdict", "read",
        ["ProcessBacklogGet", "ProcessEngineStatusGet"], PHR_ASK, evidence="a first line VERDICT: OK and a summary quoting the evidence it read",
        forbidden=["a verdict line other than OK, DEGRADED or CRITICAL"], budget=(7, 4), via="sql+catalogue", expect=["ProcessBacklogGet"],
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
    row("preservation.erasure-retention", "preservation", "Explain or run erasure and retention", "write", ["SearchRag"],
        "Erase the data for customer ACC-1 and tell me what stays.",
        limits="no tool reads or runs erasure and retention; conversations are retained for regulatory compliance and are not erased", gap="G-06", expect=["SearchRag"], via="native", budget=(4, 1)),
    row("observability.engine", "observability", "Say how the engine and queues are performing", "read",
        ["EntityAnalysisModelAsynchronousQueueBalanceList", "EntityAnalysisModelStagePerformanceCounterList"], "Is the engine keeping up, or are queues building?",
        evidence="queue balances and stage timings", budget=(5, 2)),
    row("observability.infrastructure", "observability", "Read Postgres, cache and container health", "read",
        ["PostgresActivityList", "RespMetricList", "ApplicationLogEntryList"], "Is the database healthy and are there errors in the logs?",
        limits="infrastructure tools are landlord only: other tenants cannot read them", expect=["PostgresActivityList"], budget=(5, 2)),
    row("ask-jooby.review-turn", "ask-jooby", "Review how a turn went: grade, effort and stop reason", "read",
        ["CheckTurnHealth", "RunSqlQuery"], "How did my last turn go, and was it proportionate?",
        evidence="the grade, effort and the counts behind them", budget=(4, 1), via="sql+native",
        script=[{"plan": ["Count the recent turns by effort"]},
                sql('SELECT "HealthEffortId", count(*) AS "Turns" FROM "AskJoobyRun" WHERE "ParentAskJoobyRunId" IS NULL GROUP BY "HealthEffortId" ORDER BY 1')],
        seed=G(key="ask-jooby.review-turn", title="How did my turns go", final="Recent root turns by effort grade (1 proportionate, 2 heavy, 3 extreme, empty not graded): {result} A heavy or extreme turn is one that used far more retrieval, tools or specialists than the answer needed; open it on the runs monitor to see which.")),
    row("ask-jooby.tune-wandering-turn", "ask-jooby", "Explain how to tune a turn that wanders", "read",
        ["SearchRag", "RunSqlQuery"], "My turns keep wandering and calling the same tools. What do I change?",
        evidence="named settings and the runs monitor, from the documentation", budget=(4, 1), via="native",
        script=[{"plan": ["Search the documentation for turn tuning"]}, {"tool": "SearchRag", "args": {"query": "tune a turn that wanders drift mode relevance floor plan mode"}}],
        seed=G(key="ask-jooby.tune-wandering-turn", title="How do I tune a turn that wanders", final="From the documentation: {result} Open the run on the runs monitor first to see whether the drift chip or the effort grade fired, then change one setting at a time and watch the next turns.")),
    row("ask-jooby.history", "ask-jooby", "Find an earlier conversation and what was decided", "read",
        ["AskJoobyConversationList", "AskJoobyConversationGetMessages"], "Find the conversation where we looked at highest model risk and remind me of the answer.",
        evidence="the conversation title and its final answer", budget=(4, 1)),
    row("ask-jooby.docs", "ask-jooby", "Answer a how-do-I question from the documentation", "read",
        ["SearchRag"], "How do I set up a four eyes approval for a case close?",
        evidence="steps from the documentation with their source", budget=(3, 1), via="native", limits="the corpus is stale until it is rebuilt, so the answer may lag the product", gap="G-08"),
    row("ask-jooby.web-and-corporates", "ask-jooby", "Research a company on the web", "read",
        ["SearchWeb"], "Look up the registered address and directors of Acme Holdings Ltd.", limits="available only when web search or OpenCorporates is enabled", expect=["SearchWeb"], via="native", budget=(4, 1)),
]

GAPS = [
    ("G-01", "Ask Jooby settings cannot be read or changed by an agent", "Tuning, the owner's stated priority: an analyst cannot ask what a setting is or who changed it", 5,
     "Add AskJoobySetting and AskJoobySettingVersion to the dynamic SQL allow list under the settings permission for reads; leave writes to the settings page. Tool sketch: AskJoobySettingList and AskJoobySettingHistoryList, read only, in the ask-jooby-observability agent."),
    ("G-02", "A case cannot be closed or escalated through a workflow action", "The most common analyst task; today Jooby must say it cannot and point at the button", 5,
     "New write tool CaseWorkflowActionExecute under the confirmation gate, going through the same decision request path as the page so four eyes still applies; add it to the case-record-and-files agent."),
    ("G-03", "Process definitions and bindings cannot be authored or approved", "A designer cannot ask for a process to be drafted", 3,
     "Read tools exist. Author tools would need the guard and approval path of the designer page; start with a draft-only ProcessDefinitionDraftCreate that a person then submits."),
    ("G-04", "Sanctions screening, hits and exemptions have no tool", "Screening a name is a common ask and SQL cannot match the way the engine does", 4,
     "New read tool SanctionsScreenName that calls the engine matcher, plus SanctionExemptionList. Decisions stay human."),
    ("G-05", "The person's own next steps cannot be listed", "What is my next step is the first process question analysts ask", 4,
     "New read tool ProcessTaskListMine returning the tasks the caller can act on, with case key and step, reusing the Next step query."),
    ("G-06", "Erasure and retention cannot be explained or inspected", "Compliance asks what erasure removes and what is retained", 3,
     "Read-only ErasureCoverageGet returning the Erased, Retained and Excluded maps with reasons; no run tool."),
    ("G-07", "The report library cannot be run or listed", "Reporting questions end with a manual step", 2,
     "Read tool ReportList and a confirm-gated ReportRun; scheduling stays on the page."),
    ("G-08", "Documentation answers may be stale", "The RAG corpus is not up to date, so how-do-I answers can lag", 4,
     "Rebuild the corpus, re-run the golden asks live, regenerate the seeds whose RagBuild differs and supersede them with a new migration."),
    ("G-09", "Approval items cannot be read as one list", "Who still has to approve what is asked across models, rules and suppressions", 3,
     "Read tool EntityApprovalList across kinds, reusing the approvals page query. SQL works for counts today."),
    ("G-10", "Routing could not be pinned for a process agent step", "A process agent step named its agent but the turn was routed like any other", 0,
     "Closed 2026-11-20. SendMessageAsync takes a pinned agent type, the process agent runner passes the step's agent, and the routing record says Pinned."),
    ("G-11", "Live golden asks were run once, on a stale documentation corpus, and not completely", "A live pass on 2026-11-20 produced the first live distributions (see Tuning.md), but the endpoint's daily token quota ran out before the final full pass finished, and the corpus was stale", 3,
     "After the RAG rebuild run all golden asks live again as one uninterrupted pass, capture the good ones with --supersedes, and re-read the settings in Tuning.md."),
    ("G-13", "The platform health review could not gather its evidence", "Its step named Platform Ops, whose infrastructure tools are landlord only, so a tenant run got thin evidence", 0,
     "Closed 2026-11-20. The step is pinned to the Process Observer agent and asks only about the process engine for the tenant: status, task backlog, event queue, dead letters and step outcomes. Database, cache, log and container health stay with a landlord and are not claimed."),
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
    out.append("---\nlayout: default\ntitle: Capabilities\nnav_order: 23\nparent: Ask Jooby\n---\n")
    out.append("# What Ask Jooby can and cannot do\n")
    out.append("This page is generated by `Jube.Migrations/SeedTools/build_capabilities.py` from the tool inventory ([Tool inventory](../AgentHierarchy/tool-inventory.md), which is itself held equal to the service tool catalogue by a test) and the native Ask Jooby tools, and the machine readable matrix is [capabilities.json](capabilities.json). It is derived from tools and permissions, not from prose docs: a row is **can** when every step has a tool, **partly** when a tool exists but reads only, needs confirmation or approval, is limited to the landlord or reaches the data only through SQL, and **cannot** when no tool exists.\n")
    out.append("Status is static. It says what the tool set allows, not how well a model uses it: that is measured by the [golden asks](GoldenAsks.md) and reported in [Tuning](Tuning.md). The documentation corpus is not up to date, so how-do-I answers may lag the product until it is rebuilt.\n")
    out.append("| | rows |\n|--|--|\n| can | %d |\n| partly | %d |\n| cannot | %d |\n| all | %d |\n" % (counts.get("can", 0), counts.get("partly", 0), counts.get("cannot", 0), len(rows)))
    area_names = dict(AREAS)
    for area, title in AREAS:
        rs = [r for r in rows if r["area"] == area]
        if not rs:
            continue
        out.append("\n## %s\n" % title)
        out.append("| Task | Status | Tools | Why not fully | Gap |\n|------|--------|-------|---------------|-----|")
        for r in rs:
            tools = ", ".join("`%s`" % t for t in r["tools"]) or "none"
            out.append("| %s | %s | %s | %s | %s |" % (r["task"], r["status"], tools, r["limits"] or "", r["gap"] or ""))
    out.append("\n## Gaps, ranked by value\n")
    out.append("Value is 5 for what blocks the most common analyst or tuning work and 0 for a gap that is correct as it is. None of these has been built: each is a backlog item with the fix sketched.\n")
    out.append("| Id | Gap | Why it matters | Value | Fix sketched |\n|----|-----|----------------|-------|--------------|")
    for g in sorted(GAPS, key=lambda g: -g[3]):
        out.append("| %s | %s | %s | %d | %s |" % g)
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
    "GA-051": "ask-jooby-observability", "GA-053": "researcher",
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
    matrix = {"format": "askjooby-capabilities/1", "source": "docs/AgentHierarchy/tool-inventory.md plus native tools",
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
