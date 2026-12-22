---
layout: default
title: Exploring a Graph
nav_order: 3
parent: Graph
grand_parent: Configuration
---

# Exploring a Graph

The Graph page is where a network is explored freely, starting from any key and value, without a case being involved. It
serves the investigator who holds an identifier (an account from a tip-off, a device from another investigation) and
wishes to know what it is connected to, and it serves the analyst looking across the whole tenant for patterns,
communities and hubs that no single case would reveal.

The terms used on this page are introduced in [Graph Concepts](../Concepts/index.html), and the examples are from the
demonstration network described there. The same explorer is presented on a case as the Network section, the differences
being described in [Graph on a Case](../GraphOnACase/index.html).

## Where it lives

Navigate through the menu to Graph, which presents the directory of graphs at `/graph`. Opening a graph presents that
graph at `/graph/{guid}`, where the guid is that of the Graph Registry. The page is told as a story of up to three
cards, one beneath the other: Graphs, which is the directory; Graph, which is the findings of the graph opened, being
what is waiting on the network; and Pattern, Community or Entity, which is the investigation, being the explorer drawn
around one entity. Only the last card is open. Each card before it is folded to a single line stating its name and its
facts, and clicking that line returns to it. The back button of the browser steps back through the same cards.

## The directory

The directory, under the heading Graphs, lists the graphs available to the user. A graph is listed where it is active,
its Shown in is Directory, and a role of the user is granted on it, as described
in [Graph Registry](../GraphRegistry/index.html).

| Element | Description                                                                                                          |
|---------|----------------------------------------------------------------------------------------------------------------------|
| Search  | A box reading Search by name, which narrows the list to graphs whose name contains the text, without regard to case. |
| Count   | The number of graphs shown, as in 1 graph.                                                                           |
| Refresh | Reads the list again.                                                                                                |
| Name    | The name of the graph.                                                                                               |
| Layout  | The default layout: Force, Radial, Flow or Hierarchy.                                                                |
| Hops    | The default hops.                                                                                                    |
| Window  | The default window, as in 30 days.                                                                                   |
| Cap     | The render cap.                                                                                                      |
| Open    | Opens the explorer for the graph.                                                                                    |

The graphs are in order of name, 25 to a page. The states of the directory are as follows:

| State                                        | What is shown                                            |
|----------------------------------------------|----------------------------------------------------------|
| No graph is listed for the user              | No graphs are listed in the directory.                   |
| The search matches nothing                   | No graphs match.                                         |
| The user is refused                          | You do not have permission to view graphs.               |
| The list cannot be read for any other reason | The graphs could not be loaded. together with Try again. |

On a clean installation the directory lists one graph, Demonstration payments network, for a user of the Administrator
role.

{% comment %}SHOT id=graph-exploring-directory
     route=/graph
     steps=none
     frame=section:Graphs
     state=the directory of the Graph page under the heading Graphs, with the Search by name box, a count of 1 graph and Refresh, and one row, Demonstration payments network, with its layout of Force, 2 hops, a window of 30 days, a cap of 150 and Open
     conveys=the Graph page begins at a directory of the graphs the user may open, each row stating the defaults the explorer will start from
     alt=The Graphs directory listing one graph, Demonstration payments network, with its default layout, hops, window and render cap, and an Open action{% endcomment %}

![The Graphs directory listing one graph, Demonstration payments network, with its default layout, hops, window and render cap, and an Open action](graph-exploring-directory.png)

## The findings

A graph opens on its findings: what the background jobs have found on the network, in the order in which it wants
attention. The card is headed Graph, with the name of the graph, the number of Patterns to review and the number of
Communities at risk, and these facts remain on its line once an investigation is opened beneath it. Refresh reads the
lists again. The line Graphs above the card returns to the directory.

Beneath are four tiles, each a count with a line stating what is counted and a button that opens the tab holding it:

| Tile                | What it counts                                                                |
|---------------------|-------------------------------------------------------------------------------|
| Patterns to review  | The patterns in the state New, which is to say those waiting for a decision.  |
| Communities at risk | The communities confirmed at twice the confirmed rate of the tenant or above. |
| Hubs                | The entities with so many neighbours that traversal stops at them.            |
| Saved explorations  | The views of this graph the user has kept.                                    |

A count that has reached the limit of its list is shown with a plus, as in 50+, and Communities at risk then states that
it is counted among the 50 most confirmed. A count of nothing is shown as 0.

Beneath the tiles is the card Start from an entity, described under Drawing a network below, and beneath that the four
tabs Patterns, Communities, Hubs and Explorations, each bearing its count. Patterns is open to begin with. Patterns,
communities and hubs belong to the tenant and are the same whichever graph is open. Explorations belong to the graph.

### Patterns

The patterns found by the background jobs, the 50 most recently detected to begin with, those in the state New first
and, among those, the highest score first. Where there are more than are shown, Show more beneath the cards doubles the
number read, to a limit of 500. Each is a card:

| Element      | Description                                                                                                                                                    |
|--------------|----------------------------------------------------------------------------------------------------------------------------------------------------------------|
| The name     | The kind of pattern in words, as in Smurfing, type two or Scatter-gather, with its icon.                                                                       |
| The anchor   | The key and the value of the node the pattern is anchored on.                                                                                                  |
| The state    | New, Seen, Dismissed or Cased.                                                                                                                                 |
| Score        | The score of the pattern, comparable only between patterns of one kind.                                                                                        |
| Members      | The number of nodes in the pattern.                                                                                                                            |
| Window       | The period over which the pattern was detected.                                                                                                                |
| The meaning  | One line stating what the kind of pattern is, as in One source splits an amount across several intermediaries, which each pass it on to one destination.       |
| The sentence | Shown only for a kind of pattern the page has no name for: the sentence written for the pattern in place of the meaning.                                       |
| Investigate  | Opens the investigation on the anchor of the pattern, with the members and edges of the pattern outlined.                                                      |
| Decide       | Opens Decide this pattern, described under Deciding a pattern below. Presented only to a user holding permission 51, and not for a pattern in the state Cased. |
| In case {id} | A link to the case, where the pattern is attached to one.                                                                                                      |

Above the cards are the filters. State is All states, New, Seen, Dismissed or Cased, and is New to begin with, such that
the tab opens on the patterns waiting for a decision. Kind is All kinds or one of the ten kinds of pattern. Detected is
offered for every state other than New, and is Last 7 days, Last 30 days, Last 90 days, Last 365 days or Any time, Last
30 days to begin with: it keeps to the patterns last detected within the period, such that the patterns already decided
do not accumulate in the list. The patterns in the state New are never limited by a period. Where the filters match
nothing the tab reads No patterns match the state and kind chosen. and offers Clear the filters, which returns to New,
All kinds and Last 30 days. Where there are no patterns at all it reads No patterns detected., and where they cannot be
read Patterns could not be loaded. with Try again.

In the demonstration network the tab lists, among others, a Scatter-gather, a Fan-out and a Smurfing, type two anchored
on ACC-300, a Fan-in anchored on ACC-310, a Temporal cycle anchored on ACC-400 and a Pass-through anchored on ACC-77.
Investigate on the Scatter-gather draws ACC-300 with its five intermediaries and ACC-310 outlined. No Structuring window
is listed for the cash deposits into ACC-441, for the reason given under Motifs, or patterns
in [Graph Concepts](../Concepts/index.html), where the meaning of each kind and of its score is also set out. The score
is comparable only between patterns of one kind: a Fan-out of score 5 pays five accounts, whereas a Pass-through of
score 0.98 passed on 98% of what it received.

