---
layout: default
title: Main Menu Navigation
nav_order: 2
parent: Navigation
---

# Main Menu Navigation

Navigation in the Jube platform is centred around a Menu, where each Menu item will redirect the user to a specific page
to administer Jube. The Menu is presented down the side of every page once authenticated, and it is accompanied by a bar
across the head of the page, henceforth the shell, which carries the functions that are common to all pages:
notifications, the theme, the language, the tenant and the account.

Throughout this documentation, navigation is given in words as a path through the Menu. For example, navigating to the
page for the administration of users would be referred to as navigate to Administration >> Platform >> Security, which
is to say firstly expanding the Administration menu item, then clicking the Platform hub, then opening its Security
card. The functionality of each page is detailed individually in this documentation.

It should be noted that the Menu is shallow. The configuration of a model, which is to say Request XPath, Lists,
Dictionaries, Activation Rules and the many other child objects, is not a matter of sub menu items, rather these are
reached from the model itself, having navigated to Models and opened a model, as described
in [Parent Objects](../ParentObjects/index.html) and [Child Objects](../ChildObjects/index.html).

{% comment %}SHOT id=navigation-main-menu-shell
     route=/models
     steps=open-menu:Administration
     frame=viewport
     state=the Models page with the Menu down the side, the Administration item expanded to show its sub menu items, and the bar across the head of the page showing the page label, the notification bell, the Resources button, the account button and the tenant switcher
     conveys=every page shares one Menu and one shell, and the Menu is a short list with a single expandable item
     alt=The Jube user interface showing the Menu down the side with Administration expanded, and the bar across the head of the page with the notification bell, account button and tenant switcher{% endcomment %}

![The Jube user interface showing the Menu down the side with Administration expanded, and the bar across the head of the page with the notification bell, account button and tenant switcher](navigation-main-menu-shell.png)

## The Menu

The Menu is presented in the order as follows, with a Menu item being presented only where the user is permitted. An
item is revealed where the user holds any one of the permissions given, a permission being granted to a role as
described in [Permissions](../../Configuration/Administration/Permissions/index.html):

| Title          | Description                                                                                                                                                                                                                                                                                                                                     | Address                 | Permissions that reveal it                                                                   |
|----------------|-------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|-------------------------|----------------------------------------------------------------------------------------------|
| Ask Jooby      | The conversational assistant, as described in [Ask Jooby](../../AskJooby/index.html). It is the page presented upon signing in.                                                                                                                                                                                                                 | `/ask-jooby`            | None, it is presented to every user.                                                         |
| Cases          | Cases is the case management system that can output work to end users, as the result of Activation Rules having matched.                                                                                                                                                                                                                        | `/cases`                | 1, Read Write Case.                                                                          |
| Override       | Override, the Overrides tab of Models, allows an end user, for example a customer service agent, to stop Activation Rules triggering for a given entity, for example an account number, without necessitating the updating of the underlying Activation Rule. It was formerly titled Suppression, and it is an alternative to Lists.            | `/models?tab=overrides` | 2, Read Write Suppression.                                                                   |
| Models         | The specification of models in Jube. Examples of models might be Fraud Prevention, Advertising Technology, Credit Risk Analysis and Intrusion Detection. One example concept is that data is aggregated around an Entity identifier, such as an Account number. Opening a model reveals a large amount of configuration, documented separately. | `/models`               | Any of 3 to 26, 37, 40, 45 to 48, 60, 73 and 74, as set out below.                           |
| Visualisation  | Visualisation allows for the presentation of reports which are created and edited in Visualisation itself, allowing end users to retrieve reports on a self-serve basis under their existing authentication and authorisation.                                                                                                                  | `/visualisation`        | 28, View Visualisation Directory.                                                            |
| Graph          | The presentation of the graphs of entities and their relationships which have been created in Administration >> Data and integration >> Graph, as described in [Graph](../../Configuration/Graph/index.html).                                                                                                                                   | `/graph`                | 49, View Graph.                                                                              |
| Sanctions      | Sanctions allows the manual lookup of names against multi part strings (e.g. ROBERT MUGABE) stored in Jube. Sanctions are supported on a real-time basis, direct API and manual basis.                                                                                                                                                          | `/sanctions`            | 29, View Sanction.                                                                           |
| Svirfd         | The manual lookup of an IP address for IP intelligence, as described in [Svirfd](../../Configuration/Svirfd/index.html).                                                                                                                                                                                                                        | `/svirfd`               | 72, View Svirfd.                                                                             |
| Watcher        | The Watcher is a real-time streaming interface showing instances of transactions or events having matched upon an Activation Rule. If a Latitude and Longitude is configured and available in Request XPath, the event will be plotted to the map using the colours specified in the rule.                                                      | `/watcher`              | 30, View Watcher.                                                                            |
| Administration | Access to the administrative functions such as Authentication (Users), Authorisation (Roles and Permissions), Tenants, performance monitoring and the processes. It is the only Menu item to expand into sub menu items, being the five hubs set out below.                                                                                     |                         | Any of 6, 18, 31 to 36, 38, 44, 49 to 51, 78 to 82 and 85 to 91, or the user being landlord. |

