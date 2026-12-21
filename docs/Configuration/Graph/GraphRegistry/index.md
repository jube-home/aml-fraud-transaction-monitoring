---
layout: default
title: Graph Registry
nav_order: 2
parent: Graph
grand_parent: Configuration
---

# Graph Registry

A Graph Registry is the configuration of one graph: its name, how it opens, who may see it, and the edge definitions
from which its links are derived. Nothing is drawn, and nothing is built, until at least one active Graph Registry with
at least one active edge exists.

The terms used on this page (node, edge, hop, hub, half-life, kind prior, hard link) are introduced
in [Graph Concepts](../Concepts/index.html), which should be read first.

The question the administrator is answering is as follows: in which model do the transactions show that two things are
connected, and which two fields name them? A graph is a list of edges; an edge states that in one model one field is
connected to another; every distinct field is a node. It is a matter of naming fields, as the values are already stored
with every transaction.

## Where it lives

Navigate through the menu to Administration, then Data and integration, then Graph, which presents the page at
`/administration/graphs`. The page has two parts, chosen from two cards: Graphs, which lists the graphs of the tenant
with the columns Name and Active, and [Entity resolution](../EntityResolution/index.html), the review of nodes that may
be one real-world entity. A user permitted only one of the two is taken straight to it. Opening a graph presents its
form, its Roles, and beneath it the list of its Edges, each of which opens to a form of its own. Creating, changing and
deleting a graph or an edge follows the common manner described
in [Child Objects](../../../Navigation/ChildObjects/index.html).

A Graph Registry and its edges are not subject to approval. A change is saved at once and is taken up by the background
jobs at their next cycle, as described under Taking effect below.

{% comment %}SHOT id=graph-registry-record
     route=/administration/graphs
     steps=open-hub:Graphs, open-row:Demonstration payments network
     frame=record
     state=the Demonstration payments network opened on the Graph page, showing the Identity group with Name, Active, Locked and Shown in, the Defaults group with the default layout, hops, window days, render cap and hub policy, the Roles, and the Edges list with Pays, Shares device, Shares network, Shares email, Shares card and In case
     conveys=a graph is a name, a handful of defaults, the roles that may see it and a list of edge definitions
     alt=A Graph Registry record with its identity and default fields, its roles and a list of six edge definitions with their kind and their from and to keys{% endcomment %}

![A Graph Registry record with its identity and default fields, its roles and a list of six edge definitions with their kind and their from and to keys](graph-registry-record.png)

## The Archive Key requirement

The network is built from the Archive Keys of the transactions, which is to say from the fields of a model's Request
XPath that carry the Archive Key switch, in the Behaviour group of
the [Request XPath](../../Models/RequestXPath/index.html). It is the same switch upon which
the [Case Key Journal](../../CaseManagement/WorkingCaseKeyJournal/index.html) relies, and for the same reason: an
Archive Key is stored in an index of its own alongside each transaction, such that the transactions carrying a given
value can be found without reading every transaction.

It follows that every field named by an edge, being From, To and, for money flow, Amount, must be flagged Archive Key on
the model of the edge:

* The lists of From, To and Amount offer the fields of the chosen model, those flagged Archive Key first. A field not
  flagged is shown as `(not flagged Archive Key)`, and choosing it yields no edges.
* An edge is built from the transactions of its model alone. An edge listed under Any model, which names no model, is
  built from the transactions of every model of the tenant that carries both fields.
* An edge is made only where one transaction carries a value for both From and To. A transaction lacking either makes no
  edge, and is not an error.
* Flagging a field takes effect for transactions processed from that point onwards. Transactions stored beforehand carry
  no entry for the field and do not feed the graph through it.

For the demonstration network the fields AccountId, ToAccountId, FingerprintHash, MAC, Email, CreditCardHash and
AmountEUR of the default model are flagged Archive Key.

Two models feed the same node when their edges name the same node. A node is named after its field, hence an edge of
each of two models from a field named AccountId meets at the same nodes; where the two models name the same thing
differently, Join to a node that has another name brings them together.