### Communities

The communities of the tenant, to a limit of 50, those with the most confirmed cases first and then the largest, in a
grid:

| Column      | Description                                                                                                                                              |
|-------------|----------------------------------------------------------------------------------------------------------------------------------------------------------|
| Community   | The number of the community.                                                                                                                             |
| Label       | The commonest kinds of node among its members, with counts, as in AccountId x12, FingerprintHash x9, MAC x8.                                             |
| Members     | The number of nodes in the community.                                                                                                                    |
| Density     | How closely the members are linked to one another.                                                                                                       |
| Confirmed   | The number of confirmed cases among its members.                                                                                                         |
| Closed      | The number of closed cases among its members.                                                                                                            |
| Tenant rate | The ratio to the confirmed rate of the tenant, as in 1.0×. At 2.0× or above it reads, for example, 3.0× · at risk. Not measured where there is no ratio. |
| Actions     | Open, which opens the investigation on the most central member of the community, with up to 50 of its members outlined.                                  |

Where there are none the tab reads No communities computed yet., and where they cannot be read Communities could not be
loaded.

The ratio is read as described under Communities in [Graph Concepts](../Concepts/index.html): 3.0× is three times the
confirmed rate of the tenant, 1.0× is the same as the tenant, and no ratio means no closed case to judge by. The number
of a community changes each time the communities are found afresh, each minute by default, hence a community is to be
recognised by its members and not by its number, and a link holding a community outlined does not outlast the cycle.

In the demonstration network a single community shows a ratio, of 1.0×, being that which holds ACC-915, the one closed
case of the tenant.

### Hubs

The nodes marked as hubs, together with every node that carries a hub policy whether or not it is a hub at present, to a
limit of 500, those with the most neighbours first, in a grid of Key, Value, Neighbours and Policy. Open opens the
investigation on the hub. Where there are none the tab reads No hubs detected., and where they cannot be read Hubs could
not be loaded. In the demonstration network the tab lists one hub, MAC-PUBLIC-WIFI-CAFE-01 of the kind MAC with 59
neighbours, once the hubs job has run upon the built network, and reads No hubs detected. before then.

A user holding permission 51 is also presented, against each hub, with Set policy, which opens Set the hub policy,
stating the value of the hub and the number of its neighbours, with three choices:

| Choice       | Meaning                                                                    |
|--------------|----------------------------------------------------------------------------|
| Automatic    | The node is a hub or not as the calculation decides.                       |
| Never a hub  | The node is not to be treated as a hub, whatever its number of neighbours. |
| Always a hub | The node is to be treated as a hub, whatever its number of neighbours.     |

Save policy records the choice for everyone in the tenant and confirms with Hub policy saved., and Cancel leaves the
policy as it was. The node is changed at once, and the edges leading to it at the next cycle of the hubs job, hourly by
default, from which point the neighbourhoods drawn reflect it.

Never a hub is for a node that looks like a hub and is in truth of interest, such as a device shared by sixty accounts
that turns out to be a mule farm. Always a hub is for a node beneath the threshold that is known to mean nothing, such
as the address of a small branch.

A node set to Never a hub remains in the list, with its policy shown, such that it can be set back to Automatic. Upon
being set back to Automatic it leaves the list where it is not a hub at that moment, and returns to it at the next cycle
of the hubs job where the calculation finds it to be one. The tab holds no control by which a node that is neither a hub
nor under a policy can be set to Always a hub.

### Explorations

An exploration is a saved view: a name under which the present state of the investigation is kept, to be returned to
later. Each is a card bearing its name, with Open, which restores the view, and Delete, which asks under Delete this
exploration? with {name} is deleted for you. The graph is not changed., and confirms with Exploration deleted.

An exploration is saved from the investigation, with Save exploration in the decide panel, as described under The decide
panel below. An exploration holds what is kept in the address, as listed under What is kept in the address below. It
does not hold the window, Show hubs or Min amount. Explorations are private to the user who saved them, are listed in
order of name, and where there are none the tab reads No saved explorations for this graph. Draw a network, then use
Save exploration in the decide panel to keep the view. An exploration records where to look and not what was seen:
restoring it draws the network as it now stands, under the permissions of the user.

## Drawing a network

Where the entity to start from is already known, the card Start from an entity on the findings draws its network without
regard to any finding. It holds the three controls that set the seed:

| Control      | Description                                                                                                                                                                                                              |
|--------------|--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Key          | The kind of node to start from, chosen from the node keys of the edges of the graph, in order of name, the first being selected. Where the edges cannot be read, a text box reading e.g. AccountId is presented instead. |
| Value        | The value to start from, typed exactly as it is stored. Leading and trailing spaces are removed.                                                                                                                         |
| Draw network | Draws the network around the key and value. Nothing happens where either is empty.                                                                                                                                       |

Drawing a network, like Investigate on a pattern and Open on a community, a hub or an exploration, leaves the findings
for the investigation. The line Graph, above the investigation, returns to the findings on the tab and with the filters
that were left, as does the back button of the browser.

To follow the example, choose the Key AccountId, enter the Value ACC-441 and click Draw network. The network of ACC-441
is drawn at the Default hops of the graph, which is two in the demonstration, in the default layout of the graph, over
the default window of the graph, with hubs hidden.

On a new installation nobody has to prepare the demonstration data. The demonstration transactions are read into the
graph by the build job (`WaitGraphBuild`, a cycle a minute) from the start of the retention period, so the network of
ACC-441 is complete a few minutes after the application starts; before that the page draws what has been read so far.
The hubs are marked by a separate job (`WaitGraphHubs`, once an hour). Its first cycle does not wait for the hour and
does not run on a graph that is still empty: it runs once the build job has completed a cycle, without failing, that
took up everything the archive held at the cycle before, and in any case no sooner than a minute after the application
starts. The hourly schedule follows from that cycle. On a new installation the build is a cycle a minute and the first
cycle only notes where the archive has reached, so the hubs are marked about two minutes after the application starts,
once the build has been through the demonstration transactions; until then the café network address
MAC-PUBLIC-WIFI-CAFE-01 is an ordinary node, the hubs badge reads no hubs hidden and the network shows one node more
than the figures on this page (22 at one hop, 78 at two, 248 at three). Every figure on this page is the one read after
that cycle.

Drawing a new seed, which within the investigation is done with Explore from here on a selected node, starts afresh: the
selection, the expanded nodes, the cursor of the time strip, any paths and any highlighted pattern or community are
cleared. The view, the hops, the layout and the edge kinds chosen are kept.

For the demonstration network the Key list offers AccountId, CreditCardHash, Email, FingerprintHash and MAC, being the
kinds of node of its five edges, and also Case, which arises from the In case edge added to every graph. Case, with the
number of a case as the Value, draws the network around that case.

