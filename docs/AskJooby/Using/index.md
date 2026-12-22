---
layout: default
title: Using Ask Jooby
nav_order: 1
has_children: true
parent: Ask Jooby
---

# Using Ask Jooby

What a person using Ask Jooby sees: who can read a conversation, the page, attachments, what is shown in a reply, how a
change waits for approval, and the limits that apply. What it can and cannot do is set out
in [Capabilities](Capabilities.md), and a worked example of an agent step inside a process is
in [Walk through of an Ask Jooby process step](WalkThrough.md).

Values already in hand are calculated exactly rather than reasoned about, by the Exact Calculation Desk. For example:
"How many business days between 3 March and 28 March?", "Is GB29NWBK60161331926819 a valid IBAN?" or "How fast would
someone have to travel to use a card in London and then in Singapore two hours later?"

## Who can see a conversation

A conversation, its messages and the files attached to it belong to the user who created it. Another user in the same
tenant cannot list, open, send into, rate, upload to, download from or delete it, and the transcript and audit downloads
are refused to other users likewise. Tenant isolation applies first.

## The Ask Jooby page

The chat is headed by the title of the current conversation. **Show Conversations** in that heading lists your
conversations beside the chat, with a search box; picking one opens it. **Hide Conversations** gives the chat the full
width again, and the choice is remembered in the browser. On a narrow screen the list sits beneath the chat. Deleting a
conversation asks for confirmation. **New conversation** is available once the current conversation has something in it.
A line under the heading gives the figures of the open conversation: how it began, when it started and was last active,
how many messages and runs it holds, and a link to its case or process where it has one. The menu at the end of the
heading downloads the transcript, and for a landlord the audit record.

Messages are written in the box beneath the chat: Enter sends and Shift+Enter starts a new line. Send is unavailable
while the box is empty and nothing is attached, or while a file is uploading, and Stop appears beside it while a reply is
being produced. While a run is working, a status line at the foot of the box shows the time taken, the step of the plan
in hand and the run health,
which stays after the run ends until the next one starts. Choosing the step or the run health opens its details below
the line, and choosing it again closes them. The keys of this page are listed in
[Keyboard Shortcuts](../../Navigation/KeyboardShortcuts/index.html).

Elsewhere in Jube the same assistant is opened from the Jooby icon beside the page name, as a panel over the page. Its
heading starts a new conversation, opens the conversation on the Ask Jooby page, offers the same download menu and
closes the panel; the icon and Escape close it too.

## Choices

When Jooby asks which you meant, the choices are numbered at the top of the message box, the most likely first and
marked Recommended. Tick any
number of them, or press their numbers while the box is empty, then send. Anything you type goes with your picks.

Suggested next steps sit in the same place but are headed **Next steps, if you want them**. Carry on typing to ignore
them, or close them with the cross.

## Approvals

A change that needs approval is put in a card above the message box, with Approve and Decline. It gives the name and
description of what would change, and keeps the other fields under Details. A note Jooby asks to remember is shown as
its text, with its kind and who will see it. The decision then appears in the
chat as one line, which opens to show what was decided.

## Interim answers and countermeasures

Text is streamed as it is written, in a dashed card marked Being checked until the run ends. Text written between tool
calls, and the draft that is being checked, keep their card, marked Superseded, and the final answer is shown at the
bottom of the chat. If the run ends without a final answer, the card is marked Not completed. A chat opened again later holds only
the final answer.

The reply checker is told to give its verdict before its time limit runs out. If it still does not finish, the answer
carries a note saying that it was not checked.

The chat follows new messages only while it is scrolled to the bottom. Any scroll upwards stops it following until it
is scrolled back to the bottom or a message is sent.

Leaving the page does not stop a run. A conversation opened while its run is still going says so, shows Stop, and loads
the answer when the run ends. A message sent in the meantime is passed to the run as guidance.

When a run does too much, Ask Jooby acts and says so in the chat: near a limit the agent is told to answer with what it
has, and at a limit its tools are removed and it wraps up. A read asked for a third time with the same arguments is not
run again, and the agent is told to answer instead.

## Attachments

A file is attached with the paperclip, by pasting it into the message box or by dropping it onto the box. The side
widget does not take attachments. The kind of a file is decided from its content and its name together, so a file whose
content does not match its extension is refused, as is any other type (SVG, HTML, office documents, archives and
programs among them). Where [Upload scanning](../../Concepts/UploadScanning/index.html) is on, a file may also be
refused by the malware scan.

| Kind  | Extensions                           | What Jooby is given                                                      |
|-------|--------------------------------------|--------------------------------------------------------------------------|
| Text  | `.txt` `.md` `.csv` `.json` `.log`   | The text, or a data pointer when it is long                              |
| PDF   | `.pdf`                               | The text as markdown with the place of each image marked, and the images |
| Image | `.png` `.jpg` `.jpeg` `.gif` `.webp` | The image                                                                |

| Limit                                                  | Value                                                               |
|--------------------------------------------------------|---------------------------------------------------------------------|
| Text file or PDF                                       | 10 MB                                                               |
| Image                                                  | 5 MB and 40 million pixels                                          |
| Files with one message                                 | 5                                                                   |
| Images sent with one message, those from PDFs included | 6, and the rest are named as not sent                               |
| Pages of a PDF                                         | 50, and a longer one is refused                                     |
| Characters read from a PDF                             | 400,000, after which the text is marked as cut                      |
| Images taken from a PDF                                | 8, each at most 2 MB and 16 million pixels, and others are left out |
| Time to read a PDF                                     | 20 seconds                                                          |
| PDFs read at once on one node                          | 2, and another waits 5 seconds for a place and is then refused      |
| Attachments held by one conversation                   | 50 MB                                                               |

