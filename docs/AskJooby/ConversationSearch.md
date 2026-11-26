---
layout: default
title: Searching Ask Jooby Conversations
nav_order: 29
parent: Ask Jooby
---

# Searching Ask Jooby conversations: finding and reading what was asked across the tenant

A user of Ask Jooby sees their own conversations, in the list beside the chat. Nobody else sees them there, which is right for a history but leaves no way to answer the questions an administrator, an auditor or a model risk reviewer is asked: what has been asked of Ask Jooby in this organisation, by whom, and what was it told. The conversation search answers them. It lists every conversation held with Ask Jooby in a tenant, whoever started it, finds conversations by the words used in them, and opens any one of them to be read from beginning to end.

Reading is all it does. A conversation cannot be continued, changed, deleted or restored from the search, and nothing in it is sent to a model.

## Where it is and who may use it

Navigate to Administration, then Ask Jooby, then the card named Ask Jooby conversations, which sits between Ask Jooby settings and Ask Jooby runs. The list is at `/administration/ask-jooby/conversations`.

One permission governs it, granted to the Administrator role by the migration that created it.

| Permission | Name | What it allows |
|---|---|---|
| 91 | Read Ask Jooby Conversations | Searching the conversations of the tenant, opening any of them and downloading its transcript. |

The permission to use Ask Jooby, 65, does not include it, and neither do the permissions of the runs monitor, 89 and 90. A user without permission 91 is refused by the server on every request, not merely kept from the page.

A user of an ordinary tenant searches the conversations of that tenant only, and a conversation of another tenant is reported as not existing. A user of the landlord tenant holds every permission, this one included, searches every tenant, is shown the name of the tenant on each row, and may narrow the list to one tenant by its number.

{% comment %}SHOT id=ask-jooby-conversations-list
     route=/administration/ask-jooby/conversations
     steps=none
     frame=page
     state=the Ask Jooby conversations page showing the filters and the list of conversations with their user, what started them, messages, turns and marks
     conveys=every conversation of the tenant is listed newest first with who it belongs to and what started it, and is narrowed by the filters above
     alt=The Ask Jooby conversations page with a row of filters above a list of conversations showing user, origin, messages, turns and marks{% endcomment %}

![The Ask Jooby conversations page with a row of filters above a list of conversations showing user, origin, messages, turns and marks](ask-jooby-conversations-list.png)

## What is listed

Each row is one conversation, newest first, twenty five to a page, with **Older** and **Newer** to move between pages.

| Column | Meaning |
|---|---|
| Started | When the conversation began, and the identity it belongs to: the user who started it, or AskJooby when a job started it. A landlord is also shown the tenant. |
| Conversation | The title, which opens the conversation, and beneath it a short piece of the conversation: the start of the first question, or, when words were searched for, the words around the first match with each match marked. |
| Started by | What started the conversation, as set out below. |
| Last activity | When the conversation last had a message. |
| Messages | How many questions and answers were exchanged. |
| Turns | How many turns were run. |
| Marks | Deleted, when its owner deleted it. Not what was asked, when its owner marked an answer so. Guard refusal, when a guard refused something in it. |

## What started a conversation

Most conversations are started by a person typing into the Ask Jooby window. Some are started by the platform itself, running as a user that was named in its configuration: the case narrative job, the case triage job and an agent step of a process each open a conversation in which to ask their question. Every conversation records which of these started it. A conversation that a job started belongs to the identity AskJooby, not to the user the job ran as: AskJooby is what is shown as its user in the list, on the conversation and in the audit log, and the user the job ran as is shown beneath it as Run as.

| Started by | What it is |
|---|---|
| A person | A conversation begun in the Ask Jooby window or the Ask Jooby panel. |
| Case narrative | The conversation in which the narrative of a case was written, as described in [Working a Case Note](../Configuration/CaseManagement/WorkingCaseNote/index.html). |
| Case triage | The conversation in which a recommendation for a case was asked for. |
| Process step | The conversation of an agent step of a process, as described in [Processes](../Process/index.html). |

Only conversations started by a person are listed in the history of a user. The others were previously listed in the history of the user the job ran as, usually the Administrator, where they crowded out that person's own conversations and could be deleted by mistake. They are now found here, by setting **Started by**, and nowhere else. A conversation started for a case links to that case when it is opened, and one started by a process step links to its process instance.

Conversations from before this was recorded were assigned what started them when the platform was upgraded: those a case narrative points to as case narrative, those a triage recommendation points to as case triage, those whose turns record a process instance as process step, and the rest as started by a person.

## The filters

The filters narrow the list and are applied together when **Apply** is chosen. **Clear** removes them all.

