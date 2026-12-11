---
layout: default
title: Visualisation Recall
nav_order: 1
parent: Visualisations
grand_parent: Configuration
---

# Visualisation Recall

Jube provides a rudimentary reporting tool that exists to execute SQL against the database and present the result as a grid, chart, map or template. The philosophy is to make the creation of reports quick given a rudimentary understanding of SQL, with the presentation drawn by Jube rather than assembled by hand.

A Visualisation is a canvas of tiles, each of which is a Datasource. The [Visualisation Registry](../Registry/index.html) sets the number of columns, the width of each column and the height of each row, and every Datasource states how many columns and rows its tile spans and in which order the tiles come. On a narrow screen the tiles are stacked one above the other.

## Where it lives

Navigate through the menu to Visualisation, which presents the directory of Visualisations, then click Open on the Visualisation of interest. The page is arranged as a story in the same manner as the rest of the user interface, which is to say that the directory collapses to a single summary line upon a Visualisation being opened, and that line can be clicked to return to the directory.

A Visualisation is opened at its own address, taking the form `/visualisation/{guid}`, which can be bookmarked or shared.

## The directory

The directory lists the Visualisation Registry entries having Shown in set to Directory. Only active Visualisations are listed, and only those allocated to the role of the signed in user, as described in [Visualisations Security Policy](../SecurityPolicy/index.html). Where none are available the directory reads No visualisations are listed in the directory.

The directory is a table, with a box above it to search by name, a count of the Visualisations listed, Refresh and, for a user permitted to create, New visualisation. There is no grouping: the Visualisations are listed together in one table, sorted by Name ascending until another column heading is clicked, and shown 25 to a page. The table has the following columns:

| Column     | Description                                                                                                  |
|------------|--------------------------------------------------------------------------------------------------------------|
| Name       | The name of the Visualisation Registry.                                                                      |
| Tiles      | The number of Datasources.                                                                                   |
| Parameters | The number of Parameters.                                                                                    |
| Last run   | The date and time of the most recent execution of any tile, blank where the Visualisation has never been run. |
| Failed     | The number of tile executions that failed in the last 30 days, shown in red and blank where there were none.  |
| Actions    | Open, to recall the Visualisation.                                                                           |

Typing in the search box narrows the table, and the count beside it, to the Visualisations whose name contains what was typed, and a search that matches nothing reads No visualisations match. The count reads no visualisations, 1 visualisation or the number of visualisations. Beneath the table the page states: Runs, failures and the average cover the last 30 days and count tile executions: one dashboard run executes every tile. Last run covers all time.

Keep in mind that Failed counts the executions of tiles, such that one run of a dashboard having six tiles is counted as six, whereas Last run covers all time. The figures are taken from the logging described in [Logging in Visualisation Datasource](../Logging/index.html).

{% comment %}SHOT id=visualisations-recall-directory
     route=/visualisation
     steps=none
     frame=section:Visualisations
     state=the Visualisation directory as a searchable table listing ExampleVisualisation, with the search box, the count, Refresh and New visualisation above the table, the columns Name, Tiles, Parameters, Last run, Failed and Actions with Open, and the explanation of the run figures beneath the table
     conveys=the directory is one searchable table of Visualisations, each opened from its row
     alt=The Visualisation directory as a table with a search box and a count above it, listing ExampleVisualisation with its tiles, parameters, last run and failed count, and an Open action{% endcomment %}

![The Visualisation directory as a table with a search box and a count above it, listing ExampleVisualisation with its tiles, parameters, last run and failed count, and an Open action](visualisations-recall-directory.png)

## Parameters

When the Visualisation Registry has active [Parameters](../Parameters/index.html), they are shown as a form above the tiles, filled with their default values:

| Data type | Input                  | Note                                                                      |
|-----------|------------------------|---------------------------------------------------------------------------|
| String    | A text box             |                                                                           |
| Integer   | A number box           | Whole numbers only.                                                       |
| Float     | A number box           |                                                                           |
| Date      | A date and time picker | The default is a number of days, which becomes that many days before now. |
| Boolean   | A switch               | The default is 1 for on and 0 for off.                                    |

