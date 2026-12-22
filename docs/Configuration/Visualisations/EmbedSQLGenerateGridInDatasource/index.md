---
layout: default
title: Embed SQL and Generate Grid in Datasource
nav_order: 4
parent: Visualisations
grand_parent: Configuration
---

# Embed SQL and Generate Grid in Datasource

Datasources are the tiles inside a Visualisation. At their core each is an SQL statement executed against the reporting
database and presented as a grid, a chart, a map or a template, or any combination of a grid with one of the others.

All of it is drawn in the server. The browser asks for a Datasource and receives one response holding everything the
tile needs, which is to say the chart already drawn as an SVG document, the rows when the grid is switched on, the state
of the tile and the stylesheet the chart uses. It follows that nothing is drawn by scripts in the browser, and there is
no chart configuration to write.

## Where it lives

Navigate through the menu to Visualisation, open a Visualisation and press Edit, then Add tile, or the pencil on a tile.
Creating, changing and deleting a Datasource follows the common manner described
in [Child Objects](../../../Navigation/ChildObjects/index.html), with the exception that Visualisation entities are not
subject to approval, hence a change takes effect upon being saved.

What is particular to a Datasource is that the SQL, the chart and the grid are not edited as separate fields, and are
instead edited together in a single builder, in the Query group of the form, as described below. A Datasource belongs to
the Visualisation Registry under which it was created, and it cannot be moved to another Visualisation Registry by an
update.

{% comment %}SHOT id=visualisations-datasources-list
     route=/visualisation
     steps=open-row:ExampleVisualisation, click:Edit
     frame=page
     state=the dashboard of the ExampleVisualisation being arranged, with its two tiles, ExampleBar and ExamplePie, each carrying its pencil, and Add tile in the toolbar of the canvas
     conveys=the Datasources of a Visualisation are its tiles, added with Add tile and opened with the pencil on each tile
     alt=The dashboard of the ExampleVisualisation being arranged, with the tiles ExampleBar and ExamplePie each carrying a pencil, and Add tile above the canvas{% endcomment %}

![The dashboard of the ExampleVisualisation being arranged, with the tiles ExampleBar and ExamplePie each carrying a pencil, and Add tile above the canvas](visualisations-datasources-list.png)

## The SQL

As introduced in [Visualisation Parameters](../Parameters/index.html), the following SQL is to be executed:

```sql
select * from "ExampleCaseVolumeEntry"
where "ActivationRuleName" LIKE @Name
```

The parameterisation is performed on the basis of the Visualisation Registry Parameters created, and matched on the
basis of the name. A parameter such as `@Name` is only accepted when the Visualisation Registry has a Parameter of
exactly that name (letters are case sensitive, and spaces in a Parameter name become underscores in SQL). A parameter
that has not been defined is refused as the SQL is written, stating that the parameter is not available here.

The SQL must be a single `SELECT` statement. Statements that write, several statements, functions that sleep or read the
server, the system catalogues and the identity and credential tables are refused, and the statement runs in a read only
transaction limited to 30 seconds, being the default of the ReportStatementTimeoutSeconds Environment Variable
(see [Software Validations](../../../Developers/SoftwareValidations/index.html)). The command is limited to 65,536
characters.

A tile reads at most 5,000 rows. When the result is larger the tile states that it was truncated, so it is advisable to
aggregate or filter in SQL rather than draw thousands of points.

Every column needs its own name, hence each should be given an alias, for example `AS "Total"`. Two columns with the
same name are refused.

The tables that may be queried, and the rows of those tables that are returned, are restricted to the tenant and to the
permissions of the user, as described in [Visualisations Security Policy](../SecurityPolicy/index.html).

## The Datasource builder

The builder is laid out as four numbered steps down a single page:

| Step              | Description                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                               |
|-------------------|---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| 1. SQL command    | An editor for the statement, with the highlighting of PostgreSQL syntax, beneath which is the status of the command and Run SQL.                                                                                                                                                                                                                                                                                                                                                                                                                                          |
| 2. Result columns | A grid of each column the SQL returns, one row per column in the order of the SQL, with its position, name and data type and, in the Role column, the chart role it fills followed by chosen where the role was picked in Show as or by position where the column fills it by its place in the SELECT, or Not drawn where it fills none. While Show a grid is on, a last column, In grid, holds a button on each column reading Shown or Hidden, which takes that column out of the tile's grid or puts it back. The grid is ordered by position and pages at 25 columns. |
| 3. Show as        | The switches Show a chart and Show a grid and, where a chart is switched on, the Chart kind and the columns filling each role, as described in [Generate Chart in Visualisation Datasource](../GenerateChartInDatasource/index.html).                                                                                                                                                                                                                                                                                                                                     |
| 4. Preview        | The tile exactly as the Visualisation will present it, headed by its state (Ready, No rows or Error), the number of rows, the time taken in milliseconds and, where it applies, Truncated.                                                                                                                                                                                                                                                                                                                                                                                |

{% comment %}SHOT id=visualisations-datasource-builder
     route=/visualisation
     steps=open-row:ExampleVisualisation, click:Edit, click:Edit tile ExampleBar, scroll-to:SQL command
     frame=page
     state=the demonstration ExampleBar Datasource opened, showing the four steps of the builder: the SQL command with the status Command is valid, the Result columns grid with each column's role, Show as with Show a chart switched on and a bar chart selected, and the Preview drawing the chart
     conveys=the SQL, the chart and the grid of a Datasource are edited together in one builder, with the tile previewed as it is written
     alt=The Datasource builder with a SQL editor marked as valid, a grid of the result columns with their data types and chart roles, switches for a chart and a grid with the chart kind chosen, and a preview of the resulting tile{% endcomment %}

![The Datasource builder with a SQL editor marked as valid, a grid of the result columns with their data types and chart roles, switches for a chart and a grid with the chart kind chosen, and a preview of the resulting tile](visualisations-datasource-builder.png)

### Checking the SQL

The command is checked as it is typed, a moment after typing stops, and the status beneath the editor is one of the
following:

| Status                     | Description                                                   |
|----------------------------|---------------------------------------------------------------|
| Write a SELECT to begin    | Nothing has been entered.                                     |
| Checking the command       | The command is being checked in the server.                   |
| Command is valid           | The command passed every check, and its columns are known.    |
| Command has errors         | The command was refused, and the reason is written alongside. |
| Could not reach the server | The check could not be made.                                  |

Ask Jooby can run the same check without saving: the `VisualisationRegistryDatasourceCheckSql` tool, held by the
Datasource Test Bench agent beside Introspect, takes the registry and the command, checks every table, column and clause
against the tables the caller may use with the same allow-list and select-only rule as a save, and returns each finding
with its code, message, position and the nearest permitted name. It never runs the command, never returns database error
text, changes nothing and needs the same permission as editing a datasource (33).

The checking takes place in two parts. Firstly the command is checked by Jube against the tables, columns, functions and
parameters available, which is able to give a plain reason, alongside the line and column, for the more common mistakes:
a table that does not exist or may not be queried, a column that does not exist (with a suggestion where a similar name
does, noting that names with capital letters must be in double quotes), an aggregate used where it is not allowed, or
values of types that cannot be compared. Where there are several problems each is listed.

Secondly the command is planned by the reporting database without being executed. Should the database refuse the
command, only a generic message is given, `The SQL command was rejected by the reporting database.`, together with the
line and column of the problem, which is also underlined in the editor. The error text of the database, its SQLSTATE
code and the statement itself are never returned to the browser, and the full error is written to the server log only.
SQL that the safety check refuses (not a single SELECT, or a blocked function or table) is reported as
`The SQL command must be a single SELECT statement that uses no blocked statement, function or table.`

Once the command is valid, Run SQL executes it and presents the rows returned as a grid beneath the editor, irrespective
of the chart or grid chosen, for the purposes of inspecting the data while the Datasource is being written. Where the
Visualisation Registry has Required Parameters, they must first be completed in the Preview step, and until they are Run
SQL answers Fill in the required parameters below first. A command that fails upon being run is reported as The SQL
could not be run., and a command returning nothing reads No rows to show.

Until the command is valid the Result columns step reads The columns appear here once the command is valid., and where
neither a chart nor a grid has been switched on the Show as step reads Switch on a chart, a grid or both.

### Preview

The preview does not appear until the command is valid and a chart or a grid is switched on, until which point it reads
The preview appears once the command is valid and a chart or grid is switched on. When the Visualisation Registry has
Parameters, a form above the tile offers them, filled with their defaults, so the tile can be tried with other values by
clicking Run.