{% comment %}SHOT id=graph-exploring-canvas
     route=/graph/c83750b0-4b89-aa57-d361-93c0e928c08b?gk=AccountId&gq=ACC-441
     steps=wait-for:Legend
     frame=page
     state=the explorer for the Demonstration payments network seeded on AccountId ACC-441: the context band at the head naming the entity, the toolbar with 2 hops and Force active and the hubs badge reading 1 hub hidden, the canvas with ACC-441 at the centre joined to DEV-8831A and through it to three accounts, the time strip with its sliders, the legend, and the decide panel beside the explorer
     conveys=the investigation is a context band, an explorer of toolbar, canvas, time strip and legend, and a decide panel, all answering to one seed
     alt=The Graph page showing the network around account ACC-441 with a toolbar of view, layout, edge and hub controls above the canvas, and a time strip and legend beneath{% endcomment %}

![The Graph page showing the network around account ACC-441 with a toolbar of view, layout, edge and hub controls above the canvas, and a time strip and legend beneath](graph-exploring-canvas.png)

## Reading the canvas

The canvas is the picture of the neighbourhood. It is read by shape, by line and by badge:

| What is drawn            | Meaning                                                                                                                                                                                                                                                                                                  |
|--------------------------|----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| A circle                 | A node. Every node but a hub and a cluster is a circle.                                                                                                                                                                                                                                                  |
| The icon within a circle | The kind of node. It is the icon chosen for the kind in the Icons group of an edge definition, as described in [Graph Registry](../GraphRegistry/index.html), and where none is chosen the one the graph picks from the name of the key, such as a bank for AccountId and a handset for FingerprintHash. |
| The colour of a shape    | The kind of node also. Each kind has a colour of its own, the kind of the seed being the first.                                                                                                                                                                                                          |
| A hexagon                | A hub. Drawn only where Show hubs is on, or where the hub is itself the seed.                                                                                                                                                                                                                            |
| A stack                  | A cluster: several nodes of one kind, reached through the same node, gathered together for being beyond the render cap. Joined by a dashed line, and labelled with the count and the kind, as in 12 AccountId.                                                                                           |
| A larger shape           | A node with more neighbours across the whole network, the largest being two and a half times the smallest.                                                                                                                                                                                               |
| A line with an arrow     | A payment, an ownership or the link of a key to its case, in the direction of the arrow.                                                                                                                                                                                                                 |
| A line without an arrow  | An identity link, such as a shared device.                                                                                                                                                                                                                                                               |
| A dashed line            | A soft link: an identity link through an identifier shared by six or more. Also the line joining a cluster.                                                                                                                                                                                              |
| A thicker line           | A heavier edge. Thickness is relative to the heaviest edge in the picture and not absolute, hence the same edge may be drawn thinner once a heavier one comes into view. The picture is footed thickness = weight.                                                                                       |

#### Badges

A badge is a small rounded tab at the upper right of a node, and a node may bear several side by side, to a limit of
four. They are always in the order given here, which is the means of telling one number from another:

| Badge                 | Meaning                                                                                                                                    | How to read it                                                                                       |
|-----------------------|--------------------------------------------------------------------------------------------------------------------------------------------|------------------------------------------------------------------------------------------------------|
| ★                    | At least one case on the node was closed as confirmed. The star carries no number, however many such cases there are.                      | The node is a known bad actor. Anything joined to it deserves an explanation.                        |
| A number              | The number of open cases on the node that the user may see.                                                                                | The node is already under investigation, and Open case in the Selected node panel leads to the case. |
| A number on a hexagon | The number of neighbours of the hub. Where a hub also has open cases it bears two numbers, the open cases first and the neighbours second. | The larger, the less a link through the hub means.                                                   |
| × and a number        | On a stack only: the number of nodes gathered into the cluster.                                                                            | Open Explode for the list.                                                                           |

A node with no badge has no confirmed case and no open case that the user may see, and is not a hub. The legend beneath
the time strip shows Confirmed true positive as a star and Open case as a dashed circle. The dashed circle is the symbol
of the legend only: on the canvas an open case is the number in a tab described above.

#### Labels and what the pointer shows

The label beneath a node is its value, shortened to 28 characters where longer and further where it would otherwise run
into its neighbours.

A label is written on a line only where the picture holds 40 edges or fewer, as beyond that the labels would bury the
picture. It follows that the labels are present at 1 hop from ACC-441 and absent at 2 hops, and that the line is then
identified by resting the pointer on it, by the Edges buttons of the toolbar, or by selecting it. Where a label is
written, it is the name of the edge definition for a link with a single transaction in the window, as in Pays, and for a
link with several it is the count and the weight, as in ×9 0.73, being nine transactions and a weight of 0.73.

Resting the pointer on a node presents, in this order: its value; its kind; a line giving the kind again, degree and its
number of neighbours, and where they apply hub, its hops from a confirmed case, its open cases and its confirmed cases;
Edges in and out, being the lines drawn to and from it in this picture; First seen; and its badges. Resting the pointer
on a line presents the two ends, joined by to where the line has an arrow and by and where it has none; Weight; the name
of the edge definition; Events, where there is more than one transaction in the window; and First and Last, being the
earliest and the latest transaction in the window. The dates so shown are in UTC.

For ACC-441 the icons fall out as follows, from the Icons group of the supplied edge definitions: accounts, including
the beneficiaries, bear a landmark; devices a smartphone; network addresses a router; email addresses an envelope; cards
a credit card; and cases a briefcase. The colours tell the kinds apart as well.

Above the canvas, to the right, are Zoom out, Fit and Zoom in. The canvas is moved by dragging, and is fitted to the
space each time it is drawn afresh. While a change is being fetched the previous picture remains, with a small spinner,
such that the canvas does not flash empty between changes, and the nodes already on screen keep their positions where
the layout allows.

### Selecting

* **A node** is selected by clicking it, or by moving to it with the keyboard and pressing Enter or Space. It is
  outlined, and its facts are shown in the Selected node panel.
* **An edge** is selected by clicking its line. It is outlined. On a case, the Journal is narrowed to the transactions
  behind the edge.
* **Nothing** is selected by clicking an empty part of the canvas, or by pressing Escape.

Until a node is selected, the place of the panel reads Select a node on the canvas, or a lane in Explode, to see its
facts.

## The toolbar

The toolbar is above the canvas. Every control other than Explode is disabled while the first picture is being fetched.

### View

| Control               | Description                                                                                                                                                                                                                                               |
|-----------------------|-----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Relevance             | Ranks the neighbourhood by interest in place of nearness. The nodes kept within the render cap are the most relevant, those of an interest of 0.6 or more are outlined, and Explode is ordered by interest. The number of hops last chosen still applies. |
| 1 hop, 2 hops, 3 hops | Gathers the neighbourhood to that many hops, nearest first. 2 hops is the view the explorer opens in.                                                                                                                                                     |
| Follow the money      | Traces payments from the selected node, as described below. It is disabled until a node is selected, with the hint Select a node to follow its money.                                                                                                     |

For ACC-441, 1 hop shows what the account touches directly; 2 hops adds ACC-102, ACC-778 and ACC-915 through the device
and ACC-77 through ACC-02; 3 hops adds ACC-88; and Relevance brings the confirmed ACC-915 and the device to the fore.

### Layout

| Layout    | Arrangement                                                                        | Suited to                                  |
|-----------|------------------------------------------------------------------------------------|--------------------------------------------|
| Force     | Linked nodes are drawn together and unlinked nodes apart, such that clusters form. | Seeing groups, and the general shape.      |
| Radial    | The seed at the centre and each hop in a ring around it.                           | Seeing how far each node is from the seed. |
| Flow      | Left to right in the direction of the arrows.                                      | Chains of payments.                        |
| Hierarchy | Layers from top to bottom.                                                         | Ownership.                                 |

