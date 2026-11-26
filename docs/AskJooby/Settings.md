---
layout: default
title: Settings and Turn Limits
nav_order: 13
parent: Ask Jooby
---

# Ask Jooby settings: seeing, changing and versioning every limit

Every knob that governs how long Ask Jooby may think, how far it may go, how much it may spend, what it retrieves and how it is checked is a catalogued setting. An administrator can see the value that is in force for each, where that value came from, the range it is allowed to take and the history of every change, and can change or revert it without restarting anything and without touching the environment of the container. This page explains what each setting does and why it exists, which ones a tenant may tighten, how a change reaches a running system, and, in the section on keeping a turn on trail, how to use the limits to deal with the behaviour that prompted most of them: Ask Jooby doing something plausible, at length, that was not what was asked.

## Where it is and who may use it

Navigate to Administration, then Ask Jooby, then the card named Ask Jooby settings. The page is at `/administration/ask-jooby-settings`.

Two permissions govern it, both granted to the Administrator role by the migration that created them. Permission 87, Read Ask Jooby Settings, shows the page and every value, its source and its history, and changes nothing. Permission 88, Write Ask Jooby Settings, additionally allows a value to be saved, reset to its default or reverted. A person who holds either is shown the card; a person who holds neither is not shown it and, if they are sent the address, is told they do not have permission. A landlord holds every permission, as elsewhere.

{% comment %}SHOT id=ask-jooby-settings-page
     route=/administration/ask-jooby-settings
     steps=none
     frame=page
     state=the Ask Jooby settings page showing the heading, the tenant box and the filter, the count of settings that differ from the default, and the first groups of settings with their source chips and the dot on overridden ones
     conveys=one page shows every Ask Jooby setting with the value in force and where it came from
     alt=The Ask Jooby settings page listing settings by group with the effective value and a source chip on each{% endcomment %}

![The Ask Jooby settings page listing settings by group with the effective value and a source chip on each](ask-jooby-settings-page.png)

The page has a second tab, Prompt additions, where an administrator adds standing guidance to what the agents are told. It is versioned in the same way and is described in [Prompt Additions](PromptAdditions.html).

## How the value in force is chosen

For every setting the service takes the first of the following that applies, and the page names which one it used with a chip beside the value, as follows.

| Order | Source chip | Where it lives | When it applies |
|---|---|---|---|
| 1 | This tenant | A row in the application, for one tenant | The setting allows a tenant to override it, and the stored value is acceptable. |
| 2 | Every tenant | A row in the application, for every tenant | A landlord has overridden the setting, and the stored value is acceptable. |
| 3 | Environment | An environment variable that was actually set | The variable is set and its value is acceptable. A variable that merely repeats the built in default is not distinguishable from no variable and is shown as Default. |
| 4 | Default | The built in default in the catalogue | Nothing above applies. |

Keeping in mind that the catalogue, which is in the code, is the single source of truth for what each setting means, what its default is and what range it may take, it follows that nothing stored in the database can ever widen a range or invent a setting. A stored row whose key the catalogue does not know, or whose value is outside the range, is ignored, and the page shows an amber note on the setting saying that a stored value is outside the allowed range and is ignored. That can only arise from a change made directly in the database, because the service refuses such a value when it is saved.

The built in default of every setting is also what the environment dictionary of the service holds, and a test fails the build if the two ever disagree. The practical consequence is that the figures on this page are the figures a freshly installed service runs with.

### When a change takes effect

A saved change takes effect in the process that saved it at once, and in every other node within 30 seconds, because each node keeps the resolved settings of a tenant for 30 seconds before reading them again. The page says so beneath the scope line. A turn that is already running is not affected: the settings are resolved once, when the message is accepted, and the turn keeps that snapshot to its end, so a turn is always internally consistent and an edit in the middle of a long investigation does not change its rules half way through.

Each top level run records a short fingerprint of the settings it started with, the settings stamp, in the `SettingsStamp` column of `AskJoobyRun`. Two turns with the same stamp ran under identical settings, and a change to any setting, or a new override version, changes it. That is what makes it possible to compare how turns behaved before and after an edit, as described in the section on keeping a turn on trail below.

## Who may change what

Every setting carries one of four override modes, shown in the table in the reference below and enforced by the service when the change is saved, not by the page.

| Mode | Meaning |
|---|---|
| Tenant may tighten | Applies to every limit. A landlord may set the value for every tenant, and a tenant administrator may set it for their own tenant, but a tenant value may never exceed what would apply without it: the every tenant override if there is one, otherwise the environment value, otherwise the default. A tenant can therefore make Ask Jooby stricter for itself and can never loosen what the platform owner has fixed. |
| Tenant may change within the range | A harmless preference, such as how many documents a search returns. A tenant may set any value inside the allowed range. |
| Landlord only | Changes the behaviour of every agent or something with a cost to the platform, such as the reasoning mode of the model. Only a landlord may set it, and only for every tenant. |
| Environment only | The models, endpoints, keys, the guard thresholds and the read only and write approval switches. They are read once when the service starts. They are shown with their source and a lock, and are changed in the environment of the container. |

The ceiling is absolute. The largest value in the allowed range is the largest value that anyone, a landlord included, can save, so a typing mistake cannot disable a limit. When a tenant value above the ceiling is refused, the message names the ceiling and says where it comes from, for example that the value cannot be above 200 and that 200 comes from the global override.

### Zero is not unlimited

Before this page existed a limit written as 0 was read as no limit at all, which is the way a runaway turn is released by a typo. Every limit now has a smallest value of 1, and a 0 is refused with a message saying so. A setting that genuinely means off is a separate True or False setting, never a number.

## Using the page

Each setting is one row, and each row shows, from left to right: a dot when the value is overridden in the application; the label and the name of the setting; a chip for the source; the value in force; a lock when you may not change it here; and a Restart required badge when only a restart makes it take effect. Beneath that are the description of the setting, the default, the allowed range and, for a tenant, the ceiling.

{% comment %}SHOT id=ask-jooby-settings-turn-limits
     route=/administration/ask-jooby-settings
     steps=scroll-to:Turn limits
     frame=section:Turn limits
     state=the Turn limits group with each limit, its description, the default and the allowed range, and the Save, Reset to default and History buttons
     conveys=each limit is edited in place with its range beside it
     alt=The Turn limits group of settings, each with a description, the default, the allowed range and buttons to save, reset and see the history{% endcomment %}

![The Turn limits group of settings, each with a description, the default, the allowed range and buttons to save, reset and see the history](ask-jooby-settings-turn-limits.png)

- **Filter.** The box at the top finds a setting by any part of its name, label or description.
- **The count.** A line reads Settings that differ from the default, followed by a number. It counts the settings overridden in the application at the scope being viewed.
- **Changing a value.** Type the new value into the box on the row, optionally say why in the note box, and choose Save. A number must be a whole number, or a decimal with a full stop, inside the allowed range. The page checks this before it asks the server, and the server checks it again. A True or False setting is a drop down. If the server refuses the change, the reason is shown under the row and nothing is saved.
- **Reset to default.** Shown only on a setting that is overridden at the scope being viewed. It does not delete anything: it closes the override, so the value falls back to the next source down, and it records a Reset version in the history.
- **History.** Opens the list of every change made to that setting at that scope, newest first, with the version number, whether it was a Set, a Reset or a Revert, the value, who made it, when, and the note. A revert shows the version it restored.
- **Revert to this.** On any version that carried a value, writes a new version with that value and points it at the version restored. Nothing is rewritten: the history shows both the change and the decision to undo it. A Reset version carries no value and offers no revert, because Reset to default is the way to go back to it.
- **Two people editing at once.** Every save quotes the latest version the editor saw. If someone else has saved since, the save is refused with a message saying the setting was changed by someone else, and the row is shown again so the new value can be seen before trying again. Version numbers are unique per setting and scope, so two saves that race can never both win.

