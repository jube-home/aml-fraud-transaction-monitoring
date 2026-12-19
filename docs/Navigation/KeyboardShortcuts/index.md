---
layout: default
title: Keyboard Shortcuts
nav_order: 9
parent: Navigation
---

# Keyboard Shortcuts

Every page of Jube may be reached and worked from the keyboard, and the keys that are available on the page being looked
at are listed on the page itself, so that none of them has to be remembered. This page describes the three ways in which
the keyboard is used, being the shortcut sheet, which lists the keys of the current page, the command palette, which
finds and runs any action by typing a few letters of its name, and the quick slots, which attach the actions that are
used most to a key of their own. It then lists the keys of the Cases list, of the case page
and of the Ask Jooby page.

A key is a shortcut only when the focus is not in a field in which text may be typed, and only when no dialog is open,
so that typing a case key into the find box or a note into a note dialog never triggers anything. The exceptions are
Control and K, which moves to the command palette from any page and any field, though not from inside a dialog, the
quick slots, which are held down with Control and Shift together, and Escape, which always closes the layer on top. On a
Mac the Command key stands in for Control wherever Control is named below.

| Term            | Meaning                                                                                                                                                                                         |
|-----------------|-------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Shortcut sheet  | The list of the keys that work on the page being looked at, opened with the question mark key or from the command palette.                                                                      |
| Command palette | The search bar at the top of every page, towards its right end, reached with Control and K or by selecting it, in which the name of an action is typed and the action is run with Enter.        |
| Chord           | Two keys pressed one after the other, not together, such as G and then C. After the first key a small panel lists the keys that may follow, and it goes away after a moment if none is pressed. |
| Quick slot      | One of nine keys, Control and Shift together with a digit from one to nine, to which any command of the palette may be pinned.                                                                  |
| Key cap         | The small raised label, such as the W beside Take next, which shows the key that does what the control does.                                                                                    |

## The shortcut sheet

Pressing the question mark, or running Show the keyboard shortcuts from the command palette, opens the shortcut sheet.
It lists every key that works on the page being looked at, in groups, and it changes as the page changes, so that on the
Cases list it lists the Cases keys and on a case it lists the keys of that case. A find box at the head of the sheet
narrows the list by the name of the action or by the key, and Escape or the Close button dismisses it.

{% comment %}SHOT id=keyboard-shortcut-sheet
     route=/cases
     steps=wait-for:Open now, press:Shift+Slash, wait-for:Keyboard shortcuts
     frame=dialog
     state=the shortcut sheet opened on the Cases page, with its find box and the groups Everywhere and Cases, listing the key that opens the sheet and the key that takes the next case
     conveys=the page itself lists the keys that work on it, so none has to be remembered
     alt=The Keyboard shortcuts sheet over the Cases page, with a find box and the groups Everywhere and Cases listing the keys that open the sheet and take the next case{% endcomment %}

![The Keyboard shortcuts sheet over the Cases page, with a find box and the groups Everywhere and Cases listing the keys that open the sheet and take the next case](keyboard-shortcut-sheet.png)

## The command palette

The command palette is the search bar that is always shown at the top of the page, towards its right end, with the keys
that reach it shown inside it. Control and K moves the focus to it from anywhere on the page, as does selecting it, and
a list opens beneath it. A few letters of what is wanted are typed, every word having to match somewhere in the name,
the group or the keywords of a command, and a name that starts with the word typed is listed before one that only
contains it. The list is set out under headings, being the work of the page first, then its shortcuts, then Go to a
page, and the key of a command is shown at the end of its line. The arrow keys move through the list, Enter runs the
command that is highlighted, and Escape closes the list without running anything and returns the focus to where it was.
The list closes before the command runs, so that a dialog the command opens takes the focus cleanly. On a narrow screen
the bar is shown as a magnifier and widens across the top of the page when it is selected.

What the palette lists depends on the page. On every page it lists Go to followed by the name of each page the signed in
user may open, which includes every page of Administration that the role allows, and it lists the keys of the current
page. Go to also reaches the parts inside those pages, such as a tab of Cases or Models, a root of Security, a counter
of Performance and Change password. Typing further reaches each model and the pages within it, each dashboard and each
graph. Those are offered only once something is typed, and are read after the palette is first opened, so they may take
a moment to appear. On a case it also lists the work that may be done to that case, being take or release, note, research, override,
the approvals awaiting the user, status, checklist, diary, hold, start a process, each form, each macro, each next step,
the triage recommendation, the assessment, the findings, the entity rating, tags, the quality review, legal hold, linked
cases, regulatory reports, the tagging and saved views of the journal, and close or reopen. Each opens its lightbox,
whether or not the Decide pane is showing. Where a Workflow offers a process to be started by hand each offered process
is listed on its own as Start the process followed by its name, and choosing it opens the start dialog with that process
already chosen. An action that the case does not allow at that moment, such as hold on a case with no payment held, is
not listed, and an action on a case held by another person asks to take it over, exactly as the tile does.