Neither the checking of the command nor the preview is recorded in the logging of executions, which is reserved for
recall.

{% comment %}SHOT id=visualisations-datasource-preview-step
     route=/visualisation
     steps=open-row:ExampleVisualisation, click:Edit, click:Edit tile ExampleBar, scroll-to:Preview
     frame=page
     state=the ExampleBar Datasource scrolled to the Preview step of the builder, with the form offering Percentage_Contribution_Greater_Than and Frequency_Greater_Than at their defaults beside Run, the status reading Ready with the number of rows and the time taken, and the tile drawn as a bar chart of Frequency and PercentageContribution for each activation rule name
     conveys=the Preview step runs the command with the Parameters of the Visualisation and draws the tile as it will be recalled
     alt=The Preview step of the Datasource builder for the ExampleBar Datasource, showing two parameter boxes and Run above a status of Ready and a bar chart of two series by activation rule name{% endcomment %}

![The Preview step of the Datasource builder for the ExampleBar Datasource, showing two parameter boxes and Run above a status of Ready and a bar chart of two series by activation rule name](visualisations-datasource-preview-step.png)

## Fields

The form is arranged in the groups Identity, Query, Layout and Audit. The Query group holds the builder.

| Value        | Description                                                                                                                                                                    | Example    |
|--------------|--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|------------|
| Name         | The title of the tile. Unique within the Visualisation Registry.                                                                                                               | ExampleBar |
| Active       | Whether the Datasource takes part in the Visualisation. Active is on for a new Datasource.                                                                                     | True       |
| Locked       | A locked Datasource cannot be edited or deleted.                                                                                                                               | False      |
| SQL command  | The SQL to be executed, with Parameters added with the @ symbol.                                                                                                               |            |
| Show a chart | Draw the result as a chart, map or template. The Chart kind is then chosen and, where needed, which columns fill each role.                                                    | True       |
| Show a grid  | Include a grid containing the full dataset returned by the SQL (up to 5,000 rows). Show a grid is on for a new Datasource.                                                     | True       |
| Priority     | The order of presentation of the Datasource tile, lowest first. It orders the tiles that have not been placed on the grid, and every tile on a screen too narrow for the grid. | 1          |
| Row span     | Given rows are unbounded, with the height of the rows specified in the Visualisation Registry, the number of rows that the tile should overlay.                                | 1          |
| Column span  | Given the number of columns specified in the Visualisation Registry, the number of those columns that should be taken up by this Datasource tile.                              | 3          |

On recall a tile always spans at least one row and one column, and never more columns than the Visualisation Registry
has.

## Arranging the tiles

The position and size of a tile are not typed in: they are set by arranging the tiles on the Visualisation itself. A
user who may write Datasources sees Edit above a Visualisation with tiles, and choosing it puts the tiles on a dotted
grid with their charts drawn as they will be seen. The toolbar above the grid holds Add tile, Ask Jooby, Settings, Undo
and Redo, the View as buttons (Edit, Desktop, Tablet, Phone), and on the far side Discard changes, Done and Save layout.
A tile shows its controls (the move handle, the pencil, Duplicate, the trash button, the resize corner and its size in
columns by rows) only while the pointer is over it or it has the keyboard focus, and always on a touch screen, so a tile
at rest looks as it will on the dashboard.

* Drag a tile by its handle, at the top end of the tile, to move it, and drag the corner at its bottom end to resize it.
  Both snap to the cells of the grid, and the tile shows its size in columns by rows.
* With a tile focused, the arrow keys move it by one cell and Shift with the arrow keys resizes it by one cell. The new
  position is announced.
* A tile can be put in any free cell, leaving gaps. A tile dropped on another pushes it, and the tiles under it, down.
* A locked tile cannot be moved, resized or deleted, and the other tiles are arranged around it. A locked tile that has
  never been placed is shown in the cell it will flow into, and moves with the free cells as the other tiles are
  arranged, so the editor shows the same arrangement as the saved dashboard.