{% comment %}SHOT id=ask-jooby-settings-history
     route=/administration/ask-jooby-settings
     steps=click:History
     frame=section:Turn limits
     state=the Turn limits group with the History panel open under the time allowed for one turn setting, listing its versions with the action, value, who made it, when and the note, and a Revert to this button on a version that carried a value
     conveys=every change is a version with who made it and why, and any earlier value can be restored
     alt=The history panel of a setting listing its versions with the action, value, user, time and note and a revert button{% endcomment %}

![The history panel of a setting listing its versions with the action, value, user, time and note and a revert button](ask-jooby-settings-history.png)

### Landlords and tenants

A landlord sees a Tenant number box. Left empty, the page shows and edits the overrides that apply to every tenant. Given a tenant number, it shows the settings in force for that tenant and edits that tenant's overrides, subject to the same rules as the tenant's own administrator would be. A tenant administrator never sees the box, sees the settings in force for their own tenant, and can never read or change another tenant's: a request that names another tenant is answered as not found, not as forbidden.

### Locked and secret rows

The models, endpoints, switches and keys show a lock and no editing controls. A key or a password is only ever shown as set or not set. Its value is never read into the answer the browser receives, which a test asserts by serialising the whole response and looking for it.

## The settings

The following tables are the catalogue as it stands. The order inside a group is the order on the page. The range is the range the service will accept; a value outside it is refused when saved and ignored when read.

### Turn limits

How long, how far and how much a single message is allowed to cost. These are the settings that decide when a turn is stopped and answers from the evidence it has, and so they are the first place to look when Jooby wanders. Every one of them is a limit, so the smallest value is 1 and zero never means unlimited.

| Setting | Default | Allowed range | Who may change it | What it does |
|---|---|---|---|---|
| `AskJoobyRootWallClockSeconds` | 600 | 10 to 3600 seconds | Tenant may tighten | **Time allowed for one turn.** The longest a single message may take, from the moment it is accepted until its answer is complete, counting the whole tree of specialists it sends out. At 70 percent of this the turn is steered to wrap up; at the limit it stops and answers from the evidence gathered so far. Raise it only for analytics turns that legitimately train or query for minutes; lower it to make a wandering turn give up sooner. |
| `AskJoobyRootIdleSeconds` | 180 | 5 to 1800 seconds | Tenant may tighten | **Silence allowed from the main agent.** How long the main agent may go without producing any output (text, a tool call or a result) before the turn is stopped as hung. A healthy model call returns in seconds, so this catches a stalled provider rather than slow work. Keep it above the slowest single tool call you expect. |
| `AskJoobyMaxModelCallsPerTurn` | 150 | 1 to 1000 calls | Tenant may tighten | **Model calls allowed per turn.** The total number of calls to the language model, across the main agent and every specialist, that one turn may make. Each tool result is followed by another model call, so this is the cleanest measure of how long a turn has been going round in circles. Ordinary turns use 5 to 30. |
| `AskJoobyMaxToolCallsPerTurn` | 120 | 1 to 1000 calls | Tenant may tighten | **Tool calls allowed per turn.** The total number of tool calls across the whole turn. A turn that approaches this is almost always searching without converging. Lowering it makes Jooby commit to an answer earlier; raising it lets large investigations run further. |
| `AskJoobyMaxAgentsPerTurn` | 24 | 1 to 200 specialists | Tenant may tighten | **Specialists that may be sent out per turn.** How many specialist agents the turn may start in total. Each one is a separate conversation with the model, so a high count is both slow and costly. Most questions need 0 to 3. |
| `AskJoobyWrapUpSeconds` | 45 | 5 to 300 seconds | Tenant may tighten | **Time allowed for a stop to wrap up.** When a turn is stopped, by the user pressing Stop or by an administrator, Jooby is given this long to write a short answer from the evidence so far. If the model has not answered in time, a summary is built from the record without the model, so a stop always ends quickly. A second Stop forces it at once. |
| `AskJoobyStopPollSeconds` | 2 | 1 to 30 seconds | Tenant may tighten | **How often a running turn checks for a stop or a steer.** How often, in seconds, the server running a turn looks for a stop or for guidance sent from another server. Where the service change bus is available the check also happens at once when a stop is sent, so this is the fallback. Lower values react faster and cost one small query per live turn per interval. |
| `AskJoobyMaxHandBacksPerTurn` | 6 | 1 to 50 hand backs | Tenant may tighten | **Hand backs allowed per turn.** How many times specialists may hand the question back because it is not theirs. Repeated hand backs mean the routing and the question disagree, and bouncing between agents never converges. |
| `AskJoobyTurnSoftLimitPercent` | 70 | 1 to 99 percent | Tenant may tighten | **Point at which a turn is steered to finish.** The share of any turn limit at which Jooby is told, once, to stop gathering and answer. It gives the model a chance to finish gracefully before the hard stop. Lower values steer earlier and keep turns tighter. |
| `AskJoobyLoopRepeatThreshold` | 3 | 2 to 20 repeats | Tenant may tighten | **Identical calls tolerated.** How many times the same tool may be called with the same arguments before the turn is treated as looping and steered to answer. Two is aggressive; above 5 a stuck model repeats itself for a long time. |
| `AskJoobyMaxSpawnDepth` | 4 | 1 to 8 levels | Tenant may tighten | **Depth of specialists calling specialists.** How many levels deep a specialist may delegate to another specialist. Each level multiplies the cost of a wrong turn. Four allows main agent, specialist, sub specialist and leaf. |
| `AskJoobyMaxIterationsPerRequest` | 40 | 1 to 200 iterations | Tenant may tighten | **Reasoning iterations for the main agent.** The most model and tool iterations the main agent may run inside one request before it is cut off. It is a second line of defence behind the per turn call limits. |
| `AskJoobyMaxIterationsPerChildRequest` | 25 | 1 to 200 iterations | Tenant may tighten | **Reasoning iterations for a specialist.** The most iterations a specialist may run for a single task. Specialists have a narrower job than the main agent, so the allowance is smaller. |
| `AskJoobyMaxFanOut` | 8 | 1 to 32 specialists | Tenant may tighten | **Specialists started in one step.** The most specialists that may be started together in a single parallel step. Above 8 the results are hard to merge and cost rises quickly. |
| `AskJoobyAgentIdleTimeoutSeconds` | 360 | 10 to 3600 seconds | Tenant may tighten | **Silence allowed from a specialist.** How long a specialist may go without producing output before it is stopped and the main agent is told it went silent. Specialists run long analytics, so this is much larger than the main agent's silence limit. |
| `AskJoobyTurnTokenBudget` | 10000000 | 10000 to 1000000000 tokens | Tenant may tighten | **Tokens allowed per turn.** The weighted token total, input and output across every model call in the turn, after which it is stopped. Cached input counts at the weight below, so a turn that reuses a large prompt prefix is cheap to run. This is a cost ceiling, not a quality control. |
| `AskJoobyAgentTokenBudget` | 2000000 | 10000 to 1000000000 tokens | Tenant may tighten | **Tokens allowed per specialist.** The same token ceiling applied to a single specialist, so one specialist cannot spend the whole turn's budget. |
| `AskJoobyMaxOutputTokens` | 12288 | 256 to 200000 tokens | Tenant may tighten | **Longest single model reply.** The most tokens the model may write in one reply. A reply that reaches it is cut off mid sentence and the turn notes a length stop, so keep it comfortably above the longest report you expect. |
| `AskJoobyCachedTokenBudgetWeight` | 0.1 | 0 to 1 ratio | Landlord only | **Weight of cached input in the token budget.** How much a cached input token counts against the token budgets compared with a fresh one. At 0.1 a cached token costs a tenth. Setting 1 makes the budget count raw tokens, which is the conservative choice if your provider does not discount cached input. |
| `AskJoobySteerBeforeFirstSpawn` | True | True or False | Landlord only | **Steer toward the retrieved answer before sending out specialists.** When True, if the main agent has already retrieved documentation that appears to answer the question and tries to send a specialist out anyway, it is told once to answer from what it has. It guards against delegating a question that retrieval has already settled. |
| `AskJoobyPlanMode` | 1 | 0 to 2 mode | Landlord only | **Whether a turn must write a plan first.** 0 off, 1 advisory, 2 required. Advisory asks the main agent to write a short plan before a turn that will make several calls or hand work over, and only counts the turns where it did not. Required refuses the first handover, or the third tool call, until a plan exists, once per turn. Off stops asking for a plan and stops reminding the agent of it; sending specialists to several stables at once still needs one. |
| `AskJoobyMaxReplansPerTurn` | 2 | 1 to 10 changes | Tenant may tighten | **Times the plan may be changed per turn.** How many times the main agent may change the steps of its plan during one turn. Marking steps done does not count; adding, removing or rewording steps does. A change beyond this is refused with a reminder of the step the agent is on, so a turn cannot keep rewriting its own goal. |
| `AskJoobyPlanMaxSteps` | 8 | 1 to 20 steps | Tenant may tighten | **Steps allowed in a plan.** The most steps a plan may have. A long plan is a sign the question is being split too finely; eight covers every ordinary turn. |
| `AskJoobyAnchorMode` | 2 | 0 to 2 mode | Landlord only | **Reminding the agent of the request during a turn.** 0 off, 1 only after a specialist reports, 2 on the schedule below as well. The reminder is added to the end of what the model reads for that call only, is never saved, and leaves the cached start of the prompt alone. It restates the request, the plan with each step marked, and the calls used so far. It is never added for an agent that has no plan or for a turn that needs only one call. |
| `AskJoobyMaxSpawnsPerAgent` | 6 | 1 to 50 specialists | Tenant may tighten | **Specialists one agent may send out per turn.** How many specialists any one agent, the main agent or a specialist itself, may start during one turn. A request beyond this is refused with a reminder to answer from the reports already received, and the turn carries on. It is the per agent counterpart of the whole turn limit above, and it stops a single agent from sending out specialist after specialist when the first few answers were enough. |
| `AskJoobyDuplicateSpawnOverlap` | 0.8 | 0.5 to 1 fraction | Landlord only | **How alike two tasks must be to count as the same.** Before a specialist is sent out, its task is compared with the tasks already given to the same kind of specialist this turn, word by word after lower casing and dropping punctuation, as the share of words the two have in common out of all the words either uses. At or above this share the specialist is not sent again: the caller is told it already reported, and shown the start of that report. 1 means only identical wording counts; lower values catch looser rewordings and risk refusing a genuinely different task. |
| `AskJoobyAnchorEveryModelCalls` | 4 | 1 to 50 calls | Tenant may change within the range | **Model calls between reminders.** Once a plan exists the reminder is added after the first tool results, after every specialist's report, straight after guidance arrives, and then once every this many model calls. Smaller numbers keep the request fresher and cost a few more tokens. |
| `AskJoobyAnchorMaxAskCharacters` | 600 | 100 to 4000 characters | Tenant may change within the range | **Longest request quoted in a reminder.** The caller's request is quoted word for word in each reminder up to this many characters, then cut. Longer quotes cost more every time a reminder is added. |
| `AskJoobyChildAskCharacters` | 800 | 100 to 4000 characters | Tenant may change within the range | **Longest request passed to a specialist.** When the main agent sends a specialist out, the caller's original request is passed along word for word, up to this many characters, ahead of the part of the work the specialist is given. It stops a constraint such as a date range or a model from being lost in the retelling. |