## Graph fields

| Value          | Description                                                                                                                                                                                                                                                                                     | Default   | Limits                                                                    | Example                                      |
|----------------|-------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|-----------|---------------------------------------------------------------------------|----------------------------------------------|
| Name           | The name of the graph, as shown in the directory of the Graph page and at the head of the explorer.                                                                                                                                                                                             |           | Required, 256 characters, unique within the tenant without regard to case | Demonstration payments network               |
| Description    | An optional free text description of what the graph is for, of up to 500 characters, shown to investigators and read by Ask Jooby.                                                                                                                                                              |           | 500 characters                                                            | Payments between accounts, devices and cards |
| Active         | Whether the edges of the graph are built by the background jobs, and whether the graph can be shown in the directory or on a case. Active is off for a new graph and must be switched on.                                                                                                       | Off       |                                                                           | True                                         |
| Locked         | Whether the graph is protected from change and from deletion.                                                                                                                                                                                                                                   | Off       |                                                                           | False                                        |
| Shown in       | Where the graph is offered. Directory lists the graph on the Graph page for the roles granted to it. Case keeps it out of the directory, for a graph intended only as the Network section of cases. The edges are built either way, and a Case Workflow may point at a graph of either setting. | Directory | Directory or Case                                                         | Directory                                    |
| Default layout | The layout the canvas opens with: Force, which lets clusters form of their own accord; Radial, which arranges the neighbourhood in rings by hop around the seed; Flow, for the tracing of money from left to right; or Hierarchy, for ownership.                                                | Force     | One of the four                                                           | Force                                        |
| Default hops   | How many hops from the seed the neighbourhood is gathered to when no number is asked for, which is how the explorer opens until a hop count is chosen on its toolbar.                                                                                                                           | 2         | 1 to 3                                                                    | 2                                            |
| Time window    | How far back from the present the explorer opens: a unit (days, months of 30 days or years of 365 days) and a value, from 1 to 3650 days in all. Only edges with a transaction in the window are followed.                                                                                      | 30 days   |
| Render cap     | The most nodes drawn on the canvas before the remainder are gathered into clusters. A lower figure gives a cleaner picture and a higher one a fuller picture.                                                                                                                                   | 150       | 10 to 150                                                                 | 150                                          |
| Hub policy     | Whether the explorer opens with Show hubs off, Hidden, or on, Shown. The person exploring can switch it either way.                                                                                                                                                                             | Hidden    | Hidden or Shown                                                           | Hidden                                       |

The Audit group shows the Created date, Created user, Updated user, Updated date and Version, none of which can be
changed.

Hub policy is read by the explorer when it opens the graph: Hidden leaves hubs out and counts them, Shown includes them
from the start, and Show hubs in the explorer overrides it for the person exploring.

### Why the limits are what they are

Default hops is limited to 3 as each hop multiplies the number of nodes, and beyond three hops nearly everything is
connected to nearly everything. Render cap is limited to 150 as a picture of more nodes than this cannot be read, the
remainder being available in full through Explode. The Default window days of 30 reflects the period over which most
fraud and layering plays out, and a longer window should be chosen where slow patterns, such as dormant mule accounts,
are of interest.

## Roles

The Roles of a graph are the roles granted to it, and a grant does two things:

* It lists the graph in the directory of the Graph page for users of the role, where Shown in is Directory.
* It reveals the Restricted edges of the graph to users of the role.

A grant is not required to open a graph. A user holding a permission to view graphs, and who has the address of a graph
or a case that points at it, may open it without a grant, and is shown everything except its Restricted edges. A graph
with no roles granted is therefore absent from the directory for everyone.

The demonstration network is granted to the Administrator role.

## Edge fields

An edge, more exactly an edge definition, states one kind of link in one model. It is created in the Edges list of an
open graph, which is grouped by model, each group headed by the name of the model and its count of edges, and shows the
columns Model, Name, Active, Kind, From and To. From and To show the node each end is filed under with its icon, and
Name shows the icon of the link.

