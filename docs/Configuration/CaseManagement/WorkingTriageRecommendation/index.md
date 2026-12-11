---
layout: default
title: Working the Triage Recommendation
nav_order: 34
parent: Case Management
grand_parent: Configuration
---

# Working the Triage Recommendation

The triage agent reads an open case in the manner of a first line analyst and recommends an outcome, being confirmed, not confirmed or inconclusive, with a short rationale and the facts it relied upon. It is off by default and it only recommends. No code path allows it to close, suspend, reassign or change a case, which is to say that a person decides.

The question it helps with is the one asked of every case on first opening it: is this likely to be worth pursuing, and why. The agent offers a first reading so that the analyst begins from a stated view and its evidence in place of a blank page, and the analyst is then asked to say whether that view is accepted. As each acceptance and each disagreement is recorded, the feature also yields a running measure of how far the agent can be trusted.

## The terms used

| Term             | Meaning                                                                                                                                                   |
|------------------|-----------------------------------------------------------------------------------------------------------------------------------------------------------|
| Recommendation   | One reading of one case by the agent: an outcome, a rationale and the cited facts.                                                                        |
| Outcome          | Confirmed, meaning the activity is suspicious and should be escalated; not confirmed, meaning there is a reasonable explanation; or inconclusive, meaning the facts support neither. |
| Rationale        | The reasoning of the agent in plain prose, which it is asked to keep under 150 words.                                                                     |
| Cited facts      | Up to ten short citations of the facts the agent relied upon, each at most 300 characters.                                                                |
| Pending          | A recommendation that no person has yet accepted or overridden.                                                                                           |
| Superseded       | A pending recommendation replaced by a newer one because the facts of the case changed. It is no longer shown.                                            |
| Agent definition | The prompt given to the agent. It is identified by its SHA-256, so that two versions of the prompt can be told apart.                                     |
| Replay           | Running a prompt over cases that people have already decided, without showing it the decision, to measure how often it would have agreed.                 |
| Cut-off          | In a replay, the moment after which nothing about the case is shown to the model.                                                                         |
| Missed risk      | In a replay, a case that people confirmed and the model did not. It is the costly kind of error.                                                          |
| Over-escalated   | In a replay, a case that the model confirmed and people did not. It is the wasteful kind of error.                                                        |
| Verdict          | In a replay, how one case came out: agreed, missed risk, over-escalated, inconclusive or unusable.                                                        |
| Audit finding    | In a replay, what a person who read the reason of the agent against the case concluded: the agent was right, the analyst was right, or unclear.           |

## Where it lives

The triage agent is switched on by Environment Variables, described below, and runs in the background through [Ask Jooby](../../../AskJooby/index.html). Its work is then met in three places:

* On the case page, navigated to from the Cases page, where a case having a recommendation presents the tile titled Triage recommendation in the Decide pane, under Your view, which opens the lightbox of the same name.
* On the case page of a closed case picked for quality review, where the tile titled Quality review is presented in the same place, opening the lightbox of the same name.
* Through the menu at Administration, then Governance, then Case triage replay, where a prompt and a model are measured against cases already decided.

{% comment %}SHOT id=case-triage-recommendation-card
     route=/cases
     steps=open-demo-case, click:Triage recommendation
     frame=dialog:Triage recommendation
     state=the Triage recommendation lightbox of an open demonstration case, the demonstration case 2, reading Recommends: not confirmed, with the rationale and the facts it cites
     conveys=the agent states an outcome, why, and on what facts, and leaves the decision to the analyst
     alt=The Triage recommendation lightbox recommending that the case is not confirmed, with its rationale and the facts it cites{% endcomment %}

![The Triage recommendation lightbox recommending that the case is not confirmed, with its rationale and the facts it cites](case-triage-recommendation-card.png)

## Turning it on

The Environment Variables are as follows:

| Value                  | Description                                                                                                         | Example |
|------------------------|---------------------------------------------------------------------------------------------------------------------|---------|
| EnableCaseTriage       | The master switch. False by default.                                                                                | True    |
| CaseTriageUsers        | The users the agent works as, comma separated. It sees only what each of them can read, in read only mode. No default. | TriageAgent |
| CaseTriageWorkflows    | The Guids of the Case Workflows that are triaged, comma separated. Where it is not set, nothing is triaged.         |         |
| CaseTriageMaximumCases | The most cases triaged for each user in a cycle. 25 by default.                                                     | 25      |
| WaitCaseTriage         | Milliseconds between cycles. 600000 by default, being ten minutes.                                                  | 600000  |