### Retrieval

What a documentation search returns and how much of it the model is shown. These settings decide how much the agent has to go on, and how much noise is resent on every later model call of the turn.

| Setting | Default | Allowed range | Who may change it | What it does |
|---|---|---|---|---|
| `AskJoobyRagTopK` | 3 | 1 to 20 documents | Tenant may change within the range | **Documents returned by a documentation search.** How many documentation passages come back from one search. More passages give the model more to ground on but also more to be distracted by, and each is resent on every later model call. Three to five suits most agents. |
| `AskJoobyRagMinScore` | 0.013 | 0 to 1 score | Tenant may change within the range | **Smallest fused search score kept.** Passages scoring below this after keyword and vector results are fused are dropped. Fused scores are small, so values in the hundredths are normal. Raise it if irrelevant passages keep appearing; lower it if searches return nothing useful. |
| `AskJoobyRagCandidateCount` | 40 | 1 to 200 candidates | Tenant may change within the range | **Candidates considered before ranking.** How many passages the search gathers before the reranker picks the best few. A wider pool finds more but costs more reranking. |
| `AskJoobyRagMaxCandidateCharacters` | 3500 | 200 to 20000 characters | Tenant may change within the range | **Longest candidate passage passed to the reranker.** Candidates longer than this are truncated before reranking. It bounds the reranking cost; very long passages are rarely the most relevant. |
| `AskJoobyRagPromotionBudgetCharacters` | 6000 | 500 to 50000 characters | Tenant may change within the range | **Text promoted in full from a search.** The total characters of the best passages that are returned in full rather than as a pointer. It bounds how much each search adds to the context. |
| `AskJoobyRerankerMinScore` | -100 | -1000 to 1000 score | Tenant may change within the range | **Smallest reranker score kept.** Passages the reranker scores below this are dropped. The default of -100 drops nothing, which means a search always returns its top passages even when none is relevant. Calibrate against real questions before raising it. The relevance floor below is the better control and this one should be left alone. |
| `AskJoobyRelevanceFloor` | not set | -1000 to 1000 score | Landlord only | **Smallest relevance score a returned passage may have.** Left unset, a documentation search always returns its best passages even when none of them answers the question. When set, a passage the reranker scores below this is left out, and a search where every passage falls below it says that nothing sufficiently relevant was found instead of returning noise. The reranker's scale is its own and is not comparable with the fused search score, so do not guess a value: run the golden questions, read the relevance scores shown under each passage, and set it between the scores of passages that answered and passages that did not. It has no effect while reranking is off. |
| `AskJoobyMaxSearchesPerTurn` | 16 | 1 to 500 searches | Tenant may tighten | **Documentation searches allowed per turn.** How many documentation searches one turn may make. A turn that exhausts it has been searching rather than answering. |
| `AskJoobyMaxToolResultCharacters` | 6000 | 500 to 100000 characters | Tenant may tighten | **Longest tool result shown to the model.** Tool results longer than this are truncated before the model sees them, with a note. Each result is resent on every later call, so this is the main lever on how large the context grows during a turn. |
| `AskJoobyEnableReranking` | True | True or False | Landlord only | **Rerank documentation results.** When True a reranking model reorders the fused search results. Turning it off is cheaper but noticeably less precise. |
| `AskJoobyEmbedAllMessages` | True | True or False | Landlord only | **Embed every message for later search.** When True each message is embedded so past conversations can be searched by meaning. Turning it off saves embedding calls but removes semantic history search. |
| `AskJoobyMemoryDecayHalfLifeDays` | 30 | 1 to 3650 days | Tenant may change within the range | **Half life of remembered facts.** How quickly a remembered fact loses weight in recall. After this many days a memory counts for half as much. Shorten it for fast moving facts, lengthen it for stable ones. |

