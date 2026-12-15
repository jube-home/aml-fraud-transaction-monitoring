---
layout: default
title: Governing and Monitoring a Model
nav_order: 25
parent: Models
grand_parent: Configuration
---

# Governing and monitoring a model

A model that decides things about people needs an owner, a stated purpose, a view on how risky it is, a description of
how a person oversees it, and somebody watching whether it still behaves. Jube keeps all of that on the model: a
governance statement, drift monitoring, and a grid of what its Activation Rules and scores fired on, set against the
tags people put on its transactions. A statement is a record of governance and not a control upon the model.

## What is covered, by kind of model

| Kind of model                     | Statement | Score drift watched        |
|-----------------------------------|-----------|----------------------------|
| Entity analysis model (the rules) | Yes       | Yes, as response elevation |
| Exhaustive adaptation             | Yes       | Yes                        |
| Advanced Analytics trained model  | Yes       | Yes                        |
| HTTP Adaptation                   | Yes       | Yes                        |

## Where it is worked

Open a model from Models and choose the Governance card, which is offered to holders of permission 6, Read Write Model.
The panel holds the statement of the model itself and, beneath it, the card Rules and scores: one grid of its Activation
Rules and one of its scores (Exhaustive adaptations, Advanced Analytics trained models and HTTP Adaptations). A row of
either grid opens to its months and its drift, and a score opens to its own statement as well. The Governance and
monitoring button on the record of an Exhaustive adaptation, an HTTP Adaptation or an Advanced Analytics trained model
opens the same panel at that model.

Administration, then Governance, then Model governance (`/administration/governance`) is the register: every model of
every kind with its owner, model risk tier, next review, review status, drift status and date of last approval. It is
read only. Expanding a row shows the purpose and human oversight. Open takes you to the model. A trained model that
belongs to no single entity analysis model has its statement opened beneath the register, and has no monitoring.

A trained model that belongs to no single entity analysis model has no Governance card to open it from. The Models list
therefore offers, to holders of permission 6, Read Write Model, a card Trained models without a model above the list of
models. It lists each such Advanced Analytics trained model with its review status, and Open shows that model's
statement beneath the list so that it can be recorded. These models have a statement and no monitoring. The card is not
shown when every trained model is linked to a model, and it is not shown while a model is open.

{% comment %}SHOT id=models-governing-register
     route=/administration/governance
     frame=page
     state=the Model governance register listing models of all four kinds with their owner, model risk tier, review status, drift status and last approval
     conveys=one list shows where every model stands
     alt=The Model governance register listing models with their kind, owner, model risk tier, next review, review status, drift and last approval{% endcomment %}

![The Model governance register listing models with their kind, owner, model risk tier, next review, review status, drift and last approval](models-governing-register.png)

## The governance statement

A statement has the accountable owner, the intended purpose (what the model is for and the decisions that it informs), a
model risk tier (1 Low, 2 Medium or 3 High), the human oversight (how a person reviews, or can override, what the model
does), and an optional next review date. The owner, the intended purpose, the human oversight and the tier are required,
and the two texts are at most 2,000 characters.

The owner is chosen from a list of the active users of the tenant who hold permission 6, Read Write Model. An owner who
is no longer such a user is still shown on the statement, marked as no longer active, and another has to be chosen
before a new version can be saved.

The model risk tier sets the review date that is offered: 24 months from today for Low, 12 for Medium and 6 for High.
The date can be changed or emptied.

The panel gives the current version, who saved it, when and its next review. Record new version is offered once
something has changed. Saving records a new version, which appears in the governance register and sets the next review
reminder for the owner. Earlier versions are folded away under Previous versions. The owner, tier and next review appear
in the register and drive review reminders; the purpose and oversight are the documented statement, shown by expanding a
row of the register.

The statement is append only. Every save is a new version, the highest is current, and the earlier versions stay, with
who saved them and when. Two statements saved at the same moment cannot overwrite each other: the second save is
refused, and the user asked to try again.

## The review status

