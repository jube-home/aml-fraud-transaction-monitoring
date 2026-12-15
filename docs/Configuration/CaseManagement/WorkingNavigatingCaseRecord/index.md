---
layout: default
title: Navigating Case Record
nav_order: 26
parent: Case Management
grand_parent: Configuration
---

# Navigating Case Record

Having created a case record and having it available for review, the case record must be expanded upon for the purposes
of working. This page is the orientation for the case page, which is to say the page upon which a single case is read
and decided, and it describes how a case is reached, how the page is arranged, and where each of the functions described
elsewhere in this section is to be found.

## Where it lives

Navigate through the menu to Cases, which presents the queue of cases for a Case Workflow, described
in [Working Skim, Lock and Next](../WorkingSkimLockNext/index.html). A case is opened from the queue into the case page,
and the address in the browser takes the form `/cases/1234`, where 1234 is the Case Id, such that a case can be linked
to directly. A case is referred to throughout by its Case Id prefixed with C, for example C-1234.

{% comment %}SHOT id=case-management-navigating-case-record-queue
     route=/cases
     steps=click:All cases
     frame=page
     state=the Cases page on the Results tab for the demonstration workflow, the All cases view selected in the rail, the pulse panel above a list of several cases in triage order, some held and some free
     conveys=cases are reached from a queue, and each row can be peeked at or opened
     alt=The Cases page showing the rail of filters with counts, the pulse panel and the list of cases in triage order with Peek and Open case on each row{% endcomment %}

![The Cases page showing the rail of filters with counts, the pulse panel and the list of cases in triage order with Peek and Open case on each row](case-management-navigating-case-record-queue.png)

## Reaching a case

There are two ways to navigate to a case:

| Manner    | Description                                                                                                                                                                                                                                                                            |
|-----------|----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Take next | Takes the first available case off the top of the queue, in triage order, opening it then locking it to the user to avoid collision in a multi user environment. Take next is useful to ensure that cases are worked in a priority order and that analysts are not colliding on cases. |
| Open case | Opens the case of a chosen row in the list, or the case shown in the Peek. The case is not locked upon being opened in this manner, and it remains held by whomever held it beforehand, or by nobody.                                                                                  |

Opening a case by either manner is recorded in the events of the case, Take next being recorded as Skimmed and Open case
as Opened in full, as described in [Working Case Event Journal](../WorkingCaseEventJournal/index.html). Peek, which
presents a summary of a case beside the queue without leaving it, is recorded as Peeked.

## The case page

The case page is arranged as a header, beneath which there are three columns: an index of the sections, the story of the
case, and the Decide pane. On a screen narrower than 1536 pixels, the Decide pane sits beneath the story while the index
of sections is shown, and moves beside the story when the index is hidden, so the story keeps room for the journal.

{% comment %}SHOT id=case-management-navigating-case-record-page
     route=/cases
     steps=open-demo-case
     frame=page
     state=the case page of a demonstration case held by the signed in user, showing the header with status, lane, priority and lock, the index of sections on the left, the key panel and the Case detail views section in the middle, and the Decide pane on the right
     conveys=the case page is a header, a story of numbered sections that is read only, and a Decide pane where everything is done
     alt=The case page with its header, the index of case sections on the left, the case key panel and Case detail views in the middle, and the Decide pane on the right{% endcomment %}

![The case page with its header, the index of case sections on the left, the case key panel and Case detail views in the middle, and the Decide pane on the right](case-management-navigating-case-record-page.png)

### The header

The header contains the properties of the case record which are of most immediate concern:

| Element       | Description                                                                                                                                                                           | Example        |
|---------------|---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|----------------|
| Back to cases | Returns to the Cases page.                                                                                                                                                            |                |
| Case          | The Case Id, prefixed with C.                                                                                                                                                         | C-1234         |
| Risk          | The lane and the priority of the case in the queue, shown once the case has been assessed. See [Working Case Risk](../WorkingCaseRiskAndServiceLevels/index.html).                    | Priority 72    |
| Lock          | Held by, followed by the user to whom the case is locked, or Not held. See [Working Lock, Allocation and Unlock](../WorkingLockAllocationUnlock/index.html).                          | Held by Robert |
| Similar       | The number of similar cases, shown only where there are any, which moves to that part of the page upon being clicked. See [Working Similar Cases](../WorkingSimilarCases/index.html). | 4 similar      |
| Next case     | Takes the next case of the queue without returning to the Cases page, as described below.                                                                                             |                |

