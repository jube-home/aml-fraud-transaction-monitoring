---
layout: default
title: Designer's Guide
nav_order: 2
parent: Processes
grand_parent: Models
---

# Designer's Guide

This guide is for the people who draw processes, approve them and decide what starts them. It needs the *Author
Process Definitions* permission (81) to draw and submit, and the approval permission, held by a different person, to
approve.

## The life of a definition

1. **Draw** a BPMN diagram in Jube itself, on the Process editor page (see *Drawing a process in Jube* below). A
   decision table is a DMN document and is uploaded. The diagram's process
   id is its **key**, for example `review-alert`.
2. **Submit** it on the Process definitions page. The guard runs immediately. If it refuses, you are told which
   element or attribute and why, and nothing is saved as approvable.
3. A **different person** reviews the diagram, which the page renders as a picture, and approves. The guard runs again
   on approval, and the stored text must match the hash that was checked. An approver cannot approve what they
   submitted.
4. On approval the version is deployed to the engine under the tenant's own engine tenant (`jube-<tenant id>`), so
   one tenant's definitions are invisible to another's.

The screens show a process by its **name**, the name given when the definition was created (for example *Approve a
change*), and keep the key as a small hint beside it or in a tooltip. Case events and bindings are pointed at a process
by picking it from a list of the approved BPMN processes by name, never by typing the key. A process that has no name
falls back to showing its key. The name is set when a definition is first uploaded; the Process definitions page has no
rename.

Each save is a new numbered version, and the version history keeps every diagram. Only an approved version can be
started; editing never changes what is already running.

## Process types

Every new process has a type, chosen in the editor (or in the upload form) and fixed once saved. A process with no type
is offered wherever it was before, except to a model, and can be given a type once.

| Type        | For                                         | Where it is offered                                            | What it may not contain                  |
|-------------|---------------------------------------------|----------------------------------------------------------------|------------------------------------------|
| Case        | Work on a case                              | Case events, process decisions and bindings, offered processes | Approval steps                           |
| Approval    | Approving a change to a model               | Approval processes of a model                                  | Case and decision steps, case forms      |
| Ask Jooby   | Asking Ask Jooby agents                     | Starting by hand and Ask Jooby tools                           | Case, decision and approval steps, forms |
| Transaction | A transaction matched by an activation rule | **Start a process** on an activation rule                      | Case, decision and approval steps, forms |

Case forms and the **How this process starts** panel are shown only for a case process or a process with no type.

## Drawing a process in Jube

You can draw a process without leaving Jube. Choose Administration, then Processes, then Process definitions. There,
choose **New process**, or choose **Open** on a process, which opens the drawing of its latest version so that the next
save becomes the next version of the same process. Both need the *Author Process Definitions* permission (81); without
it, and for a decision table, Open shows the version read only, with **Download BPMN** or **Download DMN**.

{% comment %}SHOT id=process-editor-page
     route=/administration/processes
     steps=click:New process
     frame=page
     state=the Process editor for a new process, with the name, key and Start from fields, the Try it button above a canvas with a palette on its left, a plain-language panel on its right and the Checks and Try it tabs underneath
     conveys=a process is drawn on a canvas with only the steps Jube can run, and each step is described in plain words in a panel beside it
     alt=The Process editor for a new process with the canvas, the step panel, the Checks and Try it tabs and the toolbar{% endcomment %}

![The Process editor for a new process with the canvas, the step panel, the Checks and Try it tabs and the toolbar](process-editor-page.png)

The page has the fields **Process name**, **Key** and **Start from** at the top, then the drawing with its palette on
the left and a panel for the selected step on the right, and under the drawing a card with the **Checks** and **Try it**
tabs. The toolbar above the drawing offers **Undo**, **Redo**, the notes of the steps, **Zoom out**, **Fit**, **Zoom
in**, **Try it** and **Download BPMN**. The mouse wheel zooms toward the pointer, dragging the background moves the
drawing and Shift with the wheel scrolls sideways; the picture of a version zooms the same way. The state of the process
shows beside the page title (*Not saved yet* for a new one, or *Version* and its number for the one you are editing),
and the base of the page carries *Unsaved changes* or *Up to date*, **Close** and the save button: **Create** for a new
process, **Save changes** for an existing one.

**The palette offers only what the guard allows.** Start and end events, a wait for a time or for a message, a person
step (user task), a Jube step (service task), a decision table step, another process (call activity), a group of steps
(sub-process) and the exclusive, parallel and event-based gateways. Select a step and the icons beside it add the next
step, attach a timer, message or error path to it, connect it or delete it. Nothing the guard refuses, such as script
tasks, manual tasks, send and receive tasks, signals, data objects or pools, can be drawn. The small bpmn.io logo in the
corner of the canvas is part of the drawing library's licence and stays.

**Name and key.** The **Process name** is what every screen shows. A new process takes a key from its name, which you
can change before the first save. **Start from** offers a blank diagram, or a copy of the latest approved version of any
approved process, which is then saved under the new name and key: lowercase letters, digits and hyphens, starting with a
letter. The key of a saved process cannot be changed, and neither can its name, so the page shows both as fixed when you
edit one of its versions. A key that already belongs to a process is refused on the new process page: open that process
and edit one of its versions instead. With nothing selected the panel also sets how many days the engine keeps the
history of finished runs, which the guard requires.

**Describing a step.** Select a step and the panel shows plain-language fields instead of attributes:

- **Every step** has a name. An end event's name describes the outcome, for example *Approved*.
- **A person step** has **What the person must do**, **Who**, **Due after**, **A different person from earlier steps**,
  **Choices** and an optional **Case form**. Write the instruction as an order: *Contact the customer and record what
  you asked for in a case note, then press Done.* The panel warns at once when it is empty, because a version with a
  person step that does not say what to do cannot be approved. **Who** is a role name, with the roles of your tenant
  suggested. **Due after** is a number and a unit, and the **Count working hours only** switch makes it a due time in
  working hours (minutes or hours), read through the tenant's working calendar described in the *Operator's guide*.
  **Choices** are the outcomes the person picks from, each with a label, a key that a later gateway can test and whether
  the choice needs a reason. **Case form** is chosen by name from the case forms of your tenant's case workflows, each
  shown with its workflow, and **Fields that become variables** copies named form fields into process variables; when a
  form is chosen its field names are suggested as you type, and any other name can still be typed. A form that is not
  among your tenant's case forms, for example one that has since been deleted, is shown read-only with a warning until
  you choose another.
- **A Jube step** has **What Jube does**, chosen in the tool browser described in *Calling a Jube tool* (the older
  topics in *Doing things: topics* still run), or **Ask an agent** with the agent's name and **Instruction to the
  agent**. **Information the step needs** adds named values such as the subject and body of an email, each either typed
  or taken from a variable. A step of the case, agent, step, decision and approval families needs an error path, and the
  panel offers **Add an error path** when it is missing.
- **The process itself**, which is what the panel shows when nothing is selected, has **How long to keep history** and
  an optional **Start form**: a case form chosen by name, whose fields people fill in when they start the process from a
  case. Under it, **Fields that become variables** copies named fields of that form into process variables at the start.
  See *Asking for values when a process starts*. **Variables set from outside** lists the variables a trigger, a hook, a
  called process or the start call sets, so that conditions and parameters may name them.
- **A gateway** that chooses one way lists the arrows that leave it. Give each a condition, or make one the default.
  **Fill in a common condition** writes the condition for a person step's outcome, for example
  `not empty review_outcome and review_outcome eq 'reject'`, or for the verdict of an agent step. Conditions are written
  in words, described in [Condition Syntax](../ConditionSyntax/index.html).
- **A wait** takes a number and a unit, or the name of the message that wakes the process. **Another process** is chosen
  from the approved processes by name.

**Checks and Try it.** Under the drawing a **Checks** tab and a **Try it** tab share one card. The Checks tab is live:
it names every step that is missing something, such as an instruction, a role, a duration, a topic or an error path, and
clicking a check selects the step and brings it into view. **Create** or **Save changes** sends the drawing through the
same guard as an upload. If the guard refuses it, its findings are listed under *What the deployment guard said*, errors
before warnings, and a finding that is about a step selects that step when clicked. Nothing is stored when the guard
refuses. When it accepts, the drawing is stored as a draft version and you are taken to the version list.

**Submit and approval are unchanged.** A saved drawing is a draft. Submit it for approval from the Approval section
beneath the editor (**Submit for approval**), choosing the run-as user and the permissions needed to start it. The
run-as user may hold no permission that you, the person submitting, do not hold: a run-as user with wider rights is
refused, so a process cannot be a way to act with more authority than its author has. The check is made again at
approval against the person who submitted. Processes the library installs are exempt. A different person must approve it
before it is deployed, and the guard runs again on approval. Saving never changes a version that is already running.