### Routing and context

How a follow up message is kept with the specialist that was already working on it, and how a long conversation is summarised without losing what the next message refers to. The [routing and context page](RoutingAndContext.html) explains both.

| Setting | Default | Allowed range | Who may change it | What it does |
|---|---|---|---|---|
| `AskJoobyStickyRouting` | True | True or False | Tenant may change within the range | **Keep a follow up with the same specialist.** When True, a message that reads as a follow up to the last turn is kept with the specialist that answered that turn instead of being routed afresh. It reads as a follow up when it is short, when it refers back ("yes, do that", "and for the other model?"), or when it is close in meaning to what that specialist handles. A message that clearly moves to another subject is still routed to the specialist for that subject. Turn it off to route every message on its own. |
| `AskJoobyStickyMaxMessageCharacters` | 60 | 10 to 400 characters | Tenant may change within the range | **Longest message that counts as a short follow up.** A message of this many characters or fewer is treated as a follow up and stays with the specialist that answered the last turn, unless it clearly belongs to a different subject. Short replies such as "yes" or "go ahead" carry no subject of their own, so routing them on their own sends them to the wrong place. |
| `AskJoobyStickyEmbeddingFloor` | 0.6 | 0.3 to 0.8 score | Landlord only | **Similarity that keeps a longer message with the last specialist.** A message too long to count as short, and that does not refer back to the last turn, still stays with the specialist that answered it when its closeness in meaning to that specialist's example questions is at or above this score. It is lower than the score needed to choose a specialist outright, because a follow up on the same subject rarely repeats its wording. Higher values make routing stick less. |
| `AskJoobyCompactionKeepVerbatimMessages` | 6 | 2 to 40 messages | Tenant may change within the range | **Recent messages kept word for word after a summary.** When a long conversation is summarised, the most recent this many messages stay in the conversation exactly as written, after the summary, instead of being folded into it. What a short reply such as "yes, do that" refers to is then still in front of the model, and not only described in a summary. |
| `AskJoobyStructuredSummary` | True | True or False | Tenant may change within the range | **Write summaries under fixed headings.** When True the summary of an old conversation is written under six headings: the current goal, constraints and instructions from the user, established facts with the identifiers and data pointers they rest on, what was tried and failed, open threads and the next step, and the user's last request word for word. Turn it off to have a single free prose paragraph. |
| `AskJoobyCompactionTimeoutSeconds` | 60 | 1 to 600 seconds | Tenant may change within the range | **Time allowed to summarise a conversation.** The longest the model may take to write the summary of an old conversation. If it takes longer, or fails, the conversation is left as it was, the failure is logged, and a Summary failed event is recorded against the turn that triggered it, so it shows on the runs monitor instead of being skipped silently. The next turn tries again. |

### Staying on trail

How a turn that has moved away from what was asked is noticed, reminded and, only if you choose, ended. The [staying on trail page](StayingOnTrail.html) explains the signals, the ladder from observing to enforcing and how to move up it safely. The two settings that let a stopped turn be continued are explained on the [relevance and continue page](RelevanceAndResume.html), and the twelve that grade a turn's level and effort, which only inform and never stop a turn, on the [turn health page](TurnHealth.html).