Ask Jooby must be configured on the node. The job is safe to run on a cluster: a case is taken under an advisory lock, and a case whose facts have not changed since its last recommendation is skipped without the model being called.

The Case Workflows to triage are named by Guid in the Environment Variable, and there is no switch for the purpose in the Case Workflow itself.

In each cycle, and for each user named, the agent takes the cases of those Case Workflows that are open, or suspended while open, and that have a case key, beginning with the cases never triaged and then those triaged longest ago. A closed case is never triaged. A recommendation counts towards CaseTriageMaximumCases only where one was written, so cases skipped as unchanged cost nothing. Where the model returns something that cannot be read as an outcome with a reason, nothing is written for that case, a warning is logged, and the case is tried again in a later cycle. The same holds where any part of the run failed, for example where the model provider limited the rate or refused a call part way through: an answer from such a run does not rest on the facts of the case, however well formed it is, so no recommendation is written from it. A call that the provider cancels is likewise stepped over, and the cycle carries on with the next case.

## What an analyst sees

Where a case has no recommendation the tile is absent altogether, there being no empty state, which is how every case appears while the feature is off. Where a case has a recommendation, the tile in the Decide pane, under Your view, carries a state line, being the outcome followed by not decided, or Accepted or Overridden once decided, and selecting it opens the Triage recommendation lightbox, which presents the outcome, as Recommends: confirmed, Recommends: not confirmed or Recommends: inconclusive, followed by the rationale, the cited facts as a short list, and the name of the model in small type at the foot. The help mark beside the title reads "An AI assistant read this case and recommends an outcome. It only recommends: nothing is closed or changed until a person decides, and you can accept it or override it with a reason."

The outcome is to be read as an opinion with its evidence attached and never as a score. The useful habit is to read the cited facts first and to check each against the Journal of the case, for a recommendation whose citations hold up is worth a great deal more than its headline.

The analyst decides the recommendation as follows:

| Value    | Description                                                                                                        |
|----------|--------------------------------------------------------------------------------------------------------------------|
| Accept   | Records that the analyst accepts the recommendation.                                                               |
| Override | Asks Why are you overriding it?, the reason being required and limited to 500 characters, then Record override.    |

Upon Override being selected, the two buttons give way to a single line for the reason, a Back button and a Record override button, which remains disabled until something other than spaces has been typed. Either decision is confirmed by the message Decision recorded and the lightbox closes, the state line of the tile having changed. A refusal by the server is stated at the top of the lightbox, which stays open with the reason as typed, and closing it with a reason typed asks before the reason is discarded. A recommendation that is already decided is shown in the lightbox with the line of text and a Done button only.

Either is recorded once, with the analyst and the time, and is thereafter shown in the lightbox as "Accepted by Administrator." or as "Overridden by Administrator:" followed by the reason. When the facts of the case change, a new recommendation supersedes one that is pending, whereas one already decided is kept as history and continues to be shown until a newer recommendation is made. Accept and Override are available on a pending recommendation whether or not the case is held by the analyst.

Keep in mind that accepting does not close the case. For a confirmed or not confirmed recommendation on an open case, accepting replaces the lightbox with the normal confirmation to close, with the note filled in from the rationale. The case is then closed in the usual way, where the checklist, lock and eligibility rules all apply, or the confirmation is cancelled and the case left open. Accepting an inconclusive recommendation opens nothing.

The note is filled in as "Triage recommendation accepted (confirmed):" followed by the rationale, cut to the 1,000 characters a closing note allows, and only where the note was empty, so anything already typed there is left alone. The reason for closing is not chosen on the analyst's behalf.

By way of illustration, suppose the demonstration case on AccountId ACC-441, in First Line Review, has been triaged. The lightbox might read Recommends: confirmed, with a rationale observing that a purchase was made in London forty minutes after one in Cairo, and cited facts naming those two transactions. An analyst who agrees selects Accept, sees Decision recorded, and is offered the confirmation Close C-1?, the number being that of the case, with the note already written, which may be confirmed, or cancelled should the case need to be escalated instead of closed. An analyst who knows the customer to be travelling selects Override, types the reason, selects Record override, and the lightbox thereafter reads Overridden by, with the reason, for the next reader.