A Parameter marked as Required must not be left blank, and Enter a value. is written beneath it where it is. Clicking Run draws the tiles, and until then the page reads Set the parameters and run to draw the visualisation. A Visualisation with no Parameters runs as soon as it opens.

Upon Run being clicked the values entered are also written to the address, by name, as in `?Name=West`. It follows that a Parameter can be given in the address to start with a value other than its default, and that a Visualisation opened from such an address runs straight away with those values, which makes a link to a particular view of the data a simple matter of copying the address.

{% comment %}SHOT id=visualisations-recall-dashboard
     route=/visualisation
     steps=open-row:ExampleVisualisation, click:Run
     frame=page
     state=the demonstration ExampleVisualisation opened and run with its default parameters, showing the collapsed directory step, the parameters form with Run, and a canvas of tiles including the ExampleBar chart with its grid beneath and the ExamplePie chart beside it
     conveys=a Visualisation is a canvas of tiles drawn from shared parameters, each tile being a chart, a grid or both
     alt=A Visualisation opened from the directory, with a parameters form above a canvas of tiles, one tile showing a bar chart with a grid of its rows beneath{% endcomment %}

![A Visualisation opened from the directory, with a parameters form above a canvas of tiles, one tile showing a bar chart with a grid of its rows beneath](visualisations-recall-dashboard.png)

## Tiles

There are as many tiles as there are active Datasources in the Visualisation, which allows for the creation of dashboards. Charts, maps and templates fill their tile, and where a Datasource also shows a grid, the grid appears beneath.

Each tile is requested separately with the values entered, so the tiles are drawn as each completes. A tile that fails, for example because a value is not a whole number or the SQL is refused, states why in its own place, alongside Retry, while the others are drawn. A tile whose result was cut off at the limit of 5,000 rows is marked Truncated.

A tile that fails without a reason of its own reads This tile could not be drawn., and a tile whose Datasource has been removed or withdrawn since the Visualisation was opened reads This datasource is no longer available. A Visualisation having no active Datasources reads This visualisation has no active datasources.

Where the Visualisation itself cannot be presented, the page states one of the following in place of the tiles:

| Message                                                          | Reason                                                                                                        |
|------------------------------------------------------------------|---------------------------------------------------------------------------------------------------------------|
| That visualisation could not be found, or it is not active.      | The address names a Visualisation that does not exist, is not active, or is not available to the user. |
| You are not permitted to see this visualisation.                 | The user holds neither of the permissions set out under Permissions and security.                             |
| The visualisation could not be loaded. Try again.                | Any other failure.                                                                                            |

By way of example, on a clean installation the directory lists ExampleVisualisation. Upon Open, the directory collapses to a single line reading All visualisations, the parameters form is presented with its defaults, and upon Run the tiles are drawn one after another, the ExampleBar tile as a bar chart with the grid of its rows beneath. Returning to the directory and pressing Refresh, Last run for ExampleVisualisation shows the present time.

Every execution is logged, with its parameter values and how long it took.

## Case Visualisation

A Visualisation may be allocated to a Case Workflow, to produce a visual consolidation of a case, which is oftentimes referred to as a dashboard. The Visualisation Registry must have Shown in set to Case, and it is then selected in the Visualisation group of the [Case Workflow](../../CaseManagement/CreatingCaseWorkflows/index.html).

The case page presents such a Visualisation as the section titled Dashboard. There is no parameters form in the case page: the tiles are drawn at once, the Parameters take their default values, and every Datasource is additionally given the parameter `@Id`, being the id of the case, as described in [Visualisation Parameters](../Parameters/index.html).

## Permissions and security

The Visualisation menu item requires permission 28, View Visualisation Directory. Recalling a Visualisation, its Parameters and its tiles requires either permission 28 or permission 1, Read Write Case, the latter for the purposes of the dashboard in the case page.

Permission alone is not sufficient, as the Visualisation must also be available to the user, being allocated to a role of the user (or, where it has no live allocation, the user being a landlord user). Its Parameters and Datasources follow it. A Visualisation that is not available, or is not active, is not returned, and its existence is not disclosed.
