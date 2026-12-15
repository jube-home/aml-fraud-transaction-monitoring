---
layout: default
title: Orchestration Tools
nav_order: 4
parent: How a Run Works
grand_parent: Ask Jooby
---

# Orchestration tools: planning, delegation, hand-back, clarifying questions, and workflows

Six tools make up the control surface AskJooby uses to run a run across more than one agent: writing a plan before
delegating, delegating one or many sub-tasks to specialist Joobriks, handing a sub-task back to whoever sent it,
stopping a run outright to ask the caller a clarifying question, and following (and recording progress against) a
graph-directed workflow.

## `WritePlan`: the run's plan, kept as state

`PlanTool.WritePlan` (`Jube.AskJooby/Tools/Delegation/PlanTool.cs`) writes the plan for the current run, before
anything is handed over: each step's description, which specialist it goes to (or none, if the calling agent will
answer it itself), which stable (domain) owns that specialist, and a concrete check for knowing the step worked --
the tool's description insists this must be "a concrete result you can observe, not 'it is done'." Each step also
carries a status (pending, in progress, done, blocked or skipped). The first call writes the plan and every later call
resends the whole list with the statuses brought up to date; changing the steps themselves is a replan, which carries a
reason and is allowed `AskJoobyMaxReplansPerTurn` times a run, after which the call is refused with a message naming the
step the agent is on and the plan stays as it was. The plan is held in `TurnActivityLedger`, each call writes a
`PlanWritten` or `PlanUpdated` event and streams a `Plan` item that the chat draws as a card, and `TurnAnchorChatClient`
restates the plan at the end of the model's messages. See [The plan and the anchor](RunPlan.html).

This is a hard gate, not just a prompt convention. `AgentFactory.cs` adds a `PlanTool` for an agent only when
delegation is actually possible for it, and which plan the tool records against depends on depth: at depth 0 (Jooby
itself, the root orchestrator) it records against `context.TurnActivity`, the whole run's plan; at depth 1
or deeper (a stable supervisor delegating within its own stable) it records a *stable-scoped* plan instead, via the
`ownerStable` constructor argument, and `WritePlan` refuses any step there whose specialist does not belong to that
same stable -- "hand that step back to Jooby rather than planning it here." With `AskJoobyPlanMode` at 2 (required) the
first handover, or the third tool call, is refused once until a plan exists; at the default of 1 an unplanned single
handover is allowed and counted, and a handover to several stables at once still needs a plan.

`WritePlan` validates its own input before recording anything: between 1 and `AskJoobyPlanMaxSteps` steps (8 unless
changed), every step
needs both a description and a check, and a step's named `Specialist` is resolved against
`AgentDefinitions.HierarchyDomainOf` -- if the specialist's real owning stable disagrees with a `Stable` the caller
also supplied, the call is rejected outright rather than silently preferring one or the other.

## `SpawnAgent`/`SpawnAgents`: delegating to a Joobrik

`SpawnAgentTool` (`Jube.AskJooby/Tools/Delegation/SpawnAgentTool.cs`) delegates a self-contained sub-task to a
specialist agent (a "Joobrik") and returns only that Joobrik's finished report -- its own tool calls and reasoning
never reach the caller, only the final answer. `SpawnAgent` takes one `agentType`/`task` pair; `SpawnAgents` takes
two or more independent sub-tasks and runs them concurrently (`Task.WhenAll`), returning every report together,
labelled by which sub-task produced it. `SpawnAgents` exists specifically for sub-tasks that do not depend on each
other or on anything only the caller knows beyond what it put in each task's own self-contained description --
where one step depends on another's answer, `SpawnAgent` is used in sequence instead.

Several refusals are enforced in code before a Joobrik is ever actually spawned, each returning a specific
instruction back to the model rather than a bare error:

* **Token budget exhaustion.** `childContext.TokenBudget?.IsExhausted` stops further spawning outright and tells
  the model to take stock, report what it has established, name what it was about to delegate next, and ask
  whether it is on the right lines -- rather than silently truncating the run.
* **Delegation not allowed.** `RefuseDelegateNotAllowed` checks the spawning agent's own `AllowedDelegates` list (from
  `AgentDefinitions.All`); an `agentType` not on that list, or the current caller not being permitted to use
  it, is refused by name.
* **No plan yet.** `RefuseWithoutPlan` -- at depth 0, a single `SpawnAgent` call is allowed without a plan (only
  `SpawnAgents` whose tasks span more than one stable strictly requires one at the root), but every unplanned handover
  is still
  counted (`NoteUnplannedHandover`) in `UnplannedHandovers`.