| Setting | Default | Allowed range | Who may change it | What it does |
|---|---|---|---|---|
| `AskJoobyDriftMode` | 1 | 0 to 3 mode | Tenant may change within the range | **What happens when a turn moves away from the request.** 0 off, 1 observe, 2 steer, 3 enforce. Observe only records that a turn moved away from the request, as events and a Drift badge on the runs monitor, and never changes what the turn does. Steer also sends the main agent one reminder of the request and the step it is on, and gives it a short window to get back on track. Enforce additionally ends a turn that was reminded and did not get back, answering from the evidence it has with the reason Drift. Move from observe to steer, and from steer to enforce, only once the recorded detections have been checked against turns that really did wander. |
| `AskJoobyDriftOffPlanSpawns` | 1 | 1 to 10 specialists | Tenant may change within the range | **Off plan specialists that count as moving away.** How many specialists the main agent may send out that the plan did not name, after the one it is held back from once, before the turn counts as having moved away from the plan. A repeat of an earlier task is not counted here. Raise it for tenants whose questions legitimately change shape part way through. |
| `AskJoobyDriftStallModelCalls` | 8 | 2 to 100 calls | Tenant may change within the range | **Model calls with no progress on the plan.** When a plan exists, how many model calls may pass with no step changing status and no specialist sent out for a step before the turn counts as stalled. Ordinary turns that use a plan change a step every few calls, so a long run without one means the work is going round without reaching the next step. |
| `AskJoobyDriftNoEvidenceCalls` | 6 | 2 to 100 calls | Tenant may change within the range | **Tool calls in a row that bring nothing new.** How many tool calls in a row may return nothing new before the turn counts as having stopped learning. A call brings nothing new when it fails, when its result is identical to an earlier result in the turn, when a documentation search finds only Bites already given, or when the report came from a specialist the plan did not name. |
| `AskJoobyDriftSteerWindowCalls` | 4 | 1 to 20 calls | Tenant may change within the range | **Model calls allowed to recover after a reminder.** After a reminder in steer or enforce mode, how many model calls the turn has to show it is back on track: a plan step changing status, a specialist sent out for a step, or something new learned. A turn that updates its plan with a stated reason is also treated as back on track. In enforce mode a turn that has not recovered by the end of the window is ended and answered from the evidence it has. |
| `AskJoobyResumeEnabled` | True | True or False | Tenant may change within the range | **Let a stopped turn be continued.** When True a turn that ended for any reason other than completing keeps its plan and a short digest of the evidence it had gathered, and the Continue action, or a typed continue, starts the next turn from them instead of from nothing. Turn it off to have every message start cold. |
| `AskJoobyResumeDigestCharacters` | 2400 | 200 to 8000 characters | Tenant may change within the range | **Length of the evidence digest kept for continuing.** The most characters of evidence digest stored with a turn that ended early and handed to the turn that continues it. The digest is built by code from the record of the turn, not written by the model. Longer keeps more of what was found but is resent on the first model call of the continued turn. |
| `AskJoobyHealthEnabled` | True | True or False | Tenant may change within the range | **Show turn health.** When True each turn is graded On track, Watching or Off track, with an effort grade of Proportionate, Heavy or Extreme, shown beside the chat and on the runs monitor and available to Ask Jooby as a tool. It only informs: it never stops or steers a turn, which the drift mode alone decides. |
| `AskJoobyHealthWatchPercent` | 60 | 10 to 95 percent | Tenant may change within the range | **Share of a limit at which a turn is Watching.** When any turn limit, whether model calls, tool calls, searches, specialists, tokens or time, is used up to this percent, the turn is graded Watching. |
| `AskJoobyHealthOffTrackPercent` | 90 | 20 to 100 percent | Tenant may change within the range | **Share of a limit at which a turn is Off track.** When any turn limit is used up to this percent, the turn is graded Off track and the advice is to answer now with what has been found. |
| `AskJoobyEffortHeavyRagSearches` | 4 | 1 to 200 searches | Tenant may change within the range | **Documentation searches that make a turn heavy.** How many documentation searches in one turn count as heavy effort. By default twice as many count as extreme. A question whose answer is already known needs at most one. |
| `AskJoobyEffortHeavyToolCalls` | 10 | 1 to 500 calls | Tenant may change within the range | **Tool calls that make a turn heavy.** How many tool calls in one turn count as heavy effort. Raise it for tenants whose questions legitimately need long investigations. |
| `AskJoobyEffortHeavyDelegations` | 4 | 1 to 100 specialists | Tenant may change within the range | **Specialists that make a turn heavy.** How many specialists sent out in one turn count as heavy effort. Most questions need none to three. |
| `AskJoobyEffortHeavyWastedCalls` | 4 | 1 to 100 calls | Tenant may change within the range | **Wasted calls that make a turn heavy.** How many tool calls that repeated an earlier call or brought nothing new count as heavy effort. |
| `AskJoobyEffortHeavyCallsAfterEvidence` | 6 | 1 to 100 calls | Tenant may change within the range | **Calls after enough evidence that make a turn heavy.** How many calls made after the turn already held enough evidence to answer count as heavy effort. |
| `AskJoobyEffortHeavyTokensPerEvidence` | 40000 | 1000 to 1000000 tokens | Tenant may change within the range | **Tokens per piece of evidence that make a turn heavy.** How many tokens spent for each piece of evidence found count as heavy effort. A piece of evidence is a tool result that brought something new. |
| `AskJoobyEffortHeavySpawnsOverPlan` | 2 | 1 to 50 specialists | Tenant may change within the range | **Specialists beyond the plan that make a turn heavy.** How many more specialists than the plan has steps for count as heavy effort. It applies only when the turn wrote a plan. |
| `AskJoobyEffortExtremeMultiplier` | 2.0 | 1.1 to 10 times | Tenant may change within the range | **Multiple of a heavy threshold that makes a turn extreme.** A turn is graded Extreme when any effort measure reaches this multiple of its heavy threshold, or when three measures are heavy at once. |
| `AskJoobyEvidenceSufficientItems` | 8 | 1 to 50 items | Tenant may change within the range | **Evidence items that are enough to answer.** How many pieces of new evidence a turn needs before any further calls are counted as made after there was enough evidence. |

### Validation and suggestions

The second model pass that checks an answer against its evidence and against the question, the limits on the revision that follows a failed check, and the follow up suggestions offered beneath it. The [relevance and continue page](RelevanceAndResume.html) explains the check that the answer addresses the request.

| Setting | Default | Allowed range | Who may change it | What it does |
|---|---|---|---|---|
| `AskJoobyEnableValidation` | True | True or False | Landlord only | **Check answers against the evidence.** When True a second model pass checks each draft answer against the documentation and tool results it was based on, and a failed check triggers one revision. It is the main defence against invented detail and adds a model call. |
| `AskJoobyValidationRagMinScore` | 0.02 | 0 to 1 score | Landlord only | **Smallest search score used when checking an answer.** The retrieval floor applied while validating. Higher than the working floor so that only solid evidence can support or contradict a claim. |
| `AskJoobyValidationEnableThinking` | False | True or False | Landlord only | **Let the validator think before judging.** When True the validation call uses the model's reasoning mode. It is slower and dearer and rarely changes the verdict. |
| `AskJoobyValidationThinkingEffort` | 0 | 0 to 3 level | Landlord only | **Reasoning effort of the validator.** 0 to 3, used only when validator thinking is on. Higher is slower and more thorough. |
| `AskJoobyValidationTemperature` | 0.0 | 0 to 2 temperature | Landlord only | **Sampling temperature of the validator.** Keep at 0 so the validator gives the same verdict on the same evidence. |
| `AskJoobyOnTaskCheck` | True | True or False | Tenant may change within the range | **Check that the answer addresses the request.** When True the validation pass also judges, in the same call, whether the answer addresses what was asked: yes, partly or no. A partly or not at all verdict adds a note to the answer, lists the plan steps the answer left unaddressed when a plan exists, and raises an Off ask badge on the runs monitor. It costs no extra model call. It judges relevance only and does not say that anything stated is wrong. |
| `AskJoobyValidationWallClockSeconds` | 90 | 1 to 600 seconds | Tenant may tighten | **Time allowed for the validation pass.** The longest the validation pass may run before it is given up on and the draft answer is used as it stands. The same limit bounds each revision pass, which is given a short further allowance to finish its answer once it is reached. |
| `AskJoobyReviseMaxIterations` | 8 | 1 to 40 calls | Tenant may tighten | **Model calls a revision may make.** The most model calls the agent that revises a failed answer may make. A revision is not allowed to send out specialists, so this bounds a small piece of work rather than a whole turn. |
| `AskJoobyMaxRevisionsPerTurn` | 1 | 1 to 3 revisions | Tenant may tighten | **Revisions allowed for one answer.** How many times a failed answer may be sent back for revision and checked again. After the last allowed revision a note is added instead. One is enough for most answers; more adds calls after the answer has already been shown. |
| `AskJoobyEnableSuggestions` | True | True or False | Tenant may change within the range | **Offer follow up suggestions.** When True a final model call proposes follow up questions under each answer. Turn it off to save that call. |

### Model behaviour

How the model is asked to think and what the answer is allowed to show. Changing these changes the behaviour of every agent, which is why only a landlord may.

