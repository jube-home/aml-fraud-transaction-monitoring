---
layout: default
title: Working Entity Ratings
nav_order: 17
parent: Case Management
grand_parent: Configuration
---

# Working entity ratings

An entity risk rating records the standing the institution gives one case key, the key a case is opened for, such as an
account or a customer: Low, Medium or High, who decided it, why, and when it is next to be looked at. Use it to keep
that decision in one place with its history, to have a second person approve any change made by hand, and to be reminded
when a rating falls due a review.

It does not do the following, and no more should be read into a tier than is there:

* The tier is not set by the platform. It is as supplied by the institution or as proposed by an analyst, and a manual
  change takes effect only when a second person approves it.
* The rating is not available to detection rules.
* A change of tier raises no case, no notification and no webhook. The only notification is that of reviews fallen due.

It does bear on the order of the Cases queue. Where the case key of a case is rated, the closed cases of the workflow
whose key held the same tier are evidence for its likelihood, as described
in [Working Case Risk](../WorkingCaseRiskAndServiceLevels/index.html), and a change of rating marks the open cases of
the key to be assessed again.

## The evidence and the suggested tier

`POST /api/EntityRiskRating/Evidence`, with `keyName` and `keyValue` in the body, returns what Jube holds about a key
and the tier that it suggests. A proposal stores both, as they stood when it was made, and the pending proposals carry
them.

| Evidence                     | What is counted                                                                                                                                             |
|------------------------------|-------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Closed and confirmed cases   | Closed cases on the key in a status with an Outcome, those confirmed, those confirmed in the last 365 days and the date of the newest.                      |
| Open cases                   | Cases on the key that are open.                                                                                                                             |
| Distance to a confirmed case | The hops in the graph from the key to a confirmed case.                                                                                                     |
| Sanctions matches            | Transactions of the last 365 days carrying the key, which matched a sanctions entry, and those matching an entry that has no approved, unexpired exemption. |

The suggested tier is the highest that any of the following gives, and there is none where nothing is known about the
key:

| Factor                                             | Suggests |
|----------------------------------------------------|----------|
| A case confirmed in the last 365 days              | High     |
| A sanctions match without an exemption             | High     |
| A confirmed case older than 365 days               | Medium   |
| A confirmed case one or two hops away in the graph | Medium   |
| Closed cases of which none was confirmed           | Low      |

The suggestion changes nothing. A person proposes the tier, which may differ from the one suggested, and a second person
approves it.

Jube is not the customer master, and it does not decide who a customer is. A rating set by hand is subject to the
approval of a second person, in the manner of [Maker Checker](../../../Concepts/MakerChecker/index.html), such that no
single user can alter the standing of an entity alone. How a rating differs from the other grades in Jube is set out
in [Scores, Ratings and Risk](../../../Concepts/RiskAndScores/index.html).

The question it answers is that of the compliance officer: what standing does the institution give this customer, who
decided it, upon what grounds, and when is it next to be looked at? The terms used are few:

| Term                | Meaning                                                                                                                                                          |
|---------------------|------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Entity key          | The thing rated, given as a key name and a key value, such as AccountId and ACC-441. It is the same pair by which cases and transactions are keyed.              |
| Tier                | The rating itself: Low, Medium or High. A key that has never been rated has no tier, which is not the same as Low.                                               |
| Institution's score | An optional number supplied by import, for an institution that scores its customers. Jube stores it and attaches no meaning to its scale. It cannot be proposed. |
| Source              | Imported, where the institution supplied the rating, or Set by hand, where an analyst proposed it and a second person approved it.                               |
| Proposal            | A change that has been asked for and has not yet been approved. Until it is approved the rating is unchanged.                                                    |
| Review by           | The date upon which the rating falls due to be looked at again.                                                                                                  |
| Version             | Each change to a rating is a new version. The highest is current, and the earlier ones are its history.                                                          |

## On a case

The case page shows the rating of the case key in its header, as Entity rating: High, or Entity rating: not rated, with
Change waiting for approval where a proposal is pending. The Case Key Journal shows the same for the key it is drawing,
with the history of the rating.

A user holding permission 18, Read Write Case Workflow, also has the Entity rating tile in the Decide pane, under Your
view, which reads the current tier of the key and opens the Entity rating lightbox. The lightbox shows the evidence held
about the key, the suggested tier and its factors, and takes a proposal: the tier, an optional review-by date and a
reason, which is required. Left empty, the review-by date means the rating is never listed as due. The tile is disabled,
with the reason as its tooltip, on a closed case and while a proposal is already waiting. A user without permission 18
sees the rating and no tile. The lightbox closes upon the proposal being sent.

## The register

Administration, then Governance, then Case key risk ratings (`/administration/entity-risk`) is the register of the
ratings held against case keys. The menu item is presented to a user holding permission 18 or 80. It holds a search, the
rated keys, the changes waiting for approval and the reviews due. No change is proposed here.

