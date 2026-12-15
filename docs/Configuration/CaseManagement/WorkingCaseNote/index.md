---
layout: default
title: Working Case Note
nav_order: 20
parent: Case Management
grand_parent: Configuration
---

# Working Case Note

The ability to add notes to a case is intrinsic to the functioning of most case management tools, and crucial for audit.

Notes roll up to the Case Key Value combination and are therefore available across all historic case records.

The presentation of data by Case Key and Case Key Value is of profound importance to ensure that a true history is
maintained and evidential, rather than on a Case Id (as a case may cycle a number of times over the life of a Case Key
and Case Key Value, thus having several Case Id).

## Where it lives

Navigate to a case record from the Cases page, as described
in [Navigating Case Record](../WorkingNavigatingCaseRecord/index.html). Notes are read in the section of the case page
titled Notes and research, which is divided into Notes and Research, each with a count. Where nothing has been recorded,
the section states that nothing is recorded on this key yet.

In keeping with the story of the case page being read only, a note is not added in the section. It is added from the
Note tile of the Decide pane, which opens a lightbox titled Add a note.

{% comment %}SHOT id=case-management-working-case-note-section
     route=/cases
     steps=open-demo-case, click:Hide the sections, click:Hide the decide panel, open-section:Notes and research
     frame=section:Notes and research
     state=the Notes and research section of a case having several analyst notes of which one is marked as a finding and one carries two files, and one research record with sources
     conveys=notes, files and research on a key are read in one section, each stating who wrote it and when
     alt=The Notes and research section listing notes with their author, date, action and priority, a note marked as a finding, a note with attached files, and a research record with its sources{% endcomment %}

![The Notes and research section listing notes with their author, date, action and priority, a note marked as a finding, a note with attached files, and a research record with its sources](case-management-working-case-note-section.png)

## Behaviour

Case Notes are displayed from newest to oldest, by their creation. Each note shows the text of the note, any files
attached to it, and a line stating who wrote it (Analyst, System or AskJooby), whether it is a Finding, the user, the
date and time, the Action and the Priority.

To assure a reliable audit, it is not possible to update or delete a Case Note. Upon an error being made, a new Case
Note must be created annotating a correction to a previous entry. It is of course possible for a note to be deleted at
the database level, but this is STRONGLY discouraged as it compromises audit integrity of the case management system.

Upon a note being added, where the Cases Workflow Action selected has Notification or HTTP Endpoint configured, they are
dispatched, and are thereafter listed in the Messages section of the case page.

## Fields

The Add a note lightbox takes the following:

| Value        | Description                                                                                                                                                                                                                                                                            | Example      |
|--------------|----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|--------------|
| Action       | As created in [Cases Workflow Action](../CreatingCaseWorkflowAction/index.html). Actions provide for an element of structure in otherwise unstructured data while also providing automation capability via the Notification and HTTP Endpoint functionality. An Action must be chosen. | Request KYC  |
| Priority     | The allocated priority for the note. Priority provides for an element of structure in otherwise unstructured, free text, data for the purpose of reporting. The first priority of the workflow is selected upon the lightbox being opened.                                             | High         |
| Note         | A free text note or memo, of up to 4,000 characters, with a count of the characters used shown beneath.                                                                                                                                                                                | Ask for kyc. |
| Attach files | Optionally, one or more files to be kept with the note as evidence. See [Working Uploading and Recalling Files](../WorkingUploadingRecallingFiles/index.html).                                                                                                                         |              |

## Validation

Add note is not available until an Action has been chosen, a Priority is selected and the Note has been typed. The
server further requires that the Action belongs to the Case Workflow of the case, and refuses a note on a case that is
locked to another user. Through the API a note may be up to 100,000 characters in length.

Where files were chosen, the note is saved first and each file is then attached to it. If a file cannot be attached the
note stays, and a message states how many files could not be attached.

Upon the lightbox being opened, Action reads Choose and nothing is selected, Priority carries the first priority of the
Case Workflow, and the Note is empty with the count beneath it reading 0 of 4000. The Note will not accept more than
4,000 characters. Add note saves the note, shows the message Note added, closes the lightbox and adds the note to the
head of the Notes and research section, whereas Cancel closes the lightbox and saves nothing. Where a file could not be
attached the message reads, for example, Note added, but 1 file(s) could not be attached.

The refusals of the server, each shown as a message on the page, are as follows:

| Circumstance                                               | Message                                                      |
|------------------------------------------------------------|--------------------------------------------------------------|
| Marking a note as a finding on a case held by another user | The case is locked by another user.                          |
| The case does not exist, or is not visible                 | The case was not found or is not visible.                    |
| The Action is not one of the Case Workflow                 | The case workflow action was not found.                      |
| No note is given, through the API                          | A note is required.                                          |
| No Action, or no Priority, is given, through the API       | A valid action is required, or A valid priority is required. |
| The note is over 100,000 characters, through the API       | A note must be 100000 characters or fewer.                   |

It is not necessary to hold the case to add a note, only that nobody else holds it.

By way of illustration, the demonstration case on ACC-441 carries four notes, the most recent recording that the card
was present in London forty minutes after a purchase in Cairo and that the matter was escalated for supervisor review.
As notes roll up to the Case Key Value, those same four notes are read on every case, past and future, raised on
ACC-441.

## Note Formatting and Sanitising

The Add a note lightbox takes plain text, and the case page shows a note as plain text, but a note arriving through the
API may still carry HTML, as may notes stored by version 1, which was written in a rich text editor. Before a note is
stored, and again when it is read back, the HTML is rebuilt from an allow-list, and a note is never returned to a
browser as it was typed. The rules are:

| Part of the note   | What is kept                                                                                                                                                                                      | What happens to the rest                                                                                         |
|--------------------|---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|------------------------------------------------------------------------------------------------------------------|
| Tags               | Paragraphs, line breaks, headings (h1 to h6), bold, italic, underline, strike, sub and superscript, lists, tables, block quotes, preformatted text and code, rules, spans, divs, links and images | Any other tag (script, iframe, style, form and so on) is dropped, its text stays as plain text                   |
| Attributes         | Only the attributes each allowed tag needs: link target, image source, size, span counts, and a limited style                                                                                     | Event handlers such as onclick, and every other attribute, are removed                                           |
| Style              | Colour, background colour, font, size, weight, alignment, width, height, border, padding and margin                                                                                               | A style value that could carry a URL, an expression or a CSS escape is removed                                   |
| Links              | http, https, mailto, or a path within the application                                                                                                                                             | Anything else, including script URLs, is removed                                                                 |
| Images             | An inline image (png, jpeg, gif or webp), an https URL, or a file in the application's own image folders                                                                                          | A path to any other page of the application is refused, so a stored note cannot make a reader's browser call one |
| Stray brackets     | Shown as text (a lone less-than or greater-than sign is encoded)                                                                                                                                  | -                                                                                                                |
| Control characters | Tab and line breaks                                                                                                                                                                               | Removed, including the NUL character                                                                             |

Text that only looks like markup, such as `<script>alert(1)</script>` typed as a note, is therefore stored and shown as
inert text, not executed. Keeping in mind that a Case Note cannot be updated or deleted, the sanitising applies when the
note is added and again on every read.

## Source, findings, attachments and the AskJooby narrative

A note states who wrote it, being an analyst, the system or AskJooby, and an analyst can mark their own note as a
finding. This is done from the Your findings tile of the Decide pane, under Your view, which opens the Note lightbox on
its second tab, Your findings, listing the notes written by the user on the key, each with Mark as finding or Clear
finding. The Note launcher opens the same lightbox on its first tab, New note, and the tabs are moved between without
losing what has been typed. It is the only change that a note allows.

The Your findings tile is always drawn, its state line stating the number of those notes presently marked as findings,
and the tab states You have written no notes on this case yet where there are none. Each note is shown by its first two
lines. Mark as finding acts at once, with no message and with the lightbox left open, the button turning to Clear
finding and the note gaining the word Finding in its line in the Notes and research section. A finding is the means by
which an analyst states that a note is a conclusion and not merely a record of something done, and it is read by the
ranking of the case as evidence, under the trigger Analyst finding. The notes of other users cannot be marked, and are
not listed in the tab.

Files are attached to a note, in the same lightbox, rather than to the case, and a file uploaded by version 1 directly
to the case is found under a note titled `Migrated Document`.

Where a Case Workflow has Enable Narrative on, a background job also keeps a read only AskJooby narrative of the case up
to date as the facts change. The narrative is presented as a card at the head of the case, above the processes and the
Decide actions and not among the notes, stating its version, when it was written, the run it came from and whether it
was written by Ask Jooby, with the earlier versions available beneath it. It cannot be edited, and a new version is
written only when the facts of the case have changed since the last, the facts being the status of the case, the
transactions of the key and the latest of them, the activations, and the notes and findings written by analysts; the
notes written by Ask Jooby itself never cause a new version.

