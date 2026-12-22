---
layout: default
title: AskJooby Analytics
nav_order: 11.5
parent: Models
grand_parent: Configuration
---

# AskJooby Analytics

AskJooby Analytics holds statistical and machine learning models that you train by asking Ask Jooby, keep as versions,
and have score transactions inside the invocation pipeline.

## The situation it addresses

An Activation Rule says in so many words what to look for. Some patterns are not easily put into words but can be
learned from past transactions: a classifier trained on cases already confirmed, an anomaly detector that says a
transaction is unlike the ones before it, a cluster, a regression. Jube offers three ways to bring a model's score into
a rule, and they differ in who builds the model and where it runs.

|                                                              | Where it is built                                                                                                  | Where it runs                         | Read in a rule as                  | Use it when                                                                            |
|--------------------------------------------------------------|--------------------------------------------------------------------------------------------------------------------|---------------------------------------|------------------------------------|----------------------------------------------------------------------------------------|
| [Exhaustive Adaptation](../../ExhaustiveAdaptation/index.md) | Jube trains neural networks and anomaly detectors for you, from the archive or an uploaded dataset                 | In the engine                         | `ExhaustiveAdaptation.Name`        | You want Jube to search for the best model of a classification with no further work.   |
| AskJooby Analytics                                           | Trained through Ask Jooby over data you choose, with a wide family of methods, each version kept with its evidence | In the engine                         | `AdvancedAnalyticsAdaptation.Name` | You want to choose the method, inspect the evidence and compare versions.              |
| [HTTP Adaptation](../HTTPAdaptation/index.md)                | Outside Jube, in R or anything else                                                                                | In your own service, called over HTTP | `HttpAdaptation.Name`              | The model already exists elsewhere, or needs a language or library Jube does not host. |

## What it holds

A model is organised as an **AskJooby Analytics instance**, allocated to one Jube Model, its **trained models**, and
their **versions**.

An instance has a name (up to 256 characters, unique within the tenant), an allocated Jube Model, an Active flag and two
output flags, Response payload and Archive key.

* An instance can only be Active once allocated to a Model.
* Switching Active, changing Response payload or Archive key, or deleting creates a new version that a checker must
  approve before the engine uses it. Renaming does not.
* A maker cannot approve or reject their own change. Landlord users are exempt.

## Training

Training is asked of Ask Jooby, which uses the training tools listed under the training specialists in
the [Agent Hierarchy](../../../AskJooby/AgentHierarchy/index.md): classifiers (logistic regression, decision trees,
random forests, bagging, boosting, naive Bayes, support vectors, nearest neighbours, neural networks), regressors,
clusterers, anomaly detectors, density estimation and principal components. A training run is a background job, the
specialist waits for it in one call, and the result is a new version with held-out metrics and warnings. The name given
to a trained model is the word rule code uses for its score, so it is stored as a token: each character other than a
letter, a digit or `_` becomes `_`, and `Fraud score` is saved as `Fraud_score`
(see [Names as Tokens](../../../Developers/NamesAsTokens/index.md)). A run that names an existing trained model adds a
version to it. The methods are described in [Analytical Methodology](../../../AnalyticalMethodology/index.md), and the
limits on runs and rows are the `AdvancedAnalyticsTraining...` settings
in [Environment Variables](../../../Concepts/EnvironmentVariables/index.md).

## Versions, comparison and promotion

Each trained model lists versions newest first with held-out metrics and warnings. Two versions can be compared, and the
comparison says whether it is fair, which is to say whether they used the same seed, split sizes and variables. The
stored evidence, a model diagram, and calibration and ROC charts are shown for each version.

Promotion and rollback of a version are operations of the service and of Ask Jooby's agents (permission 47); there is no
HTTP endpoint for them. Because the engine scores with whichever version is live, they are refused while the owning
instance is live. Switch the instance off, which a checker must approve, promote or roll back, then switch it on again,
which a checker approves. An instance that is not live can be promoted freely.

## In the invocation pipeline

The stage runs with the other model stages, after Exhaustive Adaptation and before HTTP Adaptation. Each active,
approved model of the instance is recalled from its promoted version, its score added to the payload under
`AdvancedAnalyticsAdaptation` and, where Response payload is on, to the response. A rule reads it as
`AdvancedAnalyticsAdaptation.Name`. The whole stage has a time budget, `AdvancedAnalyticsStageTimeout` (1000
milliseconds by default): once it is spent, remaining models are skipped. Two loaded models of a Jube Model cannot share
a name, and the second is skipped with an error in the log.

## Model files

Models are stored as JSON only, with no type names honoured, a depth limit of 32 and a size limit of 16 MB of
characters. There is no upload endpoint.

## Right-to-left languages

Narrative paragraphs and model names are isolated so numbers and Latin terms do not reorder in Arabic and Urdu. Charts
are drawn left to right whatever the page direction, so axis labels keep their positions; chart text uses system fonts
with Noto fallbacks for Arabic, Urdu, Devanagari and Georgian, none of which is bundled.

## Monitoring threshold

The monitoring threshold is the score at or above which the score of any trained model of the instance counts as a
breach. Empty means 0.5. A change is a new version which, where approvals are required, has to be approved before the
engine uses it, from the next model synchronisation. Activation Rules read the breach as `ThresholdBreach`, as described
in [Governing and Monitoring a Model](../GoverningAndMonitoring/index.md).

## Governance and monitoring

A trained model carries its own governance statement and score drift checks. Open them with the Governance and
monitoring button on its record, or from the Governance card of its model, as described
in [Governing and Monitoring a Model](../GoverningAndMonitoring/index.md).

## Permissions and security

Permission 48 (AskJooby Analytics) allows viewing and renaming. Permission 47 (Promote Model) allows allocating,
deallocating, switching live, changing the output flags, deleting an allocated instance, resubmitting and retracting,
and promotion.