| Setting | Default | Allowed range | Who may change it | What it does |
|---|---|---|---|---|
| `AskJoobyEnableThinking` | False | True or False | Landlord only | **Use the model's reasoning mode for agents.** When True the main agent and specialists use the model's reasoning mode. It can improve planning and costs substantially more time and tokens. Change it as an experiment, one variable at a time. |
| `AskJoobyThinkingEffort` | 1 | 0 to 3 level | Landlord only | **Reasoning effort of agents.** 0 to 3, used only when reasoning mode is on. |
| `AskJoobyTemperature` | not set | 0 to 2 temperature | Landlord only | **Sampling temperature of agents.** Left unset the provider's default applies. Lower values make the agents more repeatable; higher values make them more varied and more likely to wander. |
| `AskJoobyThinkingDisableExplicitly` | True | True or False | Landlord only | **Tell the provider explicitly that reasoning is off.** When True and reasoning mode is off, the request carries an explicit instruction to disable it, which some providers need because they think by default. |
| `AskJoobyUtilityEnableThinking` | False | True or False | Landlord only | **Reasoning mode for routing and summaries.** When True the small utility calls, routing, titles and summaries, use reasoning mode. Almost never worth the cost. |
| `AskJoobyUtilityThinkingEffort` | 0 | 0 to 3 level | Landlord only | **Reasoning effort of routing and summaries.** 0 to 3, used only when utility reasoning is on. |
| `AskJoobyRecordPromptPrefixHash` | False | True or False | Landlord only | **Record a fingerprint of each prompt prefix.** When True each model call stores a hash of the start of its prompt so prompt cache misses can be investigated. It is diagnostic and can be left off. |
| `AskJoobyShowPromptCacheShare` | True | True or False | Tenant may change within the range | **Show the cached share of the prompt in the cost banner.** When True the cost banner states how much of the input was served from the prompt cache. |
| `AskJoobyNarrativeLengthSlippage` | 0.2 | 0 to 1 ratio | Tenant may change within the range | **Slippage allowed on the length of a narrative.** A case narrative is asked for in under 350 words. This is the share over that length which is still accepted, so 0.2 accepts up to 420 words. A narrative beyond it is sent back once with the reason and, if it is still too long, is not written. At 0 the length asked for is enforced exactly, which costs a second model turn for every near miss. |
| `EnableAskJoobyCostBanner` | True | True or False | Tenant may change within the range | **Show a cost banner under each answer.** When True each answer shows its token use and cost. |
| `AskJoobyPlanningCallThinking` | False | True or False | Landlord only | **Let the first call think, to plan.** When True the main agent's first model call, the one that writes the plan, uses the model's reasoning mode at the effort set for agents, and every later call does not. It is an experiment to see whether thinking once at the start keeps a turn on trail for less than thinking throughout. Off by default. |

### Rate limits

How often and how many turns at once a user and a tenant may start.

| Setting | Default | Allowed range | Who may change it | What it does |
|---|---|---|---|---|
| `AskJoobyRateWindowSeconds` | 60 | 1 to 3600 seconds | Tenant may tighten | **Length of the message rate window.** The window in which the message limits below are counted. |
| `AskJoobyMaxMessagesPerUserPerWindow` | 20 | 1 to 1000 messages | Tenant may tighten | **Messages a user may send per window.** How many messages one user may send within the rate window before being told to slow down. |
| `AskJoobyMaxMessagesPerTenantPerWindow` | 120 | 1 to 10000 messages | Tenant may tighten | **Messages a tenant may send per window.** How many messages all users of one tenant together may send within the rate window. |
| `AskJoobyMaxConcurrentTurnsPerUser` | 3 | 1 to 50 turns | Tenant may tighten | **Turns a user may run at once.** How many of one user's turns may be running at the same moment. |
| `AskJoobyMaxConcurrentTurnsPerTenant` | 20 | 1 to 500 turns | Tenant may tighten | **Turns a tenant may run at once.** How many turns across one tenant may be running at the same moment. It protects the shared model endpoint from a single tenant. |
| `AskJoobyMaxConcurrentToolCalls` | 4 | 1 to 32 calls | Tenant may tighten | **Tool calls running in parallel.** How many tool calls one turn may run at the same moment. |

### Tools

The size of what the web search, company search and R tools may bring back.

| Setting | Default | Allowed range | Who may change it | What it does |
|---|---|---|---|---|
| `AskJoobyWebSearchMaxResults` | 5 | 1 to 20 results | Tenant may tighten | **Results returned by a web search.** How many web pages a web search returns to the model. |
| `AskJoobyWebSearchDepth` | 2 | 1 to 2 mode | Landlord only | **Depth of a web search.** 1 for a basic search, 2 for an advanced one that reads pages more thoroughly and costs more. |
| `AskJoobyWebSearchAnswerMode` | 2 | 0 to 2 mode | Landlord only | **Whether the search provider writes a summary.** 0 none, 1 a basic summary, 2 an advanced summary. |
| `AskJoobyWebSearchRawContentMode` | 2 | 0 to 2 mode | Landlord only | **Whether page text is returned.** 0 none, 1 plain text, 2 markdown. |
| `AskJoobyOpenCorporatesMaxResults` | 5 | 1 to 50 results | Tenant may tighten | **Results returned by a company search.** How many companies a company registry search returns to the model. |
| `EnableAskJoobyR` | True | True or False | Landlord only | **Allow agents to run R.** When True agents may write and run R analysis scripts, where an R server is configured. |

### Chat audit

The model written analysis that accompanies a downloaded chat audit.

| Setting | Default | Allowed range | Who may change it | What it does |
|---|---|---|---|---|
| `AskJoobyEnableAiAnalysis` | True | Set in the environment | Environment only | **Analyse audited chats with a model.** When True the chat audit export includes a model written analysis of the conversation. Read when the service starts. |
| `AskJoobyAiAnalysisTimeoutSeconds` | 60 | 5 to 600 seconds | Landlord only | **Time allowed for the audit analysis.** How long the model written analysis of an audited chat may take. |
| `AskJoobyAiAnalysisEnableThinking` | False | True or False | Landlord only | **Reasoning mode for the audit analysis.** When True the audit analysis uses reasoning mode. |
| `AskJoobyAiAnalysisThinkingEffort` | 0 | 0 to 3 level | Landlord only | **Reasoning effort of the audit analysis.** 0 to 3, used only when audit analysis reasoning is on. |
| `AskJoobyAiAnalysisCodeBudgetCharacters` | 16000 | 1000 to 200000 characters | Landlord only | **Code and data shown to the audit analysis.** How many characters of code and tool output the audit analysis may read. |

### Models and endpoints

Shown with their source so an administrator can see what the service is running, but changed only in the environment and effective only when the service restarts. A key or password is shown only as set or not set, and its value is never sent to the browser.