The narrative is written for someone outside the institution, in plain prose and in the order of time, describing
behaviour and leaving out scores, bands, probabilities, rule names, model names and the internal terms of the system,
and what could not be found is said in one sentence inside the text and not as a comment on the work. The text is
checked before it is saved. Where the reply carries a greeting, a comment on the work, a note to the reader, headings,
bullet points or too many words it is refused and Ask Jooby is asked again once, being told what was wrong, and where
the second reply is refused too nothing is written and the case is tried again at the next cycle. As for the length, Ask
Jooby is asked for under 350 words and a reply that runs a little over is still accepted, the allowance being the Ask
Jooby setting `AskJoobyNarrativeLengthSlippage`, which is 0.2 by default and so accepts up to 420 words; a tenant may
set it between 0, which enforces the 350 exactly, and 1
(see [Ask Jooby settings](../../../AskJooby/Administering/Settings.html)). The allowance exists because a second run
costs as much as the first, and a narrative lost for the sake of a few words is a poor exchange. Formatting such as bold
and rules is removed from an acceptable reply before it is stored. Where Ask Jooby is not on, or has no model configured
on the node, the whole cycle is stepped over without asking anything.

Where a case has no narrative the page says why. The Notes and research section says that the narrative is off for the
Case Workflow, or that narratives are written for open cases only and the case has closed, and the head of the case says
that one will be written on the next cycle, about hourly. A narrative that was entered by the system, such as those of
the demonstration data, is labelled Demonstration text and its note states that it was not written by a model, and the
first cycle of Ask Jooby writes the next version above it. A narrative is likewise not written from a run any part of
which failed, as when the model provider limits the rate, since such an answer does not rest on the facts of the case;
the case is narrated on a later cycle.

### Approving and fixing a narrative

Until an analyst has looked at a narrative it is only a draft, and the card says Not yet approved. An analyst with the
case permission approves it with Approve and fix, which records who fixed it and when, and puts a Fixed by badge on the
card. Only one version of a case is fixed at a time, so fixing another version, which is offered against each earlier
version, replaces the first. While a narrative is fixed the background job steps over the case before it looks at the
facts, so no new version is written however much the case changes, and the report uses the fixed version. Unfix returns
the case to the job, which writes a new version at its next cycle if the facts have changed. A fixed narrative is
therefore the wording the analyst stood behind, and it is not replaced behind their back.

Fixing, unfixing and asking for a refresh are each recorded as an event on the case, shown in its history as Narrative
approved and fixed, Narrative unfixed and Narrative refresh requested. They are for a person: an agent cannot approve a
narrative. No Ask Jooby tool fixes, unfixes or refreshes a narrative, and the service refuses an agent that tries, so
asked to, Ask Jooby says that it is done on the case page. A case locked to someone else cannot have its narrative fixed
or refreshed by anyone but the holder.

### The narrative at the top of the case

The narrative is the first thing in the story of the case, above the processes and the Decide actions, and it is shown
there only, as the whole card: the fixed narrative where there is one and otherwise the latest, with its version, when
it was written, the run it came from, whether it has been approved, Refresh narrative now, the approving and fixing
actions, its files and the earlier versions beneath it. The notes do not show narratives at all, so the narrative of an
earlier case on the same key is read on the page of that case. Where the Case Workflow has narrative off, or the case
closed before one was written, nothing is shown at the head of the case, and where Ask Jooby is not on the narrative is
simply not written and nothing is said about it. Where narrative is on and none has been written yet the head of the
case says so in one line, with Refresh narrative now beside it. The peek in the Cases list shows the first lines of the
same narrative with a Fixed badge when it is fixed.

### Refresh narrative now

Refresh narrative now, on the card, asks for a new narrative for this one case without waiting for the hourly cycle. It
is offered only to someone with the case permission, only for an open case, and only where Ask Jooby is on and a
narrative user is configured. The request is queued and the page checks for the new version for a minute, showing it as
soon as it is written. Unlike the job, a refresh writes a new version even when the facts have not changed, so the
previous version stays in the earlier versions. It is refused with a message where the narrative is fixed, which has to
be unfixed first, or where a refresh of the case is already queued.