{% comment %}SHOT id=graph-registry-edges-list
     route=/administration/graphs
     steps=open-hub:Graphs, open-row:Demonstration payments network, open-hub:Edges
     frame=page
     state=the Demonstration payments network with its Edges list open, grouped under the model and under Any model for In case, each of the six edge definitions showing its Name with the link icon, its Active state, Kind, and From and To with their node icons, and an Open action
     conveys=a graph is defined by a short list of edge definitions grouped by model, each connecting one field to another
     alt=The Edges list of the Demonstration payments network grouped by model, each edge showing its name, state, kind and its From and To nodes with icons{% endcomment %}

![The Edges list of the Demonstration payments network grouped by model, each edge showing its name, state, kind and its From and To nodes with icons](graph-registry-edges-list.png)

The form is in five groups: Identity, Connects, Icons, Weight and Audit. A newcomer need complete only Identity and
Connects, as Icons may be left empty and the defaults of Weight give a network that can be drawn and explored.

### Identity

| Value       | Description                                                                                                                                                                                                                                | Default       | Limits                                                                   | Example       |
|-------------|--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|---------------|--------------------------------------------------------------------------|---------------|
| Name        | The name of the kind of edge, as shown on the edge, in the Edges filter of the explorer and in the legend. A short verb phrase reads best.                                                                                                 |               | Required, 256 characters, unique within the graph without regard to case | Shares device |
| Description | An optional free text description of what the kind of edge is for, of up to 500 characters, shown to investigators and read by Ask Jooby.                                                                                                  |               | 500 characters                                                           |               |
| Active      | Whether edges of this kind are built and shown. On for a new edge.                                                                                                                                                                         | On            |                                                                          | True          |
| Locked      | Whether the edge is protected from change and from deletion.                                                                                                                                                                               | Off           |                                                                          | False         |
| Kind        | Identity link, where the from node shares the to identifier and the link has no direction; Money flow, where the from node pays the to node and the link carries an amount; or Ownership, where the from node owns or directs the to node. | Identity link | One of the three                                                         | Identity link |

The choice of Kind comes to two questions. Does the link carry an amount that is to be followed and searched for
patterns? Then it is Money flow, and only Money flow is taken when following the money and by the patterns. Otherwise,
does the link have a direction worth drawing? Then it is Ownership, which is drawn with an arrow and is in every other
respect treated as an Identity link. Otherwise it is Identity link. The Kind should be settled before the edge is made
active, as the edges already built keep the kind they were built with.

### Connects

| Value                                | Description                                                                                                                                     | Default | Limits                                                  | Example                                 |
|--------------------------------------|-------------------------------------------------------------------------------------------------------------------------------------------------|---------|---------------------------------------------------------|-----------------------------------------|
| Model                                | The model whose transactions make the edge. From, To and Amount are fields of it, and are disabled until it is chosen. Changing it clears them. |         | Required                                                | Detailed Account Financial Transactions |
| From                                 | The field whose value is connected from, usually the account or customer.                                                                       |         | Required, a field of the model                          | AccountId                               |
| To                                   | The field whose value From is connected to, such as a device, an address or a beneficiary account.                                              |         | Required, a field of the model, and different from From | ToAccountId                             |
| Amount                               | Presented, and required, where Kind is Money flow. The numeric field holding the amount of the transaction.                                     |         | A field of the model                                    | AmountEUR                               |
| Minimum amount                       | Presented where Kind is Money flow. A transaction of less than this amount does not make an edge. Zero keeps everything.                        | 0       | Zero or more                                            | 0                                       |
| To is the same kind of thing as From | The To value is filed under the node of From, for example an account paying an account, so that chains connect.                                 | Off     |                                                         | On                                      |
| Join to a node that has another name | Presents From is the same as and To is the same as.                                                                                             | Off     |                                                         | Off                                     |
| From is the same as                  | A node this graph already has, under which From values are filed. Empty keeps the name of the field.                                            | Empty   |                                                         |                                         |
| To is the same as                    | The same for To. Not presented where To is the same kind of thing as From.                                                                      | Empty   |                                                         |                                         |

