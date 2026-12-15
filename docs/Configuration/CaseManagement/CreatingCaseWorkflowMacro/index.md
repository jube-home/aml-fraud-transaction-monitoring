---
layout: default
title: Case Workflow Macro
nav_order: 9
parent: Case Management
grand_parent: Configuration
---

# Case Workflow Macro

There are a multitude of functions in the case page for the purposes of updating and annotating a case. Each of these
update functions have their own user interface controls, in the Decide pane of the case page. For example, to change the
status of a case, it is a simple matter of selecting the Status tile and choosing the status.

The case page can be extended by Macros, each of which is presented as a further tile in the Decide pane, to expedite
the case working process for an analyst. Upon a macro being invoked, the Notification and HTTP Endpoint configured for
it are dispatched in the context of the case, and it is in conjunction with that common HTTP Endpoint or Notification
functionality that Macros become especially powerful.

## Where it lives

Navigate through the menu to Models, open the model, then the Cases Workflows hub card, open the Case Workflow, then the
Macro hub card. Creating, changing and deleting a Cases Workflow Macro follows the common manner described
in [Child Objects](../../../Navigation/ChildObjects/index.html), with the exception that the children of a Case Workflow
are not subject to approval, and a change takes effect upon being saved.

## Fields

| Value            | Description                                                                                                                                                                                        | Example                                                              |
|------------------|----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|----------------------------------------------------------------------|
| Name             | The name of the macro, which titles its tile in the case page. Required, limited to 256 characters, and unique within the Case Workflow without regard to case.                                    | ExampleMacro                                                         |
| Description      | Optional free text on what the macro is for, limited to 500 characters.                                                                                                                            | Calculates the exposure of the account                               |
| Active           | Whether the macro is offered in the case page.                                                                                                                                                     | True                                                                 |
| Locked           | Whether the macro is protected from change.                                                                                                                                                        | False                                                                |
| Image location   | The name of an image held with the macro, in the Identity group. Limited to 256 characters of letters, digits, spaces, underscores, hyphens and full stops, without two full stops together.       | Image                                                                |
| SQL for the case | Optional. A single SELECT run for the case, from the rows of which the Notification and the HTTP Endpoint are then drawn.                                                                          |                                                                      |
| Success message  | Optional, in the group Messages on the case page. The notice shown to the analyst in the case page when the macro has run, limited to 300 characters. Where empty, the notice is Macro ran.        | The relationship manager has been told about this case.              |
| Failure message  | Optional, in the same group. The notice shown to the analyst in the case page when the macro could not be run, limited to 300 characters. Where empty, the notice is that of the case page itself. | The relationship manager could not be told. Call the branch instead. |

The groups for the HTTP endpoint and the Notification, and the SQL for the case, are described
in [Creating Automation](../CreatingAutomation/index.html).

A macro runs in the server, and the case page presents it titled by its Name. The Image location is held with the macro
and is not required, since it has no effect in the case page. The help text of the field in the form says so.

The Success message and the Failure message are each a switch as much as a text: where one is given it replaces the
notice of the case page for that outcome, and where it is left empty the case page behaves as it does for a macro having
no messages. Both are shown as plain text, exactly as typed.

{% comment %}SHOT id=case-workflow-macro-record
     route=/models
     steps=open-default-model, open-hub:Cases Workflows, open-first-row, open-hub:Macro, open-first-row
     frame=record
     state=the ExampleMacro of the demonstration Case Workflow opened at its Properties form, showing a collapsed Sql group, the Identity group with its name, the Active and Locked switches and an Image location of calculator.png, the Http endpoint and Notification groups switched off, and the group Messages on the case page beneath
     conveys=a macro is a named record on the Case Workflow, which is what places its tile in the Decide pane
     alt=A Cases Workflow Macro record showing a collapsed Sql group, its Identity group with the name ExampleMacro and an image location, the Http endpoint and Notification groups switched off, and the group Messages on the case page{% endcomment %}

![A Cases Workflow Macro record showing a collapsed Sql group, its Identity group with the name ExampleMacro and an image location, the Http endpoint and Notification groups switched off, and the group Messages on the case page](case-workflow-macro-record.png)

## Validation

Validation takes place in the server. A Cases Workflow Macro is refused where:

* The Name is empty, longer than 256 characters, or already in use within the Case Workflow, without regard to case.
* The Description is longer than 500 characters.
* The Image location is given and is not of the form described above.
* The Success message or the Failure message is longer than 300 characters.
* The HTTP endpoint or the Notification is switched on and is not complete, as described
  in [Creating Automation](../CreatingAutomation/index.html).