| Status           | Meaning                                                                                            |
|------------------|----------------------------------------------------------------------------------------------------|
| Not recorded     | No statement has been saved.                                                                       |
| Current          | A statement exists and its review is 30 days or more away, or it has no date.                      |
| Due soon         | The next review date is within 30 days.                                                            |
| Overdue          | The next review date has passed.                                                                   |
| Review triggered | A score has drifted significantly since the statement was saved. Overdue takes precedence over it. |

Set the `EnableModelGovernanceReview` Environment Variable to `True` and, every `WaitModelGovernanceReview` milliseconds
(86400000, daily, by default), the owner of each statement past its review date receives one notification a day giving
how many of their models are overdue. Where the owner is no longer an active user holding permission 6, every holder of
permission 6 in the tenant is told of that model instead. Saving a statement with a later date ends it for that model.
The job is off by default.

## Monitoring

Drift monitoring compares the scores a model has produced of late with the scores it produced beforehand. It is on by
default, and is turned off by setting the `EnableModelDriftMonitoring` Environment Variable to `False`. The Governance
card shows the status of the latest check in the Drift column of each rule and each score, and opening the row gives the
population stability index against the sliding baseline and, once there is one, against the fixed baseline, with the
date of the check.

### What is measured

For every model with recent archived transactions, the job compares, for its response elevation, for whether each of its
active Activation Rules matched and for every Exhaustive, Advanced Analytics and HTTP Adaptation score archived with
them, two windows:

* The recent window, `ModelDriftRecentDays` long (7 by default), ending now.
* The baseline window, `ModelDriftBaselineDays` long (28 by default), ending where the recent window begins.

The comparison is the population stability index (PSI). The baseline scores are cut into ten equal-frequency bins, the
share of each window falling in each bin is taken (floored at 0.0001 such that an empty bin cannot blow up the
logarithm), and PSI is the sum of `(recent share - baseline share) x ln(recent share / baseline share)`. This baseline
moves along behind the recent window, such that the comparison is always of the last week against the four weeks before
it.

A second, fixed baseline is also compared once there is one. It is the window of `ModelDriftBaselineDays` that begins
when the live version of the model was approved, and it is used once the whole of it lies before the recent window. It
catches the slow drift that the moving baseline cannot, and a newly approved version starts a new one. Where the moving
baseline holds too few scores, the fixed one is used in its place.

In plain words the calculation is as follows. The scores of the baseline are put in order and divided into ten bands
holding a tenth of them each, which is what equal-frequency means: the lowest tenth of scores, the next tenth, and so on
to the highest. Were nothing to have changed, a tenth of the scores of the recent week would fall in each band likewise,
and the PSI would be 0. The PSI grows as the recent week piles up in some bands and thins out in others, and it does not
matter in which direction: scores drifting upwards and scores drifting downwards both raise it.

Two examples give a sense of scale. Suppose that the highest band, which held 10% of the baseline, holds 20% of the
recent week, the other nine bands thinning evenly to make room. The PSI is about 0.08, which is Stable, notwithstanding
that twice as many transactions as before are scoring in the highest band. Suppose instead that it holds 30%. The PSI is
about 0.27, which is Significant drift. It follows that the measure is deliberately slow to alarm, and that a
Significant drift reflects a large change in how the model is scoring the population.

A PSI is always zero or more and has no upper limit, and it is a number without a unit: it is neither a percentage nor a
probability.

| PSI               | Status            | What to do                                                                                                            |
|-------------------|-------------------|-----------------------------------------------------------------------------------------------------------------------|
| under 0.1         | Stable            | Nothing.                                                                                                              |
| 0.1 to under 0.25 | Moderate drift    | Nobody is notified. It is seen on the Governance card of the model, and is worth watching from one check to the next. |
| 0.25 or more      | Significant drift | The holders of permission 6 are notified. The model should be reviewed, as described under What it is not below.      |

An Activation Rule is a blunt model: it scores 1 for a transaction it matched, found among the activations archived with
the transaction, and 0 for one it did not. Two values cannot be cut into ten bins, so the PSI is taken over the two
shares, the share of the window the rule matched and the share it did not, with the same floor and the same sum. It is
the shift in how often the rule matches: a rule that stops matching, or starts matching where it never did, drifts. A
rule that matched nothing in either window is skipped. A rule is checked on its own, and counts only when the rule is
active and not deleted.

