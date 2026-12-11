---
layout: default
title: Demonstration Data Captured from Real Use
nav_order: 32
parent: Testing
grand_parent: Developers
---

# Demonstration Data Captured from Real Use

Several of the newer pages opened empty on a new installation, which left two questions unanswered: what is this page for, and does it work? This page answers both for the features listed below. Each was used for real, on a copy of the demonstration data, in the way a person would use it; what the application stored was captured; and the capture was turned into a migration, so every new installation opens with the same result already in place.

The point of doing it this way is that the data is evidence. A row that was typed into a migration by hand shows only that someone could write SQL. A row that the application wrote itself, in answer to its own page, shows that the feature ran from end to end: the permission was checked, the validation passed, the job picked the work up, the model answered, and the page can read the result back.

## In one minute

| If you want to                              | Go to                                                                                           |
|---------------------------------------------|-------------------------------------------------------------------------------------------------|
| See what each page now contains, and try it | The table under What is seeded, which links to a short walk through on each feature's own page. |
| Know how far to trust it                    | How it was made, and How it was checked.                                                        |
| Know what is still empty, and why           | What is not seeded yet.                                                                         |
| Do it again after changing something        | Capturing again.                                                                                |

## What is seeded

Everything below belongs to the demonstration tenant. Each seed script named on this page is a file in `Jube.Migrations/Branches/VueVapor/Seeds`, run by the migration `SeedDemonstration`. The first eight rows arrive with the seed script `SeedDemonstrationFromExecution`, save for Case triage replay, which arrives with `SeedDemonstrationAgentReplays`, the next two with `SeedDemonstrationCaseNarrativesAndTriage`, the two after with `SeedDemonstrationSavedSearchesAndFormValidators` and the last three with `SeedDemonstrationNotificationsWatcherAndElevationRanges`. Sign in as Administrator unless the walk through says otherwise; Reviewer and Supervisor are needed where a second person must decide.

