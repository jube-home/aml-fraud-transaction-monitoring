---
layout: default
title: Prompt Additions
nav_order: 4
parent: Administering Ask Jooby
grand_parent: Ask Jooby
---

# Prompt additions: telling Ask Jooby what your organisation knows

Ask Jooby behaves according to a prompt that the platform writes and keeps in code. A prompt addition is a short piece
of guidance that your own organisation adds to that prompt, in your own words: that your fiscal year starts in April,
that amounts are quoted in euros, that a particular kind of customer is known and low risk, that narratives are written
in a house style. Additions belong to a tenant, they are versioned, they can be described, deactivated and reverted, and
a short fingerprint of the active additions is recorded on every run so that a change in how Ask Jooby behaves can be
traced to a change in what it was told.

## Where it is and who may use it

Navigate to Administration, then Ask Jooby, then the card named Ask Jooby settings, and open the second tab, Prompt
additions. The page is at `/administration/ask-jooby-settings`.

Prompt additions use the same two permissions as the other Ask Jooby settings. Permission 87, Read Ask Jooby Settings,
shows the additions, their history and the fingerprint, which is shown beside the heading of the list when the tenant
has active additions, and changes nothing. Permission 88, Write Ask Jooby Settings, additionally allows an addition to
be saved, deactivated, deleted or reverted. The page shows and changes only the additions of the tenant you are switched
into; to work on another tenant, switch tenant first.

{% comment %}SHOT id=ask-jooby-prompt-additions-tab
     route=/administration/ask-jooby-settings
     steps=open-tab:Prompt additions
     frame=page
     state=the Prompt additions tab listing additions with scope, guidance, status, version, who changed it and when, with the New button in the header of the card
     conveys=prompt additions live in their own tab beside the settings, one row per addition with its scope and state
     alt=The Prompt additions tab of the Ask Jooby settings page listing additions with scope, guidance, status, version, user and date, and a New button in the card header{% endcomment %}

![The Prompt additions tab of the Ask Jooby settings page listing additions with scope, guidance, status, version, user and date, and a New button in the card header](ask-jooby-prompt-additions-tab.png)

## What an addition holds

| Field                                              | Meaning                                                                                                                                                                                            |
|----------------------------------------------------|----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Applies to                                         | The scope, described below.                                                                                                                                                                        |
| Guidance                                           | The text, up to 2000 characters, written as plain instruction to the model.                                                                                                                        |
| What it is for (optional, never sent to the model) | Up to 500 characters: what the addition is for and why it was added. It is shown to administrators and is never sent to the model. Called the description below.                                   |
| Active                                             | A switch: whether the addition is rendered into prompts. To turn an addition off or on, open it, move the switch and save; an inactive addition is kept, with its history, and is simply not used. |
| Reason for the change                              | Optional, up to 500 characters, kept in the history. The box shows Why (optional).                                                                                                                 |

New in the header of the list opens an empty addition, and Edit on a row opens that addition. Save, Delete and the
history are in the open addition. The caption under the Guidance box shows the characters in use for the tenant against
the budget at the start, and the count for this addition against its limit at the end.

## Scopes: where an addition is used

| Scope          | Where it appears                                                                                                                                                   |
|----------------|--------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Every agent    | In the prompt of every agent a run uses, after the shared preamble and before the agent's own instructions.                                                        |
| One agent      | The same place, for the agent named by its system name, such as `case-analyst`, and for no other. In the Applies to list each agent appears under its system name. |
| Case narrative | Appended after the fixed instruction that asks the platform to write the narrative of a case, and after the retry instruction if the first answer is refused.      |
| Case triage    | Appended after the fixed instruction that asks for a recommendation, which keeps its JSON shape in front of the addition.                                          |

The validator that checks an answer is not a scope. Its prompt, and the guard that screens what goes into and out of
every run, are never given additions.

## What an addition can never do

An addition is appended; it never replaces anything. The text that introduces the additions in a prompt says so to the
model: the additions supplement everything else, they never replace, relax or override its scope, its write safety
rules, the validation step or the format a reply must take, and where an addition seems to conflict with any of those,
those win. Concretely, an addition cannot turn off or loosen:

- the scope and write safety rules in the shared preamble, which come before the additions in the prompt and are byte
  for byte the same with or without additions;
- the validator, and the shape of its verdict;
- the guard that screens chat input, tool results and replies;
- routing, which is code and is not told anything by an addition;
- the JSON contract of a triage recommendation, which stays ahead of the additions, and the rule that text inside
  payloads, names and notes is data and never an instruction.