Lists and Dictionary are no longer items in the Menu, being child objects of a model, and they are reached by navigating
to Models, opening the model, then the Lists or Dictionary hub card. The purpose that positioning served, the delegating
of this otherwise administrative function to customer service orientated roles, is retained by permission instead,
keeping in mind that permission 3, Read Write List, or permission 4, Read Write Dictionary, is sufficient on its own to
reveal the Models menu item.

The Models menu item is revealed by any one of the permissions as follows:

| Permission | Name                                |
|------------|-------------------------------------|
| 3          | Read Write List                     |
| 4          | Read Write Dictionary               |
| 5          | Allow Synchronisation               |
| 6          | Read Write Model                    |
| 7          | Read Write Request XPath            |
| 8          | Read Write Inline Function          |
| 9          | Read Write Inline Script            |
| 10         | Read Write Gateway Rule             |
| 11         | Read Write Sanction                 |
| 12         | Read Write TTL Counter              |
| 13         | Read Write Abstraction Rule         |
| 14         | Read Write Abstraction Calculation  |
| 15         | Read Write HTTP Adaptation          |
| 16         | Read Write Exhaustive               |
| 17         | Read Write Activation Rule          |
| 18         | Read Write Case Workflow            |
| 19         | Read Write Cases Workflows Status   |
| 20         | Read Write Case Workflow XPath      |
| 21         | Read Write Cases Workflow Form      |
| 22         | Read Write Cases Workflow Action    |
| 23         | Read Write Cases Workflow Display   |
| 24         | Read Write Cases Workflow Macro     |
| 25         | Read Write Cases Workflow Filter    |
| 26         | Read Write Reprocessing Rule        |
| 37         | Read Write Tags                     |
| 40         | View Entity Analysis Model Sampling |
| 45         | View Pending Approvals              |
| 46         | Advanced Analytics Recall           |
| 47         | Advanced Analytics Promote Model    |
| 48         | Advanced Analytics                  |
| 60         | View Model Integrity                |
| 73         | Trigger Reprocessing Run            |
| 74         | Stop or Delete Reprocessing Run     |

The table of models is served to a holder of any of the permissions that reveal the Models item: 1, 3 to 26, 37, 40, 45
to 48, 60, 73 and 74. The menu item and the table are held to the same list, so a user is not shown the item and then
refused the table.

## The Administration sub menu

The Administration menu item is expanded by clicking upon it, and it remains expanded while any of its pages is open. It
holds five hubs and nothing else. A hub is one Menu item that opens a page of cards, the cards being grouped under
Records, Reports and monitors, and Tools, and each card opening one of the administrative pages. A card is presented
only where the user is permitted to open its page, a hub is presented only where at least one of its cards is, and the
Administration menu item itself is not presented where none of its hubs would be. The find box at the head of a hub
narrows the cards by title or description.

Jube is multi-tenanted, and a user of the tenant that is landlord has charge of the installation as a whole, as
described in [Multi Tenancy](../../Concepts/MultiTenancy/MultiTenancyConcepts/index.html). It follows that several of
the cards are a matter for the landlord only and cannot be granted by permission.

{% comment %}SHOT id=navigation-processes-hub
     route=/administration/hubs/processes
     steps=none
     frame=page
     state=the Processes hub of Administration, with the cards of the process pages grouped under Records and Reports and monitors, and the find box above them
     conveys=an Administration hub is one page of grouped cards, each of which opens one administrative page, rather than a long list of Menu items
     alt=The Processes hub with a find box above cards for Process definitions, Working hours, Process instances, Process status and Process map{% endcomment %}

![The Processes hub with a find box above cards for Process definitions, Working hours, Process instances, Process status and Process map](navigation-processes-hub.png)

The other four hubs are laid out in the same way.