{% comment %}SHOT id=case-management-case-narrative
     route=/cases/1423
     steps=wait-for:AskJooby narrative
     frame=section:AskJooby narrative
     state=the head of a demonstration case with the AskJooby narrative card, labelled Ask Jooby, stating its version and when it was written, with the plain prose of the narrative beneath, the sentence that it cannot be edited and an Earlier versions line
     conveys=the narrative is the first thing on the case, it says who wrote it and when, and the earlier versions stay beneath it
     alt=The head of a case with the AskJooby narrative card showing its version, the Ask Jooby label, the narrative text and an Earlier versions line{% endcomment %}

![The head of a case with the AskJooby narrative card showing its version, the Ask Jooby label, the narrative text and an Earlier versions line](case-management-case-narrative.png)

### Seeing a narrative in the demonstration data

Most narratives in the demonstration data are demonstration text, made from a template and labelled as not written by a
model. Nine are written by a model. Each is on the open case of its account, found on the Cases page by the account
stated:

| Account   | State                           | Worth reading for                                                                                             |
|-----------|---------------------------------|---------------------------------------------------------------------------------------------------------------|
| ACC-S0024 | Approved and fixed by Reviewer  | The Fixed by badge, and a year of cases on one account told in order.                                         |
| ACC-S0087 | Not yet approved, case unlocked | Trying Approve and fix for oneself.                                                                           |
| ACC-S0019 | Not yet approved, case locked   | A narrative beside a triage recommendation on the same case.                                                  |
| ACC-S0047 | Not yet approved, case locked   | How it says what it does not know: no holder named, only coordinates for a place, one note it could not read. |
| ACC-S0017 | Not yet approved, case locked   | A long history, 59 transactions and 29 alerts, reduced to plain prose. Also has a recommendation.             |
| ACC-S0066 | Not yet approved, case locked   | A closing paragraph listing what could not be found. Also has a recommendation.                               |
| ACC-S0053 | Not yet approved, case locked   | An account with payments out and nothing coming in.                                                           |
| ACC-S0081 | Not yet approved, case locked   | A narrative that disagrees with the note on the case, and says so.                                            |
| ACC-S0003 | Not yet approved, case locked   | Version 3, the case already having two versions of the demonstration text.                                    |

To read one, proceed as follows:

1. On the Cases page find the open case on the account. Each account has closed cases too; only the open one carries the
   narrative.
2. In Notes and research the card at the head is labelled Ask Jooby. It runs to between 340 and 400 words in plain
   prose, saying what was paid, when, what the institution did and what the record does not hold.
3. Select Earlier versions to see the demonstration text it replaced. Comparing the two shows what the job does when it
   writes: the earlier version is kept, never overwritten.

The following may then be tried:

* **Approve one.** Signed in as Reviewer, open the case on ACC-S0087 and select Approve and fix. The card gains a Fixed
  by badge and the history of the case gains Narrative approved and fixed, as the case on ACC-S0024 already shows.
* **Meet the lock.** Try the same on ACC-S0019. The case is locked by another user of the demonstration data, so the
  attempt is refused with the message that the case is locked by another user, which is the lock doing its work.

Keeping in mind that the text is the model's own, each narrative names the calendar dates of the day it was written,
which on another installation will differ from the dates shown around it, and one or two carry a slip of grammar or a
count that does not quite add up. That is accepted for training data, and is a fair reason for the approval step to
exist.

## Research

Research is a separate record, not a kind of note. Notes and research is a single section of the case page having two
subsections, and Research is its own tile in the Decide pane, opening a lightbox titled Add research which takes a
Topic, the Findings, the Sources they rely on (a title, an http or https address and a date retrieved for each, ten at
most) and files. The addresses are kept as written and are never opened by Jube.

The Topic is limited to 500 characters, the Findings to 100,000 with a count beneath, and the title of a source to 300.
Add research is not available until a Topic and the Findings have been typed and every source given is acceptable, an
address that is not a full http or https address without spaces being marked with Enter a full http or https address
with no spaces. Add source is disabled once fifty sources are in place, when the lightbox states Up to 50 sources.
Addresses are kept as written and never opened by Jube, and each source has a control to remove it. Upon being saved the
message Research added is shown and the record joins the Research subsection, with its sources listed under Sources,
each stating the date it was retrieved.

## Permissions and security

Reading and adding notes and research requires permission 1, Read Write Case. A note can be added only to a case that is
visible to the roles of the user and whoever holds it, because a note and a research item are annotations that the lock
does not gate and the author is recorded on each; marking a note as a finding stays with the holder because it prompts
the risk of the case to be assessed again. A note whose Action is not granted to the roles of the user is not shown.