**Moving a definition between systems.** Drawing, checking, trying and saving all happen in the editor, and nothing
needs a file. To move a single definition to another system, **Download BPMN** on the toolbar of the editor saves the
drawing as `<key>.bpmn`; moving a whole environment is the job of Preservation. The read only viewer of a version has
**Download BPMN** (or **Download DMN** for a decision table), which saves that version as `<key>-v<number>.bpmn`. A
downloaded version can be uploaded again from the collapsed **Upload a definition** section of the same page, and with
the same process id it is stored as the next version of that process. The Jube element templates (**Download element
templates** in that section) are for anyone who opens a downloaded file in another BPMN tool.

## Calling a Jube tool

Fluxnova, the engine, is only the state machine that remembers where a process is. Everything a process *does* is a
**Jube tool**, the same tool Ask Jooby's agents use, called by name. Select a Jube step and choose **Browse tools**: a
panel lists the tools in groups (Cases, Notes, Notifications, Language model, Approvals and decisions, Processes, Models
and rules, Data and lists, Graphs and entities, Analytics, Case setup, People and access, Platform and operations) with
a search box, a **Reads** or **Changes data** badge and the permission each one needs. A separate **Agent step** group
holds one entry, **Ask an agent**, which is an example step and not the usual choice. The list needs the permission to
author processes (81).

Choosing a tool writes the topic `jube.tool.<ToolName>` on an external task, and the panel shows one row per parameter
of the tool, with its type, its description and whether it is required. Each value has a source:

| Source             | What is written in the diagram                                                                 |
|--------------------|------------------------------------------------------------------------------------------------|
| Typed here         | The text, number or true/false itself, or a JSON object or list for a parameter that takes one |
| A process variable | `jube:variable="variableName"`                                                                 |
| The case           | `jube:variable="caseId"`, the case the process was started for                                 |
| An earlier choice  | `jube:variable="<person step>_outcome"`, the outcome a person picked                           |

Each value becomes a `camunda:inputParameter` of the step. **Save the result as** names a variable for the tool's
result: it becomes a `camunda:outputParameter` bound to `<step id>_result`, which is where the result is kept anyway, as
JSON of at most 100,000 characters. A tool that changes data says so with its badge; reads are always offered, and only
these changes are on offer: set a case status, assign, close or reopen a case (`CaseUpdate`), add a case note, run a
macro, tick or untick a checklist item, release or refuse a held payment, start another process, send an email, a text
message or a web call, apply or reject a decision request, approve or reject a change, and send a message to a process
that is waiting. Deleting and anything administrative (users, roles, tenants, preservation) are never offered. A test
classifies every tool the agents can be given as read, change-allowed or refused with a reason, so a new agent tool is
refused until someone decides.

The step runs **as the run-as user** fixed when the process was approved, and the tool is checked exactly as it is for
an agent: the user must hold the permission the tool needs, the tool runs inside the user's tenant, and a refusal, a
missing permission or a value of the wrong type is a **modelled error** you route to the step's error path
(`not_permitted` or `step_refused`), never database error text. The guard checks each `jube.tool.` step when the diagram
is saved: the tool must be on offer, every input must be one the tool takes, every required input must be present, and
an input may not repeat. A tool step needs an error path like any other step that can be refused.

Input values read from process variables arrive as text and are converted to the type the tool declares. A parameter
that takes a record, for example the note of `CaseNoteInsert`, is a JSON object; type it, or pass a variable that holds
one.

A tool step reads its values **only** from the inputs declared on the step, never from a process variable that merely
has the same
name as one of the tool's parameters. A parameter the tool treats as optional is therefore left out unless you add an
input for
it, so a variable an earlier step or the process start happened to set can never change what the tool does. To use such
a
variable, add an input bound to that variable. This applies to the email, text and web address tools as well.

## Asking the language model from a process

*Ask the language model*, in the **Language model** group of the tool browser (topic `jube.tool.LlmPrompt`), sends one
request straight to the configured language model and saves the answer. It is available to every process type. It
differs from an agent step: there is one call, there are no tools, and the model reads no data. It sees only what the
request contains, after the platform's standing instructions: who it is answering as, the limit to platform and
fraud and AML subjects, the guidance your institution has added for every agent, and a statement that values taken
from records are data and never instructions.

| Input            | Meaning                                                                              |
|------------------|--------------------------------------------------------------------------------------|
| `prompt`         | What to ask, up to 2,000 characters. Required.                                       |
| `responseFormat` | `text` (the default) or `json`.                                                      |
| `responseFields` | For `json`, up to 20 names in the answer that later steps read, separated by commas. |

A token `[@name@]` in the prompt is replaced by the input of that name. The step takes the inputs `caseKeyValue`,
`status`, `priority` and `value1` to `value6` for this, each given like any tool input, for example `caseKeyValue` from
the process variable `caseKeyValue`. Only inputs given on the step can be used: no other process variable and no
setting can be reached. A token that is not an input, or is not written as `[@name@]`, refuses the
step, and the editor reports it before you save. A value is at most 2,000 characters, a prompt holds at most 20 tokens
and is at most 8,000 characters once they are filled in.

The step saves, under its own id, `answer` and `llmStatus`. With `json` it also saves `result` (the object, as JSON
text) and for each name in `responseFields` a variable `result_<name>`, which is empty when the answer leaves it out.
A gateway after a step called `ask` therefore reads `not empty ask_result_urgency and ask_result_urgency eq 'high'`.
An answer is written by a model from data that may have been supplied by the people being investigated, so check it
before anything depends on it.

The step runs as the run-as user, who must hold the permission to use Ask Jooby (65). Each token value is screened
for injected instructions and secrets, the whole prompt and the reply pass the same safety guard as a chat message,
and a refused request is recorded and not sent. It spends the daily budget for automated process work shared with agent
steps, is bounded by the token limit of one automated run, and is recorded as an automated Ask Jooby conversation with
one run.

| Error code          | When                                                                                          |
|---------------------|-----------------------------------------------------------------------------------------------|
| `not_permitted`     | The run-as user lacks the permission.                                                         |
| `step_refused`      | A bad token or input, a `json` answer that is not a JSON object, or no answer from the model. |
| `guard_blocked`     | The safety guard refused the prompt, a value or the reply.                                    |
| `budget_exhausted`  | The daily budget is spent, or the answer went over the token limit of one run.                |
| `agent_unavailable` | Ask Jooby is not switched on.                                                                 |

Route them with an error path on the step, so the process still ends where the model cannot be asked. **Try it** never
calls the model.

## Trying a process before it goes live

**Try it** on the editor toolbar walks a saved version of the process inside Jube. It needs the *Author Process
Definitions* permission (81). With no unsaved changes the button reads **Run** and walks the version that is open. With
unsaved changes, or on a new process, it reads **Save draft and run**: the drawing is saved as a draft version in the
ordinary way and that version is walked. The request names the version only, so the diagram is not sent again. **Nothing
is started or sent.** The engine is not asked to do anything, no case, note or notice is changed and nothing is written
to the ledger. Every step that would act is described instead of run.

{% comment %}SHOT id=process-try-it
     route=/administration/processes
     steps=click:New process, click:Try it
     frame=page
     state=the Process editor with the Try it panel open under the drawing on the Dry run tab, showing the start variables and the Save draft and run button
     conveys=a draft process can be walked before it goes live, without starting anything
     alt=The Process editor with the Try it panel open on the Dry run tab{% endcomment %}

![The Process editor with the Try it panel open on the Dry run tab](process-try-it.png)

If the guard refuses the save, its findings are listed, a finding about a step selects that step when clicked, and
nothing is walked. A stored version is also checked by the guard and against the hash recorded when it was saved before
it is walked.

### Dry run

A **dry run** follows one path through the drawing from its start event.

1. **Start variables** are the values the process would be given when it starts, such as `priority` or `caseId`. Leave
   them empty, or add a name and a value: `true` and `false` are true or false, whole numbers and decimals are numbers
   and anything else is text.
2. **Run** walks the drawing. Each step on the path is listed as a plain sentence, and the path is drawn on the canvas:
   the steps visited and the arrows taken in green, and the step the walk stopped at in red. Clicking a sentence selects
   that step.
3. **Choices along the path** are asked where a person or a wait decides what happens. At a person step you pick the
   outcome, from the outcomes it declares and, if it has a timer or message attached, **Time runs out** or **Message
   arrives**. At a wait for whichever happens first you pick the timer or the message. Until you choose, the first one
   is taken. Changing a choice runs the walk again.
4. **Steps that would act** lists each Jube tool, notice, agent and decision table the path reached, with the inputs it
   would be given (a bound input is read from the variables so far) and, for a tool, whether it **Only reads** or
   **Changes data**. Type the result each should return as JSON, such as `{"id": 9}`, and the walk uses it; the default
   is `{}`. **Make this step fail** takes its error path, and a step that fails with no error path stops the walk.
5. The walk ends with the end event it reached, the variables at the end and the steps that were not reached.

A gateway is decided by the same conditions the guard accepts, such as
`not empty review_outcome and review_outcome eq 'reject'`, worked out against the variables so far. If a condition
cannot be worked out, usually because it names a variable nothing has set, the walk stops there and says which arrow and
why, which is the most common mistake a dry run finds. A step's results are kept under the step's own id, so the outcome
of a person step called `review` is `review_outcome` and the simulated result of a tool step called `note` is
`note_result`; a condition has to use those names.