A score is skipped, and nothing is recorded, when the recent window, or every baseline, holds fewer than
`ModelDriftMinimumSamples` scores (200 by default). At most `ModelDriftMaximumSamples` scores (newest first, 50000 by
default) are read for each window.

### What is recorded and who is told

Every check writes a row to the `ModelDriftObservation` table (model, source, score name, date, both counts, PSI and
status), the source being 1 for an Exhaustive adaptation score, 2 for an Advanced Analytics adaptation score, 3 for an
HTTP Adaptation score, 4 for response elevation and 5 for whether an Activation Rule matched, the score name being the
name of the rule. It also records the kind, Guid and live version of the model that produced the score and, once there
is one, the PSI against the fixed baseline.

Upon a score reaching significant drift against either baseline, having not been significant at the check before, each
user holding permission 6, Read Write Model, in that tenant receives an in-app notification, of high priority, naming
the model, the score, the PSI and the next step, being to backtest the rules or to retrain the model. Choosing it opens
the Governance card of the model, where the review reads Review triggered until a new version of the governance
statement is saved, and the next step is named. A score that remains significant from one check to the next does not
notify again, and no user is notified of the same score more than once a day. Moderate drift is recorded yet notifies
nobody.

The check runs every `WaitModelDrift` milliseconds (86400000, daily, by default), the first check taking place five
minutes after the application starts, and reads the archive on the main connection.

| Environment Variable         | Default  | Description                                              |
|------------------------------|----------|----------------------------------------------------------|
| `EnableModelDriftMonitoring` | True     | Whether the job runs.                                    |
| `WaitModelDrift`             | 86400000 | The wait between checks, in milliseconds.                |
| `ModelDriftRecentDays`       | 7        | The length of the recent window, in days.                |
| `ModelDriftBaselineDays`     | 28       | The length of the baseline window, in days.              |
| `ModelDriftMinimumSamples`   | 200      | The scores needed in each window for a check to be made. |
| `ModelDriftMaximumSamples`   | 50000    | The most scores read for each window, newest first.      |

## Rules and scores

A model is its Activation Rules as much as its scores: a rule is a model that answers yes or no. The card Rules and
scores sets both against the same measure, the tags that people put on the transactions, over a period of the last 30,
90 or 365 days. The period is counted on the reference date of the transaction.

Above the grids are the totals of the model for the period: the transactions it archived, how many of them it held and
how many it declined, and how many carry each tag. Held and declined are read from the `ResponseElevationOutcomeId`
column of the archive, which the engine stamps on each transaction as it is processed: 0 None, 1 Hold and 2 Decline, as
described in [Response Elevation Ranges](../ResponseElevationRanges/index.html).

### Activation Rules, activated

The first grid has a row for each active Activation Rule, and for any other rule that activated in the period. Activated
is the number of transactions the rule matched, found among the activations archived with the transaction, with its
share of all the transactions of the model.

### Scores, breached threshold

The second grid has a row for each score of the model. A score does not activate anything: only an Activation Rule
activates, and a score acts only where a rule reads it. So that a score can be read in the same way as a rule, each has
a monitoring threshold, and a transaction scoring at or above it has breached the threshold. Breached threshold is the
number of such transactions, with its share of Scored, the transactions that carry the score at all. The grid also shows
the threshold and the review status of the score.

The monitoring threshold is a setting of the score itself. It is set on the record of an HTTP Adaptation or of an
Advanced Analytics analytics instance, and on the page of an Exhaustive adaptation. A change is a new version of that
record which, where approvals are required, has to be approved before it applies. Every trained model of an analytics
instance shares the threshold of the instance. An empty threshold means 0.5. An entity analysis model has no threshold
of its own.

### Tags as columns

