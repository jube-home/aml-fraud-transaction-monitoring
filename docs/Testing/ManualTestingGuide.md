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

To test an upgrade of an existing database, and not a database built from nothing, follow [Upgrading from the previous release](../GettingStarted/Upgrading/index.md), which lists what to do and how to check each change.

## 2. Who to sign in as

| User | Password at first | What it is for |
|---|---|---|
| `Administrator` | `Administrator` | Everything. Every permission is held, so use it for the happy paths and for administration pages. You are made to change the password at first sign in. |
| `Reviewer` | None. Set one as `Administrator` first. | The second person for four eyes steps, a reviewer of decisions and model changes. It has its own role, Process Reviewer, holding the same permissions as Administrator, so changing Administrator's role never changes what Reviewer may do. |
| `Supervisor` | None. Set one as `Administrator` first. | Holds every permission of Administrator except the three process authoring and approval ones, so it holds the supervision permission 18 and the override permission 71 but cannot draw or approve a process. |
| `Analyst` | None. Set one as `Administrator` first. | An ordinary analyst with only a handful of permissions and neither 18 nor 71, for testing what is refused. |

`Reviewer`, `Supervisor` and `Analyst` are seeded with a password that nobody knows, so none of them can be signed in to until a password is set. Sign in as `Administrator`, open Administration, then Platform, then Security, then Users, choose the user and choose Temporary password on the Sign-in tile: a one time password is shown once, and the user is made to change it at first sign in. Do this for the users you need before a step says to sign in as one of them.