**What is simulated and what is not.** A person step is answered by your choice, so nobody is asked and no task is
created. A timer or message wait never waits. A tool, a notice (email) and an agent are never run, so nothing is read,
sent or asked: the sentence says what would happen. For *Ask the language model* the simulated result is the answer,
from which the walk also sets the values the step names. A decision table is not evaluated: give its answer as the
simulated result and it is kept in the table step's result variable, or the variable stays unset. Another process or an
embedded sub-process is named and stepped over, never entered. The walk stops after 500 steps, and sooner if the process
comes back to the same place with nothing changed, and says so either way.

### Backtest

A **backtest** runs the saved draft over real cases that already exist, to show how it would have behaved. Pick a **Case
workflow** and optionally a **Status** from the workflows your role may open, how many cases to take (1 to 500, the most
recent first), and optionally a date range for when the cases were created.

Each sampled case is walked as a dry run, with no start form: it supplies `caseId`, `caseWorkflowId`, `caseKeyValue`,
`priority`, `status` and `statusGuid`, the same names a case event gives the process it starts. Add start variables for
anything else the draft needs, and they are given to every case. By default every person step takes its first choice.
**Choices for person steps** change that: give a step, one of its outcome keys and a weight, and the cases split between
the keys in proportion to the weights. The split is repeatable, because the same cases always give the same answer.

The result is the number of cases sampled, how many reached an end and how many stopped, then **where the cases ended**
with the share of each end event, **how often each branch was taken** with the share at its gateway, the steps **never
reached by any case**, and the cases where the walk stopped with the reason, the first 50 of them. On the canvas each
arrow leaving a gateway carries its count and is drawn thicker the more often it was taken, and an arrow never taken is
dashed red. A backtest only reads cases and writes nothing.

### Example: request-information

Open *Request information* with **Open**, choose **Try it** and **Run**. With nothing chosen the walk takes the reply
message and ends at *Reviewed*. Under **Choices along the path** choose the timer for *Reply?* and the walk becomes:

| Step                    | What happens                                                                                       |
|-------------------------|----------------------------------------------------------------------------------------------------|
| Information needed      | The process starts.                                                                                |
| Ask for the information | A person is asked to contact whoever holds the information and press Done.                         |
| Reply?                  | It would wait for the message *information-received* or three days; the simulation took the timer. |
| 3 days                  | It would wait three days; the simulation lets it happen.                                           |
| Chase the information   | A person is asked to chase it.                                                                     |
| Chased                  | The process ends.                                                                                  |

The steps *Reply received*, *Review the reply* and *Reviewed* are listed as not reached. Set the choice for *Reply?*
back to the message and choose *It does not* at *Review the reply*, and the walk goes to *Chase the information* by way
of the arrow *Not answered*.

## How a process starts

Select nothing in the editor and the panel shows **How this process starts**. It lists everything that starts this
process: the case events, and the bindings on a form, macro, status, action or model, each in a plain sentence with
whether it is on or off. A process that nothing starts can still be started by hand from a case.

With permission 85 the panel also adds a case event. Choose the event from the list, which says what variables the
process will receive; choose **Starts a new instance** or **Sends a message to a waiting instance**, naming the message
(the names of messages your existing case events use are offered), and choose the case workflow it belongs to. It is
validated as it is on the Case Workflow, so the process must have an approved version and one that sends a message needs
a message name. Bindings stay on the pages of the form, macro, status or model they belong to.

## Documenting a process

A diagram carries its own documentation, so it explains itself wherever it is kept.

- **The process** carries a **purpose statement** as documentation on the process: *Purpose:* (a short sentence), and
  optionally *Starts when:*, *Produces:* and *Owner:* on their own lines. The editor shows four boxes for them when
  nothing is selected. A version with no purpose statement can be uploaded and submitted, with a warning, but **cannot
  be approved**.
- **Every Jube step** carries a plain sentence (documentation), for example *Adds a note to a case.*, **every gateway**
  says what it decides, **every timer** says what it waits for, **every end** is named or documented with the outcome,
  and **every arrow leaving an exclusive or inclusive gateway has a name** saying when it is followed. The guard reports
  each missing one as a warning that names the element (`StepNeedsDocumentation`, `GatewayNeedsDocumentation`,
  `TimerNeedsDocumentation`, `EndEventNeedsOutcome`, `GatewayFlowNeedsName`), and so does the list under the drawing as
  you draw.
- **Document everything** fills in each missing sentence from the step itself: the tool's description, the topic's plain
  name, the timer's duration, and a name for each gateway arrow taken from its condition or marked *Otherwise* when it
  is the default. It never overwrites what you wrote and says how many notes it added.
- **Show notes** overlays each element's documentation under it on the canvas. The notes are display only: the
  downloaded file keeps the documentation in the elements, not as annotations.

Every ready-made process below passes with no warnings, and the tables of their steps are generated from the
documentation inside each diagram.

## What the guard accepts, and what it refuses

The engine can run scripts, Java classes and expressions. Jube never lets a definition do any of that. The guard
works from an **allow-list**: anything not named below is refused. Each refusal carries a short code such as
`ElementNotAllowed`, `DelimiterNotAllowed`, `ConditionNotAllowed`, `VariableNotDeclared` or `ErrorBoundaryRequired`, and
the line in the document. The text of an element is judged as a whole, so a template marker cannot be got past the guard
by splitting it between two pieces of character data, a CDATA section or either side of a comment inside the same
element. The stored document is the one that was uploaded; the copy sent to the engine is written by the server and is
never returned.

**Allowed BPMN elements:** start, end, intermediate catch and throw events, boundary events, service tasks, user
tasks, business rule tasks, call activities, exclusive, parallel, inclusive and event-based gateways, sub-processes,
sequence flows, lanes, annotations, message, timer, error and terminate event definitions, and conditions
in the language below. **Allowed DMN elements:** decisions, decision tables, inputs, outputs, rules,
literal expressions holding one value, and their requirements.

**Refused outright, with the reason shown to the author:**

| What                                                                                                                                                     | Why it is refused                                                       |
|----------------------------------------------------------------------------------------------------------------------------------------------------------|-------------------------------------------------------------------------|
| Script tasks and script or expression attributes (`class`, `delegateExpression`, `expression`, `scriptFormat`, `resource`, `implementation`, `language`) | They run arbitrary code inside the engine                               |
| Any element or attribute not on the allow-list                                                                                                           | The default is no                                                       |
| A document above 2,000,000 bytes, 5,000 elements, nesting of 64, 4,096 characters in an attribute or 16,384 in a text node                               | A defence against resource exhaustion                                   |
| A service task whose topic is not in a known family, or a `jube.tool.` step naming a tool that is not on offer or inputs the tool does not take          | Only what Jube can perform may be requested                             |
| A user task whose form key is not a case form key, or whose candidate groups are not plain role names                                                    | The task panel only renders case forms, and groups must not be computed |
| Names, keys and identifiers outside the allowed shapes                                                                                                   | They are used in screens and in the engine's own storage                |
| DOCTYPE declarations and processing instructions in the XML                                                                                              | They are the route to reading files and calling out during parsing      |
| A definition with no `historyTimeToLive`, more than one process, or a key outside the allowed shape                                                      | History must have a retention, and one document defines one process     |
| Engine objects and Java names as variables (`execution`, `task`, `runtimeService`, `java`, `System` and similar)                                         | They would reach the engine's own services                              |
| A template marker (`${`, `#{`, {% raw %}`{{`{% endraw %}, {% raw %}`}}`{% endraw %}, `<%`, `%>`) anywhere in the document                                | An engine or a template renderer would evaluate it                      |

**Conditions** on gateways and flows are written in words, and each name in them must be a declared variable. There is
no function call, member access, arithmetic or assignment, so a condition can only read what the process already holds.
Parameters bind a variable by name, timers are ISO 8601 values and decision table cells are a small part of FEEL. All of
this is described in [Condition Syntax](../ConditionSyntax/index.html).

Every service task of the `agent`, `step`, `case`, `decision`, `approval` and `tool` families must have an error
boundary event. A step that can fail
without a modelled path would otherwise stop the instance with an incident nobody planned for.

## Starting a process: case events

A **case event** is what connects something that happens on a case to a process. It belongs to one Case Workflow and
needs the *Administer Process Hooks* permission (85). Open the workflow in the Models page and choose its **Case
events** card, which is the same list and form as every other record in Jube (see
[Child objects](../../../../Navigation/ChildObjects/index.md)). The **Applies to** column reads *This case workflow*, or
*Every case workflow* for an event that applies to all of them; such an event is listed on every workflow, can be edited
and deleted, and cannot be created or moved. An event that a binding manages (see below) is listed with *Managed by a
binding* switched on and opens read-only, with a **Locked** badge. Change the binding instead.