### The status band

Beneath the header a band states where the case stands:

| Part           | Description                                                                                                                                                                                                                                         |
|----------------|-----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Status         | The Case Workflow Status in the colours configured for it, when the case entered it and who moved it there. A closed case states Closed, how long it was open and when it was closed.                                                               |
| In this status | The time spent in the status, counting on while the page is open. Where the status has a time limit, a service level badge, a bar of the time used and the time left, or the time over the limit, are shown, with the status the case escalates to. |
| Next deadlines | Up to three of the service levels at risk or breached, the next checklist due date, the diary date and the risk deadline, soonest first, those past shown in red.                                                                                   |

Beneath the header, at the top of the story, a panel states the Case Key and Case Key Value, the Workflow and the date
and time the case was Created.

The Risk badge reads the lane, being one of Live money, Mandatory, Deadline near or Standard, followed by the priority,
for example "Standard Priority 72", and is absent until the case has been assessed. The Closed badge is shown for every
Closed Status other than Open, which is to say for a suspended case as well as for a closed one.

The page can be in one of four states. While it is being read, placeholders are drawn in place of the header and the
story. Where the case does not exist, is not visible to the user, or the address does not carry a whole number above
zero, the page states This case could not be loaded, with Back to cases beneath. Where the user does not hold permission
1, the page states Your role is not permitted to work cases. Otherwise the case is presented as described here.

### The sections

The story is a single scrolling column of numbered sections. Each section can be collapsed and expanded, and the index
on the left, titled Case sections, moves to a section upon it being clicked. Each section is described in turn, with its
states and what can be followed from it, in [Working Case Story Points](../WorkingCaseStoryPoints/index.html). Pressing
G and then a number from one to eight, a chord described
in [Keyboard Shortcuts](../../../Navigation/KeyboardShortcuts/index.html), moves to the section of that number, which is
the number shown beside its name in the index, and gives the focus to the heading of the section so that the next press
of Tab goes into it; a number beyond the sections that the case shows does nothing, and the caption under the index says
so. The sections are as follows:

| Section            | Described in the page as                              | Description                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                 |
|--------------------|-------------------------------------------------------|-----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Dashboard          | What this case looks like as a whole                  | A Visualisation drawn for the case from the Case Key and Case Key Value. The section is present only where the Case Workflow has a Visualisation enabled. See [Working Case Research and Dashboard](../WorkingCaseResearchNetworkAndDashboard/index.html).                                                                                                                                                                                                                                                                  |
| Case detail views  | What it is, why it is here and what is at stake       | Why the case is in the queue, the Likelihood, the Impact, the value At stake and the Similar cases, followed by the payload fields of the event \ transaction that created the case, as configured in [Case Workflow XPath](../CreatingCaseWorkflowXPath/index.html). Where the Case Workflow has [Case Workflow Displays](../CreatingCaseWorkflowDisplay/index.html), a View chooser offers each as an alternative to Payload fields. The [Analyst assessment](../WorkingAnalystAssessment/index.html) is shown here also. |
| Journal            | Every transaction on this key                         | The [Case Key Journal](../WorkingCaseKeyJournal/index.html), including the [Activations](../WorkingActivations/index.html).                                                                                                                                                                                                                                                                                                                                                                                                 |
| Network            | Entities and links around the key                     | The graph of entities and links around the Case Key Value. The section is present only where the Case Workflow has a Graph enabled.                                                                                                                                                                                                                                                                                                                                                                                         |
| Notes and research | Notes and research on this key                        | See [Working Case Note](../WorkingCaseNote/index.html) and [Working Uploading and Recalling Files](../WorkingUploadingRecallingFiles/index.html).                                                                                                                                                                                                                                                                                                                                                                           |
| Events             | Everything that happened to this case and key         | See [Working Case Journal](../WorkingCaseJournal/index.html) and [Working Case Event Journal](../WorkingCaseEventJournal/index.html).                                                                                                                                                                                                                                                                                                                                                                                       |
| Forms              | Structured forms for this workflow                    | See [Working Case Form Journal](../WorkingCaseFormJournal/index.html).                                                                                                                                                                                                                                                                                                                                                                                                                                                      |
| Messages           | Every email, text and web call sent for this case key | Everything the Case Workflow sent for the Case Key Value, newest first, whether fired by a Form, a Macro, an Action, a Status or a Release hook, stating whether it was Sent, Failed or Refused, where it went and what it said.                                                                                                                                                                                                                                                                                            |

