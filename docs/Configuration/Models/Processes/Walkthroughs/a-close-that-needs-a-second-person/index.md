---
layout: default
title: A Close That Needs a Second Person
nav_order: 1
parent: Walkthroughs
grand_parent: Processes
---

# A close that needs a second person

## The situation

An analyst has decided that case `PRC-CLOSE-1` can be closed. In the demonstration workflow a close is not applied the
moment the button is pressed. It becomes a request, a process called *Review and decide* takes it, and the case closes
only when someone other than the requester approves. This walk follows the two people involved from the first button to
the closed case, and watches for the moments a screen should change by itself.

The scenario page [Four eyes close](../../Scenarios/four-eyes-close/index.md) lists the demonstration data and the exact
buttons. This page explains what each person sees and when.

## Who does what

| Step | Who             | What they do                                                                  | What appears, and when                                                                                                                                                                      |
|------|-----------------|-------------------------------------------------------------------------------|---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| 1    | `Administrator` | Opens the case, chooses **Close**, picks a reason and presses **Close case**. | A banner appears on the case at once: closing is waiting for review and nothing has changed yet. It names the process, the step it waits at, who must approve and when the request expires. |
| 2    | `Administrator` | Looks at the case again.                                                      | The case is still open. The **Processes** panel shows *Review and decide* with the sentence *Waiting for the Administrator role: Review the request*.                                       |
| 3    | `Reviewer`      | Signs in and opens **Cases**.                                                 | **Needs your action** lists *Review the request* with the case key. If the page is already open it fills in by itself within a few seconds, with no refresh.                                |
| 4    | `Reviewer`      | Opens the case and chooses the **Next step** tile in the **Next steps** card. | The **Next steps** card reads *Next step: Review the request* and shows the request and its reason. The card is there as soon as the engine has created the task.                           |
| 5    | `Reviewer`      | Chooses **Approve**.                                                          | A decision task has no **Done**: choosing **Approve** completes it. The process applies the close, because someone other than the requester approved.                                       |
| 6    | Both            | Look at the case.                                                             | The case is closed. The history names who asked and who approved. The banner on the requester's screen changes to say the decision was applied, without a refresh.                          |

## Where it ends and how an administrator sees it

The process ends at *Applied* when the request is approved, at *Rejected* when it is rejected with a reason, and at
*Expired* when nobody reviews it in seven days. Under **Administration**, **Processes**, **Process instances** lists the
instance with its outcome, and the instance page shows the path that was taken, the variables and the decision log. A
request nobody can approve, because the only holder of the approving role is the requester, says so on the case instead
of waiting silently; sign in as the second demonstration user, `Reviewer`, to finish it.

## Seeing it live

Open the case as `Administrator` in one window and as `Reviewer` in another. When the reviewer approves, the requester's
window updates by itself: the banner changes, the **Next step** card disappears and the case moves to closed. Nothing
needs refreshing, because the case page listens to the platform's own event stream and also looks again every few
seconds.

## Walk record

See the [scenario table](../index.md) for the result of walking this process and every other demonstration process.