The canvas opens in the Default layout of the graph. A layout chosen on the toolbar is kept in the address. While
following the money the layout controls are replaced by those of the flow, and the Flow layout is used unless another
was chosen beforehand.

A Force or Radial picture is spread towards the shape of the canvas, so that a wide window is used to its width and a
narrow one to its height. Changing the shape of the window draws the picture again. A Force picture that keeps the
positions of nodes already on screen is not spread.

### Edges

One button for each active edge definition of the graph, all of which are on to begin with. Switching one off removes
edges of that kind, and whatever was reachable only through them. Switching every one off is the same as switching every
one on, as a network of no edges is nothing. An edge definition marked Restricted bears a padlock, and for a user of a
role not granted on the graph it is disabled. Where any definition is Restricted, a badge reading Restricted states how
many.

For ACC-441, switching off Pays leaves the ring of four accounts around the device DEV-8831A, and switching off all but
Pays leaves the movement of money alone.

### Show hubs

A switch, off to begin with, beside a badge stating how many hubs next to the seed were left out, as in no hubs hidden,
1 hub hidden or 3 hubs hidden. Switching it on walks through hubs, drawing each as a hexagon, and the badge then reads
no hubs hidden, nothing being left out. The count is of the hubs one hop from the seed only, under the Edges chosen and
without regard to the window. A hub further out is left out likewise and is not counted, hence no hubs hidden does not
mean that the neighbourhood is free of them, and the Hubs tab of the findings is the place to see them all. For ACC-441
the badge reads 1 hub hidden, being the public wifi address, and switching Show hubs on brings in the wifi address and,
at two hops, up to 25 of the accounts that used it.

Show hubs is not kept in the address and is off again when the page is opened afresh.

### Min amount

A number, 0 to begin with. A Money flow edge is followed only where the total amount it carries is at least the figure,
the total being that of every transaction ever built into the edge and not only of those within the window. The network
is drawn again a moment after the figure is changed. It is not kept in the address.

Keep in mind that only a Money flow edge carries an amount, hence Min amount is applied to Money flow edges alone:
identity links, ownership and case edges are followed whatever the figure. Where only the payments are of interest, Min
amount is best used together with switching off the identity edges, as a means of asking where the large sums went.

### Nodes, Explode and Capture

| Control                | Description                                                                                                                                                |
|------------------------|------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Nodes {count} of {cap} | The number of nodes drawn against the render cap of the graph, as in Nodes 64 of 150.                                                                      |
| Explode                | Replaces the canvas with the lanes of the selected node, or of the seed where none is selected, as described below. Clicking it again restores the canvas. |
| Capture                | Presented on a case only, as described in [Graph on a Case](../GraphOnACase/index.html).                                                                   |

## Messages above the canvas

| Message                                                                                                                      | Meaning                                                                                                                                                                                                                                                                                                                                                  |
|------------------------------------------------------------------------------------------------------------------------------|----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| The edges of this graph have not been built yet.                                                                             | The background build has not yet taken up a transaction for any edge of this graph, although the seed is a node of the network by virtue of another graph or of a case. What is drawn may be incomplete.                                                                                                                                                 |
| Edges were last built {when}.                                                                                                | The build last ran for this graph more than 24 hours ago, at the date and time given, whether or not it found a transaction to take up. Transactions processed since may be missing, and the administrator should establish why the build is not running. On a system that is merely idle the build still runs each cycle, and the message is not shown. |
| {count} more nodes are collapsed into clusters; open Explode for the full list.                                              | The neighbourhood is larger than the render cap. The nearest nodes are drawn and the remainder are in clusters.                                                                                                                                                                                                                                          |
| {count} less relevant nodes are collapsed into clusters; open Explode for the full list.                                     | The same, in the Relevance view, where it is the least relevant that are in clusters.                                                                                                                                                                                                                                                                    |
| The network is too large to draw legibly ({count} against a maximum of {limit}). Lower the render cap or the number of hops. | The picture would hold more than 150 shapes once the clusters are counted, as happens at a render cap of 150 where the neighbourhood is larger than the cap. Nothing is drawn and the request is refused as invalid, not as a server error; lower the render cap or the hops, or use Explode for the full list.                                          |

A request that is refused in this way is answered with HTTP status 400 and the error code `RenderTooLarge`, as is any
invalid request, and not with a server error. It is shown once, in place of the picture, as a message the person acts
on, and Try again asks the server again once the render cap or the hops have been lowered. The browser records every
answer of 400 in its own console, which is the browser and not the page reporting a fault.

{% comment %}SHOT id=graph-exploring-render-too-large
     route=/graph/c83750b0-4b89-aa57-d361-93c0e928c08b?gk=AccountId&gq=ACC-441
     steps=click:3 hops, wait-for:too large to draw
     frame=page
     state=the demonstration network opened at ACC-441 with 3 hops, where the picture would hold more shapes than the render cap allows, so that the message The network is too large to draw legibly takes the place of the picture, with Try again
     conveys=a network that cannot be drawn legibly is refused with a message that says by how much and what to lower, rather than being drawn badly
     alt=The graph page for ACC-441 at 3 hops with the message that the network is too large to draw legibly, giving the count against the maximum, and a Try again button{% endcomment %}

![The graph page for ACC-441 at 3 hops with the message that the network is too large to draw legibly, giving the count against the maximum, and a Try again button](graph-exploring-render-too-large.png)

## States in which nothing is drawn

| State                                                                       | What is shown                                                                                                             |
|-----------------------------------------------------------------------------|---------------------------------------------------------------------------------------------------------------------------|
| The user holds neither permission 49 nor permission 1                       | You do not have permission to view this graph.                                                                            |
| The graph does not exist, is not active, or belongs to another tenant       | This graph could not be found.                                                                                            |
| The key and value entered are not a node of the network                     | {key} {value} is not a node in this graph yet.                                                                            |
| The graph has no active edge                                                | This graph has no active edges, so there is nothing to draw. together with Set up edges for a user holding permission 50. |
| The graph has active edges, none of which the user may see                  | {key} {value} is not a node in this graph yet.                                                                            |
| The request is not valid, the server fails, or the server cannot be reached | The network could not be drawn. together with Try again.                                                                  |

Where the value entered is stated not to be a node, the usual cause is one of the following: it was mistyped (the value
is matched exactly, with regard to case), it has no transaction within the retention period, the field is not flagged
Archive Key, or the build has yet to run, as in the first minutes after a new installation is started.

A seed that is a node yet has no link within the window is a different matter: it is drawn alone, as a single shape with
no lines. As the window of the Graph page can be narrowed on screen and not lengthened, the remedy is a greater Default
window days on the graph, set in [Graph Registry](../GraphRegistry/index.html). This is what is seen of the
demonstration network on an installation some weeks old.

## The Selected node panel

Selecting a node shows its facts in the panel titled Selected node. On the Graph page the panel is a card of the decide
panel, which reads Select a node on the canvas, or a lane in Explode, to see its facts. until a node is selected, and
where the decide panel is hidden it is beside the canvas. On a case it is beside the canvas (beneath it on a narrow
screen). While the facts are fetched the panel shows a placeholder, and where they cannot be fetched it reads The node
could not be loaded.

### What the panel states