Under the switch To is the same kind of thing as From, a line draws the edge as it will be built: the icon and node From
is filed under, the icon and name of the link, an arrow where the Kind has a direction, and the icon and node of To.

A payment is the plain example of the first switch: the payer is in AccountId and the beneficiary in ToAccountId, yet
both are accounts. With it on, the beneficiary is filed as an AccountId node, such that an account receiving money and
the same account paying money onward are one node. Without it, the chain is broken at every beneficiary.

Through the API and the Ask Jooby tools the stored node names are the fields From node key and To node key. A caller
that sends neither of the two switches has both stored as sent.

### Icons

The Icons group gives the picture its symbols. Each of the three fields is a button showing the chosen icon and its
name, which opens a filter box and a grid of the icons offered. The first choice, Automatic, stores no icon.

| Value          | Description                                                                                                                                              | Default   |
|----------------|----------------------------------------------------------------------------------------------------------------------------------------------------------|-----------|
| From node icon | The icon drawn within the from node and in the legend for its kind of node. Automatic picks one from the name of the node, such as a bank for AccountId. | Automatic |
| To node icon   | The same for the to node.                                                                                                                                | Automatic |
| Icon name      | The icon drawn on the link itself and in the legend beside the name of the edge definition. Automatic draws a plain line.                                | Automatic |

Where two edge definitions give different icons to the same kind of node, the icon of the edge defined first prevails,
and the same icon is used wherever that kind of node is drawn. An icon that is not one offered is refused with The icon
is not one of the Lucide icons offered for the graph.

The supplied edge definitions of the demonstration network carry icons: accounts a landmark, devices a smartphone,
network addresses a router, email addresses an envelope, cards a credit card and cases a briefcase, with a banknote, a
smartphone, a wifi symbol, an envelope, a credit card and a briefcase on the links of Pays, Shares device, Shares
network, Shares email, Shares card and In case.

### Weight

The defaults of the Weight group serve to begin with.

| Value         | Description                                                                                                                                                                                                                                                                                                                                                                                                            | Default | Limits    | Example |
|---------------|------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|---------|-----------|---------|
| Half-life     | A unit (days, months of 30 days or years of 365 days) and a value, from 1 to 3650 days in all. The age at which an event behind the edge counts for half in the weight of the edge, counted back from the latest event on the same edge and not from the present. 90 days suits money flow and 180 days identity links.                                                                                                |
| Kind prior    | How much this kind of link is trusted, from 0 to 1: 1 for a hard identifier such as a national identity number, about 0.7 for payments, 0.4 for a shared device and 0.1 for a shared network address.                                                                                                                                                                                                                  | 1       | 0 to 1    | 0.4     |
| Hub threshold | The number of distinct from nodes above which a to node is a hub, and is thereafter not walked through unless asked. Left empty, the threshold is worked out automatically as the 99.9th percentile across the to nodes of the edge, and never less than 50, recalculated hourly.                                                                                                                                      | Empty   | 2 or more | 20      |
| Hard          | Whether the link is hard evidence of the same controller (a national identity number, a card, a bank account, a telephone number), in which case two nodes sharing the identifier are proposed as one entity under Entity resolution on the Graph page. Off, it is a soft link that stays a weighted edge. The switch is read by Entity Resolution alone and changes nothing in the weight or the drawing of the edge. | Off     |           | False   |
| Restricted    | Whether edges of this kind are shown only to the roles granted on the graph.                                                                                                                                                                                                                                                                                                                                           | Off     |           | False   |

The three fields that shape the picture are read as follows. Half-life and Kind prior act only upon the weight, which is
to say upon which edges are followed first where a node has more than 25, upon the order of paths and of Relevance, and
upon the thickness of the line: neither removes an edge. Hub threshold, by contrast, removes whole regions of the
network from the walk, and is the field to reach for where a picture is crowded with strangers joined through one busy
node. Hard is of consequence only where [Entity Resolution](../EntityResolution/index.html) is switched on, and is
otherwise without effect.

