---
layout: default
title: Case Workflow Filter
nav_order: 3
parent: Case Management
grand_parent: Configuration
---

# Case Workflow Filter

Throughout a case life cycle, a case record can move through a multitude of dispositions. The most simple is the
hard-coded closed status, as follows:

| Value          | Description                                                                                                                                                 |
|----------------|-------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Open           | A new case with a status of Open, pending review.                                                                                                           |
| Suspend open   | A case which has been suspended that will move to an Open status again once the Diary Date has lapsed.                                                      |
| Suspend closed | A case which has been suspended that will move to a Closed status once the Diary Date has lapsed.                                                           |
| Closed         | A closed case whereby the Case Key and Case Key Value will be eligible for reopening.                                                                       |
| Suspend bypass | A status indicating that a case would have been created, except it was sampled out. The case will move to a closed status upon the lapse of the Diary Date. |

Cases Workflows Filters are a means to access Cases via the Cases page. Case Workflow Filters allow for the filtering of
cases based on a customisable filter, which is to say that each filter is a queue of work offered to the roles allocated
to it.

## Where it lives

Navigate through the menu to Models, open the model, then the Cases Workflows hub card, open the Case Workflow, then the
Filter hub card. Creating, changing and deleting a Cases Workflow Filter follows the common manner described
in [Child Objects](../../../Navigation/ChildObjects/index.html), with the exception that the children of a Case Workflow
are not subject to approval, and a change takes effect upon being saved.

A Cases Workflow Filter cannot be moved to another Case Workflow by an update.

## Fields

| Value       | Description                                                                                                                                                 | Example                                                           |
|-------------|-------------------------------------------------------------------------------------------------------------------------------------------------------------|-------------------------------------------------------------------|
| Name        | The name of the filter, as it is listed in the Cases page. Required, limited to 256 characters, and unique within the Case Workflow without regard to case. | All Open                                                          |
| Description | Optional free text on what the filter is for, limited to 500 characters.                                                                                    | Cases the team has not yet taken                                  |
| Active      | Whether the filter is offered in the Cases page.                                                                                                            | True                                                              |
| Locked      | Whether the filter is protected from change.                                                                                                                | False                                                             |
| Filter      | A query builder that allows both filtering and sorting of created cases, in the Filter group.                                                               | Sort: CreatedDate, Ascending. Rule: ClosedStatus is equal to Open |

The query builder is in two parts, and what is built in each is stored with the filter as JSON, rather than being typed
by hand:

| Part              | Description                                                                                                                                                                                                                                                   |
|-------------------|---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Columns and order | The columns, added using Add column, each of which is sorted Ascending or Descending. They are stored with the filter and shape the list of the Cases page, as described under What the Cases page shows. A column with neither direction chosen is not kept. |
| Filter            | The conditions a case must satisfy, each taking a field, an operator (is equal to, is not equal to, is less than, is less than or equal to, is greater than, is greater than or equal to, is like, is not like) and a value, combined in groups.              |

The fields offered are those of the case itself, such as the Closed Status, the status of the Case Workflow, the
priority and the diary, alongside the fields of the payload extracted
by [Case Workflow XPath](../CreatingCaseWorkflowXPath/index.html). For a field of fixed values, such as the Closed
Status, the value is chosen from those values rather than typed.

## What the Cases page shows

The list of the Cases page always begins with its own columns: the selection box, the risk, the case with its key and
value, why it needs attention, the value, when it is due, the status with who holds the lock, the process where the user
may see processes, and the Peek and Open actions. These are present for every filter and every queue, and they are what
skimming, locking and taking the next case work from.

When the selected filter stores columns, each follows the list's own columns, in the order stored, one column for each,
before the Peek and Open actions. The title of a column is the name the builder shows for the field, such as
CreatedDate, ClosedStatus or Payload.Amount, and the values are shown in the language and the formats of the user:
numbers and dates as the user's locale writes them, and Yes or No, the Closed Status, the Priority and the Diary Type as
words. A case with nothing for a field leaves that cell empty.

A column that repeats what the list already shows is not shown a second time, though it still sorts. The list's own
columns cover the following fields:

| Stored column         | Already shown by                                   |
|-----------------------|----------------------------------------------------|
| CaseKey, CaseKeyValue | The Case column, which shows the key and its value |
| Id                    | The Case column, which shows the case number       |
| CaseWorkflowStatus    | The Status column                                  |
| Locked, LockedUser    | The Status column, which shows who holds the lock  |

The other fields of the builder are shown: CreatedDate, LockedDate, ClosedStatus, ClosedDate, ClosedUser, Diary,
DiaryDate, DiaryType, Priority (of the status), Rating and any field of the payload. At most the first 20 columns that
can be shown are kept. A stored column naming a field the builder no longer offers, such as a payload field since
removed, or whose direction is neither Ascending nor Descending, is skipped, and the rest of the filter works.

### How the list is sorted

Where the filter stores columns, the Order control of the list shows As filter, selected, whenever the filter is chosen.
The list is then sorted by the stored columns in the order stored, the first column deciding the order, the next
breaking ties of the first, and so on, each Ascending or Descending as chosen, including a column that is not shown for
the reason above. Cases that tie on every column are ordered by their case number, so a case is never repeated or missed
when more of the list is loaded with Load more.

Choosing another order with the Order control sorts the list by that order instead, for as long as the filter stays
selected: the columns remain. Choosing the filter again, or another filter, returns the list to As filter. As filter is
offered only for a filter that stores columns, and a filter that stores none lists as it always has, in the order its
Order control gives, Triage being the first. The same applies to a search of the user's own saved in the Cases page,
which has the same columns and order.

{% comment %}SHOT id=case-workflow-filter-record
     route=/models
     steps=open-default-model, open-hub:Cases Workflows, open-first-row, open-hub:Filter, open-first-row
     frame=record
     state=the OpenCasesNotLockedByCreatedDate filter of the demonstration Case Workflow opened at its Properties form, showing the Identity group with its name and switches and the Filter group beneath opening with Columns and order, a row for each column the filter lists, CaseKey, CaseKeyValue, CaseWorkflowStatus and fields of the payload among them, each with its choice of Ascending or Descending
     conveys=a filter is kept on the record together with the columns it lists and the order in which it sorts them
     alt=A Cases Workflow Filter record showing its Identity group with the name OpenCasesNotLockedByCreatedDate and its Filter group listing the columns of the filter, each with a choice of Ascending or Descending{% endcomment %}

![A Cases Workflow Filter record showing its Identity group with the name OpenCasesNotLockedByCreatedDate and its Filter group listing the columns of the filter, each with a choice of Ascending or Descending](case-workflow-filter-record.png)

## Validation

Validation takes place in the server. A Cases Workflow Filter is refused where:

* The Name is empty, longer than 256 characters, or already in use within the Case Workflow, without regard to case.
* The Description is longer than 500 characters.
* Nothing is stored for either part of the query builder.
* What is stored for either part is not valid JSON, or is longer than 1,000,000 characters.
* The parent Case Workflow does not exist within the tenant.

The messages returned by the server are as follows:

| Condition                                     | Message                                                                                                   |
|-----------------------------------------------|-----------------------------------------------------------------------------------------------------------|
| Name empty                                    | The name is required.                                                                                     |
| Name longer than 256 characters               | The name cannot exceed 256 characters.                                                                    |
| Name already in use in the Case Workflow      | This name already exists.                                                                                 |
| The Description is longer than 500 characters | The description cannot exceed 500 characters.                                                             |
| Nothing stored for Columns and order          | The selected columns configuration is required.                                                           |
| Nothing stored for Filter                     | The filter configuration is required.                                                                     |
| Either part not valid JSON                    | The value must be valid JSON.                                                                             |
| Either part longer than 1,000,000 characters  | The SelectJson must be 1000000 characters or fewer. \ The FilterJson must be 1000000 characters or fewer. |
| Parent Case Workflow missing                  | The referenced case workflow was not found in your tenant.                                                |

The query builder states the problems of a condition in place, before the filter is saved, as follows:

| Problem                                                    | Message                                                                |
|------------------------------------------------------------|------------------------------------------------------------------------|
| A condition with no field chosen                           | Choose a field.                                                        |
| A group with no conditions                                 | The group is empty.                                                    |
| A field of fixed values with no value chosen               | Choose a value.                                                        |
| A field of text with no value                              | A value is needed.                                                     |
| A numeric field with something other than a number         | A number is needed. \ A whole number is needed.                        |
| A date field with no date, or one not in the form expected | A date is needed. \ The date must be written as, followed by the form. |

While the query builder is being prepared it states Loading the filter builder, and should it fail, The filter builder
could not be loaded. Refresh the page to try again. Where the Case Workflow has nothing that can be filtered upon, No
filterable columns are available for this data source yet. is stated. Where a field used by a stored filter is no longer
offered, as happens upon a [Case Workflow XPath](../CreatingCaseWorkflowXPath/index.html) being removed, opening the
filter states These fields are no longer available and were removed from the filter: followed by the names and Review
this filter., and where what is stored cannot be restored to the query builder at all, The saved filter could not be
restored. Review this filter.

## Example

Create a Cases Workflow Filter named All Open with Active switched on. In Columns and order, select Add column, choose
CreatedDate and leave it Ascending, which is stored with the filter and shows after the list's own columns, sorting the
list oldest first. In Filter, add the condition ClosedStatus is equal to Open, which is the part that decides the cases
the filter returns.

Navigate through the menu to Cases. The Cases page has a rail of case queues, in which the Workflow is chosen and its
Filters are listed. Upon navigation to the Cases page the new Cases Workflow Filter can be seen immediately to afford
access to the cases. Selecting the entry for the Cases Workflow Filter will return the open cases if available, in the
columns of the list followed by the CreatedDate column, sorted as the filter says and shown as As filter in the Order
control, and also make the filter available for peeking by the end user.

The columns of a filter are appended to the right of the list's own columns, before the Actions column (Peek and Open
case), and the grid is wider than the page can show at once, so the filter's columns are reached by scrolling the grid
sideways, with Actions staying in view at the right. A fresh installation carries a filter of this kind,
OpenCasesNotLockedByCreatedDate, which stores the payload fields CurrencyAmount, BusinessModel, IP, Email,
BillingAddress and BillingCountry and CreatedDate sorted newest first; the image below shows it chosen, scrolled across
to its payload columns. A column the list already shows is not repeated: the case key, its value and the case id are
covered by the Case column, and the workflow status and the lock by the Status column, so choosing those in Columns and
order sorts the list but adds no column.

{% comment %}SHOT id=case-workflow-filter-cases-rail
     route=/cases
     steps=click:OpenCasesNotLockedByCreatedDate, scroll-grid-to:Payload.CurrencyAmount
     frame=page
     state=the Cases page with the rail of case queues showing the Workflow selection and the Filters of the workflow, the demonstration OpenCasesNotLockedByCreatedDate filter selected, the Order control showing As filter and the Results grid scrolled sideways past the list's own columns to the columns the filter stores (the payload fields), ending at the Actions column
     conveys=each Cases Workflow Filter is a queue in the rail of the Cases page, deciding the cases returned and their columns
     alt=The Cases page with a rail listing the filters of a workflow, one selected, and a grid of the open cases it returns{% endcomment %}

![The Cases page with a rail listing the filters of a workflow, one selected, and a grid of the open cases it returns](case-workflow-filter-cases-rail.png)

The availability of cases and the peeking of cases is explained in more detail
in [Working Skim, Lock and Next](../WorkingSkimLockNext/index.html), as part of case working. In addition to the Cases
Workflow Filters configured here, a user may keep filters of their own in the Cases page, under My filters.

## Permissions and security

Creating, changing and deleting a Cases Workflow Filter, and the allocation of roles to it, requires permission 25, Read
Write Cases Workflow Filter. The active filters are also available to a user holding permission 1, Read Write Case, for
the purposes of the Cases page.

A filter is listed in the Cases page only to the roles allocated to it in the Roles panel, and only where the role is
also allocated to the Case Workflow. The allocation of roles to a filter is largely cosmetic, as the isolation of cases
is enforced once more by the query of the session itself, which returns only cases whose Case Workflow and Cases
Workflow Status are allocated to a role of the user, as described
in [Case Management Security Policy](../SecurityPolicy/index.html).