| Element           | Description                                                                                                             | How to read it                                                                                                 |
|-------------------|-------------------------------------------------------------------------------------------------------------------------|----------------------------------------------------------------------------------------------------------------|
| Key and value     | The kind of the node and its value. For a case node it reads Case followed by the number of the case.                   |                                                                                                                |
| Seed              | A badge, where the node is the seed.                                                                                    |                                                                                                                |
| Hub               | A badge, where the node is a hub.                                                                                       | Links through it mean little.                                                                                  |
| {count} confirmed | A badge with a star, where cases on the node were closed as confirmed.                                                  | Any figure is serious: the node is a known bad actor.                                                          |
| Neighbours        | The number of distinct nodes it is linked to, across the whole network of the tenant and not only what is drawn.        | Compare with what is typical of the kind. Four accounts on a device is many; four payees of an account is few. |
| Open cases        | The number of open cases on the node that the user is permitted to see.                                                 |                                                                                                                |
| Closed cases      | The number of closed cases on the node that the user is permitted to see.                                               |                                                                                                                |
| Interest          | Shown in the Relevance view. The interest of the node to the seed, from 0 to 1, to two decimal places.                  | 0.6 or more is among the most relevant. The seed is 1.                                                         |
| Community         | The number of the community the node belongs to.                                                                        |                                                                                                                |
| Hops to confirmed | The number of hops to the nearest confirmed node, where there is one within four hops.                                  | 0 is confirmed itself, 1 is directly linked, 2 has one node between. The lower, the more pressing.             |
| Tags              | Each tag found nearby, as in Fraud · 2 hops, or Fraud · on this node, the nearest first.                                |                                                                                                                |
| First seen        | The date and time of the earliest transaction carrying the node.                                                        | A node first seen days ago and already busy is worth noting.                                                   |
| Last seen         | The date and time of the latest transaction carrying the node.                                                          |                                                                                                                |
| Community button  | The label of the community, being its commonest kinds of node with their counts, and its ratio, as in 3.0× tenant rate. | Above 1.0× the community has a higher confirmed rate than the tenant as a whole.                               |
| Pattern chips     | One chip for each pattern the node belongs to, with the kind and the state of the pattern, as in ScatterGather New.     |                                                                                                                |
| Edge definitions  | Each edge definition the node takes part in, with its number of counterparts, as in Shares device 4 counterparts.       |                                                                                                                |
| Why it matters    | Plain sentences drawn from the facts above.                                                                             | The sentences are the summary to quote in a note.                                                              |

The sentences under Why it matters are from the following, each given only where it applies:

* {key} {value} is a hub shared by {count} counterparts; traversal does not pass through it unless asked.
* {count} distinct counterparts, {count} through money flow.
* {count} hop(s) from a confirmed true positive, with {count} within three hops.
* {count} open case(s) on this key.
* {count} case(s) on this key closed as confirmed.
* Member of community {number}.
* Community {number} of {count} nodes: {count} confirmed of {count} closed cases, {ratio}x the tenant rate.
* Member of {count} pattern(s), newest {kind}.
* {count} hop(s) from a transaction or case tagged {tag}, with {count} within three hops.

For DEV-8831A in the demonstration network the panel states 4 Neighbours, Hops to confirmed 1, Shares device 4
counterparts, and among its sentences 4 distinct counterparts, 0 through money flow. and 1 hop(s) from a confirmed true
positive, with 1 within three hops.

For ACC-441 itself the panel states 20 Neighbours (three devices, an email address, a card, seven network addresses
including the public wifi, ACC-02, five merchants, the branch and its case), 1 Open cases, Hops to confirmed 2, and
under Tags the tags of the cases nearby: Fraud · 1 hop and MoneyMule · 1 hop, being the tags of its own case, and
ConfirmedFraud · 3 hops, being the tag of the case on ACC-915 reached through the device.

Three points of reading deserve care:

* **Neighbours is of the whole network.** It counts every distinct node the node is linked to, hubs and its own cases
  included, over all time and under every edge definition of the tenant. It is commonly larger than the number of lines
  drawn to the node, which are limited by the window, the Edges chosen, the hiding of hubs and the fan-out, and the
  difference between the two is what Expand offers to add.
* **The figures worked out in the background lag behind.** Neighbours and Hub are of the last cycle of the hubs job,
  hourly by default, and Community, Hops to confirmed and Tags are of the last cycle of their own jobs, each minute by
  default. A node first seen moments ago may therefore show 0 Neighbours and no Hops to confirmed while already being
  drawn with lines.
* **The sentence of a community with no ratio omits it.** Where the community has no closed cases, or the tenant has no
  rate against which to compare, the sentence ends at the count of closed cases, reading Community {number} of {count}
  nodes: {count} confirmed of {count} closed cases., and the community button likewise shows no ratio. The absence is
  not to be read as a community with a low rate of fraud.

{% comment %}SHOT id=graph-exploring-node-panel
     route=/graph/c83750b0-4b89-aa57-d361-93c0e928c08b?gk=FingerprintHash&gq=DEV-8831A
     steps=click:Explode, click:Select, click:Explode
     frame=page
     state=the explorer seeded on the device DEV-8831A with one of the four accounts that share it selected on the canvas and outlined, and the Selected node card of the decide panel showing the key and value, Neighbours, Open cases, Closed cases, Hops to confirmed, First seen, Last seen, the edge definitions with their counterparts, Why it matters and the row of actions
     conveys=selecting a node opens its facts beside the picture, with the reasons it matters in plain sentences and the actions that start from it
     alt=The network around device DEV-8831A with one account selected and a panel beside the canvas listing its neighbours, cases, hops to a confirmed case, first and last seen dates, reasons it matters and buttons to expand, find paths, follow the money and pivot{% endcomment %}

![The network around device DEV-8831A with one account selected and a panel beside the canvas listing its neighbours, cases, hops to a confirmed case, first and last seen dates, reasons it matters and buttons to expand, find paths, follow the money and pivot](graph-exploring-node-panel.png)

### What can be done from the panel

| Action                | Description                                                                                                                                                                                                                                                                         |
|-----------------------|-------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Expand (adds {count}) | Adds the neighbourhood of the selected node to the picture, as though it were a further seed. The count is the number of neighbours of the node not already drawn. The button reads Expand (adds none) and is disabled where there is nothing to add, and reads Expanded once done. |
| Paths to…             | Finds the paths from the selected node to another, as described below.                                                                                                                                                                                                              |
| Follow the money      | Traces payments from the selected node, as described below.                                                                                                                                                                                                                         |
| Explore from here     | On the Graph page, draws the network afresh with the selected node as the seed. Not offered for a case node.                                                                                                                                                                        |
| Open case {id}        | Presented where the node is a case, or has a case that the user may see, being the latest open case or failing that the latest case. Opens that case.                                                                                                                               |
| The community button  | On the Graph page, draws the network afresh from the most central member of the community, with the members of the community outlined.                                                                                                                                              |
| A pattern chip        | Outlines the members of the pattern and the edges behind it. Clicking the chip again removes the outline.                                                                                                                                                                           |

Expanding a hub asks first, under the heading Expand a hub?, with the text This node is a hub with {count} neighbours.
Expanding it adds many nodes and may collapse others into clusters. and the choices Expand the hub and Keep it
collapsed.

Up to 20 nodes can be expanded at once, and upon a further node being expanded the earliest is given up. For ACC-441 at
two hops, selecting ACC-77 and expanding it brings in ACC-88, and expanding ACC-88 brings in EXCH-CRYPTO-01, which no
number of hops from ACC-441 would reach.