| Feature and where to find it | What a new installation now shows | What it lets you see or test | Walk through |
|---|---|---|---|
| **Case triage replay**, at Administration, Governance, Case triage replay | Two completed replays over the same twenty days, one with the built in prompt (100 cases) and one with a stricter prompt (60 cases), every answer from a live model and kept with its reason and the facts it cited | The whole page: the list, a replay with its figures and what they suggest, every case with the verdict and the reason of the agent, an audit finding and notes to record, and Compare selected on two replays with 60 cases in common and 36 answered differently | [Triage recommendation](../../Configuration/CaseManagement/WorkingTriageRecommendation/index.html) |
| **Backtest**, beneath Rule tools on an Activation Rule | Two finished backtests on the MuleRingFanOut rule, one of the rule as it stands and one of an edited threshold, measured against confirmed fraud | The history of a rule, a result with true and false positives, and what a threshold change costs | [Backtest](../../Configuration/Models/Backtest/index.html) |
| **Case key risk ratings**, at Administration, Governance, Case key risk ratings | Four proposals in four states (approved by a second person, rejected, waiting, retracted) and the one rating that the approval produced, already due a review | Proposals waiting, ratings due, the history of a key, and the refusal to approve a proposal of one's own | [Working Entity Ratings](../../Configuration/CaseManagement/WorkingEntityRatings/index.html) |
| **Model governance**, at Administration, Governance, Model governance | A governance statement for each of the three demonstration models, one of them with two versions | The inventory with a review due soon, a review overdue and one in good standing, and the card Rules and scores on the Governance card of the demonstration model, where each Activation Rule and the scores `FraudScore` (monitoring threshold 0.8) and `ExampleFraudScoreLocalEndpoint` (no threshold, so 0.5) are set against the tags `ConfirmedFraud`, `FalsePositive`, `CustomerVerified` and `MoneyMule`, with the transactions held and declined in each of the last six months | [Governing and Monitoring a Model](../../Configuration/Models/GoverningAndMonitoring/index.html) |
| **Ask Jooby settings**, at Administration, Ask Jooby, Ask Jooby settings | A version history on two settings (set, set again, reverted, reset), each step with its change note | History and Revert. Both settings finish on their defaults, so behaviour is unchanged | [Ask Jooby settings](../../AskJooby/Administering/Settings.html) |
| **Prompt additions**, on the Ask Jooby settings page | Two additions with their history and the record of a third that was deleted. Both are switched off | Versions, revert, delete, and switching an addition on to watch it take effect | [Prompt additions](../../AskJooby/Administering/PromptAdditions.html) |
| **Working hours**, at Administration, Processes, Working hours | Five holidays on the tenant's calendar | A working hours due time that steps over a holiday | [Operator's Guide](../../Configuration/Models/Processes/OperatorsGuide/index.html) |
| **Saved views of the Case Key Journal**, on a case | Two saved views on one open case | Opening a saved view and seeing the scope change | [Working Case Key Journal](../../Configuration/CaseManagement/WorkingCaseKeyJournal/index.html) |
| **Triage recommendations**, on a case, in the Decide pane | Eight recommendations written by a live model on open cases: three confirmed, one not confirmed and four inconclusive. One has been accepted and one overridden with a reason, both by Reviewer; six are waiting | The Triage recommendation lightbox with a real rationale and cited facts, accepting, overriding, and what each leaves in the history of the case | [Triage recommendation](../../Configuration/CaseManagement/WorkingTriageRecommendation/index.html) |
| **Case narrative**, on a case, in Notes and research | Nine narratives written by a live model, each as the next version above the demonstration text on its case. One has been approved and fixed by Reviewer | The Ask Jooby narrative card, Earlier versions, Approve and fix on an unlocked case and its refusal on a locked one, and a narrative beside a recommendation on the same case | [Working Case Note](../../Configuration/CaseManagement/WorkingCaseNote/index.html) |
| **My filters**, on the Cases page | Two saved filters belonging to Administrator on the example Case Workflow, each finding the cases of one account | The rail, running a filter, the editor, and that a filter is private to its owner | [Working the Cases Page](../../Configuration/CaseManagement/WorkingCaseQueueAndTabs/index.html) |
| **Validators**, under a Case Workflow Form | Two validators on ExampleForm, one Required and one Length | The list of rules of a form, a submission being refused with the validator's message, and switching a rule off | [Form Validator](../../Configuration/CaseManagement/CreatingCaseWorkflowFormValidator/index.html) |
| **Notifications**, on the bell | A case taken over, for Reviewer, and entity risk reviews due, for Administrator, Reviewer and Supervisor, beside the case digest already there | The bell for more than one user, a notification that opens a case, read and unread, and that a notification is raised once | [Working Notifications](../../Configuration/CaseManagement/WorkingNotifications/index.html) |
| **Watcher**, the previous location of a key | Eight activations for two accounts, each seen in two places, raised by transactions put through the engine | Where an account was last seen, and Replay narrowed to one key | [Activation Watcher](../../Configuration/Models/ActivationWatcher/index.html) |
| **Response Elevation Ranges** that hold and decline | Level 4, which holds, and Level 5, which declines, on the demonstration model. No rule reaches either, so behaviour is unchanged | The Hold and Decline fields, and a range to raise a rule into | [Response Elevation Ranges](../../Configuration/Models/ResponseElevationRanges/index.html) |

## How it was made

1. A new database was migrated from nothing, giving the demonstration data exactly as an installation receives it, and copied.
2. The application was started against the copy. No stub or test double stood in for any part of it.
3. Each feature was used through the same API its page calls, signed in as the seeded users. Where a second person has to decide, a second seeded user decided. Where a job does the work, as with a replay or a backtest, the job did it.
4. The Case triage replays put 160 questions to a live model, deepseek-v4.1-flash, through the endpoint the application is configured with. They were run a second time on 2026-11-23, another 160 questions, once a replay had begun to keep the reason and the cited facts of the model, the first run having kept the outcome only. For that second run the two requests were placed in the table of replays as Pending, exactly as the API stores them, the copy not accepting a sign-in, and the replay job did the rest. The triage recommendations and the narratives came from the triage job and the narrative job running against the same model, a turn at a time. Seven of the nine narratives were written through the model's own provider, api.deepseek.com, where it is named deepseek-flash, the daily allowance of the first endpoint having run out; embeddings stayed on the first endpoint. Nothing else in the list needs a model.
5. The rows were read out into `Jube.Migrations/SeedTools/captures/execution-2026-11-22.json` by `Jube.Migrations/SeedTools/capture_execution.py`, and the same script wrote the migration from that file. The recommendations and the narratives were captured a day later into `Jube.Migrations/SeedTools/captures/execution-case-ai-2026-11-23.json`, which became the second migration. The saved filters and the form validators were captured into `Jube.Migrations/SeedTools/captures/execution-configuration-2026-11-23.json`, which became the third, and the notifications, the Watcher activations and the two ranges into `Jube.Migrations/SeedTools/captures/execution-engine-2026-11-23.json`, which became the fourth. The second run of the Case triage replays was captured into `Jube.Migrations/SeedTools/captures/execution-agent-replay-2026-11-23.json`, which became `SeedDemonstrationAgentReplays`; the replays were taken out of the first capture, and the first migration was written again from it by the script, neither having shipped. A migration is never edited by hand.