| Setting | Default | Allowed range | Who may change it | What it does |
|---|---|---|---|---|
| `EnableAskJooby` | False | Set in the environment | Environment only | **Ask Jooby is switched on.** Whether Ask Jooby is available at all. Read when the service starts. |
| `AskJoobyReadOnly` | False | Set in the environment | Environment only | **Ask Jooby may only read.** When True agents are given no tools that change anything. |
| `AskJoobyRequireWriteApproval` | True | Set in the environment | Environment only | **Writes need the user's approval.** When True every change an agent proposes waits for the user to approve it in the chat. Leave on. |
| `AskJoobyApiEndpoint` | https://inference.do-ai.run/v1 | Set in the environment | Environment only | **Chat model endpoint.** The base address of the chat completion service. |
| `AskJoobyApiKey` | not set | Set in the environment | Environment only | **Chat model key.** The key for the chat completion service. Never shown. |
| `AskJoobyModel` | deepseek-v4.1-flash | Set in the environment | Environment only | **Chat model.** The model that powers the main agent and specialists. Change one variable at a time while measuring. |
| `AskJoobyEmbeddingModel` | bge-m3 | Set in the environment | Environment only | **Embedding model.** The model that embeds text for search and routing. |
| `AskJoobyEmbeddingApiEndpoint` | https://inference.do-ai.run/v1 | Set in the environment | Environment only | **Embedding endpoint.** The base address of the embedding service. |
| `AskJoobyEmbeddingApiKey` | not set | Set in the environment | Environment only | **Embedding key.** The key for the embedding service. Never shown. |
| `AskJoobyRerankerModel` | bge-reranker-v2-m3 | Set in the environment | Environment only | **Reranker model.** The model that reorders search results. |
| `AskJoobyRerankerApiEndpoint` | https://inference.do-ai.run/v1 | Set in the environment | Environment only | **Reranker endpoint.** The base address of the reranking service. |
| `AskJoobyRerankerApiKey` | not set | Set in the environment | Environment only | **Reranker key.** The key for the reranking service. Never shown. |
| `AskJoobyValidationModel` | deepseek-v4.1-flash | Set in the environment | Environment only | **Validation model.** The model that checks answers against the evidence. |
| `AskJoobyValidationApiEndpoint` | not set | Set in the environment | Environment only | **Validation endpoint.** The base address of the validation service. Unset means the chat endpoint. |
| `AskJoobyValidationApiKey` | not set | Set in the environment | Environment only | **Validation key.** The key for the validation service. Never shown. |
| `AskJoobyAiAnalysisModel` | deepseek-v4.1-flash | Set in the environment | Environment only | **Audit analysis model.** The model that writes the audit analysis. |
| `AskJoobyAiAnalysisApiEndpoint` | not set | Set in the environment | Environment only | **Audit analysis endpoint.** The base address of the audit analysis service. Unset means the chat endpoint. |
| `AskJoobyAiAnalysisApiKey` | not set | Set in the environment | Environment only | **Audit analysis key.** The key for the audit analysis service. Never shown. |
| `AskJoobyChatInputPromptInjectionMainThreshold` | 0.97 | Set in the environment | Environment only | **Prompt injection threshold.** The score at or above which a chat message is refused as a prompt injection. |
| `AskJoobyEnableChatInputTopicBoundary` | True | Set in the environment | Environment only | **Topic boundary check.** When True chat messages outside Jube's subject matter are refused. |
| `AskJoobyWebSearchProvider` | 1 | Set in the environment | Environment only | **Web search provider.** 1 is Tavily. |
| `AskJoobyWebSearchApiKey` | not set | Set in the environment | Environment only | **Web search key.** The key for the web search provider. Never shown. |
| `AskJoobyWebSearchApiEndpoint` | https://api.tavily.com/search | Set in the environment | Environment only | **Web search endpoint.** The address of the web search provider. |
| `AskJoobyOpenCorporatesApiKey` | not set | Set in the environment | Environment only | **Company registry key.** The key for the company registry service. Never shown. |
| `AskJoobyOpenCorporatesApiEndpoint` | https://api.opencorporates.com/v0.4 | Set in the environment | Environment only | **Company registry endpoint.** The address of the company registry service. |
| `AskJoobyRunRetentionDays` | 365 | Set in the environment | Environment only | **Run record retention.** Subject to EnableInfrastructureHealthMetricsPurge being True, the number of days of Ask Jooby run records kept, with their routing decisions and guard rejections, where the conversation is not evidence of a case. 365 by default; 0 keeps them for ever. Runs of a conversation that a case narrative or triage recommendation recorded follow AskJoobyEvidentialRunRetentionDays instead. |
| `AskJoobyEvidentialRunRetentionDays` | 2190 | Set in the environment | Environment only | **Evidential run retention.** Subject to EnableInfrastructureHealthMetricsPurge being True, the number of days of Ask Jooby run records kept, with their routing decisions and guard rejections, where the conversation is evidence of a case because a case narrative or triage recommendation recorded it. 2190, six years, by default; 0 keeps them for ever. Never removed while the case is under legal hold. Set to the period the jurisdiction requires. |
| `AskJoobyConversationRetentionDays` | 2190 | Set in the environment | Environment only | **Conversation message retention.** Subject to EnableInfrastructureHealthMetricsPurge being True, the number of days of Ask Jooby conversation messages kept. 2190, six years, by default; 0 keeps them for ever. Messages of a conversation tied to a case under legal hold are never removed. Only messages are removed; the conversation rows remain. |
### Pricing the calls

The cost of a turn on the runs monitor and in the chat is worked out from rates held in the database, not in the environment. Chat calls are priced from rows of `AskJoobyEndpointFee` with an `EndpointKindId` of 1, embedding calls from rows with an `EndpointKindId` of 2, and each row gives the days of the week and the time of day it applies to and a rate per million input, cached input and output tokens. A turn's total cost is shown only when every call in it found a rate, so one missing band makes the total empty rather than a confident partial figure.

A fresh installation seeds an all week embedding band at a **placeholder of 0.01 per million input tokens**. It is a stand in so that turns which search the documentation have a total at all, and it is not the provider's price. Set it from the provider's price list before relying on a cost figure: update the `RateInputPerMillionTokens` of the row whose `EndpointKindId` is 2 (the chat rows are seeded as time of day bands for the default model and need the same check if another model is used). The change is live for the next turn; turns already recorded keep the cost they were given. The embedding calls the router makes to choose a specialist are not recorded as embedding calls, so they are not priced.

## Keeping a turn on trail

Ask Jooby is built to work through a question with tools, and where it needs to it hands part of the question to a specialist, which is a separate conversation with the model with its own tools. A turn that goes well is a handful of model calls. A turn that goes badly looks plausible for a long time: it searches again for what it has already found, sends out a specialist whose answer the question did not need, hands the question back and forth, or keeps gathering when it could answer. The limits above are the trail markers, and the following is how to read the symptom and choose the setting.

The practice that matters more than any individual value is to change one setting at a time, write a note saying why, give it long enough to see a difference in real use, and compare. The History panel is the record of what was tried; Revert is how a bad idea is undone in a click.

| What is seen | What is probably happening | What to change, and which way |
|---|---|---|
| Answers arrive eventually but take minutes, and the closing note says a time limit was reached | Jooby is gathering without converging | Lower `AskJoobyRootWallClockSeconds` and `AskJoobyMaxModelCallsPerTurn` so the turn commits to an answer earlier. Keep the model call limit above 30, since ordinary turns use 5 to 30. |
| The same search or query appears again and again | Jooby cannot tell it has the answer, or the tool returned nothing new | Lower `AskJoobyLoopRepeatThreshold` to 2 or 3 so the repeat is steered at once. Lower `AskJoobyMaxSearchesPerTurn`. |
| Many specialists are started for a question one lookup would settle | Over delegation | Lower `AskJoobyMaxAgentsPerTurn` and `AskJoobyMaxFanOut`, and lower `AskJoobyMaxSpawnDepth` to 2 or 3 so a wrong turn costs less. |
| The question is passed between specialists | The routing and the question disagree | Lower `AskJoobyMaxHandBacksPerTurn`. A persistent bounce is a routing defect, not a setting. |
| An answer ignores or contradicts something said earlier in the same turn | The context has grown so large that the early evidence is diluted | Lower `AskJoobyMaxToolResultCharacters`, since every result is resent on every later call, and lower `AskJoobyRagTopK`. |
| Retrieval brings back plausible but irrelevant passages | Nothing is dropped below the relevance floor | Raise `AskJoobyRagMinScore` in small steps. The reranker floor `AskJoobyRerankerMinScore` is deliberately -100, which drops nothing, until it has been calibrated against real questions. |
| Confident detail that is not in any document or result | The answer was not checked | Confirm `AskJoobyEnableValidation` is True, which only a landlord can change. |
| A turn is stopped early and the user wants more | The limits are tighter than the work needs | Raise the limit that the closing note names, one step, and note why. The ceiling in the range is the most anyone can set. |
| A tenant is using too much | One tenant is the heavy user | Tighten that tenant's limits from the landlord view of that tenant, or lower the rate limits. A tenant may tighten its own. |