A Kind prior of 0 gives every edge of the kind a weight of nothing: the edge is still built and still drawn, yet it is
the last to be followed and adds nothing to a path.

### Restricted edges

Restricted is for links that not every analyst should see, such as those derived from a sensitive identifier. For a user
of a role not granted on the graph, Restricted edges are left out of the neighbourhood, of Explode, of paths, of
following the money and of the facts of a node, and are shown in the Edges filter of the explorer with a padlock and
cannot be switched on.

So that nothing can be inferred by such a user, everything worked out in the background (the number of neighbours of a
node, hubs, communities, patterns and the distance to confirmed) is worked out from unrestricted edges only. The
consequence for the administrator is that a node linked only through Restricted edges shows no neighbours, belongs to no
community and is never a hub.

### The In case edge

Every active graph is given an edge named In case, of the kind Case, the first time the build runs after the graph is
made active. It joins the key of each case to a node for the case itself, such that cases appear in the network. It is
created locked, need not be configured, and is not among the kinds that can be chosen for a new edge.

{% comment %}SHOT id=graph-registry-edge-record
     route=/administration/graphs
     steps=open-hub:Graphs, open-row:Demonstration payments network, open-hub:Edges, open-row:Pays
     frame=record
     state=the Pays edge definition of the Demonstration payments network opened at its Properties form, showing the Identity group with the name and a Kind of Money flow, the Connects group with the model, From AccountId, To ToAccountId, Amount AmountEUR, Minimum amount 0, To is the same kind of thing as From switched on and the line drawing the edge, then the Icons group
     conveys=an edge definition is a small record, naming the model, the two fields it connects and the icons it is drawn with
     alt=The Properties form of the Pays edge definition with its model, From and To, the switch that files To under the From node, the line drawing the edge and the icon pickers{% endcomment %}

![The Properties form of the Pays edge definition with its model, From and To, the switch that files To under the From node, the line drawing the edge and the icon pickers](graph-registry-edge-record.png)

## Validation

A graph is validated in the server upon saving, and is refused with the message given where:

| Rule                                                              | Message                                             |
|-------------------------------------------------------------------|-----------------------------------------------------|
| The Name is empty.                                                | The name is required.                               |
| The Name is longer than 256 characters.                           | The name must be at most 256 characters.            |
| Another graph of the tenant has the Name, without regard to case. | A graph registry with this name already exists.     |
| Shown in is neither Directory nor Case.                           | Shown in must be Directory or Case.                 |
| Default layout is not one of the four.                            | The default layout is not recognised.               |
| Default hops is not between 1 and 3.                              | Default hops must be between 1 and 3.               |
| The time window is not between 1 and 3650 days.                   | The default window must be between 1 and 3650 days. |
| Render cap is not between 10 and 150.                             | The render cap must be between 10 and 150 nodes.    |
| Hub policy is neither Hidden nor Shown.                           | The hub policy is not recognised.                   |

An edge is validated likewise:

| Rule                                                            | Message                                                       |
|-----------------------------------------------------------------|---------------------------------------------------------------|
| The graph it belongs to cannot be found.                        | The parent graph registry was not found.                      |
| The Name is empty.                                              | The name is required.                                         |
| The Name is longer than 256 characters.                         | The name must be at most 256 characters.                      |
| Another edge of the graph has the Name, without regard to case. | An edge with this name already exists in the registry.        |
| Kind is not Identity link, Money flow or Ownership.             | The edge kind must be Identity link, Money flow or Ownership. |
| The Model is not chosen.                                        | The model is required.                                        |
| The Model is not a model of the tenant.                         | The model was not found.                                      |
| From, To or Amount is not a field of the Model.                 | The field is not a field of the chosen model.                 |
| From key is empty.                                              | The from key is required.                                     |
| To key is empty.                                                | The to key is required.                                       |
| From key and To key are the same, without regard to case.       | The from key and the to key must differ.                      |
| Any of the five keys is longer than 128 characters.             | A key must be at most 128 characters.                         |
| Kind is Money flow and Amount key is empty.                     | An amount key is required for money flow.                     |
| The half-life is not between 1 and 3650 days.                   | The half-life must be between 1 and 3650 days.                |
| Kind prior is not between 0 and 1.                              | The kind prior must be between 0 and 1.                       |
| Hub threshold is given and is less than 2.                      | The hub threshold must be at least 2 when set.                |
| Minimum amount is less than zero.                               | The minimum amount cannot be negative.                        |