| Element              | Description                                                                                                                                                      |
|----------------------|------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Search               | Narrows the rated keys by exact key name and by text the key value contains. Both empty lists every key, up to 500.                                              |
| Rated keys           | The current rating of each key: key name, key value, tier and review date. Show summary, at the start of a row, opens the key in place, as described below.      |
| Waiting for approval | The pending proposals. Approve and Reject are offered against somebody else's proposal to holders of 80, and Retract against your own. Reject needs a reason.    |
| Reviews due          | The current ratings whose review date has passed, oldest first. Open case goes to an open case on the key that you may see, from which the review can be worked. |

A proposal is never decided by the person who made it.

### Opening a rated key

Show summary, at the start of a row of Rated keys, opens the key beneath its row without leaving the page, and Hide
summary closes it. Nothing is fetched for a key until it is opened. The opened key is read only and shows the following:

| Element         | Description                                                                                                                                                                                          |
|-----------------|------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Key and source  | The key name and value, whether the rating was Imported or Set by hand, and the review-by date where one is set.                                                                                     |
| Current version | The date the current version was written, who wrote it and the reason given.                                                                                                                         |
| Evidence        | The confirmed, closed and open cases on the key, the sanctions matches without an exemption, the graph hops to a confirmed case where there is a path, the suggested tier and the factors behind it. |
| Entity rating   | The current tier, with Change waiting for approval where a proposal is pending.                                                                                                                      |
| Rating history  | Each version of the rating, newest first: date, tier, user and reason.                                                                                                                               |
| Open case       | Goes to an open case on the key that you may see. It is offered where the key has one.                                                                                                               |

{% comment %}SHOT id=case-working-entity-ratings-register
     route=/administration/entity-risk
     frame=page
     state=the case key risk ratings register with the search card, the rated keys, one proposal waiting for approval and one review due with Open case
     conveys=the register lists and decides, and proposals are made from a case
     alt=The Case key risk ratings register showing a search, the rated keys, a proposal waiting for approval and the reviews due{% endcomment %}

![The Case key risk ratings register showing a search, the rated keys, a proposal waiting for approval and the reviews due](case-working-entity-ratings-register.png)

## From a periodic review

The Refresh customer details periodically process ends, where the risk changed, in a supervisor choosing Low, Medium,
High or No change with a reason. A choice is proposed to the register for the key of the case, in the name of the person
the process runs as, and waits for a second person like any other proposal. Where the proposal is refused, for example
because one is already waiting, a task is raised to propose it by hand.

## Approving a manual change

A rating set by hand is a proposal, not a change. `POST /api/EntityRiskRating/Set` records a pending request with its
required reason, and the rating itself is left untouched. A different person holding permission 80, Approve Entity Risk
Ratings, approves it with `POST /api/EntityRiskRating/Approve`, which writes the new version, or rejects it, giving a
reason, with `POST /api/EntityRiskRating/Reject`. `GET /api/EntityRiskRating/Requests` lists what is waiting. The
proposer can withdraw their own request with `POST /api/EntityRiskRating/Retract/{guid}`, yet can never decide it, and
nobody other than the proposer can retract it.

Only one request per key can be pending at any time, and an approval is refused if the rating has changed since the
proposal was made (by an import, say), for the purposes of ensuring that nobody approves a change against a rating they
have not seen; the proposal must then be made again. The version written records the proposer as its maker, and the
request records the approver.

Imported ratings are supplied by the institution, and do not need a second approver. Keeping in mind that an import
writes ratings directly, the caller of the import must hold Approve Entity Risk Ratings as well as Read Write Case
Workflow, such that the approval step cannot be bypassed through the import. Approving, rejecting and retracting a
request, and the writing of the rating, happen in one database transaction.

## Reviews that fall due

Set the `EnableEntityRiskReview` Environment Variable to `True` and, every `WaitEntityRiskReview` milliseconds
(86400000, daily, by default), every user holding permission 18, Read Write Case Workflow, in a tenant having ratings
past their review-by date receives one notification, at most once a day, giving how many are due. The notification
arrives in the Notifications bell of the user interface and reads, for example, 3 case key risk ratings are due a
review. The job is off by default.

A rating stops being due when a newer version with a later review-by date, or with none, is written.

## Seeing it in the demonstration data

The demonstration data carries four proposals and one rating, so that every state of the page can be seen without first
creating anything. Navigate through the menu to Administration, then Governance, then Case key risk ratings, upon which
the following is present:

| Account | What happened                                                                                      | What it shows                                                                                |
|---------|----------------------------------------------------------------------------------------------------|----------------------------------------------------------------------------------------------|
| ACC-441 | Administrator proposed High with a review-by date five days in the past, and Reviewer approved it. | An approved proposal that became version 1 of the rating, and a rating that is due a review. |
| ACC-778 | Administrator proposed Medium, and Supervisor rejected it with a note.                             | A rejected proposal, which leaves no rating behind.                                          |
| ACC-915 | Administrator proposed High, and nobody has decided it.                                            | A proposal waiting for approval. Sign in as Reviewer or Supervisor to approve or reject it.  |
| ACC-102 | Administrator proposed Low and then retracted the proposal.                                        | A retracted proposal.                                                                        |

