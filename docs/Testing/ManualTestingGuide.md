---
layout: default
title: Manual Testing Guide
nav_order: 0
parent: Testing
---

# Manual Testing Guide

This is the front door for testing the platform by hand. It starts the stack, names the sign ins and the seeded data, and then walks the areas in an order that builds on itself: each step says what to open, what to click, what you should see, and what a failure looks like. Every step points at the page that explains the feature in full, so when something looks wrong the page to compare it with is one click away. The automated suite is catalogued in the other pages under [Testing](index.md); this page is for the person at the keyboard.

Two words are used strictly. A **process** is a business process drawn in BPMN and run by the process engine. A **Workflow** is a Case Workflow, the statuses and actions a case moves through. Nothing here is ever "retired": a definition, process or item is **deleted**, and the application only ever deletes logically, so a deleted item disappears from every screen but its history is kept.

## 1. Rebuild and start

The stack is the Docker Compose stack described in [Deploying with Docker](../GettingStarted/DeployingWithDocker/index.md). A start script is nothing more than that page's exports followed by one compose command, so the generic recipe is:

1. Export the compose variables from [Environment variables](../Concepts/EnvironmentVariables/index.md): the Postgres password, the process engine password, the JWT key, the API HMAC key, the password hashing key and the element symmetric encryption key, each a long secret of your own. Keep them in your own script outside the repository and never paste them into a page, a screenshot or a commit.
2. For Ask Jooby, export `DockerComposeEnableAskJooby=True` and put your inference key in `DockerComposeAskJoobyApiKey`. With `False` the application starts without Ask Jooby and the Ask Jooby steps below that need a model are skipped, though the seeded conversations and the runs monitor still show.
3. For processes, export `DockerComposeEnableProcess=True`. This starts the process engine beside the application and turns on the process features. With it off, every process page explains that the engine is off and nothing else changes.
4. Install the client dependencies in `Jube.App/Vue` (`npm install`), then run `docker compose up -d --build --remove-orphans` from the repository root.
5. **Be patient on a database built from nothing.** The first migration of an empty database can take tens of minutes, because the documentation retrieval corpus is loaded in one long insert, and the compose service allows a 30 minute start period before it is judged unhealthy. A rebuild on an existing database applies only the new migrations and is quick. Watch `docker compose logs -f jube` until it reports that it is listening, then open [localhost:5001](http://localhost:5001).
6. The demonstration data, including every seeded case, process, scenario and Ask Jooby conversation named below, is created by migrations and by the application's first boot pass. Give the first boot a minute or two after it is listening: demonstration process instances are started on that pass and appear shortly afterwards.

**Failure looks like:** the page loads but sign in is refused (the keys changed between starts, so existing password hashes no longer match: use the same keys every time); the process pages say the engine is not reachable (give the engine a minute after the first start, then check `docker compose ps`); every request fails with a certificate or origin error (open it as `localhost:5001` exactly, not by another name).

## 2. Who to sign in as

| User | Password at first | What it is for |
|---|---|---|
| `Administrator` | `Administrator` | Everything. Every permission is held, so use it for the happy paths and for administration pages. You are made to change the password at first sign in. |
| `Reviewer` | `Reviewer` | The second person for four eyes steps, a reviewer of decisions and model changes. Changed at first sign in. |
| `Supervisor` | `Supervisor` | Holds every permission of Administrator except the three process authoring and approval ones, so it holds the supervision permission 18 and the override permission 71 but cannot draw or approve a process. Changed at first sign in. |
| `Analyst` | `Analyst` | An ordinary analyst with only a handful of permissions and neither 18 nor 71, for testing what is refused. Changed at first sign in. |

Use two browsers, or one normal and one private window, whenever a step says "as a second person": a session is per browser, and a four eyes step is only testable with two people. The accounts and the roles behind them are explained in the [Analyst's guide](../Process/AnalystsGuide/index.md) and the seeded roles in [Smoke Test Seed Data](SmokeTestSeedData.md).

## 3. The seeded data to use

| Seed | Where it is | What it is for |
|---|---|---|
| `PRC-CLOSE-1` to `PRC-CLOSE-4`, `PRC-REOPEN-1` and `-2`, `PRC-HOLD-1` and `-2`, and one `PRC-` case for each scenario | Cases, search the case key | One case per [scenario](../Process/Scenarios/index.md), each with the exact buttons to press. `PRC-CLOSE-2` also carries the platform health review offer. `PRC-CLOSE-3` has a running *Request information* instance, so it has an open next step. |
| `SMK-` cases (191 scenarios, 242 cases) | Cases, search `SMK-` | The awkward cases: held by someone else, incomplete checklist, held payment. `SMK-CL-ALL-OPEN-01` has every checklist item open, `SMK-CL-ALL-DONE-01` has all done. See [Smoke Test Seed Data](SmokeTestSeedData.md). |
| 24 library processes and 26 scenario processes | Administration, Processes, Process definitions | Approved, ready to start. See [Walk throughs](../Process/Walkthroughs/index.md). |
| Two platform health review instances | Case `SMK-CL-ALL-OPEN-01` (waiting at *Review the platform summary*) and case `SMK-CL-ALL-DONE-01` (ended at *No action needed*) | Records only, with no engine instance behind them, so they show the Ask Jooby step's answer and the link to its run but cannot be completed. |
| 28 seeded Ask Jooby conversations | Ask Jooby, conversation history, signed in as `Administrator` | 14 scripted, 14 live. See [Seeded conversations](../AskJooby/SeededConversations.md). |
| Heavy and Extreme turns | Administration, Governance, Ask Jooby runs | Two demonstration turns, `ASKHEAVY` (11 tool calls) and `ASKEXTREME` (23 tool calls, 9 specialists), for the turn health badges. |

A seeded case is used up by a walk: closing it or finishing its process cannot be repeated on the same case. Where a step must be repeated, use another case of the same group (`PRC-CLOSE-2` to `-4`), a case you create, or the **Start a process** tile, which can be used on any open case.

The ids in the URLs below (a case number such as `/cases/2178`) are database numbers and differ from one database to the next. Open the same case by searching its key on the Cases page and take the number from the address bar. Where a path has an id, the page that explains how to find it is linked.

## 4. The checklist, area by area

Work in this order. Each row of each table is one thing to try.

### 4.1 First load and the service worker

Explained in [Client Service Worker](../Concepts/ServiceWorker/index.md).

| Do | Expect | Failure looks like |
|---|---|---|
| Open DevTools, Network tab, tick Disable cache, open `/`. Select the entry script under `/assets`. | Response header `Content-Encoding: br`, an `ETag` ending in `-br`, a `Content-Length` equal to the transferred size, and about a third less transferred than the same file with `Accept-Encoding: gzip`. | `Content-Encoding: gzip` for a browser that accepts brotli, or no `Content-Length`, means the precompressed variant was not served (give the server a minute after start, as the files are compressed in the background once). |
| Sign in, untick Disable cache, reload. Application tab, Service workers. | `sw.js` is activated and running. Cache storage holds one cache, `jube-build-<id>`. | No worker listed: you are on plain HTTP on a name other than localhost, where it is not registered, which is expected. |
| Reload once more and read the Network tab. | The shell and every file under `/assets` show `(ServiceWorker)`; the only requests that reach the server are `/api` calls and one small `/build-id.txt`. | Hashed asset files fetched from the network on every load. |
| Tick Offline and reload. | The shell and application start; screens that need data show their usual error. | A blank page. |
| Application tab, Clear site data, reload. | Everything is fetched again and a worker registers anew. | |

### 4.2 Process: definitions, library, editor

Explained in the [Designer's Guide](../Process/DesignersGuide/index.md). Sign in as `Administrator`.

| Do | Expect |
|---|---|
| Administration, Processes (hub). Open **Process definitions** at `/administration/processes`. | The library and scenario processes are listed by name, with a key as a hint, approved, with their version. A deleted process does not appear. |
| Choose **New process**, or open `/administration/processes/editor/<versionId>` (for example `/administration/processes/editor/36` on the stack this guide was written against, which is a version id of the library definitions and differs on yours; use **Edit in Jube** on a version). | The editor: name and key, **Start from**, **Try it** and **Save as new version**, a **More** menu, the palette on the left (only steps the guard allows), the step panel on the right, and the **Checks** and **Try it** tabs under the drawing. |
| In the editor, **Start from** a library process, give it a new name, add a person step and leave its instruction empty. | The **Checks** tab names the step missing an instruction, and selecting the check selects the step. Saving a version with an empty person step is refused. |
| Fill it in, **Try it** (dry run), then **Save as new version**. | The dry run walks the drawing without side effects; the save creates a new numbered version that a second person can approve. You cannot approve what you submitted. |
| Delete a version you created. | A confirmation (the button is red), then the version is gone from the list. It is a logical delete. |
| Open **Process hooks** (`/administration/processes/hooks`). | Hooks start processes from events, shown as a DTO-led form. See [hooks](../Process/DesignersGuide/index.md#starting-a-process-hooks). |
| On a case workflow status, open the offer and binding panels. | You can offer processes from a status and bind a process to an action (close, status move, reopen, hold release or refusal, form submission, macro, note). |

**Failure looks like:** the editor opens blank for a saved version; a guard refusal that names no step; a delete that leaves the process listed.

### 4.3 Process: instances, tasks, status, map, calendar, email

Explained in the [Operator's Guide](../Process/OperatorsGuide/index.md) and the [Analyst's Guide](../Process/AnalystsGuide/index.md).

| Do | Expect |
|---|---|
| **Process instances** at `/administration/processes/instances`, open one. | A list headed *Process instances*, and an instance page with its diagram (green done, blue dashed now, red failed), its steps in order and, for an Ask Jooby step, a link to the run. |
| **Process status** at `/administration/processes/status`. | Engine reachable, the backlog, the step outcomes, dead letters and incidents, and a **Decisions waiting** grid (empty until section 4.5 leaves a request waiting). |
| **Process map** at `/administration/processes/map`. | Which processes call which, and what starts each. |
| `/tasks` (*Tasks without a case*) and the **Needs your action** panel on `/cases`. | Open steps waiting for you, as the shared data grid with a **Refresh** button in the heading. |
| Administration, **Working hours** at `/administration/working-hours`. | The business hours calendar that overdue and idle checks count in. |
| Set the task email setting for the tenant (see the Operator's Guide, *Emailing people about their tasks*) and assign a step directly to a person. | Where mail is configured the person is emailed. Without mail configured, the failure is recorded and the step is not affected. |
| Start a scenario with a **Jube** tool step, for example *Request information* (the tool bridge, `jube.tool.<Name>`). | The step runs the tool as the process's run-as user, and the effect shows on the case's own history. |
| Run-as rule: submit a definition whose run-as user holds permissions you lack, as `Analyst`. | The submission is refused because the submitter must hold every permission of the run-as user. |
| Search: the process search on the case page, and `Analysts guide`, *Finding processes*. | Instances and tasks found by case, process or text, with only what your permissions allow. |
| Start the same process by hand more than 60 times in a minute, or with 200 instances already running (only practical by script). | Beyond the cap the start is refused with a plain message, not an error page. |

### 4.4 Case page: Processes, Next step, Decide, gates

Explained in [Seeing where a case stands](../Process/AnalystsGuide/index.md#seeing-where-a-case-stands), [Working Case Checklists](../Configuration/CaseManagement/WorkingCaseChecklists/index.md) and [Navigating Case Record](../Configuration/CaseManagement/WorkingNavigatingCaseRecord/index.md). Sign in as `Administrator`.

| Do | Expect | Failure looks like |
|---|---|---|
| Search `PRC-CLOSE-3` on `/cases`, open the case (for example `/cases/2178`; your number differs). | **Processes on this case** shows a compact card for the running *Request information*, one sentence on what it waits for and who, and an **Earlier processes** line for finished ones. | A diagram where the card should be, or a card with no sentence. |
| Open the card, then **Show diagram**. | The card opens in place with done, **Now** and next steps; **Show diagram** draws the diagram with the current step highlighted; **Open the full process page** opens a new tab. | The link replacing the case page instead of a new tab. |
| Decide, first tile **Next step**. | **Your next step** names the task and its instruction. Tiles stay universal: the checklist and form tiles are still there. | |
| Try to close the case, or move its status, while a next step is open. | The close dialog and the status dialog show the gate banner naming each open step with its process and holder, with **Open next step**. Nothing changes. | The case closes. |
| As `Supervisor` (permission 71), choose the override on the same dialog and give a reason. | The close goes through once, covering open items and open steps together, and the reason is audited. As `Analyst` there is no override. | |
| Open a case in a Workflow with no process bound and no checklist (the example workflow, `OPEN-FRESH` cases). | It opens, is taken, noted, escalated and closed exactly as before. Nothing about processes gates it. | Any gate banner or process wording on a case with no process. |
| On `SMK-CL-ALL-OPEN-01`, open the checklist from Decide and choose **Take the case**. | The case is taken for you and the checklist items become tickable; items can be ticked inside the dialog. | |
| Start a process from **Start a process** and watch the card. | The card updates without a reload and **Your next step** appears. | The card needing a page reload. |

### 4.5 Decisions, the decision banner, four eyes

Explained in [When an action needs review](../Process/AnalystsGuide/index.md#when-an-action-needs-review) and [Decisions](../Process/Decisions/index.md). Follow the [Four eyes close](../Process/Scenarios/four-eyes-close/index.md) scenario with two browsers.

| Do | Expect |
|---|---|
| As `Administrator`, open `PRC-CLOSE-1`, choose **Close** under Decide, a reason, and **Close case**. | The close is not applied. A banner says the request is held for review and names the process, the step it waits at, who must act, how long it has waited, when it expires, that someone other than you must approve, and who can. |
| As `Reviewer`, open **Needs your action** and open the case. | The task *Decision on case N: closing this case*, and **Next step** with **Approve** and **Reject**. |
| Approve it. Reload the case as `Administrator`. | The case is closed; the banner shows a short summary for two days with **Dismiss**. Rejecting leaves the case unchanged and tells the requester the reason. |
| As `Administrator`, open `/administration/processes/status` while a request waits. | The **Decisions waiting** grid lists it with a link. |
| Request a close as the only person who could approve it. | The banner says nothing can approve your own request and offers withdrawal. |

### 4.6 Take over, held cases and notes

Explained in [Working Lock Allocation Unlock](../Configuration/CaseManagement/WorkingLockAllocationUnlock/index.md). Use an `OPEN-WORKED` case, held by `Administrator` (for example `/cases/1555`; your number differs).

| Do | Expect | Failure looks like |
|---|---|---|
| As `Supervisor`, open it. Decide shows **Held by Administrator** and **Take over**; the material tiles (status, close, release a hold, checklist tick) show the same state. | Opens the take over dialog naming the case and the holder, saying the holder's process steps stay theirs. **Take over** stays disabled until a **Reason** is typed. | A material change succeeding while someone else holds the case. |
| As `Analyst`, open the same case. | **Take over** is shown disabled with *Needs the Read Write Case Workflow permission to take over a case*. | The button hidden with no reason. |
| Confirm the take over with a reason. | You hold the case at once. The events show **Case taken over** with the previous holder and reason, and the previous holder is notified. | Two people succeeding when they confirm together: exactly one may, the other gets a conflict. |
| While the case is held by someone else, add a note, attach a file, record a research item, add a tag, add a diary entry. | All work: these are not gated by the lock, and the holder is shown a note about it. | A "locked by another user" refusal on any of these five. |

### 4.7 Live push and the Refresh button

Explained in [Seeing where a case stands](../Process/AnalystsGuide/index.md#seeing-where-a-case-stands). Use two browsers on the same case.

| Do | Expect |
|---|---|
| In browser B, complete or claim a step on a case that browser A has open. | The card and Decide in browser A change within a moment, with no reload. |
| In browser A, stop the server's network (or sleep the laptop) and restore it. | The page catches up by itself when the connection returns and when the window gets focus. |
| Select the **Refresh** button (two curved arrows) at the right of the heading of **Processes on this case** or **Decide**; also on **Needs your action** and the Models waiting panel. | A spinner while it fetches, then the current state. A step that appears server side after a reply arrives shows without it, and with it at once. |

### 4.8 Process walk throughs

Follow the pages in [Walk throughs](../Process/Walkthroughs/index.md): [a close that needs a second person](../Process/Walkthroughs/a-close-that-needs-a-second-person.md) and [waiting for a reply](../Process/Walkthroughs/waiting-for-a-reply.md). For a reply wait, add the information-received note to the case as the walk says. **Expect:** the case card says what it is waiting for, and the **Next step** appears by itself after the note. A reply wait that never moves, or a card that needs a reload, is a failure to note.

### 4.9 Process: agent step and what Ask Jooby found

Follow [the platform health review](../Process/Scenarios/platform-health-review/index.md) and the [Ask Jooby walk through](../AskJooby/WalkThrough.md) on `PRC-CLOSE-2`.

| Do | Expect |
|---|---|
| Start *Platform health review* from Decide on `PRC-CLOSE-2`, naming an address to tell. | With Ask Jooby on, the agent step answers (it is pinned to the `process-observer` agent) and the process either ends at *No action needed* or waits at *Review the platform summary*. With Ask Jooby off, the step records *Ask Jooby is not switched on* and the process carries on down the error path to the same review task. |
| Open **Next step** on the case. | The dialog begins with **What Ask Jooby found**: its answer, a plain statement when Ask Jooby was unavailable, a warning when it did not finish, and a link to its run. |
| Open the run link, and from the run page the link back to the instance. | The run page opens in the runs monitor; the instance page links to the run. |
| Open the two seeded instances on `SMK-CL-ALL-OPEN-01` and `SMK-CL-ALL-DONE-01`. | They show the answer and run link of the captured turn. They cannot be completed, since they have no engine instance. |

**Known:** the step's answer is shown on the Next step dialog, the instance page and the runs monitor. It is not written as the case's recommendation card: that card belongs to the separate Case agent feature.

### 4.10 Ask Jooby: chat, plan, routing

Explained in [Ask Jooby](../AskJooby/index.md), [The plan and the anchor](../AskJooby/TurnPlan.md) and [Routing and context](../AskJooby/RoutingAndContext.md). Open `/ask-jooby`. Needs a model key for the live questions; the seeded conversations need none.

| Do | Expect |
|---|---|
| Open the conversation history and a seeded conversation, for example *Find a case by its key*. | The questions, tools, hand-overs and answers as captured, with provenance notes (scripted or live, and the corpus build). |
| Ask *Where does case SMK-CL-ALL-OPEN-01 stand?* | The chat shows a plan, a hand-over line carrying the route and how it was decided (a rule for an unmistakable ask), and an answer. |
| Ask something clearly about the process engine, for example *How many process instances are waiting?* | A deterministic route straight to the process specialist, not a long chain of hand-overs, and few tool calls. |
| Ask a follow-up outside that specialist, for example *Which sanctions lists do we screen against?* | The route moves; a decline or an uncertain route is not carried to the next message (see *When a route goes wrong*). |
| Ask something vague. | A plan, at most the documentation searches the settings allow (16 by default), and an answer or a clearly worded stop. |
| Start a long question and press **Stop**, then another and send guidance while it runs. | The turn stops with *Stopped by request*; guidance is taken at the next step. |
| Finish a turn that ended on a limit, then choose **Continue**; mark another **Not what I asked**. | Continue resumes from where it stopped; the flag shows on the runs monitor as a badge. |

### 4.11 Ask Jooby: runs monitor, turn health, effort

Explained in [The runs monitor](../AskJooby/RunMonitor.md) and [Turn health](../AskJooby/TurnHealth.md). Open `/administration/ask-jooby/runs` (Administration, Governance, Ask Jooby runs).

| Do | Expect |
|---|---|
| Read the list. | Every turn, with state, duration, tokens, cost, tool calls and a health chip. |
| The list shows 25 turns newest first, and the seeded conversations are newer than the demonstration turns, so choose **Older** once. Open the turn *Tell me everything the platform can say about structuring* (`ASKEXTREME`). | Peak effort **Extreme**, level **Watching**, the tree of specialists, the path view and the reasons. |
| Open `ASKHEAVY`. | **Heavy**, with the measure that made it so. |
| Run a live turn and watch the chip in the chat. | Every turn is graded for effort (there is no exemption for any kind of turn), and the chip names the level and the effort. |
| Open a turn from a process agent step. | A link to the process instance. |

The tuning page, [Tuning](../AskJooby/Tuning.md), lists the applied settings: `AskJoobyMaxSearchesPerTurn` 16, `AskJoobyEffortHeavyRagSearches` 4 and `AskJoobyEffortHeavyToolCalls` 10. Check them on the settings page below.

### 4.12 Ask Jooby: settings, capabilities, golden asks

| Do | Expect |
|---|---|
| Open `/administration/ask-jooby-settings` (Administration, Platform, Ask Jooby settings). Explained in [Settings](../AskJooby/Settings.md). | The catalogue of settings grouped by area, with the value in force, a history and the three tuned defaults above. Change one value: it is versioned, and the next turn's settings stamp on the monitor records the new version. |
| Read [Capabilities](../AskJooby/Capabilities.md). | 53 rows over 14 areas, each *can*, *partly* or *cannot*, and the ranked gaps. |
| Read [Golden asks](../AskJooby/GoldenAsks.md) and [Seeded conversations](../AskJooby/SeededConversations.md). | A corpus of golden asks and how to run it; a live run needs your key and a spend cap. |

### 4.13 Embedding cost

On a live turn that searched the documentation, open the turn on the runs monitor. **Expect** a total cost. **Failure looks like** an empty total on a turn that searched: the embedding band is missing, see [Pricing the calls](../AskJooby/Settings.md#pricing-the-calls). **Set the placeholder:** a fresh database seeds the embedding fee at **0.01 per million tokens**, which is a stand in, not the provider's price. Update the row of `AskJoobyEndpointFee` with `EndpointKindId` 2 from your provider's price list.

### 4.14 Settings and environment pages

Open [Environment variables](../Concepts/EnvironmentVariables/index.md) beside the running container's environment and check that the process settings (`EnableProcess`, `ProcessEngineUrl`, `ProcessWorkerEnabled`), the Ask Jooby endpoints and the wire settings listed there are the ones in force. **Failure looks like** a variable that the page does not list, or a default that differs from what the running application reports.

### 4.15 Documentation checks

Read the pages this guide links to beside the running application and note any sentence that describes something you cannot find, or a screen that differs from its screenshot. A page whose screenshot is missing shows only its text.

## 5. Known gaps and open decisions

These are known and are not failures of the checklist.

| Item | State |
|---|---|
| **LZ4 on the wire** | Decided: the code keeps LZ4 support and the default `WireMessagePackCompression` is now `None`, so responses are compressed once by `WireHttpCompression` (brotli or gzip) and the browser decodes them natively. Check a MessagePack response in DevTools: no `X-Wire-Compression` header and a `content-encoding` of `br` or `gzip`. |
| **Translations** | The nine locales have the same keys. Arabic, Hindi, Georgian and Urdu are machine drafted for the latest strings and need a native review; French, Indonesian, Polish and Swedish ideally too. |
| **Case recommendation** | Settled: a process agent step does not write the case recommendation. Its answer is on the Next step dialog, the instance page and the runs monitor. |
| **Routing, in-turn re-run** | A declined or uncertain route protects the next message only. An in-turn re-run on another specialist is not built. |
| **Live seeds against a stale retrieval corpus** | The 14 live conversations were captured against corpus build `rag-117683:43c9b917d739`, dated 20261018, which lacks the newest documentation and code; six were captured before the routing and SQL changes. They are to be captured again after the corpus is rebuilt. |
| **Cost placeholder** | The embedding fee of 0.01 per million tokens is a placeholder to set from the provider's price list. The router's own embedding calls are not priced. |
| **Needs your action and `?wf=`** | The panel is not scoped by the workflow filter on the Cases page, since tasks carry no workflow. |
| **Macro that changes status** | A macro that changes status or closes surfaces a step or checklist refusal as a server error, as checklist refusals do today. |
| **Call activities** | A child process blocks a close only if it inherits the case's business key. |
| **Per recipient email language** | Task email is in one language per tenant; a per user preference is not stored. |
| **Drift and relevance** | Drift thresholds are conservative and unmeasured, the relevance floor is off, and the on-task check has no corpus to measure against. |
| **Timing test** | `PenTestSqlGate.ValidationCostGrowsLinearlyWithStatementSize` is a known timing flake. |
| **Rider lint and review** | Not run on this branch. |
| **Screenshots** | The process and Ask Jooby pages are illustrated, except the live Stop and guidance controls and the Continue control, which only exist on a turn that is running. Thirty screenshots on other pages (Exhaustive training, case triage, typed diaries, activations and a few more) have not been rendered, so those pages show only text. The scenario screenshots of Needs your action and Process instances show the whole seeded demonstration, not only the rows of their own scenario, and the screenshot of what Ask Jooby found was taken against a scripted stand-in model, which its text says. |

## 6. Before you report a failure

1. Reproduce it on a case that has not been used before; a seeded case is single use.
2. Note the user, the case key and the time, and read the case's **Events** and the process instance page: most "nothing happened" reports are a step waiting for a person or a timer.
3. For Ask Jooby, open the turn on the runs monitor and read its path, health and stop reason before judging the answer.
4. Never put a key, password or token in the report.