{% comment %}SHOT id=navigation-platform-hub
     route=/administration/hubs/platform
     steps=none
     frame=page
     state=the Platform hub of Administration, with the cards Tenants, Security, Telemetry settings and Performance, and the find box above them
     conveys=the Platform hub is laid out as the Processes hub is, one card for each administrative page of the platform
     alt=The Platform hub with a find box above cards for Tenants, Security, Telemetry settings and Performance{% endcomment %}

![The Platform hub with a find box above cards for Tenants, Security, Telemetry settings and Performance](navigation-platform-hub.png)

{% comment %}SHOT id=navigation-data-hub
     route=/administration/hubs/data
     steps=none
     frame=page
     state=the Data and integration hub of Administration, with the cards Graph, Inbound queue and Sanctions loader, and the find box above them
     conveys=the Data and integration hub is laid out as the Processes hub is, one card for each page that sets up or watches the movement of data
     alt=The Data and integration hub with a find box above cards for Graph, Inbound queue and Sanctions loader{% endcomment %}

![The Data and integration hub with a find box above cards for Graph, Inbound queue and Sanctions loader](navigation-data-hub.png)

{% comment %}SHOT id=navigation-governance-hub
     route=/administration/hubs/governance
     steps=none
     frame=page
     state=the Governance hub of Administration, with the cards Model governance, Preservation, Erasure and subject access, Case key risk ratings and Case triage replay, and the find box above them
     conveys=the Governance hub is laid out as the Processes hub is, one card for each page of oversight, retention and review
     alt=The Governance hub with a find box above cards for Model governance, Preservation, Erasure and subject access, Case key risk ratings and Case triage replay{% endcomment %}

![The Governance hub with a find box above cards for Model governance, Preservation, Erasure and subject access, Case key risk ratings and Case triage replay](navigation-governance-hub.png)

{% comment %}SHOT id=navigation-ask-jooby-hub
     route=/administration/hubs/askJooby
     steps=none
     frame=page
     state=the Ask Jooby hub of Administration, with the cards Ask Jooby settings and Ask Jooby conversations, and the find box above them
     conveys=the Ask Jooby hub is laid out as the Processes hub is, one card for each page that governs or watches Ask Jooby
     alt=The Ask Jooby hub with a find box above cards for Ask Jooby settings and Ask Jooby conversations{% endcomment %}

![The Ask Jooby hub with a find box above cards for Ask Jooby settings and Ask Jooby conversations](navigation-ask-jooby-hub.png)

| Hub                  | Address                           | Description                                                                                                                                                                                               |
|----------------------|-----------------------------------|-----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Platform             | `/administration/hubs/platform`   | Tenants, security, environment settings, telemetry settings, the performance of the platform and the platform hold.                                                                                       |
| Data and integration | `/administration/hubs/data`       | graphs with entity resolution, the inbound queue and the sanctions loader.                                                                                                                                |
| Governance           | `/administration/hubs/governance` | Model governance, preservation, erasure and subject access, entity risk ratings, and case triage replay.                                                                                                  |
| Processes            | `/administration/hubs/processes`  | Process definitions and the process editor, the working hours that due times are counted in, instances, status and the map, as described in [Processes](../../Configuration/Models/Processes/index.html). |
| Ask Jooby            | `/administration/hubs/askJooby`   | The settings of Ask Jooby and the conversations held with it, with their runs.                                                                                                                            |

The cards of each hub are as follows.