A PDF is read once, when it is uploaded. A password protected PDF, one that cannot be read and one with neither text nor
images are refused, and nothing of a refused file is stored. Nothing inside a PDF is run, opened or fetched. The reading
runs inside the application process: one that outlasts its time is given up on but keeps its place until it ends, so a
node holds at most two such reads and refuses further PDFs while it does.

An attachment goes with the message it was attached to and not with later ones, so a follow-up question about an image
needs the image attached again. Only the agent that receives the message is shown images, and a specialist it sends out
is given text.

The text of a text file and of a PDF is screened for prompt injection before any agent sees it, and a file that trips
the screening is withheld, images and all. **Images are not screened.** The text guard cannot read an image, so words
inside an image reach the model unchecked; the checks on replies and tool calls still apply. An image is sent to the
model provider exactly as uploaded, including its metadata such as camera, time and location. The landlord setting
`AskJoobyAllowImageAttachments`, on by default, switches this off: images are then refused, and a PDF contributes its
text only.

A downloaded attachment is served with the type read from its content, with `nosniff` and a sandboxing content security
policy. Only PNG, JPEG, GIF and WebP images are shown in the page; everything else downloads as a file.

## What the chat window renders

Replies are rendered as Markdown with raw HTML switched off. Markdown images are replaced by the text
`[image removed: alt]` so a reply cannot make the browser fetch a remote address carrying data in the query string.
Links are safe schemes only and open in a new tab. The content security policy (`img-src 'self' data: blob:`, with no
remote
image host) is the second line of defence.

## Changes need your approval

Preparing training data for analysis is the exception: it writes only a temporary cached copy, which expires, and
changes no record, so it runs without asking. Submitting a training run still asks.

A tool that writes or deletes (a Write or Delete service operation) never runs the first time the agent asks. The server
holds the call, the chat shows a card with the tool name and the exact arguments, and nothing has changed. Approve or
Decline posts the decision to `POST /api/AskJoobyConversation/{id}/Approvals/{approvalId}`; the chat then tells Jooby,
with the exact arguments, and Jooby repeats the identical call. A change that is still waiting is listed by
`GET /api/AskJoobyConversation/{id}/Approvals`, so the card comes back when the conversation is reopened, and it comes
back after the application restarts too: the waiting change is rebuilt from the held-back call recorded with the run, by
the same user in the same conversation and within the 30 minutes, and is not offered once Jooby has repeated that call.
A change you had already approved or declined but that Jooby had not yet repeated when the application restarted is
offered again, and deciding an approval whose recorded call is gone, repeated or expired answers not found. A typed
"yes" is not an approval: only the buttons record one, and Jooby says so when asked to go ahead without it. An approval
covers exactly that tool with exactly those arguments, once, for that user
in that conversation, and expires after 30 minutes; the agent cannot approve its own request because only an
authenticated call from the conversation's owner can. A restore point is still taken immediately before the approved
write. Writing to the tenant-wide (System) memory needs the same approval. `AskJoobyRequireWriteApproval=False` switches
the card off; `AskJoobyReadOnly=True` removes write tools altogether.

## Limits

Chat sends are limited per user and per tenant in a rolling window, and the number of replies streaming at once is
capped per user and per tenant. A refusal is HTTP 429 with a localised message and `Retry-After`. Settings:
`AskJoobyRateWindowSeconds` 60, `AskJoobyMaxMessagesPerUserPerWindow` 20, `AskJoobyMaxMessagesPerTenantPerWindow` 120,
`AskJoobyMaxConcurrentTurnsPerUser` 3, `AskJoobyMaxConcurrentTurnsPerTenant` 20. Counted per process, so a multi-node
deployment multiplies the figure. Tool calls and tokens per run are bounded by the
`AskJoobyMaxSearchesPerTurn`, `AskJoobyMaxConcurrentToolCalls` and token budget settings.

Every one of these limits, and the rest of the run limits, retrieval, validation and model settings, can be seen with
the value in force and its source, changed, versioned and reverted under Administration, then Ask Jooby, then Ask Jooby
settings, without a restart. A limit has a smallest value of 1, so zero never means unlimited, and a tenant may tighten
but never loosen what the platform owner has set. The page, the override rules and guidance on tuning the limits to keep
a run on trail are in [Settings and Run Limits](../Administering/Settings.html).

## Sandboxed R

`RunScript` is a separate permission and runs on the `jube-r` container: read-only filesystem, all capabilities dropped,
256 processes, 2 GB, 2 CPUs, a 300 second ceiling, and a network with no route to the database, cache or
application. The script is checked against a forbidden-function list before it runs, including file, connection,
directory and process-forking functions. Data reaches a script only as pointers resolved for the caller's own
conversation.

## Outbound calls

Web search and company-record lookups go to the single endpoint the operator configures (never a host the agent or a
user chooses), without following redirects, with a 60 second timeout, an 8 MB response cap, and every result and the
provider's synthesised answer screened for prompt injection and truncated before the agent sees them. Queries are
screened for secrets. They can contain whatever the agent chooses to ask, including names from the case in hand. There
is no per-tenant switch: `EnableWebSearch` and `EnableOpenCorporates` are deployment-wide.