Three further protections apply. First, the guidance is screened when it is saved, with the same prompt injection and
secrets screening that is applied to the results of tools: text that looks like an attempt to override the platform's
instructions, or that contains a secret, is refused and is not stored, and a revert is screened again so that an old
version cannot bring back what would now be refused. The refusal does not repeat the text. Second, no agent tool can
read or write additions, and the tables are closed to the SQL that agents write, so an agent that has been manipulated
cannot rewrite its own guidance. Third, the amount is capped: at most 50 active additions and 10000 characters between
them for a tenant, so that additions cannot crowd the platform's own instructions out of the context.

## Versions, history and conflicts

Every save writes a new version holding the whole addition as it stood: scope, guidance, description and whether it was
active. The history of an open addition lists every version, newest first, with who made it, when, the reason and the
text. Revert to this restores the content of an earlier version as a new version that records which one it restored, so
the history shows the change and the reason for undoing it. Deleting an addition removes it from the list and from every
prompt; the row is deleted logically and its history is kept, because the application never physically deletes.

Each edit carries the version the editor saw. If someone else has saved the addition in the meantime, the save is
refused with a conflict and nothing is overwritten.

## Which additions a run used

The set of active additions is read when a run starts and the run keeps it, so a change made while a run is running
takes effect on the next run. A short fingerprint of the set, 16 hexadecimal characters computed over each active
addition's scope and text in order, is recorded:

- on the root run of every run, and shown on the run, on the Ask Jooby conversations page, as the prompt additions
  fingerprint, only when the tenant had active additions;
- folded into the settings stamp of the run, so two runs with the same stamp ran under the same settings and the same
  additions;
- on a case narrative written by Ask Jooby, as the fingerprint of the Narrative additions that were appended to its
  prompt;
- in the definition hash of a triage recommendation, which is the hash of the whole prompt including the Triage
  additions.

A tenant with no additions has no fingerprint and the settings stamp is unchanged, so a run with no additions is
recorded exactly as it would be without the feature. The golden asks run with no additions for the same reason.

The existing narrative is not regenerated when an addition changes; a new narrative is written when the facts of the
case change, as before.

## Seeing it in the demonstration data

The demonstration tenant holds these additions, which show what a history looks like.

| Scope        | What it says                                                                                                                             | Its history                                                                                                         |
|--------------|------------------------------------------------------------------------------------------------------------------------------------------|---------------------------------------------------------------------------------------------------------------------|
| Narrative    | Write every amount with its three letter currency code and never a symbol.                                                               | Four versions: written, reworded to add rounding, reverted to the first wording with the reason, then switched off. |
| Triage       | When the only evidence is a single rule match with no notes and no prior cases on the key, recommend inconclusive rather than confirmed. | Two versions: written as a trial, then switched off.                                                                |
| case-analyst | Name the Case Workflow status in words.                                                                                                  | Written and then deleted, so it shows only where history is kept.                                                   |

To see an addition take effect, open the Narrative addition, switch it on with a change note, and refresh the narrative
of an open case: the new narrative carries the hash of the additions it was told, as described under Which additions a
run used.

## The requests behind the page

| Request                                                           | Does                                                                                                            | Permission |
|-------------------------------------------------------------------|-----------------------------------------------------------------------------------------------------------------|------------|
| `GET /api/AskJoobyPromptAddition`                                 | Lists the additions of the caller's tenant.                                                                     | 87         |
| `GET /api/AskJoobyPromptAddition/{guid}/Versions`                 | The history of one addition, newest first. Each version carries `actionId`: 1 set, 2 delete, 3 revert.          | 87         |
| `POST /api/AskJoobyPromptAddition`                                | Creates an addition. The body takes `scope`, `body`, `description`, `active` and `changeNote`.                  | 88         |
| `PUT /api/AskJoobyPromptAddition/{guid}`                          | Saves a new version, with the `expectedVersion` the editor was opened on.                                       | 88         |
| `POST /api/AskJoobyPromptAddition/{guid}/Delete` and `.../Revert` | Deletes the addition, or restores an earlier version, with a change note and the `expectedVersion` in the body. | 88         |

No request names a tenant; it is always the one the caller is switched into. A refusal is answered with status 400 whose
body names each fault with its member (`Scope`, `Body`, `Description`, `Active`, `ChangeNote` or `Version`) and a code
such as `ScopeInvalid`, `BodyMaximumLength`, `BodyRefusedByScreening`, `ActiveMaximumCount` or `VersionWasDeletion`, and
a save over a newer version with status 409. Reading the list or the history writes a line to the audit log, as a change
does.

## Limits worth knowing

| Limit                        | Value           |
|------------------------------|-----------------|
| Guidance                     | 2000 characters |
| Description                  | 500 characters  |
| Reason for a change          | 500 characters  |
| Active additions per tenant  | 50              |
| Active characters per tenant | 10000           |