With nothing typed, the commands that were run most recently are listed first, under the heading Recent.

{% comment %}SHOT id=keyboard-command-palette
     route=/cases
     steps=open-demo-case, press:Control+k, wait-for:Decide on this case
     frame=popover
     state=the list of the command palette open beneath the search bar on the demonstration case with nothing typed, listing under headings the Decide actions of the case, the shortcuts and the pages that may be gone to, with the keys at the end of those that have one
     conveys=any action of the case can be run from the keyboard by name
     alt=The command palette over a case with its find box and a list of actions such as Add a note, Research, Status and Checklist, with Go to entries for the pages and the keys beside the shortcuts{% endcomment %}

![The command palette over a case with its find box and a list of actions such as Add a note, Research, Status and Checklist, with Go to entries for the pages and the keys beside the shortcuts](keyboard-command-palette.png)

{% comment %}SHOT id=keyboard-command-palette-narrowed
     route=/cases
     steps=open-demo-case, press:Control+k, fill:Find a command=process, wait-for:Start
     frame=popover
     state=the command palette on the demonstration case with the word process typed, narrowed to the commands that start or relate to a process
     conveys=typing a word narrows the list at once, so a process, a form or a macro is a few letters away
     alt=The command palette with the word process typed and the list narrowed to the commands that start a process{% endcomment %}

![The command palette with the word process typed and the list narrowed to the commands that start a process](keyboard-command-palette-narrowed.png)

## Quick slots

A command that is run again and again may be pinned to a quick slot. With the list of the palette open and the command
highlighted, Control and Shift together with a digit from one to nine pins it to that slot, and the key cap of the slot
appears beside the command. From then on the same keys, pressed anywhere, run the command, whether or not the focus is
in a field. Control and Shift with zero clears the pin of the highlighted command. A command sits in one slot at a time,
so pinning it to a second slot moves it, and pinning a different command to a slot that is taken replaces what was
there.

A slot is kept against the signed in user and not against the browser, so that it follows the user to another computer.
A slot holds the identity of the command and the name it had when it was pinned. Where the command is not available on
the page being looked at, for example a macro that belongs to another Workflow, pressing its slot shows a short message
saying that it is not available here, and nothing else happens. The slots that are pinned are listed in the shortcut
sheet under Your quick slots.

## The Cases list

| Keys                 | Does                                                                                                                                                                                                                                           |
|----------------------|------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| W                    | Opens the next case in the queue, as the key cap on Take next says, locking it to the user as described in [Working Skim, Lock and Next](../../Configuration/CaseManagement/WorkingSkimLockNext/index.html).                                   |
| J or the down arrow  | Moves the row cursor to the next case of the list, starting on the first row when there is no cursor yet. The row under the cursor is outlined, the list scrolls to keep it in view, and the list moves to the page of the grid that holds it. |
| K or the up arrow    | Moves the row cursor to the previous case. The cursor stops at the first and the last row.                                                                                                                                                     |
| Enter                | Opens the case under the cursor in the full case page.                                                                                                                                                                                         |
| P                    | Opens the peek of the case under the cursor, as the Peek button of the row does.                                                                                                                                                               |
| X                    | Selects the case under the cursor for the bulk actions, or clears it if it is already selected, as the box at the start of the row does, including the limit on how many cases may be selected at once.                                        |
| /                    | Moves the focus to the find box, without typing the slash into it.                                                                                                                                                                             |
| Escape               | Closes the case peek where one is open.                                                                                                                                                                                                        |
| Left and right arrow | Move between the tabs once a tab has the focus, the direction being reversed in a right to left language.                                                                                                                                      |

The row keys work only while the focus is not in a field, not on a control such as a button, a link or a tab, and no
dialog is open, so that Enter and the arrow keys keep doing what the control with the focus does. The arrow keys are
given up to a control with the focus, whereas J and K are not, and so J and K are the keys to learn. The row cursor is
forgotten when the list is replaced by one that does not hold its case.

The find box above the list also completes the names of fields as they are typed, as described
in [Working Case Queue and Tabs](../../Configuration/CaseManagement/WorkingCaseQueueAndTabs/index.html).