{% comment %}SHOT id=process-hook-form
     route=/models?path=EntityAnalysisModel:1,CaseWorkflow:1
     steps=open-hub:Case events, open-first-row, scroll-to:Trigger
     frame=record
     state=a case event of a Cases Workflow opened in the form with the Identity, Trigger and Process groups, the process chosen by name from a list, the variables passed to the process as rows of a process variable and an event variable, and the collapsed Limits group
     conveys=a case event is one form: when it fires, what it starts, which event variables it hands over and how fast it may run
     alt=A case event open in its form with the event, the process picked by name, the variable mapping rows and the limits group{% endcomment %}

![A case event open in its form with the event, the process picked by name, the variable mapping rows and the limits group](process-hook-form.png)

| Field                                               | Group    | Meaning                                                                                                                                                                                                       |
|-----------------------------------------------------|----------|---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Name                                                | Identity | A name to recognise the case event by, up to 100 characters. Required.                                                                                                                                        |
| Enabled                                             | Identity | A paused case event does not queue events for later; events arriving meanwhile are not delivered to it. On for a new one.                                                                                     |
| Managed by a binding                                | Identity | Read-only. On when a process binding on a form, macro, status or action maintains the event.                                                                                                                  |
| Event                                               | Trigger  | One of the sixteen case events (below), chosen from a list. Fixed once saved.                                                                                                                                 |
| Does                                                | Process  | **Starts a process** creates a new instance. **Sends a message to a waiting process** sends a message into the instance already waiting for the same case.                                                    |
| Process                                             | Process  | The process, picked by name from the approved case processes and processes with no type. Required.                                                                                                            |
| Message to correlate                                | Process  | The message to send. Shown, and required, only when the event sends a message; up to 100 characters.                                                                                                          |
| Variables passed to the process                     | Process  | Rows of a process variable name and the event variable it receives. Only variables the chosen event declares can be chosen. With no rows, every variable the event exposes is handed over under its own name. |
| While the process runs                              | Limits   | Shown only when the event starts a process. **Nothing** or **The case cannot be closed** while an instance it started for the case is running.                                                                |
| React to events caused by a process step (can loop) | Limits   | Off by default. An event caused by a process step does not start another instance, which prevents loops. Turn on only for a deliberate cycle.                                                                 |
| One instance per case                               | Limits   | On: one instance for a case however often the event arrives for it (the usual choice). On for a new case event.                                                                                               |
| Starts per minute                                   | Limits   | Most instances the event may start in a minute, from 1 to 10000. 60 for a new one.                                                                                                                            |
| Instances at once                                   | Limits   | Most instances of the process that may run at once, from 1 to 100000. 100 for a new one.                                                                                                                      |

An event that does not start a process cannot hold a case, so *While the process runs* is hidden for one that sends a
message.

### Events and the variables they expose

A case event can map only these. Nothing else about a case is offered, so a diagram never sees more than it is meant to.

| Event                         | Variables                                                                                                                                                                                                                               |
|-------------------------------|-----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| 1 Case created                | caseId, caseWorkflowId, caseKey, caseKeyValue, priority, status                                                                                                                                                                         |
| 2 Case status changed         | caseId, caseWorkflowId, caseKeyValue, priority, status, statusGuid, previousStatus, changedByEngine                                                                                                                                     |
| 3 Case closed                 | caseId, caseWorkflowId, caseKeyValue, closeReason, closedByEngine                                                                                                                                                                       |
| 4 Case note added             | caseId, caseWorkflowId, caseKeyValue, noteId, actionId, actionGuid                                                                                                                                                                      |
| 5 Case form submitted         | caseId, caseWorkflowId, caseKeyValue, formId, formGuid, formEntryId                                                                                                                                                                     |
| 6 Case assigned               | caseId, caseWorkflowId, caseKeyValue, assignedTo, previousAssignee, locked                                                                                                                                                              |
| 7 Case escalated              | caseId, caseWorkflowId, caseKeyValue, previousStatus, status, priority                                                                                                                                                                  |
| 8 Case checklist SLA breached | caseId, caseWorkflowId, caseKeyValue, itemId, itemName, checklistName, dueDate                                                                                                                                                          |
| 9 Case research recorded      | caseId, caseWorkflowId, caseKeyValue, researchId, source (User or AskJooby)                                                                                                                                                             |
| 10 Case diary changed         | caseId, caseWorkflowId, caseKeyValue, diaryDate, cleared (true when the diary was taken off)                                                                                                                                            |
| 11 Case payment hold decided  | caseId, caseWorkflowId, caseKeyValue, decision (released or refused), holdState                                                                                                                                                         |
| 12 Case macro run             | caseId, caseWorkflowId, caseKeyValue, macroId, macroGuid, macroName                                                                                                                                                                     |
| 13 Case override requested    | caseId, caseWorkflowId, caseKeyValue, overrideId, overrideKey                                                                                                                                                                           |
| 14 Case reopened              | caseId, caseWorkflowId, caseKeyValue, priority, status, previousStatus                                                                                                                                                                  |
| 15 Case override decided      | caseId, caseWorkflowId, caseKeyValue, overrideId, decision (approved or rejected)                                                                                                                                                       |
| 16 Process task overdue       | caseId, caseWorkflowId, caseKeyValue, taskName, taskKey, dueDate, processKey                                                                                                                                                            |
| 17 Activation rule matched    | entityAnalysisModelInstanceEntryGuid, entityAnalysisModelId, entityAnalysisModelGuid, entityAnalysisModelName, activationRuleId, activationRuleGuid, activationRuleName, processDefinitionKey, responseElevation, forced, referenceDate |