* **Fan-out without a stable-scoped plan.** `RefuseFanOutWithoutStablePlan` -- a stable supervisor (depth 1) sending
  several Joobriks of its own stable at once must first call `WritePlan` for that stable specifically.
* **A plan exists but omits this stable.** `RefuseUnplannedStable` -- at depth 0, once a plan exists, a handover to
  a stable the plan never named is refused; the plan has to be extended with a step for that stable, or the agent
  has to answer that part itself.

Each spawned run is watched by an idle-timeout watchdog (`AgentIdleWatchdog`) and, when `context.TokenBudget` is in
play, cut off if the run's overall token budget is overrun mid-run (`Guarded`) -- in either case the Joobrik is
"called in" or "sent back to the woodlands for a lie down," and whatever partial report it had written by then is
returned to the caller labelled as likely incomplete, rather than the caller waiting indefinitely or getting
nothing at all. When a spawned Joobrik calls `HandBack` instead of answering (see below), `SpawnAgent`/`SpawnAgents`
run that into a specific instruction back to the delegating agent: act on it now, by routing to the named owner if
it is one of the delegating agent's own specialists, or by handing back further if not -- "ending this run with no
reply at all is not a valid way to act on a hand-back."

Both tools' own descriptions repeat the same instruction found throughout this tool family: when combining several
specialists' separately-returned numbers or rows into one finding, cache them with `CacheAssembledTable`
(`docs/AskJooby/Tools/DataPointerCache.md`) before reporting onward, rather than repeating them as prose -- that is the
only way the combined result becomes chartable or exportable afterwards.

## `HandBack`: returning a sub-task to whoever owns it

`HandBackTool.HandBack` (`Jube.AskJooby/Tools/Delegation/HandBackTool.cs`) is how a spawned Joobrik ends its own
sub-task when the answer belongs to a slice it does not hold. The tool's own description is specific about timing:
call this "the moment you establish that the answer is not in your own operations -- not after writing SQL against
another slice's tables, and not after reporting that you could not find it." Calling `HandBack` ends the sub-task
outright -- its description says to write nothing further afterward.

Three arguments shape what happens next: `whatIsNeeded` (phrased as the question the *next* specialist has to
answer, not a summary of the current agent's own difficulty -- "Not stated." where there genuinely is no specific
question), `whatIEstablished` (what was worked out before stopping, so the next specialist does not redo it --
"nothing" where that is the literal truth), and `owningAgent`, which is deliberately conservative: it is named only
when the calling agent has actually seen that name in the Pasture or its own instructions, and is checked against
the real roster (`AgentDefinitions.All`) before being passed on at all -- a name that does not resolve to a real
agent is dropped rather than forwarded, with an explicit note in the reply that the claim was dropped, because "a
plausible-looking guess is worse than leaving this unnamed." An unnamed hand-back still reaches whoever can route
it; a wrong name only sends it somewhere that hands it back again; a name for an agent that does not exist is worse
than either.

## `AskClarifyingQuestion`: the run-ending question

`AskClarifyingQuestionTool.AskClarifyingQuestion` (`Jube.AskJooby/Tools/Clarification/AskClarifyingQuestionTool.cs`)
is called *instead of* writing a prose reply, specifically when the caller's request is genuinely ambiguous between
a small number of distinct, non-overlapping readings -- the tool's own description gives the example of "how many
rules do I have" when Jube has several unrelated rule types. It takes a `question`, 2-6 short `options`, and
`allowFreeText` (default `true`, so the caller can still type their own answer rather than being limited to the
offered options).

The tool returns a small JSON payload (`AskClarifyingQuestionPayload`: `question`, `options`, `allowFreeText`, and a
fixed `instruction` string) that the frontend renders as a selectable prompt -- checkboxes, not free text, unless
`allowFreeText` lets the caller type instead. The `instruction` field is the mechanic worth knowing about
specifically: it always reads "Already shown to the caller as a selectable prompt -- do not repeat the question or
options in your own reply text, and do not call any further tools this run. Your run is complete; wait for their
answer." -- and the tool's own `[Description]` repeats the same thing even more bluntly: "This call IS your entire
reply for this run -- after calling it, write nothing further and call no other tool."