* Add tile creates a new Datasource in the first free cell, as a grid of a single message to be replaced by editing its
  SQL. Duplicate, on a tile, creates a copy with the same SQL, chart and mapping under a name ending in (copy). Both are
  saved at once, as a Datasource always is, and take their place in the arrangement when the layout is saved. A tile is
  seen by whoever can see its Visualisation, as described
  in [Visualisations Security Policy](../SecurityPolicy/index.html).
* The trash button deletes a tile, and asks for a second press to confirm.
* A resized tile is drawn again at its new size.
* Save layout saves the position, size and order of every tile in one step, so a layout is saved whole or not at all.
  Discard changes returns to the arrangement last saved. Done is available once there are no unsaved changes. If someone
  else has changed one of the tiles since the Visualisation was opened, the layout is refused and a Reload button shows
  their changes before arranging again.

Each tile placed this way holds a start column and a start row. A tile that has never been placed has neither, and is
flowed into the first free cell in Priority order, which is how a tile always was laid out. The first time a layout is
saved every tile is placed, and the Priority of each is renumbered into reading order, row by row, so that a narrow
screen shows the tiles in the order they appear on the grid. Saving a layout leaves the SQL, the chart and the name of
every tile as they were, and each saved tile has a new Version.

### Editing a tile in place

The pencil on a tile adds a step to the story of the page, after the dashboard, with an address of its own that can be
bookmarked or shared, and the Back button of the browser returns to the dashboard. The step has two sections. Query and
display holds the name and the whole of the Datasource builder: the SQL with its live check, the columns, the chart or
grid and a preview that is drawn as the SQL is typed. Details and access holds the rest of the Datasource record: its
description, Active and Locked, priority, version history and runs. Save tile saves the first section and returns to the
dashboard, where the tile is drawn again from the saved result. Someone else having changed the tile in the meantime is
reported and nothing is overwritten. A locked tile opens read-only. Settings, on the toolbar, adds a step of the same
kind for the Visualisation itself, and Details, on a Parameter's editing row, does so for the Parameter: its name, where
it is shown, the columns, column width and row height of its canvas, its roles and its version history. Roles are held
by the Visualisation only. Leaving a step with changes that have not been saved asks first. Arrangement changes that
have not yet been saved are kept while a tile is edited.

### Parameters while arranging

Where the user may write Parameters, the Parameters strip at the top of the dashboard shows, while arranging, the number
of tiles whose SQL uses each Parameter, or that no tile uses it. A name written in a tile's SQL as @name that is not
declared as a Parameter is offered as a Declare button, which opens the inline editor with the name filled in and a type
guessed from the name (a name ending in date or time is a date and time, a name beginning is or has is a flag, a name
ending in count or limit is an integer, a name containing amount or score is a decimal, and anything else is text); the
Parameter is created on Save. Add parameter and each Parameter's pencil open the same editor, as described
in [Visualisation Parameters](../Parameters/index.html). Text in quotes is not read as a Parameter.

### Asking Jooby