| Filter | Effect |
|---|---|
| Words in the title or the conversation | Conversations where every word given was used in the title or in a question or an answer. The last word matches as a beginning, so `veloc` finds velocity. Words are matched as English words, so `counting` finds count and counted. Punctuation is ignored, and up to eight words of up to forty characters are used. |
| User | Conversations a person started under exactly that user name, in any letter case. Entering `AskJooby` gives every conversation a job started, and the name of the user a job ran as does not find them. |
| Started by | One of the four origins above. |
| Kept or deleted | Kept, which is how the page opens, deleted, or both. |
| Tenant number | For a landlord only, the conversations of one tenant. |
| From and To | Conversations that began in the period. |
| Marked not what was asked | Conversations in which the owner marked an answer as not what was asked. |
| Refused by a guard | Conversations in which a guard refused an input, a tool result or a reply. |

## Deleted conversations

When a user deletes a conversation it disappears from their history, and it is not removed from the database: it is marked as deleted, with who deleted it and when. The search finds such conversations when **Kept or deleted** is set to Deleted or to Both, shows the Deleted mark on the row, and opens them like any other, with a notice of who deleted the conversation and when. A user therefore cannot put a conversation beyond review by deleting it. A conversation is removed for good only by retention or by erasure, as described in [Retention](../Concepts/Retention/index.html).

## Reading a conversation

Opening a row shows the conversation in place of the list, with the path above it to return, and the address of the page then names the conversation so that it can be bookmarked or sent to a colleague who holds the permission.

Above the transcript are the user, what started the conversation with a link to its case or process instance where there is one, when it began and last had a message, and the number of messages and turns. The transcript is every question and answer, oldest first, with the time of each. The text is shown exactly as it was written, as plain text, so an answer that was presented in the chat with headings and tables is seen here with its Markdown marks. **Show the working** adds the steps Ask Jooby recorded between a question and its answer: the searches, the specialists it sent out, its plan, the validation and any revision. **Download chat transcript** downloads the questions and answers as a Markdown file.

{% comment %}SHOT id=ask-jooby-conversations-record
     route=/administration/ask-jooby/conversations
     steps=open-first-row
     frame=page
     state=one conversation opened from the conversation search, showing the user, what started it, the dates and counts above the transcript of questions and answers
     conveys=a conversation is read from beginning to end as plain text with its owner and origin above it, and cannot be changed
     alt=A conversation opened from the conversation search with its user, origin, dates and counts above a transcript of questions and answers{% endcomment %}

![A conversation opened from the conversation search with its user, origin, dates and counts above a transcript of questions and answers](ask-jooby-conversations-record.png)

What each turn of the conversation did on the way to its answer, the tools it called and what it cost, is the business of [The Ask Jooby runs monitor](RunMonitor.html), which is filtered by the same user.

## What is recorded when a conversation is read

Listing and searching return a short excerpt of each conversation and are not recorded. Opening a conversation, and downloading its transcript, each write a line to the audit log, naming the person who read it, the conversation, its tenant, the user it belongs to and whether it had been deleted:

```
area=AskJoobyConversationSearch op=Get actor=jane tenant=1 entityId=4312 entityTenant=1 owner=sam runAs=- deleted=False
```

The person whose conversation was read is not notified.

## The history of a user

The list of conversations beside the chat changed at the same time, so that it remains usable by somebody with tens of thousands of conversations.

It is fetched fifty conversations at a time, most recently active first. On reaching the foot of the list the next fifty are fetched and added beneath, and so on to the end; **Older conversations** at the foot does the same thing when chosen. The position in the list is kept by the server as a cursor of the last conversation shown, not as a page number, so a conversation that becomes active while the list is being scrolled is neither repeated nor skipped. When a conversation is started, renamed, continued or deleted, the list returns to its first page, where the conversation that changed now is.

**Search conversations** is answered by the server over all of the user's conversations, not only those already fetched. It finds the words typed in the title or in anything said in the conversation, by the same rules as the first filter above, a short pause after typing stops, and its results are fetched fifty at a time in the same way.

## The requests behind the page

| Request | Returns | Permission |
|---|---|---|
| `POST /api/AskJoobyConversationSearch` | A page of conversations. The body takes `text`, `user`, `origin`, `state`, `tenantRegistryId`, `from`, `to`, `flagged`, `guardRejected`, `afterId` and `pageSize`, the last being at most 100. | 91 |
| `GET /api/AskJoobyConversationSearch/{id}` | One conversation: its row and everything said and done in it. Written to the audit log. | 91 |
| `GET /api/AskJoobyConversationSearch/{id}/Transcript` | The questions and answers as a Markdown file. Written to the audit log. | 91 |
| `GET /api/AskJoobyConversation` | A page of the caller's own conversations started by a person. Takes `search`, `take`, at most 100, and `cursor`, which is the `nextCursor` of the page before and nothing else. | 65 |

A value that is not recognised, such as an origin that does not exist, a period that ends before it begins or a cursor the list did not give out, is refused with status 400, whose body names the member at fault (`Text`, `User`, `To`, `Origin` or `State`) and a code such as `PeriodInvalid` or `OriginInvalid`.
