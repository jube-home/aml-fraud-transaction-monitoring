---
layout: default
title: Working Decide
nav_order: 47
parent: Case Management
grand_parent: Configuration
---

# Working Decide: the case actions and their lightboxes

Having read a case, an analyst must do something about it: write down what was found, move it to another status, set a
reminder, ask for a rule to be silenced, or close it. Everything that changes a case is done in a lightbox, a dialog
drawn over the case page, and the story of the case, described
in [Working Case Story Points](../WorkingCaseStoryPoints/index.html), holds no field to type into and is a place that
can be read without consequence.

Every lightbox is opened by the same button wherever it is offered. The Decide pane, a column at the right of the page,
lists each thing that can be done as a tile in a small number of titled cards, and the block of the story that an action
concerns carries the same button in its heading, so that a note may be written from the Notes block as well as from the
Note tile. This page describes how a lightbox is opened and behaves, and then each lightbox in turn. If you only want to
see it done, go to [A worked example](#a-worked-example).

## Terms

| Term     | Meaning                                                                                                                                                                                                                                                                                                                |
|----------|------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Decide   | The pane on the right of the case page, titled Decide, in which every action that changes the case is listed as a tile.                                                                                                                                                                                                |
| Tile     | A button within a card of the pane, having an icon and a name and, for some, a line beneath stating the present position, for example the status of the case, and a number where something waits for you. A tile opens a lightbox, or, for Take, Release and Reopen, acts at once.                                     |
| Launcher | The button that opens a lightbox. In the Decide pane it is a tile, and in the heading of a block of the story it is a small button with the same icon, name and number. It is one and the same control in both places, opening the same lightbox with the same permission and the same reason where it is unavailable. |
| Card     | A titled panel of the pane, such as Next steps or Your view. Everything in a card is a tile, with a line stating its present position.                                                                                                                                                                                 
| Lightbox | A dialog drawn over the centre of the case page, with the page dimmed behind it, which holds the fields and controls of one action and is dismissed upon the work being committed or abandoned. The word does not appear on the page, each lightbox being known by its own title.                                      |
| Holder   | The user to whom the case is locked, shown at the head of the pane as Held by you or Held by followed by the user.                                                                                                                                                                                                     |
| Message  | A short notice drawn at the foot of the page for a few moments, in green where something was done and in red where it was not.                                                                                                                                                                                         |

## Where it lives

Navigate through the menu to Cases and open a case, as described
in [Navigating Case Record](../WorkingNavigatingCaseRecord/index.html). The Decide pane is the right hand column of the
case page, and on a narrower screen a row beneath the story. Hiding it (Hide the decide panel) removes it until it is
shown again, and `g` then `d` shows it and moves to it. Hiding the pane takes away only the tiles: the lightboxes, the
keys and the commands of the palette all work with the pane hidden, and the launchers in the story remain.

The pane is arranged, from top to bottom, as the holder of the case with Take, Release or Take over, then the cards Start,
Decide, Next steps, Record and Your view, and More on the record. The help mark beside its title reads "Everything you
can do to this case. Taking a case locks it to you, so nobody else can change it. A supervisor can break the lock.
Release the case if you stop working on it so it returns to the queue. Close and reopen sit lower down."

## Why a lightbox

Reading and acting are kept apart. The story is read at length, with sections folded and unfolded, and nothing in it can
be changed by a stray key or click. An action is taken in a lightbox, which gives it the whole attention of the analyst,
states at its head the case it concerns, offers only the fields of that one action, and commits it or abandons it as a
whole. Every lightbox is built the same way, so that what has been learnt of one holds for all, as described
under [Behaviour common to every lightbox](#behaviour-common-to-every-lightbox).

The lightbox is used as the manner of working only on the case page. Elsewhere in Jube a record is edited in the page on
which it is listed, as described in [Child Objects](../../../Navigation/ChildObjects/index.html). The case page is the
exception as it is the one page upon which a great many unrelated things may be done to one record, none of which should
displace the story being read.

## Opening a lightbox

A lightbox is opened in any of five ways, and each opens the same lightbox.

| From                | How                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                         |
|---------------------|---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| The pane            | Select the tile. The tile states beneath its name the present position (the status, the checklist progress, the number of findings, whether the case is on legal hold), and the number of things waiting for you where there are any.                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                       |
| The story           | Select the small button at the end of the heading of the block concerned. It names the same action and carries the same number, and it is placed only where the action belongs to what the block shows, as the table below states.                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                          |
| A key               | Press the key of the action, shown as a key cap on its tile, as listed in [Keyboard Shortcuts](../../../Navigation/KeyboardShortcuts/index.html). The keys act whenever the case page is open, whether or not the Decide pane is showing.                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                   |
| The command palette | Press Control and K and type a few letters of the action, for example Add a note, Status, a form, a macro or Start the process followed by its name, and Enter.                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                             |
| A link              | An address of the form `/cases/` followed by the number of the case, then `?action=` followed by the action and, for one record, `&ref=` followed by the number or guid of that record, opens the case and the lightbox at once. The Approvals panel and the Needs your action list of the Cases page open the case in this way, so that the request or the step to be decided is in front of the analyst on arrival, and an address of the earlier form, `?suppression=` followed by the number of a request, opens the same lightbox for that request. Where the record is no longer there, or may not be seen by the user, the lightbox does not open and a message says that it is no longer there. The address is cleaned as the lightbox closes, so that Back does not open it again. |

The launchers in the story are as follows.

| Block of the story                                      | Launcher                                                                                                                          |
|---------------------------------------------------------|-----------------------------------------------------------------------------------------------------------------------------------|
| Processes, a step waiting for you                       | Next step, opening that step.                                                                                                     |
| Your assessment, in the summary                         | Your assessment.                                                                                                                  |
| Notes                                                   | Note.                                                                                                                             |
| Research                                                | Research.                                                                                                                         |
| Status history, in Events                               | Status.                                                                                                                           |
| Checklist history, in Events                            | Checklist.                                                                                                                        |
| Forms                                                   | Form.                                                                                                                             |
| Model overrides, beneath the Journal                    | Overrides, with the number awaiting you.                                                                                          |
| The Journal, with transactions selected                 | Tag transactions, Tag all matching and Saved views, described in [Working Case Key Journal](../WorkingCaseKeyJournal/index.html). |
| The panel of a transaction that is held, in the Journal | Held payment, opened on that payment. The panel stays open beneath the lightbox.                                                  |

A launcher is not drawn where the user lacks the permission or the feature is absent, and is drawn disabled, with the
reason in its tooltip, where the action cannot be taken yet, for example while the case is held by someone else or is
closed. Where the case is held by someone else the action offers to take the case over first, as described
under [Taking the case over first](#taking-the-case-over-first).

## The whole pane

At the head of the pane is the holder of the case: Not held with **Take**, Held by you with **Release**, or Held by
another user with **Take over**, which asks for a reason, makes you the holder at once and tells the other user. Taking
over needs permission 18, Read Write Case Workflow. Beneath it a banner appears where a process is deciding an action on
the case. Then, in order:

| Card               | What is in it                                                                                                                                                                                                                                                            | Shown                                                                                                             | Described in                                                                                                         |
|--------------------|--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|-------------------------------------------------------------------------------------------------------------------|----------------------------------------------------------------------------------------------------------------------|
| Start              | The tiles Start a process, Form and Run a macro. The choice of which form, process or macro is the first thing asked in the lightbox.                                                                                                                                    | Where the Case Workflow has a form or macro, or a process may be started.                                         | [Forms, processes and macros](#forms-processes-and-macros)                                                           |
| Decide             | The Status, Checklist, Overrides and Held payment tiles, and set apart at its end, Close or Reopen.                                                                                                                                                                      | Overrides to a user with permission 2 or with requests to decide; Held payment where the case has a Held payment. | [Status](#status), [Checklist](#checklist), [Overrides](#overrides), [Held payments](#held-payment), [Close](#close) |
| Next steps         | A tile for each process step waiting for you on this case, Next step followed by its name. Where none waits it reads "Nothing is waiting for you on this case". A step that arrives while the page is open appears without a refresh.                                    | Always.                                                                                                           | [Processes](../../Models/Processes/AnalystsGuide/index.html)                                                         |
| Record             | The Note, Research and Diary tiles.                                                                                                                                                                                                                                      | Always; Diary once the summary of the case has been read.                                                         | [Note](#note), [Research](#research), [Diary](#diary)                                                                |
| Your view          | What you and the platform think of the case, a tile each for the Triage recommendation, Your assessment, Your findings, Entity rating, Tags, Quality review and Legal hold, each stating its present position beneath its name, for example High, 2 findings or On hold. | As each is permitted and has something to show.                                                                   | [The lightboxes of Your view](#the-lightboxes-of-your-view)                                                          |
| More on the record | The Linked cases and Regulatory reports tiles. It can be collapsed, and that is remembered.                                                                                                                                                                              | Reports with a report permission.                                                                                 | [The lightboxes of Your view](#the-lightboxes-of-your-view)                                                          |

Each tile states where its subject stands: the number of notes and the date of the last, the number of research entries,
the type and date of the diary (in red once past), the overrides on the case, the status, the checklist progress, and on
Close the number of checklist items still open or Ready to close. Each card heading has a help button, and a disabled
tile gives the reason in its tooltip.

Resting the pointer upon a tile presents a sentence stating what the tile does, which is quoted under each tile below.
Where the case is held by somebody else, the actions that change it (Status, Checklist, Held payment, a new override, a
form, a process, a macro and Close) offer to take the case over first, and are disabled where you may not. Take,
Release, Reopen, withdrawing a request for a decision, dismissing an outcome and Refresh have no data to enter and so
are buttons that act at once, with no lightbox and no confirmation.

### The lightboxes of Your view

Each of these tiles opens a lightbox of its own, the whole of the work being done in it, and the tile then states the
new position.

| Lightbox              | What is done in it                                                                                                                                                                                                                                                                          | Shown                                                                        | Described in                                                                   |
|-----------------------|---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|------------------------------------------------------------------------------|--------------------------------------------------------------------------------|
| Triage recommendation | The outcome recommended by the triage agent is read with its rationale, and is accepted with Accept or overridden with Override and a reason of up to 500 characters.                                                                                                                       | Where the triage agent has made a recommendation.                            | [Working the Triage Recommendation](../WorkingTriageRecommendation/index.html) |
| Your assessment       | Your view of the likelihood, Low, Medium or High with a reason, by Record assessment, withdrawn with Withdraw.                                                                                                                                                                              | Once the assessments of the case have been read.                             | [Working Analyst Assessment](../WorkingAnalystAssessment/index.html)           |
| Your findings         | The second tab of the Note lightbox. Each note you have written on the key is marked with Mark as finding, or unmarked with Clear finding. A finding is one of your own notes that you have flagged; findings are counted for the case narrative and for reports as facts you have checked. | Always. Where you have written no notes it says so.                          | [Working Case Note](../WorkingCaseNote/index.html)                             |
| Entity rating         | The risk rating of the case's key, and a proposal of a new tier, a review date and a reason that waits for a second person.                                                                                                                                                                 | With the rating permission and a case key.                                   | [Working Entity Ratings](../WorkingEntityRatings/index.html)                   |
| Tags                  | Tags are added from the vocabulary of the model and removed, committed with Save tags.                                                                                                                                                                                                      | Always.                                                                      | [Tags](../../Models/Tags/index.html)                                           |
| Quality review        | A reviewer records Pass, Fail or Not applicable on the handling of the case and on the triage recommendation, with a comment.                                                                                                                                                               | Where the case was picked for the quality review sample and may be reviewed. | [Working Quality Review Samples](../WorkingQualityReviewSamples/index.html)    |
| Legal hold            | The case is placed under legal hold with a reason, and the hold removed by Lift legal hold.                                                                                                                                                                                                 | With permission 18.                                                          | [Data Retention and Legal Hold](../../../Concepts/Retention/index.html)        |
| Linked cases          | Another case is linked by its Case number with an optional reason, and a link removed with the cross.                                                                                                                                                                                       | Always.                                                                      | [Working Linked Cases](../WorkingLinkedCases/index.html)                       |
| Regulatory reports    | A report to a financial intelligence unit is started, edited, validated, sent for approval, approved or rejected with a note, downloaded and recorded as filed.                                                                                                                             | With one of permissions 75, 76 or 77.                                        | [Working Regulatory Reports](../WorkingRegulatoryReports/index.html)           |

Take, Release and Take over act on the case itself and are described
in [Working Lock, Allocation and Unlock](../WorkingLockAllocationUnlock/index.html). **Next case**, in the header, takes
the next case of the queue in view; it stays disabled while this case is still one that would be handed back to you, so
close, suspend or release it first.

Tagging transactions, tagging all that match and saved views of the journal open lightboxes from the heading of the
Journal, and not from the pane, as described in [Working Case Key Journal](../WorkingCaseKeyJournal/index.html).

## Behaviour common to every lightbox

Every lightbox, from whichever launcher it was opened, behaves in the same manner, as follows:

| Matter                     | Behaviour                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                             |
|----------------------------|---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Opening                    | Selecting the launcher opens the lightbox at once, in the centre of the page, and while what it needs is read, it is shown with a Loading line and its main button disabled. Only one lightbox is open at a time, and where one lightbox leads to another, as the Status lightbox does to the Checklist, the first gives way to the second. Opening another action by a link while a lightbox holds unsaved work first asks whether to discard it, and the keys of the Decide actions do nothing while a lightbox is open.                                                                                                                                                                                                                                                                                                            |
| Appearance                 | A panel of one of three widths, small for one field and a button, medium for a short form and large where there is a list, a grid, files or an approval, with a heading holding the icon, the title, the case beneath it and a cross, then titled sections, which scroll while the heading and the foot do not, and a foot holding Cancel and the committing button, the one that destroys something last and apart. Where one subject has sibling tasks, up to three tabs sit under the heading, as the Note lightbox has New note and Your findings and the Overrides lightbox has Requests and New request. A refusal that belongs to the whole lightbox is shown at its head, and one that belongs to a field is shown under that field. Where the committing button is disabled, resting the pointer on it says what is missing. |
| The case behind            | The page is dimmed and cannot be scrolled, selected or typed into for as long as the lightbox is open. What was in view behind the lightbox remains in view, dimmed, yet the story cannot be consulted, hence whatever is to be referred to should be read, or copied, beforehand.                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                    |
| Focus                      | Focus moves to the first field of the lightbox upon it being opened, or to its main button where there is no field, and is kept within it, the Tab key moving between its controls only. Upon being closed, focus returns to the launcher that opened it, wherever that stood, and where it is no longer on the page, to the title of the case. The lightbox is named for a screen reader by its title and its case.                                                                                                                                                                                                                                                                                                                                                                                                                  |
| Closing without committing | Cancel closes the lightbox at once. The cross, the Escape key and a click upon the dimmed page outside the panel close it likewise, save that where anything has been entered, whether text, a choice, a file or a step beyond the first, confirmation is first sought under Discard unsaved changes?.                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                |
| Unsaved input              | Whatever was entered and not committed is discarded upon the lightbox being closed by any of those means, after the question above, and the lightbox starts afresh upon being opened again. The Close lightbox is the exception, as stated under [Close](#close). The case being read again while a lightbox is open, because someone else changed it or the page refreshed itself, does not disturb what has been entered. Where the case has meanwhile been taken by someone else, or closed, the lightbox says so at its head and its main button is disabled.                                                                                                                                                                                                                                                                     |
| Committing                 | Upon the work being committed and accepted, a message in green states as much, the lightbox closes of its own accord and the case is read again, so that the story and the pane reflect the change. The Checklist, Diary, Held payments, Overrides and Regulatory reports lightboxes remain open on their lists, as more than one thing may be done in each, save that one opened on a single record by a link closes.                                                                                                                                                                                                                                                                                                                                                                                                                |
| Double submission          | The committing button is disabled from the moment it is selected until the server has answered. Control and Enter does what the committing button does, from whichever field has the focus.                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                           |
| Refusal                    | Where the server refuses, the lightbox stays open with everything that was typed, such that nothing is lost and the matter can be corrected or abandoned.                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                             |

A refusal is presented in one of two ways. Several lightboxes state the reason given by the server within the lightbox
itself, against the field or item concerned, and these are stated under each below. The remainder present a message in
red, worded by the status of the refusal and not by its reason, as follows:

| Status of the refusal                                | Message                                                 |
|------------------------------------------------------|---------------------------------------------------------|
| 403, the user is not permitted                       | You are not permitted to do that.                       |
| 404, the record is not found or not visible          | That record could not be found.                         |
| 409, a conflict for which the server gives no reason | That record changed. Reload it and try again.           |
| The server could not be reached                      | The server could not be reached. Check your connection. |
| Anything else, including 400                         | The server could not complete the request.              |

Where the server gives a reason of its own with a conflict, as it does for a note, research, a file, a form or a held
payment refused because the case is held by another user, that reason is shown in place of the general wording, for
example The case is locked by another user. A change of the case record itself that is refused for the lock is answered
in the same manner, with The case is locked to another user. The messages are drawn above an open lightbox.

It is not necessary to hold a case to use most lightboxes. The server requires only that nobody else holds it, with the
exception of the Checklist, which only the holder may tick, and of a model override, which is not subject to the lock at
all.

## Taking the case over first

Where a case is held by another user and an action needs it to be yours, selecting the action, or pressing its key,
opens the Take over lightbox first. It states who holds the case, takes a Reason, which is kept in the case journal and
sent to the holder, and Take over makes you the holder at once. Where the action was asked for, it then opens of its own
accord, with no second selection. Taking over needs permission 18, Read Write Case Workflow, and a user without it sees
the action disabled with the holder named in its tooltip.

## What stays in place

Not everything is a lightbox. These are done where they stand.

| What                                                                                                                                  | Why                                                                                                           |
|---------------------------------------------------------------------------------------------------------------------------------------|---------------------------------------------------------------------------------------------------------------|
| Take, Release and Reopen, withdrawing a request for a decision and dismissing an outcome, Refresh, refreshing or fixing the narrative | A single action with nothing to enter, for which a lightbox would add only a question.                        |
| Next case, the sections index, the pane buttons                                                                                       | Navigation.                                                                                                   |
| The way the Journal is looked at: lens, window, filters, pins, columns, lanes and pivot                                               | These are how the journal is viewed, kept in the address or as a saved layout, and are not data of the case.  |
| Viewing and downloading a file, reading a payload                                                                                     | Reading.                                                                                                      |
| Approving or rejecting on the Approvals panel of the Cases list                                                                       | The panel lists; the decision is taken on the case, in the Overrides lightbox, which the Review button opens. |

## Note

The Note tile, or the Note button in the heading of Notes, described as "Write a note on this case. It is kept on the
case timeline and can carry evidence files.", opens the lightbox Add a note, the tab New note of the Note lightbox. Its
second tab, Your findings, is described under [The lightboxes of Your view](#the-lightboxes-of-your-view). It is the
means by which an analyst records what was done and found, and a note, once added, can be neither changed nor removed.

{% comment %}SHOT id=case-lightbox-note
     route=/cases
     steps=open-demo-case, open-decide-tile:Note, fill:Note=Customer confirmed the two card payments by telephone.
     frame=dialog
     state=the Add a note lightbox on the demonstration case C-2, opened from the Note tile and not submitted, with Action reading Choose, Priority carrying the first priority of the workflow, a sentence typed in Note with the count of characters beneath, and Attach files empty, above Cancel and a disabled Add note
     conveys=a note is written in a lightbox over the case, with an action and a priority giving it structure
     alt=The Add a note lightbox with the Action, Priority, Note and Attach files fields, a sentence typed as the note, and the Cancel and Add note buttons{% endcomment %}

![The Add a note lightbox with the Action, Priority, Note and Attach files fields, a sentence typed as the note, and the Cancel and Add note buttons](case-lightbox-note.png)

| Value        | Description                                                                                                                                                                 | Limit and default                                                                                                 |
|--------------|-----------------------------------------------------------------------------------------------------------------------------------------------------------------------------|-------------------------------------------------------------------------------------------------------------------|
| Action       | The [Case Workflow Action](../CreatingCaseWorkflowAction/index.html) the note is recorded under.                                                                            | Required. Reads Choose, with nothing selected, upon opening.                                                      |
| Priority     | The priority of the note.                                                                                                                                                   | Required. The first priority of the Case Workflow upon opening.                                                   |
| Note         | The text of the note, as plain text.                                                                                                                                        | Required. 4,000 characters, which the box will not exceed, with a count beneath in the form 0 of 4000.            |
| Attach files | One or more files to be kept with the note as evidence, listed with their size and a button to remove each, with the reminder Each file is kept with this note as evidence. | Optional.                                                                                                         |
| Cancel       | Closes the lightbox, saving nothing.                                                                                                                                        |                                                                                                                   |
| Add note     | Commits the note.                                                                                                                                                           | Disabled until an Action and a Priority are chosen and the Note is not blank, the pointer naming what is missing. |

Upon Add note the note is saved, then each file is attached to it in turn. Where all succeed the message Note added is
shown, the lightbox closes and the note appears at the head of Notes in the Notes and research story point and in the
Your findings tab. Where a file could not be attached, the note is already saved and the lightbox stays open stating
Note added; 1 of 2 file(s) attached, listing each failed file with the reason, with **Retry**, which attaches the failed
files to the same note without writing it again, and **Done**. Where the Action has a Notification or HTTP Endpoint
configured they are dispatched, and listed in the Messages story point. No user is notified by the note itself.

Each file under a note has View, where its type can be shown in the page (a PNG, JPEG, GIF or WebP image, plain text or
a PDF), and Download. The type shown is the one the server declares, never the name of the file, and a file that cannot
be shown says so. A PDF can also be opened in a new tab.

A refusal keeps the lightbox open with what was typed. The rules applied in the server, and the sanitising of the text,
are described in [Working Case Note](../WorkingCaseNote/index.html), and the limits upon files
in [Working Uploading and Recalling Files](../WorkingUploadingRecallingFiles/index.html). The lightbox requires
permission 1, Read Write Case.

## Research

The Research tile, or the Research button in the heading of Research, described as "Record research findings with topic
and sources. Addresses are stored as written and never opened by Jube.", opens the lightbox Add research. Research
differs from a note in that it records what was found outside the system, and where, such that a reviewer can return to
the same sources.

{% comment %}SHOT id=case-lightbox-research
     route=/cases
     steps=open-demo-case, open-decide-tile:Research, fill:Topic=Adverse media on the account holder
     frame=dialog
     state=the Add research lightbox on the demonstration case C-2, opened from the Research tile and not submitted, with a Topic typed, Findings empty with its count, one empty source under Sources with its title, address and date retrieved, Add source and the statement of the limit of ten, and Attach files
     conveys=research is recorded with the sources it relies upon, each with an address and the date it was retrieved
     alt=The Add research lightbox with a Topic typed, the Findings box, one source with its title, address and retrieved date, the Add source button and the Attach files field{% endcomment %}

![The Add research lightbox with a Topic typed, the Findings box, one source with its title, address and retrieved date, the Add source button and the Attach files field](case-lightbox-research.png)

| Value                       | Description                                                                                                                       | Limit and default                                                                                                                   |
|-----------------------------|-----------------------------------------------------------------------------------------------------------------------------------|-------------------------------------------------------------------------------------------------------------------------------------|
| Topic                       | What you looked into.                                                                                                             | Required. 500 characters.                                                                                                           |
| Findings                    | What you found, in your own words, and how sure you are.                                                                          | Required. 100,000 characters, with a count beneath.                                                                                 |
| Source 1 title              | The title of a source, numbered in the order of the sources.                                                                      | Optional. 300 characters.                                                                                                           |
| Source 1 address (https://) | The address of the source.                                                                                                        | A full http or https address without spaces, of 2,000 characters at most.                                                           |
| Source 1 retrieved          | The date upon which the source was read.                                                                                          | Today upon the source being added.                                                                                                  |
| Remove source 1             | Removes that source.                                                                                                              |                                                                                                                                     |
| Add source                  | Adds a further source. At the limit the lightbox states Up to 50 sources. Addresses are kept as written and never opened by Jube. | Disabled once fifty sources are in place. One empty source is in place upon opening.                                                |
| Attach files                | Files kept with the research, listed with a button to remove each.                                                                | Optional.                                                                                                                           |
| Cancel                      | Closes the lightbox, saving nothing.                                                                                              |                                                                                                                                     |
| Add research                | Commits the research.                                                                                                             | Disabled until a Topic and Findings are typed and every source that is not blank is acceptable, the pointer naming what is missing. |

A source of which both the title and the address are blank is disregarded, so the empty source in place upon opening
need not be removed. A title with no address is marked Give the address, or clear the title, and an address that does
not begin with `http://` or `https://`, or has spaces, credentials or angle brackets, is marked with what is wrong.

Upon Add research the message Research added is shown, the lightbox closes, and the record appears at the head of
Research in the Notes and research story point, where its sources are listed with title, host and retrieved date. Where
a file could not be attached, the research is saved, and the lightbox offers Retry for the files and Done, as for a
note. Nothing is dispatched, no event is written and no user is notified. The rules of the server are tabulated
in [Working Case Research and Dashboard](../WorkingCaseResearchNetworkAndDashboard/index.html). The lightbox requires
permission 1, Read Write Case.

## Overrides

The Overrides tile, described as "Model override requests on this case: see them, decide them, or ask for a new one.",
opens the wide lightbox Model overrides. A model override suppresses, or forces, a rule for a key value, and takes
effect only upon a second person approving it. The tile shows the number of requests you can act on, and the same button
stands in the heading of the Model overrides panel beneath the Journal. The lightbox is also opened directly by an
address carrying `action=overrides` and `ref=` followed by the identifier of a request, which is how the Approvals panel
of the Cases page arrives at it, with that request already expanded.

**Requests** lists every request made from this case with its key and value, its kind, its expiry and its state; where
none has been made it says No model override has been requested from this case. Choosing a request expands it in place.
For a second person who may decide it, the Decision card comes first, with a note and Approve and Reject, as on the
Waiting for you card of the models page, then what will change, with the evidence, the reason and the counts then and
now, and last the trail of decisions already recorded, in the same approval panel that models, lists and dictionaries
use, in which Retract and Resubmit are offered to the person who made the request, with a note and, on resubmission, a
new expiry. A person who may not decide it is shown the sentence saying why, and no card. A decision is recorded, the
list updates and the lightbox stays open.

**New request**, with permission 2, Read Write Suppression, is a sequence of steps shown across the top, being Key,
Models and rules and Confirm where the case key is chosen, and Key, Values, Transactions, Models and rules and Confirm
for any other key. A context strip states the case, and as the steps proceed the key, the value and how widely the value
is carried. At the foot are Back, Next (disabled until the step is complete) and, on the last step, Request model
override. The Confirm step takes Expires, which must be in the future and is set to thirty days hence, and a Reason,
which is drafted from the facts for the analyst to amend. Upon the request being made the lightbox returns to Requests
with the new request expanded, listed as Awaiting approval, and the request also appears in the Model overrides panel
beneath the Journal story point. Nothing changes in the engine until it is approved.

{% comment %}SHOT id=case-lightbox-model-override
     route=/cases
     steps=open-demo-case:ACC-778, open-decide-tile:Overrides, click:New request
     frame=dialog
     state=the Model override lightbox on the demonstration case C-2, opened from the Overrides tile on its first step and not submitted, showing the five steps across its top with Key picked out, the context strip stating C-2 and AccountId ACC-778, and the question What do you want to suppress on with AccountId, marked Case key, and DeviceId listed beneath, above Cancel and a disabled Next
     conveys=the largest of the lightboxes is a sequence of steps with the case kept in view in a strip throughout
     alt=The Model override lightbox on its Key step, with the steps across the top, a strip naming the case and its key value, and the list of keys to suppress on{% endcomment %}

![The Model override lightbox on its Key step, with the steps across the top, a strip naming the case and its key value, and the list of keys to suppress on](case-lightbox-model-override.png)

A refusal is stated in the lightbox in the words of the server. A person who may not decide a request awaiting approval
is told "You cannot approve this request: you made it, you have already approved it, or you do not hold the approval
permission." Approval requires permission 70, Approve Case Suppressions, and Force is offered only to a user with
permission 62, Apply Force Override. Every step, field, limit and refusal is described
in [Working Case Suppression](../WorkingCaseSuppression/index.html). The lightbox is not subject to the lock.

## Status

The Status tile, described as "Change the workflow status or escalate the case. A move is blocked while required
checklist items are open.", opens the lightbox Status, from the tile or from the Status button in the heading of the
status history in Events. The tile states the present status beneath its name.

{% comment %}SHOT id=case-lightbox-status
     route=/cases
     steps=open-demo-case, open-decide-tile:Status
     frame=dialog
     state=the Status lightbox on the demonstration case C-2, opened from the Status tile and not submitted, with a banner stating 1 checklist item still open, naming Second-person review, beside Open checklist and Override with reason, Current status reading Supervisor Review, Escalate stating Moves to Restricted and disabled on account of the checklist, and the five statuses of the workflow under Move to status with Supervisor Review selected, above Cancel and a disabled Save changes
     conveys=a change of status is given a lightbox of its own, which states at its head anything standing in the way of the move
     alt=The Status lightbox with a banner of open checklist items, the current status, an Escalate control and the list of statuses to move to{% endcomment %}

![The Status lightbox with a banner of open checklist items, the current status, an Escalate control and the list of statuses to move to](case-lightbox-status.png)

| Value          | Description                                                                                                                                                                                                                                                                                                                                | Limit and default                                                                                   |
|----------------|--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|-----------------------------------------------------------------------------------------------------|
| Banner         | Where required checklist items are open, the number and the names of up to five of them, with Open checklist, which replaces this lightbox with the Checklist, and for a permitted user Override with reason…, which replaces it with Override the checklist. Where an override has been granted the banner states who granted it and why. | Absent where nothing stands in the way, and on a closed case.                                       |
| Current status | The status of the case.                                                                                                                                                                                                                                                                                                                    |                                                                                                     |
| Escalate       | Moves the case in one step to the status named beneath, as Moves to followed by the status, acting at once without further confirmation. Where there is none, No stronger status to escalate to.                                                                                                                                           | Disabled where there is no stronger status, the case is closed, or the checklist stands in the way. |
| Move to status | The active statuses of the Case Workflow, of which one is selected.                                                                                                                                                                                                                                                                        | The present status is selected upon opening. Disabled on a closed case.                             |
| Cancel         | Closes the lightbox, changing nothing.                                                                                                                                                                                                                                                                                                     |                                                                                                     |
| Rating         | A row of five stars, which sets the rating of the case, as stated in [Working Case Rating](../WorkingCaseRating/index.html). Pressing the chosen star again clears it.                                                                                                                                                                     | The present rating is shown upon opening. Disabled on a closed case.                                |
| Save changes   | Commits the status and the rating selected.                                                                                                                                                                                                                                                                                                | Disabled until a different status or rating is selected, and while the checklist stands in the way. |

Upon the status being changed the message Case updated is shown, the lightbox closes, and the badge in the header, the
line beneath the Status tile and the Checklist, which belongs to the status, follow. The change is recorded in the
Events story point as Status changed, with the status before and after. Where the status entered has a Notification or
HTTP Endpoint configured they are dispatched and listed in the Messages story point.

Where the server refuses the move on account of the checklist, with status 409, the message names the items or reads The
checklist is not complete, so the case cannot move yet., and the checklist is read again. Any other refusal is presented
as the message of its status. The lightbox requires permission 1, Read Write Case, and is described
in [Working Case Status](../WorkingCaseStatus/index.html).

## Checklist

The Checklist tile, described as "Work through the required checklist items for this status. Required items must be done
before the case can move or close.", opens the lightbox Checklist, from the tile or from the Checklist button in the
heading of the checklist history in Events. The tile states the progress beneath its name, and is drawn in red where an
item is overdue.

{% comment %}SHOT id=case-lightbox-checklist
     route=/cases
     steps=open-demo-case, open-decide-tile:Checklist
     frame=dialog
     state=the Checklist lightbox on the demonstration case C-2, which is not held, opened from the Checklist tile, stating Take the case to tick items at its head, with the checklist Supervisor Sign-off beneath and its count of 0 of 1, and its one item, Second-person review, unticked, disabled and carrying a red Overdue by chip
     conveys=the checklist of the status is worked in a lightbox, and only the holder of the case can tick it
     alt=The Checklist lightbox stating that the case must be taken to tick items, above a checklist with its count and one unticked item marked overdue{% endcomment %}

![The Checklist lightbox stating that the case must be taken to tick items, above a checklist with its count and one unticked item marked overdue](case-lightbox-checklist.png)

The lightbox has no committing button. Each checklist of the status is presented under its name with a count in the form
0 of 1, and each item as a tick box with its name, a chip of its service level, and beneath a ticked item Done by
followed by the user and the date. A tick is committed upon the box being selected, and an untick likewise, the box
being disabled for the moment in which it is committed. The lightbox is closed with the cross.

Only the holder of an open case may tick. For anyone else the boxes are disabled and the head of the lightbox states one
of The case is closed, so items cannot be changed., Take the case to tick items. or Held by followed by the user and
Only the holder can tick items. Where no item is showing, No checklist items are showing for this case.

A tick that is refused returns the box to its former state and states the reason of the server beneath the item, in red,
for example the message of the validation condition of the item, or This item could not be ticked. where the server
gives none. Each tick and untick is recorded in the Checklist history of the Events story point, and in the events of
the case as Checklist item ticked or Checklist item unticked. The lightbox requires permission 1, Read Write Case, and
is described in [Working Case Checklists](../WorkingCaseChecklists/index.html).

### Override the checklist

Override the checklist is a lightbox without a tile of its own. It is opened by Override with reason… in the banner of
the Status lightbox or of the Close lightbox, by a user having permission 71, Override Case Checklist Gate, who is not
the holder of the case. It states "Allow this case to move or close once, with checklist items still open. It does not
tick any item, and the holder makes the move." and takes a Reason, required and limited to 1,000 characters, with the
reminder Recorded with your name against the case. and a count. Grant override is disabled until a reason is typed.

Upon the override being granted the message Override granted. The holder can now move or close the case. is shown and
the lightbox closes. A refusal is stated within the lightbox, in red, in the words of the server.
See [Working Case Checklists](../WorkingCaseChecklists/index.html).

## Diary

The Diary tile, described as "Set a reminder to come back to this case on a date.", opens the lightbox Diary. A diary is
the date upon which the case is to be looked at again, and its type decides the lane in which the case is ranked. The
lightbox states the present diary or suspension and asks three things in turn:

| Step    | What is asked                                                                                                                                                                                                                                                             |
|---------|---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| What    | Set or change the diary, Suspend the case, Clear the diary (where one is set) or Resume the case (where suspended).                                                                                                                                                       |
| When    | For a diary, what it is for (Review, Customer response, Regulatory deadline or Payment hold) and when it falls due, entered and shown in UTC. For a suspension, whether it is Suspended open or Suspended closed on the date, and the date. Skipped for Clear and Resume. |
| Confirm | One sentence saying what will happen, for example A diary for Review will fall due on that date, with Back and the one button that does it.                                                                                                                               |

Upon the change being accepted the lightbox closes and the case shows it. On a case that is not open the lightbox says
"Only an open case can carry a diary. A suspended case uses its diary to decide when it reopens."

{% comment %}SHOT id=case-lightbox-diary
     route=/cases
     steps=open-demo-case, open-decide-tile:Diary
     frame=dialog
     state=the Diary lightbox on the demonstration case C-2, opened from the Diary tile and not submitted, stating No diary is set, with What it is for reading Review, Falls due (UTC) empty, and Set diary disabled
     conveys=the diary of a case is set, changed and cleared in a lightbox, the date being in UTC
     alt=The Diary lightbox stating that no diary is set, with the What it is for selection reading Review, an empty Falls due date and time in UTC, and a disabled Set diary button{% endcomment %}

![The Diary lightbox stating that no diary is set, with the What it is for selection reading Review, an empty Falls due date and time in UTC, and a disabled Set diary button](case-lightbox-diary.png)

Setting a diary is recorded in the events of the case as Diary entry and Diary date changed, and clearing it as Diary
cleared, and the Due column and the lane of the case on the Cases page follow at the next ranking. The lightbox requires
permission 1, Read Write Case, and is described in [Working Typed Diaries](../WorkingTypedDiaries/index.html).

## Held payment

The Held payment tile, or the Held payment button of a held transaction in the transaction panel of the journal,
described as "Review payments held by this case and release or reject them.", opens the lightbox Held payments. A
payment is held where the model returned a Response Elevation falling in a range set to Hold, as described
in [Response Elevation Ranges](../../Models/ResponseElevationRanges/index.html), and it is from this lightbox that a
person decides whether the money is to move. The tile is drawn only while at least one payment of the case is in the
Held state, and states their number.

The lightbox is wide, has Close alone in its foot, and where it was opened for one payment, from the transaction panel
or by a link, shows that payment first. It opens with "These payments were held when their response elevation fell in a
hold range. Releasing one calls the payment system, and only an answer of 200 counts as released." and lists every
payment of the case that is, or has been, held, those still Held first and then the most recent first. Each states the
following:

| Part         | Description                                                                                                                                                                                                            |
|--------------|------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| State        | Held, Declined, Released or Refused.                                                                                                                                                                                   |
| Range        | The name of the range, the Elevation returned and the bounds of the range, with the key value of the payment at the right.                                                                                             |
| Held since   | The date and time the payment was held.                                                                                                                                                                                |
| Due by       | For a payment still Held having a deadline, the deadline, which reads Overdue since, in red, once it has passed and should prompt action.                                                                              |
| Release hook | For a payment still Held, the name of the [Release Hook](../../Models/ReleaseHooks/index.html) of the model that would release it, or None handles this payment.                                                       |
| Decision     | For a payment decided, the state, the user and the date, with Reason followed by the reason given.                                                                                                                     |
| Messages     | Each message sent about the payment, with its kind, its outcome and the answer received.                                                                                                                               |
| Release      | Begins the release. It is disabled where no hook handles the payment, the lightbox stating "No approved, active release hook of the model handles this payment, so it cannot be released. Refusing is still possible." |
| Refuse       | Begins the refusal.                                                                                                                                                                                                    |

Release and Refuse are offered only to a user having permission 68, Release Held Payments. Anyone else reads the list
and is told Releasing or refusing a payment needs the release permission.

Release or Refuse replaces the two buttons of that payment with a second step, titled Release this payment or Refuse
this payment, which states the consequence: for a release, "This calls the release hook and moves money. Only an answer
of 200 records the payment as released."; for a refusal, either "This calls the refuse address of the release hook, and
only an answer of 200 records the refusal." or "The refusal is recorded here only; nothing is sent to the payment
system." according to whether the hook has a Refuse URL. It takes a Reason, required and limited to 1,000 characters,
with the reminder Recorded with the decision and sent to the payment system. Back returns to the two buttons, and
Release payment, or Refuse payment in red, is disabled until a reason is typed.

Upon the decision being accepted the message Payment released. or Payment refused. is shown, the payment changes state
in the list with its decision beneath, and the lightbox remains open. The decision is recorded against the transaction
and every call made is listed in the Messages story point as a message of kind Release hook. The server refuses a
decision as follows, the lightbox presenting the message of the status and reading the list again:

| Circumstance                                                         | Status | Reason given by the server                                                                    |
|----------------------------------------------------------------------|--------|-----------------------------------------------------------------------------------------------|
| No reason, or a reason over 1,000 characters, through the API        | 400    | A reason is required. The reason must be 1000 characters or fewer.                            |
| The user does not hold permission 68                                 | 403    |                                                                                               |
| The case or the payment is not found or not visible                  | 404    |                                                                                               |
| The case is held by another user                                     | 409    | The case is locked by another user.                                                           |
| The payment is no longer Held                                        | 409    | The payment is not held, so it cannot be released or refused.                                 |
| No active release hook handles the payment, upon release             | 409    | No approved, active release hook of the model handles this payment, so it cannot be released. |
| The hook was refused, could not be called or answered other than 200 | 502    | The reason for the failure, the payment remaining Held.                                       |

Reading the list requires permission 1, Read Write Case.

## Forms, processes and macros

The Start card holds three tiles, one for each kind of thing that can be started on the case. Each opens a lightbox
whose first field is the choice of which, so that a case with many forms or macros does not fill the pane with them. The
choice is made already where the lightbox was opened from the palette by the name of a form, macro or process, or where
only one is offered.

* **Form.** The tile Form opens a lightbox in which a [Case Workflow Form](../CreatingCaseWorkflowForm/index.html) is
  chosen from a list, and the form is then drawn beneath, titled with its name. The Form button in the heading of Forms
  in the story opens the same lightbox. A form captures structured data, and its submission may send a Notification or
  call an HTTP Endpoint.
* **Process.** With the permission to start processes, the tile Start a process opens a lightbox in which a process
  offered on the case is chosen. A process with a start form shows it to be filled in; otherwise the lightbox says
  "Starting adds this process to the case. No more information is needed." and Start starts it, and the case shows it.
* **Macro.** The tile Run a macro opens a lightbox in which an
  active [Case Workflow Macro](../CreatingCaseWorkflowMacro/index.html) is chosen, with its description, and the
  lightbox says "Running applies this macro to the case. No more information is needed." Run runs it, without a further
  confirmation, and it is confirmed by the Success message of the macro, or by the message Macro ran where the macro has
  none. A run that fails is reported by the Failure message of the macro where it has one. Its Notification and HTTP
  Endpoint are dispatched and listed in the Messages story point. Because Run acts at once, do not select it merely to
  see what a macro does.

{% comment %}SHOT id=case-lightbox-form
     route=/cases
     steps=open-demo-case, open-decide-tile:Form, select:Choose a form=ExampleForm
     frame=dialog
     state=the lightbox of the demonstration form ExampleForm on the demonstration case C-2, opened from the Form tile with ExampleForm chosen and not submitted, headed Form with the choice of form and ExampleForm drawn beneath, showing its one field, Example textbox element, empty, above Cancel and Submit form
     conveys=a form is chosen in a lightbox and then drawn, laid out as its author designed it
     alt=The Form lightbox with ExampleForm chosen, showing its one field, Example textbox element, above the Cancel and Submit form buttons{% endcomment %}

![The Form lightbox with ExampleForm chosen, showing its one field, Example textbox element, above the Cancel and Submit form buttons](case-lightbox-form.png)

The fields of a form are those of its author, empty upon choosing it. As values are entered the form is drawn again by
the server, a moment after the typing pauses, such that fields conditional upon others appear and disappear. Submit form
commits it, whereupon the message Form submitted is shown, the lightbox closes and the submission joins the head of the
Forms story point. Where a value fails the validation of the form the lightbox stays open with the message against the
element concerned, and any other refusal, including that of a case held by another user, is shown in the lightbox.
Opening a form requires permission 1, Read Write Case, and what is stored is described
in [Working Case Form Journal](../WorkingCaseFormJournal/index.html).

## Close

The Close tile, drawn in red at the foot of the pane and described as "Close the case for everyone and remove it from
the queue. It can be reopened.", opens the lightbox Close, with the case beneath its title, which reads "The case closes
for everyone and leaves the queue. You can reopen it afterwards."

{% comment %}SHOT id=case-lightbox-close
     route=/cases
     steps=open-demo-case, open-decide-tile:Close
     frame=dialog
     state=the Close lightbox on the demonstration case C-2, opened from the Close tile and not confirmed, titled Close with C-2 beneath, with Reason for closing reading No reason, an empty Note (optional), a banner stating 1 checklist item still open, naming Second-person review, with Open checklist and Override with reason, and Cancel beside a disabled Close case
     conveys=closing a case asks for a reason and is withheld while the checklist of the status is incomplete
     alt=The Close lightbox with the Reason for closing selection, an optional note, a banner of open checklist items, and the Cancel and Close case buttons{% endcomment %}

![The Close lightbox with the Reason for closing selection, an optional note, a banner of open checklist items, and the Cancel and Close case buttons](case-lightbox-close.png)

| Value              | Description                                                                                                                                                                                                                                                 | Limit and default                                                        |
|--------------------|-------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|--------------------------------------------------------------------------|
| Reason for closing | One of No reason, False positive: known customer activity, False positive: rule too broad, Duplicate of another case, Insufficient evidence, Suspicion confirmed and reported, Fraud confirmed, loss prevented, Customer contacted and explained, or Other. | No reason.                                                               |
| Note (optional)    | A note upon the closing.                                                                                                                                                                                                                                    | 1,000 characters, which the box will not exceed.                         |
| Banner             | Where required checklist items are open, their number and names with Open checklist and, for a permitted user, Override with reason…, as in the Status lightbox.                                                                                            | Absent where nothing stands in the way.                                  |
| Cancel             | Dismisses the lightbox, as do the cross, the Escape key and a click outside it, after the question about unsaved changes where a reason or note has been entered.                                                                                           |                                                                          |
| Close case         | Closes the case.                                                                                                                                                                                                                                            | Disabled while required checklist items are open and no override stands. |

Unlike the other lightboxes, the Close lightbox keeps what was chosen and typed should it be dismissed and opened again,
for as long as the case page remains open. Accepting a triage recommendation, in the Triage recommendation lightbox,
opens this lightbox on an open case with the Note carrying the recommendation where the Note was empty.

Upon Close case the message Case updated is shown, the Closed badge appears in the header, the Close tile gives way to
Reopen, and a Closed event is recorded. Where the server refuses the close on account of the checklist, the lightbox
stays open with the message of the server. Any other refusal is presented as the message of its status. Reopen, on a
closed case, has no lightbox and acts at once, and is the tile that stands in the place of Close, being confirmed by
Case updated. Both require permission 1, Read Write Case, and are described
in [Working Closed, Diary Date and Suspend](../WorkingClosedDiarySuspend/index.html).

## A worked example

This is how deciding a case works, told slowly on the demonstration case C-2, on AccountId ACC-778 in the status
Supervisor Review. Think of the page as two halves: the **story** in the middle, which you read, and **Decide** on the
right, whose tiles open the lightboxes in which you change things. The story carries the same buttons in the headings of
its blocks, so that you can act where you are reading. Read first, then act.

**1. Open the case.** From Cases, search ACC-778 and select Open case. *What you see:* the story on one side and Decide
on the other, with Not held at the head of Decide. *What it means:* nobody is working this case.

**2. Take it.** Select **Take** at the head of Decide. *What you see:* Held by you. *What it means:* the case is locked
to you. Others can read it and cannot change it.

**3. Look at Next steps.** Read the first card. *What you see:* a tile for each process step waiting for you, or
"Nothing is waiting for you on this case". *What it means:* this is your to do list for the case. Do a step by choosing
its tile.

**4. Write what you found.** In Record, select **Note**, choose an Action and a Priority, type what the customer said,
attach a screenshot if you have one, and select **Add note**. *What you see:* the message Note added, and the note at
the head of Notes and research. *What it means:* it is now part of the permanent record of the account. Select View
under the file to look at it.

**5. Record your research.** In Record, select **Research**, give a topic, what you found, and two sources with their
web addresses, and select **Add research**. *What you see:* the research in Notes and research with its sources. *What
it means:* a reviewer can go back to the same pages you read. Jube stores the addresses and never opens them.

**6. Mark the finding.** In Your view, select **Your findings**, which opens the second tab of the Note lightbox, and
select **Mark as finding** on your note. *What you see:* the count beneath the Your findings tile goes up. *What it
means:* you are saying you checked this fact.

**7. Start a process if one is needed.** In Start, select **Start a process**, choose the process in the lightbox and
select **Start**. *What you see:* the case shows the process, and a Next step tile appears when it waits for you. *What
it means:* the process now chases the work for you.

**8. Silence a rule only if you must.** In Decide, select **Overrides**, then New request, and follow the steps. *What
you see:* your request listed as Awaiting approval. *What it means:* nothing has changed yet. A second person has to
agree.

**9. The second person approves.** Another user with permission 70, `Reviewer` on the demonstration data, opens the
case, selects **Overrides**, expands the request and selects **Approve**. While there, the second person also selects
**Note** under Record and adds a note of their own. *What you see:* the request marked approved in the same lightbox.
*What it means:* the rule is now silenced for that value until the expiry.

**10. Set yourself a reminder.** In Record, select **Diary**, choose Set or change the diary, then Review and a date,
and confirm. *What you see:* the Due column of the case follows at the next ranking. *What it means:* the case comes
back to you on that date.

**11. Move it on.** First finish what Next steps still shows, such as the step of the process started in step 7: choose
its tile, do what it asks and select **Done**, because an open step refuses the move as an open checklist item does.
Finishing a step of a process gives the case back, so if the head of Decide reads Not held, select **Take** again. Then
in Decide, select **Checklist** and tick the items of the status. Then select **Status**, choose the status to move to,
and **Save changes**. *What you see:* the badge in the header changes. Until the required items are ticked, the move is
refused. On this case the item Second-person review is accepted only when the holder of the case and one other person
have each added a note, otherwise the item stays unticked and says so; the note added in step 9 is what satisfies it.

**12. Close it.** The status moved to in step 11 has a checklist of its own, so open **Checklist** and tick its items
first, as the close is refused while a required one is open. Then at the end of Decide select **Close**, choose a reason
such as Customer contacted and explained, and select **Close case**. *What you see:* on the demonstration Case Workflow
closing is held for review, so a notice says that closing this case is waiting for review and nothing has changed yet.
`Reviewer` opens the case, chooses the tile of **Next steps** and selects **Approve**. Then Closed shows in the header,
and Reopen in place of Close. Where the Case Workflow has no process deciding a close, this happens at once. *What it
means:* the case leaves the queue for everyone and can be reopened.

**13. Next case.** In the header, select **Next case**. *What you see:* the next free case of your queue, already locked
to you. Before the case was closed the button was disabled, because the queue would only have handed you the same case
again.

Every one of those steps can be read back in the Events story point of the case.

## Permissions and security

The Decide pane and its lightboxes are part of the case page, and require permission 1, Read Write Case. The further
permissions are as follows:

| Permission                            | What it changes                                                                                                            |
|---------------------------------------|----------------------------------------------------------------------------------------------------------------------------|
| 2, Read Write Suppression             | The Model override tile is drawn. Without it the tile is absent.                                                           |
| 62, Apply Force Override              | Force is offered as a Kind in the Model override lightbox.                                                                 |
| 70, Approve Case Suppressions         | A model override request made by another may be approved or rejected in the Model override request lightbox.               |
| 68, Release Held Payments             | Release and Refuse are offered in the Held payments lightbox. Without it the list is read only and the server answers 403. |
| 71, Override Case Checklist Gate      | Override with reason… is offered in the banner of the Status lightbox and of the Close lightbox, other than to the holder. |
| 75, 76 and 77, the report permissions | The Regulatory reports tile is drawn.                                                                                      |
| 18, Read Write Case Workflow          | The Legal hold and Entity rating tiles are drawn, and Take over is offered.                                                |

A tile or launcher that is withheld by the page is refused by the server also, a request made without the permission
being answered with status 403. Beyond the permissions, every lightbox acts only upon a case that is visible to the
user, which is to say that a role of the user is granted the Case Workflow and the status the case is in, as described
in [Case Management Security Policy](../SecurityPolicy/index.html).
