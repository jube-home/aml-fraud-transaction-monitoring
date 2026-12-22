---
layout: default
title: Visualisation Parameters
nav_order: 3
parent: Visualisations
grand_parent: Configuration
---

# Visualisation Parameters

The concept of visualisations in Jube is that SQL is executed against the database and presented in either grid or chart
form. The SQL itself can be parameterised on a named parameter basis.

There can be many Datasources available to a Visualisation, however, they are expected to share a common collection of
Parameters.

Parameters are collected via manual form entry upon recall of the Visualisation. Where the Visualisation is embedded in
a case there is no form, and the Parameters instead take their default values, with the case itself being identified by
the built-in parameter `@Id` as described below.

## Where it lives

Navigate through the menu to Visualisation, open a Visualisation and press Edit. The Parameters strip at the top of the
dashboard, which otherwise holds the controls used to run it, then becomes the place where Parameters are added and
changed, without leaving the dashboard:

* Each Parameter keeps its control, joined to a pencil button that opens its editor, and gains a badge saying how many
  Datasources use it, or that it is not used.
* Add parameter opens an empty editor for a new Parameter of the Text type.
* For each name that the SQL of a Datasource refers to but no Parameter declares, a Declare button opens the editor with
  that name filled in and a type guessed from the name, such as Integer for a name ending in Count.