The validation does not check that a field is flagged Archive Key, as an edge may properly be configured before the
field is flagged. The lists of fields state it instead, as described above.

## Example

The demonstration network is configured as follows, and serves as a pattern for a payments graph:

| Name           | Kind          | From      | To              | Same kind as From | Amount    | Half-life (days) | Kind prior | Hard |
|----------------|---------------|-----------|-----------------|-------------------|-----------|------------------|------------|------|
| Pays           | Money flow    | AccountId | ToAccountId     | On                | AmountEUR | 90               | 0.7        | Off  |
| Shares device  | Identity link | AccountId | FingerprintHash | Off               |           | 180              | 0.4        | Off  |
| Shares network | Identity link | AccountId | MAC             | Off               |           | 180              | 0.1        | Off  |
| Shares email   | Identity link | AccountId | Email           | Off               |           | 365              | 1.0        | On   |
| Shares card    | Identity link | AccountId | CreditCardHash  | Off               |           | 365              | 1.0        | On   |

The graph itself is Active, Shown in Directory, with the Default layout Force, Default hops 2, a Time window of 30 days,
Render cap 150 and Hub policy Hidden. No Hub threshold is given on any edge, hence all five rely upon the automatic
threshold, by which the public wifi address MAC-PUBLIC-WIFI-CAFE-01, used by 59 accounts, is a hub.

Two things can be tried on this configuration to see the effect of a setting. Setting the Hub threshold of Pays to 20
makes hubs of the five merchants at the next hourly cycle, upon which the other customers of those merchants leave the
neighbourhood of ACC-441. Switching off To is the same kind of thing as From on Pays, on a copy of the graph, shows the
chain from ACC-441 to ACC-77 broken at ACC-02.

## Taking effect

| Change                                 | Takes effect                                                                                                                                                                                                                                                                                                                                 |
|----------------------------------------|----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| A graph or an edge is made active      | At the next build, within a minute by default (`WaitGraphBuild`). A new edge starts reading from the beginning of the retention period (`GraphRetentionDays`, 365 days by default), 5,000 Archive Key entries at a time and up to 200 such batches in a cycle, subject to what is said under Changing an edge after it has been built below. |
| Half-life is changed                   | For the transactions added to an edge from then onwards.                                                                                                                                                                                                                                                                                     |
| A new transaction is processed         | Within seconds, as transactions are passed to the build as they arrive, and in any event at the next build.                                                                                                                                                                                                                                  |
| Kind prior or Hub threshold is changed | At the next cycle of the hubs job, hourly by default (`WaitGraphHubs`), which recalculates the weights and the hubs.                                                                                                                                                                                                                         |
| Restricted is changed                  | At the next cycle of the hubs job for edges already built.                                                                                                                                                                                                                                                                                   |
| An edge is deleted or made inactive    | The edge is no longer followed or shown from that moment. What was already derived remains stored until removed by retention.                                                                                                                                                                                                                |
| A graph is made inactive or deleted    | The graph can no longer be opened, the explorer stating that the graph could not be found.                                                                                                                                                                                                                                                   |

The build requires an index on the Archive Keys, which is created in the background by the first start after the feature
is installed. Until that index is complete nothing is built, and no key entered in the explorer is yet a node of the
network. The build, the index and each of the other jobs can be switched off by Environment Variables
(`EnableGraphBuild`, `EnableGraphArchiveKeyIndex`, `EnableGraphHubs`, `EnableGraphCommunities`, `EnableGraphDistance`,
`EnableGraphPatterns` and `EnableGraphRetention`), all of which are True by default.