Ask Jooby is the quickest way to author a dashboard, and it needs no form: press Ask Jooby on the toolbar to open the
Ask Jooby panel and say what you want, in your own words, as you would to a colleague. A new tile ("alerts per day for
the last 30 days, by channel"), a change to a tile ("make it weekly", "show it as a bar chart") and a whole dashboard
("a fraud operations overview with alert volume and the review queue") are all asked the same way. Ask Jooby is told
which Visualisation is being edited, the tiles on it, so "this one" and "the second tile" are understood.

Ask Jooby drafts under the user's own permissions, so a table the user may not read is never offered, and it checks the
SQL and shows a preview and the chart it chose before anything is saved. It asks for approval in the chat before it
creates, changes or deletes a tile or a Parameter. When it has made a change, the tiles and Parameters on the page are
read again as the change is announced, so an approved tile appears on the canvas without the page being reloaded. An
arrangement that has not been saved is kept, and the changed tiles are not drawn over it until it is saved or discarded.

### Undo, redo and viewing at other widths

Undo and Redo, and Ctrl+Z with Ctrl+Y or Ctrl+Shift+Z, step back and forward through the moves and resizes made since
the last save. Adding or deleting a tile happens at once on the server, so it starts the history again. The Desktop,
Tablet and Phone buttons of the toolbar show the saved arrangement at that width, which is how the narrower layouts
stack the tiles, and Edit returns to the canvas with the unsaved changes as they were. A Visualisation with no tiles can
be arranged, which is how the first tile is added.

## Validation

A Datasource must show a chart, a grid or both, and its SQL must be valid. For as long as that is not the case the form
states Complete the display before saving: the SQL must be valid and a chart or grid chosen, and saving is held back.

A Datasource is furthermore validated in the server, and is rejected where:

* The Name is empty, is longer than 256 characters, or is already in use by another Datasource of the Visualisation
  Registry, without regard to case.
* The SQL command is empty or is longer than 65,536 characters.
* Priority, Row span or Column span is less than 0.
* Neither a chart nor a grid is switched on.
* A template is longer than 65,536 characters, is empty where the Chart kind is Template, or is not valid.
* A column is assigned to more than one chart role, or a role is assigned twice.

Upon saving, the SQL is tested again against the reporting database, the columns, with their data types, are recorded,
and the chart column assignments are checked against the columns the SQL really returns.

## The grid

With only the grid switched on the tile shows the response of the SQL as a grid filling the tile. Numbers are right
aligned, dates are shown in the language of the page, flags are shown as Yes or No and columns holding arrays are shown
as comma separated lists. The grid shows 10 rows to a page, and can be sorted by clicking the heading of a column.

The grid of a tile has no filter box and no export control: the tile passes neither to the grid, and the data is read as
it is shown.

When a chart is switched on as well, the chart takes the top of the tile and the grid appears beneath it. The reason to
have both in the same tile is to reuse the SQL and present a chart's raw data alongside the chart. When the grid is
switched off none of the rows are sent to the browser.

The grid shows the columns in the order the SQL returns them, which is the order of the SELECT list; there is no setting
for the order of the columns, and the columns of a tile's grid cannot be dragged into another order. To change the
order, change the SQL.

A column can be left out of the grid with its In grid button in the Result columns step, which reads Shown for a column
in the grid and Hidden for one left out; pressing it switches the column, and the preview is drawn again at once. The
button is there only while Show a grid is on, and is disabled on a locked Datasource. A hidden column is still returned
by the SQL and still drawn by the chart, which makes it the place for a column the chart needs but the grid does not,
such as a sort key or a coordinate. It is left out on the server, so its values are not sent to the browser in the grid.
The choice is saved with the Datasource, one flag on each of its columns, and a column that the SQL no longer returns is
forgotten; naming a column the SQL does not return is refused on saving with The grid hides the column "Gamma", which
the SQL command does not return. The Models: Machine Learning dashboard of the default library shows one: its Variable
correlation with the outcome tile draws Variable against Correlation and keeps Rank, by which its SQL orders the rows,
out of the grid.

{% comment %}SHOT id=visualisations-datasource-in-grid
     route=/visualisation
     steps=open-row:Models: Machine Learning, click:Edit, click:Edit tile Variable correlation with the outcome, wait-for:Command is valid, scroll-to:Result columns
     frame=section:Result columns
     state=the Result columns step of the builder for a Datasource with Show a grid switched on, each column of the SQL on a row in the order of the SELECT with its position, name, type and role, and the In grid column reading Shown for Variable and Correlation and Hidden for Rank, by which the SQL orders the rows
     conveys=each column of the SQL can be kept in the grid or left out of it, in the order of the SQL
     alt=The Result columns grid of the Datasource builder with an In grid column holding a Shown or Hidden button on each result column{% endcomment %}

![The Result columns grid of the Datasource builder with an In grid column holding a Shown or Hidden button on each result column](visualisations-datasource-in-grid.png)

Given the use of parameter queries and the validation of SQL on save, the prospect of errors during execution is
minimised (although execution performance is available, with each Datasource execution being logged, as described
in [Logging in Visualisation Datasource](../Logging/index.html)).

## Permissions and security

Creating, changing and deleting a Datasource, checking and previewing its SQL in the builder requires permission 33,
Read Write Visualisation Datasource. A user without it receives 403, and an unauthenticated request receives 401.

Reading the active Datasources of a Visualisation Registry for the purposes of recall requires permission 33, permission
28, View Visualisation Directory, or permission 1, Read Write Case, and the Datasources are returned only where their
Visualisation is available to the user. The SQL of a Datasource is returned only to a user holding permission 33, and it
is otherwise withheld, such that a user recalling a Visualisation is never given the SQL behind a tile.