### A selected cluster

Selecting a cluster presents, in place of the facts, {count} {key} nodes are collapsed behind the cap. together with
List them in Explode, which opens Explode on the node through which the cluster was reached.

## Paths

Paths to… on the panel puts the explorer into picking: the button reads Pick the target…, the canvas is ringed and reads
Pick the target on the canvas, and a Paths panel opens beneath the canvas reading Pick the target node on the canvas, or
enter its key and value. The target is given in one of two ways:

* By clicking a node on the canvas.
* By entering its Key and Value in the Paths panel and clicking Find, which is the means of naming a node that is not
  drawn. Where there is no such node the panel reads No node has that key and value.

Cancel leaves picking. Once a target is given, the Paths panel shows the two ends and lists the paths:

| Element                      | Description                                                                        |
|------------------------------|------------------------------------------------------------------------------------|
| All {count} paths            | Outlines every path on the canvas. It is the selection to begin with.              |
| {hops} hops, weight {weight} | One path, with its sentence. Clicking it outlines that path alone.                 |
| Clear paths                  | Closes the panel and removes the outlines. Clicking Paths to… again does the same. |

Up to 5 paths are returned, of at most 4 hops, the fewest hops first and then the greatest weight. Paths honour the
Edges chosen and avoid hubs unless Show hubs is on. They are not limited to the window. Where there is none the panel
reads No path within the hop limit., and where the search fails The paths could not be found.

The weight shown against a path is the product of the weights of its edges, to three decimal places. It has no meaning
of its own and serves only to put paths of the same number of hops in order, the greater being the stronger connection.
A path follows edges in either direction, hence it states that two nodes are connected and not that money passed from
the one to the other.

To follow the example, select ACC-441, click Paths to…, enter the Key AccountId and the Value EXCH-CRYPTO-01 and click
Find. One path of 4 hops is returned, through ACC-02, ACC-77 and ACC-88, with a weight in the hundreds, as each of its
four edges is a payment of several thousands.

A path is outlined only where its nodes and edges are drawn. A path running beyond the neighbourhood on screen is listed
in the panel in full, and its further nodes are brought onto the canvas by expanding the nodes along it.

## Following the money

Follow the money, on the toolbar or on the panel, traces payments from the selected node. The canvas is drawn afresh as
the nodes the money reached, the toolbar gains the controls of the flow in place of the layouts, and a panel beneath the
canvas lists the tranches.

| Control        | Description                                                                                                                                                     | Default | Limits                     |
|----------------|-----------------------------------------------------------------------------------------------------------------------------------------------------------------|---------|----------------------------|
| Forward        | Where the money went: payments made by the node, then by those it paid, and so on.                                                                              | On      |                            |
| Backward       | Where the money came from: payments received by the node, then by those that paid it.                                                                           |         |                            |
| Hop window (h) | The number of hours within which the next payment must follow the last.                                                                                         | 72      | 1 to 720, whole hours      |
| Tolerance      | How far the next amount may differ from the last. The next amount must be between the last less this proportion and the last plus a quarter of this proportion. | 0.2     | 0 to 0.9, in steps of 0.05 |

The trace runs to 4 steps, takes at most 10 payments onward from any one node at each step (the earliest 10 when
forward, the latest 10 when backward), returns at most 2,000 tranches, takes Money flow edges only, honours the Edges
chosen and the window, and never passes through a hub, whether or not Show hubs is on. The first step is not held to the
Tolerance, as there is no previous amount: it is every payment made by the node within the window (or received, when
backward).

The panel is headed Money forward from the seed or Money back to the seed, with the number of tranches, and lists each
tranche as follows:

| Element              | Description                                                                                                                     |
|----------------------|---------------------------------------------------------------------------------------------------------------------------------|
| Hop {depth}          | The step of the trace. Clicking it outlines the tranches of that step on the canvas, and clicking it again removes the outline. |
| The node             | The value of the node the money reached.                                                                                        |
| Pass-through         | A badge, where money both arrived at and left the node along the trace.                                                         |
| The amount           | The amount of the payment.                                                                                                      |
| The date and time    | When the payment took place.                                                                                                    |
| {count} transactions | The number of transactions along the route from the start to this tranche.                                                      |
| Show in journal      | On a case, narrows the Journal to those transactions. On the Graph page there is no journal, and it is not presented.           |

Beneath the list a sentence summarises the trace, in the manner of 5 tranche(s) reach 4 node(s) within 2 hop(s); 1
node(s) pass the money straight through. Where nothing is found the panel reads No tranches matched within the hop window.,
and where the trace fails The money could not be traced. Leave flow view returns to the neighbourhood at the hops last
chosen, as does choosing a number of hops or Relevance.

To follow the example, select ACC-441 and click Follow the money. Hop 1 lists ten tranches, being the ten earliest of
the twelve payments of ACC-441 in the window: nine purchases at the merchants MER-01 to MER-05, and 9,500 to ACC-02. Hop
2 lists 9,200 and 9,700 to ACC-77, and ACC-02 is marked Pass-through. The panel is headed 12 tranches, and the sentence
beneath reads 12 tranche(s) reach 7 node(s) within 2 hop(s); 1 node(s) pass the money straight through. The nine
purchases are not noise to be regretted: the first step shows everything the account paid, and it is the second step,
where the amounts must agree, that picks the thread out of them. The trace stops at ACC-77, for the reason that ACC-77
paid on a single sum of 18,500, which is not comparable with either receipt. Select ACC-77 and click Follow the money
again: Hop 1 is 18,500 to ACC-88, Hop 2 is 18,200 to EXCH-CRYPTO-01, and ACC-88 is marked Pass-through. Click Backward
with ACC-77 selected, and the trace returns through ACC-02 to ACC-441 and ACC-102. The two earlier payments of ACC-915
into ACC-02 are not among them, being neither within 72 hours nor of a comparable amount, which shows the two conditions
at work.

Keep in mind therefore that following the money traces one sum as it moves. It does not follow a sum that is split into
much smaller parts, nor several sums consolidated into one, both of which are instead the business of the patterns.

{% comment %}SHOT id=graph-exploring-flow
     route=/graph/c83750b0-4b89-aa57-d361-93c0e928c08b?gk=AccountId&gq=ACC-02
     steps=click:Explode, click:Select, click:Explode, click:Follow the money
     frame=page
     state=the explorer seeded on ACC-02 with ACC-77 selected and Follow the money active: the toolbar showing Forward, Backward, Hop window (h) of 72 and Tolerance of 0.2, the canvas drawn left to right from ACC-77 to ACC-88 to EXCH-CRYPTO-01, and the panel Money forward from the seed listing Hop 1 of 18,500 to ACC-88 marked Pass-through and Hop 2 of 18,200 to EXCH-CRYPTO-01
     conveys=following the money redraws the canvas as a chain in order of time and lists each tranche with its amount, its time and the transactions behind it
     alt=The Graph page in the follow the money view, with a left to right chain of three accounts on the canvas and beneath it a list of two tranches giving the hop, the account, the amount, the time and a button to show the transactions in the journal{% endcomment %}

![The Graph page in the follow the money view, with a left to right chain of three accounts on the canvas and beneath it a list of two tranches giving the hop, the account, the amount, the time and a button to show the transactions in the journal](graph-exploring-flow.png)

## Explode