A captured row cannot be copied as it stands, because three things differ from one installation to the next, and the migration allows for each:

| What differs | How the migration deals with it |
|---|---|
| **Dates.** The demonstration data is dated from the day of installation. | Every captured date is stored as its distance from the moment of capture and applied to the moment of migration, so a review that was five days overdue is five days overdue on every installation. Holidays are the exception, being real days. So is anything the model wrote: a rationale or a narrative names the dates the model read, and is seeded word for word. |
| **Identities.** A case, a rule or a transaction has a different number or identifier on another database. | A case is found by its Case Workflow, its key and its position among the cases of that key; a rule by its name; a transaction by its entry key. Nothing is found by number. |
| **What is already there.** An existing installation may have used the feature. | On an existing database the seed goes to the example model when that model is still as shipped, and to the demonstration copy when a person has changed it; either way nothing a person changed is altered and each row is added only if it is absent. Every seed leaves a row in `SeedProvenance` saying which, and a seed that could not be applied is listed in the start-up log and by `SELECT "SeedKey", "Reason" FROM "SeedProvenance" WHERE "TargetId" = 3 AND "Deleted" = 0`. |

## On a database that already exists

A migration also runs on a database that has been in use, where the example model the seeds hang off may have been edited, renamed, deleted or moved. The seeds find the example model, its Case Workflow and the Administrator role by identity and not by number. Each of these seeds goes to the example model while it is still as shipped, and to a demonstration copy when a person has changed it. The copy is a second model named `Detailed Account Financial Transactions (Demonstration)`, with a Case Workflow of its own, and its description says that it is owned by the seeds and is safe to delete. Nothing in the model a person changed is touched. That includes its Case Workflow and statuses: when the model itself has been changed, even only renamed, the seeds create no workflow, status or other row under it, and everything goes to the copy.

If the example model has been deleted it is created again with its original Guid beside the deleted row, which stays deleted. If there is no tenant at all, nothing is seeded and the start-up log says so.

The `TargetId` of the row a seed leaves in `SeedProvenance` records which of three things happened: 1 means the seed went to the customer's example model, or to the resolved tenant for a seed that has no model, 2 means it went to the demonstration copy, and 3 means it could not be applied, with the reason beside it. Seeds that could not be applied are listed by the query in the table under How it was made, and by one warning each in the start-up log.

## How it was checked

The migration was applied, by the application's own migrator, to a second new copy of the demonstration data, and every feature was then read back through its API and compared with what had been captured. All fifteen checks agreed, among them the following:

* Each replay reports the same scored, agreed, missed risk, over-escalated and inconclusive counts as the run it was captured from, and Compare selected gives the same sentence.
* Every result of each replay holds the reason and the cited facts that were captured, 160 of 160.
* On a database that already held the two replays of the first run, those two and their results are removed and the two of the second run take their place. On a database whose tenant has replays of its own, nothing is added and nothing removed.
* Both backtests appear in the history of their rule with the same counts, and every sample transaction they list resolves to a transaction of the new database.
* The proposal left waiting can still be decided, and an attempt by its own proposer is still refused.
* The settings read their defaults, and neither prompt addition is in force.
* Applying the migration a second time changes nothing.

The second migration was checked in the same way: all eight recommendations were read back through the API of the card with the captured outcome and state, the first narrative was read back through the API of the notes as version 2 on its case, the stored text of every recommendation and narrative was compared with the captured text and found identical, and a second application changed nothing. The other eight narratives, written later the same day, were added to the capture and checked by applying the migration to a new copy and comparing the text, the versions and the approval, not through the API.

The seed is pinned in the test suite by `ExecutionSeedTests`, which compares a database with the capture files: each replay and its results with the reason and the cited facts of each, the backtests and their sample transactions, the entity risk proposals, the setting and prompt addition history, each recommendation and narrative on its case, and the saved filters and form validators. What has not been done is to look at the pages in a browser with this data, the checks having been made through the API that the pages call.

## What the real runs showed

Running the features turned up several things that entering rows by hand would have hidden. None was altered to make the demonstration tidier.

