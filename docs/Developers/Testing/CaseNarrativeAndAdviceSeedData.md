---
layout: default
title: Case Narrative and Advice Seed Data
nav_order: 29
parent: Testing
grand_parent: Developers
---

# Case Narrative and Advice Seed Data

The demonstration data carries case text of two kinds, so that the narrative and the triage recommendation can be seen
and tested without waiting for a model: text made from a template, and text that a live model wrote. Each says on the
page where it came from. This page states what there is, where to find it, how far to trust it and how to capture it
again.

## In one minute

| If you want to                             | Do this                                                                                                                                                       |
|--------------------------------------------|---------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Read a narrative a model wrote             | Open the open case on account ACC-S0019, ACC-S0047, ACC-S0017 or ACC-S0066 and look at the head of Notes and research. These four carry a recommendation too. |
| Read a recommendation a model wrote        | Open the case on ACC-S0047, ACC-S0019, ACC-S0014, ACC-S0006, ACC-S0017 or ACC-S0066 and look at the Decide pane.                                              |
| See an accepted and an overridden one      | Open the case on ACC-441 (accepted) and on ACC-778 (overridden, with the reason), and read the history of each.                                               |
| Decide one                                 | Sign in as Reviewer and accept or override any of the six that are waiting.                                                                                   |
| See an approved narrative, and approve one | Open the open case on ACC-S0024 (approved and fixed by Reviewer), then approve the one on ACC-S0087 as Reviewer.                                              |

## What is in the demonstration data

| Kind                          | Count                                                                                                                        | Where it comes from                                                                                                                                                                              | How it is labelled                                                                                                                                                                                     |
|-------------------------------|------------------------------------------------------------------------------------------------------------------------------|--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Template narratives           | About 360, on about 340 cases, some with a second version                                                                    | The seed script `SeedCaseNarrativeDemonstration`, which writes three short paragraphs from the case's own transaction, the behaviour behind the rule that raised it and what the institution did | Source System. The card says Demonstration text and that it was not written by a model                                                                                                                 |
| Model written narratives      | 9, on the open cases on ACC-S0019, ACC-S0047, ACC-S0017, ACC-S0066, ACC-S0053, ACC-S0087, ACC-S0024, ACC-S0081 and ACC-S0003 | The application's narrative job, run against a live model (deepseek-v4.1-flash) on a copy of the demonstration data, then captured                                                               | Source Ask Jooby. The card says Ask Jooby. Each is the next version above the template text of the same case. The one on ACC-S0024 is approved and fixed by Reviewer and the rest say Not yet approved |
| Model written recommendations | 8, each with its events in the history of the case                                                                           | The application's triage job, against the same model on the same copy. Reviewer then accepted one and overrode one through the lightbox's own API                                                | The Triage recommendation lightbox: three confirmed, one not confirmed, four inconclusive; six waiting, one accepted, one overridden                                                                   |
| Smoke testing recommendations | 9                                                                                                                            | Entered by hand for the smoke tests                                                                                                                                                              | A rationale that begins Recommendation seeded for smoke testing                                                                                                                                        |

The example Case Workflow has Enable narrative on. The three `Smoke:` Workflows do not. The walk through for the
recommendations is
on [Working the Triage Recommendation](../../Configuration/CaseManagement/WorkingTriageRecommendation/index.html), and
for the narrative on [Working Case Note](../../Configuration/CaseManagement/WorkingCaseNote/index.html).

## How it arrives

The model written text arrives with the seed script `SeedDemonstrationCaseNarrativesAndTriage`, which was written by
`Jube.Migrations/SeedTools/capture_execution.py` from the capture file
`Jube.Migrations/SeedTools/captures/execution-case-ai-2026-11-23.json`. The method, and how the migration finds a case
on a database where its number differs, are described
in [Demonstration Data Captured from Real Use](ExecutedSeedData.html). In short:

* A case is found by its Case Workflow, its key and its position among the cases of that key, never by number.
* The dates of the rows are moved to the day of installation, so a recommendation made a day before the capture is a day
  old on every installation.
