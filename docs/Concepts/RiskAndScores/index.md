---
layout: default
title: Scores, Ratings and Risk
nav_order: 3
parent: Concepts
---

# Scores, ratings and risk: what grades what

Several numbers and grades appear across Jube, and they grade different things. This page says which is which.

| You see                 | It grades                                    | Scale                                                                    | Who sets it                                                              | Where it is used                                                                                                                                                                                                         |
|-------------------------|----------------------------------------------|--------------------------------------------------------------------------|--------------------------------------------------------------------------|--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Response elevation      | One transaction                              | A number, the sum of the elevations of the Activation Rules that matched | The Activation Rules that matched                                        | The model's own action, not a score: the named response elevation range it falls in tells the caller what to do, such as hold or decline. It is in the response, the archive and the governance block What the model did |
| Activation Rule matched | One transaction, one rule                    | 1 matched, 0 did not                                                     | The rule, evaluated against the transaction                              | A blunt score of the model: drift of how often the rule matches, and the outcomes analysis of cases by whether the rule matched                                                                                          |
| Adaptation score        | One transaction                              | A number                                                                 | An Exhaustive model, an Advanced Analytics model or an HTTP Adaptation   | Rules can test it, it is archived with the transaction and, by band, it is evidence for the likelihood of a case                                                                                                         |
| Likelihood              | One case                                     | A percentage, in four bands                                              | Computed from how similar cases ended                                    | The Cases queue                                                                                                                                                                                                          |
| Impact                  | One case                                     | Minimal to Severe                                                        | Computed from the workflow's typology severity and the money involved    | The Cases queue                                                                                                                                                                                                          |
| Priority                | One case                                     | 0 to 100                                                                 | Likelihood and impact together                                           | Orders the Cases queue within a lane                                                                                                                                                                                     |
| Typology severity       | Every case of one Case Workflow              | Minimal to Severe                                                        | Whoever configures the workflow                                          | Impact                                                                                                                                                                                                                   |
| Analyst assessment      | One case                                     | Low, Medium, High                                                        | The analyst                                                              | Kept beside the likelihood, and changes nothing                                                                                                                                                                          |
| Alert quality (stars)   | The alert that created one case              | 0 to 5                                                                   | The analyst                                                              | Kept on the case, and changes nothing                                                                                                                                                                                    |
| Entity risk rating      | One key, such as an account                  | Low, Medium, High                                                        | The institution by import, or an analyst with a second person's approval | Shown on the case and kept in the register, and is evidence for the likelihood of cases on that key                                                                                                                      |
| Model risk tier         | One model                                    | Low, Medium, High                                                        | Whoever holds Read Write Model                                           | The model register, and sets the review date offered                                                                                                                                                                     |
| Drift status            | One model score, or whether one rule matched | Stable, Moderate drift, Significant drift                                | Computed daily, unless drift monitoring is turned off                    | A notification, the Governance card of the model and the review status                                                                                                                                                   |

Three of these use the words Low, Medium and High. They are unrelated: one is about a customer or account, one is an
analyst's opinion of a case, and one is about a model.

What changes the order in which an analyst is shown cases is the Outcome of the status a case is closed in, from which
every later likelihood is computed, the settings of the Case Workflow, the entity risk rating of the case key and the
scores of the transaction that raised the case.
See [Case Risk: Getting Started](../../Configuration/CaseManagement/CaseRiskGettingStarted/index.html).

## Which kinds of model have a statement and are watched

| Kind of model                     | Governance statement | Score drift watched                                                          |
|-----------------------------------|----------------------|------------------------------------------------------------------------------|
| Entity analysis model (the rules) | Yes                  | Yes, as response elevation and, for each Activation Rule, whether it matched |
| Exhaustive adaptation             | Yes                  | Yes                                                                          |
| Advanced Analytics model          | Yes                  | Yes                                                                          |
| HTTP Adaptation                   | Yes                  | Yes                                                                          |

Response elevation is what the model did to a transaction, not how the model scored it, so the outcomes of cases are not
analysed against it. The Governance card of an entity analysis model shows instead, for each month, how many
transactions the model processed and how many it held or declined, as stamped on each archived transaction, and analyses
the outcomes of cases against whether each Activation Rule matched, each rule being a score of 1 when matched and 0 when
not.

The statement and the watching of scores are described
in [Governing and Monitoring a Model](../../Configuration/Models/GoverningAndMonitoring/index.html). The rating of a key
is described in [Working Entity Ratings](../../Configuration/CaseManagement/WorkingEntityRatings/index.html).