This is also the one tool named by name in `ToolCallAndResultGuardChatClient`'s `SkippedTools` list
(`docs/AskJooby/HowARunWorks/AgentGuard.md`), exempted from the generic tool-*result* injection guard specifically
because its
JSON result's hardcoded `"instruction": "..."` field is exactly the literal shape ("JSON-style role injection") that
guard exists to catch in a genuinely external tool result -- but this tool's result is never externally supplied;
the `instruction` text never varies and the `question`/`options` are the model's own prior arguments, already
screened by the tool-*call* guard. "A tool whose result can carry retrieved, user-, or document-controlled content...
must never be added to this list," per that same page -- `AskClarifyingQuestion` is the one exception because its
result genuinely carries none.

## `FindGraphWorkflow`/`GetGraphWorkflow` and `GetWorkflowProgress`/`RecordWorkflowStep`: graph-directed workflows

`GraphWorkflowTool` (`Jube.AskJooby/Tools/Workflows/GraphWorkflowTool.cs`) and `WorkflowProgressTool`
(`Jube.AskJooby/Tools/Workflows/WorkflowProgressTool.cs`) are the tools behind "a Jube rule is several objects that
only work in one sequence" -- a graph-directed workflow states the order a build or a diagnosis has to proceed in,
which the rest of the documentation describes in prose but never enforces. `FindGraphWorkflow(task)` matches the
caller's own words against each catalogued workflow's exemplars, title and definition by plain word overlap --
"costs nothing -- no retrieval, no model call -- so it works when a run's search allowance is already spent" -- and
returns the best-matching candidates with their ids. `GetGraphWorkflow(id)` returns one workflow in full: every step
in order, which agent owns it (or, for an **operator step**, an explicit note that "the product cannot perform
this" and the model should say what needs doing and who must do it rather than looking for a tool), which catalogued
operations it calls, what it produces, what it requires first, and what goes wrong if it is done out of order
(`Hazard`). The catalogue these two methods search is the concatenation of three workflow sets --
`RuleTaxonomyWorkflows.All`, `PlatformOpsWorkflows.All`, and `AdvancedAnalyticsTrainingWorkflows.All` -- all defined
in code, not configuration.

`GetWorkflowProgress(workflowId)` and `RecordWorkflowStep(workflowId, nodeId, completed, note)` track how far a
workflow has got *within the current conversation specifically*: the first reports every step's state (done because
an agent said so, done because the operations it names were already run successfully and inferred complete, or
outstanding) and names the next outstanding step; the second lets an agent override that inference in either
direction -- marking done a step that has no operations of its own (an operator step, or one carried out by hand),
or, more importantly per the tool's own description, marking a step *not* done when the tool-call history makes it
look done but it is not, "because a wrong inference left standing silently skips work." Calling `GetWorkflowProgress`
before starting work on a workflow, and again after any interruption, is how an earlier run's completed steps are
not redone and do not waste the budget that stopped the previous run in the first place.

## `DescribeSystemContext`: what the platform attached to the run

`SystemContextTool.DescribeSystemContext` lists the structured context that came with the request itself: the page the
caller is on, its purpose, and the record behind it when there is one. None of it comes from the Pasture, so a claim
that traces to one of these fields is already confirmed, and an empty documentation search about it is not a gap.

## The run governor: limits across the whole run, and what happens when one is reached

A run can involve the top-level agent and a tree of Joobriks it has sent out. The per-agent iteration cap passed to
the model library cannot bound that on its own: it is per agent, and when it is reached the library simply stops
without producing an answer. `TurnGovernor` (`Jube.AskJooby/Governance/TurnGovernor.cs`) is created once per run
and shared by every agent in it, so its limits hold across the whole tree.

