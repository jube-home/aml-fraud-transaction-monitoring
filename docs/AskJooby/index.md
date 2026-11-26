---
layout: default
title: Ask Jooby
nav_order: 10
has_children: true
---

# Ask Jooby

Ask Jooby is the conversational agent layer over the Jube service surface. The pages in this section describe the tools
an agent calls, how a turn is orchestrated across agents, how the Pasture (the searchable documentation and code corpus)
is populated, how large results are cached behind a `data_pointer`, and how traffic is screened in both directions. The
catalogue of agents and every operation they own is in the [Agent Hierarchy](../AgentHierarchy/index.md) section, nested
beneath this one.

## Who can see a conversation

A conversation, its messages and the files attached to it belong to the user who created it. Another user in the same
tenant cannot list, open, send into, rate, upload to, download from or delete it, and the transcript and audit downloads
are refused to other users likewise. Tenant isolation applies first.

## What the chat window renders

Replies are rendered as Markdown with raw HTML switched off. Markdown images are replaced by the text
`[image removed: alt]` so a reply cannot make the browser fetch a remote address carrying data in the query string.
Links are safe schemes only and open in a new tab. The content security policy (`img-src 'self' data: blob:`, with no remote
image host) is the second line of defence.

## Changes need your approval

A tool that writes or deletes (a Write or Delete service operation) never runs the first time the agent asks. The server
holds the call, the chat shows a card with the tool name and the exact arguments, and nothing has changed. Approve or
Decline posts the decision to `POST /api/AskJoobyConversation/{id}/Approvals/{approvalId}`; the chat then tells Jooby,
with the exact arguments, and Jooby repeats the identical call. A change that is still waiting is listed by
`GET /api/AskJoobyConversation/{id}/Approvals`, so the card comes back when the conversation is reopened, and it comes back after the application restarts too: the waiting change is rebuilt from the held-back call recorded with the run, by the same user in the same conversation and within the 30 minutes, and is not offered once Jooby has repeated that call. A change you had already approved or declined but that Jooby had not yet repeated when the application restarted is offered again, and deciding an approval whose recorded call is gone, repeated or expired answers not found. A typed
"yes" is not an approval: only the buttons record one, and Jooby says so when asked to go ahead without it. An approval covers exactly that tool with exactly those arguments, once, for that user
in that conversation, and expires after 30 minutes; the agent cannot approve its own request because only an
authenticated call from the conversation's owner can. A restore point is still taken immediately before the approved
write. Writing to the tenant-wide (System) memory needs the same approval. `AskJoobyRequireWriteApproval=False` switches
the card off; `AskJoobyReadOnly=True` removes write tools altogether.

## Limits

Chat sends are limited per user and per tenant in a rolling window, and the number of replies streaming at once is
capped per user and per tenant. A refusal is HTTP 429 with a localised message and `Retry-After`. Settings:
`AskJoobyRateWindowSeconds` 60, `AskJoobyMaxMessagesPerUserPerWindow` 20, `AskJoobyMaxMessagesPerTenantPerWindow` 120,
`AskJoobyMaxConcurrentTurnsPerUser` 3, `AskJoobyMaxConcurrentTurnsPerTenant` 20. Counted per process, so a multi-node
deployment multiplies the figure. Tool calls and tokens per turn are bounded by the
`AskJoobyMaxSearchesPerTurn`, `AskJoobyMaxConcurrentToolCalls` and token budget settings.

Every one of these limits, and the rest of the turn limits, retrieval, validation and model settings, can be seen with the value in force and its source, changed, versioned and reverted under Administration, then Ask Jooby, then Ask Jooby settings, without a restart. A limit has a smallest value of 1, so zero never means unlimited, and a tenant may tighten but never loosen what the platform owner has set. The page, the override rules and guidance on tuning the limits to keep a turn on trail are in [Settings and Turn Limits](Settings.html).

How a turn is kept on what was asked, by a plan whose steps carry a status and a reminder of the request added to the end of what the model reads, is in [The plan and the anchor](TurnPlan.html). How a specialist is held back from repeating a task, from being sent more than a set number of times by one agent, or from being sent when the plan did not ask for it, is in [Sending specialists out](Delegation.html).

How a message that follows on from the last one is kept with the same specialist, and how a long conversation is summarised without losing the messages a short reply refers to, is in [Routing and context](RoutingAndContext.html).

How a search stops returning passages that do not answer the question, how an answer is judged against what was asked and not only against the evidence, how a turn that was stopped by a limit is picked up with its plan and what it had found, and the Not what I asked button, are in [Relevance and Continue](RelevanceAndResume.html).

How a turn that has moved away from what was asked is noticed, reminded of the request and, only if you choose, ended, and how to move that from observing to enforcing safely, is in [Staying on trail](StayingOnTrail.html).

How a turn is graded while it runs, for whether it is going the right way and whether its effort is in proportion to what it found, shown beside the chat, on the runs monitor and to Ask Jooby itself through a tool, is in [Turn health](TurnHealth.html).

Every conversation held with Ask Jooby in a tenant, whoever started it, is searched and read under Administration, then Ask Jooby, then Ask Jooby conversations. That page is where the conversations started by the case narrative, the case triage and the agent steps of processes are found, since they are kept out of the history of the user they ran as, and where a conversation that its owner deleted can still be read. It is described in [Searching Ask Jooby conversations](ConversationSearch.html).

What each turn actually did, across every user and session, is seen under Administration, then Ask Jooby, then Ask Jooby runs: how each turn ended and what it cost, a badge for each known sign of trouble, the tree of specialists it sent out, and the path it took against the plan it wrote, including the point at which it left the plan. The page, what a reader can and cannot see, and how to use it to check the effect of changing a setting are in [The Ask Jooby runs monitor](RunMonitor.html).

## Sandboxed R

`RunScript` is a separate permission and runs on the `jube-r` container: read-only filesystem, all capabilities dropped,
256 processes, 2 GB, 2 CPUs, a 300 second ceiling, and a network with no route to the database, cache or
application. The script is checked against a forbidden-function list before it runs, including file, connection,
directory and process-forking functions. Data reaches a script only as pointers resolved for the caller's own
conversation.

## Outbound calls

Web search and company-record lookups go to the single endpoint the operator configures (never a host the agent or a
user chooses), without following redirects, with a 60 second timeout, an 8 MB response cap, and every result and the
provider's synthesised answer screened for prompt injection and truncated before the agent sees them. Queries are
screened for secrets. They can contain whatever the agent chooses to ask, including names from the case in hand. There
is no per-tenant switch: `EnableWebSearch` and `EnableOpenCorporates` are deployment-wide.

A worked example of an agent step inside a process, followed from the case to the runs monitor on both the available and unavailable paths, is in [Walk through of an Ask Jooby process step](WalkThrough.html).

What Ask Jooby can, partly can and cannot do in each area of the platform, derived from the tool inventory and not from prose, with the gaps ranked by value, is in [Capabilities](Capabilities.html). The realistic asks written for each row, and the runner that executes them scripted for CI or live for tuning, are in [Golden asks](GoldenAsks.html). The conversations the demonstration tenant ships with, which of them are scripted and against which build of the documentation, are in [Seeded conversations](SeededConversations.html), and how to capture another from a real session is in [Capturing a conversation as a seed](SeedCapture.html). What has been measured about effort and the settings recommended from it are in [Tuning](Tuning.html).