The following refusals may be returned, each as a message on the page:

| Circumstance                                                         | Message                                                  | Status |
|----------------------------------------------------------------------|----------------------------------------------------------|--------|
| Override with no reason                                              | A reason is required to override a recommendation.       | 400    |
| A reason over 500 characters                                         | The reason must be at most 500 characters.               | 400    |
| The recommendation was decided, or replaced, by the time of asking   | The recommendation has already been decided or replaced. | 409    |
| The recommendation does not exist, or the case is not visible        |                                                          | 404    |
| The user lacks the permission                                        |                                                          | 403    |

The third arises where two analysts have the same case open, or where the agent has written a newer recommendation since the page was drawn, in which circumstance reopening the case presents the current one.

Each step is written to the Events of the case, as Triage recommendation made, Triage recommendation accepted and Triage recommendation overridden, with the recommended outcome and, for an override, the reason.

### Seeing recommendations in the demonstration data

The demonstration data carries eight recommendations, two of them already decided, so the recommendation can be read, accepted and overridden before a model is connected. All eight are on open cases of the example Case Workflow, found on the Cases page by the account stated:

| Account   | Recommended   | State                  | What the model made of it                                                                                              |
|-----------|---------------|------------------------|------------------------------------------------------------------------------------------------------------------------|
| ACC-441   | Confirmed     | Accepted by Reviewer   | Two accounts paying the same recipient from one device within a minute, on top of a note of deposits kept under a limit. |
| ACC-778   | Not confirmed | Overridden by Reviewer | No rule fired and the customer confirmed the purchases by telephone, although the device is shared with a fraudulent account. |
| ACC-S0047 | Confirmed     | Pending                | Two near matches in sanctions screening and a payment billed to a high risk country, with no decision on file.          |
| ACC-S0019 | Confirmed     | Pending                | Twelve outbound payments over ten weeks with four different rules firing and no identity held for the account.          |
| ACC-S0014 | Inconclusive  | Pending                | Six payments just beneath a round amount, against fifteen earlier cases on the account that were all explained.         |
| ACC-S0006 | Inconclusive  | Pending                | Two rules fired, yet the values behind them could not be read and nothing on file explains or supports the activity.   |
| ACC-S0017 | Inconclusive  | Pending                | Repeated activity far from where the account is normally used, resting on a single system note and a small sample.      |
| ACC-S0066 | Inconclusive  | Pending                | A rule that fires on this account routinely, set against three earlier findings of fraud that no note addresses.        |

The following may be tried with them:

* **Read a recommendation.** Open the case on ACC-S0047 and select the tile titled Triage recommendation in the Decide pane. The outcome, the rationale and the cited facts are exactly as the model returned them.
* **Decide one.** Signed in as Reviewer, accept a pending recommendation, or override it, upon which a reason is asked for and an override without one is refused. The lightbox then states who decided and when.
* **See what a decision leaves behind.** The history of the case on ACC-441 shows the recommendation being made and then accepted, and that of ACC-778 shows it being overridden with the reason Reviewer gave. The override also picked that case for quality review, as described under Overrides and quality review below, and the demonstration data carries that too.
* **Tell them from the earlier ones.** Nine recommendations entered for smoke testing remain on other cases, recognisable by a rationale that begins Recommendation seeded for smoke testing.

Keeping in mind that the text is the model's own, it names the calendar dates and the case numbers of the day and the copy on which it ran, which on another installation will not line up with the dates shown around it. That is accepted for training data. Four of the eight are inconclusive, which is a fair picture of the demonstration accounts, most of which hold no name, counterparty or device for the model to reason about.

## Overrides and quality review

Cases are picked for quality review at random, at the quality review sample rate of the Case Workflow, as described in [Working Quality Review Samples](../WorkingQualityReviewSamples/index.html). Upon an analyst overriding the agent, the case is drawn again at that rate multiplied by the CaseTriageQaOverrideFactor Environment Variable, which is 3 by default, to a rate of at most 1 overall. It follows that the cases where person and agent disagree are sampled more often.