It counts model calls (through `GovernedChatClient`, which wraps every agent's chat client), tool calls and agents
sent out (through the run activity ledger), hand-backs, the wall clock, the token budget, and identical repeated
tool calls (through `BudgetedAiFunction`). Each limit is a setting, listed in the environment variables page under
`AskJoobyRootWallClockSeconds`, `AskJoobyMaxModelCallsPerTurn` and the others that follow it; the smallest value of each
is 1, and
zero never means unlimited.

Reaching a limit happens in two stages. At `AskJoobyTurnSoftLimitPercent` of a limit, the next model call is given
one short nudge to answer with what it already has. At the limit itself the next model call has every tool removed
and is told to answer from what has been gathered, which ends the run with an answer in place of a cut-off. A tool
or `SpawnAgent` call made after that is refused with the same instruction. If the top-level run stalls, whether by
going silent for `AskJoobyRootIdleSeconds` or by exceeding the wall clock, or fails part-way, the evidence the run
had already gathered (the documentation retrieved and the tool results) is put to the model once more with no tools
to write the answer. A run that has gathered nothing falls back to the empty-reply message instead.

The same call repeated with identical arguments is a loop: the third repeat steers, and one more ends the run. The
first time the top-level agent tries to send out a Joobrik after retrieving documentation itself, it is told once to
answer from that documentation if it covers the question (`AskJoobySteerBeforeFirstSpawn`).

Why a run ended is recorded on its top-level run as `AskJoobyRun.StopReasonId` (the codes are in the column
comment), and an early end is shown to the caller as a step saying so.

## Who a task is handed to for the records people keep

`SpawnAgent` and `SpawnAgents` name a specialist from the roster under the agent that sends it, and the specialists that
hold the tools for the records people make about cases, processes, queues and erasure are these. Each holds only the
tools of its own slice, keeps the permission of each tool, and does a write only after the person has confirmed it. The
approval of a maker-checker change, which is always a person's act, is held by none of them, though the maker's own
retract and resubmit of a suppression request is held by the suppression specialist.

| Specialist                            | Sits under                    | Holds                                                                                                                                                                   |
|---------------------------------------|-------------------------------|-------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `case-analyst.review`                 | Case Investigation Desk       | A supervisor of the five case review specialists below, so that the desk does not reach more delegates than one agent can choose between.                               |
| `case-assessments-and-links`          | `case-analyst.review`         | Links between cases, the analyst's own assessment of a case, quality reviews and the triage recommendation (read only).                                                 |
| `case-agent-replay`                   | `case-analyst.review`         | Replays of the triage prompt over closed cases, their results, dispositions and notes.                                                                                  |
| `case-reporting`                      | `case-analyst.review`         | The life cycle of a regulatory report, its approval request, submission and the feedback of the FIU, and the report profiles it starts from.                            |
| `case-suppression-requests`           | `case-analyst.review`         | Suppression requests, from the candidate values to the maker's retract and resubmit.                                                                                    |
| `entity-risk-and-sanction-exemptions` | `case-analyst.review`         | Entity risk ratings, and sanction exemptions, each proposed for a second person to decide.                                                                              |
| `case-workflow-admin.process`         | Case Workflow Governance      | A supervisor of the process operations and process observer specialists and of the four process specialists below.                                                      |
| `process-map`                         | `case-workflow-admin.process` | The process map as data: what starts each process, the instances running, and which cases have a process running or waiting on the caller.                              |
| `process-design`                      | `case-workflow-admin.process` | Process definitions, their hooks and bindings.                                                                                                                          |
| `process-configuration`               | `case-workflow-admin.process` | The processes offered on a status, the working calendar, triggers, and the dry run and backtest that rehearse a process.                                                |
| `process-recovery`                    | `case-workflow-admin.process` | Running instances and the outbox: cancelling an instance, retrying an incident and putting an event back.                                                               |
| `model-governance`                    | Model Risk and Analytics      | The governance statement of a model: owner, intended purpose, risk tier and human oversight.                                                                            |
| `inbound-queue-admin`                 | Engine Health Supervisor      | The inbound transaction queue and its dead rows, including putting them back to be retried and discarding them.                                                         |
| `erasure-requests`                    | Access Control and Tenancy    | The erasure requests of the tenant, the preview of what an erasure of a subject would meet, a request to erase, and the retraction of the caller's own pending request. |

Every tool of these specialists, with its permission and whether it reads or writes, is in
the [tool inventory](../AgentHierarchy/tool-inventory.html), and the agents in
the [agent hierarchy](../AgentHierarchy/index.html). The routing rules send an unmistakable ask straight to the one that
holds its tools, as described in [Routing and context](RoutingAndContext.html), and the capabilities each can offer,
with the ranked gaps, are in [Capabilities](../Using/Capabilities.html).

## Cross-reference

* `docs/AskJooby/Tools/DataPointerCache.md` -- `CacheAssembledTable`, which `HandBack`/`SpawnAgent`/`SpawnAgents` all
  tell
  the model to reach for before passing several gathered numbers upward.
* `docs/AskJooby/HowARunWorks/AgentGuard.md` -- `AskClarifyingQuestion`'s exemption from the tool-result guard, and the
  guard
  pipelines the rest of this tool family's retrieved/forwarded content runs through.
* `docs/AskJooby/AgentHierarchy/index.md` and `docs/AskJooby/AgentHierarchy/orchestration.md` -- the hierarchy and
  stables that
  `WritePlan`/`SpawnAgent`/`HandBack` route across, and the plan gate's models and status.