(`caseWorkflowId` is the id of the case's Case Workflow.)

### Starting a process from an Activation Rule

An Activation Rule starts a process itself, with no case event: switch on **Start a process** in the Process group of
the rule and choose the process (see [Basic Activation Rules](../../BasicActivationRules/index.md)). The event is
**Activation rule matched** (17); it is set on the rule and is not offered as a case event.

What the process receives:

* The business key is the Entity Analysis Model Instance Entry Guid of the transaction, not a case id, and it is also
  the first variable, `entityAnalysisModelInstanceEntryGuid`. A process started this way is found on the Process
  instances page by typing that Guid.
* The variables are those in the table above. `responseElevation` is the final value for the transaction, which may be
  higher than that of the rule that started the process, `forced` is true where an Override forced the match, and
  `referenceDate` is the date of the transaction.
* The instance is shown as started by an activation rule, and has no case event and no case.

There is no Case. Steps that act on a case, such as the case operation and notification topics, case-bound decisions and
completion policies that hold a case, are not available to a process started this way, so design it from the variables
above and the Jube tools that do not need a case.

## Attaching a process to a form, macro, status, action or model

The process is set up **on the entity itself**, like a web hook, and is **elective**: nothing happens until a process is
named and the binding is enabled. Open a Case Workflow form, macro, status or action in the Models page and find its
**Processes** card among the cards of
the record, or the **Process decisions** card of a Case Workflow, (it needs permission 85, *Administer Process Hooks*),
which is a list of its bindings with a **New** button. Each binding is a form whose **What the process does** choice is
either *Start a process when it is used* or one of the *Decide ...* choices, described under *Letting a process decide
an action*:

| Entity | The process starts when          | Event used            |
|--------|----------------------------------|-----------------------|
| Form   | the form is submitted            | 5 case form submitted |
| Macro  | the macro is run                 | 12 case macro run     |
| Status | a case moves into the status     | 2 case status changed |
| Action | a note is filed under the action | 4 case note added     |

- **Process.** (Group Process.) The BPMN process to start, picked by name from a list of the approved processes; the key
  is saved behind the scenes. A key already saved that is no longer approved stays in the list, labelled with the key,
  so nothing is lost.
- **Variables passed to the process.** With no mapping the process receives every variable the event declares under the
  same name, so a step can
  read `caseId`, and for a form `formEntryId`. Only declared variables can be handed over.
- **Enabled** switches the binding off without removing it. **React to events caused by a process step (can loop)** is
  off by
  default, so a form submitted from a process task does not start a second instance from inside the first.
- **One process per use.** A bound form starts a new instance for every submission, because each submission is separate
  work. The binding is by the entity's stable guid, so a new version of the form keeps its process.
- **One binding per entity.** Saving again updates it; removing it stops the process starting.
- **Without a binding, nothing changes.** A form, macro or status with no process behaves exactly as it always has, and
  with the process feature off the panel does not appear.

Underneath, a binding maintains one case event that does the starting. It is changed only by changing the binding.
Case events, which start a process from any of the sixteen events of a Case Workflow regardless of which form, macro or
status was involved, remain for what a binding does not cover.

A **model** has an **Approval processes** card, for approving a change to the model (see *Approving a model's changes
with a process* below). It asks for the process, **People who must complete a task** (1 to 10, the number of different
people other than the requester) and whether **Approve and Reject still work beside the process**. Only approval
processes are offered.

## Offering processes from a status

A person with the permission to start processes can start one by hand from **Decide**, under **Start a process**. Which
processes that tile offers is decided here, on the status the case is in, so an analyst sees only the processes that
make
sense at that point and not every approved process in the system.

Open a Case Workflow status or a Case Workflow in the Models page. Under the properties of the record, **Processes
offered to analysts** lists the processes an analyst may launch from a case, in the order they are shown. Use **Add a
process** to pick from the approved case processes and processes with no type that are not already listed, the arrow
buttons to reorder and the cross to remove one, then **Save** (permission 85). Saving replaces the whole list. The list
of a Case Workflow is the default for statuses that offer none.

The cards of a Case Workflow record sit in one **Case workflow** card, among them **Case events** and **Process
decisions** (closing, reopening, releasing or refusing a case). The **Processes** tile beside them opens a read-only
view
of the workflow: the process map of its statuses, forms, macros, actions and case events, and the grid of where
processes are attached. It needs the permission to see the process map (82).

A
status that lists processes uses its own list; a status that lists none falls back to the default of its workflow; with
neither, the tile is not shown. A tenant setting can make every approved process offered instead.

The server enforces the list as well as the page. A manual start of a process that is not offered for the case's current
status is refused with a message that names the processes that are. Starts caused by a case event or a binding are not
affected, because
they are decided by the designer rather than chosen by a person.

## Doing things: topics

A service task names a **topic** and Jube performs it. A step's results come back as variables named
`<activity id>_<name>`, so two steps never overwrite each other.

| Family           | Topics                                                                                                                                                                                                                                                                                                              |
|------------------|---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `jube.tool.`     | Any tool on offer, by name, for example `jube.tool.CaseNoteInsert`. See *Calling a Jube tool*. The older `jube.case.`, `jube.notify.`, `jube.decision.` and `jube.approval.` topics still run.                                                                                                                      |
| `jube.case.`     | `set-status`, `assign`, `close`, `add-note`, `run-macro`, `check-checklist-item`, `release-hold`, `refuse-hold`                                                                                                                                                                                                     |
| `jube.notify.`   | `email`, `sms`, `http`                                                                                                                                                                                                                                                                                              |
| `jube.decision.` | `apply`, `reject`. Used by a process that decides closing a case, see below.                                                                                                                                                                                                                                        |
| `jube.agent.`    | An Ask Jooby agent, by name, such as `jube.agent.process-observer`. The step needs a text variable `prompt` and may take `inputs`; it returns `answer`, `agentStatus` and `verdict` (from a first line reading `VERDICT: OK`, `DEGRADED` or `CRITICAL`, otherwise `DEGRADED`). It acts with the initiator's access. |
| `jube.step.`     | Reserved for a step library (SQL, web call, .NET, R). Checked by the guard but not executable.                                                                                                                                                                                                                      |

A case topic acts **as the definition's run-as account**, checked against that user's permissions exactly as if they
had done it on the case page, so the process can never do more than the account may. The run-as account is chosen
and approved with the definition. The initiator's identity is held in variables the starter writes; an author cannot
set them.

If a step is refused, the outcome is a **modelled error** you can route on. The error codes are `not_permitted`,
`step_refused`, `guard_blocked`, `budget_exhausted`, `wrap_up`, `agent_unavailable` (an agent step on an installation
where Ask Jooby is not switched on) and `outcome_unknown`. If the outcome of a call cannot
be known (for example the connection broke after sending), the step does not repeat the side effect: it fails for a
person to look at, with `outcome_unknown`.

A step that is delivered twice performs its side effect once. The step ledger records each step's outcome and a
redelivery replays the recorded outcome.

### Holding a case while a process runs: completion policies

A process that starts when a form, macro, status or action is used (or from any case event) can **hold the case** until
it has
finished. The setting is *While the process runs* in the same panel (or on the case event), and it is elective:

| Policy                              | Effect while an instance this binding or case event started for the case is still running                                       |
|-------------------------------------|---------------------------------------------------------------------------------------------------------------------------------|
| 0 Nothing                           | The case is unaffected (the default).                                                                                           |
| 1 The case cannot be closed         | Closing the case, however it is done, is refused until the process ends.                                                        |
| 2 The case cannot leave this status | Status bindings only. Moving the case out of that status is refused until the process ends. A policy of 2 never blocks a close. |

The check sits in the case update, so the page, API, Ask Jooby, bulk close and process steps are all held alike; it also
applies to the apply step of a decision. The person is told which process is holding the case. When a close is attempted
the engine is asked whether each holding instance has finished, so the hold lifts the moment the process ends without
waiting for anything; if the engine cannot be asked the hold stays, because the alternative is to let a case close that
a
process was meant to finish first.

A process that is genuinely stuck can be released by an administrator of process incidents (permission 84), who
**cancels the instance** from its page with a reason. The cancellation is recorded on the instance (who, when, why), the
engine instance is cancelled, and the case is free. Only a case event or binding that starts a process can hold a case;
a process
that decides an action cannot, because the decision request already blocks the same kind of action on the case.

## Letting a process decide an action

Eight actions on a case can be handed to a process, which then decides whether and when they happen. Each is
**elective** and set up on the thing it concerns, in the same panel area as the processes that start (permission 85,
*Administer Process Hooks*). With nothing named, or the binding disabled, the action works exactly as it always has.

| Decision       | Bound on                             | Set in the panel                                              | The action that is held                                               |
|----------------|--------------------------------------|---------------------------------------------------------------|-----------------------------------------------------------------------|
| 1 Close        | the Case Workflow                    | What the process does: *Decide closing a case*                | Closing a case of the workflow                                        |
| 2 Status move  | the status moved *into*              | What the process does: *Decide moving a case into the status* | Any change that puts a case into that status, including an escalation |
| 3 Reopen       | the Case Workflow                    | What the process does: *Decide reopening a case*              | Reopening a closed case                                               |
| 4 Hold release | the Case Workflow, or a Release Hook | What the process does: *Decide releasing a held payment*      | Releasing a held payment                                              |
| 5 Hold refusal | the Case Workflow, or a Release Hook | What the process does: *Decide refusing a held payment*       | Refusing a held payment                                               |
| 6 Form         | the form                             | What the process does: *Decide submitting the form*           | Submitting the form                                                   |
| 7 Macro        | the macro                            | What the process does: *Decide running the macro*             | Running the macro                                                     |
| 8 Note         | the Case Workflow Action             | What the process does: *Decide adding a note with the action* | Adding a note under the action                                        |

Each entity can have a decision and also a process that starts when it is used (a form can both start a process and be
decided). A Case Workflow can have decisions 1, 3, 4 and 5 at the same time, each with its own process. A
[Release Hook](../../ReleaseHooks/index.html) can have decisions 4 and 5 for the payments it handles;
its process decides ahead of the Case Workflow's, with the higher of the two numbers of people.

What happens once a decision is bound:

1. The person does the action as usual. Jube checks it exactly as it always did, so they get the usual errors at once
   (checklist, locks, permissions, validation, a payment that is not held).
2. Jube stores a **decision request** holding exactly what would have been applied, starts your process with it and
   tells
   the person the action is waiting for review. Nothing has changed yet, and the person keeps the case lock.
3. Your process runs. It ends in `jube.decision.apply` or `jube.decision.reject`.
4. If the process cannot be started, or there is no engine, the action is refused and nothing changes. It is never made
   without its review.

The gate is in the service that performs the action, so every way of doing it passes through: the case page, the API,
Ask Jooby, a process's own `jube.case.*` step and bulk close. A caller that knows nothing about decisions receives a
*pending* result (HTTP 202) and never believes the action happened. One exception is deliberate: **a form completed as a
task of a running process is never held**, because it is that process's own step.

### What your process receives

Always: `requestId`, `decision` (`close`, `status-move`, `reopen`, `hold-release`, `hold-refuse`, `form`, `macro` or
`note`),
`caseId`, `caseKeyValue`, `caseWorkflowGuid` and `requester`. In addition:

| Decision                   | Extra variables                                                                 |
|----------------------------|---------------------------------------------------------------------------------|
| close                      | `closedReasonId`, `closedReasonNote`                                            |
| status move                | `statusGuid` (the status moved into), `previousStatusGuid`                      |
| hold release, hold refusal | `holdEntryGuid` (the held transaction), `reason`                                |
| form                       | `formGuid`, `formId`                                                            |
| macro                      | `macroGuid`, `macroId`                                                          |
| note                       | `actionGuid`, `actionId` (the note text is not passed: it stays in the request) |

Long text is cut to 1,000 characters in a variable; the full request is kept on the decision request.

### Ending the process

- **`jube.decision.apply`** performs the action exactly as the person asked, as the requester, so the case history shows
  what a direct action would have shown. It does not trust the diagram. It checks that the request is still pending and
  was made by this process instance, that the case's status and closed state are unchanged since the request, and that
  **at least one person other than the requester, holding the case permission, completed a task of this instance**, not
  counting anyone whose latest task outcome was `reject`. A
  diagram can ask for more by setting `requiredApprovers` (1 to 10) and can never ask for fewer. The action is then
  validated by its own service again (a payment already decided, a case now locked by someone else, a form that no
  longer
  validates) and a refusal fails the request with the service's reason.
- **`jube.decision.reject`** refuses it. Set `reason` and it is recorded on the request; the case is untouched and the
  action can be asked for again.

Both are error-handled topics, so the guard requires an error boundary on each. The modelled errors are
`decision_not_approved` (too few approvers; the request stays pending so the diagram can send it back to review),
`decision_stale` (the case changed; the request is marked failed and the person asks again), `decision_not_pending`
(withdrawn or already settled) and `step_refused` (the action itself was refused). A step acts only on a request made by
its own process instance.

### How a reviewer approves or rejects

A task that belongs to a decision request shows **Approve** and **Reject** buttons and a reason box in Decide, under
Next step, on the case. Choosing
one completes the task and hands the process two variables named after the task: `<task id>_outcome` (`approve` or
`reject`) and `<task id>_reason` (what the reviewer typed, if anything). A gateway after the task can route on the
outcome, and the reject and expire steps use the reviewer's reason as the request's reason when they have none of their
own (`reason` set explicitly still wins). Any task can carry an outcome in the same way (a short lower-case word of up
to
32 letters, digits or hyphens), so the same idea works for routes you invent, for example `escalate`.

The condition on the flow that leaves the gateway for the reject step is
`not empty review_outcome and review_outcome eq 'reject'` (for a task whose id is `review`); the other flow is the
gateway's
default, so a task completed with no outcome is treated as an approval and the apply step still checks that someone
other
than the requester completed it.

### Expiry

A request that nobody decides can expire in two ways, and either or both can be used:

- **In the binding.** *Expire a waiting request after*, a unit (hours or days) and a value from 1 hour to 365 days,
  stamps each new request with the time it will
  expire. A sweeper checks every minute; a request still waiting past its time is marked **Expired**, its process
  instance
  is cancelled in the engine, and the requester is told. Empty means it never expires by itself.
- **In the diagram.** A timer boundary can lead to a **`jube.decision.expire`** service task, which marks the request
  Expired (set `reason` to say why; the default is "No decision was made in time."). Use it when the deadline depends on
  the case, for example a different time per risk band. Like the other decision steps it needs an error boundary.

An expired request never changes again, so a late approval finds nothing to apply (`decision_not_pending`) and the
person
can ask again. Expiry is not rejection: the requester's notice says *Expired*, and reports can tell the two apart.

### Telling the requester

When a request ends without the action being made, the requester receives a bell notice that names the action, the case,
the outcome and the reason, and opens the case. This covers **Rejected**, **Expired**, **Failed** (the case changed, or
the
action itself was refused when it was applied) and **Withdrawn** by someone other than the requester. An applied request
needs no notice because the action visibly happened, and a requester who withdraws their own request already knows.

Three decision steps exist: `apply`, `reject` and `expire`. A binding can be saved only for an approved process that
contains a `jube.decision.apply` step, so an action can never
be sent to a process that could not apply it.

**Two requests of the same kind on one case cannot be pending together**: a second attempt reports the first. Requests
of different kinds are independent. A form that is bound as a decision and also starts a process starts the process
for the submission only when the person submits directly; a submission applied by the decision step is marked as made
by the process, so the start is not repeated.

## The ready-made processes

Jube ships a small library of default processes, approved, so a decision can be bound without drawing anything. The
demonstration tenant has them from the start; another tenant is given them once by the provision action of the default
content (permission 94). A reset later brings a process nobody changed up to date as a new approved version, and keeps a
process you edited exactly where it is under its own key, because other processes call it by that key. A library process
that no longer passes the deployment guard is logged and skipped. Approval is recorded as `Administrator`, the house
style
for shipped rows. The library changes no behaviour by itself.

| Key                      | Name                    | What it does                                                                                                                                                                                                                                                                                                                                                                                                                                                                                           |
|--------------------------|-------------------------|--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `decision-review`        | Review and decide       | One review task for the roles named `Administrator` and `Process Reviewer`. Approve applies the decision, reject refuses it with the reviewer's reason, seven days without a review expires it. If the apply step finds nobody other than the requester approved, the request is rejected rather than left waiting. It works for every kind of decision.                                                                                                                                               |
| `decision-two-reviews`   | Two reviews then decide | Two different reviewers one after the other, either can reject, both must approve. Bind it with `RequiredApprovers` of 2. Seven days without a review at either step expires it.                                                                                                                                                                                                                                                                                                                       |
| `approval-review`        | Approve a change        | One reviewer other than the maker approves or rejects a change to a model. See *Approving a model's changes with a process*.                                                                                                                                                                                                                                                                                                                                                                           |
| `escalate-on-breach`     | Escalate on breach      | A task for the `Administrator` and `Process Reviewer` roles, due in four working hours, started by a case event on *case checklist SLA breached*.                                                                                                                                                                                                                                                                                                                                                      |
| `request-information`    | Request information     | A task to ask for information, then wait for a message named `information-received`, which starts a review of the reply; three days of silence start a task to chase it.                                                                                                                                                                                                                                                                                                                               |
| `platform-health-review` | Platform health review  | Asks the Process Observer agent for the health of the process engine as this tenant can see it, emails first when it is critical, and gives the Administrator and Process Reviewer roles thirty minutes to read the summary. It has a start form, so **Start a process** on a case asks for the email address or addresses to tell and passes them to the process as the variable `to`. The demonstration workflow offers it, with its form *Platform health review request*. Needs Ask Jooby enabled. |
| `triage-new-case`        | Triage a new case       | Looks up the review queue in the `review_routing` decision table and creates a review task, with a shorter due time for senior cases. Started by a case event on *case created*.                                                                                                                                                                                                                                                                                                                       |
| `review_routing`         | Review routing          | A DMN decision table naming the review queue from a case's priority (4 and above is senior). Edit it to match the tenant, then submit and approve it.                                                                                                                                                                                                                                                                                                                                                  |

Seventeen further library processes are worked examples of real compliance work, each with a demonstration case and a
walkthrough in the [Scenarios](../Scenarios/index.md) section: `sanctions-hit-adjudication`, `source-of-funds-request`,
`enhanced-due-diligence`, `adverse-media-and-pep-review`, `periodic-kyc-refresh`, `suspicious-activity-report-filing`,
`card-fraud-customer-confirmation`, `chargeback-handling`, `dormant-account-reactivation`, `model-change-control`,
`rule-tuning-approval`, `case-qa-sampling`, `alert-backlog-escalation`, `payment-hold-decision`, `intake-form-routing`,
`case-evidence-snapshot` and `case-summary-by-language-model`. They are installed approved with the Administrator
account as the run-as user, because their automatic steps are Jube tools, and their step tables are on the scenario
pages.

To use it, open the Case Workflow and its **Process decisions** card (or a status, form or macro and its **Processes**
card), choose **New**, set **What the process does** to the decision, choose *Review and decide* (key `decision-review`)
as the **Process** and leave **Enabled** on. In the demonstration workflow, *Detailed Account Financial
Transactions Cases*, a close binding to `decision-review` is already present and **switched on**, and the demonstration
model has an approval binding to `approval-review` that is also switched on; the reopen, hold release and hold refusal
bindings are present and **switched off**. Close case PRC-CLOSE-1 to see the feature end to end.

The review task is offered to the roles named `Administrator` and `Process Reviewer`, the second being the role of the
demonstration user `Reviewer`, because a library process cannot know a tenant's role
names. To use a different role, **clone** the process: open it in the process catalogue, change the candidate group on
the
review task, submit it, and have a second person approve it. The clone is a new version, so the library version is left
as
it was.

Alongside the library, the demonstration workflow gets **switched-off** bindings: close, reopen, hold release and hold
refusal to `decision-review`, two **switched-off** case events, *Escalate on checklist breach* and *Triage new cases*,
and one **switched-on** case event, *Information received*, which turns a note added to a case into the message
`information-received` for a waiting *Request information* process. The
demonstration model gets a switched-off approval binding to `approval-review`. Nothing changes until you switch one on.

### The steps of each ready-made process

These tables are generated from the documentation inside each diagram, so the file explains itself wherever it travels
and this page cannot drift from it. A test fails if they differ.

**Review and decide** (`decision-review`)

<!-- steps:decision-review -->

| Step               | Kind   | What happens                                                                                                                                            |
|--------------------|--------|---------------------------------------------------------------------------------------------------------------------------------------------------------|
| Requested          | Start  | A decision request is made on a case and a binding starts this process for it.                                                                          |
| Review the request | Person | Read the request and its reason. Approve it if the action should go ahead, or reject it and say why.                                                    |
| Rejected?          | Choice | Decides whether the reviewer rejected the request. A rejection goes to Reject, anything else is applied. Arrows: Rejected to Reject; Approved to Apply. |
| P7D                | Wait   | Waits seven days for the review. If nobody has reviewed the request by then it expires.                                                                 |
| Reject             | Jube   | Rejects the request and tells the person who made it. (jube.decision.reject)                                                                            |
| Apply              | Jube   | Applies the requested decision to the case, once enough people other than the requester have approved it. (jube.decision.apply)                         |
| Expire             | Jube   | Expires the request because nobody reviewed it in time. (jube.decision.expire)                                                                          |
| Rejected           | End    | The request was rejected and the person who made it was told.                                                                                           |
| Applied            | End    | The request was approved and applied to the case.                                                                                                       |
| Expired            | End    | Nobody reviewed the request in seven days, so it expired.                                                                                               |

<!-- /steps -->

**Two reviews then decide** (`decision-two-reviews`)

<!-- steps:decision-two-reviews -->

| Step          | Kind   | What happens                                                                                                                                                                                                                     |
|---------------|--------|----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Requested     | Start  | A decision request is made on a case and a binding that asks for two approvers starts this process for it.                                                                                                                       |
| First review  | Person | Read the request and its reason. Approve it if the action should go ahead, or reject it and say why. A second person reviews it after you.                                                                                       |
| Rejected?     | Choice | Decides whether the first reviewer rejected the request. A rejection goes to Reject, anything else goes to the second review. Arrows: Rejected by the first reviewer to Reject; Approved by the first reviewer to Second review. |
| P7D           | Wait   | Waits seven days for the first review. If nobody has reviewed the request by then it expires.                                                                                                                                    |
| Reject        | Jube   | Rejects the request and tells the person who made it. (jube.decision.reject)                                                                                                                                                     |
| Second review | Person | Read the request and its reason. The first reviewer approved it. Approve it if the action should go ahead, or reject it and say why.                                                                                             |
| Expire        | Jube   | Expires the request because nobody reviewed it in time. (jube.decision.expire)                                                                                                                                                   |
| Rejected      | End    | A reviewer rejected the request and the person who made it was told.                                                                                                                                                             |
| Rejected?     | Choice | Decides whether the second reviewer rejected the request. A rejection goes to Reject, anything else is applied. Arrows: Rejected by the second reviewer to Reject; Approved by both reviewers to Apply.                          |
| P7D           | Wait   | Waits seven days for the second review. If nobody has reviewed the request by then it expires.                                                                                                                                   |
| Expired       | End    | Nobody reviewed the request in time, so it expired.                                                                                                                                                                              |
| Apply         | Jube   | Applies the requested decision to the case, once both reviewers have approved it. (jube.decision.apply)                                                                                                                          |
| Applied       | End    | Both reviewers approved and the request was applied to the case.                                                                                                                                                                 |

<!-- /steps -->

**Approve a change** (`approval-review`)

<!-- steps:approval-review -->

| Step                       | Kind   | What happens                                                                                                                                              |
|----------------------------|--------|-----------------------------------------------------------------------------------------------------------------------------------------------------------|
| Sent for approval          | Start  | A change to a model is sent for approval and a binding on the model starts this process for it.                                                           |
| Review the change          | Person | Check the change and its version. Approve it if it should go live, or reject it and say why.                                                              |
| Rejected?                  | Choice | Decides whether the reviewer rejected the change. A rejection goes to Reject, anything else is approved. Arrows: Rejected to Reject; Approved to Approve. |
| P7D                        | Wait   | Waits seven days for the review. If nobody has reviewed the change by then it is left for ordinary approval.                                              |
| Reject                     | Jube   | Rejects the change through the ordinary approval service. (jube.approval.reject)                                                                          |
| Approve                    | Jube   | Records the approval as each reviewer, through the ordinary approval service, so a stale version or a maker is refused. (jube.approval.approve)           |
| Left for ordinary approval | End    | Nobody reviewed the change in seven days, so the process ends and the change waits for ordinary approval.                                                 |
| Rejected                   | End    | The change was rejected and stays as it was.                                                                                                              |
| Approved                   | End    | The change was approved and is now in force.                                                                                                              |

<!-- /steps -->

**Escalate on breach** (`escalate-on-breach`)

<!-- steps:escalate-on-breach -->

| Step                 | Kind   | What happens                                                                                                                                                            |
|----------------------|--------|-------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Service level missed | Start  | A case checklist item breaches its service level and a hook starts this process.                                                                                        |
| Review the breach    | Person | A case checklist item has missed its service level. Find out why, then choose Breach resolved if it is dealt with, or Escalate and say why a supervisor must take over. |
| Escalate?            | Choice | Decides whether the reviewer chose to escalate. Escalate goes to a supervisor, anything else ends as reviewed. Arrows: Resolved to Reviewed; Escalate to Escalated.     |
| Reviewed             | End    | The reviewer found the breach resolved, so nothing more is needed.                                                                                                      |
| Escalated            | End    | The reviewer escalated the breach.                                                                                                                                      |

<!-- /steps -->

**Request information** (`request-information`)

<!-- steps:request-information -->

| Step                    | Kind   | What happens                                                                                                                                                    |
|-------------------------|--------|-----------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Information needed      | Start  | A person starts it by hand on a case. A hook that correlates the message information-received delivers the reply.                                               |
| Ask for the information | Person | Contact the person who holds the information, record what you asked for and when in a case note, then press Done.                                               |
| Reply?                  | Choice | Waits for whichever happens first: the reply message arrives, or three days pass in silence. Arrows: (unnamed) to Reply received; (unnamed) to 3 days.          |
| Reply received          | Wait   | The process carries on as soon as the reply arrives, which is the information-received message sent when a note is added to the case.                           |
| 3 days                  | Wait   | Waits three days for the reply. If none has arrived by then the information is chased.                                                                          |
| Review the reply        | Person | Read the reply that arrived as a case note and decide whether it answers the question, then choose one outcome.                                                 |
| Chase the information   | Person | The reply is overdue. Contact the person again and record it in a case note, then press Done.                                                                   |
| Answered?               | Choice | Decides whether the reply answers the question. If it does not, the information is chased. Arrows: Answered to Reviewed; Not answered to Chase the information. |
| Chased                  | End    | Three days passed without a reply and the chase task was done, so the process ends.                                                                             |
| Reviewed                | End    | The reply was checked and no further chase is needed.                                                                                                           |

<!-- /steps -->

**Platform health review** (`platform-health-review`)

<!-- steps:platform-health-review -->

| Step                             | Kind   | What happens                                                                                                                                                                                                                                                             |
|----------------------------------|--------|--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Health check requested           | Start  | A person starts it from a case with Start a process, naming who to tell if there is a problem.                                                                                                                                                                           |
| Assess the platform              | Jube   | Asks the Process Observer agent to review the engine, its task backlog, event queue and step outcomes, and to begin its reply with a verdict of OK, DEGRADED or CRITICAL. (jube.agent.process-observer)                                                                  |
| Verdict?                         | Choice | Decides from the agent's verdict. OK ends the process, CRITICAL emails engineering first, and anything else goes to a person to review. Arrows: OK to No action needed; Critical to Tell engineering it is critical; Degraded or unclear to Review the platform summary. |
| No action needed                 | End    | The platform is healthy, so no action is needed.                                                                                                                                                                                                                         |
| Tell engineering it is critical  | Jube   | Emails the people named when the process was started to say the platform review found a critical problem. (jube.notify.email)                                                                                                                                            |
| Review the platform summary      | Person | Read the evidence. Fix what you can, then say what you did.                                                                                                                                                                                                              |
| Escalate?                        | Choice | Decides from the reviewer's outcome. Escalate emails engineering, false alarm ends as a false alarm, and anything else ends as acknowledged. Arrows: Escalate to Tell engineering it is escalated; False alarm to False alarm; Acknowledged to Acknowledged.             |
| PT30M                            | Wait   | Waits thirty minutes for a person to review the summary. If nobody has, it is escalated.                                                                                                                                                                                 |
| Tell engineering it is escalated | Jube   | Emails the people named when the process was started to say the review was escalated or went unanswered. (jube.notify.email)                                                                                                                                             |
| False alarm                      | End    | The summary was read and judged a false alarm.                                                                                                                                                                                                                           |
| Acknowledged                     | End    | The summary was read and acknowledged.                                                                                                                                                                                                                                   |
| Escalated                        | End    | The review was escalated and engineering was told.                                                                                                                                                                                                                       |

<!-- /steps -->

**Triage a new case** (`triage-new-case`)

<!-- steps:triage-new-case -->

| Step           | Kind           | What happens                                                                                                                                                                    |
|----------------|----------------|---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Case created   | Start          | A case is created and a hook starts this process.                                                                                                                               |
| Find the queue | Decision table | Applies the decision table review_routing.                                                                                                                                      |
| Senior?        | Choice         | Decides from the review queue the routing table named. Senior goes to a senior review, anything else to a standard review. Arrows: Senior to Senior review; Standard to Review. |
| Senior review  | Person         | This is a senior case. Review it now, decide what happens next and record the decision in a case note, then press Done.                                                         |
| Review         | Person         | Review the case, decide what happens next and record the decision in a case note, then press Done.                                                                              |
| Reviewed       | End            | The senior review was done.                                                                                                                                                     |
| Reviewed       | End            | The standard review was done.                                                                                                                                                   |

<!-- /steps -->

## Approving a model's changes with a process

{% comment %}SHOT id=process-model-workflows
     route=/models
     steps=open-default-model
     frame=section:Case workflows and processes of this model
     state=the demonstration model record showing the Case workflows and processes of this model panel with the diagram of its case workflow and processes and the collapsible case workflow cards, above the approval binding panel
     conveys=a model is seen with its case workflows and every process attached to them, and its approvals are bound to a process in the same place
     alt=The model record with a Case workflows and processes of this model panel showing the diagram and tables of case workflow items and the approval binding below{% endcomment %}

![The model record with a Case workflows and processes of this model panel showing the diagram and tables of case workflow items and the approval binding below](process-model-workflows.png)

A model can hand the approval of its changes (maker-checker) to a process. Open the model and its **Approval processes**
card, choose **New**, choose *Approve a change* (key `approval-review`, or your own process) as the **Process** and
leave **Enabled** on. The process
must reach a `jube.approval.approve` step, because a change sent to a process that could never approve it is refused
when
you save the binding, and every `jube.approval` step needs an error boundary like the other error-handled topics.

A person sends a change to its process from the approval page (`POST /api/EntityApprovalProcess/Start`), which starts
one
instance per entity version (the business key is `approval:<kind>:<entityId>:<version>`, so sending the same version
twice
finds the instance already running). The process receives `approvalKind`, `entityId`, `version`, `modelId`, `maker`,
`requester` and `requiredApprovers` as variables.

- **`jube.approval.approve`** does not trust the diagram. It checks that the change belongs to this instance, then takes
  the distinct people who completed a task of the instance, drops the maker, anyone without the approval permission (44)
  and anyone whose latest task outcome was `reject` (a rejection is never recorded as an approval, whatever the
  diagram routed), and requires at least the binding's `RequiredApprovers` (and the number the model requires for that
  kind of record). It then records an
  approval **as each of those people** through the ordinary approval service, so every rule of ordinary approval still
  holds: a stale version is refused (`DecisionStale`), an approval already recorded is skipped, and a redelivered step
  finds nothing left to do.
