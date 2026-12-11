---
layout: default
title: Held Payments
nav_order: 14.7
parent: Models
grand_parent: Configuration
---

# Held Payments

A payment held by a [Response Elevation Range](../ResponseElevationRanges/index.html) is normally released or refused from the case it raised. The Held payments of a model release or refuse a payment without a case, for example when no case exists. It is an exceptional route and needs a maker and a checker.

## Where it lives

Navigate through the menu to Models, open the model, then the Held payments hub card. The card and the panel are shown to a user holding permission 92, Request Payment Hold Decision Outside A Case, permission 44, Allow Approval, or permission 45, View Pending Approvals.

The panel is a grid of the holds of the model, Held by default and **oldest first**, with Older and Newer to move through them. Expanding a row shows the range, when it was held, the release hook that would release it, any decision, every message sent about it and the actions open to you. No case is created, joined or changed here.

| Filter       | Narrows to                                                                  |
|--------------|-----------------------------------------------------------------------------|
| State        | Held, declined, released or refused payments.                               |
| Request      | Payments with an open request, awaiting your approval, or with no request.  |
| Range        | The Response Elevation Range that held the payment.                         |
| Due          | Overdue or not overdue.                                                     |
| Key value    | The exact key value of the transaction.                                     |
| From and To  | The dates of the transactions.                                              |
| Limit        | 50, 100 (the default) or 250 rows to a page. The server accepts no other.   |

Where a page is full the panel says so: narrow the dates to reach a particular period directly. The filter Awaiting my approval lists every held payment whose open request the signed in user may approve now, oldest first, under the same limit.

## Due time

Where the range that held a payment sets a Hold period, the hold carries a due time, shown here and in the case as Due by. A payment still held after it is marked Overdue, can be filtered for, and is counted per model by the [First Responder](../../Administration/FirstResponder/index.html). The case shows the earlier of this time and the payment hold diary of the case, saying which it is. Jube never releases or refuses a payment because the time has passed: an unattended hold is decided by the timeout of the paying system.

## Asking and approving

1. A user with permission 92 chooses Request release or Request refusal on a Held payment and gives a reason. Nothing is called. The payment reads Awaiting approval. One request can be open for a payment, and a release can be asked only where a [Release Hook](../ReleaseHooks/index.html) handles the payment.
2. A user with permission 44 reads the payment and chooses Approve or Reject, with an optional note. As with [list values](../../../Concepts/MakerChecker/index.html), the maker cannot approve their own request unless they are a landlord, and the number of distinct approvers needed is the one the model requires for held payment decisions, under Approvals required on the model, which is 1 by default.
3. The last approval calls the release hook at once. Only an answer of exactly 200 records the payment as Released or Refused. A refusal where the hook has no Refuse URL is recorded without calling anything.

The decision recorded on the transaction names the maker as its actor, the approvers, the request and that it was made outside a case. The call is listed in the dispatch audit with no case.

## States of a request

| State                 | Meaning                                                                          | What can be done                                  |
|-----------------------|----------------------------------------------------------------------------------|---------------------------------------------------|
| Awaiting approval     | Not yet approved by enough users.                                                | Approve or Reject; the maker may Retract.         |
| Rejected              | A checker rejected it.                                                           | The maker may Resubmit or Retract.                |
| Approved, not applied | The release hook failed or answered other than 200. The payment is still held.   | Apply again, with no new approval; Retract.       |
| Applied               | The payment was released or refused by this request.                             | Nothing.                                          |
| Overtaken             | The payment stopped being held before the request was applied. Nothing is called. | The maker may Retract.                            |

Retract and Resubmit need permission 92 and are open to the maker or a landlord. Apply again needs permission 92 or 44.

A request is approved only on this panel. The general approval pages and approval processes refuse it, because approving it calls the bank. A request is not part of a Preservation export. Where the approvals of a model must go through a process, a request on that model cannot be approved.