The draw is deterministic, so a case already picked at the base rate stays picked. A Case Workflow whose rate is zero is never boosted. By way of example, at the default sample rate of 0.05, being one case in twenty, an overridden case is drawn at 0.15, being roughly one in seven. Where the draw picks the case, the event Picked for quality review is written with the rate that applied.

A case picked for review and then closed presents a Quality review tile to anyone holding the case permission, other than the person having closed it. The reviewer judges the Handling of the case, as Pass, Fail or Not applicable, and, where the agent made a recommendation, the Triage recommendation in the same terms, with an optional comment. Reviews are append only, in the `CaseQaReview` table.

## Governance evidence

Each recommendation is a row of the `CaseAgentRun` table, recording the following for the purposes of governance:

* The model id as reported by the provider.
* A SHA-256 of the triage prompt, so that runs can be compared by agent definition.
* The Ask Jooby conversation holding the full working.
* The hash of the facts of the case.
* Who decided the recommendation, and when.

## Replaying the prompt over closed cases

To find out whether a prompt or a model is any good before it is trusted, it is replayed over cases that people have already decided. Set the EnableCaseTriageReplay Environment Variable to True, which is False by default, upon which the jobs server looks for replays to run at the interval set by WaitCaseTriageReplay, being 30000 milliseconds by default.

For each closed case the model is shown only what existed at the cut-off:

* The transactions of the case key up to that moment, being the ten most recent, clipped.
* The analyst notes written by then, and never the notes the assistant wrote.
* How many earlier closed cases of the same key were confirmed and not confirmed, counting only those closed before the cut-off.

The model is given no tools, so it cannot look anything else up, and it is never told the outcome. Its recommendation is stored beside the outcome people reached.

This measures a prompt and a model on a fixed bundle of facts. It does not measure the live, tool using agent, which reads the case through the tools of Ask Jooby, and the tools of the live agent have no means of being confined to a moment in the past. That is deliberate: a bundle can be proven free of later information, whereas tools reading live data cannot.

## The Case triage replay page

Navigate through the menu to Administration, then Governance, then Case triage replay. The page is read from the top downwards as a path: the list of replays, then the replay opened from it, then a single case of that replay. Each step taken stays above as a line that can be selected to go back, and the address of the page records where the user is, so that a replay or a case of a replay can be bookmarked or sent to a colleague.

A line at the top of the page states what a replay is: the case triage agent run again over closed cases with the outcome hidden from it, so that what it recommended can be audited against what the analyst decided.

### The list of replays

Every replay is listed, the most recent first, with the following columns:

| Column         | Description                                                                                                          |
|----------------|----------------------------------------------------------------------------------------------------------------------|
| Requested      | When the replay was requested, and by whom.                                                                          |
| Status         | Pending, Running, Completed or Failed.                                                                               |
| Prompt         | Built in, or Under test where a prompt was supplied, with the first ten characters of the SHA-256 of the prompt.     |
| Model          | The model as the provider reported it.                                                                               |
| Cases          | The number of cases selected.                                                                                        |
| Scored         | The number of cases for which a usable recommendation was returned.                                                  |
| Agreed         | The number on which the agent agreed with the analyst.                                                               |
| Missed risk    | The number that people confirmed and the model did not.                                                              |
| Over-escalated | The number that the model confirmed and people did not.                                                              |
| Agreement      | The rate of agreement, as a percentage to one decimal place, or a dash where nothing was scored.                     |
| Audit          | The number of disagreements still waiting for a person to audit them or, where none is waiting, the number audited. |

The list is drawn by the shared data grid, 25 replays to a page with a pager beneath, and refreshes itself every ten seconds, so a replay can be watched moving through Running to Completed without the page being reloaded. Before any replay exists the page states No replays yet, and where the list cannot be read, Could not load the replays. Open presents the replay.

### Starting a replay

Start replay, above the list, presents the following, each with a line beneath stating what it does:

| Value                       | Description                                                                                             | Example    |
|-----------------------------|---------------------------------------------------------------------------------------------------------|------------|
| From                        | The first day of the window in which the cases were closed. Whole days are taken, in UTC.               | 2026-10-01 |
| To                          | The last day of the window. It must be after From, and within 366 days of it.                           | 2026-10-31 |
| Most cases                  | The most cases to replay, newest closed first, from 1 to 200.                                           | 50         |
| Hide events after (minutes) | The number of minutes after the creation of each case at which the facts are cut off, from 0 to 10080. | 60         |

Most cases is 50 and Hide events after (minutes) is 60 upon the form being opened, and the dates are empty. Start replay remains disabled until both dates are given, To is not before From, and Most cases is above zero. Upon it being selected the message Replay started is shown and the list is presented again with the replay as Pending. Cancel returns to the list and requests nothing. A replay puts one question to the model for each case, and changes nothing on the cases themselves.

The following are refused, with the message shown on the page:

| Circumstance                                    | Message                                          |
|-------------------------------------------------|--------------------------------------------------|
| To is before From                               | The end of the window must be after its start.   |
| The window is longer than 366 days              | The window must be at most 366 days.             |
| Most cases is outside 1 to 200                  | The maximum cases must be between 1 and 200.     |
| Hide events after is outside 0 to 10080         | The cut-off must be between 0 and 10080 minutes. |
| A prompt over 4,000 characters, through the API | The prompt must be at most 4000 characters.      |

### A replay

Opening a replay presents four parts, from the top:

| Part                     | Description                                                                                                                                                                                                                          |
|--------------------------|--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| What was run             | Who requested the replay and when, the model, the window, the cut-off, the most cases and when the job ran it. The prompt is beneath, word for word, upon being expanded. A failed replay states its reason here.                    |
| The figures              | Agreement, Missed risk, Over-escalated, Inconclusive, Cases, Scored, Unusable answers and Audit, each with a help icon stating what it counts.                                                                                       |
| What the figures suggest | The recommendations, described below. Presented once the replay has completed.                                                                                                                                                       |
| Cases to audit           | Every case of the replay, with the verdict, what the analyst decided, what the agent recommended, the reason of the agent and the state of its audit. The list can be narrowed to one verdict and to those waiting for an audit.     |

The figures are read as follows. Scored falling short of Cases means that the model gave answers that could not be used, which is itself a mark against a prompt. Agreement is the share of the scored cases on which the model and the analyst reached the same outcome. Of the disagreements, Missed risk is the one to watch most closely, for a model that fails to confirm what people confirmed would, were it trusted, let suspicious activity pass, whereas Over-escalated costs only the time of an analyst. A prompt with high agreement and a missed risk of zero or near it is the one to prefer.

Each case carries exactly one verdict:

| Verdict        | Meaning                                                                                                                              |
|----------------|--------------------------------------------------------------------------------------------------------------------------------------|
| Agreed         | The agent recommended the outcome the analyst reached.                                                                               |
| Missed risk    | The analyst confirmed the case and the agent did not, whether it recommended not confirmed or said that it could not tell.           |
| Over-escalated | The agent would have confirmed a case that the analyst did not.                                                                      |
| Inconclusive   | The analyst did not confirm the case and the agent said that the facts supported neither outcome.                                    |
| Unusable       | The answer of the model could not be read as an outcome.                                                                             |

The cases are listed with the disagreements first, Missed risk before all else, and those not yet audited before those that have been. A case belonging to a Case Workflow that the user cannot access is left out of the list, and the page states how many were left out, the figures above still counting them.

### What the figures suggest

The recommendations are worked out from the figures against fixed thresholds. No model writes them, so the same figures always give the same advice. Each states what was found and what to do about it:

| Finding                                         | Raised when                                                                                         | What the page advises                                                                                                                                              |
|-------------------------------------------------|-----------------------------------------------------------------------------------------------------|--------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Too few cases scored to judge                   | Fewer cases were scored than CaseTriageReplayMinimumScored, being 30 by default.                    | Draw no conclusion, and replay a wider window or more cases.                                                                                                       |
| Unusable answers                                | The share of answers that could not be read exceeds CaseTriageReplayMaximumUnusableRate, being 0.1. | The model is not keeping to the format of the reply. Try a more capable model, and check that a prompt under test still asks for the same reply.                   |
| Missed risk                                     | The share of scored cases exceeds CaseTriageReplayMaximumMissedRiskRate, being 0, so any at all.    | Audit every missed case before the recommendation of the agent is given any weight, and until then treat it as advice only.                                        |
| Over-escalated                                  | The share of scored cases exceeds CaseTriageReplayMaximumOverEscalationRate, being 0.2.             | Audit a sample, and where the evidence cited is thin, tighten the prompt and replay the same window.                                                               |
| Inconclusive                                    | The share of scored cases exceeds CaseTriageReplayMaximumInconclusiveRate, being 0.25.              | The agent probably saw too little. Raise Hide events after and replay the same window.                                                                             |
| Agreement is low                                | Agreement is below CaseTriageReplayMinimumAgreementRate, being 0.8.                                 | The prompt and model are not ready to guide analysts. Change one thing, replay the same window and compare the two.                                                |
| Every figure is within its threshold            | None of the above was raised.                                                                       | The prompt and model are fit to advise. Audit a sample of the disagreements all the same, and replay after any change.                                             |
| Disagreements not yet audited                   | A case on which the two differed has no audit finding.                                              | Open each, read the reason of the agent against the case and record who was right.                                                                                 |
| The audit found the agent right                 | An auditor recorded The agent was right on a case where the two differed.                           | Pass the cases to quality assurance, being closed cases whose outcome may be wrong.                                                                                |

The thresholds are Environment Variables, described in [Environment Variables](../../../Concepts/EnvironmentVariables/index.html), and apply to every tenant. A figure exactly upon its threshold passes.

### Auditing a case

Opening a case from Cases to audit presents it for a manual audit:

| Part              | Description                                                                                                                                                                                                                   |
|-------------------|-------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| The case          | The key, the Case Workflow, when the case was created, the moment after which the agent saw nothing, and when and by whom it was closed. Open the case presents the case itself.                                              |
| Analyst and agent | What the analyst decided and what the agent recommended, side by side, with the verdict, a paragraph on what to look for given that verdict, the reason of the agent word for word and the facts it said it relied upon.      |
| Audit finding     | Who was right: The agent was right, The analyst was right or Unclear. Save changes records it with the name of the user and the time. The finding can be changed, the name and time of whoever set it last being kept.        |
| Audit notes       | Any number of notes, each of up to 2,000 characters, kept in the order written with the name of the user and the time. A note is added with Add note, and is never changed or removed.                                         |

Beneath The case, Read the case here expands to present the case without the page being left: its lane and ranking, the evidence behind the ranking, the narrative, the time spent in each status and the history of its risk, what became of earlier cases on the same key, and the latest notes. It is the case as it stands today, and so includes what happened after the moment at which the agent was cut off. Nothing can be changed there, and Open navigates to the case itself, as Open the case does. The case is fetched only upon being expanded, at which point it is recorded on the case as having been looked at, in the same manner as a peek from the Cases page. Whether it is presented expanded is remembered for the user.

Next to audit moves to the next case on which the two differed and that has no finding, in the order of the list, and is not presented when none remains. A replay that ran before reasons were kept states that the reason was not kept, and can still be audited from the case itself.

A finding and a note change nothing on the case. They are a record of the audit, they are counted in the Audit figure of the replay, and they feed the last two recommendations above.

### Comparing two replays

The tick box of a replay is available only once it is Completed. Ticking two completed replays and selecting Compare selected, which is disabled unless exactly two are ticked, presents the comparison. It states how many cases the two have in common, how many were given the same recommendation, and how often each agreed with the analyst, in a sentence such as "48 cases in common; the same recommendation on 41; the first agreed with the analyst on 36 and the second on 40.", followed by which of the two agreed more often. Beneath are the two replays side by side, and then the cases that the two answered differently, each with the outcome of the analyst and the answer of each replay. Selecting an answer presents that case in that replay, where the reason for the answer is to be found.

Only the cases that both replays scored are compared, and two replays are comparable only where the window and the cut-off are the same.

{% comment %}SHOT id=case-triage-agent-replay-page
     route=/administration/replay
     frame=page
     state=the Case triage replay page listing two completed replays of the same window, one with the built in prompt and one with a prompt under test, each with its figures and the number of disagreements waiting for an audit
     conveys=a prompt is measured against decided cases, and the list says at a glance how each fared and how much is left to audit
     alt=The Case triage replay page with a list of replays showing the prompt, model, cases scored, agreement, missed risk, over-escalation and how many disagreements are waiting for an audit{% endcomment %}