The build, the hubs job, the communities job and the distance job each write the nodes of a tenant, so only one of them
writes the nodes of a given tenant at a time and the others wait for it to finish. The build of a tenant therefore
pauses for the length of a hubs, communities or distance cycle of that tenant and carries on afterwards from where it
stopped, with nothing lost, and the tenants do not wait for one another.

### Changing an edge after it has been built

The build remembers, for each edge definition, how far through the stored transactions it has read, and it never reads a
transaction twice. A change to an edge definition therefore governs the transactions processed from that moment onwards,
and what was derived beforehand is left as it stands. The consequences, field by field, are as follows:

| Changed                                           | What happens to the links already built                                                                   | What happens thereafter                                                                                                           |
|---------------------------------------------------|-----------------------------------------------------------------------------------------------------------|-----------------------------------------------------------------------------------------------------------------------------------|
| Model, From, To or the node either is filed under | They remain, joined to the nodes of the old keys, and continue to be drawn under the name of the edge.    | New transactions make links under the new keys. The edge is then a mixture of the two, with nothing on screen to tell them apart. |
| Amount key or Minimum amount                      | They keep the amounts they were built with, and links made beneath a raised Minimum amount remain.        | New transactions use the new key and the new minimum.                                                                             |
| Kind                                              | They keep the kind they were built with, hence a link built as an Identity link is not followed as money. | Links between pairs of nodes not yet linked take the new kind.                                                                    |
| Half-life                                         | Their weights are not worked out again.                                                                   | The new figure is applied as each transaction is added.                                                                           |
| Kind prior, Hub threshold, Restricted             | They are brought into line at the next cycle of the hubs job.                                             | The new value applies.                                                                                                            |
| Name                                              | They are shown under the new name at once.                                                                |                                                                                                                                   |

It follows that where the keys, the amount or the kind of an edge are to be changed, the edge should not be edited. A
new edge should be created and the old one made inactive, such that the picture is never a mixture of two definitions.

A new edge takes up the whole history of the retention period. Each edge keeps its own place in the Archive Keys, so an
edge added to a tenant whose other edges have already been built is read from the beginning of the retention period, as
described under Taking effect, and a transaction that already made a link under another edge still makes its link under
the new one. The edges of the demonstration network were created together and are unaffected.

## Pointing a Case Workflow at a graph

A graph is shown on a case where the Case Workflow of the case points at it. In the Case Workflow, as described
in [Creating Case Workflows](../../CaseManagement/CreatingCaseWorkflows/index.html), the group Graph carries two fields:

| Value          | Description                                                                                                                                 | Default |
|----------------|---------------------------------------------------------------------------------------------------------------------------------------------|---------|
| Enable graph   | Whether cases of the workflow present a Network section, being the graph of the chosen Graph Registry seeded by the key of the case.        | Off     |
| Graph registry | Presented, and required, where Enable graph is on. The Graph Registry whose network is shown, chosen from the graphs of the tenant by name. |         |

The seed of the network on a case is the Case Key and Case Key Value of the case. It follows that the Case Key of the
workflow should be a key that is a node in the graph, most commonly the From key of its edges. For the demonstration
network the cases are keyed on AccountId, which is the From key of all five edges. Where the key of a case is not a node
of the graph, the Network section has nothing to draw, as described in [Graph on a Case](../GraphOnACase/index.html).

The first Case Workflow of the default model has Enable graph on and points at the demonstration network.

## Permissions and security

The creating, changing and deleting of a graph, its edges and its roles, require permission 50, Author Graph, and the
server refuses each request without it with 403. The Graph page is offered to a user holding permission 49, 50 or 51;
its Graphs part needs 50 and its Entity resolution part 49 or 51. A user with none of the three who reaches the page is
shown You do not have permission to set up graphs. An unauthenticated request receives 401.

Reading a graph and the list of its edges, as the explorer does, requires any of permission 49, View Graph, permission
50, Author Graph, or permission 1, Read Write Case. The lists of models, fields and nodes offered by the edge form
require permission 50.

Graphs, edges and roles are scoped to the tenant of the user, and a graph of another tenant behaves as one that does not
exist.