* The words are not touched. A rationale or a narrative names the calendar dates the model read on the day it ran, and
  those will not line up with the dates shown around it on an installation made on another day. This is accepted, the
  data being for training.
* A model written narrative carries the facts hash the application computed when it was written. As the facts of the
  case have not changed, the narrative job does not write another version for it, which is the behaviour being
  demonstrated: a narrative changes only when the facts do.
* Nothing is seeded where the tenant already has a model written narrative, or a recommendation other than the smoke
  testing ones.

An earlier capture, `captures/case-ai-2026-11-21.json` with the script `capture_case_ai.py`, was applied by script and
named cases by number. It is superseded by the migration above and is not applied by anything.

## What was refused, and why it matters

Running the jobs for real produced text that is not fit to show, and each kind led to a change in what the jobs accept.

| What came back                                                                                                                                              | What the job does now                                                                                                                                 |
|-------------------------------------------------------------------------------------------------------------------------------------------------------------|-------------------------------------------------------------------------------------------------------------------------------------------------------|
| Narratives that began with a greeting, used headings and bold, ran too long, spoke in the first person or described the tools                               | A reply that breaks the rules of the prompt is refused and asked for again once with the reason, and a reply refused twice writes nothing             |
| Recommendations saying that no case data could be retrieved, because the job had chosen cases its user holds no role grant for                              | The jobs choose only cases the job user can see                                                                                                       |
| Recommendations saying the same while the provider was refusing calls for want of daily allowance, sixteen in one afternoon                                 | A turn in which any model call failed writes nothing, however well formed its answer, and the case is tried again later. Those sixteen were discarded |
| A model call cancelled by the provider, which ended the background job until the application was restarted                                                  | The cancelled turn is logged and stepped over, and the cycle goes on to the next case                                                                 |
| A narrative saying only that nothing about the case could be found, with no model call having failed, and one that ended by offering the reader a next step | Nothing yet. The job accepted both. They were discarded on reading and are not in the seed, which is why every narrative is read before a capture     |

## What the seed does not show

* A narrative for the cases of the three `Smoke:` Workflows, which have narratives off.
* An approved narrative on a locked case. Seven of the nine are on cases locked by other users of the demonstration
  data, and the locks were respected.
* A narrative that has been unfixed, or refreshed on request.
* A recommendation with a run to follow on the Ask Jooby conversations page. The conversations of the copy were not
  captured.
* Accurate dates inside the model's own words, for the reason above.

## Capturing it again

On a copy of the demonstration database, never on the live one, proceed as follows:

1. Start the application with the same Ask Jooby endpoint, key and model as the stack, and with one job on:
   `EnableCaseTriage` with `CaseTriageUsers` and `CaseTriageWorkflows`, or `EnableCaseNarratives` with
   `CaseNarrativeUsers`. Set `CaseTriageMaximumCases` or `CaseNarrativeMaximumCases` to ten or fewer.
2. Wait for the first cycle, which starts about two minutes after the application, and stop at the first refusal in the
   log that names `tokens_per_day`.
3. Read every recommendation and narrative that was written.
4. Decide a recommendation or two as Reviewer, so that the seed shows an acceptance and an override, and approve a
   narrative on an unlocked case.
5. Capture with `capture_execution.py capture --features CaseNarratives,CaseTriage`, then `export` to a new migration,
   as described in [Demonstration Data Captured from Real Use](ExecutedSeedData.html).

Keeping in mind that on an existing database a seed goes to the example model when that model is still as shipped and to
the demonstration copy when a person has changed it, adding each row only if it is absent and altering nothing a person
changed (every seed leaves a row in `SeedProvenance` saying which, and a seed that could not be applied is listed in the
start-up log and by `SELECT "SeedKey", "Reason" FROM "SeedProvenance" WHERE "TargetId" = 3 AND "Deleted" = 0`), a later
capture adds nothing on an installation that already carries this one. While these migrations are still unreleased the
simpler course is to write the migration again from a fuller capture.