## A case

| Keys                            | Does                                                                                                                                                                                                                   |
|---------------------------------|------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| W                               | Goes to the next case, and the title of the new case takes the focus so that a screen reader reads where the user now is.                                                                                              |
| G then C                        | Returns to the Cases list.                                                                                                                                                                                             |
| G then D                        | Moves to the Decide pane and gives the focus to the first available action of the Decide card, as the key caps beside the Decide heading say.                                                                          |
| Down and up arrow, Home and End | Inside the Decide pane, move the focus to the next or the previous control, or to the first or the last, so that the pane is walked without Tab. Enter or Space then does what the control does.                       |
| G then 1 to 8                   | Moves to the section of that number, as numbered in the sections index, and gives the focus to its heading, so that the next press of Tab goes into it. A number beyond the sections that the case shows does nothing. |
| [ and ]                         | Hide and show the sections index and the Decide pane, and the buttons above them show the key.                                                                                                                         |
| Escape                          | Closes the lightbox or the peek that is on top, one at a time. In the transaction panel of the journal it first returns from What fired or Model facts to the Transaction tab, then closes the panel.                  |

### The Decide actions

Each of the main actions of the Decide pane has a key of its own, shown as a key cap at the end of its tile, so that a
case may be worked from take to close without the mouse. The keys work whenever the case page is open, including while
the Decide pane is hidden, and a case held by another user offers to be taken over first and then opens the action that
was asked for. The key opens the same lightbox as the tile and as the button of the same name in the heading of a block
of the story, inside which Tab moves between the fields, Control and Enter submits it from whichever field has the
focus, and Escape closes it, returning the focus to where it was.

Control and Enter does what the main button of the dialog does, being Add note, Add research, Save changes, Next and
then Request in the model override, and so on, and the keys are shown at the foot of the dialog. While that button is
unavailable, for example a note with no action chosen, the keys do nothing, and where a dialog offers more than one main
action at once, as when several payments are held, they do nothing until one has been chosen. Enter alone also submits
from a one-line field of the Research, form, saved views of the journal, legal hold, linked cases, quality review and
entity rating lightboxes, and in a box of several lines it starts a new line. Tab and Shift and Tab move between the
controls of the dialog only, passing from the last to the first and back.

| Key | Does                                                                       |
|-----|----------------------------------------------------------------------------|
| T   | Takes the case, or releases it where the user holds it.                    |
| N   | Opens Add a note.                                                          |
| R   | Opens Research.                                                            |
| O   | Opens the model override, for a user who may request one.                  |
| A   | Opens the overrides awaiting the user, where there are any.                |
| S   | Opens Status.                                                              |
| C   | Opens the checklist, where the case has one.                               |
| D   | Opens the diary.                                                           |
| H   | Opens the hold on a payment, where a payment is held.                      |
| P   | Opens Start a process, where the Workflow offers one.                      |
| .   | Opens the first of the next steps, where a process is waiting on the user. |
| X   | Asks to close the case, or reopens a closed one.                           |

A key is offered only where its tile is, so that H does nothing on a case with no payment held, and a key whose tile is
unavailable because another person holds the case does nothing either. The forms, the macros, the second and later next
steps and each process by name have no key of their own, there being any number of them, and are run from the command
palette or pinned to a quick slot.

{% comment %}SHOT id=keyboard-chord-panel
     route=/cases
     steps=open-demo-case, press:g
     frame=viewport
     state=the demonstration case after the key G has been pressed, with the small panel at the lower left listing the keys that may follow, being C for back to the cases, D for the Decide pane and the digits for the sections
     conveys=after the first key of a chord the panel lists the keys that may follow, so the chords need not be learned
     alt=A case page with a small panel at the lower left headed G then, listing the keys that may follow and what each does{% endcomment %}

![A case page with a small panel at the lower left headed G then, listing the keys that may follow and what each does](keyboard-chord-panel.png)

## The Ask Jooby page

| Keys | Does                                                                |
|------|---------------------------------------------------------------------|
| N    | Starts a new conversation, where the open one has anything in it.   |
| ]    | Shows or hides the list of conversations beside the chat.           |
| /    | Moves the focus to the message box, without typing the slash in it. |

## Permissions and limits

No permission is needed for the keys themselves, and every command that the palette lists is subject to the same
permission and the same state checks as the control it stands for, so a user is never offered something that the case
page would refuse. The palette lists at most the commands of the page that has the focus, and the quick slots are
limited to nine.