Explode on the toolbar replaces the canvas with a table headed Explode and the value of the node it describes, being the
selected node, or the seed where no node is selected. Each row is a lane, which is to say one counterpart of the node,
one hop away.

| Column       | Description                                                                                                     |
|--------------|-----------------------------------------------------------------------------------------------------------------|
| Counterpart  | The value of the counterpart.                                                                                   |
| Kind         | The kind of node the counterpart is.                                                                            |
| Edges        | The names of the edge definitions linking the two.                                                              |
| Transactions | The number of transactions behind those edges, over the whole life of the edges and not only within the window. |
| Total        | The total amount behind those edges, likewise over their whole life, which is zero for identity links.          |
| First        | The date and time of the earliest transaction ever built into those edges.                                      |
| Last         | The date and time of the latest.                                                                                |
| Interest     | Shown where any lane has an interest, which is to say in the Relevance view.                                    |
| Nearest tag  | Shown where any lane has a tag nearby, as in Fraud · 2 hops.                                                    |
| Hub          | Hub where the counterpart is a hub, and No otherwise.                                                           |
| Actions      | Select, which selects the counterpart, and Pivot, which draws the network afresh with the counterpart as seed.  |

The lanes are in order of Total, greatest first, and then of Transactions, or in order of Interest in the Relevance
view. They are shown 25 to a page, to a limit of 200 lanes. Explode honours the Edges chosen and the window. It lists
hubs as lanes whether or not Show hubs is on, as a hub is a fact about the node even where it is not walked through, and
it is not subject to the render cap. Where there are none the table reads No counterparts in this window., and where
they cannot be read The lanes could not be listed.

Select in a lane selects that counterpart, such that the panel shows its facts and the table then describes it in turn.
It follows that the whole network can be walked lane by lane without the canvas, which is the means by which the
explorer is used from the keyboard and with a screen reader.

Expanding a row presents the transactions behind the lane, under the count {count} transactions behind this lane, with
the columns Archive id, Occurred and Amount. Up to 200 transactions are read for each edge of the lane, and 500 for the
lane. Where there are none in the window the row reads No transactions behind this lane in the window.

A lane is listed where its edges were in use during the window, yet the figures in it are of the whole life of those
edges, as stated above. The transactions presented upon expanding the row, by contrast, are those within the window,
hence the count in the row and the number of transactions beneath it may properly differ.

For ACC-441 the first lane is CASH-BRANCH-07, with 11 transactions and a total of 48,302, followed by ACC-02 with 9,500
and then the merchants, MER-05 with 2,430 and MER-02 with 2,310 foremost. The identity links follow with a Total of
zero, the email address and the card at 12 transactions each first among them, and the device DEV-8831A at 9. The public
wifi address is listed, marked Hub, for as long as the one visit to it remains within the window.

{% comment %}SHOT id=graph-exploring-explode
     route=/graph/c83750b0-4b89-aa57-d361-93c0e928c08b?gk=AccountId&gq=ACC-441&gd=1
     steps=wait-for:Counterpart
     frame=page
     state=the explorer seeded on ACC-441 with Explode on: the table headed Explode ACC-441 listing the lanes CASH-BRANCH-07, ACC-02, the merchants, DEV-8831A, the email address, the card and the network addresses, with the columns Counterpart, Kind, Edges, Transactions, Total, First, Last and Hub, the public wifi address marked Hub, and Select and Pivot in each row
     conveys=Explode is the same neighbourhood as a table that can be read precisely and worked from the keyboard
     alt=The Graph page with the canvas replaced by a table of the counterparts of account ACC-441, giving for each its kind, the edges linking it, the number of transactions, the total amount, the first and last dates and whether it is a hub{% endcomment %}

![The Graph page with the canvas replaced by a table of the counterparts of account ACC-441, giving for each its kind, the edges linking it, the number of transactions, the total amount, the first and last dates and whether it is a hub](graph-exploring-explode.png)

## The time strip

Beneath the canvas is the time strip: a bar chart, of 40 bars across the window, of when the transactions behind the
edges on screen took place, to a limit of 20,000 transactions. A tall bar is a busy period.

| Control      | Description                                                                                                                                                                                                         |
|--------------|---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| From         | A slider that moves the start of the window, one bar at a time. The network is drawn again a moment after it comes to rest.                                                                                         |
| To           | A slider that moves the end of the window likewise. The two cannot cross.                                                                                                                                           |
| Reset window | Restores the default window of the graph, ending at the present.                                                                                                                                                    |
| Play         | Moves the cursor forward one bar every seven tenths of a second, from the start or from where it stands, and reads Pause while doing so. Upon reaching the end it stops and the cursor is cleared.                  |
| Cursor       | A slider that sets a point in time. Every edge first seen after that point is hidden, as is every node thereby left without an edge, the seed excepted. The date and time of the cursor is shown beside the slider. |
| Clear cursor | Shown while a cursor is set. Removes it, restoring every edge.                                                                                                                                                      |

Narrowing the window asks the server for the network of the narrower period, hence the nodes, the bars and the counts
all change. The cursor, by contrast, hides what is already drawn and asks the server for nothing, which is why it can be
played. Narrowing the window clears the cursor.

Where the reduced motion setting of the operating system is on, Play is disabled and the strip reads Playback is off
because reduced motion is on., the Cursor slider remaining available. Where the strip cannot be drawn it reads The time
strip could not be drawn.

The window of the Graph page is not kept in the address, and is the default window of the graph each time the page is
opened.

To follow the example, with ACC-441 drawn at two hops, click Play. The deposits from CASH-BRANCH-07 and the logins
appear first, and towards the end, within a single bar, the payments to ACC-02 and onward to ACC-77.

## The legend

Beneath the time strip the legend, which is the key to the icons of the canvas, states what the icons, shapes and lines
mean: the icon of each kind of node drawn, the kind of the seed first and the others in order of name, Hub, Cluster,
Confirmed true positive, Open case, Soft link, Money or ownership, and Tagged, with hops to the nearest tagged
transaction or case. It then lists each edge definition of the graph with its kind (Identity, Money, Ownership,
Resolution or Case), and Restricted where it applies.

## The context band

Above the explorer, the investigation states what is under review and what is asked of the user:

| Element               | Description                                                                                                          |
|-----------------------|----------------------------------------------------------------------------------------------------------------------|
| The subject           | Pattern, Community or Entity, with the name of the pattern or Community {number}, and the key and value of the seed. |
| The facts             | For a pattern, its state, Score, Members and Window.                                                                 |
| The demand            | One sentence stating what is wanted, as set out below.                                                               |
| {position} of {total} | The place of the pattern in the list of patterns as filtered on the findings.                                        |
| Previous and Next     | Move to the pattern before and after in that list, without returning to the findings.                                |

| Under review        | The demand                                                                                                        |
|---------------------|-------------------------------------------------------------------------------------------------------------------|
| A New pattern       | This pattern is waiting for a decision. Review the network, then attach it to a case, mark it seen or dismiss it. |
| A Seen pattern      | Seen, not yet resolved. Attach it to a case or dismiss it.                                                        |
| A Dismissed pattern | Dismissed. Nothing more is demanded; it can still be attached to a case.                                          |
| A Cased pattern     | Attached to case {id}. Nothing more is demanded.                                                                  |
| A community         | A community needs no decision. Review its members and open the entities that matter.                              |
| An entity           | Exploring one entity. Select a node to see its facts.                                                             |

