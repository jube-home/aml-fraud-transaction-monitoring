---
layout: default
title: Visualisation Registry
nav_order: 2
parent: Visualisations
grand_parent: Configuration
---

# Visualisation Registry

Think of a Visualisation Registry as a report. The Visualisation Registry can have many Datasources which share a common
set of Parameters. The Visualisation Registry is the wrapper and specifies the size of the canvas upon which the
Datasources are arranged. The registry entry also controls where the Visualisation is shown, which is to say whether it
is available for navigation through the Visualisation directory or is embedded in a case.

## Where it lives

Navigate through the menu to Visualisation, which presents the directory of Visualisations. New visualisation adds a
step to the story of the page that opens the Visualisation Registry form directly, with an address of its own, so that
Back in the browser returns to the directory. Open on a Visualisation shows its dashboard, where Edit and then Settings
presents the Properties form of the Visualisation Registry, its roles and its version history. Its Datasources are
created and edited on the canvas, through Add tile and a tile's Edit, each opening a further step of the same story with
its own address that can be bookmarked or shared, and its Parameters are added and changed inline in the Parameters
strip at the top of the dashboard, as described in [Visualisation Parameters](../Parameters/index.html). Creating,
changing and deleting a Visualisation Registry follows the common manner described
in [Child Objects](../../../Navigation/ChildObjects/index.html), with the Visualisation Registry in the place of the
Model as the parent, and [Visualisation Parameters](../Parameters/index.html)
and [Datasources](../EmbedSQLGenerateGridInDatasource/index.html) as its children.

Visualisation entities are not subject to approval, and it follows that a change takes effect upon being saved. A copy
of the record as it stood beforehand is nevertheless written to the version table on each update, for the purposes of
audit.

{% comment %}SHOT id=visualisations-registry-form
     route=/visualisation
     steps=open-row:ExampleVisualisation
     frame=page
     state=the demonstration ExampleVisualisation opened for editing on the Visualisation page, showing the Identity and Layout groups of the Properties form
     conveys=a Visualisation Registry holds the layout of the canvas
     alt=A Visualisation Registry opened for editing on the Visualisation page, with a form giving its name, where it is shown, and the columns, column width and row height of its canvas{% endcomment %}

![A Visualisation Registry opened for editing on the Visualisation page, with a form giving its name, where it is shown, and the columns, column width and row height of its canvas](visualisations-registry-form.png)

## Fields

The Properties form is arranged in the groups Identity, Layout and Audit:

| Value        | Description                                                                                                                                                                                                                                   | Example   |
|--------------|-----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|-----------|
| Name         | The display name of the Visualisation Registry, as listed and, where it is shown in the Directory, in the Visualisation directory.                                                                                                            | Sales     |
| Active       | Whether the Visualisation Registry is available for recall. Active is off for a new Visualisation Registry and must be switched on.                                                                                                           | True      |
| Locked       | Whether the Visualisation Registry is protected from change.                                                                                                                                                                                  | False     |
| Shown in     | Directory, in which case the Visualisation is listed in the Visualisation page for the roles it is allocated to, or Case, in which case it is embedded as the dashboard of a case and receives the id of the case as the SQL parameter `@Id`. | Directory |
| Columns      | The number of columns that the Visualisation Registry will be divided into for the purpose of arranging the Datasources, or tiles.                                                                                                            | 6         |
| Column width | Given the columns having been specified, the size in pixels of each column.                                                                                                                                                                   | 300       |
| Row height   | Rows are otherwise unbounded, however, like columns, have their size in pixels specified.                                                                                                                                                     | 300       |

Shown in is Directory for a new Visualisation Registry. A Visualisation Registry shown in a Case is not listed in the
directory, and one shown in the Directory is not given `@Id`, such that a Datasource referring to `@Id` fails there
rather than running with an empty value. Allocating a Visualisation Registry to a Case Workflow is described
in [Visualisation Recall](../Recall/index.html).

On recall a column is never drawn narrower than 120 pixels nor a row shorter than 80 pixels, whatever is entered, and on
a narrow screen the columns are set aside and the tiles are stacked.

## Validation

A Visualisation Registry is validated in the server, and is rejected where:

* The Name is empty.
* The Name is longer than 256 characters.
* The Name is already in use by another Visualisation Registry of the tenant, without regard to case.
* Columns is not greater than 0.
* Column width is not greater than 0.
* Row height is not greater than 0.

## Availability for recall

Upon a new Visualisation Registry having been created, it is not yet available for recall. For it to be listed in the
Visualisation directory, reached by clicking Visualisation in the main menu, the following must all be true:

* Shown in is set to Directory.
* Active is switched on.
* The Visualisation Registry is allocated to the role of the user in the Roles section of the record, as described
  in [Visualisations Security Policy](../SecurityPolicy/index.html). The roles allocated to the Visualisation Registry
  are the only allocation: its Datasources and Parameters carry no roles of their own and are shown to whoever can see
  it.

Opening such an entry from the directory will present a page stating This visualisation has no active datasources, in
the absence of Parameters and Datasources having been created for the Visualisation Registry.

## Permissions and security

Edit is presented to a user holding permission 33, Read Write Visualisation Datasource, New visualisation to a user
holding permission 31, Read Write Visualisation Administration, and the adding and editing of Parameters in the
Parameters strip to a user holding permission 32, Read Write Visualisation Parameter Administration. Listing the
Visualisation Registry entries is permitted to those same permissions and to permission 18, Read Write Case Workflow,
the latter such that a Visualisation can be selected for a Case Workflow.

Creating, changing and deleting a Visualisation Registry, and allocating roles to it, requires permission 31. A user
without it receives 403, and an unauthenticated request receives 401. The former address of Visualisation setup under
Administration now leads to the Visualisation page.

The directory itself is not subject to a permission in the server. It is instead governed by role allocation, returning
only the active Visualisation Registry entries allocated to the role of the user, and to a user of the landlord tenant
also those with no live allocation, so that they can be found and allocated, notwithstanding that the Visualisation menu
item is presented only to a user holding permission 28, View Visualisation Directory. Reading a single Visualisation
Registry for recall requires permission 31, 28 or permission 1, Read Write Case.

A Visualisation Registry is scoped to the tenant of the user, and a Visualisation Registry of another tenant behaves as
one that does not exist.