| Finding | Where it shows |
|---|---|
| The four backtests seeded earlier for the executive dashboards carry a rule type of `Activation`, where the rule's own history looks for `ActivationRule`, so they have never appeared beneath Rule tools. Their counts were entered by hand and do not match a real run: 208 fired of 12,000 is stated for MuleRingFanOut, where a real backtest finds 172 of 26,535. They are left as they are, the dashboards reading them. | Backtest |
| The StructuringTuned and RapidVelocity rules fire on nothing in a backtest. Both test the Abstraction ResponseCodeEqual0Volume, which no stored demonstration transaction carries. | Backtest |
| No demonstration transaction carries the tag Fraud. The tags present are ConfirmedFraud (332) and FalsePositive (601), so a backtest measured against Tag.Fraud reports no positives. | Backtest |
| The account behind the open ImpossibleTravel case used for the saved views has no journey faster than 900 kilometres an hour in its journal. | Case Key Journal |
| Every case closed as not confirmed in the replay window is a `Smoke: Queue Volume` case, so over-escalation can only be shown on thin cases. | Case triage replay |
| On starting against a new database the case risk job logged that it could not assess 269 cases, each with the message Sequence contains no elements. | Server log |
| The example Case Workflow has no tenant recorded against it, its tenant being reached through its model. | Case Workflow |
| Where two rules matched one transaction the Watcher received two activations, and the second took the first as its previous location, so that it showed the key as not having moved. This was corrected in the engine, every rule of one transaction now carrying where the key was before it, and the activations were captured again: four of the eight carry a previous location and all four a real journey. | Watcher |
| Several Activation Rules of the demonstration model are simpler than their names: MuleRingFanOut tests only that the amount is over 9,000, ImpossibleTravel that the billing country is not GB and the amount over 500, and RapidVelocity the sum paid in the last hour. The payload carries no counterparty and no travel time for them to do better with. | Activation Rules |
| Supervisor and Analyst, holding the process roles, could not see the cases of the example Case Workflow: a case could not be assigned to Analyst, and Supervisor received not found on taking one over. The roles had the permission and no grant of the Case Workflow. The seed script `GrantProcessRolesTheExampleCaseWorkflow` grants both roles the Case Workflow and and those of its statuses, displays, actions, forms, macros, fields and filters that Administrator is granted, so that a status deliberately granted to no role stays so. | Cases |
| Reviewer, once given its own Process Reviewer role, held every permission of Administrator and no grant of the example Case Workflow, so that the second person of a walk through was told that the case could not be loaded. The migration `GrantTheSeededReviewerTheExampleCaseWorkflow` grants the role the Case Workflow and those of its statuses, displays, actions, forms, macros, fields and filters that Administrator is granted. | Cases |
| A model turn costs far more than expected: a recommendation or a narrative took in the order of 380,000 input tokens, the turn passing through several specialist agents. The first provider's daily allowance ran out three times, which is why there are eight recommendations and not a dozen. Through the model's own provider ten narrative turns cost about 0.90 US dollars in all. | Triage, narrative |
| While the allowance was exhausted the triage job went on writing recommendations which said only that no facts could be retrieved, sixteen in all. The jobs were changed so that a turn in which any call failed writes nothing and the case is tried again later, and those sixteen were discarded and are not in the seed. | Triage, narrative |
| A model call cancelled by the provider ended the background job for good until the application was restarted. It is now stepped over. | Triage, narrative |
| Seven of the nine model written narratives are on cases locked by other users of the demonstration data, so they could not be approved and fixed by a seeded user and are seeded unapproved. One of the two on unlocked cases was approved by Reviewer and the other left to be tried. | Case narrative |
| Of ten narrative turns in the last cycle, one was refused twice by the job for running past 400 words, the limit at the time, and wrote nothing, which led to the setting `AskJoobyNarrativeLengthSlippage`, and two were written and then discarded on reading: one said only that nothing about the case could be found, although no model call had failed, and one ended by offering the reader a next step. The job accepted both, so its checks do not catch every unfit narrative. | Case narrative |

## What is not seeded yet

The following were examined and are still as they were. Where a real run is blocked, the reason is given, because a seed that could not have come from the feature would defeat the purpose.