![The Case triage replay page with a list of replays showing the prompt, model, cases scored, agreement, missed risk, over-escalation and how many disagreements are waiting for an audit](case-triage-agent-replay-page.png)

{% comment %}SHOT id=case-triage-agent-replay-record
     route=/administration/replay
     steps=click:Open
     frame=page
     state=a completed replay opened, with what was run, the figures, the recommendations drawn from them and the cases to audit with missed risk listed first
     conveys=the figures are turned into plain advice, and every case behind them can be opened
     alt=A replay with its prompt, model and window, its figures, a list of recommendations and the cases to audit{% endcomment %}

![A replay with its prompt, model and window, its figures, a list of recommendations and the cases to audit](case-triage-agent-replay-record.png)

{% comment %}SHOT id=case-triage-agent-replay-audit
     route=/administration/replay
     steps=click:Open, click:Open
     frame=page
     state=one case of a replay opened for audit, with what the analyst decided beside what the agent recommended, the reason and evidence of the agent, the audit finding and the audit notes
     conveys=a disagreement is audited by reading the reason of the agent against the case, and the finding and notes are kept
     alt=A case of a replay showing the analyst outcome, the agent recommendation, the agent's reason and evidence, an audit finding and audit notes{% endcomment %}

![A case of a replay showing the analyst outcome, the agent recommendation, the agent's reason and evidence, an audit finding and audit notes](case-triage-agent-replay-audit.png)

### Seeing it in the demonstration data

The demonstration data carries two completed replays, with the reason and the cited facts of every answer, so the page can be read, a case audited and two replays compared before a model is connected. Both cover the twenty days before they were run, with the cut-off at 60 minutes:

| Replay                                             | Prompt     | Cases | Scored | Agreed | Missed risk | Over-escalated | Inconclusive | Agreement |
|----------------------------------------------------|------------|-------|--------|--------|-------------|----------------|--------------|-----------|
| The built in prompt                                | b211bcc7cc | 100   | 100    | 25     | 6           | 22             | 50           | 25.0%     |
| A stricter prompt, given through the API           | 3a75d1a9dc | 60    | 60     | 30     | 6           | 0              | 25           | 50.0%     |

The stricter prompt told the model to keep confirmed for a pattern supported by more than one fact, and to prefer not confirmed where a single rule match sat on an ordinary amount. Tick both and select Compare selected, upon which the sentence reads: 60 cases in common; the same recommendation on 24; the first agreed with the analyst on 16 and the second on 30. The second agreed with the analyst more often on the cases in common, and the 36 cases answered differently are listed beneath.

Open the replay of the built in prompt and What the figures suggest presents five findings: missed risk on 6 cases where none is tolerated, over-escalation on 22.0% of the cases scored where up to 20.0% is tolerated, inconclusive on 50.0% where up to 25.0% is tolerated, agreement of 25.0% where at least 80.0% is expected, and 75 disagreements not yet audited. The stricter prompt presents four, there being no over-escalation to report. Open a case listed as Missed risk, such as SMK-LH-FILING-01, to read why the agent held back: there the model wrote that a single withdrawal flagged by a broad rule, with no other transaction, note or earlier case, supported neither outcome, and cited the amount, the channel, the rule and the absence of earlier cases. Choose a finding, select Save changes, add a note, and the Audit figure of the replay moves accordingly.

What the pair teaches is how to read the page, more than which prompt is better:

* **Agreement alone misleads.** The stricter prompt doubled the agreement, and it did so by never confirming anything it was unsure of. Its over-escalation fell from 22 to nothing.
* **Missed risk is the number to watch.** On the 60 cases the two have in common the stricter prompt missed 6 of the 8 that people had confirmed. A prompt that is quiet because it has stopped noticing is not an improvement.
* **Inconclusive is an answer.** Half of the answers of the built in prompt were inconclusive. With only the first hour of a case in front of it, that is often the honest reply, and the reason given on each case says what was lacking. On a case that people did not confirm it counts neither as agreement nor as over-escalation, and on a case that people confirmed it counts as missed risk, the model not having confirmed it.
* **Know what the cases are.** In the demonstration data every case that people closed as not confirmed inside this window belongs to the `Smoke: Queue Volume` Case Workflow, whose cases are thin on purpose, and every confirmed one belongs to the example Case Workflow. The figures therefore show the page working and are no measure of the model.
* **The audit is where the figures are explained.** A figure says how often the agent and the analyst differed. Only the reason of the agent, read against the case, says whether the prompt overlooked a fact, the cut-off hid one, or the analyst was the one mistaken.

Start a replay of your own over the same window once a model is connected and it joins the list above these two, to be compared with either.

The page replays every Case Workflow in the tenant that the user can access, with the prompt that is built in. Narrowing a replay to a single Case Workflow, and testing a prompt in place of the built in one, are available through the API only, the page presenting such a replay as Under test with its prompt in full.

## Example

A replay is requested through the API as follows, the Case Workflow and the prompt being optional, and the prompt being limited to 4,000 characters:

```http
POST /api/CaseAgentReplay/Start
```

```json
{
  "fromDate": "2026-10-01T00:00:00Z",
  "toDate": "2026-10-31T23:59:59Z",
  "maximumCases": 50,
  "asOfMinutes": 60,
  "caseWorkflowGuid": "5f0b6f0e-2f0c-4a57-9c1e-0d7f3a1b2c3d",
  "prompt": "A prompt to test in place of the built in prompt."
}
```

The results are read as follows:

```http
GET /api/CaseAgentReplay
GET /api/CaseAgentReplay/{guid}
GET /api/CaseAgentReplay/Compare/{first}/{second}
GET /api/CaseAgentReplay/{guid}/Results
GET /api/CaseAgentReplay/Result/{resultId}/Notes
```

The first two report, for each replay, how many cases were scored, how many answers were unusable, the agreement rate, the missed risk, the over-escalation and how many the model called inconclusive, together with the prompt in full, how many results have been audited, how many disagreements are waiting for an audit and the recommendations. Each replay carries the SHA-256 of its prompt. Replaying the same window with two prompts and calling Compare gives the cases both scored, how often they gave the same answer, how often each agreed with people, and the cases the two answered differently.

Results returns the replay with one entry for each case that the caller can access: the case, its key and Case Workflow, the outcome people reached, the outcome recommended, the verdict, the reason and the evidence of the model, the audit finding and the number of notes, together with the number of results withheld. Notes returns the audit notes of one result in the order written.

An audit is recorded as follows, the disposition being 1 for The agent was right, 2 for The analyst was right and 3 for Unclear, and a note being of 1 to 2,000 characters:

```http
POST /api/CaseAgentReplay/Result/Disposition
```

```json
{
  "resultId": 412,
  "dispositionId": 2
}
```

```http
POST /api/CaseAgentReplay/Result/Note
```

```json
{
  "resultId": 412,
  "note": "The second device was registered two days after the cut-off, so the agent could not have seen it."
}
```

## Permissions and security

Reading, accepting and overriding a recommendation, and recording a quality review, requires permission 1, Read Write Case, and the case must be visible to the user. A case cannot be reviewed by the user having closed it.

The Case triage replay page and the replay API require permission 18, Read Write Case Workflow. A replay with no Case Workflow chosen covers every Case Workflow in the tenant that the person having requested it can access, and no other, and choosing a Case Workflow narrows it further. Access is checked again when the replay runs, so a replay never reads a Case Workflow that the requester has since lost. The notes shown to the model are limited to the tenant of the caller.

Reading the case from within the audit of a result requires permission 1, Read Write Case, in addition. Without it the page states that the summary could not be loaded, and the finding and the notes can still be recorded.

The results of a replay, and the audit of a result, are further limited to the Case Workflows that the user can access at the time of asking. A result of any other Case Workflow is left out of the results, and a request for its notes, or to record a finding or a note upon it, is answered as not found. Each finding and each note is written to the audit log with the name of the user.

At most two replays can be active at once, and a third request is refused until one finishes, with the message Replays are already waiting or running; start another when they finish. A replay that is running when the node that runs it is stopped is marked Failed, so a stopped node never leaves replays that count against the two.

The triage agent itself works as the users named in CaseTriageUsers, in read only mode, and so sees only what each of those users can read.
