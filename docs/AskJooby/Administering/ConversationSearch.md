---
layout: default
title: Ask Jooby Conversations and Runs
nav_order: 2
parent: Administering Ask Jooby
grand_parent: Ask Jooby
---

# Ask Jooby conversations and runs: reading what was asked across the tenant and what each run did

A user of Ask Jooby sees their own conversations, in the Conversations list of the Ask Jooby page. Nobody else sees them
there, which is right for a history but leaves no way to answer the questions an administrator, an auditor or a model
risk reviewer is asked: what has been asked of Ask Jooby in this organisation, by whom, what was it told, and what did
Ask Jooby do on the way to each answer. The Ask Jooby conversations page answers them. It lists every conversation held
with Ask Jooby in the tenant switched into, whoever started it, finds conversations by the words used in them or by what
their runs did, opens any one of them to be read from beginning to end, and opens any one run of it to show the tree of
specialists it sent out, each tool and model call, and the path it took against the plan it wrote.

A run is one question and the work done to answer it. Every run belongs to a conversation, so a conversation is read as
its runs, oldest first, with how each ended, how healthy it was and what it cost.

Reading never changes a conversation, a run or a setting, and nothing read here is sent to a model. A conversation
cannot be continued, changed, deleted or restored from the page. A person who holds the control permission can also act
on a run that is still running: stop it, and send it guidance. The person who asked a question can do the same to their
own run from the chat. Both work whichever server happens to be running the run, and are described
in [Stopping and steering a run that is running](#stopping-and-steering-a-run-that-is-running).

A process that asks the language model directly is listed too, as a conversation with one run of the agent name
`DirectPrompt`, with one model call and no tools;
see [Asking the language model from a process](../../Configuration/Models/Processes/DesignersGuide/index.md#asking-the-language-model-from-a-process).

## Where it is and who may use it

Navigate to Administration, then Ask Jooby, then the card named Ask Jooby conversations, which sits beside Ask Jooby
settings. The page is at `/administration/ask-jooby/conversations`.

It is one story of three steps, each opened from the one before, with the path above to return:

| Step          | What it shows                                                                    | Address                                                                                          |
|---------------|----------------------------------------------------------------------------------|--------------------------------------------------------------------------------------------------|
| Conversations | The list of conversations and its filters.                                       | `/administration/ask-jooby/conversations`                                                        |
| Conversation  | One conversation: its cards, the health of its runs, its runs and what was said. | `?path=conversation:` followed by the number of the conversation                                 |
| Run           | One run of that conversation in full.                                            | `?path=conversation:` and the number of the conversation, then `/run:` and the number of the run |

The address names the conversation, and the run when one is open, so that it can be bookmarked or sent to a colleague
who holds a permission. The address `/administration/ask-jooby/runs/` followed by the number of a run opens that run
inside its conversation, which is what the links from a process instance and from a task use, and
`/administration/ask-jooby/runs` opens the list of conversations.

Three permissions govern the page, all granted to the Administrator role. A person who holds any one of them is shown
the card and may open the page. A person who holds none is not shown it and, if sent the address, is told they do not
have permission, and is refused by the server on every request, not merely kept from the page.

| Permission | Name                         | What it allows                                                                                                                                                                                                                                                      |
|------------|------------------------------|---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| 89         | Read Ask Jooby Runs          | The run health, badges and tokens of each conversation in the list, the filters on runs, the runs of a conversation, and a run with its tree, tool and model calls and path, with the question, the task of every run, its result and every tool payload cut short. |
| 90         | Control Ask Jooby Runs       | Everything above, and in addition the full text of every task, result and tool payload, and the right to stop or steer any run that is running in the tenant switched into.                                                                                         |
| 91         | Read Ask Jooby Conversations | The titles, the search by words, what was said in a conversation, its attached files and the download of its transcript. A landlord holding it may also download its technical audit.                                                                               |

The permission to use Ask Jooby, 65, includes none of them.

The page covers the tenant switched into and no other, and a conversation or a run of another tenant is reported as not
existing, never as forbidden, so the page cannot be used to learn which numbers exist. This holds for the landlord too,
who reads another tenant by [switching to it](../../Concepts/MultiTenancy/EnablingMultiTenancyAndSwitching/index.html).

### Reading runs is not reading conversations

A conversation contains what the user typed and what the tools returned, which in a fraud and anti money laundering
platform means customer and transaction data. The page is built so that a person may be allowed to see how Ask Jooby is
behaving without being allowed to read what was said.

- A person who holds 89 or 90 and not 91 sees each conversation named by its number, with the first 200 characters of
  its first question beneath, and never its title. The filter on words is not offered and is refused by the server. An
  opened conversation shows its cards, the health of its runs and its runs, and a note in place of what was said. The
  transcript, the attached files and the downloads are refused.
- A person who holds 91 and neither 89 nor 90 sees the titles and what was said, and no run health, badges, tokens,
  count of running runs or filters on runs, and no runs on an opened conversation. A filter on runs is refused by the
  server.
- A run opened with permission 89 shows the task and result of each run cut to 200 characters, and each tool call's
  arguments and result cut to 500 characters. A note says when something was cut.
- Permission 90 shows the whole text. Every time a person with 90 opens a run, and every time they fetch the full
  payload of a tool call, an audit line is written naming who and which run.

{% comment %}SHOT id=ask-jooby-conversations-list
     route=/administration/ask-jooby/conversations
     steps=none
     frame=page
     state=the Ask Jooby conversations page showing the filters, the count of runs running now and the list of conversations with their user, what started them, messages, runs, run health, health badges, tokens and marks
     conveys=every conversation of the tenant is listed newest first with who it belongs to, what started it and how its runs went, and is narrowed by the filters above
     alt=The Ask Jooby conversations page with filters above a list of conversations showing user, origin, messages, runs, run health, health badges and marks{% endcomment %}

![The Ask Jooby conversations page with filters above a list of conversations showing user, origin, messages, runs, run health, health badges and marks](ask-jooby-conversations-list.png)

## What is listed

Each row is one conversation, newest first, twenty five to a page, with **Older** and **Newer** to move between pages. A
conversation that arrives while the list is being read never shifts the page: **Older** asks for the conversations older
than the last one shown.

| Column                   | Meaning                                                                                                                                                                                                                                                                       |
|--------------------------|-------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Started                  | When the conversation began, and the identity it belongs to: the user who started it, or AskJooby when a job started it.                                                                                                                                                      |
| Conversation             | The title, which opens the conversation, and beneath it a short piece of the conversation: the start of the first question, or, when words were searched for, the words around the first match with each match marked.                                                        |
| Started by               | What started the conversation, as set out below.                                                                                                                                                                                                                              |
| Last activity            | When the conversation last had a message.                                                                                                                                                                                                                                     |
| Messages                 | How many questions and answers were exchanged.                                                                                                                                                                                                                                |
| Runs                     | How many runs were run.                                                                                                                                                                                                                                                       |
| Run health               | The worst level any run of the conversation reached, On track, Watching or Off track, and beside it the heaviest effort, when that is not Proportionate. A conversation none of whose runs has a stored grade shows a dash. See [Run health](../HowARunWorks/RunHealth.html). |
| Health                   | One badge for each known sign of trouble that any run of the conversation raised, described in [Health badges](#health-badges).                                                                                                                                               |
| Tokens in / out / cached | Input, output and cached input tokens, summed over every model call of every run of the conversation, specialists included.                                                                                                                                                   |
| Marks                    | Live, when a run of it is running. Deleted, when its owner deleted it. Not what was asked, when its owner marked an answer so. Guard refusal, when a guard refused something in it.                                                                                           |

Run health, Health, Tokens and the Live mark are shown to a holder of permission 89 or 90. For them a line above the
table says how many runs are running now in the tenant, and while any conversation in the list is live, or the Run state
filter is Live, the page refreshes itself every three seconds, and stops when nothing is live.

The run health and the badges in the list are read from what each run stored when it was graded, so that the list can be
filtered without reading every run. The badges of a run that is still running appear in the list once they are stored,
and an opened conversation works them out exactly, so the two can differ for a few seconds.

Opening the expander of a row shows, to a holder of permission 91, the first question and the last answer with the
figures of the conversation, and to anyone its links to a case or process instance.

## What started a conversation

Most conversations are started by a person typing into the Ask Jooby window. Some are started by the platform itself,
running as a user that was named in its configuration: the case narrative job, the case triage job and an agent step of
a process each open a conversation in which to ask their question. Every conversation records which of these started it.
A conversation that a job started belongs to the identity AskJooby, not to the user the job ran as: AskJooby is what is
shown as its user in the list, on the conversation and in the audit log, and the user the job ran as is shown beneath it
as Run as.

| Started by     | What it is                                                                                                                                                           |
|----------------|----------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| A person       | A conversation begun in the Ask Jooby window or the Ask Jooby panel.                                                                                                 |
| Case narrative | The conversation in which the narrative of a case was written, as described in [Working a Case Note](../../Configuration/CaseManagement/WorkingCaseNote/index.html). |
| Case triage    | The conversation in which a recommendation for a case was asked for.                                                                                                 |
| Process step   | The conversation of an agent step of a process, as described in [Processes](../../Configuration/Models/Processes/index.html).                                        |

Only conversations started by a person are listed in the history of a user. The others are found here, by setting
**Started by**, and nowhere else, so they neither crowd that person's own history nor can be deleted from it by mistake.
A conversation started for a case links to that case when it is opened, and one started by a process step links to its
process instance.

## The filters

The filters narrow the list and are applied together when **Search** is chosen. **Clear** removes them all.

| Filter                                 | Effect                                                                                                                                                                                                                                                                                                                  |
|----------------------------------------|-------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Words in the title or the conversation | Conversations where every word given was used in the title or in a question or an answer. The last word matches as a beginning, so `veloc` finds velocity. Words are matched as English words, so `counting` finds count and counted. Punctuation is ignored, and up to eight words of up to forty characters are used. |
| User                                   | Conversations a person started under exactly that user name, in any letter case. Entering `AskJooby` gives every conversation a job started, and the name of the user a job ran as does not find them.                                                                                                                  |
| Started by                             | One of the four origins above.                                                                                                                                                                                                                                                                                          |
| Kept or deleted                        | Kept, which is how the page opens, deleted, or both.                                                                                                                                                                                                                                                                    |
| From and To                            | Conversations that began in the period.                                                                                                                                                                                                                                                                                 |
| Marked not what was asked              | Conversations in which the user who asked marked an answer as not what was asked.                                                                                                                                                                                                                                       |
| Refused by a guard                     | Conversations in which a guard refused an input, a tool result or a reply.                                                                                                                                                                                                                                              |
| Run state                              | Conversations with a run in one [state](#the-state-of-a-run), sent as `turnStateId`.                                                                                                                                                                                                                                    |
| Stop reason                            | Conversations with a run that ended for one reason, sent as `stopReasonId`.                                                                                                                                                                                                                                             |
| Run health at least                    | Conversations with a run that reached Watching or worse, or Off track, sent as `healthLevelId`.                                                                                                                                                                                                                         |
| Effort at least                        | Conversations with a run whose effort reached Heavy or worse, or Extreme, sent as `healthEffortId`.                                                                                                                                                                                                                     |
| Health badge                           | Conversations with a run that raised one badge, sent as `healthFlagId`.                                                                                                                                                                                                                                                 |
| Agent                                  | Conversations with a run whose first agent has exactly this name, for example `general`.                                                                                                                                                                                                                                |

The first filter is offered to a holder of permission 91 and the last six to a holder of 89 or 90.

The filters on runs are met by one and the same run: Agent `general` with Stop reason Time limit finds a conversation in
which a run of the general agent ended on the time limit, not one where one run was of that agent and another ended on
that limit. A conversation opened from a list filtered this way outlines the runs that match in its Runs grid and counts
them above it.

The filters that choose from a list travel as identifiers, as every other category does, and an identifier that is not
in the table below is refused with status 400, never ignored.

| Member           | Identifiers                                                                                                                                                                                                                        |
|------------------|------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `turnStateId`    | 1 Live, 2 Completed, 3 WrappedUp, 4 Stopped, 5 Failed, 6 Abandoned                                                                                                                                                                 |
| `stopReasonId`   | 1 Completed, 2 SoftSteer, 3 IterationCap, 4 WallClock, 5 Idle, 6 Budget, 7 SpawnCap, 8 ToolCap, 9 Depth, 10 LoopDetected, 11 HandBackCap, 12 GuardBlock, 13 Error, 14 Cancelled, 15 UserStopped, 16 Drift, 17 Abandoned            |
| `healthLevelId`  | 1 OnTrack, 2 Watching, 3 OffTrack                                                                                                                                                                                                  |
| `healthEffortId` | 1 Proportionate, 2 Heavy, 3 Extreme                                                                                                                                                                                                |
| `healthFlagId`   | 1 RetryLoop, 2 FanOut, 4 Bounce, 8 OffPlan, 16 Drift, 32 WrapUp, 64 GuardBlock, 128 EffortNoOutput, 256 Steered, 512 UserStopped, 1024 AnomalousFinish, 2048 RoutingFallback, 4096 OffAsk, 8192 NotWhatIAsked; one badge at a time |

## Deleted conversations

When a user deletes a conversation it disappears from their history, and it is not removed from the database: it is
marked as deleted, with who deleted it and when. The search finds such conversations when **Kept or deleted** is set to
Deleted or to Both, shows the Deleted mark on the row, and opens them like any other, with a notice of who deleted the
conversation and when. A user therefore cannot put a conversation beyond review by deleting it. A conversation is
removed for good only by retention or by erasure, as described in [Retention](../../Concepts/Retention/index.html).

## Reading a conversation

Opening a row shows the conversation in place of the list. From the top it shows the cards of the conversation, the
health of its runs, its runs, and what was said.

The cards give the user, what started the conversation with a link to its case or process instance where there is one,
when it began and last had a message, and the number of messages and runs.

### The health of the conversation

A strip of figures sums the runs shown in the Runs grid. It is shown to a holder of permission 89 or 90.

| Figure                   | Meaning                                                                                                                                                                                                    |
|--------------------------|------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Run health               | The worst level any run reached, with the heaviest effort beneath.                                                                                                                                         |
| Runs                     | How many runs, and beneath how many are in each state, for example 6 Completed, 1 Wrapped up, 1 Live.                                                                                                      |
| Tokens in / out / cached | The tokens of every run, and beneath the share of the input that was read from the cache. A high share means the prompt prefix is being reused; a low one means each call pays for the whole prompt again. |
| Cost                     | The total cost recorded for the runs, or a dash when none was recorded.                                                                                                                                    |
| Duration                 | The time the runs took together, and beneath how much of it was spent in model calls and how much in tool calls.                                                                                           |
| Tool calls               | How many tool calls the runs made, and beneath how many failed, how many repeated an identical call and how many times a guard refused something, or that none did.                                        |

Beneath the figures is each health badge the runs raised with the number of runs that raised it, the number of answers
the validation pass judged not to address the whole request, and the number of answers a person marked as not what was
asked.

### The runs of the conversation

The Runs grid has one row for each question asked, oldest first, and holds the latest 200 runs of a conversation, saying
so when there are more. It is shown to a holder of permission 89 or 90, and refreshes itself every three seconds while a
run is live.

| Column                   | What it shows                                                                                                                                                                                                                                                                                                                                                                                                                                        |
|--------------------------|------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Started                  | When the run began, in the viewer's own language and local time.                                                                                                                                                                                                                                                                                                                                                                                     |
| Question                 | The first 200 characters of what was asked. It is a link to the run. Beneath it are the marks Continued from run, with the number of the run it carried on from, Summarised first, when the conversation was summarised before the run because it had grown long, and Settings changed, when the settings stamp or the prompt additions fingerprint differs from the run before. A run started by a process step links back to its process instance. |
| Agent                    | The agent the question was routed to, and beneath it how it was routed: by a pattern, by similarity to known questions, as a continuation of an unfinished workflow, as a follow up to the run before (see [Routing and context](../HowARunWorks/RoutingAndContext.html)), by asking the model, by default, pinned by name, or because there were no candidates.                                                                                     |
| State                    | One of the states in the table below, and for a run that was cut short the reason.                                                                                                                                                                                                                                                                                                                                                                   |
| Run health               | The level and, when it is not Proportionate, the effort, with a note when the run was worse earlier than it ended.                                                                                                                                                                                                                                                                                                                                   |
| Health                   | One badge for each known sign of trouble, described in [Health badges](#health-badges).                                                                                                                                                                                                                                                                                                                                                              |
| Answer                   | The verdict of the validation pass on the answer, Addressed, Partly addressed or Not addressed, and Not what was asked when a person marked it so. See [Relevance and Continue](../HowARunWorks/RelevanceAndResume.html).                                                                                                                                                                                                                            |
| Duration                 | How long the whole run took, and beneath how much of it was model calls and how much tool calls.                                                                                                                                                                                                                                                                                                                                                     |
| Tokens in / out / cached | Input, output and cached input tokens, summed over every model call of every run in the run.                                                                                                                                                                                                                                                                                                                                                         |
| Cost                     | The total cost recorded for the run, when one was recorded.                                                                                                                                                                                                                                                                                                                                                                                          |
| Agents / tool calls      | How many specialists the run sent out, at every depth, and how many tool calls the whole run made, and beneath in red how many calls failed, how many repeated an identical call and how many times a guard refused something.                                                                                                                                                                                                                       |
| Plan                     | How many steps of the plan were handed to a specialist, out of how many the plan had, and in red how many specialists were sent out that the plan did not name.                                                                                                                                                                                                                                                                                      |

The expander of a row gives where the time went: the model time, the tool time with the slowest tool call named, and the
time to the first output, with the tokens, the cost, the settings stamp and the prompt additions fingerprint of the run.

### The state of a run

| State      | Meaning                                                                                                                                                                                                                                                                                                                                                                                              |
|------------|------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Live       | The run is running now. The server running it writes a heartbeat about every ten seconds, and a run is live while its latest heartbeat is no more than thirty seconds old. How long ago the run started does not matter.                                                                                                                                                                             |
| Completed  | The run finished normally.                                                                                                                                                                                                                                                                                                                                                                           |
| Wrapped up | A limit cut the run short and Ask Jooby answered from the evidence it had gathered. The reason is shown beside the state.                                                                                                                                                                                                                                                                            |
| Stopped    | Someone pressed Stop, or the run was cancelled. A stop that Ask Jooby answered shows the reason Stopped by request; a stop that had to be forced shows Cancelled.                                                                                                                                                                                                                                    |
| Failed     | The run ended in an error.                                                                                                                                                                                                                                                                                                                                                                           |
| Abandoned  | The run was recorded as running but its heartbeat stopped, which means the server that was running it went away. The page shows it as abandoned after thirty seconds without a heartbeat, and a sweep that runs every minute on each server closes it properly after a minute, recording the reason Abandoned, marking its open runs and tool calls as failed and leaving everything else as it was. |

### The reason a run ended

A wrapped up run carries one of these reasons, the same names the run governor uses, shown in the viewer's own language:
steered to finish, call limit, time limit, went quiet, token budget, too many agents, too many tool calls, too deep,
loop detected, too many hand backs, blocked by the guard, error, cancelled, stopped by request, moved away from the
request, abandoned. The reasons and the limits that cause them are described
in [Settings and Run Limits](Settings.html).

### What was said

The conversation is shown with the same chat view the person used, oldest first: headings, tables and code as they were
presented, the time and the figures beneath each answer, and the files attached to a question, images shown and other
files as links that download them. It has no text box and no rating or flag buttons. The steps Ask Jooby recorded
between a question and its answer are shown with them: the searches, the specialists it sent out, its plan, the
validation and any revision. **Download chat transcript** downloads the questions and answers as a Markdown file. A user
of the landlord tenant is also offered **Download chat technical audit**, the same bundle the Ask Jooby page offers for
the user's own conversations, here for any conversation of the tenant switched into, deleted or not. It is shown to a
holder of permission 91.

{% comment %}SHOT id=ask-jooby-conversations-record
     route=/administration/ask-jooby/conversations
     steps=open-first-row
     frame=page
     state=one conversation opened from the list, showing the user, what started it, the dates and counts, the health of its runs and its runs above the transcript of questions and answers
     conveys=a conversation is read from beginning to end as the person saw it, with its owner, its origin and what each run did above it, and cannot be changed
     alt=A conversation opened from the list with its user, origin, dates and counts, the health of its runs and its runs above a transcript of questions and answers{% endcomment %}

![A conversation opened from the list with its user, origin, dates and counts, the health of its runs and its runs above a transcript of questions and answers](ask-jooby-conversations-record.png)

## Health badges

A badge is raised by rules over the recorded runs, tool calls and model calls of a run. No model is involved, so the
badge cannot be argued with, and it is the same rule the chat audit export uses, so the export, the badges and the tests
cannot disagree.

| Badge                 | Raised when                                                                                                                                                         |
|-----------------------|---------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Retry loop            | One run called the same tool three or more times with identical arguments.                                                                                          |
| Fan out               | One run sent out more than five specialists.                                                                                                                        |
| Bounce                | Control came back to the same agent type two levels up instead of moving forward.                                                                                   |
| Off plan              | A specialist was sent out that the plan did not name, or an earlier task was repeated.                                                                              |
| Wrapped up            | A limit cut the run short.                                                                                                                                          |
| Guard block           | One guard rule fired three or more times on the conversation while the run ran.                                                                                     |
| Effort without output | A run made three or more model calls and produced no result.                                                                                                        |
| Cut off               | A model call ended because it reached the token limit or a safety filter, which often causes broken tool calls and the retries that follow.                         |
| Routing fallback      | The question fell through to the model or the no candidates tier of routing instead of matching a pattern, a similar known question, a continuation or a follow up. |
| Off ask               | The validation pass judged that the answer addressed only part of the request, or did not address it.                                                               |
| Not what I asked      | The person who asked flagged the answer as not what they asked.                                                                                                     |

The Off ask badge and the Not what I asked badge are explained
in [Relevance and Continue](../HowARunWorks/RelevanceAndResume.html): the first is a verdict by the validation pass and
the second is a flag by the person who asked. The Drift badge appears on a run the drift detector saw move away from the
request, whether it only recorded the fact, reminded the run or ended
it. [Staying on trail](../HowARunWorks/StayingOnTrail.html) explains the signals behind it. The badges Steered and
Stopped by user are live too: Steered appears on a run that was sent guidance while it ran, and Stopped by user on a run
that someone stopped.

Beside the badges, every run carries a grade for whether it is going the right way (On track, Watching or Off track) and
for whether its effort is in proportion (Proportionate, Heavy or Extreme), in the Run health column of the conversations
list and of the Runs grid, and in a panel with its reasons, meters and effort measures on the run. It is the same grade
the chat shows while the run runs, and it only informs. [Run health](../HowARunWorks/RunHealth.html) explains how it is
worked out.

## One run

{% comment %}SHOT id=ask-jooby-run-path
     route=/administration/ask-jooby/conversations
     steps=click:Cases needing attention this week, click:Which cases need attention this week?
     frame=page
     state=one run that wrote a three step plan and sent out specialists, showing the summary with its health badges and their explanations, the tree of runs and the Path tab with the plan steps, the specialists under the step they served, and the specialist that was not on the plan
     conveys=the path shows the plan, what was done under each step and the point at which the run left the plan
     alt=One run showing the tree of runs, the plan steps and the specialists sent out under each step with one marked as off the plan{% endcomment %}

![One run showing the tree of runs, the plan steps and the specialists sent out under each step with one marked as off the plan](ask-jooby-run-path.png)

Choose the question in a row of the Runs grid, or **Open**, to open the run. The top is the summary: how it ended; how
long it took, with the split between model calls and tool calls, the time to the first output and the slowest tool call;
the tokens; the cost; the run health; and the number of specialists and tool calls, with how many calls failed, repeated
an identical call or were refused by a guard. Beneath are the question, who asked and when, how it was routed, the
settings stamp and the prompt additions fingerprint.

Next is the run health panel, with the level, the effort, the reasons and the meters, and each of the seven measures of
effort set against the value at which it counts as heavy, whether or not it was reached, as described
in [Run health](../HowARunWorks/RunHealth.html). Beside it each badge the run raised is explained in a sentence, or a
line says no badge was raised.

Then comes the tree of runs: the first agent, the specialists it sent out, and the specialists they sent out. Each shows
its agent, how it ended, how long it took, its tokens and, for a specialist the first agent sent out, whether it was on
the plan. Choosing a run in the tree narrows the tool calls and model calls to that run and shows its task and result.
Choosing it again clears the choice.

Beneath the tree are five tabs: Path, Tool calls, Model calls, Health and Events.

### The path

The path is the reason the run is worth opening. It is built from what was recorded, and it shows three things.

- **The plan, as written.** Each box along the top is a step of the last plan the run wrote and accepted: its number,
  what it does, the specialist it named and, beneath, whether a specialist was handed it. A step whose specialist, or
  the stable that owns it, was sent out shows as handed over. A step nobody was sent out for shows as no evidence, which
  does not mean it was not done: a step the first agent answered itself leaves no mark.
- **What was done under each step.** A dot for each specialist sent out sits under the step it served. Hover a dot to
  see its name and how it ended, and choose it to open that run in the tree. Tool calls the first agent made itself and
  each plan that was written are listed in time order in the list under the picture, with the number of the step each
  served where there is one.
- **Where it left the plan.** A specialist that the plan did not name, or that repeated the task an earlier one had been
  given, is drawn in a separate lane marked off the plan, and a dashed line is drawn up to the first of them. The
  sentence under the picture names it, gives the reason, and says how the run ended, so that the question "what did it
  do just before it was cut off" has an answer.

A thin strip at the bottom of the picture lays the same items on a time line from the first to the last.

A run that wrote no plan says so, and still lists every specialist it sent out. A plan that was refused, for example
because it named a specialist its owner may not hand to, is listed and marked refused, and never counts as the plan in
force. When a run wrote more than one plan, a specialist is judged against the plan that was in force when it was sent
out.

#### How a specialist is judged against the plan

1. If an earlier specialist of the same type was given the same task, ignoring case and spaces, it is a repeat.
2. Otherwise, if a step names this specialist exactly, it is on the plan at that step.
3. Otherwise, if the specialist, or the stable it belongs to, is the stable of a step, it is on the plan at the first
   such step. This is how a plan that names a specialist and a run that hands the work to that specialist's stable still
   match.
4. Otherwise it is off the plan.

A step also counts as handed over when its named specialist ran beneath the stable that the first agent sent out. A run
with no plan in force is never judged.

These four rules are how runs from before the alignment was recorded are judged. A specialist started since then carries
the judgement made in code when it was started, with the step it served, and the run shows that. The path also lists a
repeat that was refused, a specialist held back once for not being in the plan, and a request refused because one agent
had already sent out its allowance, each as an item of its own named for the specialist. A refused repeat counts towards
Off plan. See [Sending specialists out](../HowARunWorks/Delegation.html).

The plan is recorded as it is written and updated (see [The plan and the anchor](../HowARunWorks/RunPlan.html)), so each
step shows the status Jooby gave it, not started, in progress, reported to check, done, blocked or skipped, and a list
under the picture gives each revision of the plan with the reason for any replan. A refused replan or a refused
unplanned handover is listed as an item of its own. The tool calls and specialists are still rebuilt from what was
recorded. A run that was run before plans were recorded as events has no statuses of its own, so its steps show handed
over or no evidence, as they always did.

### Tool calls, model calls and health

The Tool calls tab lists each tool call in time order with its tool, how it ended, how long it took, and its arguments
and result. Anything cut is marked, and a person with permission 90 gets a Show in full button on it that fetches the
whole payload. The Model calls tab lists each model call with its tokens, how it finished, how long it took and how long
before the first output. The Health tab lists each finding with the run it concerns and how often it happened, and any
guard rejections on the conversation while the run ran.

{% comment %}SHOT id=ask-jooby-run-health
     route=/administration/ask-jooby/conversations
     steps=click:Variables of the fraud model, click:List every variable of the fraud model with its type., open-tab:Health
     frame=page
     state=the page of a run that called the same tool three times with identical arguments and had a model call cut off, with its Health tab open listing the retry loop and the cut off finding beside the run each concerns
     conveys=a badge is always backed by a finding that names the tool or agent and the run it came from
     alt=The Health tab of a run listing a retry loop finding for the same query tool called three times and a cut off finding{% endcomment %}

![The Health tab of a run listing a retry loop finding for the same query tool called three times and a cut off finding](ask-jooby-run-health.png)

### Events

The Events tab lists what was done to the run from outside while it ran, and what the run's own controls did, in order:
each stop requested, each piece of guidance sent, the moment the run was told once that it was close to a limit, each
time the drift detector saw the run move away from the request with the signals that fired, each reminder of the request
it sent, the moment the run was wrapped up from the evidence, the verdict of the validation pass on whether the answer
addressed the request, the flag a person made on the answer, and the run it continued when it was started by Continue,
which are described in [Relevance and Continue](../HowARunWorks/RelevanceAndResume.html). Each line says who did it, or
whom the run ran for, and when. It never shows the text of guidance, which is in the conversation transcript where the
user can read it. It also lists, after the run has ended, a conversation summary made because the conversation had grown
long, or the failure of one: Conversation summarised, with how many messages were folded in and how many were kept word
for word, and Summary failed, with the reason, a timeout, an error or an empty summary. They are described
in [Routing and context](../HowARunWorks/RoutingAndContext.html#a-summary-that-fails-is-seen-not-skipped).

## Stopping and steering a run that is running

{% comment %}SHOT id=ask-jooby-run-controls
     route=/administration/ask-jooby/conversations
     steps=click:Transactions held for payment review, click:Explain why transaction 90412 was held
     frame=page
     state=the page of a run that is running now, opened by a person who holds the control permission, showing the Stop button and the box for guidance above the tree of runs
     conveys=a running run can be stopped or steered from where it is read, and guidance is shown to the user as coming from an administrator
     alt=The page of a running run with a Stop button and a box for sending guidance to the run{% endcomment %}

![The page of a running run with a Stop button and a box for sending guidance to the run](ask-jooby-run-controls.png)

A run that is live shows two controls to a person who holds permission 90, above the tree of runs on the run.

**Stop.** Choosing Stop asks for confirmation, and Yes, stop it sends the request. The run does not simply die. Its
tools are taken away, the specialists it sent out are cancelled, and Jooby is given a short time to say, from what it
has already found, what is established, what could not be checked and what it would have done next. That answer reaches
the user with the banner "Stopped on request", the run is recorded with the reason Stopped by request and the badge
Stopped by user, and Ask Jooby can be asked to carry on afterwards.

- The time Jooby gets to write that answer is the setting `AskJoobyWrapUpSeconds`, 45 seconds unless changed. If the
  model has not answered in time, or is not answering at all, nothing waits on it: a summary is built from the record of
  the run without the model, listing the plan as written, the tools called and how many of them failed, and the
  specialists sent out, and it says plainly that it was not written by the model.
- A second Stop forces the run to end at once. The button reads Force stop once a stop has been requested. A forced run
  is recorded with the reason Cancelled, and still shows the summary built from the record.
- A stop on a run that has already finished does nothing and says so, and changes nothing. A stop that arrives as the
  run ends never carries over to the next question.

**Guidance.** Typing in the box and choosing Send guidance passes the text to the run's next model call as something the
caller has said, which takes precedence over the plan where the two disagree. The text is held to the same injection
guard as a chat message, may be up to 2,000 characters, and a refusal is plain and gives no detail. Guidance is never
hidden from the user: it is added to the conversation as the line "Guidance from an administrator: ..." so the person
who asked can see that someone steered their run, and the run shows a step saying the guidance arrived. The person who
asked the question can steer their own run without permission 90, by typing in the chat while it is still answering, as
before.

**Whichever server is running the run.** Chat is not tied to one server, so a stop or a piece of guidance may be
received by a different server from the one running the run. Every stop and every piece of guidance is therefore written
to the database first, and the server running the run looks for them. Where the service change bus is available (the
same Resp backed channel the settings page uses) the server running the run is woken at once; where it is not, it looks
every `AskJoobyStopPollSeconds`, two seconds unless changed. Either way each instruction is taken exactly once. For the
same reason, a second message typed while a run is running on another server is turned into guidance for that run
instead of starting a second, competing run on the same conversation.

| Control                            | Who                                                                             | Where                                                          |
|------------------------------------|---------------------------------------------------------------------------------|----------------------------------------------------------------|
| Stop and Steer on a run            | Permission 90, in the tenant of the run, which must be the tenant switched into | The run, opened from its conversation                          |
| Stop and guidance on one's own run | The person who asked, with the Ask Jooby permission                             | The chat: the Stop button, and typing while Jooby is answering |

The Stop button in the chat asks the server to stop the run, and keeps reading the reply so that the wrapped up answer
arrives; the button then reads Force stop, and pressing it again forces the run. If the server cannot be reached, or
there is no run to stop, the chat falls back to closing the reply as before.

## Reading the runs to keep Ask Jooby on trail

The page is built for a particular habit: change one thing, then look at what the runs did.

1. Note the settings stamp of a run, from its row in the Runs grid or its summary. Two runs with the same stamp ran
   under identical settings, and the mark Settings changed shows the first run of a conversation that ran under
   different ones.
2. Change one setting on the [settings page](Settings.html). The stamp of the next runs will be different.
3. Return to the list. Filter by a badge you care about, for example Off plan or Wrapped up, and compare how many
   conversations it finds before and after, and what the badge names in the path of a run that raised it.

Useful comparisons:

- **A run that wanders.** Open one that raised Off plan. The path shows the first specialist the plan did not name. If
  it is always the same one, the plan's wording or the question's routing is the cause, not the limits.
- **A run that is cut off.** Set Run state to Wrapped up and read the reasons. A run of call limits means runs are going
  round in circles. A run of time limits with few calls means a slow tool or model, which the split of the duration and
  the slowest tool call confirm.
- **A run that is expensive.** Look down the tokens column. A high cached share means the prompt prefix is being reused;
  a low one means each call pays for the whole prompt again.
- **A routing that falls through.** The Routing fallback badge marks runs that went to the model for routing. More of
  them after adding agents means their routing examples need attention.
- **A run that works too hard.** Set Effort at least to Heavy. The measures of effort on the run say which of them was
  over: searches, tool calls, specialists, repeated or empty calls, calls after there was enough evidence, tokens for
  each piece of evidence, or specialists beyond the plan.

## What is recorded when a conversation is read

Listing and searching return a short excerpt of each conversation and are not recorded. Opening a conversation with
permission 91, opening one of its attached files, downloading its transcript, and downloading its technical audit, each
write a line to the audit log, naming the person who read it, the conversation, its tenant, the user it belongs to and
whether it had been deleted:

```
area=AskJoobyConversationSearch op=Get actor=jane tenant=1 entityId=4312 entityTenant=1 owner=sam runAs=- deleted=False
```

Opening a conversation without permission 91 returns nothing that was said and writes no such line. Opening a run with
permission 90, and fetching the full payload of a tool call, write a line of the area `AskJoobyRunMonitor`.

The person whose conversation was read is not notified.

## The history of a user

Above an open conversation the Ask Jooby page shows the same cards as this page: what started it, with a link to its
case or process instance where there is one, when it began and last had a message, and the number of messages and runs.

The Ask Jooby page lists the user's own conversations beside the chat, in a pane opened with **Show Conversations**. It
remains usable by somebody with tens of thousands of conversations.

It is fetched fifty conversations at a time, most recently active first. On reaching the foot of the list the next fifty
are fetched and added beneath, and so on to the end; **Older conversations** at the foot does the same thing when
chosen. The position in the list is kept by the server as a cursor of the last conversation shown, not as a page number,
so a conversation that becomes active while the list is being scrolled is neither repeated nor skipped. When a
conversation is started, renamed, continued or deleted, the list returns to its first page, where the conversation that
changed now is.

**Search conversations** is answered by the server over all of the user's conversations, not only those already fetched.
It finds the words typed in the title or in anything said in the conversation, by the same rules as the first filter
above, a short pause after typing stops, and its results are fetched fifty at a time in the same way.

## The requests behind the page

| Request                                                          | Returns                                                                                                                                                                                                                                                                                                                                                                                                                                                                         | Permission   |
|------------------------------------------------------------------|---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|--------------|
| `POST /api/AskJoobyConversationSearch`                           | A page of conversations. The body takes `text`, `user`, `origin`, `state`, `from`, `to`, `flagged`, `guardRejected`, `turnStateId`, `stopReasonId`, `healthFlagId`, `agent`, `healthLevelId`, `healthEffortId`, `afterId` and `pageSize`, the last being at most 100. The reply carries `canReadTranscript`, `canReadTurns` and `canControl`, which say what the caller may see, `liveCount`, and on each row the run health, badges, live runs and tokens of the conversation. | 89, 90 or 91 |
| `GET /api/AskJoobyConversationSearch/{id}`                       | One conversation: its row, its runs in `turns` for a holder of 89 or 90, and everything said and done in it in `entries` for a holder of 91, when it is written to the audit log.                                                                                                                                                                                                                                                                                               | 89, 90 or 91 |
| `GET /api/AskJoobyConversationSearch/Turns/{rootRunId}`          | The conversation a run belongs to. Status 404 for a run of another tenant, a specialist run or a run that does not exist.                                                                                                                                                                                                                                                                                                                                                       | 89, 90 or 91 |
| `GET /api/AskJoobyConversationSearch/{id}/Transcript`            | The questions and answers as a Markdown file. Written to the audit log.                                                                                                                                                                                                                                                                                                                                                                                                         | 91           |
| `GET /api/AskJoobyConversationSearch/{id}/Audit`                 | The technical audit as a zip file. Landlord only. Written to the audit log.                                                                                                                                                                                                                                                                                                                                                                                                     | 91           |
| `GET /api/AskJoobyRunMonitor/{rootRunId}`                        | One run: its row, tree, tool calls, model calls, findings, path, events and run health.                                                                                                                                                                                                                                                                                                                                                                                         | 89 or 90     |
| `GET /api/AskJoobyRunMonitor/{rootRunId}/ToolCalls/{toolCallId}` | The full payload of one tool call. Written to the audit log.                                                                                                                                                                                                                                                                                                                                                                                                                    | 90           |
| `POST /api/AskJoobyRunMonitor/{rootRunId}/Stop`                  | Stops a running run, or forces it when a stop was already requested.                                                                                                                                                                                                                                                                                                                                                                                                            | 90           |
| `POST /api/AskJoobyRunMonitor/{rootRunId}/Steer`                 | Sends guidance to a running run. The body is `{"text": "..."}`.                                                                                                                                                                                                                                                                                                                                                                                                                 | 90           |
| `POST /api/AskJoobyConversation/{id}/Stop`                       | Stops the running run of one of the caller's own conversations.                                                                                                                                                                                                                                                                                                                                                                                                                 | 65           |
| `GET /api/AskJoobyConversation/{id}/Summary`                     | The figures shown above one of the caller's own conversations.                                                                                                                                                                                                                                                                                                                                                                                                                  | 65           |
| `GET /api/AskJoobyConversation`                                  | A page of the caller's own conversations started by a person. Takes `search`, `take`, at most 100, and `cursor`, which is the `nextCursor` of the page before and nothing else.                                                                                                                                                                                                                                                                                                 | 65           |

A value that is not recognised, such as an origin that does not exist, a period that ends before it begins, an
identifier that is not on the lists above or a cursor the list did not give out, is refused with status 400, whose body
names the member at fault and a code such as `PeriodInvalid`, `OriginInvalid`, `TurnStateInvalid` or
`HealthLevelInvalid`. So is a filter the caller's permissions do not cover: words without permission 91, or a filter on
runs without 89 or 90.

## Reference

| Item                                          | Value                                                                                                                                                                                                                                                                                                              |
|-----------------------------------------------|--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Page                                          | `/administration/ask-jooby/conversations`, with `?path=conversation:{conversation}` for one conversation and `?path=conversation:{conversation}/run:{run}` for one run                                                                                                                                             |
| Permissions                                   | 89 Read Ask Jooby Runs, 90 Control Ask Jooby Runs, 91 Read Ask Jooby Conversations, all granted to Administrator                                                                                                                                                                                                   |
| Question excerpt                              | 200 characters                                                                                                                                                                                                                                                                                                     |
| Task and result excerpt without permission 90 | 200 characters                                                                                                                                                                                                                                                                                                     |
| Tool payload excerpt without permission 90    | 500 characters                                                                                                                                                                                                                                                                                                     |
| Page size                                     | 25 by default, at most 100                                                                                                                                                                                                                                                                                         |
| Runs shown on a conversation                  | The latest 200                                                                                                                                                                                                                                                                                                     |
| Live                                          | A run is live while its heartbeat, written about every 10 seconds, is no more than 30 seconds old; after that a run still recorded as running is shown as Abandoned and closed by the sweep a minute later                                                                                                         |
| Refresh                                       | Every three seconds while a live run is shown                                                                                                                                                                                                                                                                      |
| Settings                                      | `AskJoobyWrapUpSeconds` (45) and `AskJoobyStopPollSeconds` (2), both on the [settings page](Settings.html)                                                                                                                                                                                                         |
| Tables                                        | `AskJoobyConversation` and `AskJoobyMessage` hold what was said; `AskJoobyRun` holds each run and its specialists, with the heartbeat, the stop request and the stored health; `AskJoobyTurnCommand` carries each stop and steer to the server running the run; `AskJoobyTurnEvent` records what was done to a run |