The sections are numbered in the order shown, and as Dashboard and Network are present only where configured, the
numbering follows the sections present. As the sections other than Case detail views retrieve their information based on
the Case Key Value combination, rather than the Case Id, it follows that they present the history of the Case Key Value
across every case record created for it.

Every section is expanded upon the page being opened other than Forms and Messages. Each section carries a help mark
beside its title that explains it at greater length. Selecting a section in the index expands it where it was collapsed,
moves to it, and writes it to the address as, for example, `/cases/1234?section=notes`, so that a link can be made to a
given section of a given case, and a case opened from such a link moves to that section upon being drawn. Every section
is expanded unless the user has collapsed it, and which sections are collapsed is remembered for each user, across cases
and sessions.

A case having no Case Key shows, in the Journal section, This case has no key, so there is no journal to show, and its
Notes and research and Events sections are empty. Where nothing has yet been written on the key, the Notes and research
section states Nothing is recorded on this key yet. Notes and research are added from Decide.

### The Decide pane

Nothing in the story changes the case, which is to say that the sections are read only and a safe place to start
reading. Everything that can be done to a case is done from the Decide pane, on the right of the page, every card, tile
and lightbox of which is described in [Working Decide](../WorkingCaseLightboxes/index.html).

{% comment %}SHOT id=case-management-navigating-case-record-decide
     route=/cases
     steps=open-demo-case
     frame=decide-pane
     state=the Decide pane of an open case held by the signed in user, showing Held by you with Release, the Next steps, Record and Decide cards with the Close tile at the end of the Decide card, and the Start card
     conveys=every action on a case is gathered in one pane of titled cards
     alt=The Decide pane showing who holds the case above the Next steps, Record, Decide and Start cards{% endcomment %}

![The Decide pane showing who holds the case above the Next steps, Record, Decide and Start cards](case-management-navigating-case-record-decide.png)

The pane is arranged from top to bottom as the holder of the case, with Take, Release or Take over
([Working Lock, Allocation and Unlock](../WorkingLockAllocationUnlock/index.html)), and then these cards:

| Card               | What it holds                                                                                                                                             |
|--------------------|-----------------------------------------------------------------------------------------------------------------------------------------------------------|
| Next steps         | A tile for each process step waiting for you on the case.                                                                                                 |
| Record             | Note, Research and Diary.                                                                                                                                 |
| Decide             | Status, Checklist, Overrides, Held payment and, at its end, Close or Reopen.                                                                              |
| Start              | The tiles Form, Start a process and Run a macro, each opening a lightbox in which the form, process or macro is chosen.                                   |
| Your view          | The tiles for the triage recommendation, your assessment, your findings, the entity rating, tags, quality review and legal hold, each opening a lightbox. |
| More on the record | The tiles for linked cases and regulatory reports, each opening a lightbox.                                                                               |

Each is described, with a worked example of deciding a case from start to finish,
in [Working Decide](../WorkingCaseLightboxes/index.html).

### Making room

Above the columns there are two controls, to hide or show the index of sections, and to hide or show the decide panel,
for the purposes of giving the story the width of the page. Upon the Decide pane being hidden it is removed until shown
again, and `g` then `d` shows it and moves to it. The two controls read Hide, or Show, followed by the sections, and the
decide panel, respectively, each with the key cap of its key, being the left square bracket for the sections and the
right square bracket for the decide panel. The choice is kept in the browser, and so applies to every case opened
thereafter on that browser until it is changed. On a narrow screen the index of sections is not drawn, and the Decide
pane is placed beneath the story.

## Next case