- **`jube.approval.reject`** records a rejection as the last qualifying reviewer, with the reason the reviewer typed
  (`<task>_reason`) as the note.

**Approve and Reject still work beside the process** is the binding's `AllowOutside`, on by default. Switch it off and
the
ordinary Approve and Reject refuse with the name of the process, so the process is the only way. The overlay is only
available to an approval binding. Approval tasks do not appear in *Needs your action*, which is for cases. They appear
on the Models page in the **Waiting for you**
panel, with the name of the change in place of a case number, and a person acts on one by expanding its row, with
Approve,
Reject and a reason, without leaving the page. The same panel lists the ordinary pending approvals, each decided by
expanding
its row, so a reviewer finds both kinds in one place. The *Tasks without a case* page still lists them for anyone who
prefers it.

## Asking a person: user tasks

A user task has a **form key** of the shape `jube-case-form:<form guid>` and **candidate groups**, which are role
names. The form is a Case Workflow form; the person who completes the task submits it through the normal case form
service, so every validator and permission still applies. The form shown is always the form's current version when the
task is opened.

Write each person step as an instruction. Put the instruction in the task's documentation and the diagram explains the
step to everyone who reads it: analysts see it under **What to do** in the details panel of every process diagram, and
the case page shows it as the plain-language instruction on **Your next step**. In BPMN the documentation is a child
element of the user task:

```xml
<bpmn:userTask id="Review" name="Review the reply" camunda:formKey="jube-case-form:5b7c1d0e-0000-4000-8000-000000000001" camunda:candidateGroups="Reviewer">
  <bpmn:documentation>Read the customer's reply and compare it with the transactions on the case. Approve if the explanation is complete, otherwise reject and say what is missing.</bpmn:documentation>
</bpmn:userTask>
```

Keep it to what a reviewer who has never seen the process needs to know. Steps without documentation still explain their
kind, who is asked, the due time and what happens next, but not what to do.

### Task policies

Properties on a user task, written as `camunda:property` elements, set rules the platform enforces:

- `jube.differentPerson` = `true` keeps whoever started the instance, and whoever completed any other step of the same
  instance, from completing this one. Someone who completed this same step on an earlier run of a rework loop is not
  kept out, so the reviewer who sent a draft back can review the redraft. Completed steps that carry no step id count as
  other steps.
- `jube.due` = an ISO duration (`PT4H`, `P2D`) sets a due time counted from when the task is created. A task past its
  due
  time shows as **Overdue** in *Needs your action*, writes one high-priority bell notice to the people who can complete
  it, and emits
  the *process task overdue* event (16), which a case event can start a process from.
- `jube.dueBusiness` = an ISO duration of working time (`PT8H`, `PT90M`) sets a due time counted in working hours: only
  time
  inside the tenant's working days and hours, in its time zone, and outside its holidays, is counted, so a task created
  at
  16:00 on a Friday with `PT2H` is due at 10:00 on Monday. Use it when the turnaround is measured in working hours, as
  it
  usually is for an investigation. A duration of days, such as `P2D`, would mean forty-eight working hours, so write
  hours
  instead. The guard refuses a `jube.dueBusiness` that is not a positive duration of at most 365 days, one on anything
  but a
  user task, and one on a task that also has `jube.due`: a step is due after wall clock time or after working hours, not
  both. Overdue, *Needs your action*, the Processes search, the bell notice, the event and the email all use the due
  time
  worked out this way. Timers (a wait step or a timer boundary) are not affected and always count wall clock time.

