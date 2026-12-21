---
layout: default
title: Default Reports
nav_order: 19
parent: Visualisations
grand_parent: Configuration
---

# Default Reports

Jube ships a set of ready made Visualisations: the [Executive Dashboards](../ExecutiveDashboards/index.html),
the [Report Library](../ReportLibrary/index.html) and
the [Case Workflow Dashboard](../CaseWorkflowDashboard/index.html). They are default content, held by the platform as
templates that no tenant can change, and a tenant receives its own copy of them when a user holding permission 93,
Provision Default Visualisations, provisions the defaults. The copies are
ordinary [Visualisation Registries](../Registry/index.html) with ordinary Datasources and Parameters, so that a copy can
be opened, edited in the Datasource builder, renamed or deleted without affecting any other, and without affecting the
template.

The defaults are written once for every tenant and every model. They read the tables of the platform and the sections
that the engine writes for every model, and never a payload field, a rule, a counter or a tag that a model's
configuration adds, so a default report that has nothing to show yet shows an empty state and not an error.

## Provision default reports

The button is on the Visualisation page, in the row of the directory, between Refresh and New. It is shown only to a
user holding permission 93, and a user without it sees no button and nothing is requested on the user's behalf. While
the platform is still reading whether the tenant has been provisioned no button is shown.

Until the tenant is provisioned the button reads **Provision default reports**. Choosing it copies every default into
the tenant in one step, with no confirmation, and the directory lists them at once, without reloading the page. A
message states how many were copied. Provisioning happens once for a tenant: if another administrator provisions first,
the button answers that the defaults are already provisioned and then reads **Reset default reports**.

Each copy is granted to the Role of the user who provisioned, so that the person who pressed the button can see what
arrived, and is made available to any other Role through the allocation described
in [Visualisations Security Policy](../SecurityPolicy/index.html). The names and descriptions of the dashboards, and of
their tiles, are written in the language of the page at the moment of provisioning. The names of Parameters and of the
columns of a tile stay in English, because they are the tokens that the SQL of the tile uses.

Where the tenant already had a Visualisation with the name of a default, the copy takes the same name followed by
(default), the existing one is left untouched and a second message names each copy that was renamed.

## Reset default reports

Once the tenant is provisioned the same button reads **Reset default reports**. Choosing it first reads the present
state and then asks for confirmation, in a dialog that says how many defaults will be replaced, kept or recreated, in
these words: Unchanged, replaced with fresh copies; Changed by you, kept as your own, renamed with the date and time,
with a fresh default added beside each; Missing, recreated; and that nothing you changed is lost. Choosing **Cancel**
closes the dialog and changes nothing. Choosing **Reset** applies it.

| State of the copy                                                                                                    | What a reset does                                                                                                                                                                                                 |
|----------------------------------------------------------------------------------------------------------------------|-------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Unchanged since it was provisioned: its Datasources, Parameters and grants have not been created, edited or deleted. | The copy is replaced by a fresh copy of the template. The Roles it was granted to are granted the fresh copy, and a Case Workflow that showed the old copy as its dashboard shows the fresh one.                  |
| Changed by a person, in any way.                                                                                     | The copy is kept. It stops being a default and becomes the tenant's own Visualisation, named with (kept followed by the date and time in UTC) after its name, and a fresh copy of the default is added beside it. |
| Deleted by a person.                                                                                                 | A fresh copy is made.                                                                                                                                                                                             |
| Created by a person, or kept by an earlier reset.                                                                    | Never touched.                                                                                                                                                                                                    |

A reset never deletes anything physically: a replaced copy is marked as deleted, and the history of its executions
remains. After a reset a message states how many copies were replaced and how many were kept, and names each kept copy
as it now reads, so that the administrator can find it in the directory. A reset is not an approval request: the control
is the permission, the dialog, and the record of who last provisioned and who last reset.

## Permissions

| Number | Name                               | Allows                                                                                   |
|--------|------------------------------------|------------------------------------------------------------------------------------------|
| 93     | Provision Default Visualisations   | Showing the button, provisioning the default reports into the tenant and resetting them. |
| 94     | Provision Default Processes        | Provisioning and resetting the default processes.                                        |
| 95     | Provision Default Security Roles   | Provisioning and resetting the default security roles.                                   |
| 96     | Provision Default Working Calendar | Provisioning and resetting the default working calendar.                                 |

Each is granted to every Role named Administrator and to no other Role, and the permission of one area gives no access
to another. Reading a default report is a separate matter: a viewer needs, for every table that a tile reads, any one of
the permissions listed beside the tile in [Executive Dashboards](../ExecutiveDashboards/index.html)
and [Report Library](../ReportLibrary/index.html).

Provisioning and resetting are also available to [Ask Jooby](../../../AskJooby/index.html) as the tools
DefaultProvisionVisualisationState, DefaultProvisionVisualisationProvision and DefaultProvisionVisualisationReset, held
by the visualisation registry author, with the same permissions, and the reset is announced as destructive so that it is
confirmed before it runs.