Each grid has a column for every tag of the model, in the order of its Tags, then a column for any other tag found on
its transactions, then Untagged. A cell is how many of the transactions that the rule or score fired on carry the tag,
with the share of those it fired on. A tag is counted wherever it is set and is given no meaning: a tag such as
`CustomerVerified` is not fraud, and whether a column is good or bad news is for the reader. A transaction with several
tags is counted under each, so the tag columns do not add up to the total. Tags that have been removed are not counted.
Held and Declined count the transactions the rule or score fired on that the model went on to hold or decline.

Opening a row gives the same columns for each month of the period, newest first, and a chart of the months.

{% comment %}SHOT id=models-governing-rules-and-scores
     route=/models?path=EntityAnalysisModel:1,~governance
     frame=page
     state=the Governance card of the demonstration model with the Rules and scores card showing the Activation Rules grid and the Scores grid, each with a column for every tag
     conveys=rules and scores are read against the same tags, and a score breaches a threshold where a rule activates
     alt=The Rules and scores card with a grid of Activation Rules and a grid of scores, each with a column for every tag{% endcomment %}

![The Rules and scores card with a grid of Activation Rules and a grid of scores, each with a column for every tag](models-governing-rules-and-scores.png)

### The breach in the engine

The engine takes the approved monitoring thresholds of a model when the model is synchronised, so an approved threshold
applies from the next synchronisation. For every transaction it compares each score that was computed with its
threshold, after the adaptations and before the Activation Rules, and writes the result to the `thresholdBreach` element
of the archived payload:

```json
"thresholdBreach": {
  "FraudScore": true,
  "ExampleFraudScoreLocalEndpoint": false
}
```

A score that was not computed, or an HTTP Adaptation that was suppressed, is left out. The grid counts this element
where the transaction carries it, and otherwise compares the archived score with the approved threshold.

An Activation Rule can read the breach as a boolean, `ThresholdBreach.FraudScore`, which is true when the score was at
or above its threshold:

```vb
Matched = ThresholdBreach.FraudScore AND Payload.CurrencyAmount > 500
```

Nothing happens on a breach unless a rule reads it. The names are those of the scores of the model, and a rule naming a
score the model does not have does not parse. The element is returned to the caller for the scores whose model has
Response Payload set.

## Through the API

| Call                                                                            | What it does                                                                                                                                                                                                               |
|---------------------------------------------------------------------------------|----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `GET /api/ModelGovernance`                                                      | The register.                                                                                                                                                                                                              |
| `GET /api/ModelGovernance/ByKindIdModelGuid/{kindId}/{modelGuid}`               | The current statement and up to 50 versions. Kind 1 entity analysis model, 2 Exhaustive adaptation, 3 Advanced Analytics trained model, 4 HTTP Adaptation.                                                                 |
| `POST /api/ModelGovernance/Set`                                                 | Saves a new version.                                                                                                                                                                                                       |
| `GET /api/ModelGovernance/Monitoring/ByEntityAnalysisModelGuid/{modelGuid}`     | The drift checks.                                                                                                                                                                                                          |
| `GET /api/ModelGovernance/Signals/ByEntityAnalysisModelGuid/{modelGuid}/{days}` | Rules and scores: for the last `days` days (1 to 366), the tags of the model and a row for all transactions, for each Activation Rule and for each score, for the whole period and for each month, with the counts by tag. |
| `POST /api/ModelGovernance/Signals/Chart`                                       | The chart of the months of one rule or score, as SVG.                                                                                                                                                                      |

## Limitations

* A statement is not approved by a second person. Whoever holds permission 6 saves it alone.
* Drift is of the distribution of the score only. The drift of input variables is not measured, nor are AUC and
  calibration against outcomes.
* The tag columns count what people tagged. A transaction nobody looked at is Untagged, which is not the same as
  cleared.
* The monitoring threshold is one number for a score. An HTTP Adaptation that reports a threshold of its own keeps it in
  its own result, and it is not used here.
* PSI says that the scores moved. It does not say that the model is wrong.
* A statement does not stop a model from running, and an overdue review does not switch it off.

## Permissions and security

Everything here requires permission 6, Read Write Model. Saving a statement needs the antiforgery token for cookie
sessions. Statements and observations are scoped to the tenant of the caller, a model of another tenant behaving as a
missing one, and reading the register, and saving a statement are written to the audit log.