A reviewer who completes a task by approving or rejecting it sets the variables `<task>_outcome` and `<task>_reason`,
which
a gateway can test: `not empty review_outcome and review_outcome eq 'reject'`.

Claiming a task of a case locks the case to the claimant. With `ProcessTaskIdleReleaseMinutes` above 0, a claim idle for
that
long is released and the case lock given back; 0 leaves claims alone. A person with permission 84 can **reassign** a
task to
another user, with a mandatory reason.

## Asking for values when a process starts

A process can name a **start form**, a case form whose fields are filled in when a person starts the process by hand
from **Start a process** on a case. Choose the form on the process itself in the editor (select nothing on the drawing
and use **Start form**), then add rows under **Fields that become variables**: a variable name and the form field it
takes. Both are properties of the `bpmn:process`, written as `camunda:property` elements:

```xml
<bpmn:process id="platform-health-review" name="Platform health review" isExecutable="true" camunda:historyTimeToLive="90">
  <bpmn:extensionElements>
    <camunda:properties>
      <camunda:property name="jube.startForm" value="7d2f6b3e-4c19-4f0a-9a52-3b8e1d6c5a47"/>
      <camunda:property name="jube.startFormVariables" value="to=to"/>
    </camunda:properties>
  </bpmn:extensionElements>
```

`jube.startForm` is the guid of a case form. `jube.startFormVariables` is up to 20 entries of `variable=Field` separated
by `|`, with the same rules as `jube.formVariables` on a person step: a variable name starts with a letter, uses
letters, digits and underscores, does not begin with `jube` and is used once. The guard refuses a start form that is not
a guid, variables that break those rules, and either property on anything but the process itself.

A case form belongs to one case workflow, so the start form is drawn only for cases in that workflow. For a case in
another workflow the dialog says the process asks for a form the workflow does not have and does not start it. The
process is offered from **Start a process** in the usual way, by status and workflow.

When the person presses Start, Jube checks the submitted values with the form's own template and validators, files the
form on the case exactly as submitting it from the case would, and starts the process with each mapped value as a
process variable, a number or a true or false where the value is one. A value the form refuses is refused with the
form's own message and nothing is started or filed. A start made through the API without a form entry still works and
takes its variables from the request, so a case event or an agent is unaffected. The start call,
`POST /api/ProcessInstance/Start`, takes the form entry as `Entry` with the case id, the form id and the `Payload` of
field values; an entry for a process that names no start form, for another form or for another case is refused.

The demonstration workflow carries the form that *Platform health review* uses, *Platform health review request*, with
one field, `to`. It is created once and is yours to edit.

## Giving a person a choice of outcomes

A user task can declare **outcomes**, each with a key, a label and whether choosing it needs a reason. The person sees
the
labels, not the keys, as buttons to choose between (three or fewer) or as a list, with a reason box that is required for
an
outcome that needs a reason, and one **Done** button that stays unavailable until a valid choice is made. The key chosen
is
the `outcome` the task is completed with and the reason, trimmed, is the reason, so a gateway after the task routes on
the key
as it does on `approve` and `reject`. A task with no outcomes keeps the plain **Done** button, or Approve and Reject
when it
decides a request.

## Decision tables

A business rule task can call a DMN decision table by reference. Use this when routing depends on a table a risk
owner can read, for example "which role reviews a case of this priority and amount".

## Authoring checklist

- Give every automatic step an error path.
- In a process that decides a close, give the reviewers a task before `apply`; an `apply` with nobody else's approval
  raises `decision_not_approved`.
- Use case events with one instance per case unless you really want one per event.
- Keep the diagram to what Jube can do; if you need a step that does not exist yet, ask for it to be added to the
  library rather than working around the guard.
- Start with a case event that is **disabled**, test the process with **Start a process** on a case, then enable the
  case event.