| Feature | State on a new installation | Why it was not captured |
|---|---|---|
| Process decisions, completed tasks, a cancelled instance | Definitions, bindings, cases and eleven running instances arrive when the application first starts with the process engine on. No decision has been requested or decided | An instance lives in the engine as well as in Jube, so a captured one cannot be replayed into an engine that never ran it. These have to be performed at first start, as the existing starter does |
| Ask Jooby runs | 14 runs come from a live model, 17 from the real turn path with scripted model words, and 36 are entered by hand | Replacing the hand entered runs needs turns that genuinely drift or run heavy, which cannot be had on demand |
| Case similarity | Empty | The comparison is built with a secret key that differs on every installation, so captured rows would not match rows built later |
| Model drift | Empty | No demonstration transaction carries a model score, and the monitor needs 200 scored transactions in each of two periods |
| Entity resolution | Empty | The demonstration graph holds no shared email or card links to match upon, its build having started past those transactions |
| Erasure and legal hold | Nine requests and eleven holds entered by hand under names that are not users | Only one subject in the data is old enough to erase, and a real erasure deletes transactions, which the seed would have to repeat |
| Regulatory reports | Eight reports entered by hand, with no approval or feedback behind them | The only report profile in the data is an empty placeholder, so a real report would be empty too |
| Inbound queue | Empty | Needs an API key, and only failed messages are ever shown |
| Sanction exemptions and rescreening | Empty | No page shows them |
| Case dispatches card on a case | Empty | Needs a form or macro that notifies, or a hold released through a hook, and the seeded hooks point nowhere, so a real dispatch would be a failed one |
| Graph: saved explorations, patterns and hubs | Empty | A saved exploration names nodes by number, which differ on every installation, and patterns and hubs wait on the graph having edges other than In case, which it has not: no Pays, device, network, email or card edge is built |
| An Activation Rule that starts a process | No rule has it switched on | Needs the process engine at first start, and a choice of rule and definition |
| API keys | None | A seeded key would be a known credential on every installation |
| Tag all in the Case Key Journal | No job has run | A job changes the tags of stored transactions, which the seed would have to repeat |
| Dataset upload for Exhaustive | Empty | Not attempted |
| Ask Jooby analytics instances on a model | Empty | Needs a training run |
| Notifications of the other kinds | Three kinds are seeded | A breached service level, a rescreen, model drift, reports and process tasks each need a job or a feature that is itself not seeded |
| Preservation | One snapshot, in error, entered for smoke testing | A real snapshot holds the whole configuration, which is large to carry in a migration |
| Case research | One finding entered by hand, with no citation | Needs a model and web search |

## Capturing again

Capture again when a feature's behaviour, its prompt or the demonstration data has changed, so that the seed goes on describing what the application does.

1. Migrate a new database, copy it, and start the application against the copy. For Case triage replay set `EnableCaseTriageReplay` to `True` and give the Ask Jooby endpoint, key and model. For recommendations set `EnableCaseTriage` to `True`, `CaseTriageUsers` to a seeded user and `CaseTriageWorkflows` to the example Case Workflow; for narratives set `EnableCaseNarratives` to `True` and `CaseNarrativeUsers` likewise. Run one of the two at a time with `CaseTriageMaximumCases` or `CaseNarrativeMaximumCases` at ten or fewer, the first cycle starting about two minutes after the application, and stop at the first refusal that names `tokens_per_day`, keeping in mind what a turn costs.
2. Use each feature through its page or its API, as the seeded users.
3. Capture, naming the way of reaching the copy. Add `--features` with a comma separated list, such as `CaseNarratives,CaseTriage`, to capture some features and leave the others out:

   ```
   python3 Jube.Migrations/SeedTools/capture_execution.py capture \
     --psql "docker exec <container> psql -U postgres -d <database>" \
     --mode "real use on a copy of the demonstration data" --model <model> \
     --out Jube.Migrations/SeedTools/captures/execution-<date>.json
   ```

4. Write a new migration from the capture, with a new version number and class name:

   ```
   python3 Jube.Migrations/SeedTools/capture_execution.py export \
     --capture Jube.Migrations/SeedTools/captures/execution-<date>.json \
     --version <yyyyMMddHHmmssff> --class-name <Name> \
     --out Jube.Migrations/Branches/VueVapor/<Name>.cs
   ```

The capture is refused where any row names a user other than Administrator, Reviewer, Supervisor or Analyst. A migration that has shipped is never edited: a new capture becomes a new migration. Keep in mind that each feature is seeded only where the tenant has none of it, so a second capture of a feature that an earlier migration has already seeded is stepped over on every installation. Replacing an earlier seed, as distinct from adding a feature that had none, is not yet supported by the script and would need a step that removes the earlier rows first.