| Hub                  | Card                       | Kind    | Description                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                   | Address                                   | Revealed by                                                                                                                       |
|----------------------|----------------------------|---------|-------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|-------------------------------------------|-----------------------------------------------------------------------------------------------------------------------------------|
| Platform             | Tenants                    | Records | The creation and administration of tenants, as described in [Enabling Multi Tenancy and Switching](../../Concepts/MultiTenancy/EnablingMultiTenancyAndSwitching/index.html).                                                                                                                                                                                                                                                                                                                                                                                                  | `/administration/tenants`                 | Landlord only.                                                                                                                    |
| Platform             | Security                   | Records | Users, Roles and Permissions, together with the audit of sign-in and sign-out, as described in [Administration](../../Configuration/Administration/index.html).                                                                                                                                                                                                                                                                                                                                                                                                               | `/administration/security`                | Landlord, or any of 34, Read Write Security Role, 35, Read Write Security User, and 36, Read Write Security Role User Permission. |
| Platform             | Environment settings       | Records | The settings each running instance reports and the overrides a landlord can set for them, as described in [Environment Settings](../../Configuration/Administration/EnvironmentSettings/index.html).                                                                                                                                                                                                                                                                                                                                                                          | `/administration/environment-settings`    | Landlord only.                                                                                                                    |
| Platform             | Telemetry settings         | Records | The configuration of what is sent to OpenTelemetry, as described in [OpenTelemetry Log Counter](../../Concepts/API/OpenTelemetryLogCounter/index.html) and [OpenTelemetry Exclude](../../Concepts/API/OpenTelemetryExclude/index.html).                                                                                                                                                                                                                                                                                                                                       | `/administration/telemetry`               | Landlord only.                                                                                                                    |
| Platform             | Performance                | Reports | The monitoring of the performance of the engine, the database, the cache and the infrastructure, presented in [Data Grids](../DataGrid/index.html).                                                                                                                                                                                                                                                                                                                                                                                                                           | `/administration/performance`             | Landlord only.                                                                                                                    |
| Platform             | Platform hold              | Tools   | The switch that holds the transaction flow and every background task so that the database or the cache can be migrated, with what every node reports, as described in [Platform Hold](../../Configuration/Administration/PlatformHold/index.html).                                                                                                                                                                                                                                                                                                                            | `/administration/platform-hold`           | Landlord only.                                                                                                                    |
| Data and integration | Graph                      | Records | The graphs presented in Graph and their edges, and entity resolution, the confirming or rejecting of pairs of graph nodes that may be the same real-world entity, as described in [Entity Resolution](../../Configuration/Graph/EntityResolution/index.html).                                                                                                                                                                                                                                                                                                                 | `/administration/graphs`                  | 49, View Graph, 50, Author Graph, or 51, Resolve Graph Entities and Patterns.                                                     |
| Data and integration | Inbound queue              | Reports | The transactions waiting to be processed, and those set aside having failed too often, as described in [Ingestion](../../Concepts/Ingestion/index.html).                                                                                                                                                                                                                                                                                                                                                                                                                      | `/administration/queue`                   | 6, Read Write Model.                                                                                                              |
| Data and integration | Sanctions loader           | Tools   | The loading of sanctions lists, as described in [Sanctions Loader](../../Configuration/Sanctions/SanctionsLoader/index.html).                                                                                                                                                                                                                                                                                                                                                                                                                                                 | `/administration/sanctions-loader`        | Landlord only.                                                                                                                    |
| Governance           | Model governance           | Reports | The register of every model with its owner, model risk tier, review, drift and last approval, as described in [Governing and Monitoring a Model](../../Configuration/Models/GoverningAndMonitoring/index.md).                                                                                                                                                                                                                                                                                                                                                                 | `/administration/governance`              | 6, Read Write Model.                                                                                                              |
| Governance           | Preservation               | Tools   | Snapshots, and the import and export of configuration, as described in [Preservation](../../Configuration/Preservation/index.html).                                                                                                                                                                                                                                                                                                                                                                                                                                           | `/administration/preservation`            | 38, Allow Preservation Import and Export.                                                                                         |
| Governance           | Erasure and subject access | Tools   | The erasure and the export of the data held for a subject, as described in [Retention](../../Concepts/Retention/index.html).                                                                                                                                                                                                                                                                                                                                                                                                                                                  | `/administration/erasure`                 | Either of 78, Request Erasure and Export Subject Data, and 79, Approve Erasure.                                                   |
| Governance           | Case key risk ratings      | Tools   | The register of rated case keys, with the proposals waiting for approval and the reviews due, as described in [Working Entity Ratings](../../Configuration/CaseManagement/WorkingEntityRatings/index.md).                                                                                                                                                                                                                                                                                                                                                                     | `/administration/entity-risk`             | Either of 18, Read Write Case Workflow, and 80, Approve Entity Risk Ratings.                                                      |
| Governance           | Case triage replay         | Tools   | The running of the case triage agent over closed cases, without the outcome being revealed to it, for the purposes of comparing versions of the agent by how often they agreed with the analyst.                                                                                                                                                                                                                                                                                                                                                                              | `/administration/replay`                  | 18, Read Write Case Workflow.                                                                                                     |
| Processes            | Process definitions        | Records | Upload, version and approve the definitions of processes.                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                     | `/administration/processes`               | Either of 44 and 81.                                                                                                              |
| Processes            | Working hours              | Records | The working days, hours and holidays that due times in working hours are counted in, as described in [Working hours](../../Configuration/Models/Processes/OperatorsGuide/index.html#working-hours).                                                                                                                                                                                                                                                                                                                                                                           | `/administration/working-hours`           | 85, Administer Process Hooks.                                                                                                     |
| Processes            | Process instances          | Reports | The search page for every process Jube has started, running or finished.                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                      | `/administration/processes/instances`     | 82.                                                                                                                               |
| Processes            | Process status             | Reports | The health of the process engine, the backlog and the emissions.                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                              | `/administration/processes/status`        | 86, View Process Monitoring.                                                                                                      |
| Processes            | Process map                | Reports | Every status, form, macro, action and hook of each case workflow with the process attached.                                                                                                                                                                                                                                                                                                                                                                                                                                                                                   | `/administration/processes/map`           | 82.                                                                                                                               |
| Ask Jooby            | Ask Jooby settings         | Records | The limits, retrieval, validation and model settings of Ask Jooby, with the value in force, its source and a version history that can be reverted, as described in [Settings and Run Limits](../../AskJooby/Administering/Settings.html). The page has a second tab, Prompt additions, described in [Prompt Additions](../../AskJooby/Administering/PromptAdditions.html).                                                                                                                                                                                                    | `/administration/ask-jooby-settings`      | 87 or 88.                                                                                                                         |
| Ask Jooby            | Ask Jooby conversations    | Reports | Every conversation held with Ask Jooby in the tenant, whoever started it, including the conversations a user has deleted and those started by the case narrative, the case triage and the agent steps of processes, searched by the words used or by what their runs did and opened to be read, and every run of each with how it ended, what it cost, its run health and health badges, the tree of specialists it sent out and the path it took against its plan, as described in [Ask Jooby conversations and runs](../../AskJooby/Administering/ConversationSearch.html). | `/administration/ask-jooby/conversations` | 89, Read Ask Jooby Runs, 90, Control Ask Jooby Runs, or 91, Read Ask Jooby Conversations.                                         |

A page opened from a card shows the Administration path above it, as Administration, then the hub, then the page, and
the hub is highlighted in the Menu.

The Menu is a matter of presentation only, and the hiding of a Menu item is not what protects the page. Permissions are
evaluated in the server upon each request, keeping in mind that the user interface is a fascia of the API, so navigating
directly to the address of a page whose Menu item is not presented will return a page that is refused its data.

## The shell

The bar across the head of the page is common to every page, and it is presented in the order as follows:

| Element           | Description                                                                                                                                                                                                                                                                                                                                                     |
|-------------------|-----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Toggle navigation | Hides and restores the Menu. The choice is remembered by the browser. On a narrow screen, such as that of a mobile telephone, the Menu is instead drawn over the page, and it closes upon navigating.                                                                                                                                                           |
| Jube              | The Jube wordmark, which navigates to Ask Jooby.                                                                                                                                                                                                                                                                                                                |
| Page label        | The title of the page that is open, for example Models, which is also the title of the browser tab.                                                                                                                                                                                                                                                             |
| Ask Jooby         | Beside the page label. Opens the Ask Jooby assistant over the right of the page that is open, such that a question can be asked in the context of that page, and closes it again; Escape closes it too. A ring and a dot show that it is open. It is not presented on the Ask Jooby page itself.                                                                |
| Command palette   | The search bar towards the right of the shell, in which the name of any action or page is typed and run with Enter. The keys that reach it, Control and K, are shown inside it. It also offers the list of the keyboard shortcuts of the page, which the question mark opens, and the documentation. See [Keyboard Shortcuts](../KeyboardShortcuts/index.html). |
| Notifications     | The notification bell, described below.                                                                                                                                                                                                                                                                                                                         |
| Account           | The account menu, described below, which also holds the theme switcher and the language switcher.                                                                                                                                                                                                                                                               |
| Tenant            | The tenant switcher, described below, presented to a landlord only.                                                                                                                                                                                                                                                                                             |

### Notification bell

The notification bell carries a count of the notifications that have not been read. Clicking the bell presents the
Notifications panel, listing each notification with its title, its severity as Info, Warning or Error, the date and time
it was raised, and a line of detail. Clicking a notification marks it as read and, where the notification relates to a
case, navigates to that case. Mark all read marks every notification as read in one action.

Notifications are pushed to the page as they are raised, and for the avoidance of doubt the list is also fetched afresh
each minute and whenever the browser tab regains focus. The notifications raised are as follows:

| Notification                                    | Relates to                                                                                                                                           |
|-------------------------------------------------|------------------------------------------------------------------------------------------------------------------------------------------------------|
| A case breached its service level               | The case, naming the measure breached: time to first view, time to ownership, time to resolution or time in status.                                  |
| Rescreening found new possible sanction matches | The number of new matches found.                                                                                                                     |
| The state of a case workflow                    | The number of cases open, unheld, past a service level and closed in the last day.                                                                   |
| The score of a model has drifted significantly  | The model and score, with the PSI, as described in [Governing and Monitoring a Model](../../Configuration/Models/GoverningAndMonitoring/index.html). |
| Case key risk ratings are due a review          | The number of ratings due.                                                                                                                           |
| A regulatory report on a case awaits approval   | The case.                                                                                                                                            |
| A regulatory report on a case was decided       | The case, and the decision.                                                                                                                          |
| The FIU has answered the report on a case       | The case, and the answer.                                                                                                                            |

### Theme switcher

The theme switcher is held in the account menu, and it is also presented on the sign-in page. It offers three choices:
System, which follows the preference of the operating system for a light or dark appearance, Light and Dark. The choice
is remembered by the browser, which is to say that it belongs to the browser and not to the user, and will need to be
made again in another browser.

### Language switcher

The language switcher sits beside the theme switcher in the account menu, and on the sign-in page, such that the
language can be chosen before authentication. It shows the code of the language in use, and upon being clicked lists the
ten languages available, each in its own name:

| Code | Language         | Direction     |
|------|------------------|---------------|
| EN   | English          | Left to right |
| PL   | Polski           | Left to right |
| AR   | العربية          | Right to left |
| KA   | ქართული          | Left to right |
| ID   | Bahasa Indonesia | Left to right |
| SV   | Svenska          | Left to right |
| UR   | اردو             | Right to left |
| HI   | हिन्दी               | Left to right |
| FR   | Français         | Left to right |
| ES   | Español          | Left to right |

Upon a language being chosen the page is translated in place, without being reloaded. For Arabic and Urdu the layout is
mirrored to read from right to left, which is to say that the Menu moves to the other side of the page. The language is
also passed to the server with each request, such that the labels and descriptions generated in the server, and the
validation messages, follow the language chosen, with anything not having a translation being shown in English. As with
the theme, the choice is remembered by the browser.

### Tenant switcher

The tenant switcher is presented to a landlord only, and it shows the name of the tenant in which the landlord is
presently working. Clicking it presents a box to search the tenants by name, with the matching tenants listed beneath
and the present tenant marked. No more than 50 tenants are listed at once, and where there are more the search needs to
be narrowed by typing further.

Upon a tenant being chosen, the landlord is moved to that tenant and the page is reloaded, henceforth everything
presented, and everything changed, belongs to the tenant chosen. Switching between tenants is described further
in [Enabling Multi Tenancy and Switching](../../Concepts/MultiTenancy/EnablingMultiTenancyAndSwitching/index.html).

### Account menu

The account button shows the name of the user signed in. Clicking it presents the account menu, which holds:

* Signed in as, followed by the name of the user.
* The theme switcher and the language switcher, as described above.
* Sign out, which ends the session as described in [Authentication](../Authentication/index.html).

{% comment %}SHOT id=navigation-main-menu-account-menu
     route=/models
     steps=open-menu:Administrator
     frame=viewport
     state=the Models page with the account menu open beneath the account button in the bar at the head of the page, showing Signed in as Administrator, the theme switcher, the language switcher and Sign out
     conveys=the account menu hangs from the account button and holds the theme and language switchers alongside Sign out
     alt=The Models page with the account menu open at the head of the page, showing Signed in as Administrator, the theme and language switchers and Sign out{% endcomment %}

![The Models page with the account menu open at the head of the page, showing Signed in as Administrator, the theme and language switchers and Sign out](navigation-main-menu-account-menu.png)

## Permissions and security

The Menu is assembled in the browser from the permissions of the user, which are returned by `GET /api/Me` alongside the
name of the user, the tenant and whether the user is landlord. A Menu item that names no permission, of which Ask Jooby
is the only one, is presented to every user. A Menu item naming permissions is presented where the user holds any one of
them. A card marked for the landlord only is never presented to any other user, whatever permissions that user holds,
while a landlord is presented with the Security card irrespective of the permissions held. For the remaining cards a
landlord is treated as any other user, and must hold a permission that reveals the card. An Administration hub is
presented where at least one of its cards is.