Use two browsers, or one normal and one private window, whenever a step says "as a second person": a session is per browser, and a four eyes step is only testable with two people. The accounts and the roles behind them are explained in the [Analyst's guide](../Process/AnalystsGuide/index.md) and the seeded roles in [Smoke Test Seed Data](SmokeTestSeedData.md).

## 3. The seeded data to use

| Seed | Where it is | What it is for |
|---|---|---|
| `PRC-CLOSE-1` to `PRC-CLOSE-4`, `PRC-REOPEN-1` and `-2`, `PRC-HOLD-1` and `-2`, and one `PRC-` case for each scenario. These are made by the application's first boot pass and only with `EnableProcess` on (and `ProcessLibraryInstall` left at its default of True); an installation started with processes off has none of them | Cases, search the case key | One case per [scenario](../Process/Scenarios/index.md), each with the exact buttons to press. `PRC-CLOSE-2` also carries the platform health review offer. `PRC-CLOSE-3` has a running *Request information* instance, so it has an open next step. |
| `SMK-` cases (191 scenarios, 242 cases) | Cases, search `SMK-` | The awkward cases: held by someone else, incomplete checklist, held payment. `SMK-CL-ALL-OPEN-01` has every checklist item open, `SMK-CL-ALL-DONE-01` has all done. See [Smoke Test Seed Data](SmokeTestSeedData.md). |
| 24 library processes and 26 scenario processes | Administration, Processes, Process definitions | Approved, ready to start. See [Walk throughs](../Process/Walkthroughs/index.md). |
| Two platform health review instances | Case `SMK-CL-ALL-OPEN-01` (waiting at *Review the platform summary*) and case `SMK-CL-ALL-DONE-01` (ended at *No action needed*) | Records only, with no engine instance behind them, so they show the Ask Jooby step's answer and the link to its run but cannot be completed. |
| 28 seeded Ask Jooby conversations | Ask Jooby, conversation history, signed in as `Administrator` | 14 scripted, 14 live. See [Seeded conversations](../AskJooby/SeededConversations.md). |
| Heavy and Extreme turns | Administration, Ask Jooby, Ask Jooby runs | Two demonstration turns, `ASKHEAVY` (11 tool calls) and `ASKEXTREME` (23 tool calls, 9 specialists), for the turn health badges. |
| Results captured from real use: two Agent replays, two backtests, entity risk proposals in every state, governance statements, Ask Jooby setting and prompt addition history, holidays and saved journal views | Each feature's own page | Pages that used to open empty now open on what the feature itself produced. See [Demonstration Data Captured from Real Use](ExecutedSeedData.md), which lists each with a walk through and states what is still not seeded. |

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
| Choose **New process**, or open a definition and then one of its versions from the version list. | The editor, as the record's own properties: name and key, **Start from**, **Try it** and **Save**, the palette on the left (only steps the guard allows), the step panel on the right, and the **Checks** and **Try it** tabs under the drawing. |
| In the editor, **Start from** a library process, give it a new name, add a person step and leave its instruction empty. | The **Checks** tab names the step missing an instruction, and selecting the check selects the step. Saving a version with an empty person step is refused. |
| Fill it in, **Try it** (dry run), then **Save**. | The dry run walks the drawing without side effects; the save creates a new numbered version that a second person can approve. You cannot approve what you submitted. |
| Delete a version you created. | A confirmation (the button is red), then the version is gone from the list. It is a logical delete. |
| Open **Process hooks** (`/administration/processes/hooks`). | Hooks start processes from events, shown as a DTO-led form. See [hooks](../Process/DesignersGuide/index.md#starting-a-process-hooks). |
| On a case workflow status, open the **Offered processes** card, then the **Processes** card. | Offered processes lists what an analyst may start by hand. **Processes** is an ordinary grid of bindings with a New button: choose what the process does (start when used, or decide a status move), the process, and whether it is enabled. The same grid of bindings sits on a model (approval of its changes), a form, a macro and an action. A case workflow has one combined **Processes** card instead, described in section 4.18. |
| On an Activation Rule of a model, switch on **Start a process** in the Process group and choose an approved process. Approve and synchronise, then post a transaction that matches the rule. | The **Process** select appears only with the switch on, and is required then. After a match a process instance is listed on **Process instances** with the transaction's entry Guid as its business key, no case, and started via activation rule. **Asynchronous queue balance** shows a **Process** column. Not started for a shadow rule, a suppressed activation or with `EnableProcess` off. |

**Failure looks like:** the editor opens blank for a saved version; a guard refusal that names no step; a delete that leaves the process listed; a process select shown with the switch off; an activation rule match with no instance and no emission.

### 4.3 Process: instances, tasks, status, map, calendar, email

Explained in the [Operator's Guide](../Process/OperatorsGuide/index.md) and the [Analyst's Guide](../Process/AnalystsGuide/index.md).

| Do | Expect |
|---|---|
| Administration, Processes, **Working hours** at `/administration/working-hours`. | The business hours calendar that overdue and idle checks count in. |
| **Process instances** at `/administration/processes/instances`, open one. | A list headed *Process instances*, and an instance page with its diagram (green done, blue dashed now, red failed), its steps in order and, for an Ask Jooby step, a link to the run. |
| **Process status** at `/administration/processes/status`. | Engine reachable, the backlog, the step outcomes, dead letters and incidents, and a **Decisions waiting** grid (empty until section 4.5 leaves a request waiting). |
| **Process map** at `/administration/processes/map`. | Which processes call which, and what starts each. |
| `/tasks` (*Tasks without a case*) and the **Needs your action** panel on `/cases`. | Open steps waiting for you, as the shared data grid with a **Refresh** button in the heading. |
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
| In browser A, stop the server's network (or sleep the laptop) and restore it. | The page catches up by itself when the connection returns and when the window gets focus. Restart the application instead of cutting the network, and the page does the same once the server is back, without a reload. |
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
| Ask one of the questions of the specialists for records, for example *Which suppression requests are still waiting for approval*, *Which models have no governance statement*, *What would erasing this customer's data meet* or *How many transactions are dead in the inbound queue*. | A hand-over straight to the specialist that holds the tool (for example `case-suppression-requests`, `model-governance`, `erasure-requests`, `inbound-queue-admin`), the pill reading as the name of the tool where it has no sentence of its own, and an answer from its tools. A write asks you to confirm first. | A long chain of hand-overs, or a write made without confirmation. |
| Ask something vague. | A plan, at most the documentation searches the settings allow (16 by default), and an answer or a clearly worded stop. |
| Start a long question and press **Stop**, then another and send guidance while it runs. | The turn stops with *Stopped by request*; guidance is taken at the next step. |
| Finish a turn that ended on a limit, then choose **Continue**; mark another **Not what I asked**. | Continue resumes from where it stopped; the flag shows on the runs monitor as a badge. |

### 4.11 Ask Jooby: runs monitor, turn health, effort

Explained in [The runs monitor](../AskJooby/RunMonitor.md) and [Turn health](../AskJooby/TurnHealth.md). Open `/administration/ask-jooby/runs` (Administration, Ask Jooby, Ask Jooby runs).

| Do | Expect |
|---|---|
| Read the list. | Every turn, with state, duration, tokens, cost, tool calls and a health chip. |
| The list shows 25 turns newest first, and the seeded conversations are newer than the demonstration turns, so choose **Older** once. Open the turn *Tell me everything the platform can say about structuring* (`ASKEXTREME`). | Peak effort **Extreme**, level **Watching**, the tree of specialists, the path view and the reasons. |
| Open `ASKHEAVY`. | **Heavy**, with the measure that made it so. |
| Run a live turn and watch the chip in the chat. | Every turn is graded for effort (there is no exemption for any kind of turn), and the chip names the level and the effort. |
| Open a turn from a process agent step. | A link to the process instance. |
| Choose a **State**, then a **Stop reason**, then a **Health badge** from the filter row. | Only turns in that state, that ended for that reason or that raised that badge. Choosing each from its list always names a value that exists; none is ever ignored. | A filter that changes nothing, or a 400 for a value chosen from the list. |

The tuning page, [Tuning](../AskJooby/Tuning.md), lists the applied settings: `AskJoobyMaxSearchesPerTurn` 16, `AskJoobyEffortHeavyRagSearches` 4 and `AskJoobyEffortHeavyToolCalls` 10. Check them on the settings page below.

### 4.11a Ask Jooby: conversation history and conversation search

Explained in [Searching Ask Jooby conversations](../AskJooby/ConversationSearch.md). The first three rows are done on `/ask-jooby`, the rest on `/administration/ask-jooby/conversations` (Administration, Ask Jooby, Ask Jooby conversations), signed in as a user holding permission 91.

| Do | Expect |
|---|---|
| On `/ask-jooby`, read the list of conversations on the left as the user the case narrative job runs as, usually Administrator. | Only conversations a person started. No conversation started by the case narrative, the case triage or a process step is listed. |
| With more than fifty conversations, scroll the list to its foot. | The next fifty are fetched and added beneath, and again at the next foot, until none are left. Nothing is repeated or skipped. A failure shows as a list that stops growing while **Older conversations** remains. |
| Type a word that was said in an old conversation, but is not in its title, into **Search conversations**. | After a short pause the list shows the conversations where the word was used in the title or in anything said. Typing only punctuation shows **No conversations match.** |
| Open Administration. | A fifth hub, **Ask Jooby**, holding the cards Ask Jooby settings, Ask Jooby conversations and Ask Jooby runs. Platform no longer holds Ask Jooby settings and Governance no longer holds Ask Jooby runs. |
| Open Ask Jooby conversations and read the list. | Every conversation of the tenant, newest first, with its user, what started it, its number of messages and turns, and the start of its first question. |
| Set **Started by** to Case narrative and choose **Apply**. | Only the conversations of the case narrative job. Opening one shows a link to its case. |
| Type a word into **Words in the title or the conversation** and choose **Apply**. | Only conversations where the word was used, with the words around the first match shown and the match marked. |
| Delete a conversation of your own on `/ask-jooby`, then set **Kept or deleted** to Deleted and choose **Apply**. | The deleted conversation is listed with a **Deleted** mark. Opening it shows who deleted it and when, and the whole of what was said. |
| Open any conversation, switch on **Show the working**, then choose **Download chat transcript**. | The questions and answers as plain text, oldest first, then also each step Ask Jooby took. A Markdown file is downloaded. Nothing on the page can be typed into or changed. |
| Sign in as a user without permission 91 and open `/administration/ask-jooby/conversations`. | A message that the permission is not held, and no list. |

### 4.12 Ask Jooby: settings, capabilities, golden asks

| Do | Expect |
|---|---|
| Open `/administration/ask-jooby-settings` (Administration, Ask Jooby, Ask Jooby settings). Explained in [Settings](../AskJooby/Settings.md). | The catalogue of settings grouped by area, with the value in force, a history and the three tuned defaults above. Change one value: it is versioned, and the next turn's settings stamp on the monitor records the new version. |
| Read [Capabilities](../AskJooby/Capabilities.md). | 84 rows over 14 areas, each *can*, *partly* or *cannot*, and the ranked gaps. |
| Read [Golden asks](../AskJooby/GoldenAsks.md) and [Seeded conversations](../AskJooby/SeededConversations.md). | A corpus of golden asks and how to run it; a live run needs your key and a spend cap. |

### 4.13 Embedding cost

On a live turn that searched the documentation, open the turn on the runs monitor. **Expect** a total cost. **Failure looks like** an empty total on a turn that searched: the embedding band is missing, see [Pricing the calls](../AskJooby/Settings.md#pricing-the-calls). **Set the placeholder:** a fresh database seeds the embedding fee at **0.01 per million tokens**, which is a stand in, not the provider's price. Update the row of `AskJoobyEndpointFee` with `EndpointKindId` 2 from your provider's price list.

### 4.14 Settings and environment pages

Open [Environment variables](../Concepts/EnvironmentVariables/index.md) beside the running container's environment and check that the process settings (`EnableProcess`, `ProcessEngineUrl`, `ProcessWorkerEnabled`), the Ask Jooby endpoints and the wire settings listed there are the ones in force. **Failure looks like** a variable that the page does not list, or a default that differs from what the running application reports.

### 4.15 Documentation checks

Read the pages this guide links to beside the running application and note any sentence that describes something you cannot find, or a screen that differs from its screenshot. A page whose screenshot is missing shows only its text.

### 4.16 Finding cases: the find box

Explained in [Working Case Queue and Tabs](../Configuration/CaseManagement/WorkingCaseQueueAndTabs/index.md). Use the [smoke seed](SmokeTestSeedData.md) cases (`SMK-` keys), and the [scale seed](ScaleSeeding.md) if you want volume.

| Do | Expect | Failure looks like |
|---|---|---|
| On `/cases`, type `SMK-RK` in **Find a case**. | After a short pause the list narrows to cases whose key value contains it, ignoring capitals. | The list not changing, or showing every case. |
| Type `acc` and look under the box. | A short list of field names from the Workflow that match, such as `AccountId`. **Tab** completes the first one with a colon; arrows move; **Enter** takes the highlighted one; **Escape** closes. | Suggestions for a value after a colon, or a list that stays open after Escape. |
| Type `AccountId:SMK-RK-LANE`, then `BillingCountry:GB`. | Each narrows by that field of the case key or the payload. `billingcountry:gb` in lower case works the same. | A field typed in the wrong case finding nothing. |
| Type `BillingCountry=GB`, then `BillingCountry=g`. | The first matches whole values; the second finds nothing. Exact matches are sensitive to capitals in the value. | |
| Type `BillingCountry:GB Channel:web ACC` and then `Name:"john smith"`. | Every term must match; quotes keep a value with spaces together. | A term being ignored silently. |
| Type `'; drop table "Case"; --` and `100%`. | No results and no error. | An error page or a server error toast. |

### 4.17 The case page after the simplification

Explained in [Seeing where a case stands](../Process/AnalystsGuide/index.md#seeing-where-a-case-stands). Use a case with several running processes, for example the case your seed gave several (`/cases/2178` in the demonstration data; your number differs).

| Do | Expect | Failure looks like |
|---|---|---|
| Open the case and read **Processes on this case**. | Overdue and waiting-on-a-person processes come first. Several running processes of the same kind are folded into one line with a count, for example **Request information, 2 running**; opening it shows the individual cards. | Every process as its own card in no particular order. |
| On a case with a pending decision (for example a close held for review), compare the card and the right hand pane. | The process behind the decision is one line, **is the decision waiting in Decide**, with **Go to Decide**, which scrolls to the banner. There is no second full card for it. | The same decision described in full in two places. |
| Open a process card that made decisions. | **Decisions this process made** sits inside the card. The case level **Decision log** lists only decisions with no card. **Process instance N** opens in a new tab. | A decision shown twice, or the link replacing the case page. |
| Read the **Decide** pane. | Actions in two groups, **Actions** and **Start**; forms and macros inside **Forms and macros (n)** (open when there are three or fewer); Journal, Linked cases and Regulatory reports under **More on the record**. A pending decision shows its headline, who asked and **Withdraw**, with the rest under **Details**. | Everything in one long column, or the banner showing eight lines of detail at once. |
| Compare the page states: sign in with a user without permission 1, load a case that does not exist, and stop the API. | A red alert with an icon for the refusal and for the failure, a skeleton while loading, and a **Back to cases** button that is the same on every page. | A bare line of text, or a spinner on one page and a skeleton on another. |

### 4.18 The workflow and model pages, and the administration pages

| Do | Expect | Failure looks like |
|---|---|---|
| Open `/models?path=EntityAnalysisModel:1,CaseWorkflow:1`. | One **Processes** card replaces Process hooks, Processes and Offered processes. It opens three rows: **Starts by itself**, **Offered to analysts**, **Decides an action**, one open at a time. Hooks and bindings read as sentences, with decision names rather than numbers; **Add** and **Edit** open the forms in place. | Three separate cards, or a number where a decision name should be. |
| As one user, create a model with **Active** on, a name, an entry name and path, and a reference date. Without synchronising, call `POST /api/invoke/EntityAnalysisModel/{guid}`. | The call answers 404: the version is not approved, so the engine has not loaded it. | The model answering before it is approved. |
| Still without synchronising, sign in as a second user holding approval permission, open the model and **Approve**. Wait about 10 seconds, then call the endpoint again. | The call no longer answers 404. The Synchronise all models pane shows the instance as **Synchronised** with a new time, though nobody requested a synchronisation. | Still 404 after a minute, or the approval needing a manual synchronisation first. |
| Create a second new model with **Active** off, have it approved, and wait. | The endpoint stays 404, because an approved model that is not Active is not loaded. | The inactive model answering. |
| Edit the approved model (change a cache value) and save without approving. Check the synchronisation time. | It does not move. The change is invisible to the engine until a second user approves it, after which the time moves within about 10 seconds. | A synchronisation on save, or the change taking effect before approval. |
| Open `/models` and look at the table. | Three seeded models: Detailed Account Financial Transactions, Detailed Account Financial Transactions (XML) and Inline Script Events (Demonstration), each Active and Approved. | The XML twin missing, or not Active, or awaiting approval. |
| Open the XML twin. In the Entry & Reference Date group find **Payload format**. | A radio with JSON and XML, XML selected; **Entry path** reads `/Transaction/TxnId` and **Reference date path** `/Transaction/TxnDateTime`. Open **Request XPath**: the paths read `/Transaction/AccountId` and so on, and there are 65 of them. | A path still starting `$.`, JSON selected, or a field labelled Entry x path. |
| Post an XML transaction to `http://localhost:5001/api/invoke/EntityAnalysisModel/5a1c0b7e-2f4d-4c63-9e1a-7d3b2c4f8a91` with your API key and the body `<Transaction><TxnId>XML-1</TxnId><TxnDateTime>2026-11-22T10:00:00</TxnDateTime><AccountId>A-1</AccountId><CurrencyAmount>123.45</CurrencyAmount><IP>8.8.8.8</IP></Transaction>`, whatever Content-Type the tool sends. | 200 with Content-Type `application/xml`. The body begins with an XML declaration and a `Response` root holding `EntityInstanceEntryId` of `XML-1`, `ReferenceDate`, `Payload` with `AccountId` of `A-1` and `CurrencyAmount` of `123.45`, and the Dictionary, TtlCounter, Abstraction and Activation sections. | JSON in the response, a 400, or the Payload empty. |
| Post the same transaction as JSON to the JSON model, `http://localhost:5001/api/invoke/EntityAnalysisModel/90c425fd-101a-420b-91d1-cb7a24a969cc`. | 200 with Content-Type `application/json`, and the same Payload values as the XML response. | A different value in the Payload between the two. |
| Post the JSON body to the XML twin, and the XML body to the JSON model. | Each answers 400. The XML twin answers `application/xml` with the body `Malformed XML in POST body.` inside a `Response` element, and the JSON model answers `application/json` with `"Malformed JSON in POST body."`. | A 500, a parser message, or the wrong format of error. |
| Post a body beginning `<!DOCTYPE Transaction [<!ENTITY a "x">]><Transaction><TxnId>&a;</TxnId></Transaction>` to the XML twin. | 400, nothing expanded and nothing read from a file or the network. | A 200, or the entity appearing in a response. |
| Post the XML transaction to the same address with `/Async` on the end, then call `GET /api/invoke/EntityAnalysisModel/Callback/{guid}` with the GUID the token returns. | The token is a small `Response` XML document with `application/xml`, and the callback returns the full XML response with `application/xml`. | The callback returning JSON for the XML model. |
| In the XML twin change **Payload format** to JSON, change **Entry path** to `$.TxnId` and **Reference date path** to `$.TxnDateTime`, and save. | Refused with `The payload format cannot be changed while 65 active request path(s) are not valid for the new format: ...`, naming the first ten Request XPaths and counting all of them, because their paths are XPath. The model is unchanged. | The save accepted, or the message missing the count or the names. |
| Deactivate three of those Request XPaths (leave their paths as they are), approve them, then repeat the save. | Still refused, now naming the remaining active ones and counting 62. | The inactive ones still counted. |
| On a JSON model with a few Request XPaths (create a new one if the seeded model is in use), deactivate every one that is active, approve them, then change **Payload format** to XML with Entry path `/Transaction/TxnId` and Reference date path `/Transaction/TxnDateTime`, and save and approve. | Allowed. Open each Request XPath: a path such as `/Transaction/AccountId` is now accepted, a path such as `$.AccountId` is refused with `The path is not a valid XPath expression.`, and with a valid path the Request XPath can be made Active again. | The model refused when nothing active is left, or a JSONPath accepted for the XML model. |
| Change the Payload format of a model to the same value it already has, or leave it unsent, with a Request XPath that is not valid for the format. | Saved. The check is made only when the format changes. | The save refused for the Request XPath. |
| Create a new model, choose **Payload format** XML, give Entry path `$.TxnId` and Create. | Refused: Entry path is not a valid XPath expression. With `/Transaction/TxnId` it is accepted. | The save accepted, or the field marked required for no reason. |
| On the XML twin open **Inline Scripts**, create one from the fixed JSON shape example on the Inline Scripts documentation page, replacing its `SetResponse` line with `context.SetResponse("<Decision ref=\"" + (string)context.ResponseJObject["EntityInstanceEntryId"] + "\"/>", "application/vnd.vendor+xml");`, switch it **Active**, and have a second user approve it. Wait about 10 seconds, then post the XML transaction to the XML twin again. | 200 with Content-Type `application/vnd.vendor+xml` and the body `<Decision ref="..."/>` carrying the transaction identifier, instead of the platform `Response` document. | The platform `Response` document still answering, a 500, or the Content-Type still `application/xml`. |
| With that script in place post the async form (`/Async`) and fetch the callback. | The token is the small platform `Response` XML document; the callback returns the `Decision` body with its Content-Type. | The token already carrying the `Decision`, or the callback returning the platform document. |
| Post a malformed XML body to the same model. | 400 as before, with `Malformed XML in POST body.` in a `Response` element and Content-Type `application/xml`; the script plays no part. | The error arriving as a `Decision`. |
| Edit the script so ExecuteAsync throws (add `throw new System.Exception("x");` as its first line), approve it, wait and post again. | 200 with the platform `Response` XML as if there were no script, and an ERROR in the log naming the model, the invocation and the Response Inline Script. | A 500 or an empty body. |
| Query the archived transaction (the Cases journal or the Archive) for the call made with the script in place. | The transaction is the platform JSON with its Payload and activations, with no `Decision` in it. | The `Decision` stored in the archive. |
| Open an Inline Script of the XML twin from **Inline Scripts** and read its help (the Inline Scripts documentation page). | The page documents `XmlDocument` beside `JObject`, with the null test that tells a script which format it was given. | The page silent about XML. |
| From the repository run `dotnet run --project Jube.Sandbox`. | A first table listing every file under `Examples` with the events found on it, then one line for each event giving the item, the value before and after, and the example that changed it. The process ends with code 0. | A line reading `DOES NOT LOAD`, or an event with `no script` against it. |
| Insert `Jube.Sandbox/Examples/Scores/AbstractionCalculationGuardExample.cs` into the EntityAnalysisInlineScript table with LanguageId 2, register it in the default model, switch it **Active**, have it approved, wait about 10 seconds and post a transaction with Enable Response Trace on. | The response is as before, and `invokeTaskPerformance.stages.inlineScriptEvents` has an entry beginning `AbstractionCalculation.After:` for each calculation the method was called for. | No `inlineScriptEvents` element, or a 500. |
| Change the Code of that row so that the method returns `Task` in place of `Task<bool>`, and wait for the next synchronisation. | Compiled is 0 and CompileError names the method and says that it must return Task<bool>. The script loaded beforehand continues to be used. | Compiled left at 1, or the model no longer answering. |
| Insert `Jube.Sandbox/Examples/Enrichment/CustomerGroupCaseKeyExample.cs` in the same manner, register and approve it, then open an Activation Rule of the model, switch **Cases** on and open the **Case key** list. | `CustomerGroupId` is offered beside the Request XPaths. Saved with it, a transaction that matches the rule opens a case whose key is CustomerGroupId and whose value is the part of AccountId before the first dash, and the Case page shows the Journal for that key. | The property missing from the list, or the Journal empty for the case. |
| Open **Models** and choose **Inline Script Events (Demonstration)**, then open **Inline Scripts**. | 29 registrations whose names begin `Event example:`, each active and approved, each with a description naming the event it handles. | The model missing, or fewer registrations. |
| Post the request from the Inline Script Events documentation page to `/api/Invoke/EntityAnalysisModel/48a58c49-e820-73f8-0cef-8aa325e47965`. | 200. `Payload.Currency` is `USD`, the elevation is 6 in the Decline range with the content `Declined by VelocityDecline. Call the number on the back of the card.`, and `CreateCase` has the key `CustomerGroupId` with the value `GRP7`. A case with that key is on the Cases page. | The content naming another rule, the case keyed on AccountId, or `usd` in the Payload. |
| Post it again with `AccountType` set to `Staff`, then with `CurrencyAmount` set to `4.5`, then with `Channel` set to `Internal`. | Staff: no VelocityDecline activation and no `CreateCase`. 4.5: `HttpAdaptation.DeviceRisk` is 0.01 and the elevation is named Review. Internal: no activations. | A decline for the Staff account, or activations for the Internal channel. |
| Set the Environment Variable `EnableInlineScriptEvents` to False, restart and post a transaction with Enable Response Trace on. | No `inlineScriptEvents` element. The OTP of the Issue OTP Inline Script is still in the Payload, since PayloadEvent is not switched off. | The OTP missing. |
| Open `/models?path=EntityAnalysisModel:1`. | The top row is the options (Sample, Integrity) and the cards below follow the order in which the engine runs them, from Request XPath, then Svirfd, then Inline Functions, to Reprocessing, with **Processes** last. No **Where used** tile. | The Where used tile still in the pipeline, or Svirfd after Graph Recall. |
| Open **Integrity** on that model. | After **What it depends on** there is **Where used** (workflows and the processes attached); under **What is waiting for approval** there is **Approval process** (needs permission 85). | |
| Open `/administration/resolution`, `entity-risk`, `queue`, `governance`, `erasure` and `replay`. | Each is a panel with an icon and a count, a skeleton while loading, a red alert on failure, striped tables, labelled inputs, and coloured status badges. | An unstyled page, or an input without a label. |

### 4.19 Keyboard shortcuts and the journal columns

| Do | Expect | Failure looks like |
|---|---|---|
| Press `?` anywhere outside a field, or choose the keyboard button in the top bar. | A sheet lists every shortcut that works on the page you are on, grouped, with a find box. Hovering the keyboard button shows the shortcut for the sheet itself. | The sheet empty, or `?` typing into a field instead. |
| On `/cases`, press `W`. | The next case in the queue opens, as the **Next case** button beside its key cap says. | Nothing happening, or it firing while you type in the find box. |
| On `/cases`, press `J` (or the down arrow) three times, then `K` once. | An outline moves down the rows and back up one, the first press landing on the first row, and the list scrolls and pages to keep the row in view. It stops at the first and last row. | The cursor not moving, moving while you type in the find box, or the page scrolling as well. |
| With the cursor on a row, press `P`, then `Enter`. | `P` opens the peek of that row's case; `Enter` opens the full case page. | Either acting on a different row, or `Enter` firing while a button or link has the focus. |
| With the cursor on a row, press `X` twice. | The box at the start of the row ticks and the bulk bar shows one selected, then clears again. Past the selection limit a message says so. | The box not following the key. |
| Press `/` on the Cases list. | The focus goes to the find box and no slash is typed into it. Press `J` there: the letter is typed, the cursor does not move. | The slash appearing in the box. |
| On a case, press `W` again, then `G` followed by `C`. | `W` goes to the next case. After `G` a small panel lists what can follow; `C` returns to the Cases list. After a second with no key the panel goes away. | The panel staying open, or `C` alone acting. |
| On a case, press `G` then `3`. Then `G` then `1`. | The page scrolls to the third section (**Journal**) and its heading takes focus, so Tab goes into it; `G 1` goes back to the Dashboard. The numbers match the numbers in the sections index, which also says so under it. Numbers beyond the sections on the page do nothing. | The page jumping but focus staying where it was. |
| On a case, press `G` then `D`. | The page moves to the Decide pane and the first available action takes focus. The keys are shown beside the **Decide** heading. | |
| With focus in the Decide pane, press the down and up arrows, **Home** and **End**. | Focus moves control by control through the pane, and to its first and last control, without Tab. | Focus stuck on one tile, or landing on a control inside a collapsed group. |
| On a case, press `N`, **Esc**, `S`, **Esc**, `D`, **Esc**, then `X`. | Each key opens the dialog of the tile that shows that key cap (Add a note, Status, Diary, then the close confirmation), and **Esc** closes it. `T` takes or releases, `R` research, `C` checklist, `H` hold, `P` start a process, `.` the first next step. | A key cap with no effect, a key acting while you type in a field, or a key acting behind an open dialog. |
| On a case, press `[` and then `]`. | The sections index and the Decide pane hide and show; the buttons above them show their key. | |
| On a case, press `W` to go to the next case. | The new case opens and its title takes focus, so a screen reader reads where you are. | Focus left on a button that no longer exists. |
| Press `N`, choose an action, type a note and press **Ctrl+Enter** (⌘Enter on a Mac) from inside the note field. Then press `X` and **Ctrl+Enter**. | The note is added and the dialog closes; then the case closes. The keys are shown at the foot of the dialog and on **Close case**. Before an action is chosen **Ctrl+Enter** does nothing. | A dialog submitting while its button is disabled, or a new line typed into the note instead. |
| Open a Decide dialog and press `W`. | Nothing happens behind the dialog. | A case change under an open dialog. |
| On the Cases list open the peek, then open a journal drawer on a case, and press **Esc** once at a time. | Each press closes only the top layer. | One press closing everything. |
| Press **Ctrl+K** (⌘K on a Mac), or select the search bar in the top bar, to the left of the Ask Jooby button. | Focus moves to the bar and a list opens beneath it, under headings, listing what you can do here: the Decide actions for the case (take, note, research, status, checklist, diary, hold, close), each form, each macro, each offered process, the next steps, the shortcuts, and last the pages to go to, with the key of a command at the end of its line. It opens even while you are typing in a field. On a phone width the bar is a magnifier that widens across the top when selected. | Nothing opening, only the pages, or the pages listed above the work of the case. |
| Type `note`, then `alert`, then a part of a process or form name. | The list narrows as you type; a title that starts with the word comes before one that only contains it. Arrow keys move, **Enter** runs the highlighted one and the list closes, **Esc** closes it without running and puts focus back where it was. | The action running before the box closed, or the list not narrowing. |
| Run **Start the process …** from the box. | The start dialog opens with that process already chosen. | The dialog opening with nothing chosen. |
| Open the box again with nothing typed. | What you ran lately is at the top, under **Recent** (kept per browser for now). | |
| With a command highlighted in the box, press **Ctrl+Shift+3** (any digit 1 to 9). | The command shows that key beside it. Close the box and press **Ctrl+Shift+3** anywhere, even while typing in a field: the command runs. `?` lists your pinned slots under **Your quick slots**. | The key doing nothing, or the browser doing something with it. |
| Sign out, sign in on another browser and press the same chord. | The slot is still there: slots are kept on your account, not in the browser. | The slot missing after signing in elsewhere. |
| Pin a macro, then open a case in a Workflow that does not have it, and press the chord. | A short message says the command is not available here; nothing runs. | A different command running, or an error page. |
| In the box, highlight a pinned command and press **Ctrl+Shift+0**. | The pin is cleared and the chord does nothing again. | |
| Type a page name, for example `sanctions`. | **Go to Sanctions** takes you there; only pages your role can open are listed. | A page you may not open being listed. |
| On a case, open the **Journal**, drag a column to a new place, resize another and hide a third. Reload the page, then open the same Workflow's journal on another case. | The same order, widths and hidden columns return (they are saved per person and per Workflow, a moment after the change). **Reset** returns the defaults. A layout saved by the earlier version of the journal grid is read as the Payload lens. | Columns back in the default order after a reload. |

### 4.20 The case narrative

Explained in [Working Case Note](../Configuration/CaseManagement/WorkingCaseNote/index.md) and [Enable Narrative](../Configuration/CaseManagement/CreatingCaseWorkflows/index.md#enable-narrative). The demonstration data carries about 380 narratives, written by hand from each case's own facts and entered as **System**, not by a model: open demonstration cases (`ACC-S…` and the `SMK-…` cases of the example Workflow) and the recently reported closed ones. About one in eight open cases has two versions. The example Workflow has **Enable narrative** on; the three `Smoke:` Workflows do not.

| Do | Expect | Failure looks like |
|---|---|---|
| Open an open `ACC-S` case (for example `/cases/1826`; your number differs) and read **Notes and research**. | A narrative card at the head of the notes: three short paragraphs saying who, what, when and what the institution did, with no scores, rule names or model names. | An empty notes section, or scores and rule names in the text. |
| Open a case that has two versions. | The card shows **Version 2** and an earlier-versions line that opens the first. | |
| Open a closed, reported case. | The narrative ends with the report date and that the case was closed. | |
| With Ask Jooby enabled, leave the stack running past the next hourly cycle. | New versions are written only for open cases whose facts changed (a new transaction, a new analyst note or finding, a status change, or a new activation); the cases with a hand-written narrative gain a version from the model on the first cycle. Ask Jooby's own notes never trigger a rewrite. | A version written for a case nothing happened to. |
| Open an open case with a narrative. | The **AskJooby narrative** card at the top of the story, above the processes and Decide, showing the whole narrative with **Not yet approved**, its version, date and run, **Refresh narrative now**, **Approve and fix** and **Earlier versions**, and no narrative card among the notes. A closed case that never had a narrative, or a workflow with narrative off, shows no card at the top. | A card on a workflow with narrative off, no card on a case that has a narrative, or the same narrative shown a second time in Notes and research. |
| On the card in **Notes and research**, choose **Approve and fix**. | A **Fixed by** badge with your name and the time, the button changes to **Unfix**, the band says **Approved and fixed**, and **Narrative approved and fixed** appears in the case history. | The badge missing, or the history showing nothing. |
| With the narrative fixed, add an analyst note and wait for the next hourly cycle, then open **Earlier versions** and choose **Fix this version** on another version. | No new version is written while it is fixed, and fixing another version moves the badge to it so only one is ever fixed. | A new version written for a fixed narrative, or two versions fixed. |
| Choose **Unfix**, then **Refresh narrative now** (Ask Jooby on). | A message that the narrative is queued, the button shows **Refreshing**, and a new version appears within about a minute even if nothing in the case changed. Refresh on a fixed narrative is refused with a message to unfix it first. | The button offered when Ask Jooby is off, or a refresh on a fixed narrative. |
| Select the case in the Cases list so the peek opens. | The first lines of the narrative with a **Fixed** badge when it is fixed. | |

### 4.21 The Description of an entry

Explained in [Child Objects](../Navigation/ChildObjects/index.md). Every configurable entry, from an activation rule to a Case Workflow status, a list, a counter, a registry or a process hook, can carry an optional Description of up to 500 characters, shown in its form and used by Ask Jooby to understand what the entry is for.

| Do | Expect | Failure looks like |
|---|---|---|
| Open any rule, list, counter or Case Workflow record in **Models** and find **Description** in the first group of the form. | A text area, empty on an entry that has never had one. | The field missing from a type of entry, or two Description boxes. |
| Type a sentence, save, close the record and open it again. | The sentence is still there. On a Gateway Rule too, where the box once accepted text and threw it away. | An empty box after saving. |
| Type 501 characters and save. | The save is refused with a message that the Description may not be longer than 500 characters; 500 is accepted and so is an empty box. | The text silently cut, or a server error. |
| For an entry that is approved by a second person, change the Description, then look at its version history. | The version carries the Description it had. | A blank Description on the version that was edited. |
| Ask Jooby for the rules of the model and ask what one of them is for. | It answers from the Description without a second lookup. | It asks for the rule again, or says it has no description. |

### 4.22 Sign in, second factor and credentials

Explained in [Authentication](../Concepts/Authentication/index.md), [Users](../Configuration/Administration/Users/index.md) and [Outbound Host Policy](../Configuration/Administration/OutboundHostPolicy/index.md). Set `EnableMultifactorAuthentication` to True, `MultifactorAuthenticationProvider` to `Totp` and `MfaSecretEncryptionKey` to a long random value, and restart, before the first three rows. Use a user you created, and a second browser for that user.

| Do | Expect | Failure looks like |
|---|---|---|
| As `Administrator`, open Administration, Platform, Security, Users, open the user, and on the **Sign-in** tile choose **Reset authenticator** and confirm. | A dialog, *Give (the name of the user) this enrolment code*, shows a code of twelve letters and digits once, with **Copy**. Closing the dialog loses it, and a second reset shows a different code. | No code shown, or the same code after a second reset. |
| As that user, sign in with the password. At the Verification step choose **Set up an authenticator app** with no code, then with a wrong one. | Each is refused and no key is shown. Repeated refusals are counted against the address you are signing in from. | A key shown without the code. |
| Enter the code, in lower case and with the hyphens left out. | The QR code and the key are shown. Enter the six digit code from the app: you are signed in. | The code refused for its case or its hyphens. |
| With the QR code showing, type a wrong six digit code into **Verification code** and choose **Verify and continue**, then a code of five digits. | The wrong code gives *The details were not accepted* and the QR code stays; five digits gives the server's message that the code must be six digits, and the QR code stays. Neither signs you in. | The user signed in, or the QR code lost. |
| Close the browser tab before confirming, open the sign-in page again, sign in, and enter the same enrolment code. Then sign in with the user name, the password and a code from the first, abandoned, key. | A new QR code is shown, replacing the unfinished one; a code from the abandoned key is refused. | The same key shown again, or an abandoned key that confirms. |
| Sign out, then sign in again with the password and the code from the app. Use the very code you confirmed with. | The code that confirmed the authenticator is refused; a code from the next 30 second step signs you in. | The confirming code accepted a second time. |
| As `Administrator`, reset the authenticator of another new user twice, noting both codes. As that user enter the code of the first reset, then the code of the second, then the code of the second again. | The first code is refused because the second reset replaced it; the second is accepted once, and entering it again is refused. | An old or used code that still works. |
| As `Administrator`, open a Case Workflow, its **Release hooks** card, and save a hook whose **Credential variable** is `JUBE_HOOK_PAYMENTS`, and then one whose variable is `JUBE_HOOK_T1_PAYMENTS` (the number is the number of your tenant), each with a header name. | The first is refused with *The credential variable must be an environment variable name that starts with JUBE_HOOK_T, the number of the tenant and an underscore...* against the field. The second is saved. | A name without the tenant number accepted. |
| Give a user an API Key, call an API with it, then block the user as `Administrator`. Call again within five seconds, and again after ten. | The key is refused with 401 no later than `ApiKeyUserStateCacheSeconds` after the block. | The key still working after ten seconds. |

### 4.23 The screens added or changed most recently

These are the newest controls, so they are the least walked. Each row names the page that explains it. Sign in as `Administrator` unless a row says otherwise.

| Do | Expect | Failure looks like |
|---|---|---|
| Open `/override` as `Administrator` and narrow the browser window until the grid scrolls sideways. Explained in [Data Grids](../Navigation/DataGrid/index.md#row-buttons). Then open Cases, Administration, Platform, Security, API keys and a queue of pending approvals. | In every grid with row buttons the last column is titled **Actions**, stays fixed at the right edge (the left in Arabic) when the grid is scrolled, and holds the buttons with the plain ones first and any red one last: Open is plain, Approve green, Reject, Revoke and Delete red. Change the language to Polish and then Arabic: the header reads *Akcje* and *الإجراءات* and the column stays at the trailing edge, the left in Arabic. | A button column with no header, one that scrolls out of view, one that is not last, or an Open button in a different colour from the same button elsewhere. |
| As `Administrator`, open Administration, Platform, Security, Users, a new user, and on the **Sign-in** tile choose **Reset authenticator**. Give the code to that user, who signs in, chooses **Set up an authenticator app**, enters it, scans the QR code and enters the six digit code in **Verification code**. Before choosing **Verify and continue**, sign in as the same user in a second browser with the password and that same code from the app. Explained in [Authentication](../Concepts/Authentication/index.md#authenticator-app-totp). | The second browser is refused like a wrong code, because the authenticator is still pending. **Verify and continue** in the first browser signs the user in, and the user's authenticator is then confirmed: after signing out, the code that confirmed it is refused and the next one works. | The pending authenticator accepted at sign-in, or the confirm step asking the user to wait for the next code. |
| On `/cases`, with the Workflow Detailed Account Financial Transactions Cases, choose **OpenCasesNotLockedByCreatedDate** under Filters in the rail. Explained in [Case Workflow Filter](../Configuration/CaseManagement/CreatingCaseWorkflowFilter/index.md). | **Order** reads **As filter**. Scroll the grid sideways: after the list's own columns, and before **Actions**, come Payload.CurrencyAmount, Payload.BusinessModel, Payload.IP, Payload.Email, Payload.BillingAddress, Payload.BillingCountry and CreatedDate, the newest case first. | No columns after Status, or **As filter** missing from **Order**. |
| Choose **Newest first** in **Order**, then choose the filter again. Then choose **All cases**. | The filter's columns stay while the Order changes, and choosing the filter again returns **As filter**. **All cases** has no extra columns and **Order** offers no **As filter**. | The columns going when the Order changes, or **As filter** offered for a built in filter. |
| With the filter chosen, export the list to CSV. Explained in [Working the Cases Page](../Configuration/CaseManagement/WorkingCaseQueueAndTabs/index.md#exporting-the-list). | The file has the list's own columns followed by the filter's seven, under the same names. | The filter's columns missing from the file. |
| Open an open case you may use up, Decide, **Diary**. Set a date in **Falls due (UTC)**, then under **Suspend the case** choose **Suspended, open** for **On the diary date** and choose **Suspend**. Explained in [Working Closed, Diary Date and Suspend](../Configuration/CaseManagement/WorkingClosedDiarySuspend/index.md#suspend). | *The case is suspended.* The Diary lightbox then shows the Closed Status and the date the case returns in place of the form, with **Resume now**, which answers *The case is open again.* A case suspended open is still returned by the built in filters; one suspended closed is not. **Suspend** is disabled until a date is given. | No **Suspend the case** part in the Diary lightbox, or **Suspend** available with no date. |
| On an open case, Decide, **Status**. Choose the third star under the statuses and **Save changes**; open it again and press the third star once more, then **Save changes**. Explained in [Working Case Rating](../Configuration/CaseManagement/WorkingCaseRating/index.md). | The rating is kept as three, then cleared. **Save changes** becomes available when only the rating has changed. | No stars in the Status lightbox. |
| Models, the first model, **Lists**, open a list and its values. Choose **Download CSV template**, then choose the file under **CSV file of values** and **Upload**. The same on the **Dictionary** card. Explained in [Lists](../Configuration/Models/Lists/index.md) and [Dictionaries](../Configuration/Models/Dictionaries/index.md). | The template downloads, and after the upload the values of the file are listed, awaiting approval as any added value does. | No upload control beside the values. |
| Models, the first model, **Reprocessing**, open a saved Reprocessing Filter, then its **Reprocessing Instances** card, and choose **New**. Explained in [Reprocessing Instances](../Configuration/Reprocessing/ReprocessingInstances/index.md). | A request is listed with the Status **Not Allocated**, by name and not by number; with the engine on it moves through **Allocated**, **Initial Count** and **Processing** to **Completed**. A second **New** while one is uncompleted is refused. **Delete** removes a request. | A number in the Status column, or no card on the filter. |
| On a Case Workflow, open a record of the **Form validators** card, and an item of a checklist (the **Items** card of a checklist). Explained in [Case Workflow Form Validator](../Configuration/CaseManagement/CreatingCaseWorkflowFormValidator/index.md) and [Case Workflow Checklist](../Configuration/CaseManagement/CreatingCaseWorkflowChecklist/index.md). | A panel **Try this validator**, and **Try this item** on the checklist item, each with **Run the test** and the outcome beneath. | No panel on the record. |
| Open a trained Exhaustive Adaptation of the first model and use the **Active** switch in its status band. Explained in [Training Configuration](../Configuration/ExhaustiveAdaptation/TrainingConfiguration/index.md). | The switch changes and stays changed after a reload. Without permission 16 it is disabled. | The switch snapping back with no message. |
| Open **Graph**, the Demonstration payments network, draw AccountId `ACC-441` at 1, 2 and then 3 hops, at least two minutes after the application started. Explained in [Exploring a Graph](../Configuration/Graph/ExploringAGraph/index.md). | 21 nodes at one hop and 77 at two, the toolbar reading one hub hidden. Three hops is refused above the canvas with *The network is too large to draw legibly (247 against a maximum of 150). Lower the render cap or the number of hops.* and **Try again**. | 22, 78 or 248 after the first two minutes (the hubs were not worked out), or an error page for three hops. |
| With processes on, open Administration, Processes, **Process instances**, open an instance from its process name, then go back to the list. | The instance page opens, and the list returns: the page changes each time with the address. | The address changing while the page stays the same. |
| Start the stack once with `DockerComposeEnableProcess=False` and open `/tasks` and each page of Administration, Processes. Explained in [Processes](../Process/index.md). | Each shows **The process engine is off** with how to turn it on, and nothing else about cases changes. | A page of failed requests, or a blank page. |
| With Ask Jooby on and a model key, ask for a change that needs approval, for example a note on a case, and leave the **Approve** and **Decline** card unanswered. Reload the page, or restart the application, and open the conversation again within 30 minutes. Explained in [Ask Jooby](../AskJooby/index.md). | The card is offered again, and **Approve** lets Jooby make exactly that change once. After 30 minutes it is not offered. | The card gone after a reload, or the change made twice. |
| Open the Network tab of the browser's developer tools, filter on `WireSchema` and `FormModel`, and reload `/models`. Then move between Models, a model and one of its cards, Cases and Administration. Explained in [Vue Protocols](../Concepts/VueProtocols/index.md). | After the reload each of `WireSchema` and `FormModel` appears once, answered `304 Not Modified` with a transferred size of about a kilobyte, and neither appears again however long you move about; the script under `/assets` shows `(ServiceWorker)`. | A request for each form area, a request to `/api/WireSchema/Head`, `/api/WireSchema/Shapes` or `/api/FormModel/` followed by an area name (these routes no longer exist), or the same request repeating every thirty seconds. |
| With the Network tab open, choose Models, a model and its **Cases Workflows** card, and open a workflow from the list. | The record opens once, with one request for the record itself and one for its approval status, and the page does not flash between the list and the record. | The same record or status requested twice. |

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
| **Narrative approval** | A narrative can be approved and fixed and unfixed, and the job steps a fixed narrative over before the facts are checked. A report uses the fixed narrative where there is one and otherwise the latest, which may be written by a model or entered by the system, so a report is not held back for want of an approval. |
| **Narrative text from the model** | Eight triage recommendations and nine narratives written by a live model arrive with the demonstration data, captured from the application's own jobs, see [Demonstration Data Captured from Real Use](ExecutedSeedData.md) and [Case Narrative and Advice Seed Data](CaseNarrativeAndAdviceSeedData.md). A turn in which any model call failed now writes nothing, where it used to write that no case data could be retrieved. Open: a turn costs in the order of 380,000 input tokens, seven of the narratives are unapproved because their cases are locked, the narrative job accepted two unfit narratives that were discarded on reading, and the model's text names the dates of the day it ran. |
| **Prompt additions** | Built: tenant level additions replace the instance wide errata, with versions, a description, screening on save and a fingerprint on every run, see [Prompt Additions](../AskJooby/PromptAdditions.md). Not built: an approval step for a change, rendered screenshots for the page, and additions for the replay of a triage, which keeps its fixed prompt. Open: whether the errata rows should be copied to every tenant (they are copied to the first tenant only) and whether a narrative should be regenerated when an addition changes.
| **Keyboard layer** | The shared layer, the `?` sheet, key cap hints, `W` on the list and the case, `G` then `C`, `G` then `D`, `G` then 1 to 8 with focus, `[` and `]` for the panes, focus after Next and layered Esc are built. The Ctrl+K command palette is built. Quick slots (Ctrl+Shift+1 to 9, kept on the account together with recent commands) are built. The list row keys (`J`, `K`, arrows, `Enter`, `P`, `X`) and `/` for the find box are built. |
| **Payload search at volume** | `Key:value` contains on a payload field scans the Workflow's cases (about 35 to 110 ms at 170,000 cases). Exact matches and the plain find use indexes. |
| **Consistency pass** | The Cases and case pages, the process pages, Watcher, Sanctions, Svirfd and Graph use the shared alert, loading, empty and back components. Pages that draw their body from another component (the story pages, record forms, Visualisation, Administration hubs) were not reviewed inside. |
| **Rendered review** | The new screens were rendered and looked at on a copy of the demonstration database with the review image; the palette list, the find box suggestions and the case title focus ring were corrected after that look. Look at them again after your rebuild. |
| **Screenshots** | The process and Ask Jooby pages are illustrated, except the live Stop and guidance controls and the Continue control, which only exist on a turn that is running. Thirteen screenshots on other pages have not been rendered, because each shows a state that a person makes in the page and a new installation does not hold (a submitted form, a held payment, a suppression request awaiting approval, a quality review, the activations band and the risk timeline of a case, a typed diary, an uploaded training dataset, the two override steps, the template editor and the map tile), and neither has the enrolment code dialog of section 4.22, so those pages describe the screen in text only. The scenario screenshots of Needs your action and Process instances show the whole seeded demonstration, not only the rows of their own scenario, and the screenshot of what Ask Jooby found was taken against a scripted stand-in model, which its text says. |

## 6. Before you report a failure

1. Reproduce it on a case that has not been used before; a seeded case is single use.
2. Note the user, the case key and the time, and read the case's **Events** and the process instance page: most "nothing happened" reports are a step waiting for a person or a timer.
3. For Ask Jooby, open the turn on the runs monitor and read its path, health and stop reason before judging the answer.
4. Never put a key, password or token in the report.