Upon a decision the band reads Decided. Another finding is waiting. and offers Next finding, which moves to the next
pattern not yet decided, or reads Decided. Nothing else is waiting in this queue. and offers Back to findings.

## The decide panel

Beside the explorer is the decide panel, which holds everything that can be done about what is under review. It is
hidden and shown with the control above it, in which case the facts of a selected node are shown beside the canvas
instead. On a narrow screen it is beneath the explorer.

| Card           | Presented                     | Holds                                                                                                                                                     |
|----------------|-------------------------------|-----------------------------------------------------------------------------------------------------------------------------------------------------------|
| This pattern   | Where a pattern is outlined   | The state of the pattern and, for a user holding permission 51, Attach to case, Mark seen and Dismiss. In case {id} where it is attached to a case.       |
| This community | Where a community is outlined | Members, Density, Confirmed and Closed, and the sentence of the community.                                                                                |
| Selected node  | Always                        | The facts and actions of the selected node, as described under The Selected node panel above, and Hub policy for a hub, for a user holding permission 51. |
| Keep           | Always                        | Save exploration.                                                                                                                                         |

### Deciding a pattern

Attach to case, Mark seen and Dismiss in the decide panel, and Decide on a pattern of the findings, open Decide this
pattern, which states the pattern, its anchor and its present state, and offers the decisions the state allows:

| Decision       | Offered                                   | Effect                                                                                                    |
|----------------|-------------------------------------------|-----------------------------------------------------------------------------------------------------------|
| Attach to case | Unless the pattern is Cased.              | Records the pattern against an existing case, the Case id of which is entered. It does not create a case. |
| Mark seen      | For a New pattern.                        | Takes it out of the new list and leaves it open.                                                          |
| Dismiss        | Unless the pattern is Dismissed or Cased. | Closes it as not of interest.                                                                             |

Confirm decision records the decision and confirms with Pattern updated., and Cancel leaves the pattern as it was. A
decision that is not offered is shown in the decide panel disabled, with the reason, as in Only a new pattern can be
marked seen. The case must be one the user may open, failing which the decision is refused with The case was not found
or is not open to you. A pattern in the state Cased cannot be decided again.

### Saving an exploration

Save exploration opens Save this exploration, with a Name of up to 80 characters. Save exploration within it keeps the
view, confirming with Exploration saved., and the exploration is then listed on the Explorations tab of the findings.
Saving under a name already used on the same graph replaces that exploration.

## What is kept in the address

The state of the explorer is kept in the address of the page, such that a view can be bookmarked, sent to a colleague as
a link, or returned to with the back button. A colleague opening the link is shown the network as their own permissions
allow.

| Key  | Holds                                                          | Left out when             |
|------|----------------------------------------------------------------|---------------------------|
| `gk` | The key of the seed.                                           |                           |
| `gq` | The value of the seed.                                         |                           |
| `gv` | The view: `r` for Relevance, `f` for Follow the money.         | The view is by hops.      |
| `gh` | The number of hops.                                            | It is 2.                  |
| `gl` | The layout, 1 to 4.                                            | The default of the graph. |
| `ge` | The edge definitions switched on, to a limit of 32.            | All are on.               |
| `gx` | The nodes expanded, to a limit of 20.                          | None.                     |
| `gn` | The selected node.                                             | None.                     |
| `gf` | The node the money is followed from, and the direction.        | Not following.            |
| `gw` | The Hop window in hours.                                       | It is 72.                 |
| `go` | The Tolerance.                                                 | It is 0.2.                |
| `ga` | The transaction the money is followed from, on a case.         | None.                     |
| `gy` | The target of the paths.                                       | None.                     |
| `gp` | The pattern outlined.                                          | None.                     |
| `gc` | The community outlined.                                        | None.                     |
| `gt` | The cursor of the time strip.                                  | None.                     |
| `gd` | Explode, as `1`.                                               | Off.                      |
| `gb` | The tab of the findings.                                       | Patterns.                 |
| `gs` | The state filter of the patterns, `0` being All states.        | New.                      |
| `gi` | The kind filter of the patterns.                               | All kinds.                |
| `gm` | The period of the Detected filter in days, `0` being Any time. | 30.                       |

Not kept in the address, and hence not restored by a link or an exploration: the window, Show hubs, Min amount, the
selected edge and the path or the tranche picked out in a list.

## Limits

| Limit                                                        | Value                                    |
|--------------------------------------------------------------|------------------------------------------|
| Hops                                                         | 1 to 3                                   |
| Edges followed from any one node, in each direction          | 25, the heaviest                         |
| Nodes drawn                                                  | The render cap of the graph, 150 at most |
| Rows gathered for one neighbourhood                          | 20,000                                   |
| Nodes expanded at once                                       | 20                                       |
| Transactions listed against one edge of the picture          | 50, the latest                           |
| Paths returned, and their length                             | 5 paths of at most 4 hops                |
| Steps when following the money                               | 4                                        |
| Payments taken onward from one node when following the money | 10                                       |
| Tranches returned                                            | 2,000                                    |
| Lanes in Explode                                             | 200                                      |
| Transactions shown for a lane                                | 500                                      |
| Bars in the time strip, and transactions counted             | 40 bars, 20,000 transactions             |
| Patterns and communities listed on the findings              | 50 of each                               |
| Hubs listed on the findings                                  | 500                                      |
| Length of the name of an exploration                         | 80 characters                            |
| Time allowed for any one request                             | 30 seconds                               |

## Permissions and security

| Permission                              | What it allows                                                                                                                                                                                                                                                              |
|-----------------------------------------|-----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| 49, View Graph                          | Presents the Graph menu item, and allows everything on this page that only reads: drawing, selecting, expanding, paths, following the money, Explode, the time strip and the lists of the findings. It also allows the saving and deleting of the explorations of the user. |
| 1, Read Write Case                      | Allows the same reading as 49, such that the Network section of a case works for a case analyst who does not hold 49. It does not present the Graph menu item.                                                                                                              |
| 51, Resolve Graph Entities and Patterns | Presents Decide, Attach to case, Mark seen, Dismiss, Set policy and Hub policy. Without it they are not shown, and the server refuses the request with 403.                                                                                                                 |
| 50, Author Graph                        | Allows the configuration described in [Graph Registry](../GraphRegistry/index.html).                                                                                                                                                                                        |

A user holding neither 49 nor 1 is refused by the server with 403, and an unauthenticated request receives 401. What a
permitted user sees is further limited as follows:

* **By tenant.** Every node, edge, pattern, community and hub is of the tenant of the user.
* **By role, for Restricted edges.** A Restricted edge definition is shown only to a user of a role granted on the
  graph, and is otherwise absent from everything, as described in [Graph Registry](../GraphRegistry/index.html).
* **By case access.** The Open cases, Closed cases and confirmed figures of a node, and Open case, count only the cases
  the user could open, which is to say those where a role of the user is allowed on both the Case Workflow and the
  status of the case. A case node is likewise shown only to a user who could open that case, and is otherwise absent,
  with its edges, from the neighbourhood, Explode, paths and the trace of money.

The figures worked out in the background (Neighbours, Community, Hops to confirmed, the sizes of communities and the
members of patterns) are of the tenant as a whole and are not reduced for the user, having been worked out from
unrestricted edges only.

Each reading of a network is recorded in the audit log with the user and the tenant.