* The SQL for the case is not acceptable, as described in the same page.
* The parent Case Workflow does not exist within the tenant.

The messages returned for the fields particular to a macro are as follows, those of the HTTP endpoint and the
Notification being the same as for a [Case Workflow Action](../CreatingCaseWorkflowAction/index.html):

| Condition                                     | Message                                                                                 |
|-----------------------------------------------|-----------------------------------------------------------------------------------------|
| Name empty                                    | The name is required.                                                                   |
| Name longer than 256 characters               | The name cannot exceed 256 characters.                                                  |
| Name already in use in the Case Workflow      | This name already exists.                                                               |
| The Description is longer than 500 characters | The description cannot exceed 500 characters.                                           |
| Image location not of the form described      | The image location must be the file name of an icon and cannot contain path separators. |
| Success message longer than 300 characters    | The success message cannot exceed 300 characters.                                       |
| Failure message longer than 300 characters    | The failure message cannot exceed 300 characters.                                       |
| Parent Case Workflow missing                  | The referenced case workflow was not found in your tenant.                              |

For a new macro every switch is off, Active included, and upon the HTTP endpoint or the Notification being switched on
the Http endpoint type is POST and the Notification type is Email until chosen otherwise. A macro having neither an HTTP
endpoint nor a Notification switched on can be saved and invoked, yet dispatches nothing.

## Example

Create a Cases Workflow Macro named ExampleMacro, with Active switched on, the Success message and the Failure message
as in the table above, and in the HTTP endpoint group an Http endpoint of a receiving service, with an Http endpoint
type of POST.

To invoke the Cases Workflow Macro, navigate to a case record. Notice in the Start card of the Decide pane the tile Run
a macro, which opens a lightbox in which ExampleMacro is offered with its description. Selecting Run invokes the macro
straight away, no confirmation being sought beforehand, and on conclusion the Success message is shown as a notice, or
Macro ran where the macro has none. While a macro is running the Run button is disabled, so that it cannot be invoked
twice by a second click. Where the invocation is refused, the message of the server is shown in place of the
confirmation, being The case or case workflow macro was not found, or is not available to you. where the macro is not
allocated to the role of the user or does not belong to the Case Workflow of the case, and the Failure message, where
the macro has one, is shown as the notice of the failure.

{% comment %}SHOT id=case-workflow-macro-decide-tiles
     route=/cases
     steps=open-demo-case
     frame=decide-pane
     state=the Decide pane of a demonstration case showing the Actions group with its tiles for Note, Status and Close, a tile for a Cases Workflow Form and a tile titled ExampleMacro
     conveys=a macro extends the case page as one more tile among the actions of the Decide pane
     alt=The Decide pane of a case with a row of action tiles, among them a tile for a form and a tile for the ExampleMacro macro{% endcomment %}

![The Decide pane of a case with a row of action tiles, among them a tile for a form and a tile for the ExampleMacro macro](case-workflow-macro-decide-tiles.png)

The receiving service is posted the definition of the macro alongside the context of the case, as printed in the POST
Body Context of [Creating Automation](../CreatingAutomation/index.html):

```json
{
  "caseId": 1,
  "caseWorkflowMacroId": 1,
  "caseWorkflowMacroName": "ExampleMacro",
  "case": {
    "id": 1,
    "caseKey": "AccountId",
    "caseKeyValue": "Test20",
    "caseWorkflowStatus": "First Line Review"
  }
}
```

The listing above is abbreviated, the `case` element having further elements, among them the full Archive payload on
case creation.

Every invocation is recorded for audit. Each email, text or web call fired by a macro is written to the Messages section
of the case page as a message of kind Macro, stating whether it was Sent, Failed or Refused, where it went and what was
sent.

## Permissions and security

Creating, changing and deleting a Cases Workflow Macro, and the allocation of roles to it, requires permission 24, Read
Write Cases Workflow Macro. Writing or changing the SQL for the case requires in addition permission 67, Author Case
Workflow SQL. Invoking a macro in the case page requires permission 1, Read Write Case.

A macro is offered in the case page only to the roles allocated to it in the Roles panel. Putting aside that in the
absence of such an allocation the macro will not be displayed, an invocation verifies the allocation once more in the
server, and a macro runs only against a case of its own Case Workflow, an invocation against anything else being
answered as not found, as described in [Case Management Security Policy](../SecurityPolicy/index.html).

The HTTP Endpoint of a macro is subject to
the [Outbound Host Policy](../../Administration/OutboundHostPolicy/index.html), whether it is drawn from the stored
payload or from the SQL for the case.