The editor opens as one row under the controls, one Parameter at a time, with the Name, the Data type, the Default value
and Required. Nothing is written until Save. As the Name is typed, a line under it says what it will be saved as
whenever that differs from what was typed, and, for an existing Parameter, how many Datasources use the Name and that
their SQL will be changed on Save, as set out under [Renaming a Parameter](#renaming-a-parameter). Where a locked
Datasource uses the Parameter, the Name cannot be changed in the editor, and a line under it names that Datasource. A
reason given by the server for refusing a save is shown under the field it concerns. Delete asks for confirmation before
the Parameter is deleted, and Cancel closes the editor without saving. A locked Parameter is shown in the editor read
only, with no Save or Delete.

{% comment %}SHOT id=visualisations-parameters-strip
     route=/visualisation
     steps=open-row:Parameters Demonstration, click:Edit
     frame=section:Parameters
     state=the Parameters strip of a Visualisation while it is arranged, each Parameter's control joined to its pencil, Frequency_Greater_Than marked used by 1 and Rule_Name_Contains marked not used, with Add parameter and a Declare button for a name a tile uses that no Parameter declares
     conveys=while arranging, the strip says which Parameters the tiles use and offers to declare a name a tile uses without a Parameter
     alt=The Parameters strip while arranging, with a pencil beside each Parameter, a badge saying used by 1 or not used, an Add parameter button and a Declare button for an undeclared name{% endcomment %}

![The Parameters strip while arranging, with a pencil beside each Parameter, a badge saying used by 1 or not used, an Add parameter button and a Declare button for an undeclared name](visualisations-parameters-strip.png)

{% comment %}SHOT id=visualisations-parameters-editor
     route=/visualisation
     steps=open-row:Parameters Demonstration, click:Edit, click:Edit parameter Frequency_Greater_Than
     frame=section:Parameters
     state=the editor of the Frequency_Greater_Than Parameter open as one row under the controls of the strip, with its Name, a Type of Integer, a Default value of 0 and Required, and Delete, Cancel, Save and History and details
     conveys=a Parameter is added and changed in place, one at a time, without leaving the dashboard
     alt=The inline editor of a Parameter under the Parameters strip, with fields for its name, type, default value and whether it is required, and the buttons Delete, Cancel and Save{% endcomment %}

![The inline editor of a Parameter under the Parameters strip, with fields for its name, type, default value and whether it is required, and the buttons Delete, Cancel and Save](visualisations-parameters-editor.png)

An editor that is open stays open, with what has been typed, when a Datasource or the Settings of the Visualisation are
opened from the dashboard and closed again. While a change is unsaved, the dashboard is marked Unsaved in the story, and
leaving the page asks first whether to discard it.

History and details, in the editor, opens the record of the Parameter, holding what the editor leaves out: the
Description, the Active and Locked switches, and the version history. A Parameter carries no roles of its own: it is
presented to whoever can see its Visualisation. Visualisation entities are not subject to approval, hence a change takes
effect upon being saved.

A Parameter belongs to the Visualisation Registry under which it was created, and it cannot be moved to another
Visualisation Registry by an update.

## Parameters in SQL

For the purpose of this example, an example table will be used as follows, with the following basic SQL returning every
row of the table, having the columns Id, ActivationRuleName, Frequency and PercentageContribution:

```sql
select * from "ExampleCaseVolumeEntry"
```

In this example, the table will be filtered based on a LIKE statement on name:

```sql
select * from "ExampleCaseVolumeEntry"
where "ActivationRuleName" LIKE '%Email%'
```

Which returns a filtered view of the table, being only the rows where the ActivationRuleName contains Email, such as
EmailAmountOverIndustryNameAverage and VolumeEmailHighRiskCountry.

The SQL will however be parameterised via a named @ parameter (this is SQL syntax rather than the Jube style of
tokenisation):

```sql
select * from "ExampleCaseVolumeEntry"
where "ActivationRuleName" LIKE @Name
```

Tokenisation as supported in the rest of the application is not supported here for reasons of SQL injection prevention,
each parameter has formal equivalence as a scoped parameter in the call to the database.

The name of the parameter in SQL is the Name of the Parameter after `@`. The Name is stored in exactly that form, as a
token: it starts with a letter or an underscore and holds only letters, digits and underscores. Letters of any alphabet
are accepted. When a Parameter is saved, spaces around the Name are dropped, every other character that a token cannot
hold becomes an underscore, one for one, and a Name that starts with a digit gains a leading underscore. Nothing typed
is refused for its characters: a Parameter typed as Frequency Greater Than is saved as `Frequency_Greater_Than` and
referred to in SQL as `@Frequency_Greater_Than`, and the saved Name is what the form shows afterwards. The typed text is
not kept, so where it reads better than the token it belongs in the Description.

The change is lossy, so `From Date`, `From-Date` and `From_Date` are all saved as `From_Date`, and only one of them can
exist in a Visualisation Registry. Combining marks such as the vowel signs of Devanagari are kept when they follow a
letter, so `तारीख` is saved as it was typed.

## Renaming a Parameter

Changing the Name of a Parameter changes its token, and the token in the SQL of every Datasource of the same
Visualisation Registry is changed with it in the same save. Only real references are changed: `@` followed by the old
token inside a string literal, a dollar-quoted string or a comment is left as it was, as is a longer token that merely
starts with the old one, and the rest of the SQL, its layout and comments included, is untouched. Each Datasource whose
SQL changes gains a version, so the previous SQL stays in its history.

The rename is refused, naming the Datasource, and nothing is saved where:

* A locked Datasource uses the old token, as its SQL cannot be changed.
* A Datasource already uses the new token without a Parameter declaring it, as renaming would change what that
  Datasource reads.
* The SQL of a Datasource that uses the old token cannot be read or would not remain a single SELECT statement once
  changed.

A change that leaves the token as it was (such as a Name saved in version 1 as `From Date` being saved again, which
becomes `From_Date`) changes no Datasource. The template of a Datasource drawn as a template cannot refer to Parameters,
so it is never changed.

## Fields

The form is arranged in the groups Identity, Value and Audit:

| Value         | Description                                                                                                                                                                                                                                                                                                                | Example |
|---------------|----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|---------|
| Name          | The name of the Parameter, stored as the token by which SQL refers to it, shown as the label of its control upon recall, and used as the named SQL parameter when running the report.                                                                                                                                      | Name    |
| Active        | Whether the Parameter is collected upon recall. Active is off for a new Parameter and must be switched on.                                                                                                                                                                                                                 | True    |
| Locked        | Whether the Parameter is protected from change.                                                                                                                                                                                                                                                                            | False   |
| Data type     | The data type governing the control that will be displayed when collecting the Parameter, and the type as which its value is passed to the database: String, Integer, Float, Date or Boolean.                                                                                                                              | String  |
| Default value | The default value to be provided to the control and to the scoped parameter on report recall (noting that Case embedding does not include controls to capture Parameters). In the case of Date, this is an offset as a number of days before the present, entered in the editor as Days before today. Optional for String. | %Test%  |
| Required      | A flag indicating if the Parameter is mandatory, in which case it cannot be left blank upon recall.                                                                                                                                                                                                                        | True    |

The Default value is entered through a control that follows the Data type selected. The controls presented upon recall
for each Data type are set out in [Visualisation Recall](../Recall/index.html).

{% comment %}SHOT id=visualisations-parameters-record
     route=/visualisation
     steps=open-row:ExampleVisualisation, click:Edit, click:Edit parameter Percentage_Contribution_Greater_Than, click:History and details
     frame=record
     state=the Percentage_Contribution_Greater_Than Parameter of the ExampleVisualisation opened at its Properties form, showing the Identity group with its name and the Active and Locked switches, the Value group with a Data type of Float, a Default value of 0 and Required switched on
     conveys=a Parameter is a short record, a name by which the SQL refers to it and the type, default and requirement of its value
     alt=The Properties form of the Percentage_Contribution_Greater_Than Parameter showing its Identity group with the name, its Value group with a Data type of Float, a Default value of 0 and Required switched on{% endcomment %}

![The Properties form of the Percentage_Contribution_Greater_Than Parameter showing its Identity group with the name, its Value group with a Data type of Float, a Default value of 0 and Required switched on](visualisations-parameters-record.png)

## Validation

A Parameter is validated in the server, and is rejected where:

* The Name is empty once surrounding spaces are dropped.
* The Name, as saved, is longer than 256 characters.
* The Name, as saved, is already in use by another Parameter of the Visualisation Registry, without regard to case.
* A rename is refused for one of the reasons under [Renaming a Parameter](#renaming-a-parameter).
* The Data type is not one of the five available.
* The Default value is empty, for any Data type other than String. A String Parameter may have no Default value, in
  which case an empty string is passed to the database when no value is supplied.
* The Default value is longer than 256 characters.
* The Default value does not parse as the Data type: a whole number for Integer, a number for Float, a whole number of
  days for Date, and 1 or 0 for Boolean.

Upon recall, a value that does not parse as the Data type of its Parameter is refused in the same manner, the tile
stating for example that the value for the Parameter must be a whole number. A parameter id that is not known, or that
belongs to another Visualisation Registry, is refused with 400, as is the same Parameter supplied more than once.

## The built-in parameter for a case

Where the Visualisation Registry has Shown in set to Case, every Datasource is given one further parameter, `@Id`, being
the id of the case in which the Visualisation is embedded. Nothing else about the case is supplied, and the SQL traces
what it needs from the id, through the tables available to Datasources:

```sql
select a."Json" -> 'payload' ->> 'Amount' as "Amount", a."CreatedDate"
from "Case" c
join "Archive" a on a."Json" -> 'payload' ->> c."CaseKey" = c."CaseKeyValue"
where c."Id" = @Id
```

The following should be kept in mind:

* The id is checked before it is passed to the database. The case must belong to the tenant of the user, otherwise `@Id`
  is passed as null and the Datasource returns nothing.
* The built-in `@Id` takes the place of any Parameter created with the Name Id.
* A Visualisation Registry shown in the Directory is not given `@Id`.
* While a Datasource is being written in the builder, `@Id` is passed as 0, such that the SQL can be validated in the
  absence of a case.

A Parameter is not matched by name to a value in the case payload. A Visualisation relying upon such matching, as in
version 1, must be rewritten to trace its values from `@Id`.

## Example

Keeping in mind the SQL above and the eventual parameterisation of this query, a Parameter is created with the following
values:

| Value         | Entry   |
|---------------|---------|
| Name          | Name    |
| Active        | True    |
| Data type     | String  |
| Default value | %Email% |
| Required      | True    |

Having saved the Parameter, navigate to the Visualisation page via the main menu and open the Visualisation Registry,
whereupon the Parameter is presented as a text box labelled Name, holding %Email% and marked Required, alongside Run.

Clicking Run will collate the Parameters and make them available for Datasource parameterisation, yet for the purpose of
this example there exist no Datasources to execute SQL, and the page states This visualisation has no active
datasources.

## Permissions and security

Creating, changing and deleting a Parameter requires permission 32, Read Write Visualisation Parameter Administration. A
user without it receives 403, and an unauthenticated request receives 401.

Reading the active Parameters of a Visualisation Registry for the purposes of recall requires permission 32, permission
28, View Visualisation Directory, or permission 1, Read Write Case. Every active Parameter of a Visualisation available
to the user is returned, and none of a Visualisation that is not, as described
in [Visualisations Security Policy](../SecurityPolicy/index.html).

As each value is passed to the database as a scoped parameter, a value entered upon recall can never alter the SQL of a
Datasource.