Next case, in the header of the case page, takes the next case from the queue without needing to return to the Cases
page, and pressing W does the same, as the key cap beside the button says. Upon the new case opening, its title takes
the focus, so that a screen reader reads where the user now is, and Back to cases has a chord of its own, being G and
then C. The keys of the page, including G and then D, which moves to the Decide pane, are listed
in [Keyboard Shortcuts](../../../Navigation/KeyboardShortcuts/index.html). It does so by taking the Workflow of the case
in view, together with the filter last used on the Cases page, and performing Take next, as described
in [Working Skim, Lock and Next](../WorkingSkimLockNext/index.html). While the case in view is still one that would be
offered again, being open and either not held or held by the user, the button is disabled with the reason Close, suspend
or release this case first: it is still at the top of your queue, hence the customary manner of working is to close or
release a case, then move to the next. Where there is nothing left, the header states Nothing left to take in this
queue, and the case in view remains on the page. Where the request fails, it states The next case could not be taken.
Where the Cases page has not yet been used on the browser, there being no filter last used, the All cases filter and the
triage order are taken.

## Returning to the Cases page

Back to cases returns to the Cases page. The Workflow, the filter and the order last used are restored, such that the
queue is presented as it was left. These are kept in the browser for the user and tenant, rather than in the session on
the server, henceforth they survive a new session being established on the same browser.

Locked cases do not automatically unlock. It follows that locked is a means to avoid collision in a multi user
environment (such as many call centre users examining cases), and that a case left locked remains so until it is
released by its holder, or the lock is broken or reassigned by a supervisor as described
in [Working Case Supervision](../WorkingCaseSupervision/index.html).

## Manually Creating a Case

Ordinarily a Case is only ever raised automatically, by an Activation Rule with Create Case enabled reacting to a live
transaction. A Case can also be raised by hand against a Case Key Value combination without waiting for (or
re-triggering) a live transaction, for example, to open a case against an entity flagged by a source outside of a model
invocation.

On the Results tab of the Cases page, select Create case above the list. A Create a case form opens inside the list for
the Workflow chosen at the top of the page, and selecting Cancel or Create case again closes it:

| Field          | Description                                                    | Default                     |
|----------------|----------------------------------------------------------------|-----------------------------|
| Status         | The active Case Workflow Status the new case starts in.        | The highest priority status |
| Case key       | The field of the model by which the transaction is identified. | None                        |
| Case key value | The value of the case key to match.                            | Empty                       |

Create is available once a case key is chosen and a value entered. The new case is opened in the case page. Where
creation is refused, the reason is shown in the form.

The same function is available through the API as `POST /api/Case/CreateFromCaseKeyValue`, and to Ask Jooby as the
operation CaseCreateFromCaseKeyValue:

```http
POST /api/Case/CreateFromCaseKeyValue
Content-Type: application/json

{
  "caseWorkflowGuid": "5a1c0f3e-0000-0000-0000-000000000000",
  "caseWorkflowStatusGuid": "9b2d7c41-0000-0000-0000-000000000000",
  "caseKey": "AccountId",
  "caseKeyValue": "Test1"
}
```

The behaviour is as follows:

* The Case Workflow Status must be an active status of the Case Workflow given, otherwise creation is rejected. Case Key
  Value is free text, being the value to match against.
* The Case Key must be a field flagged as Archive Key in the [Request XPath](../../Models/RequestXPath/index.html) of
  the model, as for the [Case Key Journal](../WorkingCaseKeyJournal/index.html), otherwise creation is rejected.
* On creation, the most recent Archived transaction matching the chosen Case Key Value combination is located and its
  payload is used as the Json of the new Case. Manual creation does not require the transaction to be live in memory,
  only that it has previously been processed and archived. If no matching transaction is found, creation is rejected
  with an error.
* If a Case is already outstanding for the same Case Workflow, Case Key and Case Key Value, creation is rejected with a
  conflict rather than merging into the existing Case, unlike the automated path's priority-based merge behaviour.
* A manually created Case is always Open. It is never subject to Suspend Bypass sampling, since that only applies to
  automated rule evaluation against a live model invocation.

## Permissions and security

The Cases page, the case page, and creating a Case by hand all require permission 1, Read Write Case, and no additional
permission is needed to create a Case than to work an existing one. A user without that permission is told that their
role is not permitted to work cases, and the server refuses the requests regardless. Beyond the permission, a case is
visible only to a role granted the Case Workflow and the Cases Workflow Status the case is in, and a case that is not
visible is reported as one that could not be loaded.