Searching the register for ACC-441 returns the rating, and opening it shows its reason, its evidence and its history.
Signing in as Administrator and attempting to approve the proposal for ACC-915 is refused with the message that a change
cannot be decided by the person who proposed it, which is the two-person rule being demonstrated, the same refusal
having been received when the data was made.

## Permissions and security

The permission for each action is as follows, a user without it receiving 403:

| Action                                            | Permission                                                             |
|---------------------------------------------------|------------------------------------------------------------------------|
| Read a rating, the pending proposals, reviews due | 1, 18 or 80                                                            |
| Propose a change, retract one's own proposal      | 18, Read Write Case Workflow                                           |
| Approve or reject a proposal                      | 80, Approve Entity Risk Ratings                                        |
| Import ratings                                    | Both 18, Read Write Case Workflow, and 80, Approve Entity Risk Ratings |

Ratings and requests are scoped to the tenant of the caller, every mutation needs the antiforgery token for cookie
sessions, and each proposal, decision and import is written to the audit log.

## What is stored

A rating belongs to a tenant and a key, the key being a key name (for example `Account`) and a key value, written
exactly as it is stored against transactions and cases, which for an encrypted key is the ciphertext. Against the key a
rating has the following:

| Value               | Description                                                              | Example             |
|---------------------|--------------------------------------------------------------------------|---------------------|
| Tier                | 1 Low, 2 Medium or 3 High. Required.                                     | 3                   |
| Institution's score | An optional number supplied by import only, which must be finite.        | 0.82                |
| Source              | 1 Imported or 2 Set by hand. Set by the server.                          | 2                   |
| Reason              | Why the rating was set, up to 500 characters. Required when set by hand. | Adverse media match |
| Review-by date      | An optional date, in UTC, upon which the rating falls due a review.      | 2027-01-01          |

The table (`EntityRiskRating`) is append only. Each change is written as a new version, starting at 1, and the highest
version is current, from which it follows that the history of a rating is the table itself. Nothing is edited or deleted
in place.

## The API

### Getting ratings in

| Call                                              | Permission                                                             | What it does                                                                                                                                                                                                                                                                                                                                      |
|---------------------------------------------------|------------------------------------------------------------------------|---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `POST /api/EntityRiskRating/Import`               | 18, Read Write Case Workflow, and also 80, Approve Entity Risk Ratings | Up to 500 ratings. Each is checked on its own; a rating whose tier, score and review-by date equal the current one is skipped as unchanged, otherwise it is written as a new version with source Imported. The reply gives how many were written, how many were unchanged, and why each refused rating was refused, by its position in the batch. |
| `POST /api/EntityRiskRating/Set`                  | 18, Read Write Case Workflow                                           | Proposes a manual rating; a reason is required, and a score is ignored. Nothing changes until a second person approves.                                                                                                                                                                                                                           |
| `POST /api/EntityRiskRating/Evidence`             | 1, 18 or 80                                                            | The evidence held about a key and the tier it suggests.                                                                                                                                                                                                                                                                                           |
| `POST /api/EntityRiskRating/Search`               | 1, 18 or 80                                                            | The current rating of every rated key, narrowed by `keyName` and `keyValue`, up to 500.                                                                                                                                                                                                                                                           |
| `GET /api/EntityRiskRating/Requests`              | 1, 18 or 80                                                            | The pending proposals, up to 200.                                                                                                                                                                                                                                                                                                                 |
| `POST /api/EntityRiskRating/Approve` and `Reject` | 80, Approve Entity Risk Ratings                                        | Approve writes the version; reject needs a reason. Never the caller's own proposal.                                                                                                                                                                                                                                                               |
| `POST /api/EntityRiskRating/Retract/{guid}`       | 18, Read Write Case Workflow                                           | The proposer withdraws a pending proposal.                                                                                                                                                                                                                                                                                                        |

The version, source and user are always set by the server, and anything sent for them is ignored, as is a score on a
proposal. A proposal is posted as follows:

```json
{
  "keyName": "Account",
  "keyValue": "Test1",
  "tierId": 3,
  "reviewByDate": "2027-01-01T00:00:00Z",
  "reason": "Adverse media match confirmed by the relationship manager."
}
```

### Reading them

`POST /api/EntityRiskRating/ByKey`, with `keyName` and `keyValue` in the body, returns the current rating and up to 50
versions, newest first. `GET /api/EntityRiskRating/Due` returns the current ratings whose review-by date has passed,
oldest first, up to 200. Both require permission 1, Read Write Case, 18, Read Write Case Workflow, or 80, Approve Entity
Risk Ratings, the same permissions that present the menu item. A key that has never been rated returns no current
rating, which is not the same as the lowest tier, and should not be taken to be.