### Comparing before and after

Because every top level run records the settings stamp, the effect of a change can be measured rather than argued about. The SQL below, run against the reporting connection or through the Ask Jooby SQL tools, groups turns by stamp and shows how each stopped and how long it took. A turn ended by a limit has a stop reason on its top level run; 1 is a normal finish and 14 is a turn cancelled by the application. Every other code is an early stop: 2 soft steer, 3 to 11 the limits (iteration cap, wall clock, idle, budget, spawn cap, tool cap, depth, loop detected and hand back cap), 12 guard block, 13 error, 15 stopped by the user, 16 drift and 17 abandoned. The query counts all of them as stopped early.

```sql
SELECT "SettingsStamp",
       COUNT(*)                                             AS "Turns",
       AVG("DurationMs") / 1000.0                           AS "AverageSeconds",
       COUNT(*) FILTER (WHERE "StopReasonId" = 1)           AS "FinishedNormally",
       COUNT(*) FILTER (WHERE "StopReasonId" NOT IN (1, 14)) AS "StoppedEarly"
FROM "AskJoobyRun"
WHERE "ParentAskJoobyRunId" IS NULL
  AND "CreatedDate" > NOW() - INTERVAL '14 days'
GROUP BY "SettingsStamp"
ORDER BY MIN("CreatedDate");
```

Each row is a stretch during which the settings were the same. Read the History panel alongside it to see which edit began each stretch. A change that lowers the average without raising the share stopped early is a good one; one that raises the share stopped early has tightened beyond what the work needs, and Revert is one click.

## A worked example

A landlord wants every tenant limited to five minutes for a turn, and one tenant, whose analysts run long investigations, to keep the default.

1. Navigate to Administration, then Ask Jooby, then Ask Jooby settings. Leave the Tenant number box empty. In the Turn limits group, on Time allowed for one turn, type 300, write in the note box that the platform is capping turns at five minutes while the turn behaviour is measured, and choose Save. The chip changes to Every tenant, the dot appears, and the line at the top counts one more setting that differs from the default.
2. Navigate to the same page as the tenant administrator of the other tenant. The setting shows 300 with the chip Every tenant, and beneath it, in the tenant view, the line that a tenant may not exceed 300. Typing 600 and choosing Save is refused with a message that the value cannot be above 300 and that 300 comes from the global override. A tenant that wanted to be stricter could type 120 and save.
3. To let the long running tenant keep a larger allowance, the landlord does not edit the tenant's row, because a tenant row can only tighten. The landlord instead leaves the global value at the larger figure and tightens the other tenants individually, using the Tenant number box. That is the cost of making limits tighten only.

The same change through the interface of the service is a single request. The tenant number is sent as `tenantRegistryId` in the body only by a landlord, and is omitted otherwise. A landlord reads the settings of one tenant from `GET /api/AskJoobySetting/ByTenantRegistryId/{tenantRegistryId}`.

```
PUT /api/AskJoobySetting/AskJoobyRootWallClockSeconds
Content-Type: application/json

{ "value": "300", "changeNote": "cap turns at five minutes while behaviour is measured", "expectedVersion": 0 }
```

The response is the setting as it now stands, here cut to the members that matter. A category, a type and an override mode travel as numbers, `categoryId` (1 Turn limits, 2 Retrieval, 3 Validation, 4 Model behaviour, 5 Rate limits, 6 Tools, 7 Chat audit, 8 Infrastructure, 9 Routing and context, 10 Staying on trail), `typeId` (1 whole number, 2 decimal, 3 true or false, 4 text) and `overrideModeId` (1 landlord only to 4 environment only); the version history carries `actionId` (1 set, 2 reset, 3 revert).

```json
{
  "key": "AskJoobyRootWallClockSeconds",
  "categoryId": 1,
  "effectiveValue": "300",
  "source": "Global",
  "default": "600",
  "min": "10",
  "max": "3600",
  "version": 1,
  "latestVersion": 1,
  "editable": true
}
```

A value that is not acceptable is answered with status 400 and a body that names each fault with the field it concerns (`Value`, `ChangeNote` or `Version`), a code such as `ValueBelowMinimum` or `EnvironmentOnly` and a sentence in plain words in the language of the user, and a save over someone else's change with status 409. No message from the database is ever returned. The other routes are `GET /api/AskJoobySetting` for the list, `GET /api/AskJoobySetting/{key}/Versions` for the history, `POST /api/AskJoobySetting/{key}/Reset` and `POST /api/AskJoobySetting/{key}/Revert` with a body naming the version to restore.

## Seeing it in the demonstration data

A new installation carries a short version history on two settings of the demonstration tenant, so that History and Revert have something to show. The changes were made through this page's own API on a copy of the demonstration data and captured (see [Demonstration Data Captured from Real Use](../Testing/ExecutedSeedData.html)). Both settings finish on the platform default, so nothing about how Ask Jooby behaves is altered by the demonstration data.

| Setting                                              | What was done, each step with its change note                                                              |
|------------------------------------------------------|------------------------------------------------------------------------------------------------------------|
| Time allowed for one turn (AskJoobyRootWallClockSeconds) | Set to 300, set to 420, reverted to version 1 (300 again), then reset to the default of 600. Four versions. |
| Searches allowed in one turn (AskJoobyMaxSearchesPerTurn) | Set to 10, then reset to the default of 16. Two versions.                                                  |

Open the page for the tenant, find either setting and open its history: each row states who made the change, when, the value and the note. Reverting to any version writes a new version; it never rewrites an old one.

## Behind the page

The settings are stored in two tables. `AskJoobySetting` holds one row per override per scope, with a null tenant meaning every tenant, and a partial unique index guarantees there is at most one live row per scope and key. `AskJoobySettingVersion` is the append only history, one row for every set, reset and revert. The application database role has no DELETE grant, so a reset closes the row logically by setting Deleted, DeletedDate and DeletedUser, which is also what keeps a later override of the same key from reusing a version number. Both tables carry comments on every column that the retrieval pipeline reads, so Ask Jooby can explain them to a person who asks.

The code reads every Ask Jooby setting through one resolver rather than from the environment directly, and a convention test fails the build if a direct read of an Ask Jooby setting reappears. The values read once when the service starts, such as the endpoints, go through a single startup reader that refuses a name the catalogue does not know, so a setting cannot exist without being seen, versioned and documented here.
