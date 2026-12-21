---
layout: default
title: Agent Hierarchy
nav_order: 5
parent: Ask Jooby
has_children: true
---

# Agent hierarchy over the Jube service layer

Generated from the catalogue, not hand-listed: every agent below owns tools that exist in `ServiceToolCatalogue` or in
the function tool groups, every
change appears exactly once in the whole tree, and an agent holds the tools its own job needs, including the reads that look up what that job depends on. A read may appear more than once,
because an agent that can change an object holds the reads of that object as well.
Which tools each agent needs is reviewed agent by agent, against the questions it should be able to answer.

Every operation is also listed flat, one entry each, in [tool-inventory.md](tool-inventory.md). That inventory is the
backstop for this tree: when routing by meaning fails, an exact operation name, a service name or a permission number
resolves there instead.

The same tree is also written as one JSON file, [agent-hierarchy.json](agent-hierarchy.json), for anything that draws
the hierarchy rather than reads it; the map on www.jube.io is drawn from it. The build of `Jube.App` writes the file
from this page and the tool inventory (`--agent-hierarchy-map`, and `--agent-hierarchy-check` under CI), so it is
never edited by hand. The same step writes [facts.json](../../facts.json), the handful of counts (agents, tools,
operations by kind, the words of the documentation under `docs`, and the chunks of everything Ask Jooby searches) that other pages and the website quote, so that a count is read from there and never retyped.

## Shape

|                                      |                                                                                                                                                                                |
|--------------------------------------|--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| tools assigned                       | 1775, over 1403 distinct operations                                                                                                                                            |
| leaf agents                          | 233                                                                                                                                                                            |
| supervisors                          | 42                                                                                                                                                                             |
| leaves attached straight to a domain | 23                                                                                                                                                                             |
| domains                              | 10                                                                                                                                                                             |
| delegation hops                      | root → domain → supervisor → leaf is three hops and the web researcher a fourth, so the default `AskJoobyMaxSpawnDepth` (`RunContext.MaxDepth`) is 4; a collapsed slice is two |
| widest fan-out                       | 10 at the root and 9 below it, counting cross-domain reach; `RunContext.MaxFanOut` caps one spawn call at 8, not the roster                                                    |
| largest toolbox                      | 15                                                                                                                                                                             |
| shared reads                         | 372 assignments, all idempotent and non-destructive; no change is shared                                                                                                       |

### Cross-domain reach

A leaf owns an operation outright and cannot delegate, so an agent whose job needs an operation filed in another slice
has a route to it only where one is named.

Reach into another slice is widened by an edge, never by giving a second agent the same tool, because every change is
owned by exactly one leaf and that is what makes the inventory below an address book. Sharing is confined to reads of an
agent's own slice, which is not reach at all: it is the author of an object being able to see the object it is about to
change. The edges are declared in one table in `AgentDefinitions.cs` (`CrossDomainReach`), each carrying the sentence
the agent is told, and they are marked **Cross-Domain Reach** on each agent below. Four kinds recur:

* the **completions** leaf, which is the only authority on which payload fields a model actually carries and on which
  operators the rule builder offers -- reached by every domain that authors something written against a field name;
* the **invocation context** leaf, which builds the rule-evaluation context that every test bench's `Execute` operation
  takes and none of them can build;
* the **synchronisation schedule** leaf, which is the closing step of all nine rule taxonomy graphs and where every rule
  fragment is compiled, filed under platform reliability rather than beside the rules;
* **sibling slices of one artefact**, where a datasource needs the registry it hangs off and the parameters it binds to.

Domains follow the application's own navigation menu, because that is hand-authored information
architecture with the permission gate already attached to each entry. A slice is split three ways into Inspector, Test
Bench and Author **only where it exceeds seven tools**; smaller slices stay whole, and small related slices are packed
together up to the same budget. The split is by what an agent may change, not by what it may see: the Author of a slice
holds that slice's whole read surface too, including its validation, and the Inspector remains the safe default because
it holds no change at all.

### Root

#### Jooby

- **Hierarchy Placement:** Level 1, root
- **Semantic Persona:** The entry point for every request. It owns no tools of its own and exists to route a question to
  the one domain that owns the data behind it.
- **Semantic Routing Keywords:** (routes everything)
- **Toolbox:** none — routing only
- **Downstream Dependencies:** access-admin, assistant-admin, calculation-desk, case-analyst, case-workflow-admin,
  data-analyst,
  model-admin, model-risk, model-support, platform-ops

---

## Access Control and Tenancy (`access-admin`)

#### Access Control and Tenancy

- **Hierarchy Placement:** Level 2, child of Jooby
- **Semantic Persona:** Owns identity, roles, permissions, API keys and tenancy. Deliberately separated from every
  functional domain so that the agent which grants access is never the agent that uses it.
- **Semantic Routing Keywords:** user, role, permission, tenant, API key, login, logout, entitlement, segregation of
  duties, access
- **Toolbox:** none — routes to 3 supervisors and 2 leaf agents covering 57 tools
- **Downstream Dependencies:** `access-admin.entitlement`, `access-admin.identity`, `access-admin.tenancy`,
  `erasure-requests`, `preservation-summary`

#### Entitlement Supervisor

- **Hierarchy Placement:** Level 3, child of Access Control and Tenancy
- **Semantic Persona:** Routes within the entitlement slice of access control and tenancy. Holds no tools; it exists so
  the domain above it chooses between a handful of coherent specialists rather than dozens of leaves.
- **Semantic Routing Keywords:** entitlement, role, registry, permission, specification
- **Toolbox:** none — routes to 7 leaf agents covering 24 tools
- **Downstream Dependencies:** `role-registry-inspector`, `role-registry-test-bench`, `role-registry-author`,
  `role-registry-permission-inspector`, `role-registry-permission-test-bench`, `role-registry-permission-author`,
  `permission-specification`

#### Role Registry Inspector (`role-registry-inspector`)

- **Hierarchy Placement:** Level 4, child of Entitlement Supervisor
- **Semantic Persona:** Owns the role registry slice and reads only; it never changes anything and is the safe default
  for any question about current state.
- **Semantic Routing Keywords:** role, registry, inspector
- **Toolbox:**
    * `RoleRegistryList`: Lists Roles visible to the caller's tenant, keyset-paged and capped. _(permissions from
      `RoleRegistryService.ListPermissions`)_
    * `RoleRegistryFilterFields`: Lists the fields a query builder JSON filter over Role Registrys may use.
      _(permissions from `RoleRegistryService.ListPermissions`)_
    * `RoleRegistryFilter`: Returns the Role Registrys matching query builder JSON, keyset-paged and capped.
      _(permissions from `RoleRegistryService.ListPermissions`)_
    * `RoleRegistryCount`: Counts the Role Registrys matching query builder JSON, optionally grouped by a field.
      _(permissions from `RoleRegistryService.ListPermissions`)_
    * `RoleRegistryGet`: Returns a single Role by Id. _(permissions from `RoleRegistryService.RequiredPermissions`)_
    * `RoleRegistryGetByGuid`: Returns a single Role by Id. _(permissions from
      `RoleRegistryService.RequiredPermissions`)_
    * `RoleRegistryListVersions`: Lists the saved versions of one Role, newest first and capped at the newest 200.
      _(permissions from `RoleRegistryVersionHistoryService.RequiredPermissions`)_
    * `RoleRegistryPermissionFilterFields`: Lists the fields a query builder JSON filter over Role Registry Permissions
      may use. _(permissions from `RoleRegistryPermissionService.RequiredPermissions`)_
    * `RoleRegistryPermissionFilter`: Returns the Role Registry Permissions matching query builder JSON, keyset-paged
      and capped. _(permissions from `RoleRegistryPermissionService.RequiredPermissions`)_
    * `PermissionSpecificationList`: Lists rows in the global Permission Specification catalogue, keyset-paged and
      capped. _(permissions from `PermissionSpecificationService.RequiredPermissions`)_
    * `UserRegistryListByRoleRegistryGuid`: Lists the user accounts assigned to a given Role Registry, scoped to the
      caller's tenant. _(permissions from `UserRegistryService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Role Registry Test Bench (`role-registry-test-bench`)

- **Hierarchy Placement:** Level 4, child of Entitlement Supervisor
- **Semantic Persona:** Owns the role registry slice and runs the side-effect-free rehearsals: validation, rule parsing
  and trial execution, so a change can be proven before it is made.
- **Semantic Routing Keywords:** role, registry, test, bench
- **Toolbox:**
    * `RoleRegistryValidate`: Validates a Role Registry without saving it and returns every failure. _(permissions from
      `RoleRegistryService.RequiredPermissions`)_
    * `RoleRegistryList`: Lists Roles visible to the caller's tenant, keyset-paged and capped. _(permissions from
      `RoleRegistryService.ListPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Role Registry Author (`role-registry-author`)

- **Hierarchy Placement:** Level 4, child of Entitlement Supervisor
- **Semantic Persona:** Owns the role registry slice, including the default security roles the platform ships (whether
  the tenant has been given them, giving them once and resetting them), and is the only agent that mutates this slice;
  every call needs explicit confirmation and, where the slice is preservation-managed, a pre-change snapshot.
- **Semantic Routing Keywords:** role, registry, author, default roles, provision, reset
- **Toolbox:**
    * `RoleRegistryList`: Lists Roles visible to the caller's tenant, keyset-paged and capped. _(permissions from
      `RoleRegistryService.ListPermissions`)_
    * `RoleRegistryFilterFields`: Lists the fields a query builder JSON filter over Role Registrys may use.
      _(permissions from `RoleRegistryService.ListPermissions`)_
    * `RoleRegistryFilter`: Returns the Role Registrys matching query builder JSON, keyset-paged and capped.
      _(permissions from `RoleRegistryService.ListPermissions`)_
    * `RoleRegistryCount`: Counts the Role Registrys matching query builder JSON, optionally grouped by a field.
      _(permissions from `RoleRegistryService.ListPermissions`)_
    * `RoleRegistryGet`: Returns a single Role by Id. _(permissions from `RoleRegistryService.RequiredPermissions`)_
    * `RoleRegistryGetByGuid`: Returns a single Role by Id. _(permissions from
      `RoleRegistryService.RequiredPermissions`)_
    * `RoleRegistryValidate`: Validates a Role Registry without saving it and returns every failure. _(permissions from
      `RoleRegistryService.RequiredPermissions`)_
    * `RoleRegistryCreate`: Creates a Role; calling twice creates two. **Write — confirmation required** _(permissions
      from `RoleRegistryService.RequiredPermissions`)_
    * `RoleRegistryUpdate`: Updates a Role; overwrites, writes a version-audit row. **Write — confirmation required**
      _(permissions from `RoleRegistryService.RequiredPermissions`)_
    * `RoleRegistryDelete`: Soft-deletes a Role; reversible only by direct database action. **Write — confirmation
      required** _(permissions from `RoleRegistryService.RequiredPermissions`)_
    * `DefaultProvisionRoleState`: Returns whether the default security roles with their permissions have been
      provisioned for the tenant, who did it and when, and what a reset would do: how many are still as shipped, how
      many a person has changed and how many are missing. Changes nothing. _(permissions from
      `DefaultProvisionService.RoleStateRequiredPermissions`)_
    * `DefaultProvisionRoleProvision`: Copies the default security roles with their permissions into the tenant, once.
      Refused unless the caller holds every permission the default roles carry. A tenant that has already been
      provisioned cannot be provisioned again and must reset instead. Nothing is removed. **Write — confirmation
      required** _(permissions from `DefaultProvisionService.RoleRequiredPermissions`)_
    * `DefaultProvisionRoleReset`: Brings the tenant's provisioned default security roles back to what the platform
      ships. Each default role gets its default permissions and its default name back, its users stay in it, a locked
      role is left as it is, a deleted default role is created again, and a role a person created is never touched. Only
      for a tenant that has already been provisioned. **Write — confirmation required** _(permissions from
      `DefaultProvisionService.RoleRequiredPermissions`)_
    * `UserRegistryListByRoleRegistryGuid`: Lists the user accounts assigned to a given Role Registry, scoped to the
      caller's tenant. _(permissions from `UserRegistryService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Role Registry Permission Inspector (`role-registry-permission-inspector`)

- **Hierarchy Placement:** Level 4, child of Entitlement Supervisor
- **Semantic Persona:** Owns the role registry permission slice and reads only; it never changes anything and is the
  safe default for any question about current state.
- **Semantic Routing Keywords:** role, registry, permission, inspector
- **Toolbox:**
    * `RoleRegistryPermissionList`: Lists Role Registry Permission grants visible to the caller's tenant, keyset-paged
      and capped. _(permissions from `RoleRegistryPermissionService.RequiredPermissions`)_
    * `RoleRegistryPermissionFilterFields`: Lists the fields a query builder JSON filter over Role Registry Permissions
      may use. _(permissions from `RoleRegistryPermissionService.RequiredPermissions`)_
    * `RoleRegistryPermissionFilter`: Returns the Role Registry Permissions matching query builder JSON, keyset-paged
      and capped. _(permissions from `RoleRegistryPermissionService.RequiredPermissions`)_
    * `RoleRegistryPermissionCount`: Counts the Role Registry Permissions matching query builder JSON, optionally
      grouped by a field. _(permissions from `RoleRegistryPermissionService.RequiredPermissions`)_
    * `RoleRegistryPermissionGet`: Returns a single Role Registry Permission grant by Id. _(permissions from
      `RoleRegistryPermissionService.RequiredPermissions`)_
    * `RoleRegistryPermissionGetByGuid`: Returns a single Role Registry Permission grant by Id. _(permissions from
      `RoleRegistryPermissionService.RequiredPermissions`)_
    * `RoleRegistryPermissionListVersions`: Lists the saved versions of one Role Permission, newest first and capped at
      the newest 200. _(permissions from `RoleRegistryPermissionVersionHistoryService.RequiredPermissions`)_
    * `RoleRegistryList`: Lists Roles visible to the caller's tenant, keyset-paged and capped. _(permissions from
      `RoleRegistryService.ListPermissions`)_
    * `PermissionSpecificationList`: Lists rows in the global Permission Specification catalogue, keyset-paged and
      capped. _(permissions from `PermissionSpecificationService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Role Registry Permission Test Bench (`role-registry-permission-test-bench`)

- **Hierarchy Placement:** Level 4, child of Entitlement Supervisor
- **Semantic Persona:** Owns the role registry permission slice and runs the side-effect-free rehearsals: validation,
  rule parsing and trial execution, so a change can be proven before it is made.
- **Semantic Routing Keywords:** role, registry, permission, test, bench
- **Toolbox:**
    * `RoleRegistryPermissionValidate`: Validates a Role Registry Permission without saving it and returns every
      failure. _(permissions from `RoleRegistryPermissionService.RequiredPermissions`)_
    * `RoleRegistryList`: Lists Roles visible to the caller's tenant, keyset-paged and capped. _(permissions from
      `RoleRegistryService.ListPermissions`)_
    * `PermissionSpecificationList`: Lists rows in the global Permission Specification catalogue, keyset-paged and
      capped. _(permissions from `PermissionSpecificationService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Role Registry Permission Author (`role-registry-permission-author`)

- **Hierarchy Placement:** Level 4, child of Entitlement Supervisor
- **Semantic Persona:** Owns the role registry permission slice and is the only agent that mutates this slice; every
  call needs explicit confirmation and, where the slice is preservation-managed, a pre-change snapshot.
- **Semantic Routing Keywords:** role, registry, permission, author
- **Toolbox:**
    * `RoleRegistryPermissionList`: Lists Role Registry Permission grants visible to the caller's tenant, keyset-paged
      and capped. _(permissions from `RoleRegistryPermissionService.RequiredPermissions`)_
    * `RoleRegistryPermissionFilterFields`: Lists the fields a query builder JSON filter over Role Registry Permissions
      may use. _(permissions from `RoleRegistryPermissionService.RequiredPermissions`)_
    * `RoleRegistryPermissionFilter`: Returns the Role Registry Permissions matching query builder JSON, keyset-paged
      and capped. _(permissions from `RoleRegistryPermissionService.RequiredPermissions`)_
    * `RoleRegistryPermissionCount`: Counts the Role Registry Permissions matching query builder JSON, optionally
      grouped by a field. _(permissions from `RoleRegistryPermissionService.RequiredPermissions`)_
    * `RoleRegistryPermissionGet`: Returns a single Role Registry Permission grant by Id. _(permissions from
      `RoleRegistryPermissionService.RequiredPermissions`)_
    * `RoleRegistryPermissionGetByGuid`: Returns a single Role Registry Permission grant by Id. _(permissions from
      `RoleRegistryPermissionService.RequiredPermissions`)_
    * `RoleRegistryPermissionValidate`: Validates a Role Registry Permission without saving it and returns every
      failure. _(permissions from `RoleRegistryPermissionService.RequiredPermissions`)_
    * `RoleRegistryPermissionCreate`: Grants a Permission Specification to a Role Registry; calling twice creates two
      grants. **Write — confirmation required** _(permissions from `RoleRegistryPermissionService.RequiredPermissions`)_
    * `RoleRegistryPermissionUpdate`: Updates a Role Registry Permission grant; writes a version-audit row. **Write —
      confirmation required** _(permissions from `RoleRegistryPermissionService.RequiredPermissions`)_
    * `RoleRegistryPermissionDelete`: Soft-deletes a Role Registry Permission grant; reversible only by direct database
      action. **Write — confirmation required** _(permissions from `RoleRegistryPermissionService.RequiredPermissions`)_
    * `RoleRegistryList`: Lists Roles visible to the caller's tenant, keyset-paged and capped. _(permissions from
      `RoleRegistryService.ListPermissions`)_
    * `PermissionSpecificationList`: Lists rows in the global Permission Specification catalogue, keyset-paged and
      capped. _(permissions from `PermissionSpecificationService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Permission Specification (`permission-specification`)

- **Hierarchy Placement:** Level 4, child of Entitlement Supervisor
- **Semantic Persona:** Owns the permission specification slice end to end, which is small enough that reads and writes
  stay with one agent.
- **Semantic Routing Keywords:** permission, specification
- **Toolbox:**
    * `PermissionSpecificationList`: Lists rows in the global Permission Specification catalogue, keyset-paged and
      capped. _(permissions from `PermissionSpecificationService.RequiredPermissions`)_
    * `RoleRegistryPermissionFilterFields`: Lists the fields a query builder JSON filter over Role Registry Permissions
      may use. _(permissions from `RoleRegistryPermissionService.RequiredPermissions`)_
    * `RoleRegistryPermissionFilter`: Returns the Role Registry Permissions matching query builder JSON, keyset-paged
      and capped. _(permissions from `RoleRegistryPermissionService.RequiredPermissions`)_
    * `RoleRegistryList`: Lists Roles visible to the caller's tenant, keyset-paged and capped. _(permissions from
      `RoleRegistryService.ListPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Identity Supervisor

- **Hierarchy Placement:** Level 3, child of Access Control and Tenancy
- **Semantic Persona:** Routes within the identity slice of access control and tenancy. Holds no tools; it exists so the
  domain above it chooses between a handful of coherent specialists rather than dozens of leaves.
- **Semantic Routing Keywords:** identity, user, registry, in, tenant, api, key, login, logout
- **Toolbox:** none — routes to 4 leaf agents covering 18 tools
- **Downstream Dependencies:** `user-registry-inspector`, `user-registry-test-bench`, `user-registry-author`,
  `user-observability`

#### User Registry Inspector (`user-registry-inspector`)

- **Hierarchy Placement:** Level 4, child of Identity Supervisor
- **Semantic Persona:** Owns the user registry slice and reads only; it never changes anything and is the safe default
  for any question about current state.
- **Semantic Routing Keywords:** user, registry, inspector
- **Toolbox:**
    * `UserRegistryList`: Lists user accounts for the caller's tenant, keyset-paged and capped. _(permissions from
      `UserRegistryService.RequiredPermissions`)_
    * `UserRegistryFilterFields`: Lists the fields a query builder JSON filter over User Registrys may use.
      _(permissions from `UserRegistryService.RequiredPermissions`)_
    * `UserRegistryFilter`: Returns the User Registrys matching query builder JSON, keyset-paged and capped.
      _(permissions from `UserRegistryService.RequiredPermissions`)_
    * `UserRegistryCount`: Counts the User Registrys matching query builder JSON, optionally grouped by a field.
      _(permissions from `UserRegistryService.RequiredPermissions`)_
    * `UserRegistryGet`: Returns one user account by id, scoped to the caller's tenant. _(permissions from
      `UserRegistryService.RequiredPermissions`)_
    * `UserRegistryGetByGuid`: Returns one user account by Guid, scoped to the caller's tenant. _(permissions from
      `UserRegistryService.RequiredPermissions`)_
    * `UserRegistryListByRoleRegistryGuid`: Lists the user accounts assigned to a given Role Registry, scoped to the
      caller's tenant. _(permissions from `UserRegistryService.RequiredPermissions`)_
    * `UserRegistryListVersions`: Lists the saved versions of one User, newest first and capped at the newest 200.
      _(permissions from `UserRegistryVersionHistoryService.RequiredPermissions`)_
    * `RoleRegistryList`: Lists Roles visible to the caller's tenant, keyset-paged and capped. _(permissions from
      `RoleRegistryService.ListPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### User Registry Test Bench (`user-registry-test-bench`)

- **Hierarchy Placement:** Level 4, child of Identity Supervisor
- **Semantic Persona:** Owns the user registry slice and runs the side-effect-free rehearsals: validation, rule parsing
  and trial execution, so a change can be proven before it is made.
- **Semantic Routing Keywords:** user, registry, test, bench
- **Toolbox:**
    * `UserRegistryValidate`: Validates an User Registry without saving it and returns every failure. _(permissions from
      `UserRegistryService.RequiredPermissions`)_
    * `RoleRegistryList`: Lists Roles visible to the caller's tenant, keyset-paged and capped. _(permissions from
      `RoleRegistryService.ListPermissions`)_
    * `UserRegistryList`: Lists user accounts for the caller's tenant, keyset-paged and capped. _(permissions from
      `UserRegistryService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### User Registry Author (`user-registry-author`)

- **Hierarchy Placement:** Level 4, child of Identity Supervisor
- **Semantic Persona:** Owns the user registry slice and is the only agent that mutates this slice; every call needs
  explicit confirmation and, where the slice is preservation-managed, a pre-change snapshot.
- **Semantic Routing Keywords:** user, registry, author
- **Toolbox:**
    * `UserRegistryList`: Lists user accounts for the caller's tenant, keyset-paged and capped. _(permissions from
      `UserRegistryService.RequiredPermissions`)_
    * `UserRegistryFilterFields`: Lists the fields a query builder JSON filter over User Registrys may use.
      _(permissions from `UserRegistryService.RequiredPermissions`)_
    * `UserRegistryFilter`: Returns the User Registrys matching query builder JSON, keyset-paged and capped.
      _(permissions from `UserRegistryService.RequiredPermissions`)_
    * `UserRegistryCount`: Counts the User Registrys matching query builder JSON, optionally grouped by a field.
      _(permissions from `UserRegistryService.RequiredPermissions`)_
    * `UserRegistryGet`: Returns one user account by id, scoped to the caller's tenant. _(permissions from
      `UserRegistryService.RequiredPermissions`)_
    * `UserRegistryGetByGuid`: Returns one user account by Guid, scoped to the caller's tenant. _(permissions from
      `UserRegistryService.RequiredPermissions`)_
    * `UserRegistryListByRoleRegistryGuid`: Lists the user accounts assigned to a given Role Registry, scoped to the
      caller's tenant. _(permissions from `UserRegistryService.RequiredPermissions`)_
    * `UserRegistryValidate`: Validates an User Registry without saving it and returns every failure. _(permissions from
      `UserRegistryService.RequiredPermissions`)_
    * `UserRegistryCreate`: Registers a user account under a Role Registry in the caller's tenant; calling twice creates
      two. **Write — confirmation required** _(permissions from `UserRegistryService.RequiredPermissions`)_
    * `UserRegistryUpdate`: Updates a user account in the caller's tenant by id. Never touches the password. **Write —
      confirmation required** _(permissions from `UserRegistryService.RequiredPermissions`)_
    * `UserRegistryDelete`: Soft-deletes a user account in the caller's tenant by id. **Write — confirmation required**
      _(permissions from `UserRegistryService.RequiredPermissions`)_
    * `RoleRegistryList`: Lists Roles visible to the caller's tenant, keyset-paged and capped. _(permissions from
      `RoleRegistryService.ListPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### User Observability (`user-observability`)

- **Hierarchy Placement:** Level 4, child of Identity Supervisor
- **Semantic Persona:** Owns the user observability slice end to end, which is small enough that reads and writes stay
  with one agent. It holds 2 mutating tools, so a confirmation is required before any of them runs.
- **Semantic Routing Keywords:** user, in, tenant, registry, api, key, login, logout
- **Toolbox:**
    * `UserInTenantList`: Lists the users allocated to the caller's own tenant, keyset-paged and capped. _(permissions
      from `UserInTenantService.RequiredPermissions`)_
    * `UserInTenantGetCurrentTenantRegistry`: Returns the caller's own tenant allocation, or nothing if unallocated.
      _(permissions from `UserInTenantService.RequiredPermissions`)_
    * `UserInTenantSwitchTenant`: Switches the caller to a different tenant; restricted to a Landlord caller. **Write —
      confirmation required** _(permissions from `UserInTenantService.RequiredPermissions`)_
    * `UserRegistryApiKeyListByUserRegistryId`: Lists the API keys issued against a UserRegistry, masked to an
      8-character display prefix. _(permissions from `UserRegistryApiKeyService.RequiredPermissions`)_
    * `UserRegistryApiKeyDelete`: Revokes an API key; reversible only by direct database action. A repeat call on an
      already-revoked key succeeds as a no-op if it was fully removed, or is reported not-found if it belongs to another
      tenant. **Write — confirmation required** _(permissions from `UserRegistryApiKeyService.RequiredPermissions`)_
    * `UserLoginList`: Lists the Login Audit Trail -- every sign-in attempt, successful or not, across all three schemes
      (Username/Password, Negotiate, OAuth/OpenID Connect), most recent first, capped at 100000, with optional
      date-range and substring search (Crea… _(permissions from `UserLoginService.RequiredPermissions`)_
    * `UserLogoutList`: Lists the Logout Audit Trail -- every time a session was cut (the user logged out, an
      administrator revoked the user's tokens, or a password change revoked the earlier sessions), most recent first,
      capped at 100000, with optional date-range… _(permissions from `UserLogoutService.RequiredPermissions`)_
    * `UserRegistryList`: Lists user accounts for the caller's tenant, keyset-paged and capped. _(permissions from
      `UserRegistryService.RequiredPermissions`)_
    * `TenantRegistryList`: Lists registered Tenants, Id-ascending, keyset-paged and capped. Landlord-only.
      _(permissions from `TenantRegistryService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Erasure Requests (`erasure-requests`)

- **Hierarchy Placement:** Level 3, child of Access Control and Tenancy
- **Semantic Persona:** Owns the erasure slice: the erasure requests of the tenant, a preview of what erasing one
  subject would meet, and asking for or withdrawing an erasure. Approving or rejecting an erasure is a human act it
  cannot perform. It holds 2 mutating tools, so a confirmation is required before any of them runs.
- **Semantic Routing Keywords:** erasure, GDPR, right to be forgotten, data subject, subject, preview, retention, legal
  hold
- **Toolbox:**
    * `ErasureList`: Lists the erasure requests of the caller's tenant with their state, the subject and who asked.
      _(permissions from `ErasureService.RequiredPermissions`)_
    * `ErasurePreview`: Counts what an erasure of one subject would meet, without erasing or recording anything, and
      says whether it would be refused: under legal hold, an open case, inside the retention minimum, or nothing found.
      _(permissions from `ErasureService.RequiredPermissions`)_
    * `ErasureRequest`: Asks for the archived data of one subject to be erased, with the reason (for example a data
      subject request reference). **Write — confirmation required** _(permissions from
      `ErasureService.RequiredPermissions`)_
    * `ErasureRetract`: Withdraws the caller's own pending erasure request before it is decided. **Write — confirmation
      required** _(permissions from `ErasureService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Preservation Summary (`preservation-summary`)

- **Hierarchy Placement:** Level 3, child of Access Control and Tenancy
- **Semantic Persona:** Owns the preservation slice of access control and tenancy and reads only: what an export of the
  tenant's own configuration would carry, section by section, with how many entities and bytes each include switch adds
  and the fewest characters an export password may have. It never exports, imports or changes anything; those take a
  password or a file and are done on the Preservation page.
- **Semantic Routing Keywords:** preservation, export, package, jemp, size, summary, backup
- **Toolbox:**
    * `PreservationSummary`: Describes what an export of the caller's tenant would carry, section by section, with
      sizes, including the three large switches (Exhaustive training detail, Exhaustive dataset rows and dataset upload
      content, all on by default and needing Exhaustive), the largest package it will export, and a warning naming any
      Exhaustive instances that are queued or still training. Nothing is exported. _(permissions from
      `PreservationService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Tenancy Supervisor

- **Hierarchy Placement:** Level 3, child of Access Control and Tenancy
- **Semantic Persona:** Routes within the tenancy slice of access control and tenancy. Holds no tools; it exists so the
  domain above it chooses between a handful of coherent specialists rather than dozens of leaves.
- **Semantic Routing Keywords:** tenancy, tenant, registry
- **Toolbox:** none — routes to 3 leaf agents covering 10 tools
- **Downstream Dependencies:** `tenant-registry-inspector`, `tenant-registry-test-bench`, `tenant-registry-author`

#### Tenant Registry Inspector (`tenant-registry-inspector`)

- **Hierarchy Placement:** Level 4, child of Tenancy Supervisor
- **Semantic Persona:** Owns the tenant registry slice and reads only; it never changes anything and is the safe default
  for any question about current state.
- **Semantic Routing Keywords:** tenant, registry, inspector
- **Toolbox:**
    * `TenantRegistryList`: Lists registered Tenants, Id-ascending, keyset-paged and capped. Landlord-only.
      _(permissions from `TenantRegistryService.RequiredPermissions`)_
    * `TenantRegistryFilterFields`: Lists the fields a query builder JSON filter over Tenant Registrys may use.
      _(permissions from `TenantRegistryService.RequiredPermissions`)_
    * `TenantRegistryFilter`: Returns the Tenant Registrys matching query builder JSON, keyset-paged and capped.
      _(permissions from `TenantRegistryService.RequiredPermissions`)_
    * `TenantRegistryCount`: Counts the Tenant Registrys matching query builder JSON, optionally grouped by a field.
      _(permissions from `TenantRegistryService.RequiredPermissions`)_
    * `TenantRegistryGet`: Returns a single Tenant by Id. Landlord-only. _(permissions from
      `TenantRegistryService.RequiredPermissions`)_
    * `TenantRegistryListVersions`: Lists the saved versions of one Tenant, newest first and capped at the newest 200.
      _(permissions from `TenantRegistryVersionHistoryService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Tenant Registry Test Bench (`tenant-registry-test-bench`)

- **Hierarchy Placement:** Level 4, child of Tenancy Supervisor
- **Semantic Persona:** Owns the tenant registry slice and runs the side-effect-free rehearsals: validation, rule
  parsing and trial execution, so a change can be proven before it is made.
- **Semantic Routing Keywords:** tenant, registry, test, bench
- **Toolbox:**
    * `TenantRegistryValidate`: Validates a Tenant Registry without saving it and returns every failure. _(permissions
      from `TenantRegistryService.RequiredPermissions`)_
    * `TenantRegistryList`: Lists registered Tenants, Id-ascending, keyset-paged and capped. Landlord-only.
      _(permissions from `TenantRegistryService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Tenant Registry Author (`tenant-registry-author`)

- **Hierarchy Placement:** Level 4, child of Tenancy Supervisor
- **Semantic Persona:** Owns the tenant registry slice and is the only agent that mutates this slice; every call needs
  explicit confirmation and, where the slice is preservation-managed, a pre-change snapshot.
- **Semantic Routing Keywords:** tenant, registry, author
- **Toolbox:**
    * `TenantRegistryList`: Lists registered Tenants, Id-ascending, keyset-paged and capped. Landlord-only.
      _(permissions from `TenantRegistryService.RequiredPermissions`)_
    * `TenantRegistryFilterFields`: Lists the fields a query builder JSON filter over Tenant Registrys may use.
      _(permissions from `TenantRegistryService.RequiredPermissions`)_
    * `TenantRegistryFilter`: Returns the Tenant Registrys matching query builder JSON, keyset-paged and capped.
      _(permissions from `TenantRegistryService.RequiredPermissions`)_
    * `TenantRegistryCount`: Counts the Tenant Registrys matching query builder JSON, optionally grouped by a field.
      _(permissions from `TenantRegistryService.RequiredPermissions`)_
    * `TenantRegistryGet`: Returns a single Tenant by Id. Landlord-only. _(permissions from
      `TenantRegistryService.RequiredPermissions`)_
    * `TenantRegistryValidate`: Validates a Tenant Registry without saving it and returns every failure. _(permissions
      from `TenantRegistryService.RequiredPermissions`)_
    * `TenantRegistryCreate`: Creates a Tenant; calling twice creates two. Landlord-only. **Write — confirmation
      required** _(permissions from `TenantRegistryService.RequiredPermissions`)_
    * `TenantRegistryUpdate`: Updates a Tenant; overwrites, writes a version-audit row. Landlord-only. **Write —
      confirmation required** _(permissions from `TenantRegistryService.RequiredPermissions`)_
    * `TenantRegistryDelete`: Soft-deletes a Tenant; reversible only by direct database action. Landlord-only. **Write —
      confirmation required** _(permissions from `TenantRegistryService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

---

## Assistant Conversation Administration (`assistant-admin`)

#### Assistant Conversation Administration

- **Hierarchy Placement:** Level 2, child of Jooby
- **Semantic Persona:** Administers the assistant's own stored conversations and retrieval corpus. Strictly
  housekeeping: it can list and search what the assistant has recorded, never start a run or spawn another agent.
- **Semantic Routing Keywords:** conversation history, transcript, retrieval corpus, RAG chunk, assistant housekeeping
- **Toolbox:** none — routes to 2 leaf agents covering 20 tools
- **Downstream Dependencies:** `ask-jooby-observability`, `ask-jooby-model-benchmark`

#### Ask Jooby Observability (`ask-jooby-observability`)

- **Hierarchy Placement:** Level 3, child of Assistant Conversation Administration
- **Semantic Persona:** Owns the ask jooby observability slice end to end, which is small enough that reads and writes
  stay with one agent. It holds 2 mutating tools, so a confirmation is required before any of them runs.
- **Semantic Routing Keywords:** ask, jooby, conversation, rag, chunk
- **Toolbox:**
    * `AskJoobyConversationList`: Lists AskJooby conversations for the caller's tenant, most recently active first.
      _(permissions from `AskJoobyConversationService.RequiredPermissions`)_
    * `AskJoobyConversationCreate`: Starts a new, empty, untitled AskJooby conversation in the caller's tenant.
      **Write — confirmation required** _(permissions from `AskJoobyConversationService.RequiredPermissions`)_
    * `AskJoobyConversationGetMessages`: Returns the full transcript of one conversation, oldest first. _(permissions
      from `AskJoobyConversationService.RequiredPermissions`)_
    * `AskJoobyConversationSendMessage`: Sends a message to Jooby and streams the reply, persisting both sides of the
      exchange. **Write — confirmation required** _(permissions from `AskJoobyConversationService.RequiredPermissions`)_
    * `AskJoobyRagChunkSearch`: Searches the Pasture and returns the most relevant Bites, ranked by reciprocal-rank
      fusion of full-text and vector search. _(permissions from `AskJoobyRagChunkService.RequiredPermissions`)_
    * `DynamicSqlQueryLogList`: Lists Ask Jooby SQL query log rows -- one row per statement Ask Jooby ran against the
      read-only SQL executor -- most recent first, with the user, the outcome (Succeeded, Failed or Timed… _(permissions
      from `DynamicSqlQueryLogService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Ask Jooby Model Benchmark (`ask-jooby-model-benchmark`)

- **Hierarchy Placement:** Level 3, child of Assistant Conversation Administration
- **Semantic Persona:** Owns the compatibility check and benchmark of the models Ask Jooby can run on. A model profile
  names a candidate model and the endpoint it is served from; a check finds whether the model can run Ask Jooby at all
  and what it can be trusted with, and a benchmark runs the golden asks against it. Landlord only, because the prompts
  of a run leave the platform and spend tokens. It holds 4 mutating tools, so a confirmation is required before any of
  them runs.
- **Semantic Routing Keywords:** model, benchmark, compatibility, profile, endpoint, probe, golden asks, recommendation,
  memory tier
- **Toolbox:**
    * `AskJoobyModelProfileList`: Lists the model profiles: candidate models and the endpoints they are served from,
      with their reasoning setup, memory tier and prices. Keys are never returned. Landlord only. _(permissions from
      `AskJoobyModelProfileService.RequiredPermissions`)_
    * `AskJoobyModelProfileGet`: Returns one model profile by its numeric identifier. Landlord only. _(permissions from
      `AskJoobyModelProfileService.RequiredPermissions`)_
    * `AskJoobyModelProfileGetByGuid`: Returns one model profile by its guid. Landlord only. _(permissions from
      `AskJoobyModelProfileService.RequiredPermissions`)_
    * `AskJoobyModelProfileValidate`: Checks a model profile without saving it and returns the findings. Landlord only.
      _(permissions from `AskJoobyModelProfileService.RequiredPermissions`)_
    * `AskJoobyModelProfileCreate`: Creates a model profile. The key is set separately in the page and never through an
      agent. Landlord only. **Write — confirmation required** _(permissions from
      `AskJoobyModelProfileService.RequiredPermissions`)_
    * `AskJoobyModelProfileUpdate`: Changes a model profile. Landlord only. **Write — confirmation required**
      _(permissions from `AskJoobyModelProfileService.RequiredPermissions`)_
    * `AskJoobyModelProfileDelete`: Removes a model profile and its stored key. Refused while a run of it is active.
      Landlord only. **Write — confirmation required** _(permissions from
      `AskJoobyModelProfileService.RequiredPermissions`)_
    * `AskJoobyBenchmarkInstanceStart`: Queues a compatibility check or a benchmark of a model profile. The prompts of
      the run are sent to the endpoint of the profile and tokens are spent, so ConfirmExternalEgress must be true.
      Landlord only. **Write — confirmation required** _(permissions from
      `AskJoobyBenchmarkInstanceService.RequiredPermissions`)_
    * `AskJoobyBenchmarkInstanceList`: Lists the compatibility checks and benchmark runs, newest first, with status,
      progress and counts. Landlord only. _(permissions from `AskJoobyBenchmarkInstanceService.RequiredPermissions`)_
    * `AskJoobyBenchmarkInstanceGet`: Returns one run with its status, progress, stop cause and tokens, optionally
      waiting up to 30 seconds for it to finish. Landlord only. _(permissions from
      `AskJoobyBenchmarkInstanceService.RequiredPermissions`)_
    * `AskJoobyBenchmarkInstanceListProbeResults`: Lists the probes of a compatibility check with their outcome, what
      was observed and what to change. Landlord only. _(permissions from
      `AskJoobyBenchmarkInstanceService.RequiredPermissions`)_
    * `AskJoobyBenchmarkInstanceListAskResults`: Lists the asks of a benchmark run with pass or fail, tools called
      against expected, tokens, time and failures. Landlord only. _(permissions from
      `AskJoobyBenchmarkInstanceService.RequiredPermissions`)_
    * `AskJoobyBenchmarkInstanceSummary`: Summarises a benchmark run per capability area, or the roles a model can fill
      for a compatibility check. Landlord only. _(permissions from
      `AskJoobyBenchmarkInstanceService.RequiredPermissions`)_
    * `AskJoobyBenchmarkInstanceCompare`: Compares benchmark runs side by side and recommends the smallest model that
      clears the bar per role and memory tier. Landlord only. _(permissions from
      `AskJoobyBenchmarkInstanceService.RequiredPermissions`)_
    * `AskJoobyBenchmarkInstanceCancel`: Stops a pending or running run, keeping any partial result. Landlord only.
      **Write — confirmation required** _(permissions from `AskJoobyBenchmarkInstanceService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

---

## Exact Calculation Desk (`calculation-desk`)

#### Exact Calculation Desk

- **Hierarchy Placement:** Level 2, child of Jooby
- **Semantic Persona:** Owns exact calculation over values already in hand: dates and time zones, money and thresholds,
  percentages and rounding, name matching and list comparison, text, and identifiers, coordinates and encodings. It
  reads and changes nothing on the platform.
- **Semantic Routing Keywords:** calculate, arithmetic, add, subtract, difference, shortfall, business days, time zone,
  percentage, IBAN, distance, similarity, decode
- **Toolbox:** none — routes to 6 supervisors covering 177 tools
- **Downstream Dependencies:** `calculation-desk.dates-and-time`, `calculation-desk.money-and-thresholds`,
  `calculation-desk.numbers`, `calculation-desk.matching-and-lists`, `calculation-desk.text`,
  `calculation-desk.identifiers-and-data`

#### Dates and Time Supervisor

- **Hierarchy Placement:** Level 3, child of Exact Calculation Desk
- **Semantic Persona:** Routes within the dates and time slice of the exact calculation desk. It holds the reads of its
  specialists, so it answers a single calculation itself, and hands a larger job to one of them.
- **Semantic Routing Keywords:** date, time, time zone, business day, weekday, fiscal period
- **Toolbox:** none — routes to 4 leaf agents covering 30 tools
- **Downstream Dependencies:** `calc-calendar-facts`, `calc-date-arithmetic`, `calc-time-zones-and-formats`,
  `calc-clock-and-identifiers`

#### Calendar Facts (`calc-calendar-facts`)

- **Hierarchy Placement:** Level 4, child of Dates and Time Supervisor
- **Semantic Persona:** Calendar facts about a date: weekday, week, fiscal period, business hours and period
  boundaries. Every operation is an exact function over values the caller supplies and changes nothing.
- **Semantic Routing Keywords:** weekday, week number, quarter, fiscal period, business hours
- **Toolbox:**
    * `DescribeDate`: Calendar facts about one date in a single call: weekday name, day of year, ISO week number,
      calendar quarter, days in the month, whether it is a weekend, the last day of its month, and whether its year is
      a leap year. Use it instead of working out weekdays or week numbers by hand. _(permissions from
      `FunctionToolPermissions.Required`)_
    * `PeriodBoundaries`: First and last instant of the day, week, month, quarter or year containing a date; the week
      can start on any weekday. End is the last tick of the period, so an instant is inside when Start <= instant <=
      End. _(permissions from `FunctionToolPermissions.Required`)_
    * `FiscalPeriod`: Fiscal year and fiscal quarter of a date when the fiscal year starts in a given month. The fiscal
      year is named after the calendar year in which it ends; with an April start, 2026-08-17 is fiscal 2027 quarter 2.
      _(permissions from `FunctionToolPermissions.Required`)_
    * `DaysInMonth`: Number of days in a given month of a given year, allowing for leap years; February 2028 has 29.
      _(permissions from `FunctionToolPermissions.Required`)_
    * `IsLeapYear`: Whether a year is a Gregorian leap year: divisible by 4, except centuries not divisible by 400;
      2000 and 2028 are, 1900 and 2026 are not. _(permissions from `FunctionToolPermissions.Required`)_
    * `IsWithinBusinessHours`: Whether the clock time of a date-time falls in business hours, from startHour inclusive
      to endHour exclusive, optionally on weekdays only. Convert to the customer's local time zone first when that
      matters. _(permissions from `FunctionToolPermissions.Required`)_
    * `IsSameCalendarDay`: Whether two date-times fall on the same calendar date, ignoring the time of day. Convert
      both to the same time zone first. _(permissions from `FunctionToolPermissions.Required`)_
- **Downstream Dependencies:** none (leaf)

#### Date Arithmetic (`calc-date-arithmetic`)

- **Hierarchy Placement:** Level 4, child of Dates and Time Supervisor
- **Semantic Persona:** Adding to dates and measuring between them, including business days, ages and interval overlap.
  Every operation is an exact function over values the caller supplies and changes nothing.
- **Semantic Routing Keywords:** add to date, business days, age, interval
- **Toolbox:**
    * `AddToDate`: Adds (or with a negative amount subtracts) a number of units to a date-time. Months and Years keep
      the day where possible and clamp to month end, so 2026-01-31 plus 1 month is 2026-02-28. _(permissions from
      `FunctionToolPermissions.Required`)_
    * `AddBusinessDays`: Moves a date forward (or backward, if negative) by a number of Monday-to-Friday business days,
      skipping weekends; Friday plus 1 is Monday. Public holidays are not known and are not skipped. _(permissions from
      `FunctionToolPermissions.Required`)_
    * `BusinessDaysBetween`: Number of Monday-to-Friday days after the start date up to and including the end date;
      negative when the end is earlier. Wednesday to the following Wednesday is 5. Public holidays are not known. _(
      permissions from `FunctionToolPermissions.Required`)_
    * `TimeBetween`: Exact elapsed time from a start to an end date-time in several units at once: total days, hours,
      minutes and seconds (fractional), plus completed whole months and whole years. Values are negative when the end
      is earlier. _(permissions from `FunctionToolPermissions.Required`)_
    * `AgeAsOf`: Age in completed years and in days of someone or something born on a date, measured at an as-of date;
      born 1990-06-15 is 35 on 2026-06-14 and 36 the next day. Use CurrentUtcTime for today's date. _(permissions from
      `FunctionToolPermissions.Required`)_
    * `IntervalsOverlap`: Whether two time intervals overlap. Intervals are half-open (start included, end excluded),
      so one ending exactly when the other starts does not overlap. _(permissions from
      `FunctionToolPermissions.Required`)_
    * `IsDateBetween`: Whether a date-time lies within an inclusive range from a start to an end. Use it for effective
      dates, statement periods and lookback windows. _(permissions from `FunctionToolPermissions.Required`)_
- **Downstream Dependencies:** none (leaf)

#### Time Zones and Formats (`calc-time-zones-and-formats`)

- **Hierarchy Placement:** Level 4, child of Dates and Time Supervisor
- **Semantic Persona:** Time zone conversion, offsets, daylight saving, Unix epoch and date-time formats. Every
  operation is an exact function over values the caller supplies and changes nothing.
- **Semantic Routing Keywords:** time zone, offset, daylight saving, Unix epoch, format
- **Toolbox:**
    * `ConvertUtcToTimeZone`: Converts a UTC date-time to the local wall-clock time in an IANA time zone such as
      Europe/London or Asia/Kolkata, allowing for daylight saving. The result has no zone marker. _(permissions from
      `FunctionToolPermissions.Required`)_
    * `ConvertTimeZoneToUtc`: Converts a local wall-clock date-time in an IANA time zone to UTC, allowing for daylight
      saving. A local time skipped by a clock change is refused. _(permissions from
      `FunctionToolPermissions.Required`)_
    * `ConvertBetweenTimeZones`: Converts a local wall-clock date-time in one IANA time zone to the wall-clock time in
      another; 09:00 in Europe/London in July is 04:00 in America/New_York. _(permissions from
      `FunctionToolPermissions.Required`)_
    * `DescribeTimeZoneAt`: Offset from UTC in hours and whether daylight saving is in force for an IANA time zone at a
      given UTC instant; Europe/London is +1 with daylight saving in July. _(permissions from
      `FunctionToolPermissions.Required`)_
    * `IsValidTimeZoneId`: Whether a text is a time zone id known to this system, such as Europe/Paris. Use it before
      converting times with a zone taken from data. _(permissions from `FunctionToolPermissions.Required`)_
    * `ToUnixEpoch`: Converts a UTC date-time to Unix epoch time, returning both seconds and milliseconds since
      1970-01-01T00:00:00Z. _(permissions from `FunctionToolPermissions.Required`)_
    * `FromUnixEpoch`: Converts a Unix epoch value to a UTC date-time. Values above 100000000000 are usually
      milliseconds; say which unit the value is in. _(permissions from `FunctionToolPermissions.Required`)_
    * `FormatDateTime`: Writes a date-time in a standard text format: Iso8601 (2026-09-23T12:00:00.0000000Z for UTC),
      Rfc1123 (Wed, 23 Sep 2026 12:00:00 GMT), Sortable (2026-09-23T12:00:00) or UniversalSortable (2026-09-23
      12:00:00Z). _(permissions from `FunctionToolPermissions.Required`)_
    * `ParseDateTimeWithFormat`: Reads a date-time from text using an exact .NET format pattern such as dd/MM/yyyy
      HH:mm, treating it as UTC. Use it for unambiguous parsing of data where day and month order matter. _(permissions
      from `FunctionToolPermissions.Required`)_
- **Downstream Dependencies:** none (leaf)

#### Clock and Identifiers (`calc-clock-and-identifiers`)

- **Hierarchy Placement:** Level 4, child of Dates and Time Supervisor
- **Semantic Persona:** The current date and time, time zone ids and fresh UUIDs. Every operation is an exact function
  over values the caller supplies and changes nothing.
- **Semantic Routing Keywords:** now, today, current time, UUID
- **Toolbox:**
    * `CurrentUtcTime`: The current date and time in UTC from the server clock, with today's UTC date. Call it whenever
      a question depends on now or today; never assume the current date. _(permissions from
      `FunctionToolPermissions.Required`)_
    * `CurrentTimeInZone`: The current local date and time, today's local date and the UTC offset in an IANA time zone
      such as Europe/London. Use it for questions about local business hours or the local date. _(permissions from
      `FunctionToolPermissions.Required`)_
    * `ListTimeZoneIds`: Time zone ids known to this system whose id contains a filter, case-insensitive, sorted;
      filter by city or region such as London, America or Kolkata. At most 100 are returned. _(permissions from
      `FunctionToolPermissions.Required`)_
    * `NewRandomUuid`: One or more new random (version 4) UUIDs in canonical lowercase form, for correlation ids or
      test data. Up to 100 at once. _(permissions from `FunctionToolPermissions.Required`)_
    * `NewTimeOrderedUuid`: One or more new time-ordered (version 7) UUIDs, which sort by creation time and suit
      database keys. Up to 100 at once. _(permissions from `FunctionToolPermissions.Required`)_
    * `UuidVersion7Timestamp`: The UTC creation time embedded in a version 7 UUID, to the millisecond. Refused for
      other UUID versions, which carry no time. _(permissions from `FunctionToolPermissions.Required`)_
    * `TimeSince`: Exact time elapsed from a past date-time until now, in total days, hours and minutes and as
      completed whole years; negative for a future date-time. Use it for questions such as how long ago an account was
      opened. _(permissions from `FunctionToolPermissions.Required`)_
- **Downstream Dependencies:** none (leaf)

#### Money and Thresholds Supervisor

- **Hierarchy Placement:** Level 3, child of Exact Calculation Desk
- **Semantic Persona:** Routes within the money and thresholds slice of the exact calculation desk. It holds the reads
  of its specialists, so it answers a single calculation itself, and hands a larger job to one of them.
- **Semantic Routing Keywords:** currency, IBAN, BIC, card number, threshold, limit
- **Toolbox:** none — routes to 3 leaf agents covering 27 tools
- **Downstream Dependencies:** `calc-currency-and-country`, `calc-financial-identifiers`, `calc-thresholds-and-limits`

#### Currency and Country (`calc-currency-and-country`)

- **Hierarchy Placement:** Level 4, child of Money and Thresholds Supervisor
- **Semantic Persona:** Currency and country reference data, minor units and conversion at a supplied rate. Every
  operation is an exact function over values the caller supplies and changes nothing.
- **Semantic Routing Keywords:** currency, country, minor units, exchange rate
- **Toolbox:**
    * `CurrencyMinorUnitDigits`: Number of decimal places an ISO 4217 currency uses: USD 2, JPY 0, KWD 3, CLF 4. Use it
      before storing, rounding or comparing money in minor units. _(permissions from
      `FunctionToolPermissions.Required`)_
    * `IsValidCurrencyCode`: Whether a three-letter code is an active ISO 4217 currency, case-insensitive. Use it to
      check payment currency fields. _(permissions from `FunctionToolPermissions.Required`)_
    * `ToMinorUnits`: Converts a money amount to whole minor units for a currency, exactly and rounding halves away
      from zero; 19.99 USD is 1999 cents and 1500 JPY is 1500. _(permissions from `FunctionToolPermissions.Required`)_
    * `FromMinorUnits`: Converts whole minor units back to a money amount for a currency; 1999 USD cents is 19.99 and
      1234 KWD fils is 1.234. _(permissions from `FunctionToolPermissions.Required`)_
    * `RoundToCurrency`: Rounds a money amount to the precision of its currency, halves away from zero, using exact
      decimal arithmetic; 1234.5678 JPY is 1235 and in BHD is 1234.568. _(permissions from
      `FunctionToolPermissions.Required`)_
    * `ConvertAtExchangeRate`: Multiplies an amount by a supplied exchange rate; 100 at 1.25 is 125. This tool knows no
      live rates, so the rate must come from the conversation or data. _(permissions from
      `FunctionToolPermissions.Required`)_
    * `IsValidCountryCode`: Whether a two-letter code is an ISO 3166-1 alpha-2 country code, case-insensitive; GB is
      valid and UK is not. Use it to check country fields. _(permissions from `FunctionToolPermissions.Required`)_
    * `DescribeCountry`: Looks up an ISO 3166-1 country by alpha-2 or alpha-3 code and returns both codes and the
      English short name; DEU gives DE, DEU, Germany. _(permissions from `FunctionToolPermissions.Required`)_
- **Downstream Dependencies:** none (leaf)

#### Financial Identifiers (`calc-financial-identifiers`)

- **Hierarchy Placement:** Level 4, child of Money and Thresholds Supervisor
- **Semantic Persona:** Validating IBAN, BIC, card, routing and securities identifiers. Every operation is an exact
  function over values the caller supplies and changes nothing.
- **Semantic Routing Keywords:** IBAN, BIC, card number, Luhn, routing number, ISIN, LEI
- **Toolbox:**
    * `ValidateIban`: Checks an IBAN's structure and ISO 7064 mod-97 check digits (spaces allowed) and, when valid,
      returns its country, check digits, basic bank account number and print format in groups of four. A valid checksum
      does not prove the account exists. _(permissions from `FunctionToolPermissions.Required`)_
    * `ValidateBic`: Checks the format of a BIC (SWIFT code, 8 or 11 characters) and, when valid, splits it into
      institution, country, location and branch codes; an 8-character BIC is the primary office, branch XXX. _(
      permissions from `FunctionToolPermissions.Required`)_
    * `ValidateCardNumber`: Checks a payment card number with the Luhn algorithm (spaces and hyphens allowed) and
      reports the card network from its prefix, the 6 and 8 digit issuer identification numbers and a masked form
      showing only the last four digits. _(permissions from `FunctionToolPermissions.Required`)_
    * `LuhnCheckDigit`: The Luhn check digit that would complete a digit string; 7992739871 needs 3. Use it to generate
      or explain card, IMEI and account check digits. _(permissions from `FunctionToolPermissions.Required`)_
    * `IsCardExpiryValid`: Whether a card expiry written MM/YY or MM/YYYY is still valid at a given date; a card is
      valid through the last day of its expiry month. Use CurrentUtcTime for today. _(permissions from
      `FunctionToolPermissions.Required`)_
    * `IsValidAbaRoutingNumber`: Whether a nine-digit US ABA routing transit number passes its 3-7-1 weighted checksum;
      021000021 does. _(permissions from `FunctionToolPermissions.Required`)_
    * `IsValidIsin`: Whether a 12-character ISIN (International Securities Identification Number) has a valid country
      prefix shape and Luhn check digit; US0378331005 does. _(permissions from `FunctionToolPermissions.Required`)_
    * `IsValidLei`: Whether a 20-character LEI (Legal Entity Identifier) passes its ISO 17442 mod-97 check digits. A
      valid checksum does not prove the entity is registered. _(permissions from `FunctionToolPermissions.Required`)_
    * `IsValidCusip`: Whether a nine-character CUSIP (North American security identifier) has a valid check digit;
      037833100 does. _(permissions from `FunctionToolPermissions.Required`)_
    * `IsValidSedol`: Whether a seven-character SEDOL (London Stock Exchange security identifier) has a valid weighted
      check digit and no vowels; 0263494 does. _(permissions from `FunctionToolPermissions.Required`)_
- **Downstream Dependencies:** none (leaf)

#### Thresholds and Limits (`calc-thresholds-and-limits`)

- **Hierarchy Placement:** Level 4, child of Money and Thresholds Supervisor
- **Semantic Persona:** Amounts against thresholds and limits: distance, headroom, excess and round amounts. Every
  operation is an exact function over values the caller supplies and changes nothing.
- **Semantic Routing Keywords:** threshold, limit, headroom, structuring, round amount
- **Toolbox:**
    * `DistanceToThreshold`: Absolute distance between an amount and a threshold, whichever side it is on; 9600 and
      10400 are both 400 from 10000. Use it to see how close a payment came to a reporting limit. _(permissions from
      `FunctionToolPermissions.Required`)_
    * `PercentBelowThreshold`: How far an amount is below a threshold as a percent of the threshold; 9500 against 10000
      is 5. Use it to express near-threshold behaviour on a common scale. _(permissions from
      `FunctionToolPermissions.Required`)_
    * `IsJustBelowThreshold`: Whether an amount sits under a threshold but within a margin of it, the classic
      structuring pattern; 9600 is just below 10000 with a 5 percent margin. _(permissions from
      `FunctionToolPermissions.Required`)_
    * `HeadroomToLimit`: Remaining room under a limit (limit minus used), negative once the limit is breached; 700 used
      against 1000 leaves 300 and 1200 used leaves -200. Use it for available balance or remaining allowance. _(
      permissions from `FunctionToolPermissions.Required`)_
    * `ExcessOverLimit`: How much an amount exceeds a limit, never negative; 1200 against a 1000 limit is 200 over. Use
      it to size a breach. _(permissions from `FunctionToolPermissions.Required`)_
    * `ShortfallBelowMinimum`: How much an amount falls short of a required minimum, never negative; 80 against a
      minimum of 100 is 20 short. Use it for minimum balances and floors. _(permissions from
      `FunctionToolPermissions.Required`)_
    * `IsRoundAmount`: Whether an amount is an exact multiple of a round unit such as 100 or 1000. Round amounts are a
      common money-laundering indicator when frequent. _(permissions from `FunctionToolPermissions.Required`)_
    * `LeadingSignificantDigit`: The first non-zero digit of an amount (1 to 9), or 0 for zero; 4567 gives 4 and 0.0456
      gives 4. Collect these across many amounts to compare with the first-digit law. _(permissions from
      `FunctionToolPermissions.Required`)_
    * `PositionInRange`: Where a value sits inside a range as a percent from minimum (0) to maximum (100); 75 in 50 to
      150 is 25. Values outside the range give below 0 or above 100. _(permissions from
      `FunctionToolPermissions.Required`)_
- **Downstream Dependencies:** none (leaf)

#### Numbers Supervisor

- **Hierarchy Placement:** Level 3, child of Exact Calculation Desk
- **Semantic Persona:** Routes within the numbers slice of the exact calculation desk. It holds the reads of its
  specialists, so it answers a single calculation itself, and hands a larger job to one of them.
- **Semantic Routing Keywords:** percentage, change, rounding, power, unit conversion
- **Toolbox:** none — routes to 3 leaf agents covering 26 tools
- **Downstream Dependencies:** `calc-percentages-and-changes`, `calc-rounding-and-powers`, `calc-units-and-numerals`

#### Percentages and Changes (`calc-percentages-and-changes`)

- **Hierarchy Placement:** Level 4, child of Numbers Supervisor
- **Semantic Persona:** Percentages, ratios, changes and growth between two figures. Every operation is an exact
  function over values the caller supplies and changes nothing.
- **Semantic Routing Keywords:** percentage, ratio, change, growth rate
- **Toolbox:**
    * `PercentOfTotal`: What percent a part is of a total; 25 of 200 is 12.5. Use it for shares such as declined spend
      as a percent of total spend. _(permissions from `FunctionToolPermissions.Required`)_
    * `PercentageChange`: Percentage change from a previous value to a current value; 80 to 100 is +25 and 100 to 80 is
      -20. Use it for period-on-period movement. _(permissions from `FunctionToolPermissions.Required`)_
    * `PercentDifference`: Symmetric percent difference between two values relative to their average; 90 and 110 differ
      by 20 percent. Use it when neither value is the baseline. _(permissions from `FunctionToolPermissions.Required`)_
    * `RatioOfValues`: One value divided by another as a plain ratio; 30 over 120 is 0.25. Use it for velocity ratios,
      coverage and other quotients. _(permissions from `FunctionToolPermissions.Required`)_
    * `LogRatio`: Natural log of numerator over denominator, a symmetric measure of relative size: doubling is +0.693
      and halving is -0.693. Both values must be positive. _(permissions from `FunctionToolPermissions.Required`)_
    * `CompoundGrowthRate`: Average compound growth rate per period between a starting and an ending value, as a
      fraction; 100 growing to 121 over 2 periods is 0.1 (10 percent per period). _(permissions from
      `FunctionToolPermissions.Required`)_
    * `AddPercentage`: Increases an amount by a percentage; 100 plus 20 percent is 120. Use it for tax, fees, uplifts
      and mark-ups. _(permissions from `FunctionToolPermissions.Required`)_
    * `SubtractPercentage`: Decreases an amount by a percentage; 100 less 20 percent is 80. Use it for discounts,
      haircuts and deductions. _(permissions from `FunctionToolPermissions.Required`)_
    * `AmountBeforePercentageAdded`: Recovers the original amount before a percentage was added; 120 including 20
      percent was 100 before it. Use it to back tax or fees out of a gross amount. _(permissions from
      `FunctionToolPermissions.Required`)_
    * `IsWithinPercentOf`: Whether a value lies within a percentage tolerance of a target, inclusive; 104 is within 5
      percent of 100. Use it for near-match checks on amounts. _(permissions from `FunctionToolPermissions.Required`)_
- **Downstream Dependencies:** none (leaf)

#### Rounding and Powers (`calc-rounding-and-powers`)

- **Hierarchy Placement:** Level 4, child of Numbers Supervisor
- **Semantic Persona:** Rounding, clamping, powers, roots and logarithms of single numbers. Every operation is an exact
  function over values the caller supplies and changes nothing.
- **Semantic Routing Keywords:** round, clamp, power, root, logarithm
- **Toolbox:**
    * `RoundNumber`: Rounds a number to a number of decimal places using an explicit rule for halves. Use it whenever a
      figure must be presented or compared at a fixed precision; AwayFromZero is the everyday rule (2.5 becomes 3),
      ToEven is banker's rounding (2.5 becomes 2). _(permissions from `FunctionToolPermissions.Required`)_
    * `RoundToNearestIncrement`: Rounds a number to the nearest multiple of an increment, halves away from zero; for
      example 1234 to the nearest 50 is 1250, and 0.125 to the nearest 0.05 is 0.15. Use it for price points, reporting
      bands and cash denominations. _(permissions from `FunctionToolPermissions.Required`)_
    * `RoundDownToWholeNumber`: Largest whole number less than or equal to the value (the floor); -2.5 becomes -3. Use
      it for completed units such as whole days or whole bands. _(permissions from `FunctionToolPermissions.Required`)_
    * `RoundUpToWholeNumber`: Smallest whole number greater than or equal to the value (the ceiling); 2.1 becomes 3.
      Use it for counts of units needed to cover an amount. _(permissions from `FunctionToolPermissions.Required`)_
    * `TruncateToWholeNumber`: Drops the fractional part of a number, moving towards zero; -2.7 becomes -2 and 2.7
      becomes 2. Use it when the integer part is wanted regardless of sign. _(permissions from
      `FunctionToolPermissions.Required`)_
    * `ClampNumber`: Limits a number to an inclusive range, returning the minimum when below it and the maximum when
      above it. Use it to cap scores, limits or percentages. _(permissions from `FunctionToolPermissions.Required`)_
    * `RaiseToPower`: Raises a base to an exponent, including fractional and negative exponents; 2 to the 10 is 1024
      and 9 to the 0.5 is 3. Use it for compounding and scale factors. _(permissions from
      `FunctionToolPermissions.Required`)_
    * `NthRoot`: The real n-th root of a number; the cube root of 27 is 3 and the cube root of -8 is -2. An even root
      of a negative number has no real answer and is refused. _(permissions from `FunctionToolPermissions.Required`)_
    * `Logarithm`: Logarithm of a positive number in any base; base 10 of 1000 is 3, base 2 of 8 is 3, and base e
      (2.718281828) gives the natural log. Use it to compare orders of magnitude. _(permissions from
      `FunctionToolPermissions.Required`)_
- **Downstream Dependencies:** none (leaf)

#### Units and Numerals (`calc-units-and-numerals`)

- **Hierarchy Placement:** Level 4, child of Numbers Supervisor
- **Semantic Persona:** Unit conversion, Roman numerals, number bases and whole-number facts. Every operation is an
  exact function over values the caller supplies and changes nothing.
- **Semantic Routing Keywords:** unit conversion, Roman numerals, number base, prime
- **Toolbox:**
    * `ConvertUnits`: Converts a measurement between units of the same kind. Length: m km cm mm mi yd ft in nmi. Mass:
      kg g mg t lb oz st ozt. Area: m2 km2 ha acre ft2 mi2. Volume: l ml m3 gal ukgal qt pt floz. Speed: m/s km/h mph
      kn. Time: s ms min h d wk. Data: b kb mb gb tb kib mib gib tib. Temperature: c f k. _(permissions from
      `FunctionToolPermissions.Required`)_
    * `IntegerToRomanNumerals`: Writes a whole number from 1 to 3999 as Roman numerals; 1994 is MCMXCIV. _(permissions
      from `FunctionToolPermissions.Required`)_
    * `RomanNumeralsToInteger`: Reads canonical Roman numerals as a whole number, case-insensitive; MCMXCIV is 1994.
      Non-canonical forms such as IIII are refused. _(permissions from `FunctionToolPermissions.Required`)_
    * `IntegerToBase`: Writes a whole number in another base from 2 to 36 using lowercase digits; 255 in base 16 is ff
      and -10 in base 2 is -1010. _(permissions from `FunctionToolPermissions.Required`)_
    * `BaseToInteger`: Reads a whole number written in a base from 2 to 36, case-insensitive, with an optional leading
      minus; ff in base 16 is 255. _(permissions from `FunctionToolPermissions.Required`)_
    * `IsPrimeNumber`: Whether a whole number is prime (divisible only by 1 and itself); 1 and negative numbers are not
      prime. _(permissions from `FunctionToolPermissions.Required`)_
    * `DigitSum`: Sum of the decimal digits of a whole number, ignoring the sign; 9999 gives 36. Useful for check-digit
      reasoning and digit patterns. _(permissions from `FunctionToolPermissions.Required`)_
- **Downstream Dependencies:** none (leaf)

#### Matching and Lists Supervisor

- **Hierarchy Placement:** Level 3, child of Exact Calculation Desk
- **Semantic Persona:** Routes within the matching and lists slice of the exact calculation desk. It holds the reads of
  its specialists, so it answers a single calculation itself, and hands a larger job to one of them.
- **Semantic Routing Keywords:** name similarity, list comparison, regular expression, wildcard, set operation
- **Toolbox:** none — routes to 4 leaf agents covering 30 tools
- **Downstream Dependencies:** `calc-name-similarity`, `calc-list-screening`, `calc-pattern-matching`,
  `calc-text-lists`

#### Name Similarity (`calc-name-similarity`)

- **Hierarchy Placement:** Level 4, child of Matching and Lists Supervisor
- **Semantic Persona:** How alike two names or references are, by edit distance, phonetics and tokens. Every operation
  is an exact function over values the caller supplies and changes nothing.
- **Semantic Routing Keywords:** similar names, edit distance, phonetic
- **Toolbox:**
    * `CompareNames`: Scores two names with every similarity algorithm at once: Levenshtein and Damerau edit distances,
      normalised similarity, Jaro-Winkler, Dice bigrams, token-sort, token-set (0 to 1, higher is closer), and whether
      they sound alike by Soundex. Use it to explain why two parties may or may not be the same. _(permissions from
      `FunctionToolPermissions.Required`)_
    * `LevenshteinDistance`: Minimum number of single-character insertions, deletions or substitutions turning one text
      into another, case-sensitive; 'kitten' to 'sitting' is 3. _(permissions from `FunctionToolPermissions.Required`)_
    * `DamerauDistance`: Edit distance that also counts swapping two adjacent characters as one edit, so typing
      transpositions score 1; 'abcd' to 'abdc' is 1. _(permissions from `FunctionToolPermissions.Required`)_
    * `JaroWinklerSimilarity`: Jaro-Winkler similarity from 0 to 1, rewarding a shared prefix; well suited to short
      personal names. Case-sensitive; 0.92 and above is a typical match threshold. _(permissions from
      `FunctionToolPermissions.Required`)_
    * `SoundexCode`: The four-character American Soundex code of a word, grouping names that sound alike; Robert and
      Rupert are both R163. _(permissions from `FunctionToolPermissions.Required`)_
    * `NamesSoundAlike`: Whether two names sound alike word by word under Soundex after case and accent folding;
      'Robert Smith' and 'Rupert Smyth' do. _(permissions from `FunctionToolPermissions.Required`)_
    * `InitialsOf`: The initials of a name, one uppercase letter per word; 'john ronald reuel tolkien' gives JRRT. _(
      permissions from `FunctionToolPermissions.Required`)_
    * `NormaliseNameForMatching`: The canonical form used for name matching: lowercase, accents and punctuation
      removed, leading titles (Mr, Dr, Frau) and trailing company suffixes (Ltd, GmbH, LLC) dropped; 'Dr. José Núñez'
      gives 'jose nunez'. _(permissions from `FunctionToolPermissions.Required`)_
    * `NamesMatchWithOptions`: Whether two names match under a configurable fuzzy rule, the same rule language used by
      list screening, so a pair can be tested before a list rule is written. _(permissions from
      `FunctionToolPermissions.Required`)_
- **Downstream Dependencies:** none (leaf)

#### List Comparison (`calc-list-screening`)

- **Hierarchy Placement:** Level 4, child of Matching and Lists Supervisor
- **Semantic Persona:** Comparing a name against a list the caller supplies; not sanctions screening of record. Every
  operation is an exact function over values the caller supplies and changes nothing.
- **Semantic Routing Keywords:** fuzzy match against a list, best match
- **Toolbox:**
    * `ScreenAgainstList`: Screens one value against a list with a fuzzy rule and reports whether anything matched, how
      many entries matched, the best matching entry and its score from 0 to 1. The main tool for checking a name
      against a watch list or a counterparty against known entities. _(permissions from
      `FunctionToolPermissions.Required`)_
    * `IsFuzzilyInList`: Whether a value fuzzily equals any entry of a list under a fuzzy rule. Use ScreenAgainstList
      when the matching entry or score is also wanted. _(permissions from `FunctionToolPermissions.Required`)_
    * `ContainsFuzzilyAnyInList`: Whether any list entry fuzzily appears inside a longer text, such as a sanctioned
      name inside a payment narrative. The within modifier is applied automatically. _(permissions from
      `FunctionToolPermissions.Required`)_
    * `IsExactlyInList`: Whether a value equals any list entry exactly, optionally ignoring case; no fuzziness. Use it
      for code lists such as country or merchant category codes. _(permissions from
      `FunctionToolPermissions.Required`)_
    * `InitialsMatchInList`: Whether a name matches any list entry when initials are allowed to stand for whole words;
      'J R R Tolkien' matches 'John Ronald Reuel Tolkien'. _(permissions from `FunctionToolPermissions.Required`)_
    * `SoundsLikeAnyInList`: Whether a name sounds like any list entry word by word under Soundex after case and accent
      folding. Phonetic only, so pair it with an edit-distance check. _(permissions from
      `FunctionToolPermissions.Required`)_
    * `CheckFuzzyOptions`: Checks a fuzzy options string and returns an empty text when it is valid, or the reason it
      is not. Use it before saving a list-matching rule. _(permissions from `FunctionToolPermissions.Required`)_
- **Downstream Dependencies:** none (leaf)

#### Pattern Matching (`calc-pattern-matching`)

- **Hierarchy Placement:** Level 4, child of Matching and Lists Supervisor
- **Semantic Persona:** Regular expression and wildcard matching, capture, count, replace and escape. Every operation
  is an exact function over values the caller supplies and changes nothing.
- **Semantic Routing Keywords:** regular expression, wildcard, capture
- **Toolbox:**
    * `RegexIsMatch`: .NET regular expression test: whether the pattern matches anywhere in the text. Matching is
      time-limited, so a pattern that would backtrack catastrophically is refused rather than hanging. _(permissions
      from `FunctionToolPermissions.Required`)_
    * `RegexFindAll`: Every match of a .NET regular expression in a text, in order, as the matched texts (up to 10000).
      Matching is time-limited. _(permissions from `FunctionToolPermissions.Required`)_
    * `RegexCapture`: The text captured by a numbered group of the first match of a .NET regular expression, or empty
      if there is no match; group 1 of 'order-([0-9]+)' in 'order-12345-x' is '12345'. Group 0 is the whole match. _(
      permissions from `FunctionToolPermissions.Required`)_
    * `RegexCountMatches`: Number of non-overlapping matches of a .NET regular expression in a text. Matching is
      time-limited. _(permissions from `FunctionToolPermissions.Required`)_
    * `RegexReplaceAll`: Replaces every match of a .NET regular expression; the replacement may use $1, $2 for groups.
      'a1b22' with [0-9]+ replaced by # is 'a#b#'. Matching is time-limited. _(permissions from
      `FunctionToolPermissions.Required`)_
    * `EscapeForRegex`: Escapes a literal text so it can be placed inside a regular expression and match itself
      exactly; '1.5*2' becomes '1\.5\*2'. _(permissions from `FunctionToolPermissions.Required`)_
    * `WildcardIsMatch`: Whether a whole text matches a simple wildcard pattern: * is any run of characters, ? is one
      character, # is one digit and [abc] or [!abc] is a character set; 'INV-2026-*' matches 'INV-2026-0042'.
      Case-sensitive. _(permissions from `FunctionToolPermissions.Required`)_
- **Downstream Dependencies:** none (leaf)

#### Text Lists (`calc-text-lists`)

- **Hierarchy Placement:** Level 4, child of Matching and Lists Supervisor
- **Semantic Persona:** Set operations on lists of text: union, intersection, difference and comparison. Every
  operation is an exact function over values the caller supplies and changes nothing.
- **Semantic Routing Keywords:** union, intersection, difference, distinct
- **Toolbox:**
    * `DistinctValues`: The list with duplicates removed, keeping the first occurrence of each value in its original
      order, optionally ignoring case and surrounding spaces. _(permissions from `FunctionToolPermissions.Required`)_
    * `UnionOfLists`: Every distinct value that appears in either list, first list order then new values from the
      second. _(permissions from `FunctionToolPermissions.Required`)_
    * `IntersectionOfLists`: The distinct values that appear in both lists, in first-list order. Use it to find shared
      devices, addresses or counterparties. _(permissions from `FunctionToolPermissions.Required`)_
    * `DifferenceOfLists`: The distinct values in the first list that are not in the second, in first-list order; for
      example new counterparties this month compared with last month. _(permissions from
      `FunctionToolPermissions.Required`)_
    * `CompareLists`: Compares two lists in one call: values only in the first, only in the second, in both, and
      whether they hold the same set of distinct values. _(permissions from `FunctionToolPermissions.Required`)_
    * `CountDistinctValues`: How many different values a list holds, optionally ignoring case; the list a, A, b has 3
      distinct values, or 2 ignoring case. _(permissions from `FunctionToolPermissions.Required`)_
    * `JoinValues`: Joins a list into one text with a separator, such as a comma and a space, for display or for
      building a rule's list literal. _(permissions from `FunctionToolPermissions.Required`)_
- **Downstream Dependencies:** none (leaf)

#### Text Supervisor

- **Hierarchy Placement:** Level 3, child of Exact Calculation Desk
- **Semantic Persona:** Routes within the text slice of the exact calculation desk. It holds the reads of its
  specialists, so it answers a single calculation itself, and hands a larger job to one of them.
- **Semantic Routing Keywords:** clean, mask, extract, count, text
- **Toolbox:** none — routes to 4 leaf agents covering 34 tools
- **Downstream Dependencies:** `calc-text-cleaning`, `calc-text-editing`, `calc-text-extraction`,
  `calc-text-inspection`

#### Text Cleaning (`calc-text-cleaning`)

- **Hierarchy Placement:** Level 4, child of Text Supervisor
- **Semantic Persona:** Cleaning and normalising text: accents, whitespace, control characters and slugs. Every
  operation is an exact function over values the caller supplies and changes nothing.
- **Semantic Routing Keywords:** accents, whitespace, normalise, slug
- **Toolbox:**
    * `RemoveAccents`: Removes accents and other combining marks while keeping the base letters; 'Crème Brûlée' becomes
      'Creme Brulee'. Use it before comparing names from different systems. _(permissions from
      `FunctionToolPermissions.Required`)_
    * `CollapseWhitespace`: Trims the text and replaces every run of spaces, tabs and line breaks with a single space.
      _(permissions from `FunctionToolPermissions.Required`)_
    * `RemoveControlCharacters`: Removes invisible control characters such as NUL and BEL, keeping tabs and line
      breaks. Use it on data pasted from other systems before display or matching. _(permissions from
      `FunctionToolPermissions.Required`)_
    * `NormaliseUnicode`: Applies a Unicode normalisation form: NFC composes accents (the usual storage form), NFD
      decomposes them, NFKC and NFKD also fold compatibility characters such as the 'fi' ligature and full-width
      letters to their plain forms, which defeats look-alike tricks. _(permissions from
      `FunctionToolPermissions.Required`)_
    * `KeepOnlyDigits`: Keeps only the numeric characters of a text, dropping everything else; '+44 (0) 7911-123456'
      gives '4407911123456'. _(permissions from `FunctionToolPermissions.Required`)_
    * `KeepOnlyLetters`: Keeps only the letters of a text, in any alphabet, dropping digits, spaces and punctuation;
      'AB-12 cd' gives 'ABcd'. _(permissions from `FunctionToolPermissions.Required`)_
    * `RemoveDigits`: Removes every numeric character from a text, keeping letters, spaces and punctuation. _(
      permissions from `FunctionToolPermissions.Required`)_
    * `RemoveLetters`: Removes every letter from a text, keeping digits, spaces and punctuation. _(permissions from
      `FunctionToolPermissions.Required`)_
    * `ToSlug`: Turns text into a lowercase ASCII slug of letters and digits joined by hyphens; 'Crème Brûlée & Co.!'
      becomes 'creme-brulee-co'. Useful for stable keys and file-safe names. _(permissions from
      `FunctionToolPermissions.Required`)_
- **Downstream Dependencies:** none (leaf)

#### Text Editing (`calc-text-editing`)

- **Hierarchy Placement:** Level 4, child of Text Supervisor
- **Semantic Persona:** Exact text edits: case, truncation, masking and replacing occurrences. Every operation is an
  exact function over values the caller supplies and changes nothing.
- **Semantic Routing Keywords:** case, truncate, mask, replace
- **Toolbox:**
    * `ToTitleCase`: Capitalises the first letter of each word and lowercases the rest, except words already all in
      capitals, which are kept as acronyms; 'john SMITH-jones' becomes 'John SMITH-Jones'. _(permissions from
      `FunctionToolPermissions.Required`)_
    * `ReverseText`: Reverses the order of the characters in a text; 'abc' becomes 'cba'. _(permissions from
      `FunctionToolPermissions.Required`)_
    * `RepeatText`: Repeats a text a number of times end to end; 'ab' three times is 'ababab'. The result is limited to
      100000 characters. _(permissions from `FunctionToolPermissions.Required`)_
    * `TruncateText`: Shortens a text to at most a maximum length, ending with a suffix (default ...) when it was cut;
      texts already short enough are returned unchanged. _(permissions from `FunctionToolPermissions.Required`)_
    * `TakeFirstCharacters`: The first n characters of a text, or the whole text if it is shorter; the first 4 of
      'GB82WEST' is 'GB82'. _(permissions from `FunctionToolPermissions.Required`)_
    * `TakeLastCharacters`: The last n characters of a text, or the whole text if it is shorter; the last 4 of
      '4111111111111111' is '1111'. _(permissions from `FunctionToolPermissions.Required`)_
    * `MaskAllButLast`: Replaces all but the last few characters with a mask character, for safe display of card
      numbers, accounts and phone numbers; '4111111111111111' with 4 visible is '************1111'. _(permissions from
      `FunctionToolPermissions.Required`)_
    * `ReplaceFirstOccurrence`: Replaces only the first case-sensitive occurrence of a substring; texts without it are
      returned unchanged. _(permissions from `FunctionToolPermissions.Required`)_
    * `ReplaceLastOccurrence`: Replaces only the last case-sensitive occurrence of a substring; texts without it are
      returned unchanged. _(permissions from `FunctionToolPermissions.Required`)_
- **Downstream Dependencies:** none (leaf)

#### Text Extraction (`calc-text-extraction`)

- **Hierarchy Placement:** Level 4, child of Text Supervisor
- **Semantic Persona:** Pulling parts, tokens and numbers out of text. Every operation is an exact function over values
  the caller supplies and changes nothing.
- **Semantic Routing Keywords:** before, after, between, token, numbers in text
- **Toolbox:**
    * `TextAfter`: The part of a text after the first occurrence of a marker, or empty if the marker is absent; after
      '@' in 'ann@example.com' is 'example.com'. _(permissions from `FunctionToolPermissions.Required`)_
    * `TextBefore`: The part of a text before the first occurrence of a marker, or empty if the marker is absent;
      before '@' in 'ann@example.com' is 'ann'. _(permissions from `FunctionToolPermissions.Required`)_
    * `TextBetween`: The text between the first occurrence of a start marker and the next end marker after it, or empty
      if either is missing; between 'ref:' and ';' in 'x ref:AB12; y' is 'AB12'. _(permissions from
      `FunctionToolPermissions.Required`)_
    * `TokenAt`: The token at a zero-based position after splitting on a separator; a negative position counts from the
      end, so -1 is the last. Out-of-range positions give empty text. _(permissions from
      `FunctionToolPermissions.Required`)_
    * `SplitText`: Splits a text on a separator into a list, optionally trimming each part and dropping empty parts.
      Returns at most 10000 parts. _(permissions from `FunctionToolPermissions.Required`)_
    * `ExtractNumbers`: Every decimal number written in a free text, in order, reading '.' as the decimal point and a
      leading '-' as negative; 'paid 12.50 then -3 twice' gives 12.5, -3. Thousands separators split numbers, so remove
      them first. _(permissions from `FunctionToolPermissions.Required`)_
    * `ExtractWholeNumbers`: Every whole number written in a free text, in order, with a leading '-' read as negative;
      'invoices 1001 and 1002' gives 1001, 1002. Digit runs too long for a 64-bit integer are refused. _(permissions
      from `FunctionToolPermissions.Required`)_
    * `QueryStringValue`: The decoded value of a named parameter in a URL or query string, or empty if absent; name in
      'https://x.test/p?name=J%C3%BCbe+Ltd' is 'Jübe Ltd'. _(permissions from `FunctionToolPermissions.Required`)_
- **Downstream Dependencies:** none (leaf)

#### Text Inspection (`calc-text-inspection`)

- **Hierarchy Placement:** Level 4, child of Text Supervisor
- **Semantic Persona:** Counting and testing text: characters, entropy, sequences, anagrams and containment. Every
  operation is an exact function over values the caller supplies and changes nothing.
- **Semantic Routing Keywords:** count, entropy, sequential digits, anagram
- **Toolbox:**
    * `DescribeText`: Measures a text in one call: characters, words, lines, letters, digits, distinct characters,
      longest run of one repeated character, Shannon entropy in bits per character, and whether it is all ASCII
      letters, all ASCII digits, or one repeated character. Low entropy or long runs suggest synthetic or
      keyboard-mashed identifiers. _(permissions from `FunctionToolPermissions.Required`)_
    * `CountOccurrences`: Counts non-overlapping, case-sensitive occurrences of a substring in a text; 'aba' occurs
      twice in 'abababa'. _(permissions from `FunctionToolPermissions.Required`)_
    * `HasSequentialDigits`: Whether a text contains a run of consecutive ascending or descending digits of at least a
      given length, such as 1234 or 9876. Common in weak PINs, test card numbers and fabricated identifiers. _(
      permissions from `FunctionToolPermissions.Required`)_
    * `IsPalindrome`: Whether a text reads the same backwards, ignoring case, spaces and punctuation; 'A man, a plan, a
      canal: Panama' is a palindrome. _(permissions from `FunctionToolPermissions.Required`)_
    * `AreAnagrams`: Whether two texts use exactly the same characters the same number of times, case-sensitive and
      counting spaces; 'listen' and 'silent' are anagrams. Normalise case first if case should not matter. _(permissions
      from `FunctionToolPermissions.Required`)_
    * `EqualsIgnoringCase`: Whether two texts are equal when upper and lower case are ignored (ordinal,
      culture-independent comparison). _(permissions from `FunctionToolPermissions.Required`)_
    * `ContainsAllOf`: Whether a text contains every one of several substrings, optionally ignoring case. Use it for
      keyword checks in narratives and references. _(permissions from `FunctionToolPermissions.Required`)_
    * `ContainsAnyOf`: Whether a text contains at least one of several substrings, optionally ignoring case. Use it for
      keyword or watch-word checks. _(permissions from `FunctionToolPermissions.Required`)_
- **Downstream Dependencies:** none (leaf)

#### Identifiers and Data Supervisor

- **Hierarchy Placement:** Level 3, child of Exact Calculation Desk
- **Semantic Persona:** Routes within the identifiers and data slice of the exact calculation desk. It holds the reads
  of its specialists, so it answers a single calculation itself, and hands a larger job to one of them.
- **Semantic Routing Keywords:** email, IP address, URL, distance, travel speed, Base64, hash, JSON, XML
- **Toolbox:** none — routes to 4 leaf agents covering 30 tools
- **Downstream Dependencies:** `calc-online-identifiers`, `calc-geospatial`, `calc-encoding-and-hashing`,
  `calc-structured-data`

#### Online Identifiers (`calc-online-identifiers`)

- **Hierarchy Placement:** Level 4, child of Identifiers and Data Supervisor
- **Semantic Persona:** Parsing email addresses, phone numbers, domains, URLs and IP ranges. Every operation is an
  exact function over values the caller supplies and changes nothing.
- **Semantic Routing Keywords:** email, phone, domain, URL, IP range
- **Toolbox:**
    * `ValidateEmailAddress`: Checks an email address's syntax and splits it into local part, domain and top-level
      domain, plus the plus-alias-normalised address (ann+promo@x.com becomes ann@x.com), which exposes one person
      registering many aliases. Syntax only; no mailbox lookup. _(permissions from `FunctionToolPermissions.Required`)_
    * `EmailAddressesMatchIgnoringAliases`: Whether two email addresses reach the same mailbox once case and
      plus-aliases are ignored; ann+1@x.com and ANN@x.com match. _(permissions from
      `FunctionToolPermissions.Required`)_
    * `ValidatePhoneNumber`: Reduces a phone number to digits (keeping a leading + and turning a 00 prefix into +) and
      reports whether that is a valid E.164 international number (+ then up to 15 digits, not starting 0). Format only;
      no carrier lookup. _(permissions from `FunctionToolPermissions.Required`)_
    * `DescribeUrl`: Parses an absolute URL and returns its lowercase scheme and host (internationalised hosts in
      punycode) and its top-level domain; file and network-share URLs are refused. Nothing is fetched. _(permissions
      from `FunctionToolPermissions.Required`)_
    * `IsValidDomainName`: Whether a text is a syntactically valid internet domain name of at least two labels, each 1
      to 63 letters, digits or hyphens, not starting or ending with a hyphen. No DNS lookup. _(permissions from
      `FunctionToolPermissions.Required`)_
    * `DescribeIpAddress`: Parses an IPv4 or IPv6 address and classifies it: canonical form, family, private (RFC 1918,
      carrier-grade NAT, unique local), loopback, reserved (link-local, multicast, documentation and similar) or
      public, and the IPv4 address as a number. IPv4-mapped IPv6 addresses are treated as IPv4. _(permissions from
      `FunctionToolPermissions.Required`)_
    * `IsIpAddressInRange`: Whether an IP address falls inside a CIDR network range such as 10.0.0.0/8 or
      2001:db8::/32. Addresses and ranges of different families never match. _(permissions from
      `FunctionToolPermissions.Required`)_
    * `DescribeIpRange`: The first and last address and the number of addresses in a CIDR network range;
      192.168.1.77/24 spans 192.168.1.0 to 192.168.1.255, 256 addresses. _(permissions from
      `FunctionToolPermissions.Required`)_
    * `NumberToIPv4Address`: Writes a number from 0 to 4294967295 as a dotted IPv4 address; 3232235777 is 192.168.1.1.
      The reverse is in DescribeIpAddress. _(permissions from `FunctionToolPermissions.Required`)_
- **Downstream Dependencies:** none (leaf)

#### Geospatial (`calc-geospatial`)

- **Hierarchy Placement:** Level 4, child of Identifiers and Data Supervisor
- **Semantic Persona:** Distances, radius checks, implied travel speed, bearings and geohashes. Every operation is an
  exact function over values the caller supplies and changes nothing.
- **Semantic Routing Keywords:** distance, radius, travel speed, bearing, geohash
- **Toolbox:**
    * `DistanceBetweenPoints`: Great-circle (haversine) distance between two points given as latitude and longitude in
      decimal degrees, in both kilometres and miles. _(permissions from `FunctionToolPermissions.Required`)_
    * `IsWithinRadius`: Whether a point lies within a radius in kilometres of a centre point, by great-circle distance.
      Use it for geofences around a home address or merchant. _(permissions from `FunctionToolPermissions.Required`)_
    * `ImpliedTravelSpeed`: Speed in km/h someone would need to travel between two locations in the time between two
      events. Over about 900 km/h (a commercial flight) suggests impossible travel, such as the same card used in two
      countries an hour apart. _(permissions from `FunctionToolPermissions.Required`)_
    * `InitialBearing`: Initial compass bearing in degrees (0 north, 90 east) for the great-circle route from a first
      point to a second. _(permissions from `FunctionToolPermissions.Required`)_
    * `EncodeGeohash`: Encodes a latitude and longitude as a geohash of 1 to 12 characters; longer is more precise (6
      is about 1.2 km, 9 about 5 m). Points sharing a prefix are near each other, which makes geohashes good grouping
      keys. _(permissions from `FunctionToolPermissions.Required`)_
    * `DecodeGeohash`: The centre latitude and longitude of the cell a geohash names. _(permissions from
      `FunctionToolPermissions.Required`)_
    * `IsValidCoordinate`: Whether a latitude and longitude pair is in range: latitude -90 to 90 and longitude -180 to
        180. Swapped coordinates often fail this check. _(permissions from `FunctionToolPermissions.Required`)_
- **Downstream Dependencies:** none (leaf)

#### Encoding and Hashing (`calc-encoding-and-hashing`)

- **Hierarchy Placement:** Level 4, child of Identifiers and Data Supervisor
- **Semantic Persona:** Encoding, decoding, digests, checksums and UUID description. Every operation is an exact
  function over values the caller supplies and changes nothing.
- **Semantic Routing Keywords:** Base64, hex, hash, checksum, UUID
- **Toolbox:**
    * `EncodeText`: Encodes UTF-8 text in a scheme: Base64, Base64Url (URL-safe, no padding), Hex (lowercase), Url (form
      encoding, spaces as +), Html, XmlEscape or JavaScript (string-literal escaping). Use DecodeText to reverse. _(
      permissions from `FunctionToolPermissions.Required`)_
    * `DecodeText`: Decodes text from a scheme back to UTF-8 text: Base64, Base64Url, Hex (an optional 0x prefix is
      allowed), Url or Html. Malformed input is refused with the reason. _(permissions from
      `FunctionToolPermissions.Required`)_
    * `HashText`: Lowercase hex digest of the UTF-8 bytes of a text with Sha256 (default), Sha384, Sha512, Sha1 or Md5.
      Sha1 and Md5 are for matching legacy values only, never for security. Use it to compare or pseudonymise values
      without revealing them. _(permissions from `FunctionToolPermissions.Required`)_
    * `Crc32Checksum`: CRC-32 (IEEE) checksum of the UTF-8 bytes of a text as eight lowercase hex digits; '123456789'
      gives cbf43926. For detecting accidental change, not tampering. _(permissions from
      `FunctionToolPermissions.Required`)_
    * `HashesMatch`: Whether a text hashes to a given hex digest with an algorithm, comparing case-insensitively. Use
      it to check a value against a stored fingerprint without ever handling the original. _(permissions from
      `FunctionToolPermissions.Required`)_
    * `DescribeUuid`: Whether a text is a UUID (GUID) and, if so, its canonical lowercase form and version number;
      version 4 is random and version 7 is time-ordered. SWIFT UETRs are version 4 UUIDs. _(permissions from
      `FunctionToolPermissions.Required`)_
- **Downstream Dependencies:** none (leaf)

#### Structured Data (`calc-structured-data`)

- **Hierarchy Placement:** Level 4, child of Identifiers and Data Supervisor
- **Semantic Persona:** Reading values out of JSON and XML documents by path. Every operation is an exact function over
  values the caller supplies and changes nothing.
- **Semantic Routing Keywords:** JSON path, XPath, well formed
- **Toolbox:**
    * `IsValidJson`: Whether a text is well-formed JSON (up to 1,000,000 characters and 64 levels deep). _(permissions
      from `FunctionToolPermissions.Required`)_
    * `JsonValueAtPath`: The value at a path in a JSON document as text: strings unquoted, anything else as compact
      JSON. Paths use dots and brackets with an optional $, such as $.customer.name, customer.tags[0], items[-1] (last)
      or $['odd key']. Empty when the path is missing. _(permissions from `FunctionToolPermissions.Required`)_
    * `JsonNumberAtPath`: The number at a path in a JSON document; refused when the path is missing or not a number.
      Uses the same paths as JsonValueAtPath. _(permissions from `FunctionToolPermissions.Required`)_
    * `JsonArrayLengthAtPath`: Number of elements in the array at a path in a JSON document; -1 when the path is
      missing or not an array. _(permissions from `FunctionToolPermissions.Required`)_
    * `JsonHasPath`: Whether a path exists and is not null in a JSON document; the same paths as JsonValueAtPath. _(
      permissions from `FunctionToolPermissions.Required`)_
    * `MinifyJson`: Removes insignificant whitespace from a JSON document; refused when the text is not valid JSON. _(
      permissions from `FunctionToolPermissions.Required`)_
    * `IsValidXml`: Whether a text is a well-formed XML document without a DTD (up to 1,000,000 characters). Documents
      declaring a DTD or entities are refused for safety. _(permissions from `FunctionToolPermissions.Required`)_
    * `XmlValueAtXPath`: Text content of the first node selected by an XPath 1.0 expression, such as
      /Document/GrpHdr/MsgId or //Nm, in an XML document such as an ISO 20022 payment message; empty when nothing is
      selected. Namespaced documents need local-name(), for example //*[local-name()='MsgId']. _(permissions from
      `FunctionToolPermissions.Required`)_
- **Downstream Dependencies:** none (leaf)

---

## Case Investigation Desk (`case-analyst`)

#### Case Investigation Desk

- **Hierarchy Placement:** Level 2, child of Jooby
- **Semantic Persona:** Works live alert and case material for an investigator: the case itself, its notes, files,
  events and transaction journal, the activation watcher, sanctions screening and payments held on a case. Never changes
  how the platform detects anything, only what is recorded about a case under investigation.
- **Semantic Routing Keywords:** case, alert, investigate, SAR, escalate, note, attachment, journal, watcher, sanctions
  screening, disposition
- **Toolbox:** none — routes to 2 supervisors and 6 leaf agents covering 111 tools
- **Downstream Dependencies:** `case-analyst.investigation`, `activation-watcher-and-archive`, `sanctions-entry-source`,
  `session-case-observability`, `case-supervision`, `case-holds`, `case-checklists`, `case-analyst.review`
- **Cross-Domain Reach:** `form-entries-and-macro-executions`

#### Investigation Supervisor

- **Hierarchy Placement:** Level 3, child of Case Investigation Desk
- **Semantic Persona:** Routes within the investigation slice of case investigation desk. Holds no tools; it exists so
  the domain above it chooses between a handful of coherent specialists rather than dozens of leaves.
- **Semantic Routing Keywords:** investigation, case, file, note, by, key, value, id, session, search, compile,
  creation, stage, performance, counter, warning, event, journal
- **Toolbox:** none — routes to 6 leaf agents covering 45 tools
- **Downstream Dependencies:** `case-record-and-files`, `case-lookup-and-notes`, `case-journal-and-events`,
  `case-journal-replay`, `case-network`, `graph-patterns`

#### Case Record and Files (`case-record-and-files`)

- **Hierarchy Placement:** Level 4, child of Investigation Supervisor
- **Semantic Persona:** Owns the case record and files slice end to end, which is small enough that reads and writes
  stay with one agent. It holds 6 mutating tools, so a confirmation is required before any of them runs.
- **Semantic Routing Keywords:** case, file
- **Toolbox:**
    * `CaseSearchWorkflows`: Lists the Case Workflows the caller may search cases in, each with its guid and name. _(
      permissions from `CaseSearchService.RequiredPermissions`)_
    * `CaseList`: Lists active cases for the caller's tenant, keyset-paged and capped. _(permissions from
      `CaseService.RequiredPermissions`)_
    * `CaseGet`: Returns a single active case by Id, scoped to the caller's tenant and role. _(permissions from
      `CaseService.RequiredPermissions`)_
    * `CaseCreateFromCaseKeyValue`: Raises a new case (or promotes an existing one) from a matching archived
      transaction; dispatches the target status's notification/webhook. **Write — confirmation required** _(permissions
      from `CaseService.RequiredPermissions`)_
    * `CaseUpdate`: Updates a case's closed status, lock, diary, rating and workflow status; a status change dispatches
      that status's notification/webhook. **Write — confirmation required** _(permissions from
      `CaseService.RequiredPermissions`)_
    * `CaseFileRemove`: Removes (soft-deletes) a file attached to a Case. **Write — confirmation required** _(
      permissions from `CaseFileService.RequiredPermissions`)_
    * `CaseFileListByCaseKeyValue`: Lists the files attached to the Case for a given key field name and value, scoped to
      the caller's tenant and Case Workflow roles. _(permissions from `CaseFileService.RequiredPermissions`)_
    * `CaseFileUpload`: Uploads and attaches a file to a Case in the caller's tenant. **Write — confirmation required**
      _(permissions from `CaseFileService.RequiredPermissions`)_
    * `CaseNoteSetFinding`: Marks one of the caller's own notes as a finding, or clears the mark. Notes written by
      AskJooby or the system cannot be changed. **Write — confirmation required** _(permissions from
      `CaseNoteService.RequiredPermissions`)_
    * `CaseResearchCreate`: Captures research on a case: topic, findings and up to 50 sources (title, http or https
      address, when retrieved). Attach only real addresses of sources actually retrieved; never invent one. Flagged as
      written by AskJooby and authored by the calling user. **Write — confirmation required** _(permissions from
      `CaseResearchService.RequiredPermissions`)_
    * `CaseResearchListByCaseKeyValue`: Lists the research captured on a Case Key/Value pair, newest first, with its
      sources, scoped to the caller's tenant and Case Workflow roles. _(permissions from
      `CaseResearchService.RequiredPermissions`)_
    * `CaseCreationStagePerformanceCounterList`: Lists background case creation stage performance rows --
      ExistingCasePriorityLookup, WorkflowStatusLookupAndPersist, Notification, HttpEndpoint -- most recent first,
      capped at 100000, with optional date-range and exact-match (StageId, e.g. _(permissions from
      `CaseCreationStagePerformanceCounterService.RequiredPermissions`)_
    * `CaseByCaseKeyValueGet`: Gets the Cases matching a Case Key and Case Key Value that the caller's role may see. _(
      permissions from `CaseByCaseKeyValueService.RequiredPermissions`)_
    * `CaseWorkflowStatusListByWorkflowGuidActiveOnly`: Lists active Case Workflow Statuses for a parent Case Workflow
      (by Guid) that the caller holds a role grant on. _(permissions from
      `CaseWorkflowStatusService.ActiveOnlyPermissions`)_
    * `CaseNoteListByCaseKeyValue`: Lists case notes for a Case Key/Value pair, newest first, scoped to the caller's
      tenant. _(permissions from `CaseNoteService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Case Lookup and Notes (`case-lookup-and-notes`)

- **Hierarchy Placement:** Level 4, child of Investigation Supervisor
- **Semantic Persona:** Owns the case lookup and notes slice end to end, which is small enough that reads and writes
  stay with one agent. It holds 7 mutating tools, so a confirmation is required before any of them runs.
- **Semantic Routing Keywords:** case, note, action, priority, diary, by, key, value, id, session, search, compile,
  journal, tag
- **Toolbox:**
    * `CaseNoteInsert`: Adds a note to a case, filed against a CaseWorkflowAction; dispatches that action's
      notification/webhook if enabled. **Write — confirmation required** _(permissions from
      `CaseNoteService.RequiredPermissions`)_
    * `CaseNoteValidate`: Validates a Case Note without saving it and returns every failure. _(permissions from
      `CaseNoteService.RequiredPermissions`)_
    * `CaseNoteListByCaseKeyValue`: Lists case notes for a Case Key/Value pair, newest first, scoped to the caller's
      tenant. _(permissions from `CaseNoteService.RequiredPermissions`)_
    * `CaseByCaseKeyValueGet`: Gets the Cases matching a Case Key and Case Key Value that the caller's role may see. _(
      permissions from `CaseByCaseKeyValueService.RequiredPermissions`)_
    * `CaseByIdGet`: Gets one case by Id with its status colours, formatted payload and visible activations; records a
      case-viewed event. _(permissions from `CaseByIdService.RequiredPermissions`)_
    * `CaseBySessionCaseSearchCompileGet`: Retrieves the next case for a compiled Session Case Search, recording a
      case-opened event and locking the case to the calling user. **Write — confirmation required** _(permissions from
      `CaseBySessionCaseSearchCompileService.RequiredPermissions`)_
    * `CaseDiarySet`: Places a diary on an open case, or changes it, saying what it is for (review, customer response,
      regulatory deadline or payment hold) and when it falls due; a regulatory deadline or payment hold ranks the case
      ahead
      of everything else until cleared. **Write — confirmation required** _(permissions from
      `CaseDiaryService.RequiredPermissions`)_
    * `CaseDiaryClear`: Takes the diary off an open case, returning it to ranking on its own merits. **Write —
      confirmation
      required** _(permissions from `CaseDiaryService.RequiredPermissions`)_
    * `CaseKeyJournalTagOptionsGet`: Lists the Tags the workflow's model allows, which are the only names that can be
      added to a journal transaction. _(permissions from `CaseKeyJournalTagService.RequiredPermissions`)_
    * `CaseKeyJournalTagUpdate`: Adds Tags to and removes Tags from up to 500 journal transactions in one step,
      returning the Tag sets before and after so that the step can be undone. **Write — confirmation required**
      _(permissions from `CaseKeyJournalTagService.RequiredPermissions`)_
    * `CaseKeyJournalTagRestore`: Puts journal transactions back to the Tag sets they had, which undoes a tagging.
      **Write — confirmation required** _(permissions from `CaseKeyJournalTagService.RequiredPermissions`)_
    * `CaseKeyJournalPinList`: Lists the transactions pinned in the journal of a case. _(permissions from
      `CaseKeyJournalPinService.RequiredPermissions`)_
    * `CaseKeyJournalPinSet`: Pins or unpins journal transactions on a case so they stay at the top of the journal for
      everyone working it. **Write — confirmation required** _(permissions from
      `CaseKeyJournalPinService.RequiredPermissions`)_
    * `CaseWorkflowActionListByWorkflowGuidActiveOnly`: Lists active Case Workflow Actions for a parent Case Workflow
      (by Guid) that the caller holds a role grant on. _(permissions from
      `CaseWorkflowActionService.ActiveOnlyPermissions`)_
    * `CaseWorkflowPriorityList`: Lists the fixed Case priority levels (High, Medium, Low) -- the same for every Case
      Workflow and every tenant. _(permissions from `CaseWorkflowPriorityService.RequiredPermissions`)_
    * `CaseKeyJournalGet`: Returns the transactions of a case key scored by the workflow's model, newest first, in one
      lens: payload, rules and activations, features, models or sanctions. _(permissions from
      `CaseKeyJournalService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Case Journal and Events (`case-journal-and-events`)

- **Hierarchy Placement:** Level 4, child of Investigation Supervisor
- **Semantic Persona:** Owns the case journal and events slice end to end, which is small enough that reads and writes
  stay with one agent. It holds 3 mutating tools, so a confirmation is required before any of them runs.
- **Semantic Routing Keywords:** case, creation, warning, event, by, key, value, journal, note, tag, job
- **Toolbox:**
    * `CaseCreationWarningList`: Lists captured case creation warn-threshold breaches -- the specific case (workflow,
      key, key value), the slow stage, and the notification/HTTP destination when relevant -- most recent first, capped
      at 100000, with optional date-range, exac… _(permissions from `CaseCreationWarningService.RequiredPermissions`)_
    * `CaseEventByCaseKeyValueGet`: Lists the audit events of a case identified by case key and case key value, newest
      first. _(permissions from `CaseEventByCaseKeyValueService.RequiredPermissions`)_
    * `CaseJournalGet`: Returns the tenant-scoped Case journal of Archive entries matching a payload key and value. _(
      permissions from `CaseJournalService.RequiredPermissions`)_
    * `CaseKeyJournalAnalyticsGet`: Analyses the history of a case key: a summary, which transactions stand out
      against the key's own normal, progression, distributions, velocity, gaps, first-seen values, counterparties,
      correlation and drift. _(permissions from `CaseKeyJournalService.RequiredPermissions`)_
    * `CaseKeyJournalGet`: Returns the transactions of a case key scored by the workflow's model, newest first, in one
      lens: payload, rules and activations, features, models or sanctions. _(permissions from
      `CaseKeyJournalService.RequiredPermissions`)_
    * `CaseKeyJournalTransactionGet`: Opens one archived transaction: the activations that fired, the features and
      sanction distances the rules saw, and every model's score, threshold, calibration, contributions and decision
      path. _(permissions from `CaseKeyJournalService.RequiredPermissions`)_
    * `CaseKeyJournalAroundGet`: Shows the other transactions on the same day that shared an account, device, address or
      counterparty with one transaction. _(permissions from `CaseKeyJournalService.RequiredPermissions`)_
    * `CaseKeyJournalTransactionPayloadGet`: Returns the payload of one archived transaction limited to the fields the
      caller's roles may see, and records that it was read. _(permissions from
      `CaseKeyJournalService.RequiredPermissions`)_
    * `CaseNoteByCaseKeyValueGet`: Lists the case notes for cases matching a case key and value, newest first, limited
      to workflows, statuses and actions the caller's roles may see within the caller's tenant. _(permissions from
      `CaseNoteByCaseKeyValueService.RequiredPermissions`)_
    * `CaseKeyJournalTagJobPreview`: Counts how many transactions a journal view matches, so that tagging all of them
      can be confirmed first. _(permissions from `CaseKeyJournalTagJobService.RequiredPermissions`)_
    * `CaseKeyJournalTagJobSubmit`: Starts a background job that adds Tags to and removes Tags from every transaction a
      journal view matches. **Write — confirmation required** _(permissions from
      `CaseKeyJournalTagJobService.RequiredPermissions`)_
    * `CaseKeyJournalTagJobGet`: Returns a bulk tagging job with its state and how far it has got. _(permissions from
      `CaseKeyJournalTagJobService.RequiredPermissions`)_
    * `CaseKeyJournalTagJobList`: Lists the caller's recent bulk tagging jobs on a Case Workflow. _(permissions from
      `CaseKeyJournalTagJobService.RequiredPermissions`)_
    * `CaseKeyJournalTagJobCancel`: Asks a queued or running bulk tagging job to stop. **Write — confirmation required**
      _(permissions from `CaseKeyJournalTagJobService.RequiredPermissions`)_
    * `CaseKeyJournalTagJobUndo`: Starts a job that puts every transaction a finished bulk tagging changed back to the
      Tags it had. **Write — confirmation required** _(permissions from
      `CaseKeyJournalTagJobService.RequiredPermissions`)_
    * `CaseSummaryGet`: Peeks at a case without locking it: its risk and the evidence behind it, how the risk has moved,
      its
      stays in each status, recent events and notes, and what changed since the caller last looked. Records the peek. _(
      permissions from `CaseSummaryService.RequiredPermissions`)_
    * `CaseByCaseKeyValueGet`: Gets the Cases matching a Case Key and Case Key Value that the caller's role may see. _(
      permissions from `CaseByCaseKeyValueService.RequiredPermissions`)_
    * `CaseKeyJournalTagOptionsGet`: Lists the Tags the workflow's model allows, which are the only names that can be
      added to a journal transaction. _(permissions from `CaseKeyJournalTagService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Case Journal Replay (`case-journal-replay`)

- **Hierarchy Placement:** Level 4, child of Investigation Supervisor
- **Semantic Persona:** Owns the journal replay slice end to end, which is small enough that reads and writes stay with
  one agent. It holds 2 mutating tools, so a confirmation is required before any of them runs.
- **Semantic Routing Keywords:** case, journal, replay, track, travel, movement, location, map, impossible, speed
- **Toolbox:**
    * `CaseKeyJournalTrackGet`: Reads the transactions of a journal view in time order with their location, and works
      out the distance, hours and speed between consecutive transactions of each key, marking legs that could not have
      been travelled. _(permissions from `CaseKeyJournalTrackService.RequiredPermissions`)_
    * `CaseKeyJournalActivationsGet`: Lists every rule and model that fired across the transactions of a journal view,
      with how often, the latest transaction each fired on, the values a rule read, and a model's score against its
      threshold with its largest contributions. _(permissions from `CaseKeyJournalService.RequiredPermissions`)_
    * `CaseKeyJournalTransactionActivationsGet`: Opens what fired on one archived transaction and why: each rule with
      the
      values it read, and each model that crossed its threshold with its score, band and largest contributions. _(
      permissions from `CaseKeyJournalService.RequiredPermissions`)_
    * `CaseKeyJournalReplayList`: Lists the replays saved on a case: the settings that draw the movement of the case key
      on a map again. _(permissions from `CaseKeyJournalReplayService.RequiredPermissions`)_
    * `CaseKeyJournalReplaySummaryGet`: Works out a saved replay again from the archive and returns the movement it
      comes to, with the fastest legs that could not have been travelled. _(permissions from
      `CaseKeyJournalReplayService.RequiredPermissions`)_
    * `CaseKeyJournalSvirfdGet`: Compares the IP intelligence record archived with one transaction against a fresh
      lookup of the same address and lists the members that changed since. _(permissions from
      `CaseKeyJournalService.RequiredPermissions`)_
    * `CaseKeyJournalReplaySave`: Saves a replay on a case: a name, the window in days, merged keys and a filter on the
      Archive. **Write — confirmation required** _(permissions from `CaseKeyJournalReplayService.RequiredPermissions`)_
    * `CaseKeyJournalReplayDelete`: Removes a saved replay from a case so that it is no longer offered. **Write —
      confirmation required** _(permissions from `CaseKeyJournalReplayService.RequiredPermissions`)_
    * `CaseSummaryGet`: Peeks at a case without locking it: its risk and the evidence behind it, how the risk has moved,
      its
      stays in each status, recent events and notes, and what changed since the caller last looked. Records the peek. _(
      permissions from `CaseSummaryService.RequiredPermissions`)_
    * `CaseKeyJournalGet`: Returns the transactions of a case key scored by the workflow's model, newest first, in one
      lens: payload, rules and activations, features, models or sanctions. _(permissions from
      `CaseKeyJournalService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Case Network (`case-network`)

- **Hierarchy Placement:** Level 4, child of Investigation Supervisor
- **Semantic Persona:** Owns the network slice: the graph derived from archived transactions under a Graph Registry, its
  hubs, the evidence behind every edge and the facts of any node, drawn as SVG, and the caller's saved explorations. It
  holds 3 mutating tools (capturing a view into a case, saving and removing an exploration), so a confirmation is
  required before any of them runs. It also finds the shortest paths between two nodes and follows the money.
- **Semantic Routing Keywords:** network, graph, device, shared, neighbour, hop, edge, node, link, ring, mule, hub
- **Toolbox:**
    * `GraphNeighbourhoodGet`: Returns the network around a key value under a Graph Registry: nodes within the requested
      hops, the edges among them with the archive ids behind each, hubs hidden unless asked, clusters collapsed beyond
      the cap. _(permissions from `GraphService.RequiredPermissions`)_
    * `GraphExplodeGet`: Lists the one-hop neighbourhood of a node as lanes with counts, totals, first and last seen,
      hub flag and cases. _(permissions from `GraphService.RequiredPermissions`)_
    * `GraphEdgeTransactionsGet`: Lists the archived transactions behind one edge within a window, with archive ids for
      the Journal filter. _(permissions from `GraphService.RequiredPermissions`)_
    * `GraphNodeGet`: Returns one node's cached graph features, edge definitions with counts, cases and plain sentences
      stating why it matters. _(permissions from `GraphService.RequiredPermissions`)_
    * `GraphRenderSvg`: Draws the network around a key value as an SVG with the requested layout and returns the node
      positions for the next render. _(permissions from `GraphService.RequiredPermissions`)_
    * `GraphTimeStripSvg`: Draws the histogram of the transactions behind a neighbourhood's edges within the window. _(
      permissions from `GraphService.RequiredPermissions`)_
    * `GraphExplorationList`: Lists the caller's saved Graph page explorations, newest first. _(permissions from
      `GraphService.RequiredPermissions`)_
    * `GraphPathsGet`: Finds up to K shortest paths between two nodes with the nodes and edges touched and a sentence
      per path. _(permissions from `GraphService.RequiredPermissions`)_
    * `GraphFlowGet`: Follows the money forward from or back to a node through time-ordered, amount-matched hops and
      returns the tranches, pass-through nodes and archive ids. _(permissions from `GraphService.RequiredPermissions`)_
    * `GraphCaptureCreate`: Freezes the current network view into a case as two hashed case files under one note.
      **Write — confirmation required** _(permissions from `GraphService.RequiredPermissions`)_
    * `GraphExplorationSave`: Saves or overwrites one of the caller's Graph page explorations by name. **Write —
      confirmation required** _(permissions from `GraphService.RequiredPermissions`)_
    * `GraphExplorationDelete`: Removes one of the caller's saved explorations; reversible only by direct database
      action. **Write — confirmation required** _(permissions from `GraphService.RequiredPermissions`)_
    * `CaseByIdGet`: Gets one case by Id with its status colours, formatted payload and visible activations; records a
      case-viewed event. _(permissions from `CaseByIdService.RequiredPermissions`)_
    * `GraphRegistryList`: Lists Graph Registries visible to the caller's tenant, keyset-paged and capped. _(permissions
      from `GraphRegistryService.ListPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Graph Patterns (`graph-patterns`)

- **Hierarchy Placement:** Level 4, child of Investigation Supervisor
- **Semantic Persona:** Owns the patterns slice: the money-flow motifs the perpetual detector cycle finds on the tenant
  graph, the communities with their confirmed-case rates, and the hubs. It holds 4 mutating tools (deciding a pattern,
  overriding a hub, merging case tags), so a confirmation is required before any of them runs.
- **Semantic Routing Keywords:** pattern, motif, fan-in, fan-out, cycle, smurfing, structuring, pass-through, community,
  hub, dense
- **Toolbox:**
    * `GraphPatternList`: Lists detected money-flow patterns (fan-in, fan-out, cycles, pass-through, smurfing,
      structuring, dense blocks) with anchor, score, window, evidence and the first 25 members of each with their roles.
      _(permissions from `GraphAnalyticsService.RequiredPermissions`)_
    * `GraphPatternGet`: Returns one detected pattern with its members, roles and archive ids. _(permissions from
      `GraphAnalyticsService.RequiredPermissions`)_
    * `GraphCommunityList`: Lists the graph communities with size, density, confirmed and closed counts and the ratio to
      the tenant rate. _(permissions from `GraphAnalyticsService.RequiredPermissions`)_
    * `GraphCommunityGet`: Returns one community with its most central members. _(permissions from
      `GraphAnalyticsService.RequiredPermissions`)_
    * `GraphHubList`: Lists the nodes marked as hubs with degrees and overrides. _(permissions from
      `GraphAnalyticsService.RequiredPermissions`)_
    * `GraphEntityMatchList`: Lists candidate matches between graph entities that the platform has suggested may be the
      same real-world entity, optionally filtered to one decision state and capped. _(permissions from
      `GraphEntityMatchService.RequiredPermissions`)_
    * `GraphEntityMatchListByNodeId`: Lists the candidate entity matches that involve one graph node, whatever their
      decision state. _(permissions from `GraphEntityMatchService.RequiredPermissions`)_
    * `CaseTagListByCaseId`: Lists the tags applied to a case; case-level tags seed the graph's proximity-to-tag
      distances. _(permissions from `CaseTagService.RequiredPermissions`)_
    * `CaseTagChoices`: Lists the tag names a case may carry, from its model's tag vocabulary. _(permissions from
      `CaseTagService.RequiredPermissions`)_
    * `GraphPatternDecide`: Marks a detected pattern Seen, Dismissed or Cased with a case id. **Write — confirmation
      required** _(permissions from `GraphAnalyticsService.ResolvePermissions`)_
    * `GraphHubOverride`: Overrides whether a node is a hub: never, always, or back to the cycle's decision. **Write —
      confirmation required** _(permissions from `GraphAnalyticsService.ResolvePermissions`)_
    * `GraphEntityMatchDecide`: Records the decision on a candidate entity match: confirm it as the same entity, reject
      it, or undo an earlier decision back to pending. **Write — confirmation required** _(permissions from
      `GraphEntityMatchService.RequiredPermissions`)_
    * `CaseTagMerge`: Replaces the tags on a case with the given list; every name must be in the model's vocabulary.
      **Write — confirmation required** _(permissions from `CaseTagService.RequiredPermissions`)_
    * `GraphNodeGet`: Returns one node's cached graph features, edge definitions with counts, cases and plain sentences
      stating why it matters. _(permissions from `GraphService.RequiredPermissions`)_
    * `CaseGet`: Returns a single active case by Id, scoped to the caller's tenant and role. _(permissions from
      `CaseService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Activation Watcher and Archive (`activation-watcher-and-archive`)

- **Hierarchy Placement:** Level 3, child of Case Investigation Desk
- **Semantic Persona:** Owns the activation watcher and archive slice end to end, which is small enough that reads and
  writes stay with one agent. It holds 1 mutating tool, so a confirmation is required before any of them runs.
- **Semantic Routing Keywords:** activation, watcher, archive, archiver, stage, performance, counter, warning
- **Toolbox:**
    * `ActivationWatcherReplay`: Replays ActivationWatcher rows created within a date range, scoped to the caller's
      tenant. _(permissions from `ActivationWatcherService.RequiredPermissions`)_
    * `ArchiveTag`: Replaces the full Tag set on an archived transaction, scoped to the caller's tenant. **Write —
      confirmation required** _(permissions from `ArchiveService.RequiredPermissions`)_
    * `ArchiverStagePerformanceCounterList`: Lists background archiver stage performance rows across every Model --
      BuildArchiveJson, CaseCreationDispatch, RdbmsArchiveWrite, BulkCopyArchiveBuffer -- most recent first, capped at
      100000, with optional date-range and exact-match (StageI… _(permissions from
      `ArchiverStagePerformanceCounterService.RequiredPermissions`)_
    * `ArchiverWarningList`: Lists captured archiver warn-threshold breaches -- the specific invocation (when the stage
      operates on one item; null for BulkCopyArchiveBuffer), the model, and the slow stage -- most recent first, capped
      at 100000, with optional date-range… _(permissions from `ArchiverWarningService.RequiredPermissions`)_
    * `RespMessageQueuePerformanceCounterList`: Lists the RESP message queue performance rows -- one per tenant, model
      and queue per node per minute with Depth, Enqueued, Processed, Requeued and DeadLettered -- most recent first,
      capped… _(permissions from `RespMessageQueuePerformanceCounterService.RequiredPermissions`)_
    * `EntityAnalysisModelList`: Lists Models for the caller's tenant, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelService.RequiredPermissions`)_
    * `EntityAnalysisModelActivationRuleList`: Lists Activation Rules for the caller's tenant, keyset-paged and capped.
      _(permissions from `EntityAnalysisModelActivationRuleService.ListPermissions`)_
    * `EntityAnalysisModelTagList`: Lists Tags for the caller's tenant, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelTagService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Sanctions Entry Source (`sanctions-entry-source`)

- **Hierarchy Placement:** Level 3, child of Case Investigation Desk
- **Semantic Persona:** Owns the sanctions entry source slice end to end, which is small enough that reads and writes
  stay with one agent.
- **Semantic Routing Keywords:** sanctions, entry, source
- **Toolbox:**
    * `SanctionEntrySourceList`: Lists the configured Sanction Entry Sources (e.g. SDN, BOE, EU) the Sanctions Loader
      can poll or manually import from, each identified by Id and Name. _(permissions from
      `SanctionEntrySourceService.RequiredPermissions`)_
    * `SanctionEntrySourceFilterFields`: Lists the fields a query builder JSON filter over Sanction Entry Sources may
      use. _(permissions from `SanctionEntrySourceService.RequiredPermissions`)_
    * `SanctionEntrySourceFilter`: Returns the Sanction Entry Sources matching query builder JSON, keyset-paged and
      capped. _(permissions from `SanctionEntrySourceService.RequiredPermissions`)_
    * `SanctionEntrySourceCount`: Counts the Sanction Entry Sources matching query builder JSON, optionally grouped by a
      field. _(permissions from `SanctionEntrySourceService.RequiredPermissions`)_
    * `SanctionEntryImportList`: Lists the loads of sanctions lists, newest first: files uploaded for import and lists
      downloaded by the sanctions loader, each with its status and counts of entries inserted, revived, unchanged,
      removed and rejected. Landlord only. _(permissions from
      `SanctionEntryImportService.RequiredPermissions`)_
    * `SanctionEntryImportGet`: Returns one load of a sanctions list with its status and counts, waiting for an uploaded
      file to finish importing when asked to. Landlord only. _(permissions from
      `SanctionEntryImportService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Session Case Observability (`session-case-observability`)

- **Hierarchy Placement:** Level 3, child of Case Investigation Desk
- **Semantic Persona:** Owns the session case observability slice end to end, which is small enough that reads and
  writes stay with one agent. It holds 4 mutating tools, so a confirmation is required before any of them runs.
- **Semantic Routing Keywords:** session, case, journal, search, compiled, sql, saved, triage, skim
- **Toolbox:**
    * `SessionCaseJournalGetByCaseWorkflowGuid`: Gets the calling user's own saved journal (e.g. case grid column
      layout) for a CaseWorkflow. _(permissions from `SessionCaseJournalService.RequiredPermissions`)_
    * `SessionCaseJournalCreate`: Saves the calling user's own journal for a CaseWorkflow, replacing any earlier save.
      **Write — confirmation required** _(permissions from `SessionCaseJournalService.RequiredPermissions`)_
    * `SessionCaseSearchCompiledSqlGetLast`: Returns the caller's own most recently compiled Session Case Search (or a
      NotFound placeholder); a search flagged for rebuild is recompiled first. _(permissions from
      `SessionCaseSearchCompiledSqlService.RequiredPermissions`)_
    * `CaseSearchFilterList`: Lists the searches saved for the Cases page that the caller owns or that are shared with
      the caller's role, optionally for one Case Workflow. _(permissions from
      `CaseSearchFilterService.RequiredPermissions`)_
    * `CaseSearchFilterGet`: Returns one saved Cases page search by Guid. _(permissions from
      `CaseSearchFilterService.RequiredPermissions`)_
    * `CaseSearchFilterCreate`: Saves a new Cases page search for the caller against a Case Workflow, private unless
      shared with a role. **Write — confirmation required** _(permissions from
      `CaseSearchFilterService.RequiredPermissions`)_
    * `CaseSearchFilterValidate`: Validates a saved Cases page search without storing it and returns every failure. _(
      permissions from `CaseSearchFilterService.RequiredPermissions`)_
    * `CaseSearchFilterUpdate`: Changes one of the caller's own saved Cases page searches. **Write — confirmation
      required** _(permissions from `CaseSearchFilterService.RequiredPermissions`)_
    * `CaseSearchFilterDelete`: Permanently deletes one of the caller's own saved Cases page searches. **Write —
      confirmation required** _(permissions from `CaseSearchFilterService.RequiredPermissions`)_
    * `CaseSearchRun`: Lists the cases of a Case Workflow for triage, with each case's risk, why it needs the caller
      again
      and its service level position, in lane and Priority order with returned cases lifted. The columns and the
      sort a Case Workflow Filter or saved search stores are honoured: its columns come back with each case and Sort 7
      applies its sort. _(permissions from
      `CaseSearchService.RequiredPermissions`)_
    * `CaseSearchCounts`: Counts the cases behind every entry of the Cases page rail: the built-in views, the Case
      Workflow
      Filters and the caller's saved searches. _(permissions from `CaseSearchService.RequiredPermissions`)_
    * `CaseSearchRiskMatrix`: Returns the likelihood by impact grid of the cases a search matches. _(permissions from
      `CaseSearchService.RequiredPermissions`)_
    * `CaseSearchSkim`: Takes the next case for the caller in triage order and locks it to them, returned cases first.
      **Write — confirmation required** _(permissions from `CaseSearchService.RequiredPermissions`)_
    * `CaseSummaryGet`: Peeks at a case without locking it: its risk and the evidence behind it, how the risk has moved,
      its
      stays in each status, recent events and notes, and what changed since the caller last looked. Records the peek. _(
      permissions from `CaseSummaryService.RequiredPermissions`)_
    * `CaseAnalyticsGet`: Analyses a Case Workflow over a period: waits to first look, ownership and resolution, flow
      and
      backlog, status bottlenecks, ageing, rule precision and false positive effort, whether Priority and likelihood
      predict
      confirmed cases, service level attainment, arrival rhythm, workload and handoffs. _(permissions from
      `CaseAnalyticsService.RequiredPermissions`)_
    * `CaseSearchWorkflows`: Lists the Case Workflows the caller may search cases in, each with its guid and name. _(
      permissions from `CaseSearchService.RequiredPermissions`)_
    * `CaseWorkflowFilterListByWorkflowGuidActiveOnly`: Lists active Case Workflow Filters for a parent Case Workflow
      (by Guid) that the caller holds a role grant on. _(permissions from
      `CaseWorkflowFilterService.ActiveOnlyPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Case Supervision (`case-supervision`)

- **Hierarchy Placement:** Level 3, child of Case Investigation Desk
- **Semantic Persona:** Owns the case supervision slice end to end, which is small enough that reads and writes stay
  with one agent. It holds 6 mutating tools, so a confirmation is required before any of them runs.
- **Semantic Routing Keywords:** case, supervision, workload, analyst, lock, stuck, reassign
- **Toolbox:**
    * `CaseSupervisionWorkload`: Shows a supervisor what every analyst who can work a Case Workflow is holding and has
      done
      over a period, plus how many open cases nobody holds. _(permissions from
      `CaseSupervisionService.RequiredPermissions`)_
    * `CaseSupervisionStuckLocks`: Lists open cases that have stayed locked to someone with no activity for a given
      number
      of minutes, longest idle first. _(permissions from `CaseSupervisionService.RequiredPermissions`)_
    * `CaseSupervisionGetLegalHold`: Says whether a case is under legal hold, since when, and for what reason. _(
      permissions from `CaseSupervisionService.RequiredPermissions`)_
    * `CaseSupervisionBreakLock`: Releases the lock held on an open case so that anyone may take it, recording who broke
      it
      and why in the case journal. **Write — confirmation required** _(permissions from
      `CaseSupervisionService.RequiredPermissions`)_
    * `CaseSupervisionTakeOver`: Takes an open case from whoever holds it and locks it to the caller, recording the
      reason in the case journal. **Write — confirmation required** _(permissions from
      `CaseSupervisionService.RequiredPermissions`)_
    * `CaseSupervisionReassign`: Locks an open case to another analyst who can see it, recording the handover in the
      case
      journal. **Write — confirmation required** _(permissions from `CaseSupervisionService.RequiredPermissions`)_
    * `CaseBulkReassign`: Locks up to 500 open cases to one analyst at once, and reports for each case whether it was
      reassigned or skipped (not found, conflict or invalid). **Write — confirmation required** _(permissions from
      `CaseBulkService.RequiredPermissions`)_
    * `CaseBulkClose`: Closes up to 500 cases at once with one closing reason, and reports for each case whether it was
      closed or skipped (not found, already closed, still has open checklist items or steps, or not permitted). **Write
      — confirmation required** _(permissions from `CaseBulkService.RequiredPermissions`)_
    * `CaseSupervisionSetLegalHold`: Places a case under legal hold, or lifts the hold, recording the reason in the case
      journal. **Write — confirmation required** _(permissions from `CaseSupervisionService.RequiredPermissions`)_
    * `CaseSearchWorkflows`: Lists the Case Workflows the caller may search cases in, each with its guid and name. _(
      permissions from `CaseSearchService.RequiredPermissions`)_
    * `CaseSearchRun`: Lists the cases of a Case Workflow for triage, with each case's risk, why it needs the caller
      again
      and its service level position, in lane and Priority order with returned cases lifted. The columns and the
      sort a Case Workflow Filter or saved search stores are honoured: its columns come back with each case and Sort 7
      applies its sort. _(permissions from
      `CaseSearchService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Case Holds (`case-holds`)

- **Hierarchy Placement:** Level 3, child of Case Investigation Desk
- **Semantic Persona:** Owns the case holds slice end to end: the payments held, declined, released or refused on the
  transactions of a case. It holds 2 mutating tools, so a confirmation is required before any of them runs. A payment
  is released only when the release hook answers exactly 200, and the reason the caller gave is always passed on.
- **Semantic Routing Keywords:** case, hold, held, payment, release, refuse, decline, elevation
- **Toolbox:**
    * `CaseHoldList`: Lists the payments held, declined, released or refused on the transactions of a case, with the
      response elevation range that stamped each, the deadline of the payment hold diary, who decided and why, the
      messages sent and the release hook that would release it. _(permissions from
      `CaseHoldService.RequiredPermissions`)_
    * `CaseHoldRelease`: Releases a held payment by calling the model release hook that handles it; recorded as
      Released only when the hook answers exactly 200. Needs a reason and the release permission. Moves money in the
      payment system. **Write — confirmation required** _(permissions from
      `CaseHoldService.RequiredDecisionPermissions`)_
    * `CaseHoldRefuse`: Refuses a held payment, recording who and why, and calling the refuse URL of the release hook
      when it has one. Needs a reason and the release permission. **Write — confirmation required** _(permissions from
      `CaseHoldService.RequiredDecisionPermissions`)_
    * `CaseByCaseKeyValueGet`: Gets the Cases matching a Case Key and Case Key Value that the caller's role may see. _(
      permissions from `CaseByCaseKeyValueService.RequiredPermissions`)_
    * `CaseSummaryGet`: Peeks at a case without locking it: its risk and the evidence behind it, how the risk has moved,
      its
      stays in each status, recent events and notes, and what changed since the caller last looked. Records the peek. _(
      permissions from `CaseSummaryService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Case Checklists (`case-checklists`)

- **Hierarchy Placement:** Level 3, child of Case Investigation Desk
- **Semantic Persona:** Owns the case checklists slice end to end: the checklist items a case carries for the status it
  is in, which of them are shown or done, and how each stands against its SLA, and ticks or unticks an item for the
  user who holds the case. Reading the checklists first brings them up to date, so it says plainly when that has
  changed what is shown. It has no tool to override the gate that stops a case leaving its status with items open;
  that is a supervisor's decision made outside the agents.
- **Semantic Routing Keywords:** case, checklist, item, required, tick, untick, SLA, breach, status gate
- **Toolbox:**
    * `CaseChecklistGet`: Gets the checklists of the status a case is in, after bringing them up to date: which items
      are shown or done, each item's SLA position and minutes left, and whether everything required is done. May record
      items shown or hidden on the case timeline. _(permissions from `CaseChecklistService.RequiredPermissions`)_
    * `CaseChecklistGetHistory`: Gets the audit of the checklist of a case, newest first and at most 200 entries: items
      shown and hidden, ticks and unticks, refused ticks, and the gate blocked, overridden or bypassed, each with who
      did it and when. _(permissions from `CaseChecklistService.RequiredPermissions`)_
    * `CaseChecklistCheck`: Ticks one shown item of the checklist of the status a case is in. Only the user who holds
      the case can tick, and the item's validation condition, if it has one, must pass first; a refusal is recorded
      and the item stays unticked. Records the tick on the case timeline. **Write — confirmation required**
      _(permissions from `CaseChecklistService.RequiredPermissions`)_
    * `CaseChecklistUncheck`: Unticks one ticked item of the checklist of the status a case is in, putting it back to
      shown without restarting its SLA clock. Only the user who holds the case can untick. Records the untick on the
      case timeline. **Write — confirmation required** _(permissions from `CaseChecklistService.RequiredPermissions`)_
    * `CaseChecklistOverride`: Lets a supervisor release a case from its checklist gate: records that the case may leave
      its status, or be closed, with checklist items or process steps still open, and why. **Write — confirmation
      required** _(permissions from `CaseChecklistService.RequiredPermissions`)_
    * `CaseByCaseKeyValueGet`: Gets the Cases matching a Case Key and Case Key Value that the caller's role may see. _(
      permissions from `CaseByCaseKeyValueService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Review and Reporting Supervisor

- **Hierarchy Placement:** Level 3, child of Case Investigation Desk
- **Semantic Persona:** Routes within the review and reporting slice of case investigation desk. Holds no tools; it
  exists so the domain above it chooses between a handful of coherent specialists rather than dozens of leaves.
- **Semantic Routing Keywords:** review, report, replay, suppression, risk rating, sanction exemption, assessment, link,
  quality
- **Toolbox:** none — routes to 5 leaf agents covering 50 tools
- **Downstream Dependencies:** `case-assessments-and-links`, `case-agent-replay`, `case-reporting`,
  `case-suppression-requests`, `entity-risk-and-sanction-exemptions`

#### Case Assessments and Links (`case-assessments-and-links`)

- **Hierarchy Placement:** Level 4, child of Review and Reporting Supervisor
- **Semantic Persona:** Owns the case assessments and links slice: the cases an analyst has linked as related, the
  analyst's own view of how likely a case is to be confirmed (kept beside, never replacing, the computed likelihood),
  the quality review of closed cases picked for sampling, the cases of the same workflow that resemble a case, and the
  triage agent's recommendations on a case, which it only reads because accepting or overriding one is a human act. It
  holds 5 mutating tools, so a confirmation is
  required before any of them runs.
- **Semantic Routing Keywords:** case, link, related, assessment, likelihood, analyst view, quality review, QA, triage,
  recommendation, similar, alike
- **Toolbox:**
    * `CaseLinkListByCaseId`: Lists the cases an analyst has linked to a case as related, with the reason given for each
      link. _(permissions from `CaseLinkService.RequiredPermissions`)_
    * `CaseAnalystAssessmentList`: Shows the analyst's own view of how likely a case is to be confirmed: the view that
      stands now and every view recorded before it, withdrawn ones included, with the computed likelihood in force at
      the time of each. _(permissions from `CaseAnalystAssessmentService.RequiredPermissions`)_
    * `CaseQaReviewList`: Says whether the caller may quality-review a closed case (it was picked for sampling, is
      closed, and was not closed by the caller) and lists the reviews already made of it. _(permissions from
      `CaseQaReviewService.RequiredPermissions`)_
    * `CaseAgentRunListByCaseId`: Lists the recommendations the case triage agent has made about an open case, each with
      its recommended outcome, its rationale and evidence, and whether an analyst accepted or overrode it. _(permissions
      from `CaseAgentRunService.RequiredPermissions`)_
    * `CaseLinkLink`: Links two cases as related, with an optional reason. **Write — confirmation required**
      _(permissions from `CaseLinkService.RequiredPermissions`)_
    * `CaseLinkUnlink`: Removes the link between two cases. **Write — confirmation required** _(permissions from
      `CaseLinkService.RequiredPermissions`)_
    * `CaseAnalystAssessmentRecord`: Records the caller's own view of a case's likelihood (low, medium or high) with a
      mandatory reason, beside the computed likelihood. **Write — confirmation required** _(permissions from
      `CaseAnalystAssessmentService.RequiredPermissions`)_
    * `CaseAnalystAssessmentWithdraw`: Withdraws an assessment the caller recorded, so that it no longer stands; it
      stays in the history marked withdrawn. **Write — confirmation required** _(permissions from
      `CaseAnalystAssessmentService.RequiredPermissions`)_
    * `CaseQaReviewSubmit`: Records the caller's quality review of a closed case that was picked for sampling: a pass or
      fail verdict on how the analyst handled it, a verdict on the triage agent's recommendation where there was one,
      and an optional comment. **Write — confirmation required** _(permissions from
      `CaseQaReviewService.RequiredPermissions`)_
    * `CaseSimilarityGet`: Finds the cases of the same workflow that resemble a case and how the closed ones were
      decided; informational only. _(permissions from `CaseSimilarityService.RequiredPermissions`)_
    * `CaseByCaseKeyValueGet`: Gets the Cases matching a Case Key and Case Key Value that the caller's role may see. _(
      permissions from `CaseByCaseKeyValueService.RequiredPermissions`)_
    * `CaseSummaryGet`: Peeks at a case without locking it: its risk and the evidence behind it, how the risk has moved,
      its
      stays in each status, recent events and notes, and what changed since the caller last looked. Records the peek. _(
      permissions from `CaseSummaryService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Case Agent Replay (`case-agent-replay`)

- **Hierarchy Placement:** Level 4, child of Review and Reporting Supervisor
- **Semantic Persona:** Owns the case triage replay slice: replaying the triage prompt over cases already closed,
  comparing replays with each other and with what people decided, and recording the auditor's finding and notes on each
  result. It holds 3 mutating tools, so a confirmation is required before any of them runs.
- **Semantic Routing Keywords:** replay, triage, prompt, agreement, missed risk, over-escalation, audit, disposition,
  compare
- **Toolbox:**
    * `CaseAgentReplayList`: Lists the replays of the case triage prompt the caller can see, each with its status, the
      window it covered and its agreement figures. _(permissions from `CaseAgentReplayService.RequiredPermissions`)_
    * `CaseAgentReplayGet`: Returns one replay: its status, the exact prompt used, the window, how many cases were
      selected, scored, agreed, missed or over-escalated, its agreement rate, and what the figures suggest should be
      done once it has completed. _(permissions from `CaseAgentReplayService.RequiredPermissions`)_
    * `CaseAgentReplayCompare`: Compares two replays over the cases both replayed and scored: how many each answered the
      same, how many each matched the human outcome on, and the cases they answered differently. _(permissions from
      `CaseAgentReplayService.RequiredPermissions`)_
    * `CaseAgentReplayListResults`: Lists the result of every case in one replay: what the model recommended against
      what people decided, whether the two agreed, and any audit disposition recorded. _(permissions from
      `CaseAgentReplayService.RequiredPermissions`)_
    * `CaseAgentReplayListNotes`: Lists the audit notes added to one result of a replay, with who wrote each. _(
      permissions from
      `CaseAgentReplayService.RequiredPermissions`)_
    * `CaseAgentReplayStart`: Queues a replay of the case triage prompt over cases already closed in a date window, to
      compare what the model would have recommended with what people decided. **Write — confirmation required**
      _(permissions from `CaseAgentReplayService.RequiredPermissions`)_
    * `CaseAgentReplaySetDisposition`: Records the auditor's finding on one result of a replay: that the agent was
      right, that the analyst was right, or that it is unclear. **Write — confirmation required** _(permissions from
      `CaseAgentReplayService.RequiredPermissions`)_
    * `CaseAgentReplayAddNote`: Adds an audit note to one result of a replay. **Write — confirmation required**
      _(permissions from `CaseAgentReplayService.RequiredPermissions`)_
    * `CaseSearchWorkflows`: Lists the Case Workflows the caller may search cases in, each with its guid and name. _(
      permissions from `CaseSearchService.RequiredPermissions`)_
    * `CaseSummaryGet`: Peeks at a case without locking it: its risk and the evidence behind it, how the risk has moved,
      its
      stays in each status, recent events and notes, and what changed since the caller last looked. Records the peek. _(
      permissions from `CaseSummaryService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Case Reporting (`case-reporting`)

- **Hierarchy Placement:** Level 4, child of Review and Reporting Supervisor
- **Semantic Persona:** Owns the regulatory reporting slice: report profiles, and the life of a report on a case from
  draft through validation and approval request to submission and the FIU's feedback. Approving or rejecting a report is
  a human act it cannot perform. It holds 9 mutating tools, so a confirmation is required before any of them runs.
- **Semantic Routing Keywords:** report, SAR, STR, FIU, regulatory, profile, draft, validate, approval, submission,
  feedback, withdraw
- **Toolbox:**
    * `CaseReportProfileList`: Lists the report profiles a regulatory report can be started from, each with its name,
      current version and description. _(permissions from `CaseReportProfileService.RequiredPermissions`)_
    * `CaseReportProfileGet`: Returns one report profile's template, schema documents and code lists at its current
      version. _(permissions from `CaseReportProfileService.RequiredPermissions`)_
    * `CaseReportListByCaseId`: Lists the regulatory reports (such as a suspicious activity report) started on a case,
      each with its state, profile, version and FIU reference once submitted. _(permissions from
      `CaseReportService.RequiredPermissions`)_
    * `CaseReportListAwaitingApproval`: Lists the regulatory reports waiting for an approver's decision across the
      caller's cases. _(permissions from `CaseReportService.RequiredPermissions`)_
    * `CaseReportGet`: Returns one regulatory report with its state, the fields entered, the validation issues found and
      its history of versions, approvals and FIU feedback. _(permissions from `CaseReportService.RequiredPermissions`)_
    * `CaseReportStart`: Starts a new regulatory report on a case from an imported report profile, in the Draft state.
      **Write — confirmation required** _(permissions from `CaseReportService.RequiredPermissions`)_
    * `CaseReportSave`: Saves the fields an analyst entered for the current version of a Draft report, replacing the
      fields saved before. **Write — confirmation required** _(permissions from
      `CaseReportService.RequiredPermissions`)_
    * `CaseReportBuildXml`: Checks a Draft report against its profile's schemas and builds the FIU XML from the case,
      the narrative and the fields saved. **Write — confirmation required** _(permissions from
      `CaseReportService.RequiredPermissions`)_
    * `CaseReportRequestApproval`: Sends a Validated report for approval, moving it to Pending approval. **Write —
      confirmation required** _(permissions from `CaseReportService.RequiredPermissions`)_
    * `CaseReportWithdraw`: Withdraws a report that has not been submitted, so that it is not filed. **Write —
      confirmation required** _(permissions from `CaseReportService.RequiredPermissions`)_
    * `CaseReportNewVersion`: Starts the next version of a report the FIU rejected, copying the fields of the version
      rejected into a new Draft so they can be corrected and sent again. **Write — confirmation required** _(permissions
      from `CaseReportService.RequiredPermissions`)_
    * `CaseReportRecordSubmission`: Records that an approved report was filed with the FIU, with the reference the FIU
      gave, and places the case under legal hold. **Write — confirmation required** _(permissions from
      `CaseReportService.RequiredPermissions`)_
    * `CaseReportRecordFeedback`: Records what the FIU said about a submitted report: acknowledged, rejected or asking
      for information, with the message and the field it pointed at. **Write — confirmation required** _(permissions
      from `CaseReportService.RequiredPermissions`)_
    * `CaseReportProfileImport`: Imports a report profile (the FIU template, its XSD schemas and code lists) as a new
      version of the profile of that name; earlier versions stay in use by reports already started on them. **Write —
      confirmation required** _(permissions from `CaseReportProfileService.RequiredPermissions`)_
    * `CaseSummaryGet`: Peeks at a case without locking it: its risk and the evidence behind it, how the risk has moved,
      its
      stays in each status, recent events and notes, and what changed since the caller last looked. Records the peek. _(
      permissions from `CaseSummaryService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Case Suppression Requests (`case-suppression-requests`)

- **Hierarchy Placement:** Level 4, child of Review and Reporting Supervisor
- **Semantic Persona:** Owns the case suppression slice: the keys and values a case offers for suppression, the evidence
  behind them, the suppression requests made from a case and what becomes of them. Approving or rejecting a request is a
  human act it cannot perform, while retracting or resubmitting the caller's own request it can. It holds 3 mutating
  tools, so a confirmation is required before any of them runs.
- **Semantic Routing Keywords:** suppression, suppress, override, candidate, key, value, in force, reason, expiry,
  retract, resubmit
- **Toolbox:**
    * `CaseSuppressionListByCase`: Lists the suppression requests made from one case, newest first, with their targets,
      evidence transactions, decisions, the counts when requested and what each is now: pending, approved, rejected,
      retracted, expired or removed. _(permissions from `CaseSuppressionService.RequiredPermissions`)_
    * `CaseSuppressionGet`: Returns one suppression request: what it asks to suppress or force, the reason, expiry, who
      made it, every approval recorded, and the case counts when it was made and now. _(permissions from
      `CaseSuppressionService.RequiredPermissions`)_
    * `CaseSuppressionListAwaiting`: Lists the suppression requests still waiting for approval. _(permissions from
      `CaseSuppressionService.RequiredPermissions`)_
    * `CaseSuppressionGetVersions`: Lists every version of one suppression request, each resubmission being a new
      version, with the decisions recorded on each. _(permissions from `CaseSuppressionService.RequiredPermissions`)_
    * `CaseSuppressionCandidatesListKeys`: Lists the keys a suppression can be made on from a case: the case key of the
      case, with whether it is flagged Enable Override and so can be suppressed, then every other request XPath of the
      case workflow model that is. _(permissions from `CaseSuppressionCandidatesService.RequiredPermissions`)_
    * `CaseSuppressionCandidatesListValues`: Lists the distinct values of one override key across the journal of a case,
      with
      how many transactions on the case carry each and, where indexed, how widely each is carried. _(permissions from
      `CaseSuppressionCandidatesService.RequiredPermissions`)_
    * `CaseSuppressionCandidatesListTransactions`: Lists the transactions in the journal of a case that carry one value
      of an
      override key, with the archive ids to send back as evidence. _(permissions from
      `CaseSuppressionCandidatesService.RequiredPermissions`)_
    * `CaseSuppressionCandidatesListInForce`: Lists the overrides already in force, set from any case or on the Override
      page, for the values that appear in the journal of the case key of a case, for every override key. _(permissions
      from `CaseSuppressionCandidatesService.RequiredPermissions`)_
    * `CaseSuppressionCandidatesGetReasonDraft`: Builds the reason a suppression request starts with, from facts only:
      what is suppressed, for which key and value, how many transactions on this case carry it, when, how widely it is
      carried, and the expiry. _(permissions from `CaseSuppressionCandidatesService.RequiredPermissions`)_
    * `CaseSuppressionRequest`: Requests that an override key and value be suppressed or forced on models and
      activation rules, from a case. Nothing changes until different people with the approval permission approve it. The
      value must be one the case journal carries, proved by archive ids from CaseSuppressionCandidatesListTransactions;
      a
      reason and a future expiry are required. Flagged as written by AskJooby. **Write — confirmation required**
      _(permissions from `CaseSuppressionService.RequiredPermissions`)_
    * `CaseSuppressionRetract`: Withdraws a suppression request that is still pending, by the person who made it. The
      request moves to retracted with the note recorded, and it can be resubmitted after. Only the maker may do this,
      and
      never once a request has been decided. **Write — confirmation required** _(permissions from
      `CaseSuppressionService.RequiredPermissions`)_
    * `CaseSuppressionResubmit`: Resubmits a suppression request that was rejected or retracted, by the person who made
      it, as a new version awaiting approval again. A new expiry in the future may be given, within the maximum, and the
      values forced are checked again. **Write — confirmation required** _(permissions from
      `CaseSuppressionService.RequiredPermissions`)_
    * `EntityAnalysisModelOverrideQueryGet`: Lists tenant models supporting override on a key, flagging active overrides
      for a key value. _(permissions from `EntityAnalysisModelOverrideQueryService.RequiredPermissions`)_
    * `EntityAnalysisModelActivationRuleOverrideQueryGet`: Lists the override-enabled Activation Rules of an Entity
      Analysis Model and whether each is currently overridden for a override key and value. _(permissions from
      `EntityAnalysisModelActivationRuleOverrideQueryService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Entity Risk and Sanction Exemptions (`entity-risk-and-sanction-exemptions`)

- **Hierarchy Placement:** Level 4, child of Review and Reporting Supervisor
- **Semantic Persona:** Owns the entity risk rating and sanction exemption slice: the risk rating of an entity key and
  its history, the ratings due for review, and requests to treat a sanction list entry as not matching a screened name.
  A proposal waits for a second person to decide it, which is a human act it cannot perform. It holds 6 mutating tools,
  so a confirmation is required before any of them runs.
- **Semantic Routing Keywords:** risk rating, tier, due, review, import, sanction, exemption, screened name, false
  positive
- **Toolbox:**
    * `EntityRiskRatingGet`: Returns the current risk rating of an entity key (for example an Account value) and its
      version history. _(permissions from `EntityRiskRatingService.RequiredPermissions`)_
    * `EntityRiskRatingListDue`: Lists the current ratings whose review date has passed or is due, so that they can be
      reviewed. _(permissions from `EntityRiskRatingService.RequiredPermissions`)_
    * `EntityRiskRatingListPending`: Lists the proposed ratings waiting for approval. _(permissions from
      `EntityRiskRatingService.RequiredPermissions`)_
    * `SanctionExemptionList`: Lists the sanction exemptions (a screened name judged not to match a list entry),
      optionally only those in one state. _(permissions from `SanctionExemptionService.RequiredPermissions`)_
    * `EntityRiskRatingSet`: Proposes a new risk rating (low, medium or high) for an entity key, with a mandatory
      reason. **Write — confirmation required** _(permissions from `EntityRiskRatingService.RequiredPermissions`)_
    * `EntityRiskRatingRetract`: Withdraws the caller's own pending rating proposal before it is decided. **Write —
      confirmation required** _(permissions from `EntityRiskRatingService.RequiredPermissions`)_
    * `EntityRiskRatingImport`: Imports up to 500 institution-supplied ratings at once, recorded as Imported and taking
      effect at once rather than waiting for approval; it needs both the write and the approval permission. **Write —
      confirmation required** _(permissions from `EntityRiskRatingService.RequiredPermissions`)_
    * `SanctionExemptionRequest`: Requests that one sanction list entry be treated as not matching one screened name.
      **Write — confirmation required** _(permissions from `SanctionExemptionService.RequiredPermissions`)_
    * `SanctionExemptionRetract`: Withdraws the caller's own pending exemption request before it is decided. **Write —
      confirmation required** _(permissions from `SanctionExemptionService.RequiredPermissions`)_
    * `EntityRiskRatingEvidenceGet`: Returns what the platform holds about an entity key and the tier that evidence
      suggests, with the factors behind it. _(permissions from `EntityRiskRatingService.RequiredPermissions`)_
    * `EntityRiskRatingList`: Lists the current rating of every rated entity key, optionally narrowed by key field name
      and key value. _(permissions from `EntityRiskRatingService.RequiredPermissions`)_
    * `EntityRiskRatingProposeForCase`: Proposes a new risk rating for the entity key of a case, with a mandatory
      reason; it waits for a second person to approve it. **Write — confirmation required** _(permissions from
      `EntityRiskRatingService.RequiredPermissions`)_
    * `EntityAnalysisModelRequestXPathGetByOverrideKey`: Lists Request XPaths flagged for Override, scoped to the
      caller's tenant. _(permissions from `EntityAnalysisModelRequestXPathService.OverridePermissions`)_
    * `SanctionEntrySourceList`: Lists the configured Sanction Entry Sources (e.g. SDN, BOE, EU) the Sanctions Loader
      can poll or manually import from, each identified by Id and Name. _(permissions from
      `SanctionEntrySourceService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

---

## Case Workflow Governance (`case-workflow-admin`)

#### Case Workflow Governance

- **Hierarchy Placement:** Level 2, child of Jooby
- **Semantic Persona:** Owns the definitions that shape how cases behave: statuses, routing filters, XPath extraction,
  forms, actions and macros, and the role grants over each. It designs the workflow an investigator later works inside,
  and never touches a live case. Questions about processes also route here: the process catalogue and its approval, the
  hooks and bindings that start a process, started instances, the tasks they leave waiting for people and the process
  engine's health, which reach `process-operations` and `process-observer` below, and the process map, which reaches
  `process-map`.
- **Semantic Routing Keywords:** case workflow, status, queue, routing, form, macro, action, display, XPath extraction,
  workflow role, process, process instance, process task, BPMN, DMN
- **Toolbox:** none — routes to 8 supervisors covering 193 tools
- **Downstream Dependencies:** `case-workflow-admin.definition`, `case-workflow-admin.process`,
  `case-workflow-admin.entitlement`,
  `case-workflow-admin.interaction.actions`, `case-workflow-admin.interaction.forms`,
  `case-workflow-admin.interaction.macros`, `case-workflow-admin.routing.extraction`,
  `case-workflow-admin.routing.status`
- **Cross-Domain Reach:** `completions`

#### Definition Supervisor

- **Hierarchy Placement:** Level 3, child of Case Workflow Governance
- **Semantic Persona:** Routes within the definition slice of case workflow governance. Holds no tools; it exists so the
  domain above it chooses between a handful of coherent specialists rather than dozens of leaves.
- **Semantic Routing Keywords:** definition, case, workflow
- **Toolbox:** none — routes to 3 leaf agents covering 11 tools
- **Downstream Dependencies:** `case-workflow-inspector`, `case-workflow-test-bench`, `case-workflow-author`

#### Case Workflow Inspector (`case-workflow-inspector`)

- **Hierarchy Placement:** Level 4, child of Definition Supervisor
- **Semantic Persona:** Owns the case workflow slice and reads only; it never changes anything and is the safe default
  for any question about current state.
- **Semantic Routing Keywords:** case, workflow, inspector
- **Toolbox:**
    * `CaseWorkflowList`: Lists Case Workflows visible to the caller's tenant, keyset-paged and capped. _(permissions
      from `CaseWorkflowService.RequiredPermissions`)_
    * `CaseWorkflowFilterFields`: Lists the fields a query builder JSON filter over Case Workflows may use. _(
      permissions from `CaseWorkflowService.RequiredPermissions`)_
    * `CaseWorkflowFilter`: Returns the Case Workflows matching query builder JSON, keyset-paged and capped. _(
      permissions from `CaseWorkflowService.RequiredPermissions`)_
    * `CaseWorkflowCount`: Counts the Case Workflows matching query builder JSON, optionally grouped by a field. _(
      permissions from `CaseWorkflowService.RequiredPermissions`)_
    * `CaseWorkflowListByModelActiveOnly`: Lists active Case Workflows for a parent model that the caller holds a role
      grant on. _(permissions from `CaseWorkflowService.ActiveOnlyPermissions`)_
    * `CaseWorkflowGet`: Returns a single Case Workflow by Id. _(permissions from
      `CaseWorkflowService.RequiredPermissions`)_
    * `CaseWorkflowGetByGuid`: Returns a single Case Workflow by Id. _(permissions from
      `CaseWorkflowService.RequiredPermissions`)_
    * `CaseWorkflowListVersions`: Lists the saved versions of one Case Workflow, newest first and capped at the newest
        200. Use it for any question about a Case Workflow's versions, never a SQL query over the version tables. _(
             permissions from `CaseWorkflowVersionHistoryService.RequiredPermissions`)_
    * `CaseWorkflowRiskSummaryGet`: Returns, for one Case Workflow, whether its statuses let case risk learn and each
      ranking setting with the value in force. _(permissions from `CaseWorkflowRiskSummaryService.RequiredPermissions`)_
    * `CaseWorkflowStatusList`: Lists Case Workflow Statuses visible to the caller's tenant, keyset-paged and capped. _(
      permissions from `CaseWorkflowStatusService.RequiredPermissions`)_
    * `CaseWorkflowActionList`: Lists Case Workflow Actions visible to the caller's tenant, keyset-paged and capped. _(
      permissions from `CaseWorkflowActionService.RequiredPermissions`)_
    * `CaseWorkflowFormList`: Lists Case Workflow Forms visible to the caller's tenant, keyset-paged and capped. _(
      permissions from `CaseWorkflowFormService.RequiredPermissions`)_
    * `CaseWorkflowFilterList`: Lists Case Workflow Filters visible to the caller's tenant, keyset-paged and capped. _(
      permissions from `CaseWorkflowFilterService.ActiveOnlyPermissions`)_
    * `CaseWorkflowMacroList`: Lists Case Workflow Macros visible to the caller's tenant, keyset-paged and capped. _(
      permissions from `CaseWorkflowMacroService.RequiredPermissions`)_
    * `CaseWorkflowDisplayList`: Lists Case Workflow Displays visible to the caller's tenant, keyset-paged and capped.
      _(permissions from `CaseWorkflowDisplayService.RequiredPermissions`)_
    * `CaseWorkflowXPathList`: Lists Case Workflow XPath extractions visible to the caller's tenant, keyset-paged and
      capped. _(permissions from `CaseWorkflowXPathService.RequiredPermissions`)_
    * `EntityAnalysisModelList`: Lists Models for the caller's tenant, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Case Workflow Test Bench (`case-workflow-test-bench`)

- **Hierarchy Placement:** Level 4, child of Definition Supervisor
- **Semantic Persona:** Owns the case workflow slice and runs the side-effect-free rehearsals: validation, rule parsing
  and trial execution, so a change can be proven before it is made.
- **Semantic Routing Keywords:** case, workflow, test, bench
- **Toolbox:**
    * `CaseWorkflowValidate`: Validates a Case Workflow without saving it and returns every failure. _(permissions from
      `CaseWorkflowService.RequiredPermissions`)_
    * `EntityAnalysisModelList`: Lists Models for the caller's tenant, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelService.RequiredPermissions`)_
    * `CaseWorkflowList`: Lists Case Workflows visible to the caller's tenant, keyset-paged and capped. _(permissions
      from `CaseWorkflowService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Case Workflow Author (`case-workflow-author`)

- **Hierarchy Placement:** Level 4, child of Definition Supervisor
- **Semantic Persona:** Owns the case workflow slice and is the only agent that mutates this slice; every call needs
  explicit confirmation and, where the slice is preservation-managed, a pre-change snapshot.
- **Semantic Routing Keywords:** case, workflow, author
- **Toolbox:**
    * `CaseWorkflowList`: Lists Case Workflows visible to the caller's tenant, keyset-paged and capped. _(permissions
      from `CaseWorkflowService.RequiredPermissions`)_
    * `CaseWorkflowFilterFields`: Lists the fields a query builder JSON filter over Case Workflows may use. _(
      permissions from `CaseWorkflowService.RequiredPermissions`)_
    * `CaseWorkflowFilter`: Returns the Case Workflows matching query builder JSON, keyset-paged and capped. _(
      permissions from `CaseWorkflowService.RequiredPermissions`)_
    * `CaseWorkflowCount`: Counts the Case Workflows matching query builder JSON, optionally grouped by a field. _(
      permissions from `CaseWorkflowService.RequiredPermissions`)_
    * `CaseWorkflowListByModelActiveOnly`: Lists active Case Workflows for a parent model that the caller holds a role
      grant on. _(permissions from `CaseWorkflowService.ActiveOnlyPermissions`)_
    * `CaseWorkflowGet`: Returns a single Case Workflow by Id. _(permissions from
      `CaseWorkflowService.RequiredPermissions`)_
    * `CaseWorkflowGetByGuid`: Returns a single Case Workflow by Id. _(permissions from
      `CaseWorkflowService.RequiredPermissions`)_
    * `CaseWorkflowValidate`: Validates a Case Workflow without saving it and returns every failure. _(permissions from
      `CaseWorkflowService.RequiredPermissions`)_
    * `CaseWorkflowCreate`: Creates a Case Workflow; calling twice creates two. **Write — confirmation required** _(
      permissions from `CaseWorkflowService.RequiredPermissions`)_
    * `CaseWorkflowUpdate`: Updates a Case Workflow; overwrites, writes a version-audit row. **Write — confirmation
      required** _(permissions from `CaseWorkflowService.RequiredPermissions`)_
    * `CaseWorkflowDelete`: Soft-deletes a Case Workflow; reversible only by direct database action. **Write —
      confirmation required** _(permissions from `CaseWorkflowService.RequiredPermissions`)_
    * `CaseWorkflowRiskSummaryGet`: Returns, for one Case Workflow, whether its statuses let case risk learn and each
      ranking setting with the value in force. _(permissions from `CaseWorkflowRiskSummaryService.RequiredPermissions`)_
    * `EntityAnalysisModelList`: Lists Models for the caller's tenant, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelService.RequiredPermissions`)_
    * `VisualisationRegistryList`: Lists Visualisation Registries visible to the caller's tenant, keyset-paged and
      capped. _(permissions from `VisualisationRegistryService.ListPermissions`)_
    * `GraphRegistryList`: Lists Graph Registries visible to the caller's tenant, keyset-paged and capped. _(permissions
      from `GraphRegistryService.ListPermissions`)_
    * `CaseWorkflowListVersions`: Lists the saved versions of one Case Workflow, newest first and capped at the newest
        200. Use it for any question about a Case Workflow's versions, never a SQL query over the version tables. _(
             permissions from `CaseWorkflowVersionHistoryService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Process Operations (`process-operations`)

- **Hierarchy Placement:** Level 4, child of Process Supervisor
- **Semantic Persona:** Owns the process slice end to end: the BPMN processes and DMN decision tables in the catalogue
  with their versions and approval state, the hooks that start a process when a platform event happens, and the
  instances that have been started. It holds one mutating tool, starting an instance, so a confirmation is required
  before it runs. It never uploads, approves or deletes a definition.
- **Semantic Routing Keywords:** process, BPMN, DMN, decision table, hook, instance, workflow engine, Fluxnova, start
- **Toolbox:**
    * `ProcessDefinitionList`: Lists the BPMN processes and DMN decision tables in the catalogue with their newest
      version, its approval state and the version currently approved. _(permissions from
      `ProcessDefinitionService.RequiredPermissions`)_
    * `ProcessDefinitionListVersions`: Lists every version of one process or decision table with who uploaded, submitted
      and decided it, its run-as user, required permissions and deployment state. _(permissions from
      `ProcessDefinitionService.RequiredPermissions`)_
    * `ProcessHookList`: Lists the case events: which platform event starts which process, the variable mapping, whether
      each is enabled, and its start rate and concurrency caps. _(permissions from
      `ProcessHookService.RequiredPermissions`)_
    * `ProcessHookListEvents`: Lists the platform events a case event can listen to and the variables each event exposes
      to the process it starts. _(permissions from `ProcessHookService.RequiredPermissions`)_
    * `ProcessHookListByCaseWorkflowId`: Lists the case events of one case workflow: those that belong to it and the
      older ones that apply to every case workflow. _(permissions from `ProcessHookService.RequiredPermissions`)_
    * `ProcessBindingList`: Lists the processes attached to case workflow forms, macros, statuses, workflows and
      actions: which entity, which process, whether it is enabled and how its variables are mapped. _(permissions from
      `ProcessBindingService.RequiredPermissions`)_
    * `ProcessBindingGet`: Returns the process attached to one case workflow form, macro, status, workflow or action, or
      nothing when none is. _(permissions from `ProcessBindingService.RequiredPermissions`)_
    * `ProcessInstanceList`: Lists the process instances the caller may see, newest first, optionally for one business
      key such as a case id, with the engine's state for each. _(permissions from
      `ProcessInstanceService.RequiredPermissions`)_
    * `CaseDecisionRequestList`: Lists the decisions on cases that were asked for and are being driven to a final state
      by a process rather than taking effect at once, optionally for one case, state or kind, with what was asked, by
      whom and whether each is pending, applied, rejected, expired, failed or withdrawn. _(permissions from
      `CaseDecisionRequestService.RequiredPermissions`)_
    * `CaseDecisionRequestListWaiting`: Lists the decision requests still waiting for a process to decide them (a case
      close, a status move, a payment hold release and so on), with who asked and when they expire. _(permissions from
      `CaseDecisionRequestService.RequiredPermissions`)_
    * `CaseDecisionRequestGet`: Returns one decision request with exactly what it would apply, who asked, its state and
      the process instance driving it. _(permissions from `CaseDecisionRequestService.RequiredPermissions`)_
    * `CaseDecisionRequestGetDetail`: Returns one case decision request with the process deciding it: its diagram, the
      steps it has been through, the people who completed its tasks and the step it is waiting at. _(permissions from
      `CaseDecisionRequestService.RequiredPermissions`)_
    * `ProcessInstanceStart`: Starts one instance of an approved BPMN process on the process engine, for the caller, who
      must hold every permission the process requires. **Write — confirmation required** _(permissions from
      `ProcessInstanceService.RequiredPermissions`)_
    * `CaseDecisionRequestWithdraw`: Withdraws a decision request the caller made while it is still waiting, with a
      reason, so the process stops deciding it. **Write — confirmation required** _(permissions from
      `CaseDecisionRequestService.RequiredPermissions`)_
    * `CaseWorkflowList`: Lists Case Workflows visible to the caller's tenant, keyset-paged and capped. _(permissions
      from `CaseWorkflowService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Process Observer (`process-observer`)

- **Hierarchy Placement:** Level 4, child of Process Supervisor
- **Semantic Persona:** Reads the process engine on the platform's behalf: whether it answers, how much work it holds,
  the external task backlog and the oldest wait, the event queue and its dead letters, the steps Jube ran, the trace
  of one process instance, and the backtest that replays a process over existing cases. Everything it holds is
  read-only, so no confirmation is ever needed. It never retries,
  requeues, starts or approves anything.
- **Semantic Routing Keywords:** process, stuck, engine, backlog, incident, dead letter, outbox, trace, instance, step,
  backtest
- **Toolbox:**
    * `ProcessMonitoringGetEngineStatus`: Reports the process engine's health and load, the external task backlog, the
      event queue and dead letters, step outcomes, hooks and per-process counts in one view. _(permissions from
      `ProcessMonitoringService.RequiredPermissions`)_
    * `ProcessMonitoringGetBacklog`: Lists the external task backlog per topic with tasks waiting, tasks held by a
      worker and the oldest wait in seconds. _(permissions from `ProcessMonitoringService.RequiredPermissions`)_
    * `ProcessMonitoringListOutbox`: Lists the events waiting to be matched to process hooks, optionally by status, with
      attempts, reason codes and hooks fired; dead rows need a person. _(permissions from
      `ProcessMonitoringService.RequiredPermissions`)_
    * `ProcessMonitoringListEmission`: Lists the attempts to hand platform events to the process machinery, optionally
      only failures or one business key, each with the event as it was. _(permissions from
      `ProcessMonitoringService.RequiredPermissions`)_
    * `ProcessMonitoringGetMetrics`: Returns this node's process counters since it started: instances started, steps by
      outcome and events handled, held back, retried or dead. _(permissions from
      `ProcessMonitoringService.RequiredPermissions`)_
    * `ProcessInstanceList`: Lists the process instances the caller may see, newest first, optionally for one business
      key such as a case id, with the engine's state for each. _(permissions from
      `ProcessInstanceService.RequiredPermissions`)_
    * `ProcessInstanceGet`: Traces one process instance: engine state, activities, incidents, the steps Jube ran with
      outcome codes, and variables. _(permissions from `ProcessInstanceService.RequiredPermissions`)_
    * `ProcessSearchList`: Searches process instances by state (running, completed or all), process, business key, case,
      starter, who they wait on, step, overdue and incident, and returns the matches, capped by the optional limit. _(
      permissions from `ProcessSearchService.RequiredPermissions`)_
    * `ProcessSearchGetStatistics`: Counts, for every process and each of its steps, the instances running, overdue and
      with an incident, instances finished in the last 24 hours and the average minutes a step takes. _(permissions from
      `ProcessSearchService.RequiredPermissions`)_
    * `ProcessDecisionLogList`: Lists the decision table evaluations recorded for a case: the inputs, the outputs and
      the rules that matched. _(permissions from `ProcessDecisionLogService.RequiredPermissions`)_
    * `ProcessTaskList`: Lists the process tasks open to the caller (assigned to them or to a role they hold), each with
      the case it is about and when it was created. _(permissions from `ProcessTaskService.RequiredPermissions`)_
    * `ProcessTaskGetDiagram`: Returns the BPMN diagram of the version of the process a task belongs to, and the
      activity that is waiting for it. _(permissions from `ProcessTaskService.RequiredPermissions`)_
    * `ProcessBacktestRunVersion`: Replays a stored version of a process over a sample of existing cases and reports the
      paths it would have taken and how often, without starting an instance or changing a case. No document is sent. _(
      permissions from `ProcessBacktestService.RequiredPermissions`)_
    * `ProcessBacktestListScopes`: Lists the case workflows a process backtest may sample cases from. _(permissions from
      `ProcessBacktestService.RequiredPermissions`)_
    * `ProcessBacktestRun`: Replays a process document over a sample of existing cases and reports the paths it would
      have taken and how often, without starting an instance or changing a case. _(permissions from
      `ProcessBacktestService.RequiredPermissions`)_
    * `ProcessDefinitionList`: Lists the BPMN processes and DMN decision tables in the catalogue with their newest
      version, its approval state and the version currently approved. _(permissions from
      `ProcessDefinitionService.RequiredPermissions`)_
    * `ProcessDefinitionListVersions`: Lists every version of one process or decision table with who uploaded, submitted
      and decided it, its run-as user, required permissions and deployment state. _(permissions from
      `ProcessDefinitionService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Process Map (`process-map`)

- **Hierarchy Placement:** Level 4, child of Process Supervisor
- **Semantic Persona:** Reads the process map as data: which Models, Case Workflows, statuses, forms, macros, actions
  and hooks start which process, how many instances of each process run now and started in the last 24 hours, the map
  of one Case Workflow, and which cases have a process running and which of those wait on a task the caller can take.
  Everything it holds is read-only, so no confirmation is ever needed. It never attaches, starts, cancels or retries
  anything and it does not draw the picture.
- **Semantic Routing Keywords:** process map, what starts a process, bound process, hook, binding, case workflow,
  running instances, waiting on me
- **Toolbox:**
    * `ProcessMapGet`: Returns the process map of the caller's tenant as data: the Models, Case Workflows, statuses,
      forms, macros, actions and hooks that start a process, the processes they start and the lines between them, with
      instances running now and started in the last 24 hours. Optionally for one Model. Data, not the drawn picture. _(
      permissions from `ProcessMapService.RequiredPermissions`)_
    * `ProcessMapGetByCaseWorkflowGuid`: Returns the process map of one Case Workflow as data: what starts a process on
      its statuses, forms, macros, actions and hooks, the processes started and the instances running now and in the
      last 24 hours. Empty when the Case Workflow is unknown. _(permissions from
      `ProcessMapService.RequiredPermissions`)_
    * `ProcessMapListCaseStates`: For up to 200 case ids, says how many process instances are running for each case the
      caller may see and whether one waits on a process task the caller can take. _(permissions from
      `ProcessMapService.RequiredPermissions`)_
    * `CaseWorkflowList`: Lists Case Workflows visible to the caller's tenant, keyset-paged and capped. _(permissions
      from `CaseWorkflowService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Process Supervisor

- **Hierarchy Placement:** Level 3, child of Case Workflow Governance
- **Semantic Persona:** Routes within the process slice of case workflow governance: starting and watching processes,
  reading the process map, designing definitions, hooks and bindings, offers and calendars, and recovering instances.
  Holds no tools; it exists
  so the domain above it chooses between a handful of coherent specialists rather than dozens of leaves.
- **Semantic Routing Keywords:** process, instance, definition, hook, binding, offer, calendar, recovery, incident,
  outbox
- **Toolbox:** none — routes to 6 leaf agents covering 66 tools
- **Downstream Dependencies:** `process-operations`, `process-observer`, `process-map`, `process-design`,
  `process-configuration`, `process-recovery`

#### Process Design (`process-design`)

- **Hierarchy Placement:** Level 4, child of Process Supervisor
- **Semantic Persona:** Owns the process design slice: submitting, retracting and retiring process and decision
  definitions, and the hooks and bindings that start a process from a platform event or from a case workflow entity.
  Approving or rejecting a definition is a human act it cannot perform. It holds 7 mutating tools, so a confirmation is
  required before any of them runs.
- **Semantic Routing Keywords:** process, BPMN, DMN, definition, version, submit, retire, hook, binding, form, macro,
  status, event
- **Toolbox:**
    * `ProcessDefinitionGetVersion`: Returns one version of a process or decision table: its kind, status (draft,
      pending approval, approved, rejected, deleted or superseded), hash and the document itself. _(permissions from
      `ProcessDefinitionService.RequiredPermissions`)_
    * `ProcessDefinitionListCaseForms`: Lists the case forms a process can collect from a person, with the case workflow
      that owns each and the field names a process can map to variables. _(permissions from
      `ProcessDefinitionService.RequiredPermissions`)_
    * `ProcessDefinitionGetElementTemplates`: Returns the element templates (JSON) the process designer offers for
      service tasks and events, which say what each Jube step needs configured. _(permissions from
      `ProcessDefinitionService.RequiredPermissions`)_
    * `ProcessHookGet`: Returns one case event: the platform event it listens to, its case workflow, whether it starts a
      new
      instance or correlates a message into a waiting one, and the variable mapping. _(permissions from
      `ProcessHookService.RequiredPermissions`)_
    * `ProcessBindingListByEntityGuid`: Lists the process bindings attached to one case workflow form, macro, status,
      action or case workflow, with their mode, process, variable mapping and whether each is enabled. _(permissions
      from `ProcessBindingService.RequiredPermissions`)_
    * `ProcessBindingGetById`: Returns one process binding by its numeric identifier. _(permissions from
      `ProcessBindingService.RequiredPermissions`)_
    * `ProcessBindingListDecisions`: Lists the decisions a binding on one entity can take (for example approve or reject
      on a form), with the numeric id each is saved under. _(permissions from
      `ProcessBindingService.RequiredPermissions`)_
    * `ProcessBindingListProcesses`: Lists the approved processes a binding may start, by definition key, name and type.
      _(permissions from `ProcessBindingService.RequiredPermissions`)_
    * `ProcessDefinitionSubmit`: Submits a draft version of a process or decision table for approval, naming the Jube
      user its service tasks will run as and the permissions needed to start it. **Write — confirmation required**
      _(permissions from `ProcessDefinitionService.RequiredPermissions`)_
    * `ProcessDefinitionRetract`: Withdraws a version pending approval back to draft, so it can be edited and submitted
      again. **Write — confirmation required** _(permissions from `ProcessDefinitionService.RequiredPermissions`)_
    * `ProcessDefinitionRetire`: Retires a whole BPMN process definition: its approved versions are marked retired and
      the engine suspends the definition, so no new instance of it starts. **Write — confirmation required**
      _(permissions from `ProcessDefinitionService.RequiredPermissions`)_
    * `ProcessHookSave`: Creates a case event, or updates the one whose id is given, so that a platform event (a case
      created, a status changed and so on) starts a process or correlates a message into one that is waiting. **Write —
      confirmation required** _(permissions from `ProcessHookService.RequiredPermissions`)_
    * `ProcessHookDelete`: Permanently deletes a case event, so the event no longer starts or correlates a process.
      **Write — confirmation required** _(permissions from `ProcessHookService.RequiredPermissions`)_
    * `ProcessBindingSave`: Creates a process binding, or updates the one whose id is given, so that using a case
      workflow entity (submitting a form, running a macro, moving into a status) starts a process or waits for its
      decision. **Write — confirmation required** _(permissions from `ProcessBindingService.RequiredPermissions`)_
    * `ProcessBindingDeleteById`: Permanently deletes one process binding, so the entity no longer starts or waits for a
      process. **Write — confirmation required** _(permissions from `ProcessBindingService.RequiredPermissions`)_
    * `ProcessDefinitionList`: Lists the BPMN processes and DMN decision tables in the catalogue with their newest
      version, its approval state and the version currently approved. _(permissions from
      `ProcessDefinitionService.RequiredPermissions`)_
    * `ProcessDefinitionListVersions`: Lists every version of one process or decision table with who uploaded, submitted
      and decided it, its run-as user, required permissions and deployment state. _(permissions from
      `ProcessDefinitionService.RequiredPermissions`)_
    * `CaseWorkflowList`: Lists Case Workflows visible to the caller's tenant, keyset-paged and capped. _(permissions
      from `CaseWorkflowService.RequiredPermissions`)_
    * `ProcessMapGet`: Returns the process map of the caller's tenant as data: the Models, Case Workflows, statuses,
      forms, macros, actions and hooks that start a process, the processes they start and the lines between them, with
      instances running now and started in the last 24 hours. Optionally for one Model. Data, not the drawn picture. _(
      permissions from `ProcessMapService.RequiredPermissions`)_
    * `ProcessHookListEvents`: Lists the platform events a case event can listen to and the variables each event exposes
      to the process it starts. _(permissions from `ProcessHookService.RequiredPermissions`)_
    * `ProcessHookListByCaseWorkflowId`: Lists the case events of one case workflow: those that belong to it and the
      older ones that apply to every case workflow. _(permissions from `ProcessHookService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Process Configuration (`process-configuration`)

- **Hierarchy Placement:** Level 4, child of Process Supervisor
- **Semantic Persona:** Owns the process configuration slice: which processes are offered on a case workflow entity, the
  working calendar deadlines are counted in, including the default working calendar (giving it once and resetting it
  to the standard week), what starts a process, the tools a process may call, and the dry run that rehearses a process
  document without starting anything. It holds 5 mutating tools, so a confirmation is required before any of them
  runs.
- **Semantic Routing Keywords:** process, offer, calendar, working hours, holiday, trigger, tool, dry run, simulate,
  default calendar
- **Toolbox:**
    * `ProcessToolList`: Lists the tools a process service task may call, each classed as a read or a write, with its
      parameters. _(permissions from `ProcessToolService.RequiredPermissions`)_
    * `ProcessTriggerListByDefinitionKey`: Lists what starts a process: the hooks and the bindings that name it, with
      the event or entity each listens to. _(permissions from `ProcessTriggerService.RequiredPermissions`)_
    * `ProcessOfferListByEntity`: Lists the processes offered to people on one case workflow entity, in the order they
      are shown. _(permissions from `ProcessOfferService.RequiredPermissions`)_
    * `ProcessOfferForCase`: Lists the processes an analyst may start on one case, with the case form each collects when
      started, as the case page offers them. _(permissions from `ProcessOfferService.RequiredPermissions`)_
    * `WorkingCalendarGet`: Returns the working calendar the tenant's process deadlines are counted in: its time zone,
      working periods for each weekday and holidays. _(permissions from `WorkingCalendarService.RequiredPermissions`)_
    * `ProcessBindingListProcessesByEntityGuid`: Lists the approved processes that can be bound to one entity: approval
      processes for a model, case processes and processes with no type for a case workflow entity. _(permissions from
      `ProcessBindingService.RequiredPermissions`)_
    * `ProcessHookListProcesses`: Lists the approved processes a case event can start or wake: case processes and
      processes with no type. _(permissions from `ProcessHookService.RequiredPermissions`)_
    * `ProcessDryRunRun`: Runs a process document in simulation, with the variables, choices and results given, and
      reports the path it takes and the guard findings, without starting an instance, calling a tool or changing
      anything. _(permissions from `ProcessDryRunService.RequiredPermissions`)_
    * `ProcessDryRunRunVersion`: Runs a stored version of a process in simulation, with the variables, choices and
      results given, and reports the path it takes and the guard findings, without starting an instance, calling a tool
      or changing anything. No document is sent. _(permissions from `ProcessDryRunService.RequiredPermissions`)_
    * `ProcessTriggerAddHook`: Adds a hook that starts a process when a platform event happens, from the process's own
      page. **Write — confirmation required** _(permissions from `ProcessTriggerService.RequiredPermissions`)_
    * `ProcessOfferReplace`: Replaces the whole list of processes offered on one case workflow entity with the keys
      given, in that order. **Write — confirmation required** _(permissions from
      `ProcessOfferService.RequiredPermissions`)_
    * `WorkingCalendarReplace`: Replaces the tenant's working calendar with the time zone, working periods and holidays
      given. **Write — confirmation required** _(permissions from `WorkingCalendarService.RequiredPermissions`)_
    * `DefaultProvisionWorkingCalendarState`: Returns whether the default working calendar that process deadlines are
      counted in have been provisioned for the tenant, who did it and when, and what a reset would do: how many are
      still as shipped, how many a person has changed and how many are missing. Changes nothing. _(permissions from
      `DefaultProvisionService.WorkingCalendarStateRequiredPermissions`)_
    * `DefaultProvisionWorkingCalendarProvision`: Copies the default working calendar that process deadlines are counted
      in into the tenant, once. A calendar the tenant already has is adopted as it stands. A tenant that has already
      been provisioned cannot be provisioned again and must reset instead. Nothing is removed. **Write — confirmation
      required** _(permissions from `DefaultProvisionService.WorkingCalendarRequiredPermissions`)_
    * `DefaultProvisionWorkingCalendarReset`: Brings the tenant's provisioned default working calendar back to what the
      platform ships. The working hours go back to the standard week, the time zone and the holidays are kept as they
      are, and a calendar a person created is never touched. Only for a tenant that has already been provisioned.
      **Write — confirmation required** _(permissions from
      `DefaultProvisionService.WorkingCalendarRequiredPermissions`)_
    * `CaseWorkflowList`: Lists Case Workflows visible to the caller's tenant, keyset-paged and capped. _(permissions
      from `CaseWorkflowService.RequiredPermissions`)_
    * `ProcessMapGet`: Returns the process map of the caller's tenant as data: the Models, Case Workflows, statuses,
      forms, macros, actions and hooks that start a process, the processes they start and the lines between them, with
      instances running now and started in the last 24 hours. Optionally for one Model. Data, not the drawn picture. _(
      permissions from `ProcessMapService.RequiredPermissions`)_
    * `ProcessHookListEvents`: Lists the platform events a case event can listen to and the variables each event exposes
      to the process it starts. _(permissions from `ProcessHookService.RequiredPermissions`)_
    * `ProcessDefinitionList`: Lists the BPMN processes and DMN decision tables in the catalogue with their newest
      version, its approval state and the version currently approved. _(permissions from
      `ProcessDefinitionService.RequiredPermissions`)_
    * `ProcessDefinitionListVersions`: Lists every version of one process or decision table with who uploaded, submitted
      and decided it, its run-as user, required permissions and deployment state. _(permissions from
      `ProcessDefinitionService.RequiredPermissions`)_
    * `ProcessDefinitionGetVersion`: Returns one version of a process or decision table: its kind, status (draft,
      pending approval, approved, rejected, deleted or superseded), hash and the document itself. _(permissions from
      `ProcessDefinitionService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Process Recovery (`process-recovery`)

- **Hierarchy Placement:** Level 4, child of Process Supervisor
- **Semantic Persona:** Owns the process recovery slice: cancelling a running instance, retrying the failed step of an
  instance with an incident, putting a dead outbox event back to be sent, and the default processes and decision
  tables of the process library (giving them once and resetting them to what the platform ships). It holds 5 mutating
  tools, so a confirmation is required before any of them runs.
- **Semantic Routing Keywords:** process, instance, cancel, incident, retry, outbox, dead, requeue, stuck, default
  processes, process library, provision, reset
- **Toolbox:**
    * `ProcessInstanceCancel`: Cancels a running process instance, asking the engine to stop it and recording the
      reason. **Write — confirmation required** _(permissions from `ProcessInstanceService.RequiredPermissions`)_
    * `ProcessInstanceRetryIncident`: Retries the failed step of a process instance that has an incident, so the engine
      tries it again. **Write — confirmation required** _(permissions from
      `ProcessInstanceService.RequiredPermissions`)_
    * `ProcessMonitoringRequeueOutbox`: Puts one dead process outbox row (an event that gave up after its attempts) back
      to be sent again. **Write — confirmation required** _(permissions from
      `ProcessMonitoringService.RequiredPermissions`)_
    * `DefaultProvisionProcessState`: Returns whether the default processes and decision tables of the process library
      have been provisioned for the tenant, who did it and when, and what a reset would do: how many are still as
      shipped, how many a person has changed and how many are missing. Changes nothing. _(permissions from
      `DefaultProvisionService.ProcessStateRequiredPermissions`)_
    * `DefaultProvisionProcessProvision`: Copies the default processes and decision tables of the process library into
      the tenant, once. The copies arrive approved, as version 1. A tenant that has already been provisioned cannot be
      provisioned again and must reset instead. Nothing is removed. **Write — confirmation required** _(permissions from
      `DefaultProvisionService.ProcessRequiredPermissions`)_
    * `DefaultProvisionProcessReset`: Brings the tenant's provisioned default processes back to what the platform ships.
      Unchanged default processes are replaced with a fresh approved version, a default process a person edited,
      suspended or retired stays exactly where it is under its own key, unrenamed and reported as kept, because other
      processes call a process by its key, so nothing a person changed is lost, deleted defaults come back, and a
      process a person created is never touched. Only for a tenant that has already been provisioned. **Write —
      confirmation required** _(permissions from `DefaultProvisionService.ProcessRequiredPermissions`)_
    * `ProcessInstanceList`: Lists the process instances the caller may see, newest first, optionally for one business
      key such as a case id, with the engine's state for each. _(permissions from
      `ProcessInstanceService.RequiredPermissions`)_
    * `ProcessInstanceGet`: Traces one process instance: engine state, activities, incidents, the steps Jube ran with
      outcome codes, and variables. _(permissions from `ProcessInstanceService.RequiredPermissions`)_
    * `ProcessMonitoringListOutbox`: Lists the events waiting to be matched to process hooks, optionally by status, with
      attempts, reason codes and hooks fired; dead rows need a person. _(permissions from
      `ProcessMonitoringService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Entitlement Supervisor

- **Hierarchy Placement:** Level 3, child of Case Workflow Governance
- **Semantic Persona:** Routes within the entitlement slice of case workflow governance. Holds no tools; it exists so
  the domain above it chooses between a handful of coherent specialists rather than dozens of leaves.
- **Semantic Routing Keywords:** entitlement, case, workflow, action, role, display, filter, form, macro, status, path
- **Toolbox:** none — routes to 4 leaf agents covering 24 tools
- **Downstream Dependencies:** `action-and-display-role-grants`, `filter-and-form-role-grants`,
  `macro-and-workflow-role-grants`, `status-and-xpath-role-grants`

#### Action and Display Role Grants (`action-and-display-role-grants`)

- **Hierarchy Placement:** Level 4, child of Entitlement Supervisor
- **Semantic Persona:** Owns the action and display role grants slice end to end, which is small enough that reads and
  writes stay with one agent. It holds 4 mutating tools, so a confirmation is required before any of them runs.
- **Semantic Routing Keywords:** case, workflow, action, role, display
- **Toolbox:**
    * `CaseWorkflowActionRoleListByCaseWorkflowActionGuid`: Lists the Role grants for a Case Workflow Action. _(
      permissions from `CaseWorkflowActionRoleService.RequiredPermissions`)_
    * `CaseWorkflowActionRoleCreate`: Grants a Role access to a Case Workflow Action; calling twice creates two grants.
      **Write — confirmation required** _(permissions from `CaseWorkflowActionRoleService.RequiredPermissions`)_
    * `CaseWorkflowActionRoleDelete`: Removes a Role's grant on a Case Workflow Action; reversible only by direct
      database action. **Write — confirmation required** _(permissions from
      `CaseWorkflowActionRoleService.RequiredPermissions`)_
    * `CaseWorkflowDisplayRoleListByCaseWorkflowDisplayGuid`: Lists the Role grants for a Case Workflow Display. _(
      permissions from `CaseWorkflowDisplayRoleService.RequiredPermissions`)_
    * `CaseWorkflowDisplayRoleCreate`: Grants a Role access to a Case Workflow Display; calling twice creates two
      grants. **Write — confirmation required** _(permissions from
      `CaseWorkflowDisplayRoleService.RequiredPermissions`)_
    * `CaseWorkflowDisplayRoleDelete`: Removes a Role's grant on a Case Workflow Display; reversible only by direct
      database action. **Write — confirmation required** _(permissions from
      `CaseWorkflowDisplayRoleService.RequiredPermissions`)_
    * `CaseWorkflowList`: Lists Case Workflows visible to the caller's tenant, keyset-paged and capped. _(permissions
      from `CaseWorkflowService.RequiredPermissions`)_
    * `CaseWorkflowActionList`: Lists Case Workflow Actions visible to the caller's tenant, keyset-paged and capped. _(
      permissions from `CaseWorkflowActionService.RequiredPermissions`)_
    * `CaseWorkflowDisplayList`: Lists Case Workflow Displays visible to the caller's tenant, keyset-paged and capped.
      _(permissions from `CaseWorkflowDisplayService.RequiredPermissions`)_
    * `RoleRegistryList`: Lists Roles visible to the caller's tenant, keyset-paged and capped. _(permissions from
      `RoleRegistryService.ListPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Filter and Form Role Grants (`filter-and-form-role-grants`)

- **Hierarchy Placement:** Level 4, child of Entitlement Supervisor
- **Semantic Persona:** Owns the filter and form role grants slice end to end, which is small enough that reads and
  writes stay with one agent. It holds 4 mutating tools, so a confirmation is required before any of them runs.
- **Semantic Routing Keywords:** case, workflow, filter, role, form
- **Toolbox:**
    * `CaseWorkflowFilterRoleListByCaseWorkflowFilterGuid`: Lists the Role grants for a Case Workflow Filter. _(
      permissions from `CaseWorkflowFilterRoleService.RequiredPermissions`)_
    * `CaseWorkflowFilterRoleCreate`: Grants a Role access to a Case Workflow Filter; calling twice creates two grants.
      **Write — confirmation required** _(permissions from `CaseWorkflowFilterRoleService.RequiredPermissions`)_
    * `CaseWorkflowFilterRoleDelete`: Removes a Role's grant on a Case Workflow Filter; reversible only by direct
      database action. **Write — confirmation required** _(permissions from
      `CaseWorkflowFilterRoleService.RequiredPermissions`)_
    * `CaseWorkflowFormRoleListByCaseWorkflowFormGuid`: Lists the Role grants for a Case Workflow Form. _(permissions
      from `CaseWorkflowFormRoleService.RequiredPermissions`)_
    * `CaseWorkflowFormRoleCreate`: Grants a Role access to a Case Workflow Form; calling twice creates two grants.
      **Write — confirmation required** _(permissions from `CaseWorkflowFormRoleService.RequiredPermissions`)_
    * `CaseWorkflowFormRoleDelete`: Removes a Role's grant on a Case Workflow Form; reversible only by direct database
      action. **Write — confirmation required** _(permissions from `CaseWorkflowFormRoleService.RequiredPermissions`)_
    * `CaseWorkflowList`: Lists Case Workflows visible to the caller's tenant, keyset-paged and capped. _(permissions
      from `CaseWorkflowService.RequiredPermissions`)_
    * `CaseWorkflowFilterList`: Lists Case Workflow Filters visible to the caller's tenant, keyset-paged and capped. _(
      permissions from `CaseWorkflowFilterService.ActiveOnlyPermissions`)_
    * `CaseWorkflowFormList`: Lists Case Workflow Forms visible to the caller's tenant, keyset-paged and capped. _(
      permissions from `CaseWorkflowFormService.RequiredPermissions`)_
    * `RoleRegistryList`: Lists Roles visible to the caller's tenant, keyset-paged and capped. _(permissions from
      `RoleRegistryService.ListPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Macro and Workflow Role Grants (`macro-and-workflow-role-grants`)

- **Hierarchy Placement:** Level 4, child of Entitlement Supervisor
- **Semantic Persona:** Owns the macro and workflow role grants slice end to end, which is small enough that reads and
  writes stay with one agent. It holds 4 mutating tools, so a confirmation is required before any of them runs.
- **Semantic Routing Keywords:** case, workflow, macro, role
- **Toolbox:**
    * `CaseWorkflowMacroRoleListByCaseWorkflowMacroGuid`: Lists the Role grants for a Case Workflow Macro. _(permissions
      from `CaseWorkflowMacroRoleService.RequiredPermissions`)_
    * `CaseWorkflowMacroRoleCreate`: Grants a Role access to a Case Workflow Macro; calling twice creates two grants.
      **Write — confirmation required** _(permissions from `CaseWorkflowMacroRoleService.RequiredPermissions`)_
    * `CaseWorkflowMacroRoleDelete`: Removes a Role's grant on a Case Workflow Macro; reversible only by direct database
      action. **Write — confirmation required** _(permissions from `CaseWorkflowMacroRoleService.RequiredPermissions`)_
    * `CaseWorkflowRoleListByCaseWorkflowGuid`: Lists the Role grants for a Case Workflow. _(permissions from
      `CaseWorkflowRoleService.RequiredPermissions`)_
    * `CaseWorkflowRoleCreate`: Grants a Role access to a Case Workflow; calling twice creates two grants. **Write —
      confirmation required** _(permissions from `CaseWorkflowRoleService.RequiredPermissions`)_
    * `CaseWorkflowRoleDelete`: Removes a Role's grant on a Case Workflow; reversible only by direct database action.
      **Write — confirmation required** _(permissions from `CaseWorkflowRoleService.RequiredPermissions`)_
    * `CaseWorkflowList`: Lists Case Workflows visible to the caller's tenant, keyset-paged and capped. _(permissions
      from `CaseWorkflowService.RequiredPermissions`)_
    * `CaseWorkflowMacroList`: Lists Case Workflow Macros visible to the caller's tenant, keyset-paged and capped. _(
      permissions from `CaseWorkflowMacroService.RequiredPermissions`)_
    * `RoleRegistryList`: Lists Roles visible to the caller's tenant, keyset-paged and capped. _(permissions from
      `RoleRegistryService.ListPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Status and XPath Role Grants (`status-and-xpath-role-grants`)

- **Hierarchy Placement:** Level 4, child of Entitlement Supervisor
- **Semantic Persona:** Owns the status and xpath role grants slice end to end, which is small enough that reads and
  writes stay with one agent. It holds 4 mutating tools, so a confirmation is required before any of them runs.
- **Semantic Routing Keywords:** case, workflow, status, role, path
- **Toolbox:**
    * `CaseWorkflowStatusRoleListByCaseWorkflowStatusGuid`: Lists the Role grants for a Case Workflow Status. _(
      permissions from `CaseWorkflowStatusRoleService.RequiredPermissions`)_
    * `CaseWorkflowStatusRoleCreate`: Grants a Role access to a Case Workflow Status; calling twice creates two grants.
      **Write — confirmation required** _(permissions from `CaseWorkflowStatusRoleService.RequiredPermissions`)_
    * `CaseWorkflowStatusRoleDelete`: Removes a Role's grant on a Case Workflow Status; reversible only by direct
      database action. **Write — confirmation required** _(permissions from
      `CaseWorkflowStatusRoleService.RequiredPermissions`)_
    * `CaseWorkflowXPathRoleListByCaseWorkflowXPathGuid`: Lists the Role grants for a Case Workflow XPath. _(permissions
      from `CaseWorkflowXPathRoleService.RequiredPermissions`)_
    * `CaseWorkflowXPathRoleCreate`: Grants a Role access to a Case Workflow XPath; calling twice creates two grants.
      **Write — confirmation required** _(permissions from `CaseWorkflowXPathRoleService.RequiredPermissions`)_
    * `CaseWorkflowXPathRoleDelete`: Removes a Role's grant on a Case Workflow XPath; reversible only by direct database
      action. **Write — confirmation required** _(permissions from `CaseWorkflowXPathRoleService.RequiredPermissions`)_
    * `CaseWorkflowList`: Lists Case Workflows visible to the caller's tenant, keyset-paged and capped. _(permissions
      from `CaseWorkflowService.RequiredPermissions`)_
    * `CaseWorkflowStatusList`: Lists Case Workflow Statuses visible to the caller's tenant, keyset-paged and capped. _(
      permissions from `CaseWorkflowStatusService.RequiredPermissions`)_
    * `CaseWorkflowXPathList`: Lists Case Workflow XPath extractions visible to the caller's tenant, keyset-paged and
      capped. _(permissions from `CaseWorkflowXPathService.RequiredPermissions`)_
    * `RoleRegistryList`: Lists Roles visible to the caller's tenant, keyset-paged and capped. _(permissions from
      `RoleRegistryService.ListPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Interaction Actions Supervisor

- **Hierarchy Placement:** Level 3, child of Case Workflow Governance
- **Semantic Persona:** Routes within the interaction actions slice of case workflow governance. Holds no tools; it
  exists so the domain above it chooses between a handful of coherent specialists rather than dozens of leaves.
- **Semantic Routing Keywords:** interaction actions, case, workflow, action, display
- **Toolbox:** none — routes to 6 leaf agents covering 24 tools
- **Downstream Dependencies:** `case-workflow-action-inspector`, `case-workflow-action-test-bench`,
  `case-workflow-action-author`, `case-workflow-display-inspector`, `case-workflow-display-test-bench`,
  `case-workflow-display-author`

#### Case Workflow Action Inspector (`case-workflow-action-inspector`)

- **Hierarchy Placement:** Level 4, child of Interaction Actions Supervisor
- **Semantic Persona:** Owns the case workflow action slice and reads only; it never changes anything and is the safe
  default for any question about current state.
- **Semantic Routing Keywords:** case, workflow, action, inspector
- **Toolbox:**
    * `CaseWorkflowActionList`: Lists Case Workflow Actions visible to the caller's tenant, keyset-paged and capped. _(
      permissions from `CaseWorkflowActionService.RequiredPermissions`)_
    * `CaseWorkflowActionFilterFields`: Lists the fields a query builder JSON filter over Case Workflow Actions may use.
      _(permissions from `CaseWorkflowActionService.RequiredPermissions`)_
    * `CaseWorkflowActionFilter`: Returns the Case Workflow Actions matching query builder JSON, keyset-paged and
      capped. _(permissions from `CaseWorkflowActionService.RequiredPermissions`)_
    * `CaseWorkflowActionCount`: Counts the Case Workflow Actions matching query builder JSON, optionally grouped by a
      field. _(permissions from `CaseWorkflowActionService.RequiredPermissions`)_
    * `CaseWorkflowActionListByWorkflowIdActiveOnly`: Lists active Case Workflow Actions for a parent Case Workflow that
      the caller holds a role grant on. _(permissions from `CaseWorkflowActionService.ActiveOnlyPermissions`)_
    * `CaseWorkflowActionListByWorkflowGuidActiveOnly`: Lists active Case Workflow Actions for a parent Case Workflow
      (by Guid) that the caller holds a role grant on. _(permissions from
      `CaseWorkflowActionService.ActiveOnlyPermissions`)_
    * `CaseWorkflowActionGet`: Returns a single Case Workflow Action by Id. _(permissions from
      `CaseWorkflowActionService.RequiredPermissions`)_
    * `CaseWorkflowActionGetByGuid`: Returns a single Case Workflow Action by Id. _(permissions from
      `CaseWorkflowActionService.RequiredPermissions`)_
    * `CaseWorkflowActionListVersions`: Lists the saved versions of one Case Workflow Action, newest first and capped at
      the newest 200. _(permissions from `CaseWorkflowActionVersionHistoryService.RequiredPermissions`)_
    * `CaseWorkflowList`: Lists Case Workflows visible to the caller's tenant, keyset-paged and capped. _(permissions
      from `CaseWorkflowService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Case Workflow Action Test Bench (`case-workflow-action-test-bench`)

- **Hierarchy Placement:** Level 4, child of Interaction Actions Supervisor
- **Semantic Persona:** Owns the case workflow action slice and runs the side-effect-free rehearsals: validation, rule
  parsing and trial execution, so a change can be proven before it is made.
- **Semantic Routing Keywords:** case, workflow, action, test, bench
- **Toolbox:**
    * `CaseWorkflowActionValidate`: Validates a Case Workflow Action without saving it and returns every failure. _(
      permissions from `CaseWorkflowActionService.RequiredPermissions`)_
    * `CaseWorkflowList`: Lists Case Workflows visible to the caller's tenant, keyset-paged and capped. _(permissions
      from `CaseWorkflowService.RequiredPermissions`)_
    * `CaseWorkflowActionList`: Lists Case Workflow Actions visible to the caller's tenant, keyset-paged and capped. _(
      permissions from `CaseWorkflowActionService.RequiredPermissions`)_
    * `CaseWorkflowDisplayExecutionTestSql`: Tries the SQL of a Form, Display, Macro, Action or Status against a case
      without saving it, returning the columns and first rows or why it was refused. Needs the case workflow SQL
      authoring permission. _(permissions from `CaseSqlGuard.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Case Workflow Action Author (`case-workflow-action-author`)

- **Hierarchy Placement:** Level 4, child of Interaction Actions Supervisor
- **Semantic Persona:** Owns the case workflow action slice and is the only agent that mutates this slice; every call
  needs explicit confirmation and, where the slice is preservation-managed, a pre-change snapshot.
- **Semantic Routing Keywords:** case, workflow, action, author
- **Toolbox:**
    * `CaseWorkflowActionList`: Lists Case Workflow Actions visible to the caller's tenant, keyset-paged and capped. _(
      permissions from `CaseWorkflowActionService.RequiredPermissions`)_
    * `CaseWorkflowActionFilterFields`: Lists the fields a query builder JSON filter over Case Workflow Actions may use.
      _(permissions from `CaseWorkflowActionService.RequiredPermissions`)_
    * `CaseWorkflowActionFilter`: Returns the Case Workflow Actions matching query builder JSON, keyset-paged and
      capped. _(permissions from `CaseWorkflowActionService.RequiredPermissions`)_
    * `CaseWorkflowActionCount`: Counts the Case Workflow Actions matching query builder JSON, optionally grouped by a
      field. _(permissions from `CaseWorkflowActionService.RequiredPermissions`)_
    * `CaseWorkflowActionListByWorkflowIdActiveOnly`: Lists active Case Workflow Actions for a parent Case Workflow that
      the caller holds a role grant on. _(permissions from `CaseWorkflowActionService.ActiveOnlyPermissions`)_
    * `CaseWorkflowActionListByWorkflowGuidActiveOnly`: Lists active Case Workflow Actions for a parent Case Workflow
      (by Guid) that the caller holds a role grant on. _(permissions from
      `CaseWorkflowActionService.ActiveOnlyPermissions`)_
    * `CaseWorkflowActionGet`: Returns a single Case Workflow Action by Id. _(permissions from
      `CaseWorkflowActionService.RequiredPermissions`)_
    * `CaseWorkflowActionGetByGuid`: Returns a single Case Workflow Action by Id. _(permissions from
      `CaseWorkflowActionService.RequiredPermissions`)_
    * `CaseWorkflowActionValidate`: Validates a Case Workflow Action without saving it and returns every failure. _(
      permissions from `CaseWorkflowActionService.RequiredPermissions`)_
    * `CaseWorkflowActionCreate`: Creates a Case Workflow Action; calling twice creates two. **Write — confirmation
      required** _(permissions from `CaseWorkflowActionService.RequiredPermissions`)_
    * `CaseWorkflowActionUpdate`: Updates a Case Workflow Action; overwrites, writes a version-audit row. **Write —
      confirmation required** _(permissions from `CaseWorkflowActionService.RequiredPermissions`)_
    * `CaseWorkflowActionDelete`: Soft-deletes a Case Workflow Action; reversible only by direct database action.
      **Write — confirmation required** _(permissions from `CaseWorkflowActionService.RequiredPermissions`)_
    * `CaseWorkflowList`: Lists Case Workflows visible to the caller's tenant, keyset-paged and capped. _(permissions
      from `CaseWorkflowService.RequiredPermissions`)_
    * `CompletionsGetByCaseWorkflowId`: Gets the payload field completions for the model behind a case workflow, by
      workflow Id. _(permissions from `CompletionsService.ByCaseWorkflowIdPermissions`)_
    * `CaseWorkflowActionListVersions`: Lists the saved versions of one Case Workflow Action, newest first and capped at
      the newest 200. _(permissions from `CaseWorkflowActionVersionHistoryService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Case Workflow Display Inspector (`case-workflow-display-inspector`)

- **Hierarchy Placement:** Level 4, child of Interaction Actions Supervisor
- **Semantic Persona:** Owns the case workflow display slice and reads only; it never changes anything and is the safe
  default for any question about current state.
- **Semantic Routing Keywords:** case, workflow, display, inspector
- **Toolbox:**
    * `CaseWorkflowDisplayList`: Lists Case Workflow Displays visible to the caller's tenant, keyset-paged and capped.
      _(permissions from `CaseWorkflowDisplayService.RequiredPermissions`)_
    * `CaseWorkflowDisplayFilterFields`: Lists the fields a query builder JSON filter over Case Workflow Displays may
      use. _(permissions from `CaseWorkflowDisplayService.RequiredPermissions`)_
    * `CaseWorkflowDisplayFilter`: Returns the Case Workflow Displays matching query builder JSON, keyset-paged and
      capped. _(permissions from `CaseWorkflowDisplayService.RequiredPermissions`)_
    * `CaseWorkflowDisplayCount`: Counts the Case Workflow Displays matching query builder JSON, optionally grouped by a
      field. _(permissions from `CaseWorkflowDisplayService.RequiredPermissions`)_
    * `CaseWorkflowDisplayListByWorkflowIdActiveOnly`: Lists active Case Workflow Displays for a parent Case Workflow
      that the caller holds a role grant on. _(permissions from `CaseWorkflowDisplayService.ActiveOnlyPermissions`)_
    * `CaseWorkflowDisplayListByWorkflowGuidActiveOnly`: Lists active Case Workflow Displays for a parent Case Workflow
      (by Guid) that the caller holds a role grant on. _(permissions from
      `CaseWorkflowDisplayService.ActiveOnlyPermissions`)_
    * `CaseWorkflowDisplayGet`: Returns a single Case Workflow Display by Id. _(permissions from
      `CaseWorkflowDisplayService.RequiredPermissions`)_
    * `CaseWorkflowDisplayGetByGuid`: Returns a single Case Workflow Display by Id. _(permissions from
      `CaseWorkflowDisplayService.RequiredPermissions`)_
    * `CaseWorkflowDisplayListVersions`: Lists the saved versions of one Case Workflow Display, newest first and capped
      at the newest 200. _(permissions from `CaseWorkflowDisplayVersionHistoryService.RequiredPermissions`)_
    * `CaseWorkflowList`: Lists Case Workflows visible to the caller's tenant, keyset-paged and capped. _(permissions
      from `CaseWorkflowService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Case Workflow Display Test Bench (`case-workflow-display-test-bench`)

- **Hierarchy Placement:** Level 4, child of Interaction Actions Supervisor
- **Semantic Persona:** Owns the case workflow display slice and runs the side-effect-free rehearsals: validation, rule
  parsing and trial execution, so a change can be proven before it is made.
- **Semantic Routing Keywords:** case, workflow, display, test, bench
- **Toolbox:**
    * `CaseWorkflowDisplayValidate`: Validates a Case Workflow Display without saving it and returns every failure. _(
      permissions from `CaseWorkflowDisplayService.RequiredPermissions`)_
    * `CaseWorkflowList`: Lists Case Workflows visible to the caller's tenant, keyset-paged and capped. _(permissions
      from `CaseWorkflowService.RequiredPermissions`)_
    * `CaseWorkflowDisplayList`: Lists Case Workflow Displays visible to the caller's tenant, keyset-paged and capped.
      _(permissions from `CaseWorkflowDisplayService.RequiredPermissions`)_
    * `CaseWorkflowDisplayExecutionTestSql`: Tries the SQL of a Form, Display, Macro, Action or Status against a case
      without saving it, returning the columns and first rows or why it was refused. Needs the case workflow SQL
      authoring permission. _(permissions from `CaseSqlGuard.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Case Workflow Display Author (`case-workflow-display-author`)

- **Hierarchy Placement:** Level 4, child of Interaction Actions Supervisor
- **Semantic Persona:** Owns the case workflow display slice and is the only agent that mutates this slice; every call
  needs explicit confirmation and, where the slice is preservation-managed, a pre-change snapshot.
- **Semantic Routing Keywords:** case, workflow, display, author
- **Toolbox:**
    * `CaseWorkflowDisplayList`: Lists Case Workflow Displays visible to the caller's tenant, keyset-paged and capped.
      _(permissions from `CaseWorkflowDisplayService.RequiredPermissions`)_
    * `CaseWorkflowDisplayFilterFields`: Lists the fields a query builder JSON filter over Case Workflow Displays may
      use. _(permissions from `CaseWorkflowDisplayService.RequiredPermissions`)_
    * `CaseWorkflowDisplayFilter`: Returns the Case Workflow Displays matching query builder JSON, keyset-paged and
      capped. _(permissions from `CaseWorkflowDisplayService.RequiredPermissions`)_
    * `CaseWorkflowDisplayCount`: Counts the Case Workflow Displays matching query builder JSON, optionally grouped by a
      field. _(permissions from `CaseWorkflowDisplayService.RequiredPermissions`)_
    * `CaseWorkflowDisplayListByWorkflowIdActiveOnly`: Lists active Case Workflow Displays for a parent Case Workflow
      that the caller holds a role grant on. _(permissions from `CaseWorkflowDisplayService.ActiveOnlyPermissions`)_
    * `CaseWorkflowDisplayListByWorkflowGuidActiveOnly`: Lists active Case Workflow Displays for a parent Case Workflow
      (by Guid) that the caller holds a role grant on. _(permissions from
      `CaseWorkflowDisplayService.ActiveOnlyPermissions`)_
    * `CaseWorkflowDisplayGet`: Returns a single Case Workflow Display by Id. _(permissions from
      `CaseWorkflowDisplayService.RequiredPermissions`)_
    * `CaseWorkflowDisplayGetByGuid`: Returns a single Case Workflow Display by Id. _(permissions from
      `CaseWorkflowDisplayService.RequiredPermissions`)_
    * `CaseWorkflowDisplayValidate`: Validates a Case Workflow Display without saving it and returns every failure. _(
      permissions from `CaseWorkflowDisplayService.RequiredPermissions`)_
    * `CaseWorkflowDisplayCreate`: Creates a Case Workflow Display; calling twice creates two. **Write — confirmation
      required** _(permissions from `CaseWorkflowDisplayService.RequiredPermissions`)_
    * `CaseWorkflowDisplayUpdate`: Updates a Case Workflow Display; overwrites, writes a version-audit row. **Write —
      confirmation required** _(permissions from `CaseWorkflowDisplayService.RequiredPermissions`)_
    * `CaseWorkflowDisplayDelete`: Soft-deletes a Case Workflow Display; reversible only by direct database action.
      **Write — confirmation required** _(permissions from `CaseWorkflowDisplayService.RequiredPermissions`)_
    * `CaseWorkflowList`: Lists Case Workflows visible to the caller's tenant, keyset-paged and capped. _(permissions
      from `CaseWorkflowService.RequiredPermissions`)_
    * `CompletionsGetByCaseWorkflowId`: Gets the payload field completions for the model behind a case workflow, by
      workflow Id. _(permissions from `CompletionsService.ByCaseWorkflowIdPermissions`)_
    * `CaseWorkflowDisplayExecutionTestSql`: Tries the SQL of a Form, Display, Macro, Action or Status against a case
      without saving it, returning the columns and first rows or why it was refused. Needs the case workflow SQL
      authoring permission. _(permissions from `CaseSqlGuard.RequiredPermissions`)_
    * `CaseWorkflowDisplayListVersions`: Lists the saved versions of one Case Workflow Display, newest first and capped
      at the newest 200. _(permissions from `CaseWorkflowDisplayVersionHistoryService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Interaction Forms Supervisor

- **Hierarchy Placement:** Level 3, child of Case Workflow Governance
- **Semantic Persona:** Routes within the interaction forms slice of case workflow governance. Holds no tools; it exists
  so the domain above it chooses between a handful of coherent specialists rather than dozens of leaves.
- **Semantic Routing Keywords:** interaction forms, case, workflow, form, entry, display, execution, by, key, value,
  macro
- **Toolbox:** none — routes to 5 leaf agents covering 31 tools
- **Downstream Dependencies:** `case-workflow-form-inspector`, `case-workflow-form-test-bench`,
  `case-workflow-form-author`, `case-workflow-form-validator-author`, `form-entries-and-macro-executions`

#### Case Workflow Form Inspector (`case-workflow-form-inspector`)

- **Hierarchy Placement:** Level 4, child of Interaction Forms Supervisor
- **Semantic Persona:** Owns the case workflow form slice and reads only; it never changes anything and is the safe
  default for any question about current state.
- **Semantic Routing Keywords:** case, workflow, form, inspector
- **Toolbox:**
    * `CaseWorkflowFormList`: Lists Case Workflow Forms visible to the caller's tenant, keyset-paged and capped. _(
      permissions from `CaseWorkflowFormService.RequiredPermissions`)_
    * `CaseWorkflowFormFilterFields`: Lists the fields a query builder JSON filter over Case Workflow Forms may use. _(
      permissions from `CaseWorkflowFormService.RequiredPermissions`)_
    * `CaseWorkflowFormFilter`: Returns the Case Workflow Forms matching query builder JSON, keyset-paged and capped. _(
      permissions from `CaseWorkflowFormService.RequiredPermissions`)_
    * `CaseWorkflowFormCount`: Counts the Case Workflow Forms matching query builder JSON, optionally grouped by a
      field. _(permissions from `CaseWorkflowFormService.RequiredPermissions`)_
    * `CaseWorkflowFormListByWorkflowIdActiveOnly`: Lists active Case Workflow Forms for a parent Case Workflow that the
      caller holds a role grant on. _(permissions from `CaseWorkflowFormService.ActiveOnlyPermissions`)_
    * `CaseWorkflowFormListByWorkflowGuidActiveOnly`: Lists active Case Workflow Forms for a parent Case Workflow (by
      Guid) that the caller holds a role grant on. _(permissions from `CaseWorkflowFormService.ActiveOnlyPermissions`)_
    * `CaseWorkflowFormGet`: Returns a single Case Workflow Form by Id. _(permissions from
      `CaseWorkflowFormService.RequiredPermissions`)_
    * `CaseWorkflowFormGetByGuid`: Returns a single Case Workflow Form by Id. _(permissions from
      `CaseWorkflowFormService.RequiredPermissions`)_
    * `CaseWorkflowFormListVersions`: Lists the saved versions of one Case Workflow Form, newest first and capped at the
      newest 200. _(permissions from `CaseWorkflowFormVersionHistoryService.RequiredPermissions`)_
    * `CaseWorkflowList`: Lists Case Workflows visible to the caller's tenant, keyset-paged and capped. _(permissions
      from `CaseWorkflowService.RequiredPermissions`)_
    * `CaseWorkflowFormValidatorListByCaseWorkflowFormGuid`: Lists the server-side validators of one Case Workflow
      Form, each paired to a template field by name. _(permissions from
      `CaseWorkflowFormValidatorService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Case Workflow Form Test Bench (`case-workflow-form-test-bench`)

- **Hierarchy Placement:** Level 4, child of Interaction Forms Supervisor
- **Semantic Persona:** Owns the case workflow form slice and runs the side-effect-free rehearsals: validation, rule
  parsing and trial execution, so a change can be proven before it is made.
- **Semantic Routing Keywords:** case, workflow, form, test, bench
- **Toolbox:**
    * `CaseWorkflowFormValidate`: Validates a Case Workflow Form without saving it and returns every failure. _(
      permissions from `CaseWorkflowFormService.RequiredPermissions`)_
    * `CaseWorkflowList`: Lists Case Workflows visible to the caller's tenant, keyset-paged and capped. _(permissions
      from `CaseWorkflowService.RequiredPermissions`)_
    * `CaseWorkflowFormList`: Lists Case Workflow Forms visible to the caller's tenant, keyset-paged and capped. _(
      permissions from `CaseWorkflowFormService.RequiredPermissions`)_
    * `CaseWorkflowDisplayExecutionTestSql`: Tries the SQL of a Form, Display, Macro, Action or Status against a case
      without saving it, returning the columns and first rows or why it was refused. Needs the case workflow SQL
      authoring permission. _(permissions from `CaseSqlGuard.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Case Workflow Form Author (`case-workflow-form-author`)

- **Hierarchy Placement:** Level 4, child of Interaction Forms Supervisor
- **Semantic Persona:** Owns the case workflow form slice and is the only agent that mutates this slice; every call
  needs explicit confirmation and, where the slice is preservation-managed, a pre-change snapshot.
- **Semantic Routing Keywords:** case, workflow, form, author
- **Toolbox:**
    * `CaseWorkflowFormList`: Lists Case Workflow Forms visible to the caller's tenant, keyset-paged and capped. _(
      permissions from `CaseWorkflowFormService.RequiredPermissions`)_
    * `CaseWorkflowFormFilterFields`: Lists the fields a query builder JSON filter over Case Workflow Forms may use. _(
      permissions from `CaseWorkflowFormService.RequiredPermissions`)_
    * `CaseWorkflowFormFilter`: Returns the Case Workflow Forms matching query builder JSON, keyset-paged and capped. _(
      permissions from `CaseWorkflowFormService.RequiredPermissions`)_
    * `CaseWorkflowFormCount`: Counts the Case Workflow Forms matching query builder JSON, optionally grouped by a
      field. _(permissions from `CaseWorkflowFormService.RequiredPermissions`)_
    * `CaseWorkflowFormListByWorkflowIdActiveOnly`: Lists active Case Workflow Forms for a parent Case Workflow that the
      caller holds a role grant on. _(permissions from `CaseWorkflowFormService.ActiveOnlyPermissions`)_
    * `CaseWorkflowFormListByWorkflowGuidActiveOnly`: Lists active Case Workflow Forms for a parent Case Workflow (by
      Guid) that the caller holds a role grant on. _(permissions from `CaseWorkflowFormService.ActiveOnlyPermissions`)_
    * `CaseWorkflowFormGet`: Returns a single Case Workflow Form by Id. _(permissions from
      `CaseWorkflowFormService.RequiredPermissions`)_
    * `CaseWorkflowFormGetByGuid`: Returns a single Case Workflow Form by Id. _(permissions from
      `CaseWorkflowFormService.RequiredPermissions`)_
    * `CaseWorkflowFormValidate`: Validates a Case Workflow Form without saving it and returns every failure. _(
      permissions from `CaseWorkflowFormService.RequiredPermissions`)_
    * `CaseWorkflowFormCreate`: Creates a Case Workflow Form; calling twice creates two. **Write — confirmation
      required** _(permissions from `CaseWorkflowFormService.RequiredPermissions`)_
    * `CaseWorkflowFormUpdate`: Updates a Case Workflow Form; overwrites, writes a version-audit row. **Write —
      confirmation required** _(permissions from `CaseWorkflowFormService.RequiredPermissions`)_
    * `CaseWorkflowFormDelete`: Soft-deletes a Case Workflow Form; reversible only by direct database action. **Write —
      confirmation required** _(permissions from `CaseWorkflowFormService.RequiredPermissions`)_
    * `CaseWorkflowList`: Lists Case Workflows visible to the caller's tenant, keyset-paged and capped. _(permissions
      from `CaseWorkflowService.RequiredPermissions`)_
    * `CompletionsGetByCaseWorkflowId`: Gets the payload field completions for the model behind a case workflow, by
      workflow Id. _(permissions from `CompletionsService.ByCaseWorkflowIdPermissions`)_
    * `CaseWorkflowDisplayExecutionTestSql`: Tries the SQL of a Form, Display, Macro, Action or Status against a case
      without saving it, returning the columns and first rows or why it was refused. Needs the case workflow SQL
      authoring permission. _(permissions from `CaseSqlGuard.RequiredPermissions`)_
    * `CaseWorkflowFormListVersions`: Lists the saved versions of one Case Workflow Form, newest first and capped at the
      newest 200. _(permissions from `CaseWorkflowFormVersionHistoryService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Case Workflow Form Validator Author (`case-workflow-form-validator-author`)

- **Hierarchy Placement:** Level 4, child of Interaction Forms Supervisor
- **Semantic Persona:** Owns the case workflow form validator slice, the server-side rules each paired to one template
  field by name, and is the only agent that mutates this slice; every call needs explicit confirmation and, where the
  slice is preservation-managed, a pre-change snapshot. A SQL validator must return a boolean and needs its own
  permission; a rule is tried with the test operation before it is relied on.
- **Semantic Routing Keywords:** case, workflow, form, validator, author
- **Toolbox:**
    * `CaseWorkflowFormValidatorList`: Lists every server-side Case Workflow Form validator visible to the caller's
      tenant. _(permissions from `CaseWorkflowFormValidatorService.RequiredPermissions`)_
    * `CaseWorkflowFormValidatorListByCaseWorkflowId`: Lists the server-side validators of the Forms of a Case Workflow,
      each paired to a template field by name. _(permissions from
      `CaseWorkflowFormValidatorService.RequiredPermissions`)_
    * `CaseWorkflowFormValidatorListByCaseWorkflowFormGuid`: Lists the server-side validators of one Case Workflow
      Form, each paired to a template field by name. _(permissions from
      `CaseWorkflowFormValidatorService.RequiredPermissions`)_
    * `CaseWorkflowFormValidatorGet`: Returns one Case Workflow Form validator by Id. _(permissions from
      `CaseWorkflowFormValidatorService.RequiredPermissions`)_
    * `CaseWorkflowFormValidatorValidate`: Runs every check a create or update of a Case Workflow Form validator would
      run, storing nothing. _(permissions from `CaseWorkflowFormValidatorService.RequiredPermissions`)_
    * `CaseWorkflowFormValidatorTest`: Tries a saved Case Workflow Form validator against given values without
      submitting the form, and reports whether it passed, why not and how long it took. _(permissions from
      `CaseWorkflowFormValidatorService.RequiredPermissions`)_
    * `CaseWorkflowDisplayExecutionTestSql`: Tries the SQL of a Form, Display, Macro, Action or Status against a case
      without saving it, returning the columns and first rows or why it was refused. Needs the case workflow SQL
      authoring permission. _(permissions from `CaseSqlGuard.RequiredPermissions`)_
    * `CaseWorkflowFormValidatorCreate`: Creates a server-side validator for one field of a Case Workflow Form:
      required, required when, range, length, pattern, compare, in a model list, in a model dictionary or SQL. A SQL
      validator also needs the SQL authoring permission. **Write — confirmation required** _(permissions from
      `CaseWorkflowFormValidatorService.RequiredPermissions`)_
    * `CaseWorkflowFormValidatorUpdate`: Updates a Case Workflow Form validator. Changing a SQL validator also needs the
      SQL authoring permission. **Write — confirmation required** _(permissions from
      `CaseWorkflowFormValidatorService.RequiredPermissions`)_
    * `CaseWorkflowFormValidatorDelete`: Soft-deletes a Case Workflow Form validator; reversible only by direct
      database action. **Write — confirmation required** _(permissions from
      `CaseWorkflowFormValidatorService.RequiredPermissions`)_
    * `CaseWorkflowList`: Lists Case Workflows visible to the caller's tenant, keyset-paged and capped. _(permissions
      from `CaseWorkflowService.RequiredPermissions`)_
    * `CaseWorkflowFormList`: Lists Case Workflow Forms visible to the caller's tenant, keyset-paged and capped. _(
      permissions from `CaseWorkflowFormService.RequiredPermissions`)_
    * `EntityAnalysisModelListGetByEntityAnalysisModelId`: Lists the Lists belonging to a given Model, ordered by Id,
      scoped to the caller's tenant. _(permissions from `EntityAnalysisModelListService.RequiredPermissions`)_
    * `EntityAnalysisModelDictionaryGetByEntityAnalysisModelId`: Lists the Dictionaries belonging to a given Model,
      ordered by Id, scoped to the caller's tenant. _(permissions from
      `EntityAnalysisModelDictionaryService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Form Entries and Macro Executions (`form-entries-and-macro-executions`)

- **Hierarchy Placement:** Level 4, child of Interaction Forms Supervisor
- **Semantic Persona:** Owns the form entries and macro executions slice end to end, which is small enough that reads
  and writes stay with one agent. It holds 2 mutating tools, so a confirmation is required before any of them runs.
- **Semantic Routing Keywords:** case, workflow, form, entry, display, execution, by, key, value, macro
- **Toolbox:**
    * `CaseWorkflowFormEntryInsert`: Submits a CaseWorkflowForm entry for a case; dispatches that form's
      notification/webhook if enabled. **Write — confirmation required** _(permissions from
      `CaseWorkflowFormEntryService.RequiredPermissions`)_
    * `CaseWorkflowFormEntryValidate`: Validates a Case Workflow Form Entry without saving it and returns every failure.
      _(permissions from `CaseWorkflowFormEntryService.RequiredPermissions`)_
    * `CaseWorkflowFormEntryListByCaseKeyValue`: Lists case workflow form entries for a Case Key/Value pair, newest
      first, scoped to the caller's tenant and role grants. _(permissions from
      `CaseWorkflowFormEntryService.RequiredPermissions`)_
    * `CaseWorkflowDisplayExecutionExecute`: Renders a case workflow display template as an escaped HTML fragment from
      the case's stored payload. _(permissions from `CaseWorkflowDisplayExecutionService.RequiredPermissions`)_
    * `CaseWorkflowDisplayExecutionRenderForm`: Renders a case workflow form template with the values entered so far,
      naming the fields shown. _(permissions from `CaseWorkflowDisplayExecutionService.RequiredPermissions`)_
    * `CaseWorkflowDisplayExecutionRenderFormEntries`: Draws the submitted form entries for a case's key read only, with
      their values filled in. _(permissions from `CaseWorkflowDisplayExecutionService.RequiredPermissions`)_
    * `CaseWorkflowDisplayExecutionListDispatches`: Lists the audit of the emails, SMS and HTTP calls fired for a case's
      key: what was rendered, where it went, whether it was sent, failed or refused, and the SQL rows it was drawn
      from. _(permissions from `CaseWorkflowDisplayExecutionService.RequiredPermissions`)_
    * `CaseWorkflowFormEntryByCaseKeyValueGet`: Lists Case Workflow Form Entries for a Case Key and Case Key Value,
      newest case first, limited to the caller's tenant and to Case Workflows and Statuses the caller's role holds. _(
      permissions from `CaseWorkflowFormEntryByCaseKeyValueService.RequiredPermissions`)_
    * `CaseWorkflowFormEntryValueListByCaseWorkflowFormEntryId`: Lists the submitted field name/value rows for a
      CaseWorkflowFormEntry, newest first, scoped to the caller's tenant and role grants. _(permissions from
      `CaseWorkflowFormEntryValueService.RequiredPermissions`)_
    * `CaseWorkflowMacroExecutionExecute`: Executes an active case workflow macro against a case, sending the macro's
      configured notification and/or HTTP endpoint call. **Write — confirmation required** _(permissions from
      `CaseWorkflowMacroExecutionService.RequiredPermissions`)_
    * `CaseSummaryGet`: Peeks at a case without locking it: its risk and the evidence behind it, how the risk has moved,
      its
      stays in each status, recent events and notes, and what changed since the caller last looked. Records the peek. _(
      permissions from `CaseSummaryService.RequiredPermissions`)_
    * `CaseWorkflowFormListByWorkflowGuidActiveOnly`: Lists active Case Workflow Forms for a parent Case Workflow (by
      Guid) that the caller holds a role grant on. _(permissions from `CaseWorkflowFormService.ActiveOnlyPermissions`)_
    * `CaseWorkflowMacroListByWorkflowGuidActiveOnly`: Lists active Case Workflow Macros for a parent Case Workflow (by
      Guid) that the caller holds a role grant on. _(permissions from `CaseWorkflowMacroService.ActiveOnlyPermissions`)_
    * `CaseWorkflowDisplayListByWorkflowGuidActiveOnly`: Lists active Case Workflow Displays for a parent Case Workflow
      (by Guid) that the caller holds a role grant on. _(permissions from
      `CaseWorkflowDisplayService.ActiveOnlyPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Interaction Macros Supervisor

- **Hierarchy Placement:** Level 3, child of Case Workflow Governance
- **Semantic Persona:** Routes within the interaction macros slice of case workflow governance. Holds no tools; it
  exists so the domain above it chooses between a handful of coherent specialists rather than dozens of leaves.
- **Semantic Routing Keywords:** interaction macros, case, workflow, macro
- **Toolbox:** none — routes to 3 leaf agents covering 12 tools
- **Downstream Dependencies:** `case-workflow-macro-inspector`, `case-workflow-macro-test-bench`,
  `case-workflow-macro-author`

#### Case Workflow Macro Inspector (`case-workflow-macro-inspector`)

- **Hierarchy Placement:** Level 4, child of Interaction Macros Supervisor
- **Semantic Persona:** Owns the case workflow macro slice and reads only; it never changes anything and is the safe
  default for any question about current state.
- **Semantic Routing Keywords:** case, workflow, macro, inspector
- **Toolbox:**
    * `CaseWorkflowMacroList`: Lists Case Workflow Macros visible to the caller's tenant, keyset-paged and capped. _(
      permissions from `CaseWorkflowMacroService.RequiredPermissions`)_
    * `CaseWorkflowMacroFilterFields`: Lists the fields a query builder JSON filter over Case Workflow Macros may use.
      _(permissions from `CaseWorkflowMacroService.RequiredPermissions`)_
    * `CaseWorkflowMacroFilter`: Returns the Case Workflow Macros matching query builder JSON, keyset-paged and capped.
      _(permissions from `CaseWorkflowMacroService.RequiredPermissions`)_
    * `CaseWorkflowMacroCount`: Counts the Case Workflow Macros matching query builder JSON, optionally grouped by a
      field. _(permissions from `CaseWorkflowMacroService.RequiredPermissions`)_
    * `CaseWorkflowMacroListByWorkflowIdActiveOnly`: Lists active Case Workflow Macros for a parent Case Workflow that
      the caller holds a role grant on. _(permissions from `CaseWorkflowMacroService.ActiveOnlyPermissions`)_
    * `CaseWorkflowMacroListByWorkflowGuidActiveOnly`: Lists active Case Workflow Macros for a parent Case Workflow (by
      Guid) that the caller holds a role grant on. _(permissions from `CaseWorkflowMacroService.ActiveOnlyPermissions`)_
    * `CaseWorkflowMacroGet`: Returns a single Case Workflow Macro by Id. _(permissions from
      `CaseWorkflowMacroService.RequiredPermissions`)_
    * `CaseWorkflowMacroGetByGuid`: Returns a single Case Workflow Macro by Id. _(permissions from
      `CaseWorkflowMacroService.RequiredPermissions`)_
    * `CaseWorkflowMacroListVersions`: Lists the saved versions of one Case Workflow Macro, newest first and capped at
      the newest 200. _(permissions from `CaseWorkflowMacroVersionHistoryService.RequiredPermissions`)_
    * `CaseWorkflowList`: Lists Case Workflows visible to the caller's tenant, keyset-paged and capped. _(permissions
      from `CaseWorkflowService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Case Workflow Macro Test Bench (`case-workflow-macro-test-bench`)

- **Hierarchy Placement:** Level 4, child of Interaction Macros Supervisor
- **Semantic Persona:** Owns the case workflow macro slice and runs the side-effect-free rehearsals: validation, rule
  parsing and trial execution, so a change can be proven before it is made.
- **Semantic Routing Keywords:** case, workflow, macro, test, bench
- **Toolbox:**
    * `CaseWorkflowMacroValidate`: Validates a Case Workflow Macro without saving it and returns every failure. _(
      permissions from `CaseWorkflowMacroService.RequiredPermissions`)_
    * `CaseWorkflowList`: Lists Case Workflows visible to the caller's tenant, keyset-paged and capped. _(permissions
      from `CaseWorkflowService.RequiredPermissions`)_
    * `CaseWorkflowMacroList`: Lists Case Workflow Macros visible to the caller's tenant, keyset-paged and capped. _(
      permissions from `CaseWorkflowMacroService.RequiredPermissions`)_
    * `CaseWorkflowDisplayExecutionTestSql`: Tries the SQL of a Form, Display, Macro, Action or Status against a case
      without saving it, returning the columns and first rows or why it was refused. Needs the case workflow SQL
      authoring permission. _(permissions from `CaseSqlGuard.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Case Workflow Macro Author (`case-workflow-macro-author`)

- **Hierarchy Placement:** Level 4, child of Interaction Macros Supervisor
- **Semantic Persona:** Owns the case workflow macro slice and is the only agent that mutates this slice; every call
  needs explicit confirmation and, where the slice is preservation-managed, a pre-change snapshot.
- **Semantic Routing Keywords:** case, workflow, macro, author
- **Toolbox:**
    * `CaseWorkflowMacroList`: Lists Case Workflow Macros visible to the caller's tenant, keyset-paged and capped. _(
      permissions from `CaseWorkflowMacroService.RequiredPermissions`)_
    * `CaseWorkflowMacroFilterFields`: Lists the fields a query builder JSON filter over Case Workflow Macros may use.
      _(permissions from `CaseWorkflowMacroService.RequiredPermissions`)_
    * `CaseWorkflowMacroFilter`: Returns the Case Workflow Macros matching query builder JSON, keyset-paged and capped.
      _(permissions from `CaseWorkflowMacroService.RequiredPermissions`)_
    * `CaseWorkflowMacroCount`: Counts the Case Workflow Macros matching query builder JSON, optionally grouped by a
      field. _(permissions from `CaseWorkflowMacroService.RequiredPermissions`)_
    * `CaseWorkflowMacroListByWorkflowIdActiveOnly`: Lists active Case Workflow Macros for a parent Case Workflow that
      the caller holds a role grant on. _(permissions from `CaseWorkflowMacroService.ActiveOnlyPermissions`)_
    * `CaseWorkflowMacroListByWorkflowGuidActiveOnly`: Lists active Case Workflow Macros for a parent Case Workflow (by
      Guid) that the caller holds a role grant on. _(permissions from `CaseWorkflowMacroService.ActiveOnlyPermissions`)_
    * `CaseWorkflowMacroGet`: Returns a single Case Workflow Macro by Id. _(permissions from
      `CaseWorkflowMacroService.RequiredPermissions`)_
    * `CaseWorkflowMacroGetByGuid`: Returns a single Case Workflow Macro by Id. _(permissions from
      `CaseWorkflowMacroService.RequiredPermissions`)_
    * `CaseWorkflowMacroValidate`: Validates a Case Workflow Macro without saving it and returns every failure. _(
      permissions from `CaseWorkflowMacroService.RequiredPermissions`)_
    * `CaseWorkflowMacroCreate`: Creates a Case Workflow Macro; calling twice creates two. **Write — confirmation
      required** _(permissions from `CaseWorkflowMacroService.RequiredPermissions`)_
    * `CaseWorkflowMacroUpdate`: Updates a Case Workflow Macro; overwrites, writes a version-audit row. **Write —
      confirmation required** _(permissions from `CaseWorkflowMacroService.RequiredPermissions`)_
    * `CaseWorkflowMacroDelete`: Soft-deletes a Case Workflow Macro; reversible only by direct database action.
      **Write — confirmation required** _(permissions from `CaseWorkflowMacroService.RequiredPermissions`)_
    * `CaseWorkflowList`: Lists Case Workflows visible to the caller's tenant, keyset-paged and capped. _(permissions
      from `CaseWorkflowService.RequiredPermissions`)_
    * `CompletionsGetByCaseWorkflowId`: Gets the payload field completions for the model behind a case workflow, by
      workflow Id. _(permissions from `CompletionsService.ByCaseWorkflowIdPermissions`)_
    * `CaseWorkflowMacroListVersions`: Lists the saved versions of one Case Workflow Macro, newest first and capped at
      the newest 200. _(permissions from `CaseWorkflowMacroVersionHistoryService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Routing Extraction Supervisor

- **Hierarchy Placement:** Level 3, child of Case Workflow Governance
- **Semantic Persona:** Routes within the routing extraction slice of case workflow governance. Holds no tools; it
  exists so the domain above it chooses between a handful of coherent specialists rather than dozens of leaves.
- **Semantic Routing Keywords:** routing extraction, case, workflow, filter, path
- **Toolbox:** none — routes to 7 leaf agents covering 26 tools
- **Downstream Dependencies:** `case-workflow-filter-inspector-1`, `case-workflow-filter-inspector-2`,
  `case-workflow-filter-test-bench`, `case-workflow-filter-author`, `case-workflow-x-path-inspector`,
  `case-workflow-x-path-test-bench`, `case-workflow-x-path-author`
- **Cross-Domain Reach:** `completions`

#### Case Workflow Filter Inspector 1 (`case-workflow-filter-inspector-1`)

- **Hierarchy Placement:** Level 4, child of Routing Extraction Supervisor
- **Semantic Persona:** Owns the case workflow filter slice end to end, which is small enough that reads and writes stay
  with one agent.
- **Semantic Routing Keywords:** case, workflow, filter, inspector, 1
- **Toolbox:**
    * `CaseWorkflowFilterList`: Lists Case Workflow Filters visible to the caller's tenant, keyset-paged and capped. _(
      permissions from `CaseWorkflowFilterService.ActiveOnlyPermissions`)_
    * `CaseWorkflowFilterFilterFields`: Lists the fields a query builder JSON filter over Case Workflow Filters may use.
      _(permissions from `CaseWorkflowFilterService.ActiveOnlyPermissions`)_
    * `CaseWorkflowFilterFilter`: Returns the Case Workflow Filters matching query builder JSON, keyset-paged and
      capped. _(permissions from `CaseWorkflowFilterService.ActiveOnlyPermissions`)_
    * `CaseWorkflowFilterCount`: Counts the Case Workflow Filters matching query builder JSON, optionally grouped by a
      field. _(permissions from `CaseWorkflowFilterService.ActiveOnlyPermissions`)_
    * `CaseWorkflowFilterListByWorkflowIdActiveOnly`: Lists active Case Workflow Filters for a parent Case Workflow that
      the caller holds a role grant on. _(permissions from `CaseWorkflowFilterService.ActiveOnlyPermissions`)_
    * `CaseWorkflowFilterListByWorkflowGuidActiveOnly`: Lists active Case Workflow Filters for a parent Case Workflow
      (by Guid) that the caller holds a role grant on. _(permissions from
      `CaseWorkflowFilterService.ActiveOnlyPermissions`)_
    * `CaseWorkflowFilterGet`: Returns a single Case Workflow Filter by Id. _(permissions from
      `CaseWorkflowFilterService.ActiveOnlyPermissions`)_
    * `CaseWorkflowFilterListVersions`: Lists the saved versions of one Case Workflow Filter, newest first and capped at
      the newest 200. _(permissions from `CaseWorkflowFilterVersionHistoryService.RequiredPermissions`)_
    * `CaseWorkflowList`: Lists Case Workflows visible to the caller's tenant, keyset-paged and capped. _(permissions
      from `CaseWorkflowService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Case Workflow Filter Inspector 2 (`case-workflow-filter-inspector-2`)

- **Hierarchy Placement:** Level 4, child of Routing Extraction Supervisor
- **Semantic Persona:** Owns the case workflow filter slice end to end, which is small enough that reads and writes stay
  with one agent.
- **Semantic Routing Keywords:** case, workflow, filter, inspector, 2
- **Toolbox:**
    * `CaseWorkflowFilterGetByGuid`: Returns a single Case Workflow Filter by Guid. _(permissions from
      `CaseWorkflowFilterService.ActiveOnlyPermissions`)_
    * `CaseWorkflowList`: Lists Case Workflows visible to the caller's tenant, keyset-paged and capped. _(permissions
      from `CaseWorkflowService.RequiredPermissions`)_
    * `CaseWorkflowFilterList`: Lists Case Workflow Filters visible to the caller's tenant, keyset-paged and capped. _(
      permissions from `CaseWorkflowFilterService.ActiveOnlyPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Case Workflow Filter Test Bench (`case-workflow-filter-test-bench`)

- **Hierarchy Placement:** Level 4, child of Routing Extraction Supervisor
- **Semantic Persona:** Owns the case workflow filter slice and runs the side-effect-free rehearsals: validation, rule
  parsing and trial execution, so a change can be proven before it is made.
- **Semantic Routing Keywords:** case, workflow, filter, test, bench
- **Toolbox:**
    * `CaseWorkflowFilterValidate`: Validates a Case Workflow Filter without saving it and returns every failure. _(
      permissions from `CaseWorkflowFilterService.RequiredPermissions`)_
    * `CaseWorkflowList`: Lists Case Workflows visible to the caller's tenant, keyset-paged and capped. _(permissions
      from `CaseWorkflowService.RequiredPermissions`)_
    * `CaseWorkflowFilterList`: Lists Case Workflow Filters visible to the caller's tenant, keyset-paged and capped. _(
      permissions from `CaseWorkflowFilterService.ActiveOnlyPermissions`)_
    * `CompletionsGetByCaseWorkflowId`: Gets the payload field completions for the model behind a case workflow, by
      workflow Id. _(permissions from `CompletionsService.ByCaseWorkflowIdPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Case Workflow Filter Author (`case-workflow-filter-author`)

- **Hierarchy Placement:** Level 4, child of Routing Extraction Supervisor
- **Semantic Persona:** Owns the case workflow filter slice and is the only agent that mutates this slice; every call
  needs explicit confirmation and, where the slice is preservation-managed, a pre-change snapshot.
- **Semantic Routing Keywords:** case, workflow, filter, author
- **Toolbox:**
    * `CaseWorkflowFilterList`: Lists Case Workflow Filters visible to the caller's tenant, keyset-paged and capped. _(
      permissions from `CaseWorkflowFilterService.ActiveOnlyPermissions`)_
    * `CaseWorkflowFilterFilterFields`: Lists the fields a query builder JSON filter over Case Workflow Filters may use.
      _(permissions from `CaseWorkflowFilterService.ActiveOnlyPermissions`)_
    * `CaseWorkflowFilterFilter`: Returns the Case Workflow Filters matching query builder JSON, keyset-paged and
      capped. _(permissions from `CaseWorkflowFilterService.ActiveOnlyPermissions`)_
    * `CaseWorkflowFilterCount`: Counts the Case Workflow Filters matching query builder JSON, optionally grouped by a
      field. _(permissions from `CaseWorkflowFilterService.ActiveOnlyPermissions`)_
    * `CaseWorkflowFilterListByWorkflowIdActiveOnly`: Lists active Case Workflow Filters for a parent Case Workflow that
      the caller holds a role grant on. _(permissions from `CaseWorkflowFilterService.ActiveOnlyPermissions`)_
    * `CaseWorkflowFilterListByWorkflowGuidActiveOnly`: Lists active Case Workflow Filters for a parent Case Workflow
      (by Guid) that the caller holds a role grant on. _(permissions from
      `CaseWorkflowFilterService.ActiveOnlyPermissions`)_
    * `CaseWorkflowFilterGet`: Returns a single Case Workflow Filter by Id. _(permissions from
      `CaseWorkflowFilterService.ActiveOnlyPermissions`)_
    * `CaseWorkflowFilterGetByGuid`: Returns a single Case Workflow Filter by Guid. _(permissions from
      `CaseWorkflowFilterService.ActiveOnlyPermissions`)_
    * `CaseWorkflowFilterValidate`: Validates a Case Workflow Filter without saving it and returns every failure. _(
      permissions from `CaseWorkflowFilterService.RequiredPermissions`)_
    * `CaseWorkflowFilterCreate`: Creates a Case Workflow Filter; calling twice creates two. **Write — confirmation
      required** _(permissions from `CaseWorkflowFilterService.RequiredPermissions`)_
    * `CaseWorkflowFilterUpdate`: Updates a Case Workflow Filter; overwrites, writes a version-audit row. **Write —
      confirmation required** _(permissions from `CaseWorkflowFilterService.RequiredPermissions`)_
    * `CaseWorkflowFilterDelete`: Soft-deletes a Case Workflow Filter; reversible only by direct database action.
      **Write — confirmation required** _(permissions from `CaseWorkflowFilterService.RequiredPermissions`)_
    * `CaseWorkflowList`: Lists Case Workflows visible to the caller's tenant, keyset-paged and capped. _(permissions
      from `CaseWorkflowService.RequiredPermissions`)_
    * `CompletionsGetByCaseWorkflowId`: Gets the payload field completions for the model behind a case workflow, by
      workflow Id. _(permissions from `CompletionsService.ByCaseWorkflowIdPermissions`)_
    * `CaseWorkflowStatusListByWorkflowGuid`: Lists Case Workflow Statuses for a parent Case Workflow (by Guid),
      including inactive ones. _(permissions from `CaseWorkflowStatusService.ListByWorkflowPermissions`)_
    * `CaseWorkflowFilterListVersions`: Lists the saved versions of one Case Workflow Filter, newest first and capped at
      the newest 200. _(permissions from `CaseWorkflowFilterVersionHistoryService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Case Workflow X Path Inspector (`case-workflow-x-path-inspector`)

- **Hierarchy Placement:** Level 4, child of Routing Extraction Supervisor
- **Semantic Persona:** Owns the case workflow x path slice and reads only; it never changes anything and is the safe
  default for any question about current state.
- **Semantic Routing Keywords:** case, workflow, path, inspector
- **Toolbox:**
    * `CaseWorkflowXPathList`: Lists Case Workflow XPath extractions visible to the caller's tenant, keyset-paged and
      capped. _(permissions from `CaseWorkflowXPathService.RequiredPermissions`)_
    * `CaseWorkflowXPathFilterFields`: Lists the fields a query builder JSON filter over Case WorkflowXPaths may use. _(
      permissions from `CaseWorkflowXPathService.RequiredPermissions`)_
    * `CaseWorkflowXPathFilter`: Returns the Case WorkflowXPaths matching query builder JSON, keyset-paged and capped.
      _(permissions from `CaseWorkflowXPathService.RequiredPermissions`)_
    * `CaseWorkflowXPathCount`: Counts the Case WorkflowXPaths matching query builder JSON, optionally grouped by a
      field. _(permissions from `CaseWorkflowXPathService.RequiredPermissions`)_
    * `CaseWorkflowXPathListByWorkflowIdActiveDrillOnly`: Lists active, Drill-enabled Case Workflow XPath extractions
      for a parent Case Workflow that the caller holds a role grant on. _(permissions from
      `CaseWorkflowXPathService.ActiveOnlyPermissions`)_
    * `CaseWorkflowXPathListByWorkflowGuidActiveDrillOnly`: Lists active, Drill-enabled Case Workflow XPath extractions
      for a parent Case Workflow (by Guid) that the caller holds a role grant on. _(permissions from
      `CaseWorkflowXPathService.ActiveOnlyPermissions`)_
    * `CaseWorkflowXPathFields`: Lists the fields of the workflow's model a Case Workflow XPath extraction may read,
      with whether each is flagged Archive Key. _(permissions from `CaseWorkflowXPathService.RequiredPermissions`)_
    * `CaseWorkflowXPathPreview`: Previews what a Case Workflow XPath source would extract from the newest archived
      transactions: coverage and sample values per member. _(permissions from
      `CaseWorkflowXPathService.RequiredPermissions`)_
    * `CaseWorkflowXPathGet`: Returns a single Case Workflow XPath extraction by Id. _(permissions from
      `CaseWorkflowXPathService.RequiredPermissions`)_
    * `CaseWorkflowXPathGetByGuid`: Returns a single Case Workflow XPath extraction by Id. _(permissions from
      `CaseWorkflowXPathService.RequiredPermissions`)_
    * `CaseWorkflowXPathListVersions`: Lists the saved versions of one Case Workflow XPath, newest first and capped at
      the newest 200. _(permissions from `CaseWorkflowXPathVersionHistoryService.RequiredPermissions`)_
    * `CaseWorkflowList`: Lists Case Workflows visible to the caller's tenant, keyset-paged and capped. _(permissions
      from `CaseWorkflowService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Case Workflow X Path Test Bench (`case-workflow-x-path-test-bench`)

- **Hierarchy Placement:** Level 4, child of Routing Extraction Supervisor
- **Semantic Persona:** Owns the case workflow x path slice and runs the side-effect-free rehearsals: validation, rule
  parsing and trial execution, so a change can be proven before it is made.
- **Semantic Routing Keywords:** case, workflow, path, test, bench
- **Toolbox:**
    * `CaseWorkflowXPathValidate`: Validates a Case WorkflowXPath without saving it and returns every failure. _(
      permissions from `CaseWorkflowXPathService.RequiredPermissions`)_
    * `CaseWorkflowList`: Lists Case Workflows visible to the caller's tenant, keyset-paged and capped. _(permissions
      from `CaseWorkflowService.RequiredPermissions`)_
    * `CaseWorkflowXPathList`: Lists Case Workflow XPath extractions visible to the caller's tenant, keyset-paged and
      capped. _(permissions from `CaseWorkflowXPathService.RequiredPermissions`)_
    * `CaseWorkflowXPathFields`: Lists the fields of the workflow's model a Case Workflow XPath extraction may read,
      with whether each is flagged Archive Key. _(permissions from `CaseWorkflowXPathService.RequiredPermissions`)_
    * `CaseWorkflowXPathPreview`: Previews what a Case Workflow XPath source would extract from the newest archived
      transactions: coverage and sample values per member. _(permissions from
      `CaseWorkflowXPathService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Case Workflow X Path Author (`case-workflow-x-path-author`)

- **Hierarchy Placement:** Level 4, child of Routing Extraction Supervisor
- **Semantic Persona:** Owns the case workflow x path slice and is the only agent that mutates this slice; every call
  needs explicit confirmation and, where the slice is preservation-managed, a pre-change snapshot.
- **Semantic Routing Keywords:** case, workflow, path, author
- **Toolbox:**
    * `CaseWorkflowXPathList`: Lists Case Workflow XPath extractions visible to the caller's tenant, keyset-paged and
      capped. _(permissions from `CaseWorkflowXPathService.RequiredPermissions`)_
    * `CaseWorkflowXPathFilterFields`: Lists the fields a query builder JSON filter over Case WorkflowXPaths may use. _(
      permissions from `CaseWorkflowXPathService.RequiredPermissions`)_
    * `CaseWorkflowXPathFilter`: Returns the Case WorkflowXPaths matching query builder JSON, keyset-paged and capped.
      _(permissions from `CaseWorkflowXPathService.RequiredPermissions`)_
    * `CaseWorkflowXPathCount`: Counts the Case WorkflowXPaths matching query builder JSON, optionally grouped by a
      field. _(permissions from `CaseWorkflowXPathService.RequiredPermissions`)_
    * `CaseWorkflowXPathListByWorkflowIdActiveDrillOnly`: Lists active, Drill-enabled Case Workflow XPath extractions
      for a parent Case Workflow that the caller holds a role grant on. _(permissions from
      `CaseWorkflowXPathService.ActiveOnlyPermissions`)_
    * `CaseWorkflowXPathListByWorkflowGuidActiveDrillOnly`: Lists active, Drill-enabled Case Workflow XPath extractions
      for a parent Case Workflow (by Guid) that the caller holds a role grant on. _(permissions from
      `CaseWorkflowXPathService.ActiveOnlyPermissions`)_
    * `CaseWorkflowXPathGet`: Returns a single Case Workflow XPath extraction by Id. _(permissions from
      `CaseWorkflowXPathService.RequiredPermissions`)_
    * `CaseWorkflowXPathGetByGuid`: Returns a single Case Workflow XPath extraction by Id. _(permissions from
      `CaseWorkflowXPathService.RequiredPermissions`)_
    * `CaseWorkflowXPathValidate`: Validates a Case WorkflowXPath without saving it and returns every failure. _(
      permissions from `CaseWorkflowXPathService.RequiredPermissions`)_
    * `CaseWorkflowXPathCreate`: Creates a Case Workflow XPath extraction; calling twice creates two. **Write —
      confirmation required** _(permissions from `CaseWorkflowXPathService.RequiredPermissions`)_
    * `CaseWorkflowXPathUpdate`: Updates a Case Workflow XPath extraction; overwrites, writes a version-audit row.
      **Write — confirmation required** _(permissions from `CaseWorkflowXPathService.RequiredPermissions`)_
    * `CaseWorkflowXPathDelete`: Soft-deletes a Case Workflow XPath extraction; reversible only by direct database
      action. **Write — confirmation required** _(permissions from `CaseWorkflowXPathService.RequiredPermissions`)_
    * `CaseWorkflowList`: Lists Case Workflows visible to the caller's tenant, keyset-paged and capped. _(permissions
      from `CaseWorkflowService.RequiredPermissions`)_
    * `CaseWorkflowXPathFields`: Lists the fields of the workflow's model a Case Workflow XPath extraction may read,
      with whether each is flagged Archive Key. _(permissions from `CaseWorkflowXPathService.RequiredPermissions`)_
    * `CaseWorkflowXPathPreview`: Previews what a Case Workflow XPath source would extract from the newest archived
      transactions: coverage and sample values per member. _(permissions from
      `CaseWorkflowXPathService.RequiredPermissions`)_
    * `CaseWorkflowXPathListVersions`: Lists the saved versions of one Case Workflow XPath, newest first and capped at
      the newest 200. _(permissions from `CaseWorkflowXPathVersionHistoryService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Routing Status Supervisor

- **Hierarchy Placement:** Level 3, child of Case Workflow Governance
- **Semantic Persona:** Routes within the routing status slice of case workflow governance. Holds no tools; it exists so
  the domain above it chooses between a handful of coherent specialists rather than dozens of leaves.
- **Semantic Routing Keywords:** routing status, case, workflow, status, priority
- **Toolbox:** none — routes to 7 leaf agents covering 32 tools
- **Downstream Dependencies:** `case-workflow-status-inspector-1`, `case-workflow-status-inspector-2`,
  `case-workflow-status-test-bench`, `case-workflow-status-author`, `case-workflow-priority`,
  `case-workflow-checklist-author`, `case-workflow-checklist-item-author`

#### Case Workflow Status Inspector 1 (`case-workflow-status-inspector-1`)

- **Hierarchy Placement:** Level 4, child of Routing Status Supervisor
- **Semantic Persona:** Owns the case workflow status slice end to end, which is small enough that reads and writes stay
  with one agent.
- **Semantic Routing Keywords:** case, workflow, status, inspector, 1
- **Toolbox:**
    * `CaseWorkflowStatusList`: Lists Case Workflow Statuses visible to the caller's tenant, keyset-paged and capped. _(
      permissions from `CaseWorkflowStatusService.RequiredPermissions`)_
    * `CaseWorkflowStatusFilterFields`: Lists the fields a query builder JSON filter over Case Workflow Statuses may
      use. _(permissions from `CaseWorkflowStatusService.RequiredPermissions`)_
    * `CaseWorkflowStatusFilter`: Returns the Case Workflow Statuses matching query builder JSON, keyset-paged and
      capped. _(permissions from `CaseWorkflowStatusService.RequiredPermissions`)_
    * `CaseWorkflowStatusCount`: Counts the Case Workflow Statuses matching query builder JSON, optionally grouped by a
      field. _(permissions from `CaseWorkflowStatusService.RequiredPermissions`)_
    * `CaseWorkflowStatusListByWorkflowGuid`: Lists Case Workflow Statuses for a parent Case Workflow (by Guid),
      including inactive ones. _(permissions from `CaseWorkflowStatusService.ListByWorkflowPermissions`)_
    * `CaseWorkflowStatusListByWorkflowIdActiveOnly`: Lists active Case Workflow Statuses for a parent Case Workflow
      that the caller holds a role grant on. _(permissions from `CaseWorkflowStatusService.ActiveOnlyPermissions`)_
    * `CaseWorkflowStatusListByWorkflowGuidActiveOnly`: Lists active Case Workflow Statuses for a parent Case Workflow
      (by Guid) that the caller holds a role grant on. _(permissions from
      `CaseWorkflowStatusService.ActiveOnlyPermissions`)_
    * `CaseWorkflowStatusListVersions`: Lists the saved versions of one Case Workflow Status, newest first and capped at
      the newest 200. _(permissions from `CaseWorkflowStatusVersionHistoryService.RequiredPermissions`)_
    * `CaseWorkflowList`: Lists Case Workflows visible to the caller's tenant, keyset-paged and capped. _(permissions
      from `CaseWorkflowService.RequiredPermissions`)_
    * `CaseWorkflowChecklistListByCaseWorkflowStatusId`: Lists the checklists carried by a Case Workflow Status, ordered
      by Priority ascending then name. _(permissions from `CaseWorkflowChecklistService.RequiredPermissions`)_
    * `CaseWorkflowChecklistItemListByCaseWorkflowId`: Lists the checklist items of the statuses of a Case Workflow,
      ordered by priority. _(permissions from `CaseWorkflowChecklistItemService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Case Workflow Status Inspector 2 (`case-workflow-status-inspector-2`)

- **Hierarchy Placement:** Level 4, child of Routing Status Supervisor
- **Semantic Persona:** Owns the case workflow status slice end to end, which is small enough that reads and writes stay
  with one agent.
- **Semantic Routing Keywords:** case, workflow, status, inspector, 2
- **Toolbox:**
    * `CaseWorkflowStatusGet`: Returns a single Case Workflow Status by Id. _(permissions from
      `CaseWorkflowStatusService.RequiredPermissions`)_
    * `CaseWorkflowStatusGetByGuid`: Returns a single Case Workflow Status by Id. _(permissions from
      `CaseWorkflowStatusService.RequiredPermissions`)_
    * `CaseWorkflowList`: Lists Case Workflows visible to the caller's tenant, keyset-paged and capped. _(permissions
      from `CaseWorkflowService.RequiredPermissions`)_
    * `CaseWorkflowStatusList`: Lists Case Workflow Statuses visible to the caller's tenant, keyset-paged and capped. _(
      permissions from `CaseWorkflowStatusService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Case Workflow Status Test Bench (`case-workflow-status-test-bench`)

- **Hierarchy Placement:** Level 4, child of Routing Status Supervisor
- **Semantic Persona:** Owns the case workflow status slice and runs the side-effect-free rehearsals: validation, rule
  parsing and trial execution, so a change can be proven before it is made.
- **Semantic Routing Keywords:** case, workflow, status, test, bench
- **Toolbox:**
    * `CaseWorkflowStatusValidate`: Validates a Case Workflow Status without saving it and returns every failure. _(
      permissions from `CaseWorkflowStatusService.RequiredPermissions`)_
    * `CaseWorkflowList`: Lists Case Workflows visible to the caller's tenant, keyset-paged and capped. _(permissions
      from `CaseWorkflowService.RequiredPermissions`)_
    * `CaseWorkflowStatusList`: Lists Case Workflow Statuses visible to the caller's tenant, keyset-paged and capped. _(
      permissions from `CaseWorkflowStatusService.RequiredPermissions`)_
    * `CaseWorkflowDisplayExecutionTestSql`: Tries the SQL of a Form, Display, Macro, Action or Status against a case
      without saving it, returning the columns and first rows or why it was refused. Needs the case workflow SQL
      authoring permission. _(permissions from `CaseSqlGuard.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Case Workflow Status Author (`case-workflow-status-author`)

- **Hierarchy Placement:** Level 4, child of Routing Status Supervisor
- **Semantic Persona:** Owns the case workflow status slice and is the only agent that mutates this slice; every call
  needs explicit confirmation and, where the slice is preservation-managed, a pre-change snapshot.
- **Semantic Routing Keywords:** case, workflow, status, author
- **Toolbox:**
    * `CaseWorkflowStatusList`: Lists Case Workflow Statuses visible to the caller's tenant, keyset-paged and capped. _(
      permissions from `CaseWorkflowStatusService.RequiredPermissions`)_
    * `CaseWorkflowStatusFilterFields`: Lists the fields a query builder JSON filter over Case Workflow Statuses may
      use. _(permissions from `CaseWorkflowStatusService.RequiredPermissions`)_
    * `CaseWorkflowStatusFilter`: Returns the Case Workflow Statuses matching query builder JSON, keyset-paged and
      capped. _(permissions from `CaseWorkflowStatusService.RequiredPermissions`)_
    * `CaseWorkflowStatusCount`: Counts the Case Workflow Statuses matching query builder JSON, optionally grouped by a
      field. _(permissions from `CaseWorkflowStatusService.RequiredPermissions`)_
    * `CaseWorkflowStatusListByWorkflowGuid`: Lists Case Workflow Statuses for a parent Case Workflow (by Guid),
      including inactive ones. _(permissions from `CaseWorkflowStatusService.ListByWorkflowPermissions`)_
    * `CaseWorkflowStatusListByWorkflowIdActiveOnly`: Lists active Case Workflow Statuses for a parent Case Workflow
      that the caller holds a role grant on. _(permissions from `CaseWorkflowStatusService.ActiveOnlyPermissions`)_
    * `CaseWorkflowStatusListByWorkflowGuidActiveOnly`: Lists active Case Workflow Statuses for a parent Case Workflow
      (by Guid) that the caller holds a role grant on. _(permissions from
      `CaseWorkflowStatusService.ActiveOnlyPermissions`)_
    * `CaseWorkflowStatusGet`: Returns a single Case Workflow Status by Id. _(permissions from
      `CaseWorkflowStatusService.RequiredPermissions`)_
    * `CaseWorkflowStatusGetByGuid`: Returns a single Case Workflow Status by Id. _(permissions from
      `CaseWorkflowStatusService.RequiredPermissions`)_
    * `CaseWorkflowStatusValidate`: Validates a Case Workflow Status without saving it and returns every failure. _(
      permissions from `CaseWorkflowStatusService.RequiredPermissions`)_
    * `CaseWorkflowStatusCreate`: Creates a Case Workflow Status; calling twice creates two. **Write — confirmation
      required** _(permissions from `CaseWorkflowStatusService.RequiredPermissions`)_
    * `CaseWorkflowStatusUpdate`: Updates a Case Workflow Status; overwrites, writes a version-audit row. **Write —
      confirmation required** _(permissions from `CaseWorkflowStatusService.RequiredPermissions`)_
    * `CaseWorkflowStatusDelete`: Soft-deletes a Case Workflow Status; reversible only by direct database action.
      **Write — confirmation required** _(permissions from `CaseWorkflowStatusService.RequiredPermissions`)_
    * `CaseWorkflowList`: Lists Case Workflows visible to the caller's tenant, keyset-paged and capped. _(permissions
      from `CaseWorkflowService.RequiredPermissions`)_
    * `CaseWorkflowChecklistListByCaseWorkflowStatusId`: Lists the checklists carried by a Case Workflow Status, ordered
      by Priority ascending then name. _(permissions from `CaseWorkflowChecklistService.RequiredPermissions`)_
    * `CaseWorkflowStatusListVersions`: Lists the saved versions of one Case Workflow Status, newest first and capped at
      the newest 200. _(permissions from `CaseWorkflowStatusVersionHistoryService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Case Workflow Checklist Author (`case-workflow-checklist-author`)

- **Hierarchy Placement:** Level 4, child of Routing Status Supervisor
- **Semantic Persona:** Owns the case workflow checklist slice, the named checklists a case workflow status carries,
  ordered by priority, and is the only agent that mutates this slice; every call needs explicit confirmation and, where
  the slice is preservation-managed, a pre-change snapshot. Every item shown on a case in the status must be ticked
  before the case can leave the status or be closed.
- **Semantic Routing Keywords:** case, workflow, checklist, author
- **Toolbox:**
    * `CaseWorkflowChecklistList`: Lists every Case Workflow checklist visible to the caller's tenant, ordered by
      Priority ascending then name. _(permissions from `CaseWorkflowChecklistService.RequiredPermissions`)_
    * `CaseWorkflowChecklistListByCaseWorkflowStatusId`: Lists the checklists carried by a Case Workflow Status, ordered
      by Priority ascending then name. _(permissions from `CaseWorkflowChecklistService.RequiredPermissions`)_
    * `CaseWorkflowChecklistGet`: Returns one Case Workflow checklist by Id. _(permissions from
      `CaseWorkflowChecklistService.RequiredPermissions`)_
    * `CaseWorkflowChecklistValidate`: Runs every check a create or update of a Case Workflow checklist would run,
      storing nothing. _(permissions from `CaseWorkflowChecklistService.RequiredPermissions`)_
    * `CaseWorkflowChecklistListVersions`: Lists the saved versions of one Case Workflow Checklist, newest first and
      capped at the newest 200. _(permissions from `CaseWorkflowChecklistVersionHistoryService.RequiredPermissions`)_
    * `CaseWorkflowChecklistCreate`: Creates a Case Workflow checklist carried by one Case Workflow Status. Every item
      shown on a case in the status must be ticked before the case can leave the status or be closed. **Write —
      confirmation required** _(permissions from `CaseWorkflowChecklistService.RequiredPermissions`)_
    * `CaseWorkflowChecklistUpdate`: Updates a Case Workflow checklist; the status that carries it cannot be changed.
      **Write — confirmation required** _(permissions from `CaseWorkflowChecklistService.RequiredPermissions`)_
    * `CaseWorkflowChecklistDelete`: Soft-deletes a Case Workflow checklist; reversible only by direct database action.
      **Write — confirmation required** _(permissions from `CaseWorkflowChecklistService.RequiredPermissions`)_
    * `CaseWorkflowList`: Lists Case Workflows visible to the caller's tenant, keyset-paged and capped. _(permissions
      from `CaseWorkflowService.RequiredPermissions`)_
    * `CaseWorkflowStatusListByWorkflowGuid`: Lists Case Workflow Statuses for a parent Case Workflow (by Guid),
      including inactive ones. _(permissions from `CaseWorkflowStatusService.ListByWorkflowPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Case Workflow Checklist Item Author (`case-workflow-checklist-item-author`)

- **Hierarchy Placement:** Level 4, child of Routing Status Supervisor
- **Semantic Persona:** Owns the case workflow checklist item slice, the items of a checklist, each with a priority and
  an optional show condition, validate condition and SLA in minutes, and is the only agent that mutates this slice;
  every call needs explicit confirmation and, where the slice is preservation-managed, a pre-change snapshot. Show and
  validate SQL must each return one boolean, may use only the case id and case key value, and need their own permission
  to write; a condition is tried with the test operation before it is relied on.
- **Semantic Routing Keywords:** case, workflow, checklist, item, author
- **Toolbox:**
    * `CaseWorkflowChecklistItemList`: Lists every Case Workflow checklist item visible to the caller's tenant, ordered
      by priority. _(permissions from `CaseWorkflowChecklistItemService.RequiredPermissions`)_
    * `CaseWorkflowChecklistItemListByCaseWorkflowId`: Lists the checklist items of the statuses of a Case Workflow,
      ordered by priority. _(permissions from `CaseWorkflowChecklistItemService.RequiredPermissions`)_
    * `CaseWorkflowChecklistItemListByCaseWorkflowChecklistGuid`: Lists the items of one Case Workflow checklist,
      ordered by priority. _(permissions from `CaseWorkflowChecklistItemService.RequiredPermissions`)_
    * `CaseWorkflowChecklistItemGet`: Returns one Case Workflow checklist item by Id. _(permissions from
      `CaseWorkflowChecklistItemService.RequiredPermissions`)_
    * `CaseWorkflowChecklistItemValidate`: Runs every check a create or update of a Case Workflow checklist item would
      run, storing nothing. _(permissions from `CaseWorkflowChecklistItemService.RequiredPermissions`)_
    * `CaseWorkflowChecklistItemTest`: Tries the show or validate SQL of a saved Case Workflow checklist item against a
      case without ticking anything, and reports whether it passed, why not and how long it took. _(permissions from
      `CaseWorkflowChecklistItemService.RequiredPermissions`)_
    * `CaseWorkflowChecklistItemListVersions`: Lists the saved versions of one Case Workflow Checklist Item, newest
      first and capped at the newest 200. _(permissions from
      `CaseWorkflowChecklistItemVersionHistoryService.RequiredPermissions`)_
    * `CaseWorkflowChecklistItemCreate`: Creates a Case Workflow checklist item: a name and priority with an optional
      show SQL, validate SQL and SLA in minutes. Any SQL also needs the SQL authoring permission. **Write — confirmation
      required** _(permissions from `CaseWorkflowChecklistItemService.RequiredPermissions`)_
    * `CaseWorkflowChecklistItemUpdate`: Updates a Case Workflow checklist item. Changing its show or validate SQL also
      needs the SQL authoring permission. **Write — confirmation required** _(permissions from
      `CaseWorkflowChecklistItemService.RequiredPermissions`)_
    * `CaseWorkflowChecklistItemDelete`: Soft-deletes a Case Workflow checklist item; reversible only by direct database
      action. **Write — confirmation required** _(permissions from
      `CaseWorkflowChecklistItemService.RequiredPermissions`)_
    * `CaseWorkflowList`: Lists Case Workflows visible to the caller's tenant, keyset-paged and capped. _(permissions
      from `CaseWorkflowService.RequiredPermissions`)_
    * `CaseWorkflowStatusListByWorkflowGuid`: Lists Case Workflow Statuses for a parent Case Workflow (by Guid),
      including inactive ones. _(permissions from `CaseWorkflowStatusService.ListByWorkflowPermissions`)_
    * `CaseWorkflowChecklistListByCaseWorkflowStatusId`: Lists the checklists carried by a Case Workflow Status, ordered
      by Priority ascending then name. _(permissions from `CaseWorkflowChecklistService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Case Workflow Priority (`case-workflow-priority`)

- **Hierarchy Placement:** Level 4, child of Routing Status Supervisor
- **Semantic Persona:** Owns the case workflow priority slice end to end, which is small enough that reads and writes
  stay with one agent.
- **Semantic Routing Keywords:** case, workflow, priority
- **Toolbox:**
    * `CaseWorkflowPriorityList`: Lists the fixed Case priority levels (High, Medium, Low) -- the same for every Case
      Workflow and every tenant. _(permissions from `CaseWorkflowPriorityService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

---

## Analytics Reporting (`data-analyst`)

#### Analytics Reporting

- **Hierarchy Placement:** Level 2, child of Jooby
- **Semantic Persona:** Owns the visualisation registry with the role grants that decide who sees it and its tiles and
  parameters, its datasources and parameters, and the graph registry with its edges. Produces and governs the reporting
  surface, and reads detection output without ever altering it.
- **Semantic Routing Keywords:** visualisation, dashboard, chart, report, datasource, parameter, series, directory
- **Toolbox:** none — routes to 3 supervisors and 2 leaf agents covering 71 tools
- **Downstream Dependencies:** `data-analyst.visualisation.definition`, `data-analyst.visualisation.parameters`,
  `data-analyst.visualisation.registry`, `graph-registry-author`, `graph-edge-author`

#### Visualisation Definition Supervisor

- **Hierarchy Placement:** Level 3, child of Analytics Reporting
- **Semantic Persona:** Routes within the visualisation definition slice of analytics reporting. Holds no tools; it
  exists so the domain above it chooses between a handful of coherent specialists rather than dozens of leaves.
- **Semantic Routing Keywords:** visualisation definition, visualisation, registry, role, datasource, command,
  execution, series
- **Toolbox:** none — routes to 4 leaf agents covering 20 tools
- **Downstream Dependencies:** `visualisation-registry-inspector`, `visualisation-registry-test-bench`,
  `visualisation-registry-author`, `visualisation-role-grants-and-execution`

#### Visualisation Registry Inspector (`visualisation-registry-inspector`)

- **Hierarchy Placement:** Level 4, child of Visualisation Definition Supervisor
- **Semantic Persona:** Owns the visualisation registry slice and reads only; it never changes anything and is the safe
  default for any question about current state.
- **Semantic Routing Keywords:** visualisation, registry, inspector
- **Toolbox:**
    * `VisualisationRegistryList`: Lists Visualisation Registries visible to the caller's tenant, keyset-paged and
      capped. _(permissions from `VisualisationRegistryService.ListPermissions`)_
    * `VisualisationRegistryFilterFields`: Lists the fields a query builder JSON filter over Visualisation Registrys may
      use. _(permissions from `VisualisationRegistryService.ListPermissions`)_
    * `VisualisationRegistryFilter`: Returns the Visualisation Registrys matching query builder JSON, keyset-paged and
      capped. _(permissions from `VisualisationRegistryService.ListPermissions`)_
    * `VisualisationRegistryCount`: Counts the Visualisation Registrys matching query builder JSON, optionally grouped
      by a field. _(permissions from `VisualisationRegistryService.ListPermissions`)_
    * `VisualisationRegistryGet`: Returns a single Visualisation Registry by Id. _(permissions from
      `VisualisationRegistryService.ReadPermissions`)_
    * `VisualisationRegistryGetByGuid`: Returns a single Visualisation Registry by Id. _(permissions from
      `VisualisationRegistryService.ReadPermissions`)_
    * `VisualisationRegistryGetByGuidActiveOnly`: Returns a single active Visualisation Registry by Guid, for embedded
      recall, provided the caller holds a role grant on it. _(permissions from
      `VisualisationRegistryService.ReadPermissions`)_
    * `VisualisationRegistryListByShowInDirectory`: Lists active Visualisation Registries shown in the Directory that
      the
      caller holds a role grant on. _(permissions from `VisualisationRegistryService.DirectoryPermissions`)_
    * `VisualisationRegistryGetDirectorySummary`: Summarises each active Visualisation Registry shown in the Directory
      that the caller holds a role grant on: how many datasources and parameters it has, the display kinds it uses, and
      how often it ran, failed and was slow in the recent window, with the last run and who ran it. _(permissions from
      `VisualisationRegistryService.DirectoryPermissions`)_
    * `VisualisationRegistryListVersions`: Lists the saved versions of one Visualisation Registry, newest first and
      capped at the newest 200. _(permissions from `VisualisationRegistryVersionHistoryService.RequiredPermissions`)_
    * `VisualisationRegistryDatasourceGetByVisualisationRegistryId`: Lists Datasources belonging to a given
      Visualisation Registry, scoped to the caller's tenant. _(permissions from
      `VisualisationRegistryDatasourceService.ReadByParentPermissions`)_
    * `VisualisationRegistryParameterGetByVisualisationRegistryId`: Lists the Parameters belonging to a given
      Visualisation Registry, ordered by Id, scoped to the caller's tenant. _(permissions from
      `VisualisationRegistryParameterService.ActiveOnlyPermissions`)_
    * `VisualisationRegistryRoleListByVisualisationRegistryGuid`: Lists the Role grants for a Visualisation Registry. _(
      permissions from `VisualisationRegistryRoleService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Visualisation Registry Test Bench (`visualisation-registry-test-bench`)

- **Hierarchy Placement:** Level 4, child of Visualisation Definition Supervisor
- **Semantic Persona:** Owns the visualisation registry slice and runs the side-effect-free rehearsals: validation, rule
  parsing and trial execution, so a change can be proven before it is made.
- **Semantic Routing Keywords:** visualisation, registry, test, bench
- **Toolbox:**
    * `VisualisationRegistryValidate`: Validates a Visualisation Registry without saving it and returns every failure.
      _(permissions from `VisualisationRegistryService.WritePermissions`)_
    * `VisualisationRegistryList`: Lists Visualisation Registries visible to the caller's tenant, keyset-paged and
      capped. _(permissions from `VisualisationRegistryService.ListPermissions`)_
    * `VisualisationRegistryGet`: Returns a single Visualisation Registry by Id. _(permissions from
      `VisualisationRegistryService.ReadPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Visualisation Registry Author (`visualisation-registry-author`)

- **Hierarchy Placement:** Level 4, child of Visualisation Definition Supervisor
- **Semantic Persona:** Owns the visualisation registry slice, including the default dashboards of the report library
  (whether the tenant has been given them, giving them once and resetting them), and is the only agent that mutates
  this slice; every call needs explicit confirmation and, where the slice is preservation-managed, a pre-change
  snapshot.
- **Semantic Routing Keywords:** visualisation, registry, author, default dashboards, report library, provision, reset
- **Toolbox:**
    * `VisualisationRegistryList`: Lists Visualisation Registries visible to the caller's tenant, keyset-paged and
      capped. _(permissions from `VisualisationRegistryService.ListPermissions`)_
    * `VisualisationRegistryFilterFields`: Lists the fields a query builder JSON filter over Visualisation Registrys may
      use. _(permissions from `VisualisationRegistryService.ListPermissions`)_
    * `VisualisationRegistryFilter`: Returns the Visualisation Registrys matching query builder JSON, keyset-paged and
      capped. _(permissions from `VisualisationRegistryService.ListPermissions`)_
    * `VisualisationRegistryCount`: Counts the Visualisation Registrys matching query builder JSON, optionally grouped
      by a field. _(permissions from `VisualisationRegistryService.ListPermissions`)_
    * `VisualisationRegistryGet`: Returns a single Visualisation Registry by Id. _(permissions from
      `VisualisationRegistryService.ReadPermissions`)_
    * `VisualisationRegistryGetByGuid`: Returns a single Visualisation Registry by Id. _(permissions from
      `VisualisationRegistryService.ReadPermissions`)_
    * `VisualisationRegistryGetByGuidActiveOnly`: Returns a single active Visualisation Registry by Guid, for embedded
      recall, provided the caller holds a role grant on it. _(permissions from
      `VisualisationRegistryService.ReadPermissions`)_
    * `VisualisationRegistryListByShowInDirectory`: Lists active Visualisation Registries shown in the Directory that
      the
      caller holds a role grant on. _(permissions from `VisualisationRegistryService.DirectoryPermissions`)_
    * `VisualisationRegistryValidate`: Validates a Visualisation Registry without saving it and returns every failure.
      _(permissions from `VisualisationRegistryService.WritePermissions`)_
    * `VisualisationRegistryCreate`: Creates a Visualisation Registry; calling twice creates two. **Write — confirmation
      required** _(permissions from `VisualisationRegistryService.WritePermissions`)_
    * `VisualisationRegistryUpdate`: Updates a Visualisation Registry; overwrites, writes a version-audit row. **Write —
      confirmation required** _(permissions from `VisualisationRegistryService.WritePermissions`)_
    * `VisualisationRegistryDelete`: Soft-deletes a Visualisation Registry; reversible only by direct database action.
      **Write — confirmation required** _(permissions from `VisualisationRegistryService.WritePermissions`)_
    * `DefaultProvisionVisualisationState`: Returns whether the default dashboards of the report library have been
      provisioned for the tenant, who did it and when, and what a reset would do: how many are still as shipped, how
      many a person has changed and how many are missing. Changes nothing. _(permissions from
      `DefaultProvisionService.VisualisationStateRequiredPermissions`)_
    * `DefaultProvisionVisualisationProvision`: Copies the default dashboards of the report library into the tenant,
      once. The copies are granted to the caller's own role. A tenant that has already been provisioned cannot be
      provisioned again and must reset instead. Nothing is removed. **Write — confirmation required** _(permissions from
      `DefaultProvisionService.VisualisationRequiredPermissions`)_
    * `DefaultProvisionVisualisationReset`: Brings the tenant's provisioned default dashboards back to what the platform
      ships. Unchanged default dashboards are replaced with a fresh copy, a default dashboard a person changed is kept
      as the tenant's own renamed copy with a fresh default beside it, so nothing a person changed is lost, deleted
      defaults come back, and a dashboard a person created is never touched. Only for a tenant that has already been
      provisioned. **Write — confirmation required** _(permissions from
      `DefaultProvisionService.VisualisationRequiredPermissions`)_
    * `VisualisationRegistryDatasourceGetByVisualisationRegistryId`: Lists Datasources belonging to a given
      Visualisation Registry, scoped to the caller's tenant. _(permissions from
      `VisualisationRegistryDatasourceService.ReadByParentPermissions`)_
    * `VisualisationRegistryRoleListByVisualisationRegistryGuid`: Lists the Role grants for a Visualisation Registry. _(
      permissions from `VisualisationRegistryRoleService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Visualisation Role Grants and Execution (`visualisation-role-grants-and-execution`)

- **Hierarchy Placement:** Level 4, child of Visualisation Definition Supervisor
- **Semantic Persona:** Owns the visualisation role grants and execution slice end to end, which is small enough that
  reads and writes stay with one agent. It holds 2 mutating tools, so a confirmation is required before any of them
  runs.
- **Semantic Routing Keywords:** visualisation, registry, role, datasource, command, execution, series
- **Toolbox:**
    * `VisualisationRegistryRoleListByVisualisationRegistryGuid`: Lists the Role grants for a Visualisation Registry. _(
      permissions from `VisualisationRegistryRoleService.RequiredPermissions`)_
    * `VisualisationRegistryRoleCreate`: Grants a Role access to a Visualisation Registry; calling twice creates two
      grants. **Write — confirmation required** _(permissions from
      `VisualisationRegistryRoleService.RequiredPermissions`)_
    * `VisualisationRegistryRoleDelete`: Removes a Role's grant on a Visualisation Registry; reversible only by direct
      database action. **Write — confirmation required** _(permissions from
      `VisualisationRegistryRoleService.RequiredPermissions`)_
    * `VisualisationRegistryDatasourceCommandExecutionExecute`: Executes a Visualisation Registry Datasource command
      with caller-supplied parameter values and returns its rows. _(permissions from
      `VisualisationRegistryDatasourceCommandExecutionService.RequiredPermissions`)_
    * `VisualisationRegistryDatasourceCommandExecutionCard`: Returns the card for a Visualisation Registry Datasource
      the
      caller may see: its chart drawn as an SVG, the rows only when its grid is on, and its state. _(permissions from
      `VisualisationRegistryDatasourceCommandExecutionService.RequiredPermissions`)_
    * `VisualisationRegistryDatasourceSeriesListByVisualisationRegistryDatasourceId`: Lists the series definitions (name
      and inferred data type of each SQL result column) of a Visualisation Registry Datasource; server-derived, never
      user-created. _(permissions from `VisualisationRegistryDatasourceSeriesService.RequiredPermissions`)_
    * `VisualisationRegistryList`: Lists Visualisation Registries visible to the caller's tenant, keyset-paged and
      capped. _(permissions from `VisualisationRegistryService.ListPermissions`)_
    * `RoleRegistryList`: Lists Roles visible to the caller's tenant, keyset-paged and capped. _(permissions from
      `RoleRegistryService.ListPermissions`)_
    * `VisualisationRegistryDatasourceGetByVisualisationRegistryId`: Lists Datasources belonging to a given
      Visualisation Registry, scoped to the caller's tenant. _(permissions from
      `VisualisationRegistryDatasourceService.ReadByParentPermissions`)_
    * `VisualisationRegistryParameterGetByVisualisationRegistryId`: Lists the Parameters belonging to a given
      Visualisation Registry, ordered by Id, scoped to the caller's tenant. _(permissions from
      `VisualisationRegistryParameterService.ActiveOnlyPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Visualisation Parameters Supervisor

- **Hierarchy Placement:** Level 3, child of Analytics Reporting
- **Semantic Persona:** Routes within the visualisation parameters slice of analytics reporting. Holds no tools; it
  exists so the domain above it chooses between a handful of coherent specialists rather than dozens of leaves.
- **Semantic Routing Keywords:** visualisation parameters, visualisation, registry, parameter
- **Toolbox:** none — routes to 3 leaf agents covering 12 tools
- **Downstream Dependencies:** `visualisation-registry-parameter-inspector`,
  `visualisation-registry-parameter-test-bench`, `visualisation-registry-parameter-author`

#### Visualisation Registry Parameter Inspector (`visualisation-registry-parameter-inspector`)

- **Hierarchy Placement:** Level 4, child of Visualisation Parameters Supervisor
- **Semantic Persona:** Owns the visualisation registry parameter slice and reads only; it never changes anything and is
  the safe default for any question about current state.
- **Semantic Routing Keywords:** visualisation, registry, parameter, inspector
- **Toolbox:**
    * `VisualisationRegistryParameterList`: Lists Visualisation Registry Parameters for the caller's tenant,
      keyset-paged and capped. _(permissions from `VisualisationRegistryParameterService.RequiredPermissions`)_
    * `VisualisationRegistryParameterFilterFields`: Lists the fields a query builder JSON filter over Visualisation
      Registry Parameters may use. _(permissions from `VisualisationRegistryParameterService.RequiredPermissions`)_
    * `VisualisationRegistryParameterFilter`: Returns the Visualisation Registry Parameters matching query builder JSON,
      keyset-paged and capped. _(permissions from `VisualisationRegistryParameterService.RequiredPermissions`)_
    * `VisualisationRegistryParameterCount`: Counts the Visualisation Registry Parameters matching query builder JSON,
      optionally grouped by a field. _(permissions from `VisualisationRegistryParameterService.RequiredPermissions`)_
    * `VisualisationRegistryParameterGet`: Returns one Visualisation Registry Parameter by its id, scoped to the
      caller's tenant. _(permissions from `VisualisationRegistryParameterService.RequiredPermissions`)_
    * `VisualisationRegistryParameterGetByGuid`: Returns one Visualisation Registry Parameter by its id, scoped to the
      caller's tenant. _(permissions from `VisualisationRegistryParameterService.RequiredPermissions`)_
    * `VisualisationRegistryParameterGetByVisualisationRegistryId`: Lists the Parameters belonging to a given
      Visualisation Registry, ordered by Id, scoped to the caller's tenant. _(permissions from
      `VisualisationRegistryParameterService.ActiveOnlyPermissions`)_
    * `VisualisationRegistryParameterGetByVisualisationRegistryIdActiveOnly`: Lists the active Parameters belonging to a
      given Visualisation Registry when the caller holds a role granted on that Visualisation Registry, scoped to the
      caller's tenant. _(permissions
      from `VisualisationRegistryParameterService.ActiveOnlyPermissions`)_
    * `VisualisationRegistryParameterListVersions`: Lists the saved versions of one Visualisation Registry Parameter,
      newest first and capped at the newest 200. _(permissions from
      `VisualisationRegistryParameterVersionHistoryService.RequiredPermissions`)_
    * `VisualisationRegistryList`: Lists Visualisation Registries visible to the caller's tenant, keyset-paged and
      capped. _(permissions from `VisualisationRegistryService.ListPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Visualisation Registry Parameter Test Bench (`visualisation-registry-parameter-test-bench`)

- **Hierarchy Placement:** Level 4, child of Visualisation Parameters Supervisor
- **Semantic Persona:** Owns the visualisation registry parameter slice and runs the side-effect-free rehearsals:
  validation, rule parsing and trial execution, so a change can be proven before it is made.
- **Semantic Routing Keywords:** visualisation, registry, parameter, test, bench
- **Toolbox:**
    * `VisualisationRegistryParameterValidate`: Validates a Visualisation Registry Parameter without saving it and
      returns every failure. _(permissions from `VisualisationRegistryParameterService.RequiredPermissions`)_
    * `VisualisationRegistryList`: Lists Visualisation Registries visible to the caller's tenant, keyset-paged and
      capped. _(permissions from `VisualisationRegistryService.ListPermissions`)_
    * `VisualisationRegistryParameterGetByVisualisationRegistryId`: Lists the Parameters belonging to a given
      Visualisation Registry, ordered by Id, scoped to the caller's tenant. _(permissions from
      `VisualisationRegistryParameterService.ActiveOnlyPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Visualisation Registry Parameter Author (`visualisation-registry-parameter-author`)

- **Hierarchy Placement:** Level 4, child of Visualisation Parameters Supervisor
- **Semantic Persona:** Owns the visualisation registry parameter slice and is the only agent that mutates this slice;
  every call needs explicit confirmation and, where the slice is preservation-managed, a pre-change snapshot.
- **Semantic Routing Keywords:** visualisation, registry, parameter, author
- **Toolbox:**
    * `VisualisationRegistryParameterList`: Lists Visualisation Registry Parameters for the caller's tenant,
      keyset-paged and capped. _(permissions from `VisualisationRegistryParameterService.RequiredPermissions`)_
    * `VisualisationRegistryParameterFilterFields`: Lists the fields a query builder JSON filter over Visualisation
      Registry Parameters may use. _(permissions from `VisualisationRegistryParameterService.RequiredPermissions`)_
    * `VisualisationRegistryParameterFilter`: Returns the Visualisation Registry Parameters matching query builder JSON,
      keyset-paged and capped. _(permissions from `VisualisationRegistryParameterService.RequiredPermissions`)_
    * `VisualisationRegistryParameterCount`: Counts the Visualisation Registry Parameters matching query builder JSON,
      optionally grouped by a field. _(permissions from `VisualisationRegistryParameterService.RequiredPermissions`)_
    * `VisualisationRegistryParameterGet`: Returns one Visualisation Registry Parameter by its id, scoped to the
      caller's tenant. _(permissions from `VisualisationRegistryParameterService.RequiredPermissions`)_
    * `VisualisationRegistryParameterGetByGuid`: Returns one Visualisation Registry Parameter by its id, scoped to the
      caller's tenant. _(permissions from `VisualisationRegistryParameterService.RequiredPermissions`)_
    * `VisualisationRegistryParameterGetByVisualisationRegistryId`: Lists the Parameters belonging to a given
      Visualisation Registry, ordered by Id, scoped to the caller's tenant. _(permissions from
      `VisualisationRegistryParameterService.ActiveOnlyPermissions`)_
    * `VisualisationRegistryParameterGetByVisualisationRegistryIdActiveOnly`: Lists the active Parameters belonging to a
      given Visualisation Registry when the caller holds a role granted on that Visualisation Registry, scoped to the
      caller's tenant. _(permissions
      from `VisualisationRegistryParameterService.ActiveOnlyPermissions`)_
    * `VisualisationRegistryParameterValidate`: Validates a Visualisation Registry Parameter without saving it and
      returns every failure. _(permissions from `VisualisationRegistryParameterService.RequiredPermissions`)_
    * `VisualisationRegistryParameterCreate`: Registers a Parameter under a Visualisation Registry in the caller's
      tenant; calling twice creates two. **Write — confirmation required** _(permissions from
      `VisualisationRegistryParameterService.RequiredPermissions`)_
    * `VisualisationRegistryParameterUpdate`: Updates a Parameter in the caller's tenant by id. A change of name
      rewrites the @name token in the SQL of every tile of the same visualisation in the same transaction, and is
      refused when a locked tile uses it. **Write — confirmation required** _(permissions from
      `VisualisationRegistryParameterService.RequiredPermissions`)_
    * `VisualisationRegistryParameterDelete`: Soft-deletes a Parameter in the caller's tenant by id. **Write —
      confirmation required** _(permissions from `VisualisationRegistryParameterService.RequiredPermissions`)_
    * `VisualisationRegistryList`: Lists Visualisation Registries visible to the caller's tenant, keyset-paged and
      capped. _(permissions from `VisualisationRegistryService.ListPermissions`)_
    * `VisualisationRegistryDatasourceGetByVisualisationRegistryId`: Lists Datasources belonging to a given
      Visualisation Registry, scoped to the caller's tenant. _(permissions from
      `VisualisationRegistryDatasourceService.ReadByParentPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Visualisation Registry Supervisor

- **Hierarchy Placement:** Level 3, child of Analytics Reporting
- **Semantic Persona:** Routes within the visualisation registry slice of analytics reporting. Holds no tools; it exists
  so the domain above it chooses between a handful of coherent specialists rather than dozens of leaves.
- **Semantic Routing Keywords:** visualisation registry, visualisation, registry, datasource, role, parameter
- **Toolbox:** none — routes to 3 leaf agents covering 13 tools
- **Downstream Dependencies:** `visualisation-registry-datasource-inspector`,
  `visualisation-registry-datasource-test-bench`, `visualisation-registry-datasource-author`
- **Cross-Domain Reach:** `visualisation-registry-inspector`, `visualisation-registry-author`,
  `visualisation-registry-parameter-inspector`, `visualisation-registry-parameter-author`

#### Visualisation Registry Datasource Inspector (`visualisation-registry-datasource-inspector`)

- **Hierarchy Placement:** Level 4, child of Visualisation Registry Supervisor
- **Semantic Persona:** Owns the visualisation registry datasource slice and reads only; it never changes anything and
  is the safe default for any question about current state.
- **Semantic Routing Keywords:** visualisation, registry, datasource, inspector
- **Toolbox:**
    * `VisualisationRegistryDatasourceList`: Lists Datasources for the caller's tenant, keyset-paged and capped. _(
      permissions from `VisualisationRegistryDatasourceService.ListPermissions`)_
    * `VisualisationRegistryDatasourceFilterFields`: Lists the fields a query builder JSON filter over Visualisation
      Registry Datasources may use. _(permissions from `VisualisationRegistryDatasourceService.ListPermissions`)_
    * `VisualisationRegistryDatasourceFilter`: Returns the Visualisation Registry Datasources matching query builder
      JSON, keyset-paged and capped. _(permissions from `VisualisationRegistryDatasourceService.ListPermissions`)_
    * `VisualisationRegistryDatasourceCount`: Counts the Visualisation Registry Datasources matching query builder JSON,
      optionally grouped by a field. _(permissions from `VisualisationRegistryDatasourceService.ListPermissions`)_
    * `VisualisationRegistryDatasourceGet`: Returns one Datasource by id, scoped to the caller's tenant. _(permissions
      from `VisualisationRegistryDatasourceService.ReadPermissions`)_
    * `VisualisationRegistryDatasourceGetByGuid`: Returns one Datasource by Guid, scoped to the caller's tenant. _(
      permissions from `VisualisationRegistryDatasourceService.ReadPermissions`)_
    * `VisualisationRegistryDatasourceGetByVisualisationRegistryId`: Lists Datasources belonging to a given
      Visualisation Registry, scoped to the caller's tenant. _(permissions from
      `VisualisationRegistryDatasourceService.ReadByParentPermissions`)_
    * `VisualisationRegistryDatasourceGetByVisualisationRegistryIdActiveOnly`: Lists the active Datasources belonging
      to a given Visualisation Registry when the caller holds a role granted on that Visualisation Registry. _(
      permissions from
      `VisualisationRegistryDatasourceService.ReadByParentPermissions`)_
    * `VisualisationRegistryDatasourceListVersions`: Lists the saved versions of one Visualisation Registry Datasource,
      newest first and capped at the newest 200. _(permissions from
      `VisualisationRegistryDatasourceVersionHistoryService.RequiredPermissions`)_
    * `VisualisationRegistryList`: Lists Visualisation Registries visible to the caller's tenant, keyset-paged and
      capped. _(permissions from `VisualisationRegistryService.ListPermissions`)_
    * `VisualisationRegistryParameterGetByVisualisationRegistryId`: Lists the Parameters belonging to a given
      Visualisation Registry, ordered by Id, scoped to the caller's tenant. _(permissions from
      `VisualisationRegistryParameterService.ActiveOnlyPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Visualisation Registry Datasource Test Bench (`visualisation-registry-datasource-test-bench`)

- **Hierarchy Placement:** Level 4, child of Visualisation Registry Supervisor
- **Semantic Persona:** Owns the visualisation registry datasource slice and runs the side-effect-free rehearsals:
  validation, rule parsing and trial execution, so a change can be proven before it is made.
- **Semantic Routing Keywords:** visualisation, registry, datasource, test, bench
- **Toolbox:**
    * `VisualisationRegistryDatasourceValidate`: Validates a Visualisation Registry Datasource without saving it and
      returns every failure. _(permissions from `VisualisationRegistryDatasourceService.WritePermissions`)_
    * `VisualisationRegistryDatasourceIntrospect`: Reads the columns a Datasource's SQL Command would return, in order
      and with their types, without saving; a rejected command is reported with its reason. _(permissions from
      `VisualisationRegistryDatasourceService.WritePermissions`)_
    * `VisualisationRegistryDatasourcePreview`: Runs a Datasource's SQL Command without saving and returns the card as
      the Visualisation page receives it: the drawn SVG chart, the rows only when the grid is on, and its state. _(
      permissions from `VisualisationRegistryDatasourceService.WritePermissions`)_
    * `VisualisationRegistryDatasourceChartKinds`: Lists the chart kinds a Datasource can be drawn as and the column
      roles each one reads. _(permissions from `VisualisationRegistryDatasourceService.ListPermissions`)_
    * `VisualisationRegistryDatasourceCheckSql`: Checks a Datasource's SQL Command against the permitted tables and
      columns without running or saving it and returns every finding. _(permissions from
      `VisualisationRegistryDatasourceService.WritePermissions`)_
    * `VisualisationRegistryList`: Lists Visualisation Registries visible to the caller's tenant, keyset-paged and
      capped. _(permissions from `VisualisationRegistryService.ListPermissions`)_
    * `VisualisationRegistryDatasourceGetByVisualisationRegistryId`: Lists Datasources belonging to a given
      Visualisation Registry, scoped to the caller's tenant. _(permissions from
      `VisualisationRegistryDatasourceService.ReadByParentPermissions`)_
    * `VisualisationRegistryDatasourceGet`: Returns one Datasource by id, scoped to the caller's tenant. _(permissions
      from `VisualisationRegistryDatasourceService.ReadPermissions`)_
    * `VisualisationRegistryParameterGetByVisualisationRegistryId`: Lists the Parameters belonging to a given
      Visualisation Registry, ordered by Id, scoped to the caller's tenant. _(permissions from
      `VisualisationRegistryParameterService.ActiveOnlyPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Visualisation Registry Datasource Author (`visualisation-registry-datasource-author`)

- **Hierarchy Placement:** Level 4, child of Visualisation Registry Supervisor
- **Semantic Persona:** Owns the visualisation registry datasource slice and is the only agent that mutates this slice;
  every call needs explicit confirmation and, where the slice is preservation-managed, a pre-change snapshot.
- **Semantic Routing Keywords:** visualisation, registry, datasource, author
- **Toolbox:**
    * `VisualisationRegistryDatasourceList`: Lists Datasources for the caller's tenant, keyset-paged and capped. _(
      permissions from `VisualisationRegistryDatasourceService.ListPermissions`)_
    * `VisualisationRegistryDatasourceFilterFields`: Lists the fields a query builder JSON filter over Visualisation
      Registry Datasources may use. _(permissions from `VisualisationRegistryDatasourceService.ListPermissions`)_
    * `VisualisationRegistryDatasourceFilter`: Returns the Visualisation Registry Datasources matching query builder
      JSON, keyset-paged and capped. _(permissions from `VisualisationRegistryDatasourceService.ListPermissions`)_
    * `VisualisationRegistryDatasourceCount`: Counts the Visualisation Registry Datasources matching query builder JSON,
      optionally grouped by a field. _(permissions from `VisualisationRegistryDatasourceService.ListPermissions`)_
    * `VisualisationRegistryDatasourceGet`: Returns one Datasource by id, scoped to the caller's tenant. _(permissions
      from `VisualisationRegistryDatasourceService.ReadPermissions`)_
    * `VisualisationRegistryDatasourceGetByGuid`: Returns one Datasource by Guid, scoped to the caller's tenant. _(
      permissions from `VisualisationRegistryDatasourceService.ReadPermissions`)_
    * `VisualisationRegistryDatasourceGetByVisualisationRegistryId`: Lists Datasources belonging to a given
      Visualisation Registry, scoped to the caller's tenant. _(permissions from
      `VisualisationRegistryDatasourceService.ReadByParentPermissions`)_
    * `VisualisationRegistryDatasourceGetByVisualisationRegistryIdActiveOnly`: Lists the active Datasources belonging
      to a given Visualisation Registry when the caller holds a role granted on that Visualisation Registry. _(
      permissions from
      `VisualisationRegistryDatasourceService.ReadByParentPermissions`)_
    * `VisualisationRegistryDatasourceValidate`: Validates a Visualisation Registry Datasource without saving it and
      returns every failure. _(permissions from `VisualisationRegistryDatasourceService.WritePermissions`)_
    * `VisualisationRegistryDatasourceIntrospect`: Reads the columns a Datasource's SQL Command would return, in order
      and with their types, without saving; a rejected command is reported with its reason. _(permissions from
      `VisualisationRegistryDatasourceService.WritePermissions`)_
    * `VisualisationRegistryDatasourcePreview`: Runs a Datasource's SQL Command without saving and returns the card as
      the Visualisation page receives it: the drawn SVG chart, the rows only when the grid is on, and its state. _(
      permissions from `VisualisationRegistryDatasourceService.WritePermissions`)_
    * `VisualisationRegistryDatasourceCreate`: Registers a Datasource under a Visualisation Registry in the caller's
      tenant, validating its SQL Command; calling twice creates two. **Write — confirmation required** _(permissions
      from `VisualisationRegistryDatasourceService.WritePermissions`)_
    * `VisualisationRegistryDatasourceUpdate`: Updates a Datasource in the caller's tenant by id, re-validating its SQL
      Command. **Write — confirmation required** _(permissions from
      `VisualisationRegistryDatasourceService.WritePermissions`)_
    * `VisualisationRegistryDatasourceUpdateLayout`: Arranges the tiles of a dashboard in one step, setting the grid
      position, size and order of each Datasource without touching its query or chart. **Write — confirmation
      required** _(permissions from `VisualisationRegistryDatasourceService.WritePermissions`)_
    * `VisualisationRegistryDatasourceDelete`: Soft-deletes a Datasource in the caller's tenant by id. **Write —
      confirmation required** _(permissions from `VisualisationRegistryDatasourceService.WritePermissions`)_
    * `VisualisationRegistryList`: Lists Visualisation Registries visible to the caller's tenant, keyset-paged and
      capped. _(permissions from `VisualisationRegistryService.ListPermissions`)_
    * `VisualisationRegistryParameterGetByVisualisationRegistryId`: Lists the Parameters belonging to a given
      Visualisation Registry, ordered by Id, scoped to the caller's tenant. _(permissions from
      `VisualisationRegistryParameterService.ActiveOnlyPermissions`)_
    * `VisualisationRegistryDatasourceChartKinds`: Lists the chart kinds a Datasource can be drawn as and the column
      roles each one reads. _(permissions from `VisualisationRegistryDatasourceService.ListPermissions`)_
    * `VisualisationRegistryDatasourceCheckSql`: Checks a Datasource's SQL Command against the permitted tables and
      columns without running or saving it and returns every finding. _(permissions from
      `VisualisationRegistryDatasourceService.WritePermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Graph Registry Author (`graph-registry-author`)

- **Hierarchy Placement:** Level 3, child of Analytics Reporting
- **Semantic Persona:** Owns the graph registry slice end to end: the named graph configurations of a tenant, where they
  are shown and which roles may see them. It holds mutating tools, so a confirmation is required before any of them
  runs.
- **Semantic Routing Keywords:** graph, registry, network, directory, role, grant, layout, hops, window, hub
- **Toolbox:**
    * `GraphRegistryList`: Lists Graph Registries visible to the caller's tenant, keyset-paged and capped. _(permissions
      from `GraphRegistryService.ListPermissions`)_
    * `GraphRegistryFilterFields`: Lists the fields a query builder JSON filter over Graph Registries may use. _(
      permissions from `GraphRegistryService.ListPermissions`)_
    * `GraphRegistryFilter`: Returns the Graph Registries matching query builder JSON, keyset-paged and capped. _(
      permissions from `GraphRegistryService.ListPermissions`)_
    * `GraphRegistryCount`: Counts the Graph Registries matching query builder JSON, optionally grouped by a field. _(
      permissions from `GraphRegistryService.ListPermissions`)_
    * `GraphRegistryGet`: Returns a single Graph Registry by Id. _(permissions from
      `GraphRegistryService.ReadPermissions`)_
    * `GraphRegistryGetByGuid`: Returns a single Graph Registry by Guid. _(permissions from
      `GraphRegistryService.ReadPermissions`)_
    * `GraphRegistryGetByGuidActiveOnly`: Returns a single active Graph Registry by Guid provided the caller holds a
      role grant on it. _(permissions from `GraphRegistryService.ReadPermissions`)_
    * `GraphRegistryListByShowInDirectory`: Lists active Graph Registries shown in the Directory that the caller holds a
      role grant on. _(permissions from `GraphRegistryService.DirectoryPermissions`)_
    * `GraphRegistryValidate`: Validates a Graph Registry without saving it and returns every failure. _(permissions
      from `GraphRegistryService.WritePermissions`)_
    * `GraphRegistryRoleListByGraphRegistryGuid`: Lists the Role grants for a Graph Registry. _(permissions from
      `GraphRegistryRoleService.RequiredPermissions`)_
    * `GraphRegistryCreate`: Creates a Graph Registry; calling twice creates two. **Write — confirmation required** _(
      permissions from `GraphRegistryService.WritePermissions`)_
    * `GraphRegistryUpdate`: Updates a Graph Registry; overwrites, writes a version-audit row. **Write — confirmation
      required** _(permissions from `GraphRegistryService.WritePermissions`)_
    * `GraphRegistryDelete`: Soft-deletes a Graph Registry; reversible only by direct database action. **Write —
      confirmation required** _(permissions from `GraphRegistryService.WritePermissions`)_
    * `GraphRegistryRoleCreate`: Grants a Role access to a Graph Registry; calling twice creates two grants. **Write —
      confirmation required** _(permissions from `GraphRegistryRoleService.RequiredPermissions`)_
    * `GraphRegistryRoleDelete`: Removes a Role's grant on a Graph Registry; reversible only by direct database action.
      **Write — confirmation required** _(permissions from `GraphRegistryRoleService.RequiredPermissions`)_
    * `RoleRegistryList`: Lists Roles visible to the caller's tenant, keyset-paged and capped. _(permissions from
      `RoleRegistryService.ListPermissions`)_
    * `GraphRegistryEdgeListByGraphRegistryId`: Lists the edge definitions of one Graph Registry. _(permissions from
      `GraphRegistryEdgeService.ListPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Graph Edge Author (`graph-edge-author`)

- **Hierarchy Placement:** Level 3, child of Analytics Reporting
- **Semantic Persona:** Owns the graph edge slice end to end: the edge definitions of a graph registry, each pairing two
  report keys that occur on the same archived transaction. It holds mutating tools, so a confirmation is required before
  any of them runs.
- **Semantic Routing Keywords:** graph, edge, key, report, device, pays, half-life, prior, hub, threshold, restricted
- **Toolbox:**
    * `GraphRegistryEdgeList`: Lists Graph Registry Edges visible to the caller's tenant, keyset-paged and capped. _(
      permissions from `GraphRegistryEdgeService.ListPermissions`)_
    * `GraphRegistryEdgeFilterFields`: Lists the fields a query builder JSON filter over Graph Registry Edges may use.
      _(permissions from `GraphRegistryEdgeService.ListPermissions`)_
    * `GraphRegistryEdgeFilter`: Returns the Graph Registry Edges matching query builder JSON, keyset-paged and capped.
      _(permissions from `GraphRegistryEdgeService.ListPermissions`)_
    * `GraphRegistryEdgeCount`: Counts the Graph Registry Edges matching query builder JSON, optionally grouped by a
      field. _(permissions from `GraphRegistryEdgeService.ListPermissions`)_
    * `GraphRegistryEdgeListByGraphRegistryId`: Lists the edge definitions of one Graph Registry. _(permissions from
      `GraphRegistryEdgeService.ListPermissions`)_
    * `GraphRegistryEdgeGet`: Returns a single Graph Registry Edge by Id. _(permissions from
      `GraphRegistryEdgeService.ReadPermissions`)_
    * `GraphRegistryEdgeKeys`: Lists the report keys an edge definition may name, with the models each is flagged
      Archive Key on. _(permissions from `GraphRegistryEdgeService.WritePermissions`)_
    * `GraphRegistryEdgeModels`: Lists the models an edge definition may name, with how many fields of each are flagged
      Archive Key. _(permissions from
      `GraphRegistryEdgeService.WritePermissions`)_
    * `GraphRegistryEdgeFields`: Lists the fields of one model that From, To and Amount of an edge definition may name.
      _(permissions from
      `GraphRegistryEdgeService.WritePermissions`)_
    * `GraphRegistryEdgeNodes`: Lists the nodes a Graph Registry already has, for filing From or To under a node with
      another name. _(permissions from
      `GraphRegistryEdgeService.WritePermissions`)_
    * `GraphRegistryEdgeValidate`: Validates a Graph Registry Edge without saving it and returns every failure. _(
      permissions from `GraphRegistryEdgeService.WritePermissions`)_
    * `GraphRegistryEdgeCreate`: Creates a Graph Registry Edge; calling twice creates two. **Write — confirmation
      required** _(permissions from `GraphRegistryEdgeService.WritePermissions`)_
    * `GraphRegistryEdgeUpdate`: Updates a Graph Registry Edge; overwrites, writes a version-audit row. **Write —
      confirmation required** _(permissions from `GraphRegistryEdgeService.WritePermissions`)_
    * `GraphRegistryEdgeDelete`: Soft-deletes a Graph Registry Edge; reversible only by direct database action.
      **Write — confirmation required** _(permissions from `GraphRegistryEdgeService.WritePermissions`)_
    * `GraphRegistryList`: Lists Graph Registries visible to the caller's tenant, keyset-paged and capped. _(permissions
      from `GraphRegistryService.ListPermissions`)_
- **Downstream Dependencies:** none (leaf)

---

## Detection Model Authoring (`model-admin`)

#### Detection Model Authoring

- **Hierarchy Placement:** Level 2, child of Jooby
- **Semantic Persona:** Authors the detection model itself and the reference and abstraction material it is built from:
  request payload contract, derivations, gateway and activation rules, counters and aggregations. This is where fraud
  and AML typologies become executable rules.
- **Semantic Routing Keywords:** model, rule, activation, gateway, abstraction, TTL counter, request XPath, inline
  function, inline script, tag, sanction list, threshold
- **Toolbox:** none — routes to 8 supervisors covering 169 tools
- **Downstream Dependencies:** `model-admin.abstraction.calculations`, `model-admin.abstraction.counters`,
  `model-admin.activation`, `model-admin.core`, `model-admin.references.derivation`, `model-admin.references.gateway`,
  `model-admin.references.payload-contract`, `model-admin.references.watchlists`
- **Cross-Domain Reach:** `completions`

#### Abstraction Calculations Supervisor

- **Hierarchy Placement:** Level 3, child of Detection Model Authoring
- **Semantic Persona:** Routes within the abstraction calculations slice of detection model authoring. Holds no tools;
  it exists so the domain above it chooses between a handful of coherent specialists rather than dozens of leaves.
- **Semantic Routing Keywords:** abstraction calculations, entity, analysis, model, abstraction, calculation, rule
- **Toolbox:** none — routes to 6 leaf agents covering 27 tools
- **Downstream Dependencies:** `entity-analysis-model-abstraction-calculation-inspector`,
  `entity-analysis-model-abstraction-calculation-test-bench`, `entity-analysis-model-abstraction-calculation-author`,
  `entity-analysis-model-abstraction-rule-inspector`, `entity-analysis-model-abstraction-rule-test-bench`,
  `entity-analysis-model-abstraction-rule-author`
- **Cross-Domain Reach:** `completions`, `model-invocation-context-and-dependencies`

#### Entity Analysis Model Abstraction Calculation Inspector (`entity-analysis-model-abstraction-calculation-inspector`)

- **Hierarchy Placement:** Level 4, child of Abstraction Calculations Supervisor
- **Semantic Persona:** Owns the entity analysis model abstraction calculation slice and reads only; it never changes
  anything and is the safe default for any question about current state.
- **Semantic Routing Keywords:** entity, analysis, model, abstraction, calculation, inspector
- **Toolbox:**
    * `EntityAnalysisModelAbstractionCalculationList`: Lists Abstraction Calculations for the caller's tenant,
      keyset-paged and capped. _(permissions from `EntityAnalysisModelAbstractionCalculationService.ListPermissions`)_
    * `EntityAnalysisModelAbstractionCalculationFilterFields`: Lists the fields a query builder JSON filter over
      Abstraction Calculations may use. _(permissions from
      `EntityAnalysisModelAbstractionCalculationService.ListPermissions`)_
    * `EntityAnalysisModelAbstractionCalculationFilter`: Returns the Abstraction Calculations matching query builder
      JSON, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelAbstractionCalculationService.ListPermissions`)_
    * `EntityAnalysisModelAbstractionCalculationCount`: Counts the Abstraction Calculations matching query builder JSON,
      optionally grouped by a field. _(permissions from
      `EntityAnalysisModelAbstractionCalculationService.ListPermissions`)_
    * `EntityAnalysisModelAbstractionCalculationGet`: Returns one Abstraction Calculation by id, scoped to the caller's
      tenant. _(permissions from `EntityAnalysisModelAbstractionCalculationService.ReadPermissions`)_
    * `EntityAnalysisModelAbstractionCalculationGetByGuid`: Returns one Abstraction Calculation by Guid, scoped to the
      caller's tenant. _(permissions from `EntityAnalysisModelAbstractionCalculationService.ReadPermissions`)_
    * `EntityAnalysisModelAbstractionCalculationGetByEntityAnalysisModelId`: Lists Abstraction Calculations belonging to
      a given Model, scoped to the caller's tenant. _(permissions from
      `EntityAnalysisModelAbstractionCalculationService.ReadPermissions`)_
    * `EntityAnalysisModelAbstractionCalculationListVersions`: Lists the saved versions of one Abstraction Calculation,
      newest first and capped at the newest 200. _(permissions from
      `EntityAnalysisModelAbstractionCalculationVersionHistoryService.RequiredPermissions`)_
    * `EntityAnalysisModelList`: Lists Models for the caller's tenant, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelService.RequiredPermissions`)_
    * `EntityAnalysisModelDependencyDependents`: Lists every entity that uses an entity, directly or indirectly, and
      whether deleting it would be refused. _(permissions from
      `EntityAnalysisModelDependencyService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Entity Analysis Model Abstraction Calculation Test Bench (`entity-analysis-model-abstraction-calculation-test-bench`)

- **Hierarchy Placement:** Level 4, child of Abstraction Calculations Supervisor
- **Semantic Persona:** Owns the entity analysis model abstraction calculation slice and runs the side-effect-free
  rehearsals: validation, rule parsing and trial execution, so a change can be proven before it is made.
- **Semantic Routing Keywords:** entity, analysis, model, abstraction, calculation, test, bench
- **Toolbox:**
    * `EntityAnalysisModelAbstractionCalculationValidate`: Validates an Abstraction Calculation without saving it and
      returns every failure. _(permissions from `EntityAnalysisModelAbstractionCalculationService.WritePermissions`)_
    * `EntityAnalysisModelAbstractionCalculationParseRule`: Parses and compiles an Abstraction Calculation's rule text
      as the engine would and returns each located error. _(permissions from
      `EntityAnalysisModelAbstractionCalculationService.WritePermissions`)_
    * `EntityAnalysisModelAbstractionCalculationExecute`: Runs an Abstraction Calculation against an invocation context
      as the engine would and returns the result. _(permissions from
      `EntityAnalysisModelAbstractionCalculationService.WritePermissions`)_
    * `EntityAnalysisModelList`: Lists Models for the caller's tenant, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelService.RequiredPermissions`)_
    * `EntityAnalysisModelAbstractionCalculationGetByEntityAnalysisModelId`: Lists Abstraction Calculations belonging to
      a given Model, scoped to the caller's tenant. _(permissions from
      `EntityAnalysisModelAbstractionCalculationService.ReadPermissions`)_
    * `CompletionsGetByEntityAnalysisModelIdParseTypeId`: Gets the payload field completions for an entity analysis
      model and parse type. _(permissions from `CompletionsService.ByParseTypePermissions`)_
    * `EntityAnalysisModelInvocationContextBlank`: Returns a blank rule-evaluation context for a model, with every name
      a rule can use and its defaults. _(permissions from
      `EntityAnalysisModelInvocationContextService.AuthoringPermissions`)_
    * `EntityAnalysisModelInvocationContextFromRequestJson`: Builds a rule-evaluation context from request JSON with the
      engine's own extraction; stores nothing. _(permissions from
      `EntityAnalysisModelInvocationContextService.AuthoringPermissions`)_
    * `EntityAnalysisModelInvocationContextFromArchive`: Builds a rule-evaluation context from an archived transaction,
      with every value as it was. _(permissions from `EntityAnalysisModelInvocationContextService.ArchivePermissions`)_
    * `EntityAnalysisModelInvocationContextOverlay`: Sets values in a rule-evaluation context by completion name,
      checking each against its data type. _(permissions from
      `EntityAnalysisModelInvocationContextService.AuthoringPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Entity Analysis Model Abstraction Calculation Author (`entity-analysis-model-abstraction-calculation-author`)

- **Hierarchy Placement:** Level 4, child of Abstraction Calculations Supervisor
- **Semantic Persona:** Owns the entity analysis model abstraction calculation slice and is the only agent that mutates
  this slice; every call needs explicit confirmation and, where the slice is preservation-managed, a pre-change
  snapshot.
- **Semantic Routing Keywords:** entity, analysis, model, abstraction, calculation, author
- **Toolbox:**
    * `EntityAnalysisModelAbstractionCalculationList`: Lists Abstraction Calculations for the caller's tenant,
      keyset-paged and capped. _(permissions from `EntityAnalysisModelAbstractionCalculationService.ListPermissions`)_
    * `EntityAnalysisModelAbstractionCalculationFilterFields`: Lists the fields a query builder JSON filter over
      Abstraction Calculations may use. _(permissions from
      `EntityAnalysisModelAbstractionCalculationService.ListPermissions`)_
    * `EntityAnalysisModelAbstractionCalculationFilter`: Returns the Abstraction Calculations matching query builder
      JSON, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelAbstractionCalculationService.ListPermissions`)_
    * `EntityAnalysisModelAbstractionCalculationCount`: Counts the Abstraction Calculations matching query builder JSON,
      optionally grouped by a field. _(permissions from
      `EntityAnalysisModelAbstractionCalculationService.ListPermissions`)_
    * `EntityAnalysisModelAbstractionCalculationGet`: Returns one Abstraction Calculation by id, scoped to the caller's
      tenant. _(permissions from `EntityAnalysisModelAbstractionCalculationService.ReadPermissions`)_
    * `EntityAnalysisModelAbstractionCalculationGetByGuid`: Returns one Abstraction Calculation by Guid, scoped to the
      caller's tenant. _(permissions from `EntityAnalysisModelAbstractionCalculationService.ReadPermissions`)_
    * `EntityAnalysisModelAbstractionCalculationGetByEntityAnalysisModelId`: Lists Abstraction Calculations belonging to
      a given Model, scoped to the caller's tenant. _(permissions from
      `EntityAnalysisModelAbstractionCalculationService.ReadPermissions`)_
    * `EntityAnalysisModelAbstractionCalculationValidate`: Validates an Abstraction Calculation without saving it and
      returns every failure. _(permissions from `EntityAnalysisModelAbstractionCalculationService.WritePermissions`)_
    * `EntityAnalysisModelAbstractionCalculationParseRule`: Parses and compiles an Abstraction Calculation's rule text
      as the engine would and returns each located error. _(permissions from
      `EntityAnalysisModelAbstractionCalculationService.WritePermissions`)_
    * `EntityAnalysisModelAbstractionCalculationExecute`: Runs an Abstraction Calculation against an invocation context
      as the engine would and returns the result. _(permissions from
      `EntityAnalysisModelAbstractionCalculationService.WritePermissions`)_
    * `EntityAnalysisModelAbstractionCalculationCreate`: Registers an Abstraction Calculation under a Model in the
      caller's tenant; calling twice creates two. **Write — confirmation required** _(permissions from
      `EntityAnalysisModelAbstractionCalculationService.WritePermissions`)_
    * `EntityAnalysisModelAbstractionCalculationUpdate`: Updates an Abstraction Calculation in the caller's tenant by
      id. **Write — confirmation required** _(permissions from
      `EntityAnalysisModelAbstractionCalculationService.WritePermissions`)_
    * `EntityAnalysisModelAbstractionCalculationDelete`: Soft-deletes an Abstraction Calculation in the caller's tenant
      by id. **Write — confirmation required** _(permissions from
      `EntityAnalysisModelAbstractionCalculationService.WritePermissions`)_
    * `EntityAnalysisModelAbstractionCalculationResubmit`: Resubmits a rejected Abstraction Calculation for approval
      again, unchanged, opening a fresh approval cycle. **Write — confirmation required** _(permissions from
      `EntityAnalysisModelAbstractionCalculationService.WritePermissions`)_
    * `EntityAnalysisModelAbstractionCalculationRetract`: Retracts a rejected Abstraction Calculation, restoring it to
      its last approved version without a new approval cycle. **Write — confirmation required** _(permissions from
      `EntityAnalysisModelAbstractionCalculationService.WritePermissions`)_
    * `EntityAnalysisModelList`: Lists Models for the caller's tenant, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelService.RequiredPermissions`)_
    * `CompletionsGetByEntityAnalysisModelIdParseTypeId`: Gets the payload field completions for an entity analysis
      model and parse type. _(permissions from `CompletionsService.ByParseTypePermissions`)_
    * `EntityAnalysisModelInvocationContextBlank`: Returns a blank rule-evaluation context for a model, with every name
      a rule can use and its defaults. _(permissions from
      `EntityAnalysisModelInvocationContextService.AuthoringPermissions`)_
    * `EntityAnalysisModelInvocationContextFromArchive`: Builds a rule-evaluation context from an archived transaction,
      with every value as it was. _(permissions from `EntityAnalysisModelInvocationContextService.ArchivePermissions`)_
    * `EntityAnalysisModelInvocationContextOverlay`: Sets values in a rule-evaluation context by completion name,
      checking each against its data type. _(permissions from
      `EntityAnalysisModelInvocationContextService.AuthoringPermissions`)_
    * `EntityAnalysisModelDependencyDependents`: Lists every entity that uses an entity, directly or indirectly, and
      whether deleting it would be refused. _(permissions from
      `EntityAnalysisModelDependencyService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Entity Analysis Model Abstraction Rule Inspector (`entity-analysis-model-abstraction-rule-inspector`)

- **Hierarchy Placement:** Level 4, child of Abstraction Calculations Supervisor
- **Semantic Persona:** Owns the entity analysis model abstraction rule slice and reads only; it never changes anything
  and is the safe default for any question about current state.
- **Semantic Routing Keywords:** entity, analysis, model, abstraction, rule, inspector
- **Toolbox:**
    * `EntityAnalysisModelAbstractionRuleList`: Lists Abstraction Rules for the caller's tenant, keyset-paged and
      capped. _(permissions from `EntityAnalysisModelAbstractionRuleService.ListPermissions`)_
    * `EntityAnalysisModelAbstractionRuleFilterFields`: Lists the fields a query builder JSON filter over Abstraction
      Rules may use. _(permissions from `EntityAnalysisModelAbstractionRuleService.ListPermissions`)_
    * `EntityAnalysisModelAbstractionRuleFilter`: Returns the Abstraction Rules matching query builder JSON,
      keyset-paged and capped. Rules whose name starts with Example on the demonstration model are worked examples of
      the rule language; filter Description for the construct wanted. _(permissions from
      `EntityAnalysisModelAbstractionRuleService.ListPermissions`)_
    * `EntityAnalysisModelAbstractionRuleCount`: Counts the Abstraction Rules matching query builder JSON, optionally
      grouped by a field. _(permissions from `EntityAnalysisModelAbstractionRuleService.ListPermissions`)_
    * `EntityAnalysisModelAbstractionRuleGet`: Returns one Abstraction Rule by id, scoped to the caller's tenant. _(
      permissions from `EntityAnalysisModelAbstractionRuleService.ReadPermissions`)_
    * `EntityAnalysisModelAbstractionRuleGetByGuid`: Returns one Abstraction Rule by Guid, scoped to the caller's
      tenant. _(permissions from `EntityAnalysisModelAbstractionRuleService.ReadPermissions`)_
    * `EntityAnalysisModelAbstractionRuleGetByEntityAnalysisModelId`: Lists Abstraction Rules belonging to a given
      Model, scoped to the caller's tenant. _(permissions from
      `EntityAnalysisModelAbstractionRuleService.ReadPermissions`)_
    * `EntityAnalysisModelAbstractionRuleListVersions`: Lists the saved versions of one Abstraction Rule, newest first
      and capped at the newest 200. _(permissions from
      `EntityAnalysisModelAbstractionRuleVersionHistoryService.RequiredPermissions`)_
    * `EntityAnalysisModelList`: Lists Models for the caller's tenant, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelService.RequiredPermissions`)_
    * `EntityAnalysisModelDependencyDependents`: Lists every entity that uses an entity, directly or indirectly, and
      whether deleting it would be refused. _(permissions from
      `EntityAnalysisModelDependencyService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Entity Analysis Model Abstraction Rule Test Bench (`entity-analysis-model-abstraction-rule-test-bench`)

- **Hierarchy Placement:** Level 4, child of Abstraction Calculations Supervisor
- **Semantic Persona:** Owns the entity analysis model abstraction rule slice and runs the side-effect-free rehearsals:
  validation, rule parsing and trial execution, so a change can be proven before it is made.
- **Semantic Routing Keywords:** entity, analysis, model, abstraction, rule, test, bench
- **Toolbox:**
    * `EntityAnalysisModelAbstractionRuleValidate`: Validates an Abstraction Rule without saving it and returns every
      failure. _(permissions from `EntityAnalysisModelAbstractionRuleService.WritePermissions`)_
    * `EntityAnalysisModelAbstractionRuleParseRule`: Parses and compiles an Abstraction Rule's rule text as the engine
      would and returns each located error. _(permissions from
      `EntityAnalysisModelAbstractionRuleService.WritePermissions`)_
    * `EntityAnalysisModelAbstractionRuleExecute`: Runs an Abstraction Rule against an invocation context as the engine
      would and returns the result. _(permissions from `EntityAnalysisModelAbstractionRuleService.WritePermissions`)_
    * `EntityAnalysisModelAbstractionRuleBuildRuleFromBuilderJson`: Runs query builder JSON into an Abstraction Rule's
      rule text as the browser builder would, and parses it. _(permissions from
      `EntityAnalysisModelAbstractionRuleService.WritePermissions`)_
    * `EntityAnalysisModelList`: Lists Models for the caller's tenant, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelService.RequiredPermissions`)_
    * `EntityAnalysisModelAbstractionRuleGetByEntityAnalysisModelId`: Lists Abstraction Rules belonging to a given
      Model, scoped to the caller's tenant. _(permissions from
      `EntityAnalysisModelAbstractionRuleService.ReadPermissions`)_
    * `CompletionsGetByEntityAnalysisModelIdParseTypeId`: Gets the payload field completions for an entity analysis
      model and parse type. _(permissions from `CompletionsService.ByParseTypePermissions`)_
    * `QueryBuilderOperatorsList`: Lists every operator the rule builder offers, with the rule text each produces, the
      values it takes and the field data types it applies to. _(permissions from
      `QueryBuilderService.RequiredPermissions`)_
    * `EntityAnalysisModelInvocationContextBlank`: Returns a blank rule-evaluation context for a model, with every name
      a rule can use and its defaults. _(permissions from
      `EntityAnalysisModelInvocationContextService.AuthoringPermissions`)_
    * `EntityAnalysisModelInvocationContextFromRequestJson`: Builds a rule-evaluation context from request JSON with the
      engine's own extraction; stores nothing. _(permissions from
      `EntityAnalysisModelInvocationContextService.AuthoringPermissions`)_
    * `EntityAnalysisModelInvocationContextFromArchive`: Builds a rule-evaluation context from an archived transaction,
      with every value as it was. _(permissions from `EntityAnalysisModelInvocationContextService.ArchivePermissions`)_
    * `EntityAnalysisModelInvocationContextOverlay`: Sets values in a rule-evaluation context by completion name,
      checking each against its data type. _(permissions from
      `EntityAnalysisModelInvocationContextService.AuthoringPermissions`)_
    * `EntityAnalysisModelHistorySimulationAbstractionAggregation`: Works out an abstraction rule's value for a
      transaction from cached history, as the engine does. _(permissions from
      `EntityAnalysisModelHistorySimulationService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Entity Analysis Model Abstraction Rule Author (`entity-analysis-model-abstraction-rule-author`)

- **Hierarchy Placement:** Level 4, child of Abstraction Calculations Supervisor
- **Semantic Persona:** Owns the entity analysis model abstraction rule slice and is the only agent that mutates this
  slice; every call needs explicit confirmation and, where the slice is preservation-managed, a pre-change snapshot.
- **Semantic Routing Keywords:** entity, analysis, model, abstraction, rule, author
- **Toolbox:**
    * `EntityAnalysisModelAbstractionRuleList`: Lists Abstraction Rules for the caller's tenant, keyset-paged and
      capped. _(permissions from `EntityAnalysisModelAbstractionRuleService.ListPermissions`)_
    * `EntityAnalysisModelAbstractionRuleFilterFields`: Lists the fields a query builder JSON filter over Abstraction
      Rules may use. _(permissions from `EntityAnalysisModelAbstractionRuleService.ListPermissions`)_
    * `EntityAnalysisModelAbstractionRuleFilter`: Returns the Abstraction Rules matching query builder JSON,
      keyset-paged and capped. Rules whose name starts with Example on the demonstration model are worked examples of
      the rule language; filter Description for the construct wanted. _(permissions from
      `EntityAnalysisModelAbstractionRuleService.ListPermissions`)_
    * `EntityAnalysisModelAbstractionRuleCount`: Counts the Abstraction Rules matching query builder JSON, optionally
      grouped by a field. _(permissions from `EntityAnalysisModelAbstractionRuleService.ListPermissions`)_
    * `EntityAnalysisModelAbstractionRuleGet`: Returns one Abstraction Rule by id, scoped to the caller's tenant. _(
      permissions from `EntityAnalysisModelAbstractionRuleService.ReadPermissions`)_
    * `EntityAnalysisModelAbstractionRuleGetByGuid`: Returns one Abstraction Rule by Guid, scoped to the caller's
      tenant. _(permissions from `EntityAnalysisModelAbstractionRuleService.ReadPermissions`)_
    * `EntityAnalysisModelAbstractionRuleGetByEntityAnalysisModelId`: Lists Abstraction Rules belonging to a given
      Model, scoped to the caller's tenant. _(permissions from
      `EntityAnalysisModelAbstractionRuleService.ReadPermissions`)_
    * `EntityAnalysisModelAbstractionRuleValidate`: Validates an Abstraction Rule without saving it and returns every
      failure. _(permissions from `EntityAnalysisModelAbstractionRuleService.WritePermissions`)_
    * `EntityAnalysisModelAbstractionRuleParseRule`: Parses and compiles an Abstraction Rule's rule text as the engine
      would and returns each located error. _(permissions from
      `EntityAnalysisModelAbstractionRuleService.WritePermissions`)_
    * `EntityAnalysisModelAbstractionRuleExecute`: Runs an Abstraction Rule against an invocation context as the engine
      would and returns the result. _(permissions from `EntityAnalysisModelAbstractionRuleService.WritePermissions`)_
    * `EntityAnalysisModelAbstractionRuleBuildRuleFromBuilderJson`: Runs query builder JSON into an Abstraction Rule's
      rule text as the browser builder would, and parses it. _(permissions from
      `EntityAnalysisModelAbstractionRuleService.WritePermissions`)_
    * `EntityAnalysisModelAbstractionRuleCreate`: Registers an Abstraction Rule under a Model in the caller's tenant;
      calling twice creates two. **Write — confirmation required** _(permissions from
      `EntityAnalysisModelAbstractionRuleService.WritePermissions`)_
    * `EntityAnalysisModelAbstractionRuleUpdate`: Updates an Abstraction Rule in the caller's tenant by id. **Write —
      confirmation required** _(permissions from `EntityAnalysisModelAbstractionRuleService.WritePermissions`)_
    * `EntityAnalysisModelAbstractionRuleDelete`: Soft-deletes an Abstraction Rule in the caller's tenant by id.
      **Write — confirmation required** _(permissions from
      `EntityAnalysisModelAbstractionRuleService.WritePermissions`)_
    * `EntityAnalysisModelList`: Lists Models for the caller's tenant, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelService.RequiredPermissions`)_
    * `EntityAnalysisModelRequestXPathGetByEntityAnalysisModelId`: Lists Request XPaths belonging to a given Model,
      scoped to the caller's tenant. _(permissions from
      `EntityAnalysisModelRequestXPathService.ReadByEntityAnalysisModelPermissions`)_
    * `CompletionsGetByEntityAnalysisModelIdParseTypeId`: Gets the payload field completions for an entity analysis
      model and parse type. _(permissions from `CompletionsService.ByParseTypePermissions`)_
    * `QueryBuilderOperatorsList`: Lists every operator the rule builder offers, with the rule text each produces, the
      values it takes and the field data types it applies to. _(permissions from
      `QueryBuilderService.RequiredPermissions`)_
    * `EntityAnalysisModelInvocationContextBlank`: Returns a blank rule-evaluation context for a model, with every name
      a rule can use and its defaults. _(permissions from
      `EntityAnalysisModelInvocationContextService.AuthoringPermissions`)_
    * `EntityAnalysisModelInvocationContextFromArchive`: Builds a rule-evaluation context from an archived transaction,
      with every value as it was. _(permissions from `EntityAnalysisModelInvocationContextService.ArchivePermissions`)_
    * `EntityAnalysisModelInvocationContextOverlay`: Sets values in a rule-evaluation context by completion name,
      checking each against its data type. _(permissions from
      `EntityAnalysisModelInvocationContextService.AuthoringPermissions`)_
    * `EntityAnalysisModelHistorySimulationAbstractionAggregation`: Works out an abstraction rule's value for a
      transaction from cached history, as the engine does. _(permissions from
      `EntityAnalysisModelHistorySimulationService.RequiredPermissions`)_
    * `EntityAnalysisModelDependencyDependents`: Lists every entity that uses an entity, directly or indirectly, and
      whether deleting it would be refused. _(permissions from
      `EntityAnalysisModelDependencyService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Entity Analysis Model Abstraction Rule Approvals (`entity-analysis-model-abstraction-rule-approvals`)

- **Hierarchy Placement:** Level 4, child of Abstraction Calculations Supervisor
- **Semantic Persona:** Owns the maker-checker aftermath of the entity analysis model abstraction rule slice: resolves a
  rejected submission by resubmitting it unchanged or retracting it to its last approved version. Never creates, updates
  or deletes it.
- **Semantic Routing Keywords:** entity, analysis, model, abstraction, rule, approvals, resubmit, retract
- **Toolbox:**
    * `EntityAnalysisModelAbstractionRuleResubmit`: Resubmits a rejected Abstraction Rule for approval again, unchanged,
      opening a fresh approval cycle. **Write — confirmation required** _(permissions from
      `EntityAnalysisModelAbstractionRuleService.WritePermissions`)_
    * `EntityAnalysisModelAbstractionRuleRetract`: Retracts a rejected Abstraction Rule, restoring it to its last
      approved version without a new approval cycle. **Write — confirmation required** _(permissions from
      `EntityAnalysisModelAbstractionRuleService.WritePermissions`)_
    * `EntityAnalysisModelList`: Lists Models for the caller's tenant, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelService.RequiredPermissions`)_
    * `EntityAnalysisModelAbstractionRuleGetByEntityAnalysisModelId`: Lists Abstraction Rules belonging to a given
      Model, scoped to the caller's tenant. _(permissions from
      `EntityAnalysisModelAbstractionRuleService.ReadPermissions`)_
    * `EntityAnalysisModelAbstractionRuleListVersions`: Lists the saved versions of one Abstraction Rule, newest first
      and capped at the newest 200. _(permissions from
      `EntityAnalysisModelAbstractionRuleVersionHistoryService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Abstraction Counters Supervisor

- **Hierarchy Placement:** Level 3, child of Detection Model Authoring
- **Semantic Persona:** Routes within the abstraction counters slice of detection model authoring. Holds no tools; it
  exists so the domain above it chooses between a handful of coherent specialists rather than dozens of leaves.
- **Semantic Routing Keywords:** abstraction counters, entity, analysis, model, ttl, counter, time, window
- **Toolbox:** none — routes to 4 leaf agents covering 16 tools
- **Downstream Dependencies:** `entity-analysis-model-ttl-counter-inspector`,
  `entity-analysis-model-ttl-counter-test-bench`, `entity-analysis-model-ttl-counter-author`,
  `entity-analysis-model-time-window`
- **Cross-Domain Reach:** `completions`

#### Entity Analysis Model Ttl Counter Inspector (`entity-analysis-model-ttl-counter-inspector`)

- **Hierarchy Placement:** Level 4, child of Abstraction Counters Supervisor
- **Semantic Persona:** Owns the entity analysis model ttl counter slice and reads only; it never changes anything and
  is the safe default for any question about current state.
- **Semantic Routing Keywords:** entity, analysis, model, ttl, counter, inspector
- **Toolbox:**
    * `EntityAnalysisModelTtlCounterList`: Lists TTL Counters for the caller's tenant, keyset-paged and capped. _(
      permissions from `EntityAnalysisModelTtlCounterService.ListPermissions`)_
    * `EntityAnalysisModelTtlCounterFilterFields`: Lists the fields a query builder JSON filter over TTL Counters may
      use. _(permissions from `EntityAnalysisModelTtlCounterService.ListPermissions`)_
    * `EntityAnalysisModelTtlCounterFilter`: Returns the TTL Counters matching query builder JSON, keyset-paged and
      capped. _(permissions from `EntityAnalysisModelTtlCounterService.ListPermissions`)_
    * `EntityAnalysisModelTtlCounterCount`: Counts the TTL Counters matching query builder JSON, optionally grouped by a
      field. _(permissions from `EntityAnalysisModelTtlCounterService.ListPermissions`)_
    * `EntityAnalysisModelTtlCounterGet`: Returns one TTL Counter by id, scoped to the caller's tenant. _(permissions
      from `EntityAnalysisModelTtlCounterService.ReadPermissions`)_
    * `EntityAnalysisModelTtlCounterGetByGuid`: Returns one TTL Counter by Guid, scoped to the caller's tenant. _(
      permissions from `EntityAnalysisModelTtlCounterService.ReadPermissions`)_
    * `EntityAnalysisModelTtlCounterGetByEntityAnalysisModelId`: Lists TTL Counters belonging to a given Model, scoped
      to the caller's tenant. _(permissions from `EntityAnalysisModelTtlCounterService.ReadByModelPermissions`)_
    * `EntityAnalysisModelTtlCounterGetByEntityAnalysisModelGuid`: Lists TTL Counters belonging to the Model with the
      given Guid, scoped to the caller's tenant. _(permissions from
      `EntityAnalysisModelTtlCounterService.ReadByModelPermissions`)_
    * `EntityAnalysisModelTtlCounterListVersions`: Lists the saved versions of one TTL Counter, newest first and capped
      at the newest 200. _(permissions from `EntityAnalysisModelTtlCounterVersionHistoryService.RequiredPermissions`)_
    * `EntityAnalysisModelList`: Lists Models for the caller's tenant, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelService.RequiredPermissions`)_
    * `EntityAnalysisModelDependencyDependents`: Lists every entity that uses an entity, directly or indirectly, and
      whether deleting it would be refused. _(permissions from
      `EntityAnalysisModelDependencyService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Entity Analysis Model Ttl Counter Test Bench (`entity-analysis-model-ttl-counter-test-bench`)

- **Hierarchy Placement:** Level 4, child of Abstraction Counters Supervisor
- **Semantic Persona:** Owns the entity analysis model ttl counter slice and runs the side-effect-free rehearsals:
  validation, rule parsing and trial execution, so a change can be proven before it is made.
- **Semantic Routing Keywords:** entity, analysis, model, ttl, counter, test, bench
- **Toolbox:**
    * `EntityAnalysisModelTtlCounterValidate`: Validates a TTL Counter without saving it and returns every failure. _(
      permissions from `EntityAnalysisModelTtlCounterService.WritePermissions`)_
    * `EntityAnalysisModelList`: Lists Models for the caller's tenant, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelService.RequiredPermissions`)_
    * `EntityAnalysisRequestXPathInlineScriptNamesByStringIntegerFloatDataTypeGet`: Lists the String and Float fields of
      an Entity Analysis Model usable as search keys. _(permissions from
      `EntityAnalysisRequestXPathInlineScriptNamesByStringIntegerFloatDataTypeService.RequiredPermissions`)_
    * `EntityAnalysisModelNumericRequestXPathNamesGet`: Lists the numeric request fields of an Entity Analysis Model,
      for the
      Case Workflow Value field. _(permissions from
      `EntityAnalysisModelNumericRequestXPathNamesService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Entity Analysis Model Ttl Counter Author (`entity-analysis-model-ttl-counter-author`)

- **Hierarchy Placement:** Level 4, child of Abstraction Counters Supervisor
- **Semantic Persona:** Owns the entity analysis model ttl counter slice and is the only agent that mutates this slice;
  every call needs explicit confirmation and, where the slice is preservation-managed, a pre-change snapshot.
- **Semantic Routing Keywords:** entity, analysis, model, ttl, counter, author
- **Toolbox:**
    * `EntityAnalysisModelTtlCounterList`: Lists TTL Counters for the caller's tenant, keyset-paged and capped. _(
      permissions from `EntityAnalysisModelTtlCounterService.ListPermissions`)_
    * `EntityAnalysisModelTtlCounterFilterFields`: Lists the fields a query builder JSON filter over TTL Counters may
      use. _(permissions from `EntityAnalysisModelTtlCounterService.ListPermissions`)_
    * `EntityAnalysisModelTtlCounterFilter`: Returns the TTL Counters matching query builder JSON, keyset-paged and
      capped. _(permissions from `EntityAnalysisModelTtlCounterService.ListPermissions`)_
    * `EntityAnalysisModelTtlCounterCount`: Counts the TTL Counters matching query builder JSON, optionally grouped by a
      field. _(permissions from `EntityAnalysisModelTtlCounterService.ListPermissions`)_
    * `EntityAnalysisModelTtlCounterGet`: Returns one TTL Counter by id, scoped to the caller's tenant. _(permissions
      from `EntityAnalysisModelTtlCounterService.ReadPermissions`)_
    * `EntityAnalysisModelTtlCounterGetByGuid`: Returns one TTL Counter by Guid, scoped to the caller's tenant. _(
      permissions from `EntityAnalysisModelTtlCounterService.ReadPermissions`)_
    * `EntityAnalysisModelTtlCounterGetByEntityAnalysisModelId`: Lists TTL Counters belonging to a given Model, scoped
      to the caller's tenant. _(permissions from `EntityAnalysisModelTtlCounterService.ReadByModelPermissions`)_
    * `EntityAnalysisModelTtlCounterGetByEntityAnalysisModelGuid`: Lists TTL Counters belonging to the Model with the
      given Guid, scoped to the caller's tenant. _(permissions from
      `EntityAnalysisModelTtlCounterService.ReadByModelPermissions`)_
    * `EntityAnalysisModelTtlCounterValidate`: Validates a TTL Counter without saving it and returns every failure. _(
      permissions from `EntityAnalysisModelTtlCounterService.WritePermissions`)_
    * `EntityAnalysisModelTtlCounterCreate`: Registers a TTL Counter under a Model in the caller's tenant; calling twice
      creates two. **Write — confirmation required** _(permissions from
      `EntityAnalysisModelTtlCounterService.WritePermissions`)_
    * `EntityAnalysisModelTtlCounterUpdate`: Updates a TTL Counter in the caller's tenant by id. **Write — confirmation
      required** _(permissions from `EntityAnalysisModelTtlCounterService.WritePermissions`)_
    * `EntityAnalysisModelTtlCounterDelete`: Soft-deletes a TTL Counter in the caller's tenant by id. **Write —
      confirmation required** _(permissions from `EntityAnalysisModelTtlCounterService.WritePermissions`)_
    * `EntityAnalysisModelTtlCounterResubmit`: Resubmits a rejected TTL Counter for approval again, unchanged, opening a
      fresh approval cycle. **Write — confirmation required** _(permissions from
      `EntityAnalysisModelTtlCounterService.WritePermissions`)_
    * `EntityAnalysisModelTtlCounterRetract`: Retracts a rejected TTL Counter, restoring it to its last approved version
      without a new approval cycle. **Write — confirmation required** _(permissions from
      `EntityAnalysisModelTtlCounterService.WritePermissions`)_
    * `EntityAnalysisModelList`: Lists Models for the caller's tenant, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelService.RequiredPermissions`)_
    * `EntityAnalysisRequestXPathInlineScriptNamesByStringIntegerFloatDataTypeGet`: Lists the String and Float fields of
      an Entity Analysis Model usable as search keys. _(permissions from
      `EntityAnalysisRequestXPathInlineScriptNamesByStringIntegerFloatDataTypeService.RequiredPermissions`)_
    * `EntityAnalysisModelNumericRequestXPathNamesGet`: Lists the numeric request fields of an Entity Analysis Model,
      for the
      Case Workflow Value field. _(permissions from
      `EntityAnalysisModelNumericRequestXPathNamesService.RequiredPermissions`)_
    * `EntityAnalysisModelDependencyDependents`: Lists every entity that uses an entity, directly or indirectly, and
      whether deleting it would be refused. _(permissions from
      `EntityAnalysisModelDependencyService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Entity Analysis Model Time Window (`entity-analysis-model-time-window`)

- **Hierarchy Placement:** Level 4, child of Abstraction Counters Supervisor
- **Semantic Persona:** Owns the entity analysis model time window slice end to end, which is small enough that reads
  and writes stay with one agent.
- **Semantic Routing Keywords:** entity, analysis, model, time, window
- **Toolbox:**
    * `EntityAnalysisModelTimeWindowIntervals`: Lists the kinds of time window and the interval codes each allows. _(
      permissions from `EntityAnalysisModelTimeWindowService.RequiredPermissions`)_
    * `EntityAnalysisModelTimeWindowCalculate`: Works out a time window's exact start and end as the engine does. _(
      permissions from `EntityAnalysisModelTimeWindowService.RequiredPermissions`)_
    * `EntityAnalysisModelTimeWindowAbstractionRule`: Works out the window an abstraction rule aggregates over for a
      reference date. _(permissions from `EntityAnalysisModelTimeWindowService.RequiredPermissions`)_
    * `EntityAnalysisModelTimeWindowTtlCounter`: Works out the window a TTL counter counts over for a reference date. _(
      permissions from `EntityAnalysisModelTimeWindowService.RequiredPermissions`)_
    * `EntityAnalysisModelAbstractionRuleList`: Lists Abstraction Rules for the caller's tenant, keyset-paged and
      capped. _(permissions from `EntityAnalysisModelAbstractionRuleService.ListPermissions`)_
    * `EntityAnalysisModelTtlCounterList`: Lists TTL Counters for the caller's tenant, keyset-paged and capped. _(
      permissions from `EntityAnalysisModelTtlCounterService.ListPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Activation Supervisor

- **Hierarchy Placement:** Level 3, child of Detection Model Authoring
- **Semantic Persona:** Routes within the activation slice of detection model authoring. Holds no tools; it exists so
  the domain above it chooses between a handful of coherent specialists rather than dozens of leaves.
- **Semantic Routing Keywords:** activation, entity, analysis, model, rule, override, query
- **Toolbox:** none — routes to 8 leaf agents covering 40 tools
- **Downstream Dependencies:** `entity-analysis-model-activation-rule-inspector`,
  `entity-analysis-model-activation-rule-test-bench`, `entity-analysis-model-activation-rule-author`,
  `entity-analysis-model-activation-rule-override-inspector`,
  `entity-analysis-model-activation-rule-override-test-bench`, `entity-analysis-model-activation-rule-override-author`,
  `entity-analysis-model-activation-rule-override-query`
- **Cross-Domain Reach:** `completions`, `model-invocation-context-and-dependencies`

#### Entity Analysis Model Activation Rule Inspector (`entity-analysis-model-activation-rule-inspector`)

- **Hierarchy Placement:** Level 4, child of Activation Supervisor
- **Semantic Persona:** Owns the entity analysis model activation rule slice and reads only; it never changes anything
  and is the safe default for any question about current state.
- **Semantic Routing Keywords:** entity, analysis, model, activation, rule, inspector
- **Toolbox:**
    * `EntityAnalysisModelActivationRuleList`: Lists Activation Rules for the caller's tenant, keyset-paged and capped.
      _(permissions from `EntityAnalysisModelActivationRuleService.ListPermissions`)_
    * `EntityAnalysisModelActivationRuleFilterFields`: Lists the fields a query builder JSON filter over Activation
      Rules may use. _(permissions from `EntityAnalysisModelActivationRuleService.ListPermissions`)_
    * `EntityAnalysisModelActivationRuleFilter`: Returns the Activation Rules matching query builder JSON, keyset-paged
      and capped. Rules whose name starts with Example on the demonstration model are worked examples of the rule
      language; filter Description for the construct wanted. _(permissions from
      `EntityAnalysisModelActivationRuleService.ListPermissions`)_
    * `EntityAnalysisModelActivationRuleCount`: Counts the Activation Rules matching query builder JSON, optionally
      grouped by a field. _(permissions from `EntityAnalysisModelActivationRuleService.ListPermissions`)_
    * `EntityAnalysisModelActivationRuleGet`: Returns one Activation Rule by id, scoped to the caller's tenant. _(
      permissions from `EntityAnalysisModelActivationRuleService.ReadPermissions`)_
    * `EntityAnalysisModelActivationRuleGetByGuid`: Returns one Activation Rule by Guid, scoped to the caller's tenant.
      _(permissions from `EntityAnalysisModelActivationRuleService.ReadPermissions`)_
    * `EntityAnalysisModelActivationRuleGetByEntityAnalysisModelId`: Lists Activation Rules belonging to a given Model,
      scoped to the caller's tenant. _(permissions from `EntityAnalysisModelActivationRuleService.ReadPermissions`)_
    * `EntityAnalysisModelActivationRuleProcesses`: Lists the approved BPMN process definitions of the calling user's
      tenant, by definition key and name, that an Activation Rule can start when it fires. _(permissions from
      `EntityAnalysisModelActivationRuleService.ReadPermissions`)_
    * `EntityAnalysisModelActivationRuleListVersions`: Lists the saved versions of one Activation Rule, newest first and
      capped at the newest 200. _(permissions from
      `EntityAnalysisModelActivationRuleVersionHistoryService.RequiredPermissions`)_
    * `EntityAnalysisModelList`: Lists Models for the caller's tenant, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelService.RequiredPermissions`)_
    * `EntityAnalysisModelDependencyDependencies`: Lists what an entity uses, resolved to the entities it names. _(
      permissions from `EntityAnalysisModelDependencyService.RequiredPermissions`)_
    * `EntityAnalysisModelDependencyDependents`: Lists every entity that uses an entity, directly or indirectly, and
      whether deleting it would be refused. _(permissions from
      `EntityAnalysisModelDependencyService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Entity Analysis Model Activation Rule Test Bench (`entity-analysis-model-activation-rule-test-bench`)

- **Hierarchy Placement:** Level 4, child of Activation Supervisor
- **Semantic Persona:** Owns the entity analysis model activation rule slice and runs the side-effect-free rehearsals:
  validation, rule parsing and trial execution, so a change can be proven before it is made.
- **Semantic Routing Keywords:** entity, analysis, model, activation, rule, test, bench
- **Toolbox:**
    * `EntityAnalysisModelActivationRuleValidate`: Validates an Activation Rule without saving it and returns every
      failure. _(permissions from `EntityAnalysisModelActivationRuleService.WritePermissions`)_
    * `EntityAnalysisModelActivationRuleParseRule`: Parses and compiles an Activation Rule's rule text as the engine
      would and returns each located error. _(permissions from
      `EntityAnalysisModelActivationRuleService.WritePermissions`)_
    * `EntityAnalysisModelActivationRuleExecute`: Runs an Activation Rule against an invocation context as the engine
      would and returns the result. _(permissions from `EntityAnalysisModelActivationRuleService.WritePermissions`)_
    * `EntityAnalysisModelActivationRuleBuildRuleFromBuilderJson`: Runs query builder JSON into an Activation Rule's
      rule text as the browser builder would, and parses it. _(permissions from
      `EntityAnalysisModelActivationRuleService.WritePermissions`)_
    * `EntityAnalysisModelList`: Lists Models for the caller's tenant, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelService.RequiredPermissions`)_
    * `EntityAnalysisModelActivationRuleGetByEntityAnalysisModelId`: Lists Activation Rules belonging to a given Model,
      scoped to the caller's tenant. _(permissions from `EntityAnalysisModelActivationRuleService.ReadPermissions`)_
    * `CompletionsGetByEntityAnalysisModelIdParseTypeId`: Gets the payload field completions for an entity analysis
      model and parse type. _(permissions from `CompletionsService.ByParseTypePermissions`)_
    * `QueryBuilderOperatorsList`: Lists every operator the rule builder offers, with the rule text each produces, the
      values it takes and the field data types it applies to. _(permissions from
      `QueryBuilderService.RequiredPermissions`)_
    * `EntityAnalysisModelInvocationContextBlank`: Returns a blank rule-evaluation context for a model, with every name
      a rule can use and its defaults. _(permissions from
      `EntityAnalysisModelInvocationContextService.AuthoringPermissions`)_
    * `EntityAnalysisModelInvocationContextFromRequestJson`: Builds a rule-evaluation context from request JSON with the
      engine's own extraction; stores nothing. _(permissions from
      `EntityAnalysisModelInvocationContextService.AuthoringPermissions`)_
    * `EntityAnalysisModelInvocationContextFromArchive`: Builds a rule-evaluation context from an archived transaction,
      with every value as it was. _(permissions from `EntityAnalysisModelInvocationContextService.ArchivePermissions`)_
    * `EntityAnalysisModelInvocationContextOverlay`: Sets values in a rule-evaluation context by completion name,
      checking each against its data type. _(permissions from
      `EntityAnalysisModelInvocationContextService.AuthoringPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Entity Analysis Model Activation Rule Author (`entity-analysis-model-activation-rule-author`)

- **Hierarchy Placement:** Level 4, child of Activation Supervisor
- **Semantic Persona:** Owns the entity analysis model activation rule slice and is the only agent that mutates this
  slice; every call needs explicit confirmation and, where the slice is preservation-managed, a pre-change snapshot.
- **Semantic Routing Keywords:** entity, analysis, model, activation, rule, author
- **Toolbox:**
    * `EntityAnalysisModelActivationRuleList`: Lists Activation Rules for the caller's tenant, keyset-paged and capped.
      _(permissions from `EntityAnalysisModelActivationRuleService.ListPermissions`)_
    * `EntityAnalysisModelActivationRuleFilterFields`: Lists the fields a query builder JSON filter over Activation
      Rules may use. _(permissions from `EntityAnalysisModelActivationRuleService.ListPermissions`)_
    * `EntityAnalysisModelActivationRuleFilter`: Returns the Activation Rules matching query builder JSON, keyset-paged
      and capped. Rules whose name starts with Example on the demonstration model are worked examples of the rule
      language; filter Description for the construct wanted. _(permissions from
      `EntityAnalysisModelActivationRuleService.ListPermissions`)_
    * `EntityAnalysisModelActivationRuleCount`: Counts the Activation Rules matching query builder JSON, optionally
      grouped by a field. _(permissions from `EntityAnalysisModelActivationRuleService.ListPermissions`)_
    * `EntityAnalysisModelActivationRuleGet`: Returns one Activation Rule by id, scoped to the caller's tenant. _(
      permissions from `EntityAnalysisModelActivationRuleService.ReadPermissions`)_
    * `EntityAnalysisModelActivationRuleGetByGuid`: Returns one Activation Rule by Guid, scoped to the caller's tenant.
      _(permissions from `EntityAnalysisModelActivationRuleService.ReadPermissions`)_
    * `EntityAnalysisModelActivationRuleGetByEntityAnalysisModelId`: Lists Activation Rules belonging to a given Model,
      scoped to the caller's tenant. _(permissions from `EntityAnalysisModelActivationRuleService.ReadPermissions`)_
    * `EntityAnalysisModelActivationRuleValidate`: Validates an Activation Rule without saving it and returns every
      failure. _(permissions from `EntityAnalysisModelActivationRuleService.WritePermissions`)_
    * `EntityAnalysisModelActivationRuleParseRule`: Parses and compiles an Activation Rule's rule text as the engine
      would and returns each located error. _(permissions from
      `EntityAnalysisModelActivationRuleService.WritePermissions`)_
    * `EntityAnalysisModelActivationRuleExecute`: Runs an Activation Rule against an invocation context as the engine
      would and returns the result. _(permissions from `EntityAnalysisModelActivationRuleService.WritePermissions`)_
    * `EntityAnalysisModelActivationRuleBuildRuleFromBuilderJson`: Runs query builder JSON into an Activation Rule's
      rule text as the browser builder would, and parses it. _(permissions from
      `EntityAnalysisModelActivationRuleService.WritePermissions`)_
    * `EntityAnalysisModelActivationRuleCreate`: Registers an Activation Rule under a Model in the caller's tenant;
      calling twice creates two. **Write — confirmation required** _(permissions from
      `EntityAnalysisModelActivationRuleService.WritePermissions`)_
    * `EntityAnalysisModelActivationRuleUpdate`: Updates an Activation Rule in the caller's tenant by id. **Write —
      confirmation required** _(permissions from `EntityAnalysisModelActivationRuleService.WritePermissions`)_
    * `EntityAnalysisModelActivationRuleDelete`: Soft-deletes an Activation Rule in the caller's tenant by id. **Write —
      confirmation required** _(permissions from `EntityAnalysisModelActivationRuleService.WritePermissions`)_
    * `EntityAnalysisModelActivationRuleReset`: Resets the ActivationCounter and EvaluationCounter of an Activation Rule
      to zero. **Write — confirmation required** _(permissions from
      `EntityAnalysisModelActivationRuleService.WritePermissions`)_
    * `EntityAnalysisModelList`: Lists Models for the caller's tenant, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelService.RequiredPermissions`)_
    * `CompletionsGetByEntityAnalysisModelIdParseTypeId`: Gets the payload field completions for an entity analysis
      model and parse type. _(permissions from `CompletionsService.ByParseTypePermissions`)_
    * `QueryBuilderOperatorsList`: Lists every operator the rule builder offers, with the rule text each produces, the
      values it takes and the field data types it applies to. _(permissions from
      `QueryBuilderService.RequiredPermissions`)_
    * `EntityAnalysisModelRequestXPathGetByEntityAnalysisModelId`: Lists Request XPaths belonging to a given Model,
      scoped to the caller's tenant. _(permissions from
      `EntityAnalysisModelRequestXPathService.ReadByEntityAnalysisModelPermissions`)_
    * `CaseWorkflowListByModelActiveOnly`: Lists active Case Workflows for a parent model that the caller holds a role
      grant on. _(permissions from `CaseWorkflowService.ActiveOnlyPermissions`)_
    * `CaseWorkflowStatusListByWorkflowIdActiveOnly`: Lists active Case Workflow Statuses for a parent Case Workflow
      that the caller holds a role grant on. _(permissions from `CaseWorkflowStatusService.ActiveOnlyPermissions`)_
    * `EntityAnalysisModelTtlCounterGetByEntityAnalysisModelId`: Lists TTL Counters belonging to a given Model, scoped
      to the caller's tenant. _(permissions from `EntityAnalysisModelTtlCounterService.ReadByModelPermissions`)_
    * `EntityAnalysisModelActivationRuleProcesses`: Lists the approved BPMN process definitions of the calling user's
      tenant, by definition key and name, that an Activation Rule can start when it fires. _(permissions from
      `EntityAnalysisModelActivationRuleService.ReadPermissions`)_
    * `EntityAnalysisModelInvocationContextBlank`: Returns a blank rule-evaluation context for a model, with every name
      a rule can use and its defaults. _(permissions from
      `EntityAnalysisModelInvocationContextService.AuthoringPermissions`)_
    * `EntityAnalysisModelInvocationContextFromArchive`: Builds a rule-evaluation context from an archived transaction,
      with every value as it was. _(permissions from `EntityAnalysisModelInvocationContextService.ArchivePermissions`)_
    * `EntityAnalysisModelInvocationContextOverlay`: Sets values in a rule-evaluation context by completion name,
      checking each against its data type. _(permissions from
      `EntityAnalysisModelInvocationContextService.AuthoringPermissions`)_
    * `EntityAnalysisModelDependencyDependents`: Lists every entity that uses an entity, directly or indirectly, and
      whether deleting it would be refused. _(permissions from
      `EntityAnalysisModelDependencyService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Entity Analysis Model Activation Rule Shadow Variant (`entity-analysis-model-activation-rule-shadow-variant`)

- **Hierarchy Placement:** Level 4, child of Core Supervisor (the Activation Supervisor's own fan-out was already at
  budget)
- **Semantic Persona:** Owns the shadow variant slice of detection model authoring: saving a tuned threshold of an
  activation rule as a new Shadow rule that records what it would have done without changing the response. It reads the
  base rule first and is the only agent that mutates this slice; every call needs explicit confirmation and, where the
  slice is preservation-managed, a pre-change snapshot.
- **Semantic Routing Keywords:** shadow, variant, threshold, tuning, activation, rule
- **Toolbox:**
    * `EntityAnalysisModelActivationRuleGet`: Returns one Activation Rule by id, scoped to the caller's tenant. _(
      permissions from `EntityAnalysisModelActivationRuleService.ReadPermissions`)_
    * `EntityAnalysisModelActivationRuleSaveShadowVariant`: Saves a chosen threshold variant of an Activation Rule as a
      new Shadow rule that goes through approval; calling twice creates two. **Write — confirmation required**
      _(permissions from `EntityAnalysisModelActivationRuleService.WritePermissions`)_
    * `EntityAnalysisModelList`: Lists Models for the caller's tenant, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelService.RequiredPermissions`)_
    * `EntityAnalysisModelActivationRuleGetByEntityAnalysisModelId`: Lists Activation Rules belonging to a given Model,
      scoped to the caller's tenant. _(permissions from `EntityAnalysisModelActivationRuleService.ReadPermissions`)_
    * `EntityAnalysisModelBacktestTune`: Tunes a rule from outcomes: backtests each candidate threshold and returns
      precision and recall per variant; proposes, never applies. _(permissions from
      `EntityAnalysisModelBacktestService.RequiredPermissions`)_
    * `EntityAnalysisModelBacktestFields`: Lists the fields a backtest's filter and class may use, including Tag.<Name>
      for the class. _(permissions from `EntityAnalysisModelBacktestService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Entity Analysis Model Activation Rule Approvals (`entity-analysis-model-activation-rule-approvals`)

- **Hierarchy Placement:** Level 4, child of Core Supervisor (the Activation Supervisor's own fan-out was already at
  budget)
- **Semantic Persona:** Owns the maker-checker aftermath of the entity analysis model activation rule slice: resolves a
  rejected submission by resubmitting it unchanged or retracting it to its last approved version. Never creates, updates
  or deletes it.
- **Semantic Routing Keywords:** entity, analysis, model, activation, rule, approvals, resubmit, retract
- **Toolbox:**
    * `EntityAnalysisModelActivationRuleResubmit`: Resubmits a rejected Activation Rule for approval again, unchanged,
      opening a fresh approval cycle. **Write — confirmation required** _(permissions from
      `EntityAnalysisModelActivationRuleService.WritePermissions`)_
    * `EntityAnalysisModelActivationRuleRetract`: Retracts a rejected Activation Rule, restoring it to its last approved
      version without a new approval cycle. **Write — confirmation required** _(permissions from
      `EntityAnalysisModelActivationRuleService.WritePermissions`)_
    * `EntityAnalysisModelList`: Lists Models for the caller's tenant, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelService.RequiredPermissions`)_
    * `EntityAnalysisModelActivationRuleGetByEntityAnalysisModelId`: Lists Activation Rules belonging to a given Model,
      scoped to the caller's tenant. _(permissions from `EntityAnalysisModelActivationRuleService.ReadPermissions`)_
    * `EntityAnalysisModelActivationRuleListVersions`: Lists the saved versions of one Activation Rule, newest first and
      capped at the newest 200. _(permissions from
      `EntityAnalysisModelActivationRuleVersionHistoryService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Entity Analysis Model Activation Rule Override Inspector (`entity-analysis-model-activation-rule-override-inspector`)

- **Hierarchy Placement:** Level 4, child of Activation Supervisor
- **Semantic Persona:** Owns the entity analysis model activation rule override slice and reads only; it never changes
  anything and is the safe default for any question about current state.
- **Semantic Routing Keywords:** entity, analysis, model, activation, rule, override, inspector
- **Toolbox:**
    * `EntityAnalysisModelActivationRuleOverrideList`: Lists Activation-Rule-scoped Overrides for the caller's tenant,
      keyset-paged and capped. _(permissions from
      `EntityAnalysisModelActivationRuleOverrideService.RequiredPermissions`)_
    * `EntityAnalysisModelActivationRuleOverrideFilterFields`: Lists the fields a query builder JSON filter over
      Activation Rule Overrides may use. _(permissions from
      `EntityAnalysisModelActivationRuleOverrideService.RequiredPermissions`)_
    * `EntityAnalysisModelActivationRuleOverrideFilter`: Returns the Activation Rule Overrides matching query builder
      JSON, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelActivationRuleOverrideService.RequiredPermissions`)_
    * `EntityAnalysisModelActivationRuleOverrideCount`: Counts the Activation Rule Overrides matching query builder
      JSON, optionally grouped by a field. _(permissions from
      `EntityAnalysisModelActivationRuleOverrideService.RequiredPermissions`)_
    * `EntityAnalysisModelActivationRuleOverrideGet`: Returns one Activation-Rule-scoped Override by id, scoped to the
      caller's tenant. _(permissions from `EntityAnalysisModelActivationRuleOverrideService.RequiredPermissions`)_
    * `EntityAnalysisModelActivationRuleOverrideGetByEntityAnalysisModelGuid`: Lists Activation-Rule-scoped Overrides
      belonging to a given Model, scoped to the caller's tenant. _(permissions from
      `EntityAnalysisModelActivationRuleOverrideService.RequiredPermissions`)_
    * `EntityAnalysisModelActivationRuleOverrideListVersions`: Lists the saved versions of one Activation Rule Override,
      newest first and capped at the newest 200. _(permissions from
      `EntityAnalysisModelActivationRuleOverrideVersionHistoryService.RequiredPermissions`)_
    * `EntityAnalysisModelList`: Lists Models for the caller's tenant, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelService.RequiredPermissions`)_
    * `EntityAnalysisModelActivationRuleOverrideQueryGet`: Lists the override-enabled Activation Rules of an Entity
      Analysis Model and whether each is currently overridden for a override key and value. _(permissions from
      `EntityAnalysisModelActivationRuleOverrideQueryService.RequiredPermissions`)_
    * `EntityAnalysisModelOverrideQueryGetKeys`: Lists the override keys available for a Model in the caller's tenant.
      _(permissions from `EntityAnalysisModelOverrideQueryService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Entity Analysis Model Activation Rule Override Test Bench (`entity-analysis-model-activation-rule-override-test-bench`)

- **Hierarchy Placement:** Level 4, child of Activation Supervisor
- **Semantic Persona:** Owns the entity analysis model activation rule override slice and runs the side-effect-free
  rehearsals: validation, rule parsing and trial execution, so a change can be proven before it is made.
- **Semantic Routing Keywords:** entity, analysis, model, activation, rule, override, test, bench
- **Toolbox:**
    * `EntityAnalysisModelActivationRuleOverrideValidate`: Validates an Activation Rule Override without saving it and
      returns every failure. _(permissions from `EntityAnalysisModelActivationRuleOverrideService.RequiredPermissions`)_
    * `EntityAnalysisModelList`: Lists Models for the caller's tenant, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelService.RequiredPermissions`)_
    * `EntityAnalysisModelOverrideQueryGetKeys`: Lists the override keys available for a Model in the caller's tenant.
      _(permissions from `EntityAnalysisModelOverrideQueryService.RequiredPermissions`)_
    * `EntityAnalysisModelActivationRuleOverrideQueryGet`: Lists the override-enabled Activation Rules of an Entity
      Analysis Model and whether each is currently overridden for a override key and value. _(permissions from
      `EntityAnalysisModelActivationRuleOverrideQueryService.RequiredPermissions`)_
    * `EntityAnalysisModelActivationRuleOverrideGetByEntityAnalysisModelGuid`: Lists Activation-Rule-scoped Overrides
      belonging to a given Model, scoped to the caller's tenant. _(permissions from
      `EntityAnalysisModelActivationRuleOverrideService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Entity Analysis Model Activation Rule Override Author (`entity-analysis-model-activation-rule-override-author`)

- **Hierarchy Placement:** Level 4, child of Activation Supervisor
- **Semantic Persona:** Owns the entity analysis model activation rule override slice and is the only agent that mutates
  this slice; every call needs explicit confirmation and, where the slice is preservation-managed, a pre-change
  snapshot.
- **Semantic Routing Keywords:** entity, analysis, model, activation, rule, override, author
- **Toolbox:**
    * `EntityAnalysisModelActivationRuleOverrideList`: Lists Activation-Rule-scoped Overrides for the caller's tenant,
      keyset-paged and capped. _(permissions from
      `EntityAnalysisModelActivationRuleOverrideService.RequiredPermissions`)_
    * `EntityAnalysisModelActivationRuleOverrideFilterFields`: Lists the fields a query builder JSON filter over
      Activation Rule Overrides may use. _(permissions from
      `EntityAnalysisModelActivationRuleOverrideService.RequiredPermissions`)_
    * `EntityAnalysisModelActivationRuleOverrideFilter`: Returns the Activation Rule Overrides matching query builder
      JSON, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelActivationRuleOverrideService.RequiredPermissions`)_
    * `EntityAnalysisModelActivationRuleOverrideCount`: Counts the Activation Rule Overrides matching query builder
      JSON, optionally grouped by a field. _(permissions from
      `EntityAnalysisModelActivationRuleOverrideService.RequiredPermissions`)_
    * `EntityAnalysisModelActivationRuleOverrideGet`: Returns one Activation-Rule-scoped Override by id, scoped to the
      caller's tenant. _(permissions from `EntityAnalysisModelActivationRuleOverrideService.RequiredPermissions`)_
    * `EntityAnalysisModelActivationRuleOverrideGetByEntityAnalysisModelGuid`: Lists Activation-Rule-scoped Overrides
      belonging to a given Model, scoped to the caller's tenant. _(permissions from
      `EntityAnalysisModelActivationRuleOverrideService.RequiredPermissions`)_
    * `EntityAnalysisModelActivationRuleOverrideValidate`: Validates an Activation Rule Override without saving it and
      returns every failure. _(permissions from `EntityAnalysisModelActivationRuleOverrideService.RequiredPermissions`)_
    * `EntityAnalysisModelActivationRuleOverrideCreate`: Registers a Override against a Model/Activation Rule in the
      caller's tenant; calling twice creates two. **Write — confirmation required** _(permissions from
      `EntityAnalysisModelActivationRuleOverrideService.RequiredPermissions`)_
    * `EntityAnalysisModelActivationRuleOverrideUpdate`: Toggles a Override on or off by row existence; NOT
      idempotent -- repeat calls flip state. **Write — confirmation required** _(permissions from
      `EntityAnalysisModelActivationRuleOverrideService.RequiredPermissions`)_
    * `EntityAnalysisModelActivationRuleOverrideUpdateDeleteExpiryDate`: Updates the Delete Expiry Date of an existing
      active Override in the caller's tenant. **Write — confirmation required** _(permissions from
      `EntityAnalysisModelActivationRuleOverrideService.RequiredPermissions`)_
    * `EntityAnalysisModelActivationRuleOverrideDelete`: Soft-deletes a Override in the caller's tenant by id. **Write —
      confirmation required** _(permissions from
      `EntityAnalysisModelActivationRuleOverrideService.RequiredPermissions`)_
    * `EntityAnalysisModelActivationRuleOverrideUpdateOverrideKind`: Updates the Override Kind of an active Activation
      Rule Override in the caller's tenant. **Write — confirmation required** _(permissions from
      `EntityAnalysisModelActivationRuleOverrideService.RequiredPermissions`)_
    * `EntityAnalysisModelActivationRuleOverrideResubmit`: Resubmits a rejected Force Activation Rule Override for
      approval again, unchanged, opening a fresh approval cycle without requiring an edit. **Write — confirmation
      required** _(permissions from `EntityAnalysisModelActivationRuleOverrideService.RequiredPermissions`)_
    * `EntityAnalysisModelActivationRuleOverrideRetract`: Retracts a rejected Force Activation Rule Override, restoring
      it to its last approved version (including bringing it back, if the rejected change was a removal) without opening
      a new approval cycle. **Write — confirmation required** _(permissions from
      `EntityAnalysisModelActivationRuleOverrideService.RequiredPermissions`)_
    * `EntityAnalysisModelList`: Lists Models for the caller's tenant, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelService.RequiredPermissions`)_
    * `EntityAnalysisModelOverrideQueryGetKeys`: Lists the override keys available for a Model in the caller's tenant.
      _(permissions from `EntityAnalysisModelOverrideQueryService.RequiredPermissions`)_
    * `EntityAnalysisModelActivationRuleOverrideQueryGet`: Lists the override-enabled Activation Rules of an Entity
      Analysis Model and whether each is currently overridden for a override key and value. _(permissions from
      `EntityAnalysisModelActivationRuleOverrideQueryService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Entity Analysis Model Activation Rule Override Query (`entity-analysis-model-activation-rule-override-query`)

- **Hierarchy Placement:** Level 4, child of Activation Supervisor
- **Semantic Persona:** Owns the entity analysis model activation rule override query slice end to end, which is small
  enough that reads and writes stay with one agent.
- **Semantic Routing Keywords:** entity, analysis, model, activation, rule, override, query
- **Toolbox:**
    * `EntityAnalysisModelActivationRuleOverrideQueryGet`: Lists the override-enabled Activation Rules of an Entity
      Analysis Model and whether each is currently overridden for a override key and value. _(permissions from
      `EntityAnalysisModelActivationRuleOverrideQueryService.RequiredPermissions`)_
    * `EntityAnalysisModelList`: Lists Models for the caller's tenant, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelService.RequiredPermissions`)_
    * `EntityAnalysisModelOverrideQueryGetKeys`: Lists the override keys available for a Model in the caller's tenant.
      _(permissions from `EntityAnalysisModelOverrideQueryService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Core Supervisor

- **Hierarchy Placement:** Level 3, child of Detection Model Authoring
- **Semantic Persona:** Routes within the core slice of detection model authoring. Holds no tools; it exists so the
  domain above it chooses between a handful of coherent specialists rather than dozens of leaves.
- **Semantic Routing Keywords:** core, entity, analysis, model
- **Toolbox:** none — routes to 5 leaf agents covering 28 tools
- **Downstream Dependencies:** `entity-analysis-model-inspector`, `entity-analysis-model-test-bench`,
  `entity-analysis-model-author`, `entity-analysis-model-release-hook-author`, `payment-holds`
- **Cross-Domain Reach:** `entity-analysis-model-synchronisation-schedule`

#### Entity Analysis Model Release Hook Author (`entity-analysis-model-release-hook-author`)

- **Hierarchy Placement:** Level 4, child of Core Supervisor
- **Semantic Persona:** Owns the model release hook slice, the web hooks called to release, or refuse, a held payment,
  each chosen by a field of the held transaction's payload, and is the only agent that mutates this slice; every call
  needs explicit confirmation and, where the slice is preservation-managed, a pre-change snapshot. A change is used only
  once another person approves it.
- **Semantic Routing Keywords:** model, release, hook, payment, hold, author
- **Toolbox:**
    * `EntityAnalysisModelReleaseHookList`: Lists every Model release hook visible to the caller's tenant. _(permissions
      from `EntityAnalysisModelReleaseHookService.RequiredPermissions`)_
    * `EntityAnalysisModelReleaseHookGetByEntityAnalysisModelId`: Lists the release hooks of a Model, each chosen by a
      field of the payload of a held transaction. _(permissions from
      `EntityAnalysisModelReleaseHookService.RequiredPermissions`)_
    * `EntityAnalysisModelReleaseHookGet`: Returns one Model release hook by Id. _(permissions from
      `EntityAnalysisModelReleaseHookService.RequiredPermissions`)_
    * `EntityAnalysisModelReleaseHookCreate`: Creates the web hook of a Model called to release or refuse a held
      payment, with literal host and tokens only in the path and query; used once approved. The credential is the name
      of an environment variable. **Write — confirmation required** _(permissions from
      `EntityAnalysisModelReleaseHookService.RequiredPermissions`)_
    * `EntityAnalysisModelReleaseHookValidate`: Runs every check a create or update of a Model release hook would run,
      storing nothing. _(permissions from `EntityAnalysisModelReleaseHookService.RequiredPermissions`)_
    * `EntityAnalysisModelReleaseHookUpdate`: Updates an unlocked Model release hook; the change is used once
      approved. **Write — confirmation required** _(permissions from
      `EntityAnalysisModelReleaseHookService.RequiredPermissions`)_
    * `EntityAnalysisModelReleaseHookDelete`: Soft-deletes an unlocked Model release hook; it stays in use until the
      deletion is approved. **Write — confirmation required** _(permissions from
      `EntityAnalysisModelReleaseHookService.RequiredPermissions`)_
    * `EntityAnalysisModelReleaseHookResubmit`: Resubmits a rejected Model release hook for approval again, unchanged.
      **Write — confirmation required** _(permissions from
      `EntityAnalysisModelReleaseHookService.RequiredPermissions`)_
    * `EntityAnalysisModelReleaseHookRetract`: Retracts a rejected Model release hook to its last approved version.
      **Write — confirmation required** _(permissions from
      `EntityAnalysisModelReleaseHookService.RequiredPermissions`)_
    * `EntityAnalysisModelReleaseHookListVersions`: Lists the saved versions of one Model Release Hook, newest first
      and capped at the newest 200. _(permissions from
      `EntityAnalysisModelReleaseHookVersionHistoryService.RequiredPermissions`)_
    * `EntityAnalysisModelList`: Lists Models for the caller's tenant, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelService.RequiredPermissions`)_
    * `EntityAnalysisModelRequestXPathGetByEntityAnalysisModelId`: Lists Request XPaths belonging to a given Model,
      scoped to the caller's tenant. _(permissions from
      `EntityAnalysisModelRequestXPathService.ReadByEntityAnalysisModelPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Payment Holds (`payment-holds`)

- **Hierarchy Placement:** Level 4, child of Core Supervisor
- **Semantic Persona:** Owns the held payments of a model and the requests to release or refuse them outside a case. A
  request moves nothing; approving it, or applying an approved one again, calls the payment system and moves money at
  once. It holds 6 mutating tools, so a confirmation is required before any of them runs.
- **Semantic Routing Keywords:** model, held, payment, hold, release, refuse, approve, request
- **Toolbox:**
    * `PaymentHoldList`: Lists the held, declined, released and refused payments of a model, with any open request to
      release or refuse each outside a case. _(permissions from `PaymentHoldService.RequiredPermissions`)_
    * `PaymentHoldRequest`: Asks for a held payment to be released or refused outside a case. Moves nothing: another
      user must approve the request. **Write — confirmation required** _(permissions from
      `PaymentHoldService.RequiredRequestPermissions`)_
    * `PaymentHoldApprove`: Approves a request to release or refuse a held payment. The final approval calls the bank
      and moves money at once. **Write — confirmation required** _(permissions from
      `PaymentHoldService.RequiredApprovePermissions`)_
    * `PaymentHoldReject`: Rejects a request to release or refuse a held payment. Nothing is called. **Write —
      confirmation required** _(permissions from `PaymentHoldService.RequiredApprovePermissions`)_
    * `PaymentHoldApply`: Applies again an approved request whose release hook failed. Calls the bank and moves money
      at once. **Write — confirmation required** _(permissions from `PaymentHoldService.RequiredApplyPermissions`)_
    * `PaymentHoldRetract`: Retracts a request that has not been applied. Nothing is called. **Write — confirmation
      required** _(permissions from `PaymentHoldService.RequiredRequestPermissions`)_
    * `PaymentHoldResubmit`: Resubmits a rejected request for approval. Nothing is called. **Write — confirmation
      required** _(permissions from `PaymentHoldService.RequiredRequestPermissions`)_
    * `EntityAnalysisModelList`: Lists Models for the caller's tenant, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelService.RequiredPermissions`)_
    * `EntityAnalysisModelResponseElevationRangeList`: Lists Response Elevation Ranges for the caller's tenant,
      keyset-paged and capped. _(permissions from
      `EntityAnalysisModelResponseElevationRangeService.RequiredPermissions`)_
    * `EntityAnalysisModelReleaseHookList`: Lists every Model release hook visible to the caller's tenant. _(permissions
      from `EntityAnalysisModelReleaseHookService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Entity Analysis Model Inspector (`entity-analysis-model-inspector`)

- **Hierarchy Placement:** Level 4, child of Core Supervisor
- **Semantic Persona:** Owns the entity analysis model slice and reads only; it never changes anything and is the safe
  default for any question about current state.
- **Semantic Routing Keywords:** entity, analysis, model, inspector
- **Toolbox:**
    * `EntityAnalysisModelList`: Lists Models for the caller's tenant, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelService.RequiredPermissions`)_
    * `EntityAnalysisModelFilterFields`: Lists the fields a query builder JSON filter over Entity Analysis Models may
      use. _(permissions from `EntityAnalysisModelService.ListPermissions`)_
    * `EntityAnalysisModelFilter`: Returns the Entity Analysis Models matching query builder JSON, keyset-paged and
      capped. _(permissions from `EntityAnalysisModelService.ListPermissions`)_
    * `EntityAnalysisModelCount`: Counts the Entity Analysis Models matching query builder JSON, optionally grouped by a
      field. _(permissions from `EntityAnalysisModelService.ListPermissions`)_
    * `EntityAnalysisModelGet`: Returns one Model by id, scoped to the caller's tenant. _(permissions from
      `EntityAnalysisModelService.RequiredPermissions`)_
    * `EntityAnalysisModelListVersions`: Lists the saved versions of one Model, newest first and capped at the newest
        200. _(permissions from `EntityAnalysisModelVersionHistoryService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Entity Analysis Model Test Bench (`entity-analysis-model-test-bench`)

- **Hierarchy Placement:** Level 4, child of Core Supervisor
- **Semantic Persona:** Owns the entity analysis model slice and runs the side-effect-free rehearsals: validation, rule
  parsing and trial execution, so a change can be proven before it is made.
- **Semantic Routing Keywords:** entity, analysis, model, test, bench
- **Toolbox:**
    * `EntityAnalysisModelValidate`: Validates an Entity Analysis Model without saving it and returns every failure. _(
      permissions from `EntityAnalysisModelService.RequiredPermissions`)_
    * `EntityAnalysisModelList`: Lists Models for the caller's tenant, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelService.RequiredPermissions`)_
    * `EntityAnalysisModelGet`: Returns one Model by id, scoped to the caller's tenant. _(permissions from
      `EntityAnalysisModelService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Entity Analysis Model Author (`entity-analysis-model-author`)

- **Hierarchy Placement:** Level 4, child of Core Supervisor
- **Semantic Persona:** Owns the entity analysis model slice and is the only agent that mutates this slice; every call
  needs explicit confirmation and, where the slice is preservation-managed, a pre-change snapshot.
- **Semantic Routing Keywords:** entity, analysis, model, author
- **Toolbox:**
    * `EntityAnalysisModelList`: Lists Models for the caller's tenant, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelService.RequiredPermissions`)_
    * `EntityAnalysisModelFilterFields`: Lists the fields a query builder JSON filter over Entity Analysis Models may
      use. _(permissions from `EntityAnalysisModelService.ListPermissions`)_
    * `EntityAnalysisModelFilter`: Returns the Entity Analysis Models matching query builder JSON, keyset-paged and
      capped. _(permissions from `EntityAnalysisModelService.ListPermissions`)_
    * `EntityAnalysisModelCount`: Counts the Entity Analysis Models matching query builder JSON, optionally grouped by a
      field. _(permissions from `EntityAnalysisModelService.ListPermissions`)_
    * `EntityAnalysisModelGet`: Returns one Model by id, scoped to the caller's tenant. _(permissions from
      `EntityAnalysisModelService.RequiredPermissions`)_
    * `EntityAnalysisModelValidate`: Validates an Entity Analysis Model without saving it and returns every failure. _(
      permissions from `EntityAnalysisModelService.RequiredPermissions`)_
    * `EntityAnalysisModelCreate`: Creates a Model in the caller's tenant; calling twice creates two. **Write —
      confirmation required** _(permissions from `EntityAnalysisModelService.RequiredPermissions`)_
    * `EntityAnalysisModelUpdate`: Updates a Model in the caller's tenant by id. **Write — confirmation required** _(
      permissions from `EntityAnalysisModelService.RequiredPermissions`)_
    * `EntityAnalysisModelDelete`: Soft-deletes a Model in the caller's tenant by id. **Write — confirmation required**
      _(permissions from `EntityAnalysisModelService.RequiredPermissions`)_
    * `EntityAnalysisModelResubmit`: Resubmits a rejected Model for approval again, unchanged, opening a fresh approval
      cycle. **Write — confirmation required** _(permissions from `EntityAnalysisModelService.RequiredPermissions`)_
    * `EntityAnalysisModelRetract`: Retracts a rejected Model, restoring it to its last approved version without a new
      approval cycle. **Write — confirmation required** _(permissions from
      `EntityAnalysisModelService.RequiredPermissions`)_
    * `EntityAnalysisModelUnlock`: Unlocks a locked Model in the caller's tenant so it can be edited and deleted again;
      refused when it is not locked. **Write — confirmation required** _(permissions from
      `EntityAnalysisModelService.RequiredPermissions`)_
    * `EntityAnalysisModelRequestXPathGetByEntityAnalysisModelId`: Lists Request XPaths belonging to a given Model,
      scoped to the caller's tenant. _(permissions from
      `EntityAnalysisModelRequestXPathService.ReadByEntityAnalysisModelPermissions`)_
    * `EntityAnalysisModelSynchronisationNodeStatusEntriesGet`: Lists the tenant's model-synchronisation node statuses
      seen in the last hour, with pending and availability flags. _(permissions from
      `EntityAnalysisModelSynchronisationNodeStatusEntriesService.RequiredPermissions`)_
    * `EntityAnalysisModelIntegrityCheck`: Checks a model's dependencies, compilation, configuration and engine state;
      returns coded findings. _(permissions from `EntityAnalysisModelIntegrityService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### References Derivation Supervisor

- **Hierarchy Placement:** Level 3, child of Detection Model Authoring
- **Semantic Persona:** Routes within the references derivation slice of detection model authoring. Holds no tools; it
  exists so the domain above it chooses between a handful of coherent specialists rather than dozens of leaves.
- **Semantic Routing Keywords:** references derivation, entity, analysis, model, inline, function, script
- **Toolbox:** none — routes to 6 leaf agents covering 25 tools
- **Downstream Dependencies:** `entity-analysis-model-inline-function-inspector`,
  `entity-analysis-model-inline-function-test-bench`, `entity-analysis-model-inline-function-author`,
  `entity-analysis-model-inline-script-inspector`, `entity-analysis-model-inline-script-test-bench`,
  `entity-analysis-model-inline-script-author`
- **Cross-Domain Reach:** `completions`, `model-invocation-context-and-dependencies`

#### Entity Analysis Model Inline Function Inspector (`entity-analysis-model-inline-function-inspector`)

- **Hierarchy Placement:** Level 4, child of References Derivation Supervisor
- **Semantic Persona:** Owns the entity analysis model inline function slice and reads only; it never changes anything
  and is the safe default for any question about current state.
- **Semantic Routing Keywords:** entity, analysis, model, inline, function, inspector
- **Toolbox:**
    * `EntityAnalysisModelInlineFunctionList`: Lists Inline Functions for the caller's tenant, keyset-paged and capped.
      _(permissions from `EntityAnalysisModelInlineFunctionService.ListPermissions`)_
    * `EntityAnalysisModelInlineFunctionFilterFields`: Lists the fields a query builder JSON filter over Inline
      Functions may use. _(permissions from `EntityAnalysisModelInlineFunctionService.ListPermissions`)_
    * `EntityAnalysisModelInlineFunctionFilter`: Returns the Inline Functions matching query builder JSON, keyset-paged
      and capped. _(permissions from `EntityAnalysisModelInlineFunctionService.ListPermissions`)_
    * `EntityAnalysisModelInlineFunctionCount`: Counts the Inline Functions matching query builder JSON, optionally
      grouped by a field. _(permissions from `EntityAnalysisModelInlineFunctionService.ListPermissions`)_
    * `EntityAnalysisModelInlineFunctionGet`: Returns one Inline Function by id, scoped to the caller's tenant. _(
      permissions from `EntityAnalysisModelInlineFunctionService.ReadPermissions`)_
    * `EntityAnalysisModelInlineFunctionGetByGuid`: Returns one Inline Function by Guid, scoped to the caller's tenant.
      _(permissions from `EntityAnalysisModelInlineFunctionService.ReadPermissions`)_
    * `EntityAnalysisModelInlineFunctionGetByEntityAnalysisModelId`: Lists Inline Functions belonging to a given Model,
      scoped to the caller's tenant. _(permissions from `EntityAnalysisModelInlineFunctionService.ReadPermissions`)_
    * `EntityAnalysisModelInlineFunctionListVersions`: Lists the saved versions of one Inline Function, newest first and
      capped at the newest 200. _(permissions from
      `EntityAnalysisModelInlineFunctionVersionHistoryService.RequiredPermissions`)_
    * `EntityAnalysisModelList`: Lists Models for the caller's tenant, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelService.RequiredPermissions`)_
    * `EntityAnalysisModelDependencyDependents`: Lists every entity that uses an entity, directly or indirectly, and
      whether deleting it would be refused. _(permissions from
      `EntityAnalysisModelDependencyService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Entity Analysis Model Inline Function Test Bench (`entity-analysis-model-inline-function-test-bench`)

- **Hierarchy Placement:** Level 4, child of References Derivation Supervisor
- **Semantic Persona:** Owns the entity analysis model inline function slice and runs the side-effect-free rehearsals:
  validation, rule parsing and trial execution, so a change can be proven before it is made.
- **Semantic Routing Keywords:** entity, analysis, model, inline, function, test, bench
- **Toolbox:**
    * `EntityAnalysisModelInlineFunctionValidate`: Validates an Inline Function without saving it and returns every
      failure. _(permissions from `EntityAnalysisModelInlineFunctionService.WritePermissions`)_
    * `EntityAnalysisModelInlineFunctionParseRule`: Parses and compiles an Inline Function's rule text as the engine
      would and returns each located error. _(permissions from
      `EntityAnalysisModelInlineFunctionService.WritePermissions`)_
    * `EntityAnalysisModelInlineFunctionExecute`: Runs an Inline Function against an invocation context as the engine
      would and returns the result. _(permissions from `EntityAnalysisModelInlineFunctionService.WritePermissions`)_
    * `EntityAnalysisModelList`: Lists Models for the caller's tenant, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelService.RequiredPermissions`)_
    * `EntityAnalysisModelInlineFunctionGetByEntityAnalysisModelId`: Lists Inline Functions belonging to a given Model,
      scoped to the caller's tenant. _(permissions from `EntityAnalysisModelInlineFunctionService.ReadPermissions`)_
    * `CompletionsGetByEntityAnalysisModelIdParseTypeId`: Gets the payload field completions for an entity analysis
      model and parse type. _(permissions from `CompletionsService.ByParseTypePermissions`)_
    * `EntityAnalysisModelInvocationContextBlank`: Returns a blank rule-evaluation context for a model, with every name
      a rule can use and its defaults. _(permissions from
      `EntityAnalysisModelInvocationContextService.AuthoringPermissions`)_
    * `EntityAnalysisModelInvocationContextFromRequestJson`: Builds a rule-evaluation context from request JSON with the
      engine's own extraction; stores nothing. _(permissions from
      `EntityAnalysisModelInvocationContextService.AuthoringPermissions`)_
    * `EntityAnalysisModelInvocationContextFromArchive`: Builds a rule-evaluation context from an archived transaction,
      with every value as it was. _(permissions from `EntityAnalysisModelInvocationContextService.ArchivePermissions`)_
    * `EntityAnalysisModelInvocationContextOverlay`: Sets values in a rule-evaluation context by completion name,
      checking each against its data type. _(permissions from
      `EntityAnalysisModelInvocationContextService.AuthoringPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Entity Analysis Model Inline Function Author (`entity-analysis-model-inline-function-author`)

- **Hierarchy Placement:** Level 4, child of References Derivation Supervisor
- **Semantic Persona:** Owns the entity analysis model inline function slice and is the only agent that mutates this
  slice; every call needs explicit confirmation and, where the slice is preservation-managed, a pre-change snapshot.
- **Semantic Routing Keywords:** entity, analysis, model, inline, function, author
- **Toolbox:**
    * `EntityAnalysisModelInlineFunctionList`: Lists Inline Functions for the caller's tenant, keyset-paged and capped.
      _(permissions from `EntityAnalysisModelInlineFunctionService.ListPermissions`)_
    * `EntityAnalysisModelInlineFunctionFilterFields`: Lists the fields a query builder JSON filter over Inline
      Functions may use. _(permissions from `EntityAnalysisModelInlineFunctionService.ListPermissions`)_
    * `EntityAnalysisModelInlineFunctionFilter`: Returns the Inline Functions matching query builder JSON, keyset-paged
      and capped. _(permissions from `EntityAnalysisModelInlineFunctionService.ListPermissions`)_
    * `EntityAnalysisModelInlineFunctionCount`: Counts the Inline Functions matching query builder JSON, optionally
      grouped by a field. _(permissions from `EntityAnalysisModelInlineFunctionService.ListPermissions`)_
    * `EntityAnalysisModelInlineFunctionGet`: Returns one Inline Function by id, scoped to the caller's tenant. _(
      permissions from `EntityAnalysisModelInlineFunctionService.ReadPermissions`)_
    * `EntityAnalysisModelInlineFunctionGetByGuid`: Returns one Inline Function by Guid, scoped to the caller's tenant.
      _(permissions from `EntityAnalysisModelInlineFunctionService.ReadPermissions`)_
    * `EntityAnalysisModelInlineFunctionGetByEntityAnalysisModelId`: Lists Inline Functions belonging to a given Model,
      scoped to the caller's tenant. _(permissions from `EntityAnalysisModelInlineFunctionService.ReadPermissions`)_
    * `EntityAnalysisModelInlineFunctionValidate`: Validates an Inline Function without saving it and returns every
      failure. _(permissions from `EntityAnalysisModelInlineFunctionService.WritePermissions`)_
    * `EntityAnalysisModelInlineFunctionParseRule`: Parses and compiles an Inline Function's rule text as the engine
      would and returns each located error. _(permissions from
      `EntityAnalysisModelInlineFunctionService.WritePermissions`)_
    * `EntityAnalysisModelInlineFunctionExecute`: Runs an Inline Function against an invocation context as the engine
      would and returns the result. _(permissions from `EntityAnalysisModelInlineFunctionService.WritePermissions`)_
    * `EntityAnalysisModelInlineFunctionCreate`: Creates an Inline Function under a Model in the caller's tenant;
      calling twice creates two. **Write — confirmation required** _(permissions from
      `EntityAnalysisModelInlineFunctionService.WritePermissions`)_
    * `EntityAnalysisModelInlineFunctionUpdate`: Updates an Inline Function in the caller's tenant by id. **Write —
      confirmation required** _(permissions from `EntityAnalysisModelInlineFunctionService.WritePermissions`)_
    * `EntityAnalysisModelInlineFunctionDelete`: Soft-deletes an Inline Function in the caller's tenant by id. **Write —
      confirmation required** _(permissions from `EntityAnalysisModelInlineFunctionService.WritePermissions`)_
    * `EntityAnalysisModelInlineFunctionResubmit`: Resubmits a rejected Inline Function for approval again, unchanged,
      opening a fresh approval cycle. **Write — confirmation required** _(permissions from
      `EntityAnalysisModelInlineFunctionService.WritePermissions`)_
    * `EntityAnalysisModelInlineFunctionRetract`: Retracts a rejected Inline Function, restoring it to its last approved
      version without a new approval cycle. **Write — confirmation required** _(permissions from
      `EntityAnalysisModelInlineFunctionService.WritePermissions`)_
    * `EntityAnalysisModelList`: Lists Models for the caller's tenant, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelService.RequiredPermissions`)_
    * `CompletionsGetByEntityAnalysisModelIdParseTypeId`: Gets the payload field completions for an entity analysis
      model and parse type. _(permissions from `CompletionsService.ByParseTypePermissions`)_
    * `EntityAnalysisModelInvocationContextBlank`: Returns a blank rule-evaluation context for a model, with every name
      a rule can use and its defaults. _(permissions from
      `EntityAnalysisModelInvocationContextService.AuthoringPermissions`)_
    * `EntityAnalysisModelInvocationContextFromArchive`: Builds a rule-evaluation context from an archived transaction,
      with every value as it was. _(permissions from `EntityAnalysisModelInvocationContextService.ArchivePermissions`)_
    * `EntityAnalysisModelInvocationContextOverlay`: Sets values in a rule-evaluation context by completion name,
      checking each against its data type. _(permissions from
      `EntityAnalysisModelInvocationContextService.AuthoringPermissions`)_
    * `EntityAnalysisModelDependencyDependents`: Lists every entity that uses an entity, directly or indirectly, and
      whether deleting it would be refused. _(permissions from
      `EntityAnalysisModelDependencyService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Entity Analysis Model Inline Script Inspector (`entity-analysis-model-inline-script-inspector`)

- **Hierarchy Placement:** Level 4, child of References Derivation Supervisor
- **Semantic Persona:** Owns the entity analysis model inline script slice and reads only; it never changes anything and
  is the safe default for any question about current state.
- **Semantic Routing Keywords:** entity, analysis, model, inline, script, inspector
- **Toolbox:**
    * `EntityAnalysisModelInlineScriptList`: Lists Inline Script registrations for the caller's tenant, keyset-paged and
      capped. _(permissions from `EntityAnalysisModelInlineScriptService.ListPermissions`)_
    * `EntityAnalysisModelInlineScriptFilterFields`: Lists the fields a query builder JSON filter over Inline Scripts
      may use. _(permissions from `EntityAnalysisModelInlineScriptService.ListPermissions`)_
    * `EntityAnalysisModelInlineScriptFilter`: Returns the Inline Scripts matching query builder JSON, keyset-paged and
      capped. _(permissions from `EntityAnalysisModelInlineScriptService.ListPermissions`)_
    * `EntityAnalysisModelInlineScriptCount`: Counts the Inline Scripts matching query builder JSON, optionally grouped
      by a field. _(permissions from `EntityAnalysisModelInlineScriptService.ListPermissions`)_
    * `EntityAnalysisModelInlineScriptGet`: Returns one Inline Script registration by id, scoped to the caller's tenant.
      _(permissions from `EntityAnalysisModelInlineScriptService.ReadPermissions`)_
    * `EntityAnalysisModelInlineScriptGetByGuid`: Returns one Inline Script registration by Guid, scoped to the caller's
      tenant. _(permissions from `EntityAnalysisModelInlineScriptService.ReadPermissions`)_
    * `EntityAnalysisModelInlineScriptGetByEntityAnalysisModelId`: Lists Inline Script registrations belonging to a
      given Model, scoped to the caller's tenant. _(permissions from
      `EntityAnalysisModelInlineScriptService.ReadPermissions`)_
    * `EntityAnalysisModelInlineScriptListVersions`: Lists the saved versions of one Inline Script, newest first and
      capped at the newest 200. _(permissions from
      `EntityAnalysisModelInlineScriptVersionHistoryService.RequiredPermissions`)_
    * `EntityAnalysisModelList`: Lists Models for the caller's tenant, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelService.RequiredPermissions`)_
    * `EntityAnalysisInlineScriptList`: Lists registered Inline Scripts from the system-wide catalogue, keyset-paged and
      capped. _(permissions from `EntityAnalysisInlineScriptService.ListPermissions`)_
    * `EntityAnalysisModelDependencyDependents`: Lists every entity that uses an entity, directly or indirectly, and
      whether deleting it would be refused. _(permissions from
      `EntityAnalysisModelDependencyService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Entity Analysis Model Inline Script Test Bench (`entity-analysis-model-inline-script-test-bench`)

- **Hierarchy Placement:** Level 4, child of References Derivation Supervisor
- **Semantic Persona:** Owns the entity analysis model inline script slice and runs the side-effect-free rehearsals:
  validation, rule parsing and trial execution, so a change can be proven before it is made.
- **Semantic Routing Keywords:** entity, analysis, model, inline, script, test, bench
- **Toolbox:**
    * `EntityAnalysisModelInlineScriptValidate`: Validates an Inline Script without saving it and returns every failure.
      _(permissions from `EntityAnalysisModelInlineScriptService.WritePermissions`)_
    * `EntityAnalysisModelInlineScriptExecute`: Runs a model's inline script against an invocation context when enabled;
      returns its properties. _(permissions from `EntityAnalysisModelInlineScriptService.WritePermissions`)_
    * `EntityAnalysisModelList`: Lists Models for the caller's tenant, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelService.RequiredPermissions`)_
    * `EntityAnalysisModelInlineScriptGetByEntityAnalysisModelId`: Lists Inline Script registrations belonging to a
      given Model, scoped to the caller's tenant. _(permissions from
      `EntityAnalysisModelInlineScriptService.ReadPermissions`)_
    * `EntityAnalysisInlineScriptList`: Lists registered Inline Scripts from the system-wide catalogue, keyset-paged and
      capped. _(permissions from `EntityAnalysisInlineScriptService.ListPermissions`)_
    * `EntityAnalysisModelInvocationContextBlank`: Returns a blank rule-evaluation context for a model, with every name
      a rule can use and its defaults. _(permissions from
      `EntityAnalysisModelInvocationContextService.AuthoringPermissions`)_
    * `EntityAnalysisModelInvocationContextFromRequestJson`: Builds a rule-evaluation context from request JSON with the
      engine's own extraction; stores nothing. _(permissions from
      `EntityAnalysisModelInvocationContextService.AuthoringPermissions`)_
    * `EntityAnalysisModelInvocationContextFromArchive`: Builds a rule-evaluation context from an archived transaction,
      with every value as it was. _(permissions from `EntityAnalysisModelInvocationContextService.ArchivePermissions`)_
    * `EntityAnalysisModelInvocationContextOverlay`: Sets values in a rule-evaluation context by completion name,
      checking each against its data type. _(permissions from
      `EntityAnalysisModelInvocationContextService.AuthoringPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Entity Analysis Model Inline Script Author (`entity-analysis-model-inline-script-author`)

- **Hierarchy Placement:** Level 4, child of References Derivation Supervisor
- **Semantic Persona:** Owns the entity analysis model inline script slice and is the only agent that mutates this
  slice; every call needs explicit confirmation and, where the slice is preservation-managed, a pre-change snapshot.
- **Semantic Routing Keywords:** entity, analysis, model, inline, script, author
- **Toolbox:**
    * `EntityAnalysisModelInlineScriptList`: Lists Inline Script registrations for the caller's tenant, keyset-paged and
      capped. _(permissions from `EntityAnalysisModelInlineScriptService.ListPermissions`)_
    * `EntityAnalysisModelInlineScriptFilterFields`: Lists the fields a query builder JSON filter over Inline Scripts
      may use. _(permissions from `EntityAnalysisModelInlineScriptService.ListPermissions`)_
    * `EntityAnalysisModelInlineScriptFilter`: Returns the Inline Scripts matching query builder JSON, keyset-paged and
      capped. _(permissions from `EntityAnalysisModelInlineScriptService.ListPermissions`)_
    * `EntityAnalysisModelInlineScriptCount`: Counts the Inline Scripts matching query builder JSON, optionally grouped
      by a field. _(permissions from `EntityAnalysisModelInlineScriptService.ListPermissions`)_
    * `EntityAnalysisModelInlineScriptGet`: Returns one Inline Script registration by id, scoped to the caller's tenant.
      _(permissions from `EntityAnalysisModelInlineScriptService.ReadPermissions`)_
    * `EntityAnalysisModelInlineScriptGetByGuid`: Returns one Inline Script registration by Guid, scoped to the caller's
      tenant. _(permissions from `EntityAnalysisModelInlineScriptService.ReadPermissions`)_
    * `EntityAnalysisModelInlineScriptGetByEntityAnalysisModelId`: Lists Inline Script registrations belonging to a
      given Model, scoped to the caller's tenant. _(permissions from
      `EntityAnalysisModelInlineScriptService.ReadPermissions`)_
    * `EntityAnalysisModelInlineScriptValidate`: Validates an Inline Script without saving it and returns every failure.
      _(permissions from `EntityAnalysisModelInlineScriptService.WritePermissions`)_
    * `EntityAnalysisModelInlineScriptExecute`: Runs a model's inline script against an invocation context when enabled;
      returns its properties. _(permissions from `EntityAnalysisModelInlineScriptService.WritePermissions`)_
    * `EntityAnalysisModelInlineScriptCreate`: Registers an Inline Script under a Model in the caller's tenant; calling
      twice creates two. **Write — confirmation required** _(permissions from
      `EntityAnalysisModelInlineScriptService.WritePermissions`)_
    * `EntityAnalysisModelInlineScriptUpdate`: Updates an Inline Script registration in the caller's tenant by id.
      **Write — confirmation required** _(permissions from `EntityAnalysisModelInlineScriptService.WritePermissions`)_
    * `EntityAnalysisModelInlineScriptDelete`: Soft-deletes an Inline Script registration in the caller's tenant by id.
      **Write — confirmation required** _(permissions from `EntityAnalysisModelInlineScriptService.WritePermissions`)_
    * `EntityAnalysisModelInlineScriptResubmit`: Resubmits a rejected Inline Script registration for approval again,
      unchanged, opening a fresh approval cycle. **Write — confirmation required** _(permissions from
      `EntityAnalysisModelInlineScriptService.WritePermissions`)_
    * `EntityAnalysisModelInlineScriptRetract`: Retracts a rejected Inline Script registration, restoring it to its last
      approved version without a new approval cycle. **Write — confirmation required** _(permissions from
      `EntityAnalysisModelInlineScriptService.WritePermissions`)_
    * `EntityAnalysisModelList`: Lists Models for the caller's tenant, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelService.RequiredPermissions`)_
    * `EntityAnalysisInlineScriptList`: Lists registered Inline Scripts from the system-wide catalogue, keyset-paged and
      capped. _(permissions from `EntityAnalysisInlineScriptService.ListPermissions`)_
    * `EntityAnalysisModelInvocationContextBlank`: Returns a blank rule-evaluation context for a model, with every name
      a rule can use and its defaults. _(permissions from
      `EntityAnalysisModelInvocationContextService.AuthoringPermissions`)_
    * `EntityAnalysisModelInvocationContextFromArchive`: Builds a rule-evaluation context from an archived transaction,
      with every value as it was. _(permissions from `EntityAnalysisModelInvocationContextService.ArchivePermissions`)_
    * `EntityAnalysisModelInvocationContextOverlay`: Sets values in a rule-evaluation context by completion name,
      checking each against its data type. _(permissions from
      `EntityAnalysisModelInvocationContextService.AuthoringPermissions`)_
    * `EntityAnalysisModelDependencyDependents`: Lists every entity that uses an entity, directly or indirectly, and
      whether deleting it would be refused. _(permissions from
      `EntityAnalysisModelDependencyService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### References Gateway Supervisor

- **Hierarchy Placement:** Level 3, child of Detection Model Authoring
- **Semantic Persona:** Routes within the references gateway slice of detection model authoring. Holds no tools; it
  exists so the domain above it chooses between a handful of coherent specialists rather than dozens of leaves.
- **Semantic Routing Keywords:** references gateway, entity, analysis, model, gateway, rule, response, elevation, range
- **Toolbox:** none — routes to 6 leaf agents covering 29 tools
- **Downstream Dependencies:** `entity-analysis-model-gateway-rule-inspector`,
  `entity-analysis-model-gateway-rule-test-bench`, `entity-analysis-model-gateway-rule-author`,
  `entity-analysis-model-response-elevation-range-inspector`,
  `entity-analysis-model-response-elevation-range-test-bench`,
  `entity-analysis-model-response-elevation-range-author`
- **Cross-Domain Reach:** `completions`, `model-invocation-context-and-dependencies`

#### Entity Analysis Model Gateway Rule Inspector (`entity-analysis-model-gateway-rule-inspector`)

- **Hierarchy Placement:** Level 4, child of References Gateway Supervisor
- **Semantic Persona:** Owns the entity analysis model gateway rule slice and reads only; it never changes anything and
  is the safe default for any question about current state.
- **Semantic Routing Keywords:** entity, analysis, model, gateway, rule, inspector
- **Toolbox:**
    * `EntityAnalysisModelGatewayRuleList`: Lists Gateway Rules for the caller's tenant, keyset-paged and capped. _(
      permissions from `EntityAnalysisModelGatewayRuleService.ListPermissions`)_
    * `EntityAnalysisModelGatewayRuleFilterFields`: Lists the fields a query builder JSON filter over Gateway Rules may
      use. _(permissions from `EntityAnalysisModelGatewayRuleService.ListPermissions`)_
    * `EntityAnalysisModelGatewayRuleFilter`: Returns the Gateway Rules matching query builder JSON, keyset-paged and
      capped. Rules whose name starts with Example on the demonstration model are worked examples of the rule language;
      filter Description for the construct wanted. _(permissions from
      `EntityAnalysisModelGatewayRuleService.ListPermissions`)_
    * `EntityAnalysisModelGatewayRuleCount`: Counts the Gateway Rules matching query builder JSON, optionally grouped by
      a field. _(permissions from `EntityAnalysisModelGatewayRuleService.ListPermissions`)_
    * `EntityAnalysisModelGatewayRuleGet`: Returns one Gateway Rule by id, scoped to the caller's tenant. _(permissions
      from `EntityAnalysisModelGatewayRuleService.ReadPermissions`)_
    * `EntityAnalysisModelGatewayRuleGetByGuid`: Returns one Gateway Rule by Guid, scoped to the caller's tenant. _(
      permissions from `EntityAnalysisModelGatewayRuleService.ReadPermissions`)_
    * `EntityAnalysisModelGatewayRuleGetByEntityAnalysisModelId`: Lists Gateway Rules belonging to a given Model, scoped
      to the caller's tenant. _(permissions from `EntityAnalysisModelGatewayRuleService.ReadPermissions`)_
    * `EntityAnalysisModelGatewayRuleListVersions`: Lists the saved versions of one Gateway Rule, newest first and
      capped at the newest 200. _(permissions from
      `EntityAnalysisModelGatewayRuleVersionHistoryService.RequiredPermissions`)_
    * `EntityAnalysisModelList`: Lists Models for the caller's tenant, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Entity Analysis Model Gateway Rule Test Bench (`entity-analysis-model-gateway-rule-test-bench`)

- **Hierarchy Placement:** Level 4, child of References Gateway Supervisor
- **Semantic Persona:** Owns the entity analysis model gateway rule slice and runs the side-effect-free rehearsals:
  validation, rule parsing and trial execution, so a change can be proven before it is made.
- **Semantic Routing Keywords:** entity, analysis, model, gateway, rule, test, bench
- **Toolbox:**
    * `EntityAnalysisModelGatewayRuleValidate`: Validates a Gateway Rule without saving it and returns every failure. _(
      permissions from `EntityAnalysisModelGatewayRuleService.WritePermissions`)_
    * `EntityAnalysisModelGatewayRuleParseRule`: Parses and compiles a Gateway Rule's rule text as the engine would and
      returns each located error. _(permissions from `EntityAnalysisModelGatewayRuleService.WritePermissions`)_
    * `EntityAnalysisModelGatewayRuleExecute`: Runs a Gateway Rule against an invocation context as the engine would and
      returns the result. _(permissions from `EntityAnalysisModelGatewayRuleService.WritePermissions`)_
    * `EntityAnalysisModelGatewayRuleBuildRuleFromBuilderJson`: Runs query builder JSON into a Gateway Rule's rule text
      as the browser builder would, and parses it. _(permissions from
      `EntityAnalysisModelGatewayRuleService.WritePermissions`)_
    * `EntityAnalysisModelList`: Lists Models for the caller's tenant, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelService.RequiredPermissions`)_
    * `EntityAnalysisModelGatewayRuleGetByEntityAnalysisModelId`: Lists Gateway Rules belonging to a given Model, scoped
      to the caller's tenant. _(permissions from `EntityAnalysisModelGatewayRuleService.ReadPermissions`)_
    * `CompletionsGetByEntityAnalysisModelIdParseTypeId`: Gets the payload field completions for an entity analysis
      model and parse type. _(permissions from `CompletionsService.ByParseTypePermissions`)_
    * `QueryBuilderOperatorsList`: Lists every operator the rule builder offers, with the rule text each produces, the
      values it takes and the field data types it applies to. _(permissions from
      `QueryBuilderService.RequiredPermissions`)_
    * `EntityAnalysisModelInvocationContextBlank`: Returns a blank rule-evaluation context for a model, with every name
      a rule can use and its defaults. _(permissions from
      `EntityAnalysisModelInvocationContextService.AuthoringPermissions`)_
    * `EntityAnalysisModelInvocationContextFromRequestJson`: Builds a rule-evaluation context from request JSON with the
      engine's own extraction; stores nothing. _(permissions from
      `EntityAnalysisModelInvocationContextService.AuthoringPermissions`)_
    * `EntityAnalysisModelInvocationContextFromArchive`: Builds a rule-evaluation context from an archived transaction,
      with every value as it was. _(permissions from `EntityAnalysisModelInvocationContextService.ArchivePermissions`)_
    * `EntityAnalysisModelInvocationContextOverlay`: Sets values in a rule-evaluation context by completion name,
      checking each against its data type. _(permissions from
      `EntityAnalysisModelInvocationContextService.AuthoringPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Entity Analysis Model Gateway Rule Author (`entity-analysis-model-gateway-rule-author`)

- **Hierarchy Placement:** Level 4, child of References Gateway Supervisor
- **Semantic Persona:** Owns the entity analysis model gateway rule slice and is the only agent that mutates this slice;
  every call needs explicit confirmation and, where the slice is preservation-managed, a pre-change snapshot.
- **Semantic Routing Keywords:** entity, analysis, model, gateway, rule, author
- **Toolbox:**
    * `EntityAnalysisModelGatewayRuleList`: Lists Gateway Rules for the caller's tenant, keyset-paged and capped. _(
      permissions from `EntityAnalysisModelGatewayRuleService.ListPermissions`)_
    * `EntityAnalysisModelGatewayRuleFilterFields`: Lists the fields a query builder JSON filter over Gateway Rules may
      use. _(permissions from `EntityAnalysisModelGatewayRuleService.ListPermissions`)_
    * `EntityAnalysisModelGatewayRuleFilter`: Returns the Gateway Rules matching query builder JSON, keyset-paged and
      capped. Rules whose name starts with Example on the demonstration model are worked examples of the rule language;
      filter Description for the construct wanted. _(permissions from
      `EntityAnalysisModelGatewayRuleService.ListPermissions`)_
    * `EntityAnalysisModelGatewayRuleCount`: Counts the Gateway Rules matching query builder JSON, optionally grouped by
      a field. _(permissions from `EntityAnalysisModelGatewayRuleService.ListPermissions`)_
    * `EntityAnalysisModelGatewayRuleGet`: Returns one Gateway Rule by id, scoped to the caller's tenant. _(permissions
      from `EntityAnalysisModelGatewayRuleService.ReadPermissions`)_
    * `EntityAnalysisModelGatewayRuleGetByGuid`: Returns one Gateway Rule by Guid, scoped to the caller's tenant. _(
      permissions from `EntityAnalysisModelGatewayRuleService.ReadPermissions`)_
    * `EntityAnalysisModelGatewayRuleGetByEntityAnalysisModelId`: Lists Gateway Rules belonging to a given Model, scoped
      to the caller's tenant. _(permissions from `EntityAnalysisModelGatewayRuleService.ReadPermissions`)_
    * `EntityAnalysisModelGatewayRuleValidate`: Validates a Gateway Rule without saving it and returns every failure. _(
      permissions from `EntityAnalysisModelGatewayRuleService.WritePermissions`)_
    * `EntityAnalysisModelGatewayRuleParseRule`: Parses and compiles a Gateway Rule's rule text as the engine would and
      returns each located error. _(permissions from `EntityAnalysisModelGatewayRuleService.WritePermissions`)_
    * `EntityAnalysisModelGatewayRuleExecute`: Runs a Gateway Rule against an invocation context as the engine would and
      returns the result. _(permissions from `EntityAnalysisModelGatewayRuleService.WritePermissions`)_
    * `EntityAnalysisModelGatewayRuleBuildRuleFromBuilderJson`: Runs query builder JSON into a Gateway Rule's rule text
      as the browser builder would, and parses it. _(permissions from
      `EntityAnalysisModelGatewayRuleService.WritePermissions`)_
    * `EntityAnalysisModelGatewayRuleCreate`: Registers a Gateway Rule under a Model in the caller's tenant; calling
      twice creates two. **Write — confirmation required** _(permissions from
      `EntityAnalysisModelGatewayRuleService.WritePermissions`)_
    * `EntityAnalysisModelGatewayRuleUpdate`: Updates a Gateway Rule in the caller's tenant by id. **Write —
      confirmation required** _(permissions from `EntityAnalysisModelGatewayRuleService.WritePermissions`)_
    * `EntityAnalysisModelGatewayRuleDelete`: Soft-deletes a Gateway Rule in the caller's tenant by id. **Write —
      confirmation required** _(permissions from `EntityAnalysisModelGatewayRuleService.WritePermissions`)_
    * `EntityAnalysisModelGatewayRuleResetCounter`: Resets the activation and evaluation counters for a Gateway Rule in
      the caller's tenant to zero. **Write — confirmation required** _(permissions from
      `EntityAnalysisModelGatewayRuleService.WritePermissions`)_
    * `EntityAnalysisModelList`: Lists Models for the caller's tenant, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelService.RequiredPermissions`)_
    * `CompletionsGetByEntityAnalysisModelIdParseTypeId`: Gets the payload field completions for an entity analysis
      model and parse type. _(permissions from `CompletionsService.ByParseTypePermissions`)_
    * `QueryBuilderOperatorsList`: Lists every operator the rule builder offers, with the rule text each produces, the
      values it takes and the field data types it applies to. _(permissions from
      `QueryBuilderService.RequiredPermissions`)_
    * `EntityAnalysisModelInvocationContextBlank`: Returns a blank rule-evaluation context for a model, with every name
      a rule can use and its defaults. _(permissions from
      `EntityAnalysisModelInvocationContextService.AuthoringPermissions`)_
    * `EntityAnalysisModelInvocationContextFromArchive`: Builds a rule-evaluation context from an archived transaction,
      with every value as it was. _(permissions from `EntityAnalysisModelInvocationContextService.ArchivePermissions`)_
    * `EntityAnalysisModelInvocationContextOverlay`: Sets values in a rule-evaluation context by completion name,
      checking each against its data type. _(permissions from
      `EntityAnalysisModelInvocationContextService.AuthoringPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Entity Analysis Model Gateway Rule Approvals (`entity-analysis-model-gateway-rule-approvals`)

- **Hierarchy Placement:** Level 4, child of References Gateway Supervisor
- **Semantic Persona:** Owns the maker-checker aftermath of the entity analysis model gateway rule slice: resolves a
  rejected submission by resubmitting it unchanged or retracting it to its last approved version. Never creates, updates
  or deletes it.
- **Semantic Routing Keywords:** entity, analysis, model, gateway, rule, approvals, resubmit, retract
- **Toolbox:**
    * `EntityAnalysisModelGatewayRuleResubmit`: Resubmits a rejected Gateway Rule for approval again, unchanged, opening
      a fresh approval cycle. **Write — confirmation required** _(permissions from
      `EntityAnalysisModelGatewayRuleService.WritePermissions`)_
    * `EntityAnalysisModelGatewayRuleRetract`: Retracts a rejected Gateway Rule, restoring it to its last approved
      version without a new approval cycle. **Write — confirmation required** _(permissions from
      `EntityAnalysisModelGatewayRuleService.WritePermissions`)_
    * `EntityAnalysisModelList`: Lists Models for the caller's tenant, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelService.RequiredPermissions`)_
    * `EntityAnalysisModelGatewayRuleGetByEntityAnalysisModelId`: Lists Gateway Rules belonging to a given Model, scoped
      to the caller's tenant. _(permissions from `EntityAnalysisModelGatewayRuleService.ReadPermissions`)_
    * `EntityAnalysisModelGatewayRuleListVersions`: Lists the saved versions of one Gateway Rule, newest first and
      capped at the newest 200. _(permissions from
      `EntityAnalysisModelGatewayRuleVersionHistoryService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### References Payload Contract Supervisor

- **Hierarchy Placement:** Level 3, child of Detection Model Authoring
- **Semantic Persona:** Routes within the references payload contract slice of detection model authoring. Holds no
  tools; it exists so the domain above it chooses between a handful of coherent specialists rather than dozens of
  leaves.
- **Semantic Routing Keywords:** references payload contract, entity, analysis, model, request, path, inline, script,
  potential, multi, part, string, names, by, integer, float, data, type
- **Toolbox:** none — routes to 5 leaf agents covering 21 tools
- **Downstream Dependencies:** `entity-analysis-model-request-x-path-inspector-1`,
  `entity-analysis-model-request-x-path-inspector-2`, `entity-analysis-model-request-x-path-test-bench`,
  `entity-analysis-model-request-x-path-author`, `entity-analysis-observability`

#### Entity Analysis Model Request X Path Inspector 1 (`entity-analysis-model-request-x-path-inspector-1`)

- **Hierarchy Placement:** Level 4, child of References Payload Contract Supervisor
- **Semantic Persona:** Owns the entity analysis model request x path slice end to end, which is small enough that reads
  and writes stay with one agent.
- **Semantic Routing Keywords:** entity, analysis, model, request, path, inspector, 1
- **Toolbox:**
    * `EntityAnalysisModelRequestXPathList`: Lists Request XPaths for the caller's tenant, keyset-paged and capped. _(
      permissions from `EntityAnalysisModelRequestXPathService.ListPermissions`)_
    * `EntityAnalysisModelRequestXPathFilterFields`: Lists the fields a query builder JSON filter over RequestXPaths may
      use. _(permissions from `EntityAnalysisModelRequestXPathService.ListPermissions`)_
    * `EntityAnalysisModelRequestXPathFilter`: Returns the RequestXPaths matching query builder JSON, keyset-paged and
      capped. _(permissions from `EntityAnalysisModelRequestXPathService.ListPermissions`)_
    * `EntityAnalysisModelRequestXPathCount`: Counts the RequestXPaths matching query builder JSON, optionally grouped
      by a field. _(permissions from `EntityAnalysisModelRequestXPathService.ListPermissions`)_
    * `EntityAnalysisModelRequestXPathGet`: Returns one Request XPath by id, scoped to the caller's tenant. _(
      permissions from `EntityAnalysisModelRequestXPathService.ReadPermissions`)_
    * `EntityAnalysisModelRequestXPathGetByEntityAnalysisModelId`: Lists Request XPaths belonging to a given Model,
      scoped to the caller's tenant. _(permissions from
      `EntityAnalysisModelRequestXPathService.ReadByEntityAnalysisModelPermissions`)_
    * `EntityAnalysisModelRequestXPathGetByCasesWorkflowId`: Lists Request XPaths reachable from a given Case Workflow's
      Model, scoped to the caller's tenant. _(permissions from
      `EntityAnalysisModelRequestXPathService.ReadPermissions`)_
    * `EntityAnalysisModelRequestXPathListVersions`: Lists the saved versions of one Request XPath, newest first and
      capped at the newest 200. _(permissions from
      `EntityAnalysisModelRequestXpathVersionHistoryService.RequiredPermissions`)_
    * `EntityAnalysisModelList`: Lists Models for the caller's tenant, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelService.RequiredPermissions`)_
    * `EntityAnalysisModelDependencyDependents`: Lists every entity that uses an entity, directly or indirectly, and
      whether deleting it would be refused. _(permissions from
      `EntityAnalysisModelDependencyService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Entity Analysis Model Request X Path Inspector 2 (`entity-analysis-model-request-x-path-inspector-2`)

- **Hierarchy Placement:** Level 4, child of References Payload Contract Supervisor
- **Semantic Persona:** Owns the entity analysis model request x path slice end to end, which is small enough that reads
  and writes stay with one agent.
- **Semantic Routing Keywords:** entity, analysis, model, request, path, inspector, 2
- **Toolbox:**
    * `EntityAnalysisModelRequestXPathGetByOverrideKey`: Lists Request XPaths flagged for Override, scoped to the
      caller's tenant. _(permissions from `EntityAnalysisModelRequestXPathService.OverridePermissions`)_
    * `EntityAnalysisModelRequestXPathGetByEntityAnalysisModelIdByDataType`: Lists String, Integer or Float Request
      XPaths belonging to a given Model, scoped to the caller's tenant. _(permissions from
      `EntityAnalysisModelRequestXPathService.ReadByDataTypePermissions`)_
    * `EntityAnalysisModelList`: Lists Models for the caller's tenant, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Entity Analysis Model Request X Path Test Bench (`entity-analysis-model-request-x-path-test-bench`)

- **Hierarchy Placement:** Level 4, child of References Payload Contract Supervisor
- **Semantic Persona:** Owns the entity analysis model request x path slice and runs the side-effect-free rehearsals:
  validation, rule parsing and trial execution, so a change can be proven before it is made.
- **Semantic Routing Keywords:** entity, analysis, model, request, path, test, bench
- **Toolbox:**
    * `EntityAnalysisModelRequestXPathValidate`: Validates a RequestXPath without saving it and returns every failure.
      _(permissions from `EntityAnalysisModelRequestXPathService.WritePermissions`)_
    * `EntityAnalysisModelList`: Lists Models for the caller's tenant, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Entity Analysis Model Request X Path Author (`entity-analysis-model-request-x-path-author`)

- **Hierarchy Placement:** Level 4, child of References Payload Contract Supervisor
- **Semantic Persona:** Owns the entity analysis model request x path slice and is the only agent that mutates this
  slice; every call needs explicit confirmation and, where the slice is preservation-managed, a pre-change snapshot.
- **Semantic Routing Keywords:** entity, analysis, model, request, path, author
- **Toolbox:**
    * `EntityAnalysisModelRequestXPathList`: Lists Request XPaths for the caller's tenant, keyset-paged and capped. _(
      permissions from `EntityAnalysisModelRequestXPathService.ListPermissions`)_
    * `EntityAnalysisModelRequestXPathFilterFields`: Lists the fields a query builder JSON filter over RequestXPaths may
      use. _(permissions from `EntityAnalysisModelRequestXPathService.ListPermissions`)_
    * `EntityAnalysisModelRequestXPathFilter`: Returns the RequestXPaths matching query builder JSON, keyset-paged and
      capped. _(permissions from `EntityAnalysisModelRequestXPathService.ListPermissions`)_
    * `EntityAnalysisModelRequestXPathCount`: Counts the RequestXPaths matching query builder JSON, optionally grouped
      by a field. _(permissions from `EntityAnalysisModelRequestXPathService.ListPermissions`)_
    * `EntityAnalysisModelRequestXPathGet`: Returns one Request XPath by id, scoped to the caller's tenant. _(
      permissions from `EntityAnalysisModelRequestXPathService.ReadPermissions`)_
    * `EntityAnalysisModelRequestXPathGetByEntityAnalysisModelId`: Lists Request XPaths belonging to a given Model,
      scoped to the caller's tenant. _(permissions from
      `EntityAnalysisModelRequestXPathService.ReadByEntityAnalysisModelPermissions`)_
    * `EntityAnalysisModelRequestXPathGetByCasesWorkflowId`: Lists Request XPaths reachable from a given Case Workflow's
      Model, scoped to the caller's tenant. _(permissions from
      `EntityAnalysisModelRequestXPathService.ReadPermissions`)_
    * `EntityAnalysisModelRequestXPathGetByOverrideKey`: Lists Request XPaths flagged for Override, scoped to the
      caller's tenant. _(permissions from `EntityAnalysisModelRequestXPathService.OverridePermissions`)_
    * `EntityAnalysisModelRequestXPathGetByEntityAnalysisModelIdByDataType`: Lists String, Integer or Float Request
      XPaths belonging to a given Model, scoped to the caller's tenant. _(permissions from
      `EntityAnalysisModelRequestXPathService.ReadByDataTypePermissions`)_
    * `EntityAnalysisModelRequestXPathValidate`: Validates a RequestXPath without saving it and returns every failure.
      _(permissions from `EntityAnalysisModelRequestXPathService.WritePermissions`)_
    * `EntityAnalysisModelRequestXPathCreate`: Creates a Request XPath under a Model in the caller's tenant; calling
      twice creates two. **Write — confirmation required** _(permissions from
      `EntityAnalysisModelRequestXPathService.WritePermissions`)_
    * `EntityAnalysisModelRequestXPathUpdate`: Updates a Request XPath in the caller's tenant by id. **Write —
      confirmation required** _(permissions from `EntityAnalysisModelRequestXPathService.WritePermissions`)_
    * `EntityAnalysisModelRequestXPathDelete`: Soft-deletes a Request XPath in the caller's tenant by id. **Write —
      confirmation required** _(permissions from `EntityAnalysisModelRequestXPathService.WritePermissions`)_
    * `EntityAnalysisModelRequestXPathResubmit`: Resubmits a rejected Request XPath for approval again, unchanged,
      opening a fresh approval cycle. **Write — confirmation required** _(permissions from
      `EntityAnalysisModelRequestXPathService.WritePermissions`)_
    * `EntityAnalysisModelRequestXPathRetract`: Retracts a rejected Request XPath, restoring it to its last approved
      version without a new approval cycle. **Write — confirmation required** _(permissions from
      `EntityAnalysisModelRequestXPathService.WritePermissions`)_
    * `EntityAnalysisModelList`: Lists Models for the caller's tenant, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelService.RequiredPermissions`)_
    * `EntityAnalysisModelDependencyDependents`: Lists every entity that uses an entity, directly or indirectly, and
      whether deleting it would be refused. _(permissions from
      `EntityAnalysisModelDependencyService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Entity Analysis Observability (`entity-analysis-observability`)

- **Hierarchy Placement:** Level 4, child of References Payload Contract Supervisor
- **Semantic Persona:** Owns the entity analysis observability slice end to end, which is small enough that reads and
  writes stay with one agent.
- **Semantic Routing Keywords:** entity, analysis, inline, script, potential, multi, part, string, names, request, path,
  by, integer, float, data, type
- **Toolbox:**
    * `EntityAnalysisInlineScriptList`: Lists registered Inline Scripts from the system-wide catalogue, keyset-paged and
      capped. _(permissions from `EntityAnalysisInlineScriptService.ListPermissions`)_
    * `EntityAnalysisInlineScriptFilterFields`: Lists the fields a query builder JSON filter over Entity Analysis Inline
      Scripts may use. _(permissions from `EntityAnalysisInlineScriptService.ListPermissions`)_
    * `EntityAnalysisInlineScriptFilter`: Returns the Entity Analysis Inline Scripts matching query builder JSON,
      keyset-paged and capped. _(permissions from `EntityAnalysisInlineScriptService.ListPermissions`)_
    * `EntityAnalysisInlineScriptCount`: Counts the Entity Analysis Inline Scripts matching query builder JSON,
      optionally grouped by a field. _(permissions from `EntityAnalysisInlineScriptService.ListPermissions`)_
    * `EntityAnalysisPotentialMultiPartStringNamesGetById`: Lists the names of potential multi-part string fields for an
      entity analysis model, by model Id. _(permissions from
      `EntityAnalysisPotentialMultiPartStringNamesService.RequiredPermissions`)_
    * `EntityAnalysisPotentialMultiPartStringNamesGetByGuid`: Lists the names of potential multi-part string fields for
      an entity analysis model, by model Guid. _(permissions from
      `EntityAnalysisPotentialMultiPartStringNamesService.RequiredPermissions`)_
    * `EntityAnalysisRequestXPathInlineScriptNamesByStringIntegerFloatDataTypeGet`: Lists the String and Float fields of
      an Entity Analysis Model usable as search keys. _(permissions from
      `EntityAnalysisRequestXPathInlineScriptNamesByStringIntegerFloatDataTypeService.RequiredPermissions`)_
    * `EntityAnalysisModelNumericRequestXPathNamesGet`: Lists the numeric request fields of an Entity Analysis Model,
      for the
      Case Workflow Value field. _(permissions from
      `EntityAnalysisModelNumericRequestXPathNamesService.RequiredPermissions`)_
    * `EntityAnalysisModelList`: Lists Models for the caller's tenant, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### References Watchlists Supervisor

- **Hierarchy Placement:** Level 3, child of Detection Model Authoring
- **Semantic Persona:** Routes within the references watchlists slice of detection model authoring. Holds no tools; it
  exists so the domain above it chooses between a handful of coherent specialists rather than dozens of leaves.
- **Semantic Routing Keywords:** references watchlists, entity, analysis, model, sanction, tag
- **Toolbox:** none — routes to 6 leaf agents covering 22 tools
- **Downstream Dependencies:** `entity-analysis-model-sanction-inspector`, `entity-analysis-model-sanction-test-bench`,
  `entity-analysis-model-sanction-author`, `entity-analysis-model-tag-inspector`,
  `entity-analysis-model-tag-test-bench`, `entity-analysis-model-tag-author`
- **Cross-Domain Reach:** `completions`

#### Entity Analysis Model Sanction Inspector (`entity-analysis-model-sanction-inspector`)

- **Hierarchy Placement:** Level 4, child of References Watchlists Supervisor
- **Semantic Persona:** Owns the entity analysis model sanction slice and reads only; it never changes anything and is
  the safe default for any question about current state.
- **Semantic Routing Keywords:** entity, analysis, model, sanction, inspector
- **Toolbox:**
    * `EntityAnalysisModelSanctionList`: Lists Sanction checks for the caller's tenant, keyset-paged and capped. _(
      permissions from `EntityAnalysisModelSanctionService.ListPermissions`)_
    * `EntityAnalysisModelSanctionFilterFields`: Lists the fields a query builder JSON filter over Sanctions may use. _(
      permissions from `EntityAnalysisModelSanctionService.ListPermissions`)_
    * `EntityAnalysisModelSanctionFilter`: Returns the Sanctions matching query builder JSON, keyset-paged and capped.
      _(permissions from `EntityAnalysisModelSanctionService.ListPermissions`)_
    * `EntityAnalysisModelSanctionCount`: Counts the Sanctions matching query builder JSON, optionally grouped by a
      field. _(permissions from `EntityAnalysisModelSanctionService.ListPermissions`)_
    * `EntityAnalysisModelSanctionGet`: Returns one Sanction check by id, scoped to the caller's tenant. _(permissions
      from `EntityAnalysisModelSanctionService.ReadPermissions`)_
    * `EntityAnalysisModelSanctionGetByGuid`: Returns one Sanction check by Guid, scoped to the caller's tenant. _(
      permissions from `EntityAnalysisModelSanctionService.ReadPermissions`)_
    * `EntityAnalysisModelSanctionGetByEntityAnalysisModelId`: Lists Sanction checks belonging to a given Model, scoped
      to the caller's tenant. _(permissions from `EntityAnalysisModelSanctionService.ReadPermissions`)_
    * `EntityAnalysisModelSanctionListVersions`: Lists the saved versions of one Sanction, newest first and capped at
      the newest 200. _(permissions from `EntityAnalysisModelSanctionVersionHistoryService.RequiredPermissions`)_
    * `EntityAnalysisModelList`: Lists Models for the caller's tenant, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelService.RequiredPermissions`)_
    * `EntityAnalysisModelDependencyDependents`: Lists every entity that uses an entity, directly or indirectly, and
      whether deleting it would be refused. _(permissions from
      `EntityAnalysisModelDependencyService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Entity Analysis Model Sanction Test Bench (`entity-analysis-model-sanction-test-bench`)

- **Hierarchy Placement:** Level 4, child of References Watchlists Supervisor
- **Semantic Persona:** Owns the entity analysis model sanction slice and runs the side-effect-free rehearsals:
  validation, rule parsing and trial execution, so a change can be proven before it is made.
- **Semantic Routing Keywords:** entity, analysis, model, sanction, test, bench
- **Toolbox:**
    * `EntityAnalysisModelSanctionValidate`: Validates a Sanction without saving it and returns every failure. _(
      permissions from `EntityAnalysisModelSanctionService.WritePermissions`)_
    * `EntityAnalysisModelList`: Lists Models for the caller's tenant, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelService.RequiredPermissions`)_
    * `EntityAnalysisPotentialMultiPartStringNamesGetById`: Lists the names of potential multi-part string fields for an
      entity analysis model, by model Id. _(permissions from
      `EntityAnalysisPotentialMultiPartStringNamesService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Entity Analysis Model Sanction Author (`entity-analysis-model-sanction-author`)

- **Hierarchy Placement:** Level 4, child of References Watchlists Supervisor
- **Semantic Persona:** Owns the entity analysis model sanction slice and is the only agent that mutates this slice;
  every call needs explicit confirmation and, where the slice is preservation-managed, a pre-change snapshot.
- **Semantic Routing Keywords:** entity, analysis, model, sanction, author
- **Toolbox:**
    * `EntityAnalysisModelSanctionList`: Lists Sanction checks for the caller's tenant, keyset-paged and capped. _(
      permissions from `EntityAnalysisModelSanctionService.ListPermissions`)_
    * `EntityAnalysisModelSanctionFilterFields`: Lists the fields a query builder JSON filter over Sanctions may use. _(
      permissions from `EntityAnalysisModelSanctionService.ListPermissions`)_
    * `EntityAnalysisModelSanctionFilter`: Returns the Sanctions matching query builder JSON, keyset-paged and capped.
      _(permissions from `EntityAnalysisModelSanctionService.ListPermissions`)_
    * `EntityAnalysisModelSanctionCount`: Counts the Sanctions matching query builder JSON, optionally grouped by a
      field. _(permissions from `EntityAnalysisModelSanctionService.ListPermissions`)_
    * `EntityAnalysisModelSanctionGet`: Returns one Sanction check by id, scoped to the caller's tenant. _(permissions
      from `EntityAnalysisModelSanctionService.ReadPermissions`)_
    * `EntityAnalysisModelSanctionGetByGuid`: Returns one Sanction check by Guid, scoped to the caller's tenant. _(
      permissions from `EntityAnalysisModelSanctionService.ReadPermissions`)_
    * `EntityAnalysisModelSanctionGetByEntityAnalysisModelId`: Lists Sanction checks belonging to a given Model, scoped
      to the caller's tenant. _(permissions from `EntityAnalysisModelSanctionService.ReadPermissions`)_
    * `EntityAnalysisModelSanctionValidate`: Validates a Sanction without saving it and returns every failure. _(
      permissions from `EntityAnalysisModelSanctionService.WritePermissions`)_
    * `EntityAnalysisModelSanctionCreate`: Registers a Sanction check under a Model in the caller's tenant; calling
      twice creates two. **Write — confirmation required** _(permissions from
      `EntityAnalysisModelSanctionService.WritePermissions`)_
    * `EntityAnalysisModelSanctionUpdate`: Updates a Sanction check in the caller's tenant by id. **Write — confirmation
      required** _(permissions from `EntityAnalysisModelSanctionService.WritePermissions`)_
    * `EntityAnalysisModelSanctionDelete`: Soft-deletes a Sanction check in the caller's tenant by id. **Write —
      confirmation required** _(permissions from `EntityAnalysisModelSanctionService.WritePermissions`)_
    * `EntityAnalysisModelSanctionResubmit`: Resubmits a rejected Sanction check for approval again, unchanged, opening
      a fresh approval cycle. **Write — confirmation required** _(permissions from
      `EntityAnalysisModelSanctionService.WritePermissions`)_
    * `EntityAnalysisModelSanctionRetract`: Retracts a rejected Sanction check, restoring it to its last approved
      version without a new approval cycle. **Write — confirmation required** _(permissions from
      `EntityAnalysisModelSanctionService.WritePermissions`)_
    * `EntityAnalysisModelList`: Lists Models for the caller's tenant, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelService.RequiredPermissions`)_
    * `EntityAnalysisPotentialMultiPartStringNamesGetById`: Lists the names of potential multi-part string fields for an
      entity analysis model, by model Id. _(permissions from
      `EntityAnalysisPotentialMultiPartStringNamesService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Entity Analysis Model Tag Inspector (`entity-analysis-model-tag-inspector`)

- **Hierarchy Placement:** Level 4, child of References Watchlists Supervisor
- **Semantic Persona:** Owns the entity analysis model tag slice and reads only; it never changes anything and is the
  safe default for any question about current state.
- **Semantic Routing Keywords:** entity, analysis, model, tag, inspector
- **Toolbox:**
    * `EntityAnalysisModelTagList`: Lists Tags for the caller's tenant, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelTagService.RequiredPermissions`)_
    * `EntityAnalysisModelTagFilterFields`: Lists the fields a query builder JSON filter over Tags may use. _(
      permissions from `EntityAnalysisModelTagService.RequiredPermissions`)_
    * `EntityAnalysisModelTagFilter`: Returns the Tags matching query builder JSON, keyset-paged and capped. _(
      permissions from `EntityAnalysisModelTagService.RequiredPermissions`)_
    * `EntityAnalysisModelTagCount`: Counts the Tags matching query builder JSON, optionally grouped by a field. _(
      permissions from `EntityAnalysisModelTagService.RequiredPermissions`)_
    * `EntityAnalysisModelTagGet`: Returns one Tag by id, scoped to the caller's tenant. _(permissions from
      `EntityAnalysisModelTagService.RequiredPermissions`)_
    * `EntityAnalysisModelTagGetByGuid`: Returns one Tag by Guid, scoped to the caller's tenant. _(permissions from
      `EntityAnalysisModelTagService.RequiredPermissions`)_
    * `EntityAnalysisModelTagGetByEntityAnalysisModelId`: Lists the Active Tags belonging to a given Model, ordered by
      Name, scoped to the caller's tenant. _(permissions from `EntityAnalysisModelTagService.RequiredPermissions`)_
    * `EntityAnalysisModelTagListVersions`: Lists the saved versions of one Tag, newest first and capped at the newest
        200. _(permissions from `EntityAnalysisModelTagVersionHistoryService.RequiredPermissions`)_
    * `EntityAnalysisModelList`: Lists Models for the caller's tenant, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Entity Analysis Model Tag Test Bench (`entity-analysis-model-tag-test-bench`)

- **Hierarchy Placement:** Level 4, child of References Watchlists Supervisor
- **Semantic Persona:** Owns the entity analysis model tag slice and runs the side-effect-free rehearsals: validation,
  rule parsing and trial execution, so a change can be proven before it is made.
- **Semantic Routing Keywords:** entity, analysis, model, tag, test, bench
- **Toolbox:**
    * `EntityAnalysisModelTagValidate`: Validates a Tag without saving it and returns every failure. _(permissions from
      `EntityAnalysisModelTagService.RequiredPermissions`)_
    * `EntityAnalysisModelList`: Lists Models for the caller's tenant, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Entity Analysis Model Tag Author (`entity-analysis-model-tag-author`)

- **Hierarchy Placement:** Level 4, child of References Watchlists Supervisor
- **Semantic Persona:** Owns the entity analysis model tag slice and is the only agent that mutates this slice; every
  call needs explicit confirmation and, where the slice is preservation-managed, a pre-change snapshot.
- **Semantic Routing Keywords:** entity, analysis, model, tag, author
- **Toolbox:**
    * `EntityAnalysisModelTagList`: Lists Tags for the caller's tenant, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelTagService.RequiredPermissions`)_
    * `EntityAnalysisModelTagFilterFields`: Lists the fields a query builder JSON filter over Tags may use. _(
      permissions from `EntityAnalysisModelTagService.RequiredPermissions`)_
    * `EntityAnalysisModelTagFilter`: Returns the Tags matching query builder JSON, keyset-paged and capped. _(
      permissions from `EntityAnalysisModelTagService.RequiredPermissions`)_
    * `EntityAnalysisModelTagCount`: Counts the Tags matching query builder JSON, optionally grouped by a field. _(
      permissions from `EntityAnalysisModelTagService.RequiredPermissions`)_
    * `EntityAnalysisModelTagGet`: Returns one Tag by id, scoped to the caller's tenant. _(permissions from
      `EntityAnalysisModelTagService.RequiredPermissions`)_
    * `EntityAnalysisModelTagGetByGuid`: Returns one Tag by Guid, scoped to the caller's tenant. _(permissions from
      `EntityAnalysisModelTagService.RequiredPermissions`)_
    * `EntityAnalysisModelTagGetByEntityAnalysisModelId`: Lists the Active Tags belonging to a given Model, ordered by
      Name, scoped to the caller's tenant. _(permissions from `EntityAnalysisModelTagService.RequiredPermissions`)_
    * `EntityAnalysisModelTagValidate`: Validates a Tag without saving it and returns every failure. _(permissions from
      `EntityAnalysisModelTagService.RequiredPermissions`)_
    * `EntityAnalysisModelTagCreate`: Registers a Tag under a Model in the caller's tenant; calling twice creates two.
      **Write — confirmation required** _(permissions from `EntityAnalysisModelTagService.RequiredPermissions`)_
    * `EntityAnalysisModelTagUpdate`: Updates a Tag in the caller's tenant by id. **Write — confirmation required** _(
      permissions from `EntityAnalysisModelTagService.RequiredPermissions`)_
    * `EntityAnalysisModelTagDelete`: Soft-deletes a Tag in the caller's tenant by id. **Write — confirmation required**
      _(permissions from `EntityAnalysisModelTagService.RequiredPermissions`)_
    * `EntityAnalysisModelTagResubmit`: Resubmits a rejected Tag for approval again, unchanged, opening a fresh approval
      cycle. **Write — confirmation required** _(permissions from
      `EntityAnalysisModelTagService.RequiredPermissions`)_
    * `EntityAnalysisModelTagRetract`: Retracts a rejected Tag, restoring it to its last approved version without a new
      approval cycle. **Write — confirmation required** _(permissions from
      `EntityAnalysisModelTagService.RequiredPermissions`)_
    * `EntityAnalysisModelList`: Lists Models for the caller's tenant, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Entity Analysis Model Response Elevation Range Inspector (`entity-analysis-model-response-elevation-range-inspector`)

- **Hierarchy Placement:** Level 4, child of References Gateway Supervisor
- **Semantic Persona:** Owns the entity analysis model response elevation range slice and reads only; it never changes
  anything and is the
  safe default for any question about current state.
- **Semantic Routing Keywords:** entity, analysis, model, response, elevation, range, inspector
- **Toolbox:**
    * `EntityAnalysisModelResponseElevationRangeList`: Lists Response Elevation Ranges for the caller's tenant,
      keyset-paged and capped. _(permissions from
      `EntityAnalysisModelResponseElevationRangeService.RequiredPermissions`)_
    * `EntityAnalysisModelResponseElevationRangeFilterFields`: Lists the fields a query builder JSON filter over
      Response Elevation Ranges may use. _(permissions from
      `EntityAnalysisModelResponseElevationRangeService.RequiredPermissions`)_
    * `EntityAnalysisModelResponseElevationRangeFilter`: Returns the Response Elevation Ranges matching query builder
      JSON, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelResponseElevationRangeService.RequiredPermissions`)_
    * `EntityAnalysisModelResponseElevationRangeCount`: Counts the Response Elevation Ranges matching query builder
      JSON, optionally grouped by a field. _(permissions from
      `EntityAnalysisModelResponseElevationRangeService.RequiredPermissions`)_
    * `EntityAnalysisModelResponseElevationRangeGet`: Returns one Response Elevation Range by id, scoped to the caller's
      tenant. _(permissions from
      `EntityAnalysisModelResponseElevationRangeService.RequiredPermissions`)_
    * `EntityAnalysisModelResponseElevationRangeGetByGuid`: Returns one Response Elevation Range by Guid, scoped to the
      caller's tenant. _(permissions from
      `EntityAnalysisModelResponseElevationRangeService.RequiredPermissions`)_
    * `EntityAnalysisModelResponseElevationRangeGetByEntityAnalysisModelId`: Lists the Active Response Elevation Ranges
      belonging to a given Model, ordered by
      Name, scoped to the caller's tenant. _(permissions from
      `EntityAnalysisModelResponseElevationRangeService.RequiredPermissions`)_
    * `EntityAnalysisModelResponseElevationRangeListVersions`: Lists the saved versions of one Response Elevation Range,
      newest first and capped at the newest 200. _(permissions from
      `EntityAnalysisModelResponseElevationRangeVersionHistoryService.RequiredPermissions`)_
    * `EntityAnalysisModelList`: Lists Models for the caller's tenant, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Entity Analysis Model Response Elevation Range Test Bench (`entity-analysis-model-response-elevation-range-test-bench`)

- **Hierarchy Placement:** Level 4, child of References Gateway Supervisor
- **Semantic Persona:** Owns the entity analysis model response elevation range slice and runs the side-effect-free
  rehearsals: validation,
  rule parsing and trial execution, so a change can be proven before it is made.
- **Semantic Routing Keywords:** entity, analysis, model, response, elevation, range, test, bench
- **Toolbox:**
    * `EntityAnalysisModelResponseElevationRangeValidate`: Validates a Response Elevation Range without saving it and
      returns every failure. _(permissions from
      `EntityAnalysisModelResponseElevationRangeService.RequiredPermissions`)_
    * `EntityAnalysisModelList`: Lists Models for the caller's tenant, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Entity Analysis Model Response Elevation Range Author (`entity-analysis-model-response-elevation-range-author`)

- **Hierarchy Placement:** Level 4, child of References Gateway Supervisor
- **Semantic Persona:** Owns the entity analysis model response elevation range slice and is the only agent that mutates
  this slice; every
  call needs explicit confirmation and, where the slice is preservation-managed, a pre-change snapshot.
- **Semantic Routing Keywords:** entity, analysis, model, response, elevation, range, author
- **Toolbox:**
    * `EntityAnalysisModelResponseElevationRangeList`: Lists Response Elevation Ranges for the caller's tenant,
      keyset-paged and capped. _(permissions from
      `EntityAnalysisModelResponseElevationRangeService.RequiredPermissions`)_
    * `EntityAnalysisModelResponseElevationRangeFilterFields`: Lists the fields a query builder JSON filter over
      Response Elevation Ranges may use. _(permissions from
      `EntityAnalysisModelResponseElevationRangeService.RequiredPermissions`)_
    * `EntityAnalysisModelResponseElevationRangeFilter`: Returns the Response Elevation Ranges matching query builder
      JSON, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelResponseElevationRangeService.RequiredPermissions`)_
    * `EntityAnalysisModelResponseElevationRangeCount`: Counts the Response Elevation Ranges matching query builder
      JSON, optionally grouped by a field. _(permissions from
      `EntityAnalysisModelResponseElevationRangeService.RequiredPermissions`)_
    * `EntityAnalysisModelResponseElevationRangeGet`: Returns one Response Elevation Range by id, scoped to the caller's
      tenant. _(permissions from
      `EntityAnalysisModelResponseElevationRangeService.RequiredPermissions`)_
    * `EntityAnalysisModelResponseElevationRangeGetByGuid`: Returns one Response Elevation Range by Guid, scoped to the
      caller's tenant. _(permissions from
      `EntityAnalysisModelResponseElevationRangeService.RequiredPermissions`)_
    * `EntityAnalysisModelResponseElevationRangeGetByEntityAnalysisModelId`: Lists the Active Response Elevation Ranges
      belonging to a given Model, ordered by
      Name, scoped to the caller's tenant. _(permissions from
      `EntityAnalysisModelResponseElevationRangeService.RequiredPermissions`)_
    * `EntityAnalysisModelResponseElevationRangeValidate`: Validates a Response Elevation Range without saving it and
      returns every failure. _(permissions from
      `EntityAnalysisModelResponseElevationRangeService.RequiredPermissions`)_
    * `EntityAnalysisModelResponseElevationRangeCreate`: Registers a Response Elevation Range under a Model in the
      caller's tenant; calling twice creates two. **Write — confirmation required** _(permissions from
      `EntityAnalysisModelResponseElevationRangeService.RequiredPermissions`)_
    * `EntityAnalysisModelResponseElevationRangeUpdate`: Updates a Response Elevation Range in the caller's tenant by
      id. **Write — confirmation required** _(permissions from
      `EntityAnalysisModelResponseElevationRangeService.RequiredPermissions`)_
    * `EntityAnalysisModelResponseElevationRangeDelete`: Soft-deletes a Response Elevation Range in the caller's tenant
      by id. **Write — confirmation required**
      _(permissions from `EntityAnalysisModelResponseElevationRangeService.RequiredPermissions`)_
    * `EntityAnalysisModelResponseElevationRangeResubmit`: Resubmits a rejected Response Elevation Range for approval
      again, unchanged, opening a fresh approval
      cycle. **Write — confirmation required** _(permissions from
      `EntityAnalysisModelResponseElevationRangeService.RequiredPermissions`)_
    * `EntityAnalysisModelResponseElevationRangeRetract`: Retracts a rejected Response Elevation Range, restoring it to
      its last approved version without a new
      approval cycle. **Write — confirmation required** _(permissions from
      `EntityAnalysisModelResponseElevationRangeService.RequiredPermissions`)_
    * `EntityAnalysisModelList`: Lists Models for the caller's tenant, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

---

## Model Risk and Analytics (`model-risk`)

#### Model Risk and Analytics

- **Hierarchy Placement:** Level 2, child of Jooby
- **Semantic Persona:** Owns everything that trains, validates, promotes and explains a model: Exhaustive search,
  Advanced Analytics, backtesting, integrity and HTTP adaptation. This is the model-risk-management function and the
  only place a model's predictive behaviour changes.
- **Semantic Routing Keywords:** train, training run, promote, rollback, backtest, calibration, anomaly, classifier,
  regressor, clusterer, model integrity, drift, explainability
- **Toolbox:** none — routes to 4 supervisors and 3 leaf agents covering 165 tools
- **Downstream Dependencies:** `model-risk.advanced-analytics`, `model-risk.advanced-analytics-training`,
  `model-risk.exhaustive`, `model-risk.validation`, `advanced-analytics-training-data`, `svirfd-author`,
  `model-governance`
- **Cross-Domain Reach:** `completions`

#### Advanced Analytics Training Data (`advanced-analytics-training-data`)

- **Hierarchy Placement:** Level 3, child of Model Risk and Analytics
- **Semantic Persona:** Turns a table somebody has queried into the numeric training data a run reads, choosing columns
  by name and packing the outcome last. It trains nothing. It hangs off the domain rather than off the training
  supervisor because a leaf cannot delegate, so a pointer prepared below the supervisor could never be handed back up to
  it.
- **Semantic Routing Keywords:** training data, data pointer, cache pointer, label column, predictors, prepare, matrix
- **Toolbox:**
    * `AdvancedAnalyticsTrainingDataPut`: Turns a cached table into the numeric training data a run reads, by named
      columns, and returns the cache pointer to submit against. **Write — confirmation required** _(permissions from
      `AdvancedAnalyticsPermissionSpecifications.TrainingOnly`)_
    * `AdvancedAnalyticsTrainingDataGet`: Reports the shape, size and expiry of training data already put in the cache,
      or nothing when it has expired. _(permissions from `AdvancedAnalyticsPermissionSpecifications.AnalyticsOnly`)_
    * `AdvancedAnalyticsTrainingDataDescribeArchive`: Says how many real transactions a model holds, how many carry each
      tag, and which columns can predict. _(permissions from
      `AdvancedAnalyticsPermissionSpecifications.TrainingOnly`)_
    * `AdvancedAnalyticsTrainingDataPutFromArchive`: Prepares training data from a model's real archived transactions,
      classed by tags or by anomaly, and returns the cache pointer. **Write — confirmation required** _(permissions from
      `AdvancedAnalyticsPermissionSpecifications.TrainingOnly`)_
    * `AdvancedAnalyticsTrainingDataScreen`: Names the predictors that never vary, may leak the class or move together, without returning rows. _(permissions from
      `AdvancedAnalyticsPermissionSpecifications.TrainingOnly`)_
    * `AdvancedAnalyticsTrainingDataLabelByAnomaly`: Replaces the class of prepared training data with what anomaly detection finds unusual. **Write — confirmation required** _(permissions from
      `AdvancedAnalyticsPermissionSpecifications.TrainingOnly`)_
    * `AdvancedAnalyticsTrainingDataSplit`: Splits prepared training data into train, validation and test rows that classifiers then use. **Write — confirmation required** _(permissions from
      `AdvancedAnalyticsPermissionSpecifications.TrainingOnly`)_
    * `AdvancedAnalyticsTrainingDataBalance`: Samples the larger class of the train rows down to the smaller. **Write — confirmation required** _(permissions from
      `AdvancedAnalyticsPermissionSpecifications.TrainingOnly`)_
    * `AdvancedAnalyticsTrainingDataBootstrap`: Adds synthetic rows of the smaller class to the train rows. **Write — confirmation required** _(permissions from
      `AdvancedAnalyticsPermissionSpecifications.TrainingOnly`)_
    * `EntityAnalysisModelList`: Lists Models for the caller's tenant, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Advanced Analytics Supervisor

- **Hierarchy Placement:** Level 3, child of Model Risk and Analytics
- **Semantic Persona:** Routes within the advanced analytics slice of model risk and analytics. Holds no tools; it
  exists so the domain above it chooses between a handful of coherent specialists rather than dozens of leaves.
- **Semantic Routing Keywords:** advanced analytics, advanced, analytics, instance, model
- **Toolbox:** none — routes to 5 leaf agents covering 19 tools
- **Downstream Dependencies:** `advanced-analytics-instance-inspector`, `advanced-analytics-instance-test-bench`,
  `advanced-analytics-instance-author`, `advanced-analytics-model-inspector`, `advanced-analytics-model-author`

#### AskJooby Analytics Instance Inspector (`advanced-analytics-instance-inspector`)

- **Hierarchy Placement:** Level 4, child of Advanced Analytics Supervisor
- **Semantic Persona:** Owns the AskJooby analytics instance slice and reads only; it never changes anything and is the
  safe default for any question about current state.
- **Semantic Routing Keywords:** advanced, analytics, instance, inspector
- **Toolbox:**
    * `AskJoobyAnalyticsInstanceGet`: Returns one AskJooby Analytics instance by id, scoped to the caller's tenant. _(
      permissions from `AdvancedAnalyticsPermissionSpecifications.AnalyticsOnly`)_
    * `AskJoobyAnalyticsInstanceGetByGuid`: Returns one AskJooby Analytics instance by Guid, scoped to the caller's
      tenant. _(permissions from `AdvancedAnalyticsPermissionSpecifications.AnalyticsOnly`)_
    * `AskJoobyAnalyticsInstanceList`: Lists AskJooby Analytics instances for the caller's tenant, keyset-paged and
      capped. _(permissions from `AdvancedAnalyticsPermissionSpecifications.AnalyticsOnly`)_
    * `AskJoobyAnalyticsInstanceFilterFields`: Lists the fields a query builder JSON filter over Advanced Analytics
      instances may use. _(permissions from `AdvancedAnalyticsPermissionSpecifications.AnalyticsOnly`)_
    * `AskJoobyAnalyticsInstanceFilter`: Returns the AskJooby Analytics instances matching query builder JSON,
      keyset-paged and capped. _(permissions from `AdvancedAnalyticsPermissionSpecifications.AnalyticsOnly`)_
    * `AskJoobyAnalyticsInstanceCount`: Counts the AskJooby Analytics instances matching query builder JSON, optionally
      grouped by a field. _(permissions from `AdvancedAnalyticsPermissionSpecifications.AnalyticsOnly`)_
    * `EntityAnalysisModelList`: Lists Models for the caller's tenant, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### AskJooby Analytics Instance Test Bench (`advanced-analytics-instance-test-bench`)

- **Hierarchy Placement:** Level 4, child of Advanced Analytics Supervisor
- **Semantic Persona:** Owns the AskJooby analytics instance slice and runs the side-effect-free rehearsals: validation,
  rule parsing and trial execution, so a change can be proven before it is made.
- **Semantic Routing Keywords:** advanced, analytics, instance, test, bench
- **Toolbox:**
    * `AskJoobyAnalyticsInstanceValidate`: Validates an AskJooby Analytics instance without saving it and returns every
      failure. _(permissions from `AdvancedAnalyticsPermissionSpecifications.AnalyticsOnly`)_
    * `AskJoobyAnalyticsInstanceList`: Lists AskJooby Analytics instances for the caller's tenant, keyset-paged and
      capped. _(permissions from `AdvancedAnalyticsPermissionSpecifications.AnalyticsOnly`)_
- **Downstream Dependencies:** none (leaf)

#### AskJooby Analytics Instance Author (`advanced-analytics-instance-author`)

- **Hierarchy Placement:** Level 4, child of Advanced Analytics Supervisor
- **Semantic Persona:** Owns the AskJooby analytics instance slice and is the only agent that mutates this slice; every
  call needs explicit confirmation and, where the slice is preservation-managed, a pre-change snapshot.
- **Semantic Routing Keywords:** advanced, analytics, instance, author
- **Toolbox:**
    * `AskJoobyAnalyticsInstanceGet`: Returns one AskJooby Analytics instance by id, scoped to the caller's tenant. _(
      permissions from `AdvancedAnalyticsPermissionSpecifications.AnalyticsOnly`)_
    * `AskJoobyAnalyticsInstanceGetByGuid`: Returns one AskJooby Analytics instance by Guid, scoped to the caller's
      tenant. _(permissions from `AdvancedAnalyticsPermissionSpecifications.AnalyticsOnly`)_
    * `AskJoobyAnalyticsInstanceList`: Lists AskJooby Analytics instances for the caller's tenant, keyset-paged and
      capped. _(permissions from `AdvancedAnalyticsPermissionSpecifications.AnalyticsOnly`)_
    * `AskJoobyAnalyticsInstanceFilterFields`: Lists the fields a query builder JSON filter over Advanced Analytics
      instances may use. _(permissions from `AdvancedAnalyticsPermissionSpecifications.AnalyticsOnly`)_
    * `AskJoobyAnalyticsInstanceFilter`: Returns the AskJooby Analytics instances matching query builder JSON,
      keyset-paged and capped. _(permissions from `AdvancedAnalyticsPermissionSpecifications.AnalyticsOnly`)_
    * `AskJoobyAnalyticsInstanceCount`: Counts the AskJooby Analytics instances matching query builder JSON, optionally
      grouped by a field. _(permissions from `AdvancedAnalyticsPermissionSpecifications.AnalyticsOnly`)_
    * `AskJoobyAnalyticsInstanceValidate`: Validates an AskJooby Analytics instance without saving it and returns every
      failure. _(permissions from `AdvancedAnalyticsPermissionSpecifications.AnalyticsOnly`)_
    * `AskJoobyAnalyticsInstanceCreate`: Creates an unallocated AskJooby Analytics instance in the caller's tenant.
      **Write — confirmation required** _(permissions from `AdvancedAnalyticsPermissionSpecifications.AnalyticsOnly`)_
    * `AskJoobyAnalyticsInstanceUpdate`: Renames an instance or changes its output flags; never changes its allocation.
      **Write — confirmation required** _(permissions from `AdvancedAnalyticsPermissionSpecifications.AnalyticsOnly`)_
    * `AskJoobyAnalyticsInstanceDelete`: Soft-deletes an AskJooby Analytics instance, taking it out of the live
      pipeline. **Write — confirmation required** _(permissions from
      `AdvancedAnalyticsPermissionSpecifications.AnalyticsOnly`)_
    * `AskJoobyAnalyticsInstanceAllocateToModel`: Allocates an instance to a Jube Model of the caller's tenant; needs
      the Promote Model permission. **Write — confirmation required** _(permissions from
      `AdvancedAnalyticsPermissionSpecifications.PromoteModelOnly`)_
    * `AskJoobyAnalyticsInstanceDeallocate`: Removes an instance's allocation to a Jube Model; needs the Promote Model
      permission. **Write — confirmation required** _(permissions from
      `AdvancedAnalyticsPermissionSpecifications.PromoteModelOnly`)_
    * `AskJoobyAnalyticsInstanceResubmit`: Resubmits a rejected change to an instance for approval again; needs the
      Promote Model permission. **Write — confirmation required** _(permissions from
      `AdvancedAnalyticsPermissionSpecifications.PromoteModelOnly`)_
    * `AskJoobyAnalyticsInstanceRetract`: Retracts a rejected change to an instance, restoring its last approved state;
      needs the Promote Model permission. **Write — confirmation required** _(permissions from
      `AdvancedAnalyticsPermissionSpecifications.PromoteModelOnly`)_
    * `EntityAnalysisModelList`: Lists Models for the caller's tenant, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Advanced Analytics Model Inspector (`advanced-analytics-model-inspector`)

- **Hierarchy Placement:** Level 4, child of Advanced Analytics Supervisor
- **Semantic Persona:** Owns the advanced analytics model slice and reads only; it never changes anything and is the
  safe default for any question about current state.
- **Semantic Routing Keywords:** advanced, analytics, model, inspector
- **Toolbox:**
    * `AskJoobyAnalyticsModelList`: Lists trained models for the caller's tenant with their live version, keyset-paged
      and capped. _(permissions from `AdvancedAnalyticsPermissionSpecifications.AnalyticsOnly`)_
    * `AskJoobyAnalyticsModelGet`: Returns one trained model with all its versions and their headline metrics. _(
      permissions from `AdvancedAnalyticsPermissionSpecifications.AnalyticsOnly`)_
    * `AskJoobyAnalyticsModelListVersions`: Lists the versions of a trained model with headline metrics and warning
      codes. _(permissions from `AdvancedAnalyticsPermissionSpecifications.AnalyticsOnly`)_
    * `AskJoobyAnalyticsModelGetVersion`: Returns one model version with its complete stored evidence. _(permissions
      from `AdvancedAnalyticsPermissionSpecifications.AnalyticsOnly`)_
    * `AskJoobyAnalyticsModelCompareVersions`: Compares two model versions on held-out metrics and says whether the
      comparison is fair. _(permissions from `AdvancedAnalyticsPermissionSpecifications.AnalyticsOnly`)_
    * `AskJoobyAnalyticsModelGetPromotionEvidence`: Returns the evidence needed to decide whether a model version
      deserves promotion. _(permissions from `AdvancedAnalyticsPermissionSpecifications.AnalyticsOnly`)_
    * `AskJoobyAnalyticsInstanceList`: Lists AskJooby Analytics instances for the caller's tenant, keyset-paged and
      capped. _(permissions from `AdvancedAnalyticsPermissionSpecifications.AnalyticsOnly`)_
- **Downstream Dependencies:** none (leaf)

#### Advanced Analytics Model Author (`advanced-analytics-model-author`)

- **Hierarchy Placement:** Level 4, child of Advanced Analytics Supervisor
- **Semantic Persona:** Owns the advanced analytics model slice and is the only agent that mutates this slice; every
  call needs explicit confirmation and, where the slice is preservation-managed, a pre-change snapshot.
- **Semantic Routing Keywords:** advanced, analytics, model, author
- **Toolbox:**
    * `AskJoobyAnalyticsModelList`: Lists trained models for the caller's tenant with their live version, keyset-paged
      and capped. _(permissions from `AdvancedAnalyticsPermissionSpecifications.AnalyticsOnly`)_
    * `AskJoobyAnalyticsModelGet`: Returns one trained model with all its versions and their headline metrics. _(
      permissions from `AdvancedAnalyticsPermissionSpecifications.AnalyticsOnly`)_
    * `AskJoobyAnalyticsModelListVersions`: Lists the versions of a trained model with headline metrics and warning
      codes. _(permissions from `AdvancedAnalyticsPermissionSpecifications.AnalyticsOnly`)_
    * `AskJoobyAnalyticsModelGetVersion`: Returns one model version with its complete stored evidence. _(permissions
      from `AdvancedAnalyticsPermissionSpecifications.AnalyticsOnly`)_
    * `AskJoobyAnalyticsModelCompareVersions`: Compares two model versions on held-out metrics and says whether the
      comparison is fair. _(permissions from `AdvancedAnalyticsPermissionSpecifications.AnalyticsOnly`)_
    * `AskJoobyAnalyticsModelGetPromotionEvidence`: Returns the evidence needed to decide whether a model version
      deserves promotion. _(permissions from `AdvancedAnalyticsPermissionSpecifications.AnalyticsOnly`)_
    * `AskJoobyAnalyticsModelPromoteVersion`: Makes a model version live, recording its evidence; needs the Promote
      Model permission. **Write — confirmation required** _(permissions from
      `AdvancedAnalyticsPermissionSpecifications.PromoteModelOnly`)_
    * `AskJoobyAnalyticsModelRollback`: Puts a model back on an earlier version; needs the Promote Model permission.
      **Write — confirmation required** _(permissions from
      `AdvancedAnalyticsPermissionSpecifications.PromoteModelOnly`)_
    * `AskJoobyAnalyticsInstanceList`: Lists AskJooby Analytics instances for the caller's tenant, keyset-paged and
      capped. _(permissions from `AdvancedAnalyticsPermissionSpecifications.AnalyticsOnly`)_
- **Downstream Dependencies:** none (leaf)

#### Advanced Analytics Training Supervisor

- **Hierarchy Placement:** Level 3, child of Model Risk and Analytics
- **Semantic Persona:** Routes within the advanced analytics training slice of model risk and analytics by academic
  model kind rather than by what sounds closest to the request. Holds no tools; every run below belongs to an Advanced
  Analytics instance that must already exist, and training data must already be a cache pointer (via the training data
  specialist) before a run can be opened.
- **Semantic Routing Keywords:** train, training run, classifier, regressor, clusterer, anomaly, latent structure, model
  family, academic kind
- **Toolbox:** none — routes to 8 leaf agents covering 56 tools
- **Downstream Dependencies:** `advanced-analytics-training-classifier-trees`,
  `advanced-analytics-training-classifier-probabilistic`, `advanced-analytics-training-classifier-margin`,
  `advanced-analytics-training-clusterer-centroid`, `advanced-analytics-training-clusterer-density`,
  `advanced-analytics-training-regressor`, `advanced-analytics-training-anomaly`,
  `advanced-analytics-training-latent-structure`
- **Cross-Domain Reach:** `advanced-analytics-instance-inspector`

#### Advanced Analytics Training Classifier Trees (`advanced-analytics-training-classifier-trees`)

- **Hierarchy Placement:** Level 4, child of Advanced Analytics Training Supervisor
- **Semantic Persona:** Trains the tree and ensemble classifiers of advanced analytics: a single decision tree, a random
  forest, a bagged ensemble, AdaBoost and gradient boosting. All five fit axis-parallel splits and differ in how many
  trees they grow and how they weight them.
- **Semantic Routing Keywords:** decision tree, random forest, bagging, adaboost, gradient boosting, classifier,
  ensemble, tree
- **Toolbox:**
    * `SubmitDecisionTreeClassifierTraining`: Queues a decision tree classification training run: fits nested yes/no
      threshold splits that best separate the event of interest, with the leaf's calibrated share of positive rows as
      the recalled probability. _(permissions from `AdvancedAnalyticsPermissions.Training`)_
    * `SubmitRandomForestClassifierTraining`: Queues a random forest classification training run: averages many
      bootstrap-sampled decision trees' votes into a steadier, Platt-calibrated probability than any single tree's. _(
      permissions from `AdvancedAnalyticsPermissions.Training`)_
    * `SubmitBaggingClassifierTraining`: Queues a bagging classification training run: averages many unrestricted
      decision trees, each grown on its own bootstrap sample, into a Platt-calibrated probability. _(permissions from
      `AdvancedAnalyticsPermissions.Training`)_
    * `SubmitAdaBoostClassifierTraining`: Queues an AdaBoost classification training run: fits shallow trees one after
      another, each reweighted onto the previous rounds' mistakes, and Platt-calibrates the alpha-weighted vote margin.
      _(permissions from `AdvancedAnalyticsPermissions.Training`)_
    * `SubmitGradientBoostingClassifierTraining`: Queues a gradient boosting classification training run: fits shallow
      trees successively to the current log-odds residual and Platt-calibrates the resulting margin. _(permissions from
      `AdvancedAnalyticsPermissions.Training`)_
    * `GetAdvancedAnalyticsTrainingRunStatus`: Reads where a queued training run has got to: Pending, Running, then
      Succeeded, Failed or Cancelled; works for a run submitted by any family's Submit tool. _(permissions from
      `AdvancedAnalyticsPermissions.Analytics`)_
    * `CancelAdvancedAnalyticsTrainingRun`: Cancels a training run submitted by any family's Submit tool; a finished run
      is returned unchanged. _(permissions from `AdvancedAnalyticsPermissions.Training`)_
    * `GetAdvancedAnalyticsTrainingRunResult`: Reads the outcome of a finished training run: its final status and, once
      succeeded, the trained model and version plus family-specific evidence. _(permissions from
      `AdvancedAnalyticsPermissions.Analytics`)_
- **Downstream Dependencies:** none (leaf)

#### Advanced Analytics Training Classifier Probabilistic (`advanced-analytics-training-classifier-probabilistic`)

- **Hierarchy Placement:** Level 4, child of Advanced Analytics Training Supervisor
- **Semantic Persona:** Trains the probabilistic classifiers of advanced analytics: logistic regression, naive Bayes and
  tree-augmented naive Bayes. These three estimate a probability as part of the fit rather than having one scaled on
  afterwards, so their evidence reads as coefficients or conditional tables rather than as a vote.
- **Semantic Routing Keywords:** logistic regression, naive bayes, tree augmented naive bayes, probabilistic classifier,
  coefficients
- **Toolbox:**
    * `SubmitLogisticRegressionTraining`: Queues a logistic regression training run against inline rows or a cache
      pointer, fitting a ridge-penalised coefficient per predictor. _(permissions from
      `AdvancedAnalyticsPermissions.Training`)_
    * `SubmitNaiveBayesClassifierTraining`: Queues a Gaussian naive Bayes classifier training run, fitting one
      distribution per predictor per class and Platt-calibrating the resulting posterior. _(permissions from
      `AdvancedAnalyticsPermissions.Training`)_
    * `SubmitTreeAugmentedNaiveBayesClassifierTraining`: Queues a tree-augmented naive Bayes training run: a
      Chow-Liu-discovered one-parent-per-predictor structure relaxes naive Bayes' independence assumption, with the
      posterior Platt-calibrated. _(permissions from `AdvancedAnalyticsPermissions.Training`)_
    * `GetAdvancedAnalyticsTrainingRunStatus`: Reads where a queued training run has got to: Pending, Running, then
      Succeeded, Failed or Cancelled; works for a run submitted by any family's Submit tool. _(permissions from
      `AdvancedAnalyticsPermissions.Analytics`)_
    * `CancelAdvancedAnalyticsTrainingRun`: Cancels a training run submitted by any family's Submit tool; a finished run
      is returned unchanged. _(permissions from `AdvancedAnalyticsPermissions.Training`)_
    * `GetAdvancedAnalyticsTrainingRunResult`: Reads the outcome of a finished training run: its final status and, once
      succeeded, the trained model and version plus family-specific evidence. _(permissions from
      `AdvancedAnalyticsPermissions.Analytics`)_
- **Downstream Dependencies:** none (leaf)

#### Advanced Analytics Training Classifier Margin (`advanced-analytics-training-classifier-margin`)

- **Hierarchy Placement:** Level 4, child of Advanced Analytics Training Supervisor
- **Semantic Persona:** Trains the margin, instance and connectionist classifiers of advanced analytics: linear and
  kernel support vector machines, k nearest neighbours and a neural network. None emits a probability of its own, so
  every one relies on calibration fitted on the validation split.
- **Semantic Routing Keywords:** support vector machine, svm, kernel, k nearest neighbours, neural network, classifier,
  margin
- **Toolbox:**
    * `SubmitLinearSupportVectorClassifierTraining`: Queues a linear support vector machine classifier training run,
      fitting a maximum-margin linear boundary by dual coordinate descent and Platt-calibrating its signed distance. _(
      permissions from `AdvancedAnalyticsPermissions.Training`)_
    * `SubmitKernelSupportVectorClassifierTraining`: Queues a kernel support vector machine classifier training run,
      fitting a maximum-margin boundary in a kernel-reshaped space by sequential minimal optimisation and
      Platt-calibrating its signed distance. _(permissions from `AdvancedAnalyticsPermissions.Training`)_
    * `SubmitKNearestNeighboursClassifierTraining`: Queues a k nearest neighbours classifier training run, scoring a row
      by the Platt-calibrated vote share of its k nearest standardised training rows. _(permissions from
      `AdvancedAnalyticsPermissions.Training`)_
    * `SubmitNeuralNetworkClassifierTraining`: Queues a small feedforward neural network classifier training run,
      fitting one hidden layer and Platt-calibrating its sigmoid output. _(permissions from
      `AdvancedAnalyticsPermissions.Training`)_
    * `GetAdvancedAnalyticsTrainingRunStatus`: Reads where a queued training run has got to: Pending, Running, then
      Succeeded, Failed or Cancelled; works for a run submitted by any family's Submit tool. _(permissions from
      `AdvancedAnalyticsPermissions.Analytics`)_
    * `CancelAdvancedAnalyticsTrainingRun`: Cancels a training run submitted by any family's Submit tool; a finished run
      is returned unchanged. _(permissions from `AdvancedAnalyticsPermissions.Training`)_
    * `GetAdvancedAnalyticsTrainingRunResult`: Reads the outcome of a finished training run: its final status and, once
      succeeded, the trained model and version plus family-specific evidence. _(permissions from
      `AdvancedAnalyticsPermissions.Analytics`)_
- **Downstream Dependencies:** none (leaf)

#### Advanced Analytics Training Clusterer Centroid (`advanced-analytics-training-clusterer-centroid`)

- **Hierarchy Placement:** Level 4, child of Advanced Analytics Training Supervisor
- **Semantic Persona:** Trains the centroid and medoid clusterers of advanced analytics: k means, mini batch k means,
  balanced k means, k medoids and k modes. Every one is told how many groups to find and summarises each by one
  representative point.
- **Semantic Routing Keywords:** k means, mini batch k means, balanced k means, k medoids, k modes, clusterer, centroid,
  medoid
- **Toolbox:**
    * `SubmitKMeansClustererTraining`: Queues a k-means clustering training run, assigning rows to the nearest of k
      iteratively-recentred means with no labels. _(permissions from `AdvancedAnalyticsPermissions.Training`)_
    * `SubmitMiniBatchKMeansClustererTraining`: Queues a mini-batch k-means clustering training run: a faster k-means
      approximation for large row counts that nudges centres from small random batches. _(permissions from
      `AdvancedAnalyticsPermissions.Training`)_
    * `SubmitBalancedKMeansClustererTraining`: Queues a balanced k-means clustering training run, constraining cluster
      sizes to as close to equal as the row count allows via an optimal-assignment step. _(permissions from
      `AdvancedAnalyticsPermissions.Training`)_
    * `SubmitKMedoidsClustererTraining`: Queues a k-medoids clustering training run, requiring each cluster centre to be
      an actual training row rather than an averaged point. _(permissions from `AdvancedAnalyticsPermissions.Training`)_
    * `SubmitKModesClustererTraining`: Queues a k-modes clustering training run over categorical, integer-coded columns,
      clustering by per-cluster modal category rather than an averaged centre. _(permissions from
      `AdvancedAnalyticsPermissions.Training`)_
    * `GetAdvancedAnalyticsTrainingRunStatus`: Reads where a queued training run has got to: Pending, Running, then
      Succeeded, Failed or Cancelled; works for a run submitted by any family's Submit tool. _(permissions from
      `AdvancedAnalyticsPermissions.Analytics`)_
    * `CancelAdvancedAnalyticsTrainingRun`: Cancels a training run submitted by any family's Submit tool; a finished run
      is returned unchanged. _(permissions from `AdvancedAnalyticsPermissions.Training`)_
    * `GetAdvancedAnalyticsTrainingRunResult`: Reads the outcome of a finished training run: its final status and, once
      succeeded, the trained model and version plus family-specific evidence. _(permissions from
      `AdvancedAnalyticsPermissions.Analytics`)_
- **Downstream Dependencies:** none (leaf)

#### Advanced Analytics Training Clusterer Density (`advanced-analytics-training-clusterer-density`)

- **Hierarchy Placement:** Level 4, child of Advanced Analytics Training Supervisor
- **Semantic Persona:** Trains the hierarchical, density and mixture clusterers of advanced analytics: binary split,
  mean shift and a Gaussian mixture. These discover how many groups there are rather than being told.
- **Semantic Routing Keywords:** binary split, mean shift, gaussian mixture, clusterer, density, hierarchical
- **Toolbox:**
    * `SubmitBinarySplitClustererTraining`: Queues a binary split clustering training run, repeatedly bisecting
      whichever existing cluster has the largest distortion until k clusters exist. _(permissions from
      `AdvancedAnalyticsPermissions.Training`)_
    * `SubmitMeanShiftClustererTraining`: Queues a mean shift clustering training run, letting rows climb to the nearest
      density peak so the cluster count is discovered rather than chosen. _(permissions from
      `AdvancedAnalyticsPermissions.Training`)_
    * `SubmitGaussianMixtureClustererTraining`: Queues a Gaussian mixture clustering training run, fitting overlapping
      bell-shaped components and reporting each row's per-component membership probability. _(permissions from
      `AdvancedAnalyticsPermissions.Training`)_
    * `GetAdvancedAnalyticsTrainingRunStatus`: Reads where a queued training run has got to: Pending, Running, then
      Succeeded, Failed or Cancelled; works for a run submitted by any family's Submit tool. _(permissions from
      `AdvancedAnalyticsPermissions.Analytics`)_
    * `CancelAdvancedAnalyticsTrainingRun`: Cancels a training run submitted by any family's Submit tool; a finished run
      is returned unchanged. _(permissions from `AdvancedAnalyticsPermissions.Training`)_
    * `GetAdvancedAnalyticsTrainingRunResult`: Reads the outcome of a finished training run: its final status and, once
      succeeded, the trained model and version plus family-specific evidence. _(permissions from
      `AdvancedAnalyticsPermissions.Analytics`)_
- **Downstream Dependencies:** none (leaf)

#### Advanced Analytics Training Regressor (`advanced-analytics-training-regressor`)

- **Hierarchy Placement:** Level 4, child of Advanced Analytics Training Supervisor
- **Semantic Persona:** Trains every regressor in advanced analytics: linear regression, kernel ridge, a decision tree,
  a random forest, gradient boosting, k nearest neighbours and a neural network. All seven predict a number rather than
  a class or a group.
- **Semantic Routing Keywords:** linear regression, kernel ridge, decision tree, random forest, gradient boosting, k
  nearest neighbours, neural network, regressor
- **Toolbox:**
    * `SubmitLinearRegressionTraining`: Queues an ordinary least squares linear regression training run against inline
      rows. _(permissions from `AdvancedAnalyticsPermissions.Training`)_
    * `SubmitKernelRidgeRegressorTraining`: Queues a kernel ridge regression training run, solving a ridge-penalised fit
      in a kernel-reshaped space by a single closed-form linear solve. _(permissions from
      `AdvancedAnalyticsPermissions.Training`)_
    * `SubmitDecisionTreeRegressorTraining`: Queues a decision tree regression training run, fitting nested threshold
      splits that most reduce the outcome's variance. _(permissions from `AdvancedAnalyticsPermissions.Training`)_
    * `SubmitRandomForestRegressorTraining`: Queues a random forest regression training run, averaging many
      bootstrap-sampled regression trees into a steadier continuous prediction. _(permissions from
      `AdvancedAnalyticsPermissions.Training`)_
    * `SubmitGradientBoostingRegressorTraining`: Queues a gradient boosting regression training run, fitting shallow
      trees successively to the current residual with no calibration needed. _(permissions from
      `AdvancedAnalyticsPermissions.Training`)_
    * `SubmitKNearestNeighboursRegressorTraining`: Queues a k nearest neighbours regression training run, predicting the
      mean target of a row's k nearest standardised training rows. _(permissions from
      `AdvancedAnalyticsPermissions.Training`)_
    * `SubmitNeuralNetworkRegressorTraining`: Queues a small feedforward neural network regression training run, mapping
      its bounded output back onto the outcome's original scale. _(permissions from
      `AdvancedAnalyticsPermissions.Training`)_
    * `GetAdvancedAnalyticsTrainingRunStatus`: Reads where a queued training run has got to: Pending, Running, then
      Succeeded, Failed or Cancelled; works for a run submitted by any family's Submit tool. _(permissions from
      `AdvancedAnalyticsPermissions.Analytics`)_
    * `CancelAdvancedAnalyticsTrainingRun`: Cancels a training run submitted by any family's Submit tool; a finished run
      is returned unchanged. _(permissions from `AdvancedAnalyticsPermissions.Training`)_
    * `GetAdvancedAnalyticsTrainingRunResult`: Reads the outcome of a finished training run: its final status and, once
      succeeded, the trained model and version plus family-specific evidence. _(permissions from
      `AdvancedAnalyticsPermissions.Analytics`)_
- **Downstream Dependencies:** none (leaf)

#### Advanced Analytics Training Anomaly (`advanced-analytics-training-anomaly`)

- **Hierarchy Placement:** Level 4, child of Advanced Analytics Training Supervisor
- **Semantic Persona:** Trains the anomaly detectors of advanced analytics: isolation forest, Mahalanobis distance and a
  one-class support vector machine. All three learn what normal looks like and score distance from it with no label
  required.
- **Semantic Routing Keywords:** isolation forest, mahalanobis, one-class support vector machine, anomaly, outlier
- **Toolbox:**
    * `SubmitIsolationForestAnomalyTraining`: Queues an isolation forest anomaly training run, scoring a row by how few
      random splits it takes to isolate it; unsupervised, with labels only optionally calibrating the score afterwards.
      _(permissions from `AdvancedAnalyticsPermissions.Training`)_
    * `SubmitMahalanobisAnomalyTraining`: Queues a Mahalanobis-distance anomaly training run, scoring a row by its
      correlation-aware distance from the fitted mean. _(permissions from `AdvancedAnalyticsPermissions.Training`)_
    * `SubmitOneClassSupportVectorAnomalyTraining`: Queues a one-class support vector machine anomaly training run,
      fitting a boundary that wraps snugly around the bulk of unlabelled rows in a kernel-reshaped space. _(permissions
      from `AdvancedAnalyticsPermissions.Training`)_
    * `GetAdvancedAnalyticsTrainingRunStatus`: Reads where a queued training run has got to: Pending, Running, then
      Succeeded, Failed or Cancelled; works for a run submitted by any family's Submit tool. _(permissions from
      `AdvancedAnalyticsPermissions.Analytics`)_
    * `CancelAdvancedAnalyticsTrainingRun`: Cancels a training run submitted by any family's Submit tool; a finished run
      is returned unchanged. _(permissions from `AdvancedAnalyticsPermissions.Training`)_
    * `GetAdvancedAnalyticsTrainingRunResult`: Reads the outcome of a finished training run: its final status and, once
      succeeded, the trained model and version plus family-specific evidence. _(permissions from
      `AdvancedAnalyticsPermissions.Analytics`)_
- **Downstream Dependencies:** none (leaf)

#### Advanced Analytics Training Latent Structure (`advanced-analytics-training-latent-structure`)

- **Hierarchy Placement:** Level 4, child of Advanced Analytics Training Supervisor
- **Semantic Persona:** Trains the two families of advanced analytics that describe the shape of the data rather than
  predicting from it: principal components, which reduces dimension, and a Gaussian mixture density, which estimates the
  distribution itself. Neither predicts anything.
- **Semantic Routing Keywords:** principal component, pca, gaussian mixture density, dimension reduction, density
  estimation, latent structure
- **Toolbox:**
    * `SubmitPrincipalComponentTraining`: Queues a principal component training run, re-expressing correlated variables
      as a smaller set of uncorrelated, variance-ranked components. _(permissions from
      `AdvancedAnalyticsPermissions.Training`)_
    * `SubmitGaussianMixtureDensityTraining`: Queues a Gaussian mixture density training run, describing the rows' shape
      as a weighted sum of components and scoring a row by its log-density. _(permissions from
      `AdvancedAnalyticsPermissions.Training`)_
    * `GetAdvancedAnalyticsTrainingRunStatus`: Reads where a queued training run has got to: Pending, Running, then
      Succeeded, Failed or Cancelled; works for a run submitted by any family's Submit tool. _(permissions from
      `AdvancedAnalyticsPermissions.Analytics`)_
    * `CancelAdvancedAnalyticsTrainingRun`: Cancels a training run submitted by any family's Submit tool; a finished run
      is returned unchanged. _(permissions from `AdvancedAnalyticsPermissions.Training`)_
    * `GetAdvancedAnalyticsTrainingRunResult`: Reads the outcome of a finished training run: its final status and, once
      succeeded, the trained model and version plus family-specific evidence. _(permissions from
      `AdvancedAnalyticsPermissions.Analytics`)_
- **Downstream Dependencies:** none (leaf)

#### Exhaustive Supervisor

- **Hierarchy Placement:** Level 3, child of Model Risk and Analytics
- **Semantic Persona:** Routes within the exhaustive slice of model risk and analytics. Holds no tools; it exists so the
  domain above it chooses between a handful of coherent specialists rather than dozens of leaves.
- **Semantic Routing Keywords:** exhaustive, search, instance, trial, list, query, variable, promoted, confusion, error,
  histogram, learning, curve, predicted, actual, roc, prescription, promotion, history, variance, statistics
- **Toolbox:** none — routes to 7 leaf agents covering 37 tools
- **Downstream Dependencies:** `exhaustive-search-instance-inspector`, `exhaustive-search-instance-test-bench`,
  `exhaustive-search-instance-author`, `exhaustive-trials-and-confusion`, `exhaustive-promotion-curves-and-history`,
  `exhaustive-variable-statistics`, `svirfd-inspector`
- **Cross-Domain Reach:** `completions`

#### Exhaustive Search Instance Inspector (`exhaustive-search-instance-inspector`)

- **Hierarchy Placement:** Level 4, child of Exhaustive Supervisor
- **Semantic Persona:** Owns the exhaustive search instance slice and reads only; it never changes anything and is the
  safe default for any question about current state.
- **Semantic Routing Keywords:** exhaustive, search, instance, inspector
- **Toolbox:**
    * `ExhaustiveSearchInstanceList`: Lists Exhaustive Adaptations for the caller's tenant, keyset-paged and capped. _(
      permissions from `ExhaustiveSearchInstanceService.ListPermissions`)_
    * `ExhaustiveSearchInstanceFilterFields`: Lists the fields a query builder JSON filter over Exhaustive Search
      Instances may use. _(permissions from `ExhaustiveSearchInstanceService.ListPermissions`)_
    * `ExhaustiveSearchInstanceFilter`: Returns the Exhaustive Search Instances matching query builder JSON,
      keyset-paged and capped. _(permissions from `ExhaustiveSearchInstanceService.ListPermissions`)_
    * `ExhaustiveSearchInstanceCount`: Counts the Exhaustive Search Instances matching query builder JSON, optionally
      grouped by a field. _(permissions from `ExhaustiveSearchInstanceService.ListPermissions`)_
    * `ExhaustiveSearchInstanceGet`: Returns one Exhaustive Adaptation by id, scoped to the caller's tenant. _(
      permissions from `ExhaustiveSearchInstanceService.ReadPermissions`)_
    * `ExhaustiveSearchInstanceGetByGuid`: Returns one Exhaustive Adaptation by Guid, scoped to the caller's tenant. _(
      permissions from `ExhaustiveSearchInstanceService.ReadPermissions`)_
    * `ExhaustiveSearchInstanceGetByEntityAnalysisModelId`: Lists Exhaustive Adaptations belonging to a given Model,
      scoped to the caller's tenant. _(permissions from `ExhaustiveSearchInstanceService.ReadPermissions`)_
    * `ExhaustiveSearchInstanceListVersions`: Lists the saved versions of one Exhaustive Search Instance, newest first
      and capped at the newest 200. _(permissions from
      `ExhaustiveSearchInstanceVersionHistoryService.RequiredPermissions`)_
    * `EntityAnalysisModelList`: Lists Models for the caller's tenant, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Exhaustive Search Instance Test Bench (`exhaustive-search-instance-test-bench`)

- **Hierarchy Placement:** Level 4, child of Exhaustive Supervisor
- **Semantic Persona:** Owns the exhaustive search instance slice and runs the side-effect-free rehearsals: validation,
  rule parsing and trial execution, so a change can be proven before it is made.
- **Semantic Routing Keywords:** exhaustive, search, instance, test, bench
- **Toolbox:**
    * `ExhaustiveSearchInstanceValidate`: Validates an Exhaustive Search Instance without saving it and returns every
      failure. _(permissions from `ExhaustiveSearchInstanceService.WritePermissions`)_
    * `EntityAnalysisModelList`: Lists Models for the caller's tenant, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelService.RequiredPermissions`)_
    * `ExhaustiveSearchInstanceGetByEntityAnalysisModelId`: Lists Exhaustive Adaptations belonging to a given Model,
      scoped to the caller's tenant. _(permissions from `ExhaustiveSearchInstanceService.ReadPermissions`)_
    * `CompletionsGetByEntityAnalysisModelId`: Gets the payload field completions for an entity analysis model, for
      reporting. _(permissions from `CompletionsService.ByEntityAnalysisModelIdPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Exhaustive Search Instance Author (`exhaustive-search-instance-author`)

- **Hierarchy Placement:** Level 4, child of Exhaustive Supervisor
- **Semantic Persona:** Owns the exhaustive search instance slice and is the only agent that mutates this slice; every
  call needs explicit confirmation and, where the slice is preservation-managed, a pre-change snapshot.
- **Semantic Routing Keywords:** exhaustive, search, instance, author
- **Toolbox:**
    * `ExhaustiveSearchInstanceList`: Lists Exhaustive Adaptations for the caller's tenant, keyset-paged and capped. _(
      permissions from `ExhaustiveSearchInstanceService.ListPermissions`)_
    * `ExhaustiveSearchInstanceFilterFields`: Lists the fields a query builder JSON filter over Exhaustive Search
      Instances may use. _(permissions from `ExhaustiveSearchInstanceService.ListPermissions`)_
    * `ExhaustiveSearchInstanceFilter`: Returns the Exhaustive Search Instances matching query builder JSON,
      keyset-paged and capped. _(permissions from `ExhaustiveSearchInstanceService.ListPermissions`)_
    * `ExhaustiveSearchInstanceCount`: Counts the Exhaustive Search Instances matching query builder JSON, optionally
      grouped by a field. _(permissions from `ExhaustiveSearchInstanceService.ListPermissions`)_
    * `ExhaustiveSearchInstanceGet`: Returns one Exhaustive Adaptation by id, scoped to the caller's tenant. _(
      permissions from `ExhaustiveSearchInstanceService.ReadPermissions`)_
    * `ExhaustiveSearchInstanceGetByGuid`: Returns one Exhaustive Adaptation by Guid, scoped to the caller's tenant. _(
      permissions from `ExhaustiveSearchInstanceService.ReadPermissions`)_
    * `ExhaustiveSearchInstanceValidate`: Validates an Exhaustive Search Instance without saving it and returns every
      failure. _(permissions from `ExhaustiveSearchInstanceService.WritePermissions`)_
    * `ExhaustiveSearchInstanceCreate`: Registers an Exhaustive Adaptation under a Model in the caller's tenant; calling
      twice creates two. **Write — confirmation required** _(permissions from
      `ExhaustiveSearchInstanceService.WritePermissions`)_
    * `ExhaustiveSearchInstanceUpdate`: Updates an Exhaustive Adaptation in the caller's tenant by id, only while
      training has not started. **Write — confirmation required** _(permissions from
      `ExhaustiveSearchInstanceService.WritePermissions`)_
    * `ExhaustiveSearchInstanceStop`: Requests that an in-progress or queued training run stop, by Guid. **Write —
      confirmation required** _(permissions from `ExhaustiveSearchInstanceService.WritePermissions`)_
    * `ExhaustiveSearchInstanceDelete`: Soft-deletes an Exhaustive Adaptation in the caller's tenant by id. **Write —
      confirmation required** _(permissions from `ExhaustiveSearchInstanceService.WritePermissions`)_
    * `ExhaustiveSearchInstanceSetActive`: Sets whether an Exhaustive Adaptation is Active in the caller's tenant.
      **Write — confirmation required** _(permissions from `ExhaustiveSearchInstanceService.WritePermissions`)_
    * `ExhaustiveSearchInstanceSetMonitoringThreshold`: Sets the monitoring threshold of an Exhaustive Adaptation in
      the caller's tenant; the change needs approval before the engine uses it. **Write — confirmation required** _(
      permissions from `ExhaustiveSearchInstanceService.WritePermissions`)_
    * `ExhaustiveSearchInstanceResubmit`: Resubmits a rejected Exhaustive Adaptation for approval again, unchanged,
      opening a fresh approval cycle. **Write — confirmation required** _(permissions from
      `ExhaustiveSearchInstanceService.WritePermissions`)_
    * `ExhaustiveSearchInstanceRetract`: Retracts a rejected Exhaustive Adaptation, restoring it to its last approved
      version without a new approval cycle. **Write — confirmation required** _(permissions from
      `ExhaustiveSearchInstanceService.WritePermissions`)_
    * `EntityAnalysisModelList`: Lists Models for the caller's tenant, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelService.RequiredPermissions`)_
    * `CompletionsGetByEntityAnalysisModelId`: Gets the payload field completions for an entity analysis model, for
      reporting. _(permissions from `CompletionsService.ByEntityAnalysisModelIdPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Exhaustive Trials and Confusion (`exhaustive-trials-and-confusion`)

- **Hierarchy Placement:** Level 4, child of Exhaustive Supervisor
- **Semantic Persona:** Owns the exhaustive trials and confusion slice end to end, which is small enough that reads and
  writes stay with one agent. It holds 2 mutating tools, so a confirmation is required before any of them runs.
- **Semantic Routing Keywords:** exhaustive, search, instance, trial, list, query, variable, promoted, confusion, error,
  histogram
- **Toolbox:**
    * `ExhaustiveSearchInstanceTrialInstanceListQueryGet`: Lists every trial attempt of one Exhaustive Search Instance,
      scoped to the caller's tenant. _(permissions from
      `ExhaustiveSearchInstanceTrialInstanceListQueryService.RequiredPermissions`)_
    * `ExhaustiveSearchInstanceTrialInstanceDetailGet`: Returns the detail of one Exhaustive trial attempt, scoped to
      the caller's tenant. _(permissions from
      `ExhaustiveSearchInstanceTrialInstanceListQueryService.RequiredPermissions`)_
    * `ExhaustiveSearchInstanceVariableGet`: Lists the variables of an Exhaustive Search Instance with distribution
      statistics and histogram bins. _(permissions from `ExhaustiveSearchInstanceVariableService.RequiredPermissions`)_
    * `ExhaustiveSearchInstanceVariableReallocate`: Reallocates a trained variable's live name and processing type,
      without retraining. **Write — confirmation required** _(permissions from
      `ExhaustiveSearchInstanceVariableService.RequiredPermissions`)_
    * `ExhaustiveSearchInstancePromotedTrialInstanceUpdate`: Sets whether a promoted trial instance is promoted for
      production use; setting the same value twice has no further effect. **Write — confirmation required** _(
      permissions from `ExhaustiveSearchInstancePromotedTrialInstanceService.WritePermissions`)_
    * `ExhaustiveSearchInstancePromotedTrialInstanceConfusionGet`: Returns the confusion matrix and derived ratios for
      the active promoted trial instance of an Exhaustive Search Instance. _(permissions from
      `ExhaustiveSearchInstancePromotedTrialInstanceConfusionService.RequiredPermissions`)_
    * `ExhaustiveSearchInstancePromotedTrialInstanceErrorHistogramGet`: Returns a ten-bin histogram of prediction errors
      of the active promoted trial instance of an exhaustive search instance. _(permissions from
      `ExhaustiveSearchInstancePromotedTrialInstanceErrorHistogramService.RequiredPermissions`)_
    * `ExhaustiveSearchInstanceList`: Lists Exhaustive Adaptations for the caller's tenant, keyset-paged and capped. _(
      permissions from `ExhaustiveSearchInstanceService.ListPermissions`)_
    * `ExhaustiveSearchInstancePromotedTrialInstanceQueryGet`: Lists the promoted trial instances of one Exhaustive
      Search Instance, newest first. _(permissions from
      `ExhaustiveSearchInstancePromotedTrialInstanceQueryService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Exhaustive Promotion Curves and History (`exhaustive-promotion-curves-and-history`)

- **Hierarchy Placement:** Level 4, child of Exhaustive Supervisor
- **Semantic Persona:** Owns the exhaustive promotion curves and history slice end to end, which is small enough that
  reads and writes stay with one agent.
- **Semantic Routing Keywords:** exhaustive, search, instance, promoted, trial, learning, curve, predicted, actual,
  query, roc, variable, prescription, promotion, history
- **Toolbox:**
    * `ExhaustiveSearchInstancePromotedTrialInstanceLearningCurveGet`: Returns the score-over-time learning curve of an
      exhaustive search instance's promoted trial instances. _(permissions from
      `ExhaustiveSearchInstancePromotedTrialInstanceLearningCurveService.RequiredPermissions`)_
    * `ExhaustiveSearchInstancePromotedTrialInstancePredictedActualGet`: Returns predicted, actual and error values for
      the promoted trial instance of an exhaustive search instance. _(permissions from
      `ExhaustiveSearchInstancePromotedTrialInstancePredictedActualService.RequiredPermissions`)_
    * `ExhaustiveSearchInstancePromotedTrialInstanceQueryGet`: Lists the promoted trial instances of one Exhaustive
      Search Instance, newest first. _(permissions from
      `ExhaustiveSearchInstancePromotedTrialInstanceQueryService.RequiredPermissions`)_
    * `ExhaustiveSearchInstancePromotedTrialInstanceRocGet`: Returns the ROC curve points (score, false positive rate,
      true positive rate) of an Exhaustive Search Instance's active promoted trial instance. _(permissions from
      `ExhaustiveSearchInstancePromotedTrialInstanceRocService.RequiredPermissions`)_
    * `ExhaustiveSearchInstancePromotedTrialInstanceVariablePrescriptionGet`: Lists the variables of a promoted trial
      instance with variable and prescription statistics and sensitivity, ordered by sensitivity descending. _(
      permissions from `ExhaustiveSearchInstancePromotedTrialInstanceVariablePrescriptionService.RequiredPermissions`)_
    * `ExhaustiveSearchInstancePromotionHistoryGet`: Returns the promotion history of an exhaustive search instance:
      score, topology complexity and trials explored at each promotion. _(permissions from
      `ExhaustiveSearchInstancePromotionHistoryService.RequiredPermissions`)_
    * `ExhaustiveSearchInstanceTrialInstanceVariableGet`: Lists the variables of the promoted trial instance of an
      Exhaustive Search Instance with normalisation statistics, ordered by variable sequence. _(permissions from
      `ExhaustiveSearchInstanceTrialInstanceVariableService.RequiredPermissions`)_
    * `ExhaustiveSearchInstanceList`: Lists Exhaustive Adaptations for the caller's tenant, keyset-paged and capped. _(
      permissions from `ExhaustiveSearchInstanceService.ListPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Exhaustive Variable Statistics (`exhaustive-variable-statistics`)

- **Hierarchy Placement:** Level 4, child of Exhaustive Supervisor
- **Semantic Persona:** Owns the exhaustive variable statistics slice end to end, which is small enough that reads and
  writes stay with one agent.
- **Semantic Routing Keywords:** exhaustive, search, instance, trial, variable, variance, statistics
- **Toolbox:**
    * `ExhaustiveSearchInstanceTrialInstanceVariableVarianceGet`: Lists the multi-collinearity correlations of one
      Exhaustive Search Instance Variable against its test variables, ordered by absolute correlation rank. _(
      permissions from `ExhaustiveSearchInstanceTrialInstanceVariableVarianceService.RequiredPermissions`)_
    * `ExhaustiveSearchInstanceVariableStatisticsGet`: Lists the variables of an Exhaustive Search Instance, or one
      variable, with the population, positive class, negative class and Monte Carlo prescription histograms. _(
      permissions from `ExhaustiveSearchInstanceVariableStatisticsService.RequiredPermissions`)_
    * `ExhaustiveSearchInstanceList`: Lists Exhaustive Adaptations for the caller's tenant, keyset-paged and capped. _(
      permissions from `ExhaustiveSearchInstanceService.ListPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Validation Supervisor

- **Hierarchy Placement:** Level 3, child of Model Risk and Analytics
- **Semantic Persona:** Routes within the validation slice of model risk and analytics. Holds no tools; it exists so the
  domain above it chooses between a handful of coherent specialists rather than dozens of leaves.
- **Semantic Routing Keywords:** validation, entity, analysis, model, backtest, http, adaptation, integrity, history,
  simulation, sample
- **Toolbox:** none — routes to 8 leaf agents covering 42 tools
- **Downstream Dependencies:** `entity-analysis-model-backtest-inspector`, `entity-analysis-model-backtest-test-bench`,
  `entity-analysis-model-backtest-author`, `entity-analysis-model-http-adaptation-inspector`,
  `entity-analysis-model-http-adaptation-test-bench`, `entity-analysis-model-http-adaptation-author`,
  `model-integrity-and-sampling`, `graph-recall-author`
- **Cross-Domain Reach:** `completions`

#### Entity Analysis Model Backtest Inspector (`entity-analysis-model-backtest-inspector`)

- **Hierarchy Placement:** Level 4, child of Validation Supervisor
- **Semantic Persona:** Owns the entity analysis model backtest slice and reads only; it never changes anything and is
  the safe default for any question about current state.
- **Semantic Routing Keywords:** entity, analysis, model, backtest, inspector
- **Toolbox:**
    * `EntityAnalysisModelBacktestFields`: Lists the fields a backtest's filter and class may use, including Tag.<Name>
      for the class. _(permissions from `EntityAnalysisModelBacktestService.RequiredPermissions`)_
    * `EntityAnalysisModelBacktestRunRule`: Backtests a rule immediately over a filtered archive against a class;
      returns raw counts. _(permissions from `EntityAnalysisModelBacktestService.RequiredPermissions`)_
    * `EntityAnalysisModelBacktestStatus`: Returns a submitted backtest's status, progress and headline counts. _(
      permissions from `EntityAnalysisModelBacktestService.RequiredPermissions`)_
    * `EntityAnalysisModelBacktestList`: Lists a model's submitted backtests, optionally for one rule. _(permissions
      from `EntityAnalysisModelBacktestService.RequiredPermissions`)_
    * `EntityAnalysisModelBacktestResult`: Returns a finished backtest's counts and examples. _(permissions from
      `EntityAnalysisModelBacktestService.RequiredPermissions`)_
    * `EntityAnalysisModelList`: Lists Models for the caller's tenant, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelService.RequiredPermissions`)_
    * `EntityAnalysisModelActivationRuleGetByEntityAnalysisModelId`: Lists Activation Rules belonging to a given Model,
      scoped to the caller's tenant. _(permissions from `EntityAnalysisModelActivationRuleService.ReadPermissions`)_
    * `QueryBuilderOperatorsList`: Lists every operator the rule builder offers, with the rule text each produces, the
      values it takes and the field data types it applies to. _(permissions from
      `QueryBuilderService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Entity Analysis Model Backtest Test Bench (`entity-analysis-model-backtest-test-bench`)

- **Hierarchy Placement:** Level 4, child of Validation Supervisor
- **Semantic Persona:** Owns the entity analysis model backtest slice and runs the side-effect-free rehearsals:
  validation, rule parsing and trial execution, so a change can be proven before it is made.
- **Semantic Routing Keywords:** entity, analysis, model, backtest, test, bench
- **Toolbox:**
    * `EntityAnalysisModelBacktestExplain`: Explains why one archived transaction was or was not counted, with the
      values read. _(permissions from `EntityAnalysisModelBacktestService.RequiredPermissions`)_
    * `EntityAnalysisModelBacktestTune`: Tunes a rule from outcomes: backtests each candidate threshold and returns
      precision and recall per variant; proposes, never applies. _(permissions from
      `EntityAnalysisModelBacktestService.RequiredPermissions`)_
    * `EntityAnalysisModelList`: Lists Models for the caller's tenant, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelService.RequiredPermissions`)_
    * `EntityAnalysisModelActivationRuleGetByEntityAnalysisModelId`: Lists Activation Rules belonging to a given Model,
      scoped to the caller's tenant. _(permissions from `EntityAnalysisModelActivationRuleService.ReadPermissions`)_
    * `EntityAnalysisModelBacktestFields`: Lists the fields a backtest's filter and class may use, including Tag.<Name>
      for the class. _(permissions from `EntityAnalysisModelBacktestService.RequiredPermissions`)_
    * `EntityAnalysisModelBacktestList`: Lists a model's submitted backtests, optionally for one rule. _(permissions
      from `EntityAnalysisModelBacktestService.RequiredPermissions`)_
    * `EntityAnalysisModelBacktestResult`: Returns a finished backtest's counts and examples. _(permissions from
      `EntityAnalysisModelBacktestService.RequiredPermissions`)_
    * `QueryBuilderOperatorsList`: Lists every operator the rule builder offers, with the rule text each produces, the
      values it takes and the field data types it applies to. _(permissions from
      `QueryBuilderService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Entity Analysis Model Backtest Author (`entity-analysis-model-backtest-author`)

- **Hierarchy Placement:** Level 4, child of Validation Supervisor
- **Semantic Persona:** Owns the entity analysis model backtest slice and is the only agent that mutates this slice;
  every call needs explicit confirmation and, where the slice is preservation-managed, a pre-change snapshot.
- **Semantic Routing Keywords:** entity, analysis, model, backtest, author
- **Toolbox:**
    * `EntityAnalysisModelBacktestFields`: Lists the fields a backtest's filter and class may use, including Tag.<Name>
      for the class. _(permissions from `EntityAnalysisModelBacktestService.RequiredPermissions`)_
    * `EntityAnalysisModelBacktestRunRule`: Backtests a rule immediately over a filtered archive against a class;
      returns raw counts. _(permissions from `EntityAnalysisModelBacktestService.RequiredPermissions`)_
    * `EntityAnalysisModelBacktestStatus`: Returns a submitted backtest's status, progress and headline counts. _(
      permissions from `EntityAnalysisModelBacktestService.RequiredPermissions`)_
    * `EntityAnalysisModelBacktestList`: Lists a model's submitted backtests, optionally for one rule. _(permissions
      from `EntityAnalysisModelBacktestService.RequiredPermissions`)_
    * `EntityAnalysisModelBacktestResult`: Returns a finished backtest's counts and examples. _(permissions from
      `EntityAnalysisModelBacktestService.RequiredPermissions`)_
    * `EntityAnalysisModelBacktestExplain`: Explains why one archived transaction was or was not counted, with the
      values read. _(permissions from `EntityAnalysisModelBacktestService.RequiredPermissions`)_
    * `EntityAnalysisModelBacktestTune`: Tunes a rule from outcomes: backtests each candidate threshold and returns
      precision and recall per variant; proposes, never applies. _(permissions from
      `EntityAnalysisModelBacktestService.RequiredPermissions`)_
    * `EntityAnalysisModelBacktestSubmit`: Submits a large backtest to the engine's backtest threads; returns the run to
      poll. **Write — confirmation required** _(permissions from
      `EntityAnalysisModelBacktestService.RequiredPermissions`)_
    * `EntityAnalysisModelBacktestStop`: Stops a submitted backtest. **Write — confirmation required** _(permissions
      from `EntityAnalysisModelBacktestService.RequiredPermissions`)_
    * `EntityAnalysisModelList`: Lists Models for the caller's tenant, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelService.RequiredPermissions`)_
    * `EntityAnalysisModelActivationRuleGetByEntityAnalysisModelId`: Lists Activation Rules belonging to a given Model,
      scoped to the caller's tenant. _(permissions from `EntityAnalysisModelActivationRuleService.ReadPermissions`)_
    * `EntityAnalysisModelGatewayRuleGetByEntityAnalysisModelId`: Lists Gateway Rules belonging to a given Model, scoped
      to the caller's tenant. _(permissions from `EntityAnalysisModelGatewayRuleService.ReadPermissions`)_
    * `QueryBuilderOperatorsList`: Lists every operator the rule builder offers, with the rule text each produces, the
      values it takes and the field data types it applies to. _(permissions from
      `QueryBuilderService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Entity Analysis Model Http Adaptation Inspector (`entity-analysis-model-http-adaptation-inspector`)

- **Hierarchy Placement:** Level 4, child of Validation Supervisor
- **Semantic Persona:** Owns the entity analysis model http adaptation slice and reads only; it never changes anything
  and is the safe default for any question about current state.
- **Semantic Routing Keywords:** entity, analysis, model, http, adaptation, inspector
- **Toolbox:**
    * `EntityAnalysisModelHttpAdaptationList`: Lists HTTP Adaptations for the caller's tenant, keyset-paged and capped.
      _(permissions from `EntityAnalysisModelHttpAdaptationService.ListPermissions`)_
    * `EntityAnalysisModelHttpAdaptationFilterFields`: Lists the fields a query builder JSON filter over HTTP
      Adaptations may use. _(permissions from `EntityAnalysisModelHttpAdaptationService.ListPermissions`)_
    * `EntityAnalysisModelHttpAdaptationFilter`: Returns the HTTP Adaptations matching query builder JSON, keyset-paged
      and capped. _(permissions from `EntityAnalysisModelHttpAdaptationService.ListPermissions`)_
    * `EntityAnalysisModelHttpAdaptationCount`: Counts the HTTP Adaptations matching query builder JSON, optionally
      grouped by a field. _(permissions from `EntityAnalysisModelHttpAdaptationService.ListPermissions`)_
    * `EntityAnalysisModelHttpAdaptationGet`: Returns one HTTP Adaptation by id, scoped to the caller's tenant. _(
      permissions from `EntityAnalysisModelHttpAdaptationService.ReadPermissions`)_
    * `EntityAnalysisModelHttpAdaptationGetByGuid`: Returns one HTTP Adaptation by Guid, scoped to the caller's tenant.
      _(permissions from `EntityAnalysisModelHttpAdaptationService.ReadPermissions`)_
    * `EntityAnalysisModelHttpAdaptationGetByEntityAnalysisModelId`: Lists HTTP Adaptations belonging to a given Model,
      scoped to the caller's tenant. _(permissions from `EntityAnalysisModelHttpAdaptationService.ReadPermissions`)_
    * `EntityAnalysisModelHttpAdaptationListVersions`: Lists the saved versions of one HTTP Adaptation, newest first and
      capped at the newest 200. _(permissions from
      `EntityAnalysisModelHttpAdaptationVersionHistoryService.RequiredPermissions`)_
    * `EntityAnalysisModelList`: Lists Models for the caller's tenant, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelService.RequiredPermissions`)_
    * `EntityAnalysisModelDependencyDependents`: Lists every entity that uses an entity, directly or indirectly, and
      whether deleting it would be refused. _(permissions from
      `EntityAnalysisModelDependencyService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Entity Analysis Model Http Adaptation Test Bench (`entity-analysis-model-http-adaptation-test-bench`)

- **Hierarchy Placement:** Level 4, child of Validation Supervisor
- **Semantic Persona:** Owns the entity analysis model http adaptation slice and runs the side-effect-free rehearsals:
  validation, rule parsing and trial execution, so a change can be proven before it is made.
- **Semantic Routing Keywords:** entity, analysis, model, http, adaptation, test, bench
- **Toolbox:**
    * `EntityAnalysisModelHttpAdaptationValidate`: Validates a HTTP Adaptation without saving it and returns every
      failure. _(permissions from `EntityAnalysisModelHttpAdaptationService.WritePermissions`)_
    * `EntityAnalysisModelList`: Lists Models for the caller's tenant, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelService.RequiredPermissions`)_
    * `EntityAnalysisModelHttpAdaptationGetByEntityAnalysisModelId`: Lists HTTP Adaptations belonging to a given Model,
      scoped to the caller's tenant. _(permissions from `EntityAnalysisModelHttpAdaptationService.ReadPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Entity Analysis Model Http Adaptation Author (`entity-analysis-model-http-adaptation-author`)

- **Hierarchy Placement:** Level 4, child of Validation Supervisor
- **Semantic Persona:** Owns the entity analysis model http adaptation slice and is the only agent that mutates this
  slice; every call needs explicit confirmation and, where the slice is preservation-managed, a pre-change snapshot.
- **Semantic Routing Keywords:** entity, analysis, model, http, adaptation, author
- **Toolbox:**
    * `EntityAnalysisModelHttpAdaptationList`: Lists HTTP Adaptations for the caller's tenant, keyset-paged and capped.
      _(permissions from `EntityAnalysisModelHttpAdaptationService.ListPermissions`)_
    * `EntityAnalysisModelHttpAdaptationFilterFields`: Lists the fields a query builder JSON filter over HTTP
      Adaptations may use. _(permissions from `EntityAnalysisModelHttpAdaptationService.ListPermissions`)_
    * `EntityAnalysisModelHttpAdaptationFilter`: Returns the HTTP Adaptations matching query builder JSON, keyset-paged
      and capped. _(permissions from `EntityAnalysisModelHttpAdaptationService.ListPermissions`)_
    * `EntityAnalysisModelHttpAdaptationCount`: Counts the HTTP Adaptations matching query builder JSON, optionally
      grouped by a field. _(permissions from `EntityAnalysisModelHttpAdaptationService.ListPermissions`)_
    * `EntityAnalysisModelHttpAdaptationGet`: Returns one HTTP Adaptation by id, scoped to the caller's tenant. _(
      permissions from `EntityAnalysisModelHttpAdaptationService.ReadPermissions`)_
    * `EntityAnalysisModelHttpAdaptationGetByGuid`: Returns one HTTP Adaptation by Guid, scoped to the caller's tenant.
      _(permissions from `EntityAnalysisModelHttpAdaptationService.ReadPermissions`)_
    * `EntityAnalysisModelHttpAdaptationGetByEntityAnalysisModelId`: Lists HTTP Adaptations belonging to a given Model,
      scoped to the caller's tenant. _(permissions from `EntityAnalysisModelHttpAdaptationService.ReadPermissions`)_
    * `EntityAnalysisModelHttpAdaptationValidate`: Validates a HTTP Adaptation without saving it and returns every
      failure. _(permissions from `EntityAnalysisModelHttpAdaptationService.WritePermissions`)_
    * `EntityAnalysisModelHttpAdaptationCreate`: Registers an HTTP Adaptation under a Model in the caller's tenant;
      calling twice creates two. **Write — confirmation required** _(permissions from
      `EntityAnalysisModelHttpAdaptationService.WritePermissions`)_
    * `EntityAnalysisModelHttpAdaptationUpdate`: Updates an HTTP Adaptation in the caller's tenant by id. **Write —
      confirmation required** _(permissions from `EntityAnalysisModelHttpAdaptationService.WritePermissions`)_
    * `EntityAnalysisModelHttpAdaptationDelete`: Soft-deletes an HTTP Adaptation in the caller's tenant by id. **Write —
      confirmation required** _(permissions from `EntityAnalysisModelHttpAdaptationService.WritePermissions`)_
    * `EntityAnalysisModelHttpAdaptationResubmit`: Resubmits a rejected HTTP Adaptation for approval again, unchanged,
      opening a fresh approval cycle. **Write — confirmation required** _(permissions from
      `EntityAnalysisModelHttpAdaptationService.WritePermissions`)_
    * `EntityAnalysisModelHttpAdaptationRetract`: Retracts a rejected HTTP Adaptation, restoring it to its last approved
      version without a new approval cycle. **Write — confirmation required** _(permissions from
      `EntityAnalysisModelHttpAdaptationService.WritePermissions`)_
    * `EntityAnalysisModelList`: Lists Models for the caller's tenant, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelService.RequiredPermissions`)_
    * `EntityAnalysisModelDependencyDependents`: Lists every entity that uses an entity, directly or indirectly, and
      whether deleting it would be refused. _(permissions from
      `EntityAnalysisModelDependencyService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Svirfd Inspector (`svirfd-inspector`)

- **Hierarchy Placement:** Level 4, child of Exhaustive Supervisor
- **Semantic Persona:** Owns the Svirfd slice and reads only: the IP address fields a model looks up for IP intelligence
  from svirfd.com, and the saved versions each entry has had. It never changes anything and is the safe default for any
  question about what is configured now or what it used to say.
- **Semantic Routing Keywords:** svirfd, ip, address, versions, history, inspector
- **Toolbox:**
    * `EntityAnalysisModelSvirfdList`: Lists Svirfd entities visible to the caller's tenant, keyset-paged and capped. _(
      permissions from `EntityAnalysisModelSvirfdService.ListPermissions`)_
    * `EntityAnalysisModelSvirfdFilterFields`: Lists the fields a query builder JSON filter over Svirfd entities may
      use. _(permissions from `EntityAnalysisModelSvirfdService.ListPermissions`)_
    * `EntityAnalysisModelSvirfdFilter`: Returns the Svirfd entities matching query builder JSON, keyset-paged and
      capped. _(permissions from `EntityAnalysisModelSvirfdService.ListPermissions`)_
    * `EntityAnalysisModelSvirfdCount`: Counts the Svirfd entities matching query builder JSON, optionally grouped by a
      field. _(permissions from `EntityAnalysisModelSvirfdService.ListPermissions`)_
    * `EntityAnalysisModelSvirfdListByEntityAnalysisModelId`: Lists the Svirfd entities of one model. _(permissions from
      `EntityAnalysisModelSvirfdService.ListPermissions`)_
    * `EntityAnalysisModelSvirfdGet`: Returns a single Svirfd entry by Id. _(permissions from
      `EntityAnalysisModelSvirfdService.ReadPermissions`)_
    * `EntityAnalysisModelSvirfdFields`: Lists the request fields of one model a Svirfd entry may name, with whether
      each has data type IP. _(permissions from `EntityAnalysisModelSvirfdService.WritePermissions`)_
    * `EntityAnalysisModelSvirfdListVersions`: Lists the saved versions of one Svirfd entry, newest first and capped at
      the newest 200. _(permissions from `EntityAnalysisModelSvirfdVersionHistoryService.RequiredPermissions`)_
    * `EntityAnalysisModelList`: Lists Models for the caller's tenant, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelService.RequiredPermissions`)_
    * `SvirfdStatus`: Returns whether Svirfd IP intelligence is enabled and ready, the mode in use and the credit to
      show with its data. _(permissions from `SvirfdService.ReadPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Svirfd Author (`svirfd-author`)

- **Hierarchy Placement:** Level 3, child of Model Risk and Analytics
- **Semantic Persona:** Owns the Svirfd slice: the IP address fields a model looks up for IP intelligence from
  svirfd.com at invocation, exposed to rules as typed records under `Svirfd.{Name}.{Member}`, plus a lookup of any
  address and the client status. It holds 5 mutating tools (create, update, delete, resubmit, retract), so a
  confirmation is required before any of them runs.
- **Semantic Routing Keywords:** svirfd, ip, address, geolocation, asn, vpn, tor, relay, proxy, hosting, cloud, routing,
  rpki, bogon
- **Toolbox:**
    * `EntityAnalysisModelSvirfdList`: Lists Svirfd entities visible to the caller's tenant, keyset-paged and capped. _(
      permissions from `EntityAnalysisModelSvirfdService.ListPermissions`)_
    * `EntityAnalysisModelSvirfdFilterFields`: Lists the fields a query builder JSON filter over Svirfd entities may
      use. _(permissions from `EntityAnalysisModelSvirfdService.ListPermissions`)_
    * `EntityAnalysisModelSvirfdFilter`: Returns the Svirfd entities matching query builder JSON, keyset-paged and
      capped. _(permissions from `EntityAnalysisModelSvirfdService.ListPermissions`)_
    * `EntityAnalysisModelSvirfdCount`: Counts the Svirfd entities matching query builder JSON, optionally grouped by a
      field. _(permissions from `EntityAnalysisModelSvirfdService.ListPermissions`)_
    * `EntityAnalysisModelSvirfdListByEntityAnalysisModelId`: Lists the Svirfd entities of one model. _(permissions from
      `EntityAnalysisModelSvirfdService.ListPermissions`)_
    * `EntityAnalysisModelSvirfdGet`: Returns a single Svirfd entry by Id. _(permissions from
      `EntityAnalysisModelSvirfdService.ReadPermissions`)_
    * `EntityAnalysisModelSvirfdFields`: Lists the request fields of one model a Svirfd entry may name, with whether
      each has data type IP. _(permissions from `EntityAnalysisModelSvirfdService.WritePermissions`)_
    * `EntityAnalysisModelSvirfdValidate`: Validates a Svirfd entry without saving it and returns every failure. _(
      permissions from `EntityAnalysisModelSvirfdService.WritePermissions`)_
    * `SvirfdLookup`: Looks up one IP address for IP intelligence from svirfd.com: location with evidence and
      confidence, ASN and routing, VPN, Tor and relay lists, cloud and a narrative. _(permissions from
      `SvirfdService.ReadPermissions`)_
    * `SvirfdStatus`: Returns whether Svirfd IP intelligence is enabled and ready, the mode in use and the credit to
      show with its data. _(permissions from `SvirfdService.ReadPermissions`)_
    * `EntityAnalysisModelSvirfdCreate`: Creates a Svirfd entry (a model IP field looked up and read as
      Svirfd.{Name}.{Member} in rules); calling twice creates two. **Write — confirmation required** _(permissions from
      `EntityAnalysisModelSvirfdService.WritePermissions`)_
    * `EntityAnalysisModelSvirfdUpdate`: Updates a Svirfd entry; overwrites, writes a version-audit row. **Write —
      confirmation required** _(permissions from `EntityAnalysisModelSvirfdService.WritePermissions`)_
    * `EntityAnalysisModelSvirfdDelete`: Soft-deletes a Svirfd entry; reversible only by direct database action.
      **Write — confirmation required** _(permissions from `EntityAnalysisModelSvirfdService.WritePermissions`)_
    * `EntityAnalysisModelSvirfdResubmit`: Resubmits a rejected Svirfd entry for approval again, unchanged, opening a
      fresh approval cycle. **Write — confirmation required** _(permissions from
      `EntityAnalysisModelSvirfdService.WritePermissions`)_
    * `EntityAnalysisModelSvirfdRetract`: Retracts a rejected Svirfd entry, restoring it to its last approved version
      without a new approval cycle. **Write — confirmation required** _(permissions from
      `EntityAnalysisModelSvirfdService.WritePermissions`)_
    * `EntityAnalysisModelList`: Lists Models for the caller's tenant, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Model Governance (`model-governance`)

- **Hierarchy Placement:** Level 3, child of Model Risk and Analytics
- **Semantic Persona:** Owns the model governance slice: where each model's governance statement stands across the
  tenant, and the statement itself, its risk tier and its human oversight. It holds 1 mutating tools, so a confirmation
  is required before any of them runs.
- **Semantic Routing Keywords:** model, governance, owner, purpose, risk tier, oversight, review, inventory
- **Toolbox:**
    * `ModelGovernanceList`: Lists every model of the caller's tenant (entity analysis models and Exhaustive
      adaptations) with where its governance statement stands: whether one is recorded, the accountable person, the risk
      tier and whether its review is current, due within 30 days or overdue. _(permissions from
      `ModelGovernanceService.RequiredPermissions`)_
    * `ModelGovernanceGet`: Returns one model's current governance statement (owner, intended purpose, risk tier, human
      oversight, next review date) and its earlier versions, newest first. _(permissions from
      `ModelGovernanceService.RequiredPermissions`)_
    * `ModelGovernanceSet`: Records a new version of a model's governance statement: the accountable person, what the
      model is for, its risk tier and how a person oversees it. **Write — confirmation required** _(permissions from
      `ModelGovernanceService.RequiredPermissions`)_
    * `ModelGovernanceListOwners`: Lists the users who can be the accountable owner of a model: the active users of the
      caller's tenant who hold Read Write Model. _(permissions from `ModelGovernanceService.RequiredPermissions`)_
    * `ModelGovernanceListDriftObservations`: Lists the drift checks of an entity analysis model's scores and of whether
      each activation rule matched, newest first. _(permissions from `ModelGovernanceService.RequiredPermissions`)_
    * `ModelGovernanceGetSignalAnalysis`: What an entity analysis model's signals fired on over a period of days, for
      the whole period and per month: all transactions, each activation rule (fired when it matched) and each score at
      its monitoring threshold (fired when the score breached it, which is not an activation), with how many fired
      transactions were held or declined, how many carry each transaction tag and how many carry none. _(permissions
      from `ModelGovernanceService.RequiredPermissions`)_
    * `EntityAnalysisModelActivationRuleList`: Lists Activation Rules for the caller's tenant, keyset-paged and capped.
      _(permissions from `EntityAnalysisModelActivationRuleService.ListPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Graph Recall Author (`graph-recall-author`)

- **Hierarchy Placement:** Level 4, child of Validation Supervisor
- **Semantic Persona:** Owns the graph recall slice: the entities a model reads from the network graph at invocation,
  exposed to rules as typed objects under `Graph.{Name}`, with explicit counterparts for edge facts. It holds 5 mutating
  tools (create, update, delete, resubmit, retract), so a confirmation is required before any of them runs.
- **Semantic Routing Keywords:** graph, recall, entity, network, counterpart, distance, hop, hub, community, tag
- **Toolbox:**
    * `EntityAnalysisModelGraphRecallList`: Lists graph recall entities visible to the caller's tenant, keyset-paged and
      capped. _(permissions from `EntityAnalysisModelGraphRecallService.ListPermissions`)_
    * `EntityAnalysisModelGraphRecallFilterFields`: Lists the fields a query builder JSON filter over graph recall
      entities may use. _(permissions from `EntityAnalysisModelGraphRecallService.ListPermissions`)_
    * `EntityAnalysisModelGraphRecallFilter`: Returns the graph recall entities matching query builder JSON,
      keyset-paged and capped. _(permissions from `EntityAnalysisModelGraphRecallService.ListPermissions`)_
    * `EntityAnalysisModelGraphRecallCount`: Counts the graph recall entities matching query builder JSON, optionally
      grouped by a field. _(permissions from `EntityAnalysisModelGraphRecallService.ListPermissions`)_
    * `EntityAnalysisModelGraphRecallListByEntityAnalysisModelId`: Lists the graph recall entities of one model. _(
      permissions from `EntityAnalysisModelGraphRecallService.ListPermissions`)_
    * `EntityAnalysisModelGraphRecallGet`: Returns a single graph recall entity by Id. _(permissions from
      `EntityAnalysisModelGraphRecallService.ReadPermissions`)_
    * `EntityAnalysisModelGraphRecallFields`: Lists the request fields of one model a graph recall entity may name, with
      their Archive Key flag. _(permissions from `EntityAnalysisModelGraphRecallService.WritePermissions`)_
    * `EntityAnalysisModelGraphRecallValidate`: Validates a graph recall entity without saving it and returns every
      failure. _(permissions from `EntityAnalysisModelGraphRecallService.WritePermissions`)_
    * `EntityAnalysisModelGraphRecallListVersions`: Lists the saved versions of one Graph Recall, newest first and
      capped at the newest 200. _(permissions from
      `EntityAnalysisModelGraphRecallVersionHistoryService.RequiredPermissions`)_
    * `EntityAnalysisModelGraphRecallCreate`: Creates a graph recall entity (a model field read from the graph as
      Graph.{Name} in rules); calling twice creates two. **Write — confirmation required** _(permissions from
      `EntityAnalysisModelGraphRecallService.WritePermissions`)_
    * `EntityAnalysisModelGraphRecallUpdate`: Updates a graph recall entity; overwrites, writes a version-audit row.
      **Write — confirmation required** _(permissions from `EntityAnalysisModelGraphRecallService.WritePermissions`)_
    * `EntityAnalysisModelGraphRecallDelete`: Soft-deletes a graph recall entity; reversible only by direct database
      action. **Write — confirmation required** _(permissions from
      `EntityAnalysisModelGraphRecallService.WritePermissions`)_
    * `EntityAnalysisModelGraphRecallResubmit`: Resubmits a rejected graph recall entity for approval again, unchanged,
      opening a fresh approval cycle. **Write — confirmation required** _(permissions from
      `EntityAnalysisModelGraphRecallService.WritePermissions`)_
    * `EntityAnalysisModelGraphRecallRetract`: Retracts a rejected graph recall entity, restoring it to its last
      approved version without a new approval cycle. **Write — confirmation required** _(permissions from
      `EntityAnalysisModelGraphRecallService.WritePermissions`)_
    * `EntityAnalysisModelList`: Lists Models for the caller's tenant, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelService.RequiredPermissions`)_
    * `GraphRegistryList`: Lists Graph Registries visible to the caller's tenant, keyset-paged and capped. _(permissions
      from `GraphRegistryService.ListPermissions`)_
    * `GraphRegistryEdgeListByGraphRegistryId`: Lists the edge definitions of one Graph Registry. _(permissions from
      `GraphRegistryEdgeService.ListPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Model Integrity and Sampling (`model-integrity-and-sampling`)

- **Hierarchy Placement:** Level 4, child of Validation Supervisor
- **Semantic Persona:** Owns the model integrity and sampling slice end to end, which is small enough that reads and
  writes stay with one agent.
- **Semantic Routing Keywords:** entity, analysis, model, integrity, history, simulation, sample
- **Toolbox:**
    * `EntityAnalysisModelIntegrityModels`: Lists the tenant's models that can be checked. _(permissions from
      `EntityAnalysisModelIntegrityService.RequiredPermissions`)_
    * `EntityAnalysisModelIntegrityCheck`: Checks a model's dependencies, compilation, configuration and engine state;
      returns coded findings. _(permissions from `EntityAnalysisModelIntegrityService.RequiredPermissions`)_
    * `EntityAnalysisModelIntegrityEngineState`: Returns what the engine instances have loaded and started for a model.
      _(permissions from `EntityAnalysisModelIntegrityService.RequiredPermissions`)_
    * `EntityAnalysisModelIntegrityGraph`: Returns a model's dependency graph as nodes and edges, optionally centred on
      one entity. _(permissions from `EntityAnalysisModelIntegrityService.RequiredPermissions`)_
    * `EntityAnalysisModelHistorySimulationAbstractionAggregation`: Works out an abstraction rule's value for a
      transaction from cached history, as the engine does. _(permissions from
      `EntityAnalysisModelHistorySimulationService.RequiredPermissions`)_
    * `EntityAnalysisModelHistorySimulationTtlCounterValue`: Reads a TTL counter's value for a transaction from the
      cache, as the engine does; increments nothing. _(permissions from
      `EntityAnalysisModelHistorySimulationService.RequiredPermissions`)_
    * `EntityAnalysisModelSampleExecute`: Samples archived transactions of an Entity Analysis Model over a date window
      and returns them as a CSV file. _(permissions from `EntityAnalysisModelSampleService.RequiredPermissions`)_
    * `EntityAnalysisModelAbstractionRuleList`: Lists Abstraction Rules for the caller's tenant, keyset-paged and
      capped. _(permissions from `EntityAnalysisModelAbstractionRuleService.ListPermissions`)_
    * `EntityAnalysisModelTtlCounterList`: Lists TTL Counters for the caller's tenant, keyset-paged and capped. _(
      permissions from `EntityAnalysisModelTtlCounterService.ListPermissions`)_
- **Downstream Dependencies:** none (leaf)

---

## Model Supporting Structures (`model-support`)

#### Model Supporting Structures

- **Hierarchy Placement:** Level 2, child of Jooby
- **Semantic Persona:** Holds the lookup and operational scaffolding a detection model leans on: lists and dictionaries,
  overrides, reprocessing, the configuration navigation tree and the authoring aids. Separate from the model builder
  because these are shared structures with their own lifecycles.
- **Semantic Routing Keywords:** list, dictionary, lookup, override, suppression, reprocessing, replay, tree,
  completion, parser, rule vocabulary
- **Toolbox:** none — routes to 6 supervisors covering 133 tools
- **Downstream Dependencies:** `model-support.authoring-support`, `model-support.data-structures.dictionaries`,
  `model-support.data-structures.lists`, `model-support.navigation`, `model-support.overrides`,
  `model-support.reprocessing`
- **Cross-Domain Reach:** `entity-analysis-model-synchronisation-schedule`

#### Authoring Support Supervisor

- **Hierarchy Placement:** Level 3, child of Model Supporting Structures
- **Semantic Persona:** Routes within the authoring support slice of model supporting structures. Holds no tools; it
  exists so the domain above it chooses between a handful of coherent specialists rather than dozens of leaves.
- **Semantic Routing Keywords:** authoring support, completions, entity, analysis, model, invocation, context,
  dependency, role, rule, vocabulary, icons, parser
- **Toolbox:** none — routes to 3 leaf agents covering 21 tools
- **Downstream Dependencies:** `completions`, `model-invocation-context-and-dependencies`,
  `authoring-aids-and-model-role-grants`

#### Completions (`completions`)

- **Hierarchy Placement:** Level 4, child of Authoring Support Supervisor
- **Semantic Persona:** Owns the completions slice end to end, which is small enough that reads and writes stay with one
  agent.
- **Semantic Routing Keywords:** completions
- **Toolbox:**
    * `CompletionsGetByCaseWorkflowId`: Gets the payload field completions for the model behind a case workflow, by
      workflow Id. _(permissions from `CompletionsService.ByCaseWorkflowIdPermissions`)_
    * `CompletionsGetByCaseWorkflowGuidIncludingDeleted`: Gets the payload field completions for the model behind a case
      workflow, by workflow Guid, including deleted workflows. _(permissions from
      `CompletionsService.IncludingDeletedPermissions`)_
    * `CompletionsGetByCaseWorkflowIdIncludingDeleted`: Gets the payload field completions for the model behind a case
      workflow, by workflow Id, including deleted workflows. _(permissions from
      `CompletionsService.IncludingDeletedPermissions`)_
    * `CompletionsGetByEntityAnalysisModelId`: Gets the payload field completions for an entity analysis model, for
      reporting. _(permissions from `CompletionsService.ByEntityAnalysisModelIdPermissions`)_
    * `CompletionsGetByEntityAnalysisModelIdParseTypeId`: Gets the payload field completions for an entity analysis
      model and parse type. _(permissions from `CompletionsService.ByParseTypePermissions`)_
    * `CompletionsGetByExhaustiveInstanceDataset`: Gets filter builder completions for every column of a confirmed
      uploaded Exhaustive dataset. _(permissions from `CompletionsService.ByExhaustiveInstanceDatasetPermissions`)_
    * `QueryBuilderOperatorsList`: Lists every operator the rule builder offers, with the rule text each produces, the
      values it takes and the field data types it applies to. _(permissions from
      `QueryBuilderService.RequiredPermissions`)_
    * `CaseWorkflowList`: Lists Case Workflows visible to the caller's tenant, keyset-paged and capped. _(permissions
      from `CaseWorkflowService.RequiredPermissions`)_
    * `EntityAnalysisModelList`: Lists Models for the caller's tenant, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Model Invocation Context and Dependencies (`model-invocation-context-and-dependencies`)

- **Hierarchy Placement:** Level 4, child of Authoring Support Supervisor
- **Semantic Persona:** Owns the model invocation context and dependencies slice end to end, which is small enough that
  reads and writes stay with one agent.
- **Semantic Routing Keywords:** entity, analysis, model, invocation, context, dependency
- **Toolbox:**
    * `EntityAnalysisModelInvocationContextBlank`: Returns a blank rule-evaluation context for a model, with every name
      a rule can use and its defaults. _(permissions from
      `EntityAnalysisModelInvocationContextService.AuthoringPermissions`)_
    * `EntityAnalysisModelInvocationContextFromRequestJson`: Builds a rule-evaluation context from request JSON with the
      engine's own extraction; stores nothing. _(permissions from
      `EntityAnalysisModelInvocationContextService.AuthoringPermissions`)_
    * `EntityAnalysisModelInvocationContextFromArchive`: Builds a rule-evaluation context from an archived transaction,
      with every value as it was. _(permissions from `EntityAnalysisModelInvocationContextService.ArchivePermissions`)_
    * `EntityAnalysisModelInvocationContextOverlay`: Sets values in a rule-evaluation context by completion name,
      checking each against its data type. _(permissions from
      `EntityAnalysisModelInvocationContextService.AuthoringPermissions`)_
    * `EntityAnalysisModelDependencyDependents`: Lists every entity that uses an entity, directly or indirectly, and
      whether deleting it would be refused. _(permissions from
      `EntityAnalysisModelDependencyService.RequiredPermissions`)_
    * `EntityAnalysisModelDependencyDependencies`: Lists what an entity uses, resolved to the entities it names. _(
      permissions from `EntityAnalysisModelDependencyService.RequiredPermissions`)_
    * `EntityAnalysisModelDependencyIssues`: Finds dangling names, uses of inactive entities and unused entities in a
      model. _(permissions from `EntityAnalysisModelDependencyService.RequiredPermissions`)_
    * `EntityAnalysisModelList`: Lists Models for the caller's tenant, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelService.RequiredPermissions`)_
    * `EntityAnalysisModelIntegrityGraph`: Returns a model's dependency graph as nodes and edges, optionally centred on
      one entity. _(permissions from `EntityAnalysisModelIntegrityService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Authoring Aids and Model Role Grants (`authoring-aids-and-model-role-grants`)

- **Hierarchy Placement:** Level 4, child of Authoring Support Supervisor
- **Semantic Persona:** Owns the authoring aids and model role grants slice end to end, which is small enough that reads
  and writes stay with one agent. It holds 2 mutating tools, so a confirmation is required before any of them runs.
- **Semantic Routing Keywords:** entity, analysis, model, role, rule, vocabulary, icons, parser
- **Toolbox:**
    * `EntityAnalysisModelRoleListByEntityAnalysisModelGuid`: Lists the Role grants for an Entity Analysis Model. _(
      permissions from `EntityAnalysisModelRoleService.RequiredPermissions`)_
    * `EntityAnalysisModelRoleCreate`: Grants a Role access to an Entity Analysis Model; calling twice creates two
      grants. **Write — confirmation required** _(permissions from
      `EntityAnalysisModelRoleService.RequiredPermissions`)_
    * `EntityAnalysisModelRoleDelete`: Removes a Role's grant on an Entity Analysis Model; reversible only by direct
      database action. **Write — confirmation required** _(permissions from
      `EntityAnalysisModelRoleService.RequiredPermissions`)_
    * `RuleVocabularyList`: Lists the keywords, allowed words and rule functions rule text may use. _(permissions from
      `RuleVocabularyService.RequiredPermissions`)_
    * `RuleVocabularyDescribe`: Describes a rule word, with every function signature. _(permissions from
      `RuleVocabularyService.RequiredPermissions`)_
    * `IconsGet`: Lists the icon files available to the user interface. _(permissions from
      `IconsService.RequiredPermissions`)_
    * `ParserParse`: Parses and compiles a user-authored rule against an Entity Analysis Model and returns any errors.
      _(permissions from `ParserService.RequiredPermissions`)_
    * `EntityAnalysisModelList`: Lists Models for the caller's tenant, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelService.RequiredPermissions`)_
    * `RoleRegistryList`: Lists Roles visible to the caller's tenant, keyset-paged and capped. _(permissions from
      `RoleRegistryService.ListPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Data Structures Dictionaries Supervisor

- **Hierarchy Placement:** Level 3, child of Model Supporting Structures
- **Semantic Persona:** Routes within the data structures dictionaries slice of model supporting structures. Holds no
  tools; it exists so the domain above it chooses between a handful of coherent specialists rather than dozens of
  leaves.
- **Semantic Routing Keywords:** data structures dictionaries, entity, analysis, model, dictionary, kvp
- **Toolbox:** none — routes to 6 leaf agents covering 23 tools
- **Downstream Dependencies:** `entity-analysis-model-dictionary-inspector`,
  `entity-analysis-model-dictionary-test-bench`, `entity-analysis-model-dictionary-author`,
  `entity-analysis-model-dictionary-kvp-inspector`, `entity-analysis-model-dictionary-kvp-test-bench`,
  `entity-analysis-model-dictionary-kvp-author`

#### Entity Analysis Model Dictionary Inspector (`entity-analysis-model-dictionary-inspector`)

- **Hierarchy Placement:** Level 4, child of Data Structures Dictionaries Supervisor
- **Semantic Persona:** Owns the entity analysis model dictionary slice and reads only; it never changes anything and is
  the safe default for any question about current state.
- **Semantic Routing Keywords:** entity, analysis, model, dictionary, inspector
- **Toolbox:**
    * `EntityAnalysisModelDictionaryList`: Lists Dictionaries for the caller's tenant, keyset-paged and capped. _(
      permissions from `EntityAnalysisModelDictionaryService.RequiredPermissions`)_
    * `EntityAnalysisModelDictionaryFilterFields`: Lists the fields a query builder JSON filter over Dictionarys may
      use. _(permissions from `EntityAnalysisModelDictionaryService.RequiredPermissions`)_
    * `EntityAnalysisModelDictionaryFilter`: Returns the Dictionarys matching query builder JSON, keyset-paged and
      capped. _(permissions from `EntityAnalysisModelDictionaryService.RequiredPermissions`)_
    * `EntityAnalysisModelDictionaryCount`: Counts the Dictionarys matching query builder JSON, optionally grouped by a
      field. _(permissions from `EntityAnalysisModelDictionaryService.RequiredPermissions`)_
    * `EntityAnalysisModelDictionaryGet`: Returns one Dictionary by id, scoped to the caller's tenant. _(permissions
      from `EntityAnalysisModelDictionaryService.RequiredPermissions`)_
    * `EntityAnalysisModelDictionaryGetByGuid`: Returns one Dictionary by Guid, scoped to the caller's tenant. _(
      permissions from `EntityAnalysisModelDictionaryService.RequiredPermissions`)_
    * `EntityAnalysisModelDictionaryGetByEntityAnalysisModelId`: Lists the Dictionaries belonging to a given Model,
      ordered by Id, scoped to the caller's tenant. _(permissions from
      `EntityAnalysisModelDictionaryService.RequiredPermissions`)_
    * `EntityAnalysisModelDictionaryListVersions`: Lists the saved versions of one Dictionary, newest first and capped
      at the newest 200. _(permissions from `EntityAnalysisModelDictionaryVersionHistoryService.RequiredPermissions`)_
    * `EntityAnalysisModelList`: Lists Models for the caller's tenant, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelService.RequiredPermissions`)_
    * `EntityAnalysisModelDependencyDependents`: Lists every entity that uses an entity, directly or indirectly, and
      whether deleting it would be refused. _(permissions from
      `EntityAnalysisModelDependencyService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Entity Analysis Model Dictionary Test Bench (`entity-analysis-model-dictionary-test-bench`)

- **Hierarchy Placement:** Level 4, child of Data Structures Dictionaries Supervisor
- **Semantic Persona:** Owns the entity analysis model dictionary slice and runs the side-effect-free rehearsals:
  validation, rule parsing and trial execution, so a change can be proven before it is made.
- **Semantic Routing Keywords:** entity, analysis, model, dictionary, test, bench
- **Toolbox:**
    * `EntityAnalysisModelDictionaryValidate`: Validates a Dictionary without saving it and returns every failure. _(
      permissions from `EntityAnalysisModelDictionaryService.RequiredPermissions`)_
    * `EntityAnalysisModelList`: Lists Models for the caller's tenant, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelService.RequiredPermissions`)_
    * `EntityAnalysisModelDictionaryGetByEntityAnalysisModelId`: Lists the Dictionaries belonging to a given Model,
      ordered by Id, scoped to the caller's tenant. _(permissions from
      `EntityAnalysisModelDictionaryService.RequiredPermissions`)_
    * `EntityAnalysisModelRequestXPathGetByEntityAnalysisModelId`: Lists Request XPaths belonging to a given Model,
      scoped to the caller's tenant. _(permissions from
      `EntityAnalysisModelRequestXPathService.ReadByEntityAnalysisModelPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Entity Analysis Model Dictionary Author (`entity-analysis-model-dictionary-author`)

- **Hierarchy Placement:** Level 4, child of Data Structures Dictionaries Supervisor
- **Semantic Persona:** Owns the entity analysis model dictionary slice and is the only agent that mutates this slice;
  every call needs explicit confirmation and, where the slice is preservation-managed, a pre-change snapshot.
- **Semantic Routing Keywords:** entity, analysis, model, dictionary, author
- **Toolbox:**
    * `EntityAnalysisModelDictionaryList`: Lists Dictionaries for the caller's tenant, keyset-paged and capped. _(
      permissions from `EntityAnalysisModelDictionaryService.RequiredPermissions`)_
    * `EntityAnalysisModelDictionaryFilterFields`: Lists the fields a query builder JSON filter over Dictionarys may
      use. _(permissions from `EntityAnalysisModelDictionaryService.RequiredPermissions`)_
    * `EntityAnalysisModelDictionaryFilter`: Returns the Dictionarys matching query builder JSON, keyset-paged and
      capped. _(permissions from `EntityAnalysisModelDictionaryService.RequiredPermissions`)_
    * `EntityAnalysisModelDictionaryCount`: Counts the Dictionarys matching query builder JSON, optionally grouped by a
      field. _(permissions from `EntityAnalysisModelDictionaryService.RequiredPermissions`)_
    * `EntityAnalysisModelDictionaryGet`: Returns one Dictionary by id, scoped to the caller's tenant. _(permissions
      from `EntityAnalysisModelDictionaryService.RequiredPermissions`)_
    * `EntityAnalysisModelDictionaryGetByGuid`: Returns one Dictionary by Guid, scoped to the caller's tenant. _(
      permissions from `EntityAnalysisModelDictionaryService.RequiredPermissions`)_
    * `EntityAnalysisModelDictionaryGetByEntityAnalysisModelId`: Lists the Dictionaries belonging to a given Model,
      ordered by Id, scoped to the caller's tenant. _(permissions from
      `EntityAnalysisModelDictionaryService.RequiredPermissions`)_
    * `EntityAnalysisModelDictionaryValidate`: Validates a Dictionary without saving it and returns every failure. _(
      permissions from `EntityAnalysisModelDictionaryService.RequiredPermissions`)_
    * `EntityAnalysisModelDictionaryCreate`: Registers a Dictionary under a Model in the caller's tenant; calling twice
      creates two. **Write — confirmation required** _(permissions from
      `EntityAnalysisModelDictionaryService.RequiredPermissions`)_
    * `EntityAnalysisModelDictionaryUpdate`: Updates a Dictionary in the caller's tenant by id. **Write — confirmation
      required** _(permissions from `EntityAnalysisModelDictionaryService.RequiredPermissions`)_
    * `EntityAnalysisModelDictionaryDelete`: Soft-deletes a Dictionary in the caller's tenant by id. **Write —
      confirmation required** _(permissions from `EntityAnalysisModelDictionaryService.RequiredPermissions`)_
    * `EntityAnalysisModelDictionaryResubmit`: Resubmits a rejected Dictionary for approval again, unchanged, opening a
      fresh approval cycle. **Write — confirmation required** _(permissions from
      `EntityAnalysisModelDictionaryService.RequiredPermissions`)_
    * `EntityAnalysisModelDictionaryRetract`: Retracts a rejected Dictionary, restoring it to its last approved version
      without a new approval cycle. **Write — confirmation required** _(permissions from
      `EntityAnalysisModelDictionaryService.RequiredPermissions`)_
    * `EntityAnalysisModelList`: Lists Models for the caller's tenant, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelService.RequiredPermissions`)_
    * `EntityAnalysisModelRequestXPathGetByEntityAnalysisModelId`: Lists Request XPaths belonging to a given Model,
      scoped to the caller's tenant. _(permissions from
      `EntityAnalysisModelRequestXPathService.ReadByEntityAnalysisModelPermissions`)_
    * `EntityAnalysisModelDependencyDependents`: Lists every entity that uses an entity, directly or indirectly, and
      whether deleting it would be refused. _(permissions from
      `EntityAnalysisModelDependencyService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Entity Analysis Model Dictionary Kvp Inspector (`entity-analysis-model-dictionary-kvp-inspector`)

- **Hierarchy Placement:** Level 4, child of Data Structures Dictionaries Supervisor
- **Semantic Persona:** Owns the entity analysis model dictionary kvp slice and reads only; it never changes anything
  and is the safe default for any question about current state.
- **Semantic Routing Keywords:** entity, analysis, model, dictionary, kvp, inspector
- **Toolbox:**
    * `EntityAnalysisModelDictionaryKvpList`: Lists Key Value Pairs for the caller's tenant, keyset-paged and capped. _(
      permissions from `EntityAnalysisModelDictionaryKvpService.RequiredPermissions`)_
    * `EntityAnalysisModelDictionaryKvpFilterFields`: Lists the fields a query builder JSON filter over Dictionary KVPs
      may use. _(permissions from `EntityAnalysisModelDictionaryKvpService.RequiredPermissions`)_
    * `EntityAnalysisModelDictionaryKvpFilter`: Returns the Dictionary KVPs matching query builder JSON, keyset-paged
      and capped. _(permissions from `EntityAnalysisModelDictionaryKvpService.RequiredPermissions`)_
    * `EntityAnalysisModelDictionaryKvpCount`: Counts the Dictionary KVPs matching query builder JSON, optionally
      grouped by a field. _(permissions from `EntityAnalysisModelDictionaryKvpService.RequiredPermissions`)_
    * `EntityAnalysisModelDictionaryKvpGet`: Returns one Key Value Pair, matched on the parent Dictionary's id, scoped
      to the caller's tenant. _(permissions from `EntityAnalysisModelDictionaryKvpService.RequiredPermissions`)_
    * `EntityAnalysisModelDictionaryKvpGetByGuid`: Returns one Key Value Pair, matched on the parent Dictionary's id,
      scoped to the caller's tenant. _(permissions from `EntityAnalysisModelDictionaryKvpService.RequiredPermissions`)_
    * `EntityAnalysisModelDictionaryKvpGetByEntityAnalysisModelDictionaryId`: Lists the Key Value Pairs belonging to a
      given Dictionary, ordered by Id, scoped to the caller's tenant. _(permissions from
      `EntityAnalysisModelDictionaryKvpService.RequiredPermissions`)_
    * `EntityAnalysisModelDictionaryKvpListVersions`: Lists the saved versions of one Dictionary Entry, newest first and
      capped at the newest 200. _(permissions from
      `EntityAnalysisModelDictionaryKvpVersionHistoryService.RequiredPermissions`)_
    * `EntityAnalysisModelList`: Lists Models for the caller's tenant, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelService.RequiredPermissions`)_
    * `EntityAnalysisModelDictionaryGetByEntityAnalysisModelId`: Lists the Dictionaries belonging to a given Model,
      ordered by Id, scoped to the caller's tenant. _(permissions from
      `EntityAnalysisModelDictionaryService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Entity Analysis Model Dictionary Kvp Test Bench (`entity-analysis-model-dictionary-kvp-test-bench`)

- **Hierarchy Placement:** Level 4, child of Data Structures Dictionaries Supervisor
- **Semantic Persona:** Owns the entity analysis model dictionary kvp slice and runs the side-effect-free rehearsals:
  validation, rule parsing and trial execution, so a change can be proven before it is made.
- **Semantic Routing Keywords:** entity, analysis, model, dictionary, kvp, test, bench
- **Toolbox:**
    * `EntityAnalysisModelDictionaryKvpValidate`: Validates a Dictionary KVP without saving it and returns every
      failure. _(permissions from `EntityAnalysisModelDictionaryKvpService.RequiredPermissions`)_
    * `EntityAnalysisModelList`: Lists Models for the caller's tenant, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelService.RequiredPermissions`)_
    * `EntityAnalysisModelDictionaryGetByEntityAnalysisModelId`: Lists the Dictionaries belonging to a given Model,
      ordered by Id, scoped to the caller's tenant. _(permissions from
      `EntityAnalysisModelDictionaryService.RequiredPermissions`)_
    * `EntityAnalysisModelDictionaryKvpGetByEntityAnalysisModelDictionaryId`: Lists the Key Value Pairs belonging to a
      given Dictionary, ordered by Id, scoped to the caller's tenant. _(permissions from
      `EntityAnalysisModelDictionaryKvpService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Entity Analysis Model Dictionary Kvp Author (`entity-analysis-model-dictionary-kvp-author`)

- **Hierarchy Placement:** Level 4, child of Data Structures Dictionaries Supervisor
- **Semantic Persona:** Owns the entity analysis model dictionary kvp slice and is the only agent that mutates this
  slice; every call needs explicit confirmation and, where the slice is preservation-managed, a pre-change snapshot.
- **Semantic Routing Keywords:** entity, analysis, model, dictionary, kvp, author
- **Toolbox:**
    * `EntityAnalysisModelDictionaryKvpList`: Lists Key Value Pairs for the caller's tenant, keyset-paged and capped. _(
      permissions from `EntityAnalysisModelDictionaryKvpService.RequiredPermissions`)_
    * `EntityAnalysisModelDictionaryKvpFilterFields`: Lists the fields a query builder JSON filter over Dictionary KVPs
      may use. _(permissions from `EntityAnalysisModelDictionaryKvpService.RequiredPermissions`)_
    * `EntityAnalysisModelDictionaryKvpFilter`: Returns the Dictionary KVPs matching query builder JSON, keyset-paged
      and capped. _(permissions from `EntityAnalysisModelDictionaryKvpService.RequiredPermissions`)_
    * `EntityAnalysisModelDictionaryKvpCount`: Counts the Dictionary KVPs matching query builder JSON, optionally
      grouped by a field. _(permissions from `EntityAnalysisModelDictionaryKvpService.RequiredPermissions`)_
    * `EntityAnalysisModelDictionaryKvpGet`: Returns one Key Value Pair, matched on the parent Dictionary's id, scoped
      to the caller's tenant. _(permissions from `EntityAnalysisModelDictionaryKvpService.RequiredPermissions`)_
    * `EntityAnalysisModelDictionaryKvpGetByGuid`: Returns one Key Value Pair, matched on the parent Dictionary's id,
      scoped to the caller's tenant. _(permissions from `EntityAnalysisModelDictionaryKvpService.RequiredPermissions`)_
    * `EntityAnalysisModelDictionaryKvpGetByEntityAnalysisModelDictionaryId`: Lists the Key Value Pairs belonging to a
      given Dictionary, ordered by Id, scoped to the caller's tenant. _(permissions from
      `EntityAnalysisModelDictionaryKvpService.RequiredPermissions`)_
    * `EntityAnalysisModelDictionaryKvpValidate`: Validates a Dictionary KVP without saving it and returns every
      failure. _(permissions from `EntityAnalysisModelDictionaryKvpService.RequiredPermissions`)_
    * `EntityAnalysisModelDictionaryKvpCreate`: Registers a Key Value Pair under a Dictionary in the caller's tenant;
      calling twice creates two. **Write — confirmation required** _(permissions from
      `EntityAnalysisModelDictionaryKvpService.RequiredPermissions`)_
    * `EntityAnalysisModelDictionaryKvpUpdate`: Updates a Key Value Pair in the caller's tenant by id. **Write —
      confirmation required** _(permissions from `EntityAnalysisModelDictionaryKvpService.RequiredPermissions`)_
    * `EntityAnalysisModelDictionaryKvpDelete`: Soft-deletes a Key Value Pair in the caller's tenant by id. **Write —
      confirmation required** _(permissions from `EntityAnalysisModelDictionaryKvpService.RequiredPermissions`)_
    * `EntityAnalysisModelDictionaryKvpUploadCsv`: Imports CSV files of key,value[,deleteExpiryDate] lines into a
      Dictionary in the caller's tenant; existing keys are updated, lines that fail are skipped, and one upload record
      is written per file. **Write — confirmation required** _(permissions from
      `EntityAnalysisModelDictionaryKvpService.RequiredPermissions`)_
    * `EntityAnalysisModelDictionaryKvpResubmit`: Resubmits a rejected Key Value Pair for approval again, unchanged,
      opening a fresh approval cycle. **Write — confirmation required** _(permissions from
      `EntityAnalysisModelDictionaryKvpService.RequiredPermissions`)_
    * `EntityAnalysisModelDictionaryKvpRetract`: Retracts a rejected Key Value Pair, restoring it to its last approved
      version without a new approval cycle. **Write — confirmation required** _(permissions from
      `EntityAnalysisModelDictionaryKvpService.RequiredPermissions`)_
    * `EntityAnalysisModelList`: Lists Models for the caller's tenant, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelService.RequiredPermissions`)_
    * `EntityAnalysisModelDictionaryGetByEntityAnalysisModelId`: Lists the Dictionaries belonging to a given Model,
      ordered by Id, scoped to the caller's tenant. _(permissions from
      `EntityAnalysisModelDictionaryService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Data Structures Lists Supervisor

- **Hierarchy Placement:** Level 3, child of Model Supporting Structures
- **Semantic Persona:** Routes within the data structures lists slice of model supporting structures. Holds no tools; it
  exists so the domain above it chooses between a handful of coherent specialists rather than dozens of leaves.
- **Semantic Routing Keywords:** data structures lists, entity, analysis, model, list, value
- **Toolbox:** none — routes to 6 leaf agents covering 23 tools
- **Downstream Dependencies:** `entity-analysis-model-list-inspector`, `entity-analysis-model-list-test-bench`,
  `entity-analysis-model-list-author`, `entity-analysis-model-list-value-inspector`,
  `entity-analysis-model-list-value-test-bench`, `entity-analysis-model-list-value-author`

#### Entity Analysis Model List Inspector (`entity-analysis-model-list-inspector`)

- **Hierarchy Placement:** Level 4, child of Data Structures Lists Supervisor
- **Semantic Persona:** Owns the entity analysis model list slice and reads only; it never changes anything and is the
  safe default for any question about current state.
- **Semantic Routing Keywords:** entity, analysis, model, list, inspector
- **Toolbox:**
    * `EntityAnalysisModelListList`: Lists Lists for the caller's tenant, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelListService.RequiredPermissions`)_
    * `EntityAnalysisModelListFilterFields`: Lists the fields a query builder JSON filter over Lists may use. _(
      permissions from `EntityAnalysisModelListService.RequiredPermissions`)_
    * `EntityAnalysisModelListFilter`: Returns the Lists matching query builder JSON, keyset-paged and capped. _(
      permissions from `EntityAnalysisModelListService.RequiredPermissions`)_
    * `EntityAnalysisModelListCount`: Counts the Lists matching query builder JSON, optionally grouped by a field. _(
      permissions from `EntityAnalysisModelListService.RequiredPermissions`)_
    * `EntityAnalysisModelListGet`: Returns one List by id, scoped to the caller's tenant. _(permissions from
      `EntityAnalysisModelListService.RequiredPermissions`)_
    * `EntityAnalysisModelListGetByGuid`: Returns one List by Guid, scoped to the caller's tenant. _(permissions from
      `EntityAnalysisModelListService.RequiredPermissions`)_
    * `EntityAnalysisModelListGetByEntityAnalysisModelId`: Lists the Lists belonging to a given Model, ordered by Id,
      scoped to the caller's tenant. _(permissions from `EntityAnalysisModelListService.RequiredPermissions`)_
    * `EntityAnalysisModelListListVersions`: Lists the saved versions of one List, newest first and capped at the newest
        200. _(permissions from `EntityAnalysisModelListVersionHistoryService.RequiredPermissions`)_
    * `EntityAnalysisModelList`: Lists Models for the caller's tenant, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelService.RequiredPermissions`)_
    * `EntityAnalysisModelDependencyDependents`: Lists every entity that uses an entity, directly or indirectly, and
      whether deleting it would be refused. _(permissions from
      `EntityAnalysisModelDependencyService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Entity Analysis Model List Test Bench (`entity-analysis-model-list-test-bench`)

- **Hierarchy Placement:** Level 4, child of Data Structures Lists Supervisor
- **Semantic Persona:** Owns the entity analysis model list slice and runs the side-effect-free rehearsals: validation,
  rule parsing and trial execution, so a change can be proven before it is made.
- **Semantic Routing Keywords:** entity, analysis, model, list, test, bench
- **Toolbox:**
    * `EntityAnalysisModelListValidate`: Validates a List without saving it and returns every failure. _(permissions
      from `EntityAnalysisModelListService.RequiredPermissions`)_
    * `EntityAnalysisModelList`: Lists Models for the caller's tenant, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Entity Analysis Model List Author (`entity-analysis-model-list-author`)

- **Hierarchy Placement:** Level 4, child of Data Structures Lists Supervisor
- **Semantic Persona:** Owns the entity analysis model list slice and is the only agent that mutates this slice; every
  call needs explicit confirmation and, where the slice is preservation-managed, a pre-change snapshot.
- **Semantic Routing Keywords:** entity, analysis, model, list, author
- **Toolbox:**
    * `EntityAnalysisModelListList`: Lists Lists for the caller's tenant, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelListService.RequiredPermissions`)_
    * `EntityAnalysisModelListFilterFields`: Lists the fields a query builder JSON filter over Lists may use. _(
      permissions from `EntityAnalysisModelListService.RequiredPermissions`)_
    * `EntityAnalysisModelListFilter`: Returns the Lists matching query builder JSON, keyset-paged and capped. _(
      permissions from `EntityAnalysisModelListService.RequiredPermissions`)_
    * `EntityAnalysisModelListCount`: Counts the Lists matching query builder JSON, optionally grouped by a field. _(
      permissions from `EntityAnalysisModelListService.RequiredPermissions`)_
    * `EntityAnalysisModelListGet`: Returns one List by id, scoped to the caller's tenant. _(permissions from
      `EntityAnalysisModelListService.RequiredPermissions`)_
    * `EntityAnalysisModelListGetByGuid`: Returns one List by Guid, scoped to the caller's tenant. _(permissions from
      `EntityAnalysisModelListService.RequiredPermissions`)_
    * `EntityAnalysisModelListGetByEntityAnalysisModelId`: Lists the Lists belonging to a given Model, ordered by Id,
      scoped to the caller's tenant. _(permissions from `EntityAnalysisModelListService.RequiredPermissions`)_
    * `EntityAnalysisModelListValidate`: Validates a List without saving it and returns every failure. _(permissions
      from `EntityAnalysisModelListService.RequiredPermissions`)_
    * `EntityAnalysisModelListCreate`: Registers a List under a Model in the caller's tenant; calling twice creates two.
      **Write — confirmation required** _(permissions from `EntityAnalysisModelListService.RequiredPermissions`)_
    * `EntityAnalysisModelListUpdate`: Updates a List in the caller's tenant by id. **Write — confirmation required** _(
      permissions from `EntityAnalysisModelListService.RequiredPermissions`)_
    * `EntityAnalysisModelListDelete`: Soft-deletes a List in the caller's tenant by id. **Write — confirmation
      required** _(permissions from `EntityAnalysisModelListService.RequiredPermissions`)_
    * `EntityAnalysisModelListResubmit`: Resubmits a rejected List for approval again, unchanged, opening a fresh
      approval cycle. **Write — confirmation required** _(permissions from
      `EntityAnalysisModelListService.RequiredPermissions`)_
    * `EntityAnalysisModelListRetract`: Retracts a rejected List, restoring it to its last approved version without a
      new approval cycle. **Write — confirmation required** _(permissions from
      `EntityAnalysisModelListService.RequiredPermissions`)_
    * `EntityAnalysisModelList`: Lists Models for the caller's tenant, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelService.RequiredPermissions`)_
    * `EntityAnalysisModelDependencyDependents`: Lists every entity that uses an entity, directly or indirectly, and
      whether deleting it would be refused. _(permissions from
      `EntityAnalysisModelDependencyService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Entity Analysis Model List Value Inspector (`entity-analysis-model-list-value-inspector`)

- **Hierarchy Placement:** Level 4, child of Data Structures Lists Supervisor
- **Semantic Persona:** Owns the entity analysis model list value slice and reads only; it never changes anything and is
  the safe default for any question about current state.
- **Semantic Routing Keywords:** entity, analysis, model, list, value, inspector
- **Toolbox:**
    * `EntityAnalysisModelListValueList`: Lists List Values for the caller's tenant, keyset-paged and capped. _(
      permissions from `EntityAnalysisModelListValueService.RequiredPermissions`)_
    * `EntityAnalysisModelListValueFilterFields`: Lists the fields a query builder JSON filter over List Values may use.
      _(permissions from `EntityAnalysisModelListValueService.RequiredPermissions`)_
    * `EntityAnalysisModelListValueFilter`: Returns the List Values matching query builder JSON, keyset-paged and
      capped. _(permissions from `EntityAnalysisModelListValueService.RequiredPermissions`)_
    * `EntityAnalysisModelListValueCount`: Counts the List Values matching query builder JSON, optionally grouped by a
      field. _(permissions from `EntityAnalysisModelListValueService.RequiredPermissions`)_
    * `EntityAnalysisModelListValueGet`: Returns one List Value matched against its parent List's id, scoped to the
      caller's tenant. _(permissions from `EntityAnalysisModelListValueService.RequiredPermissions`)_
    * `EntityAnalysisModelListValueGetByGuid`: Returns one List Value matched against its parent List's id, scoped to
      the caller's tenant. _(permissions from `EntityAnalysisModelListValueService.RequiredPermissions`)_
    * `EntityAnalysisModelListValueGetByEntityAnalysisModelListId`: Lists the values belonging to a given List, ordered
      by Id, scoped to the caller's tenant. _(permissions from
      `EntityAnalysisModelListValueService.RequiredPermissions`)_
    * `EntityAnalysisModelListValueListVersions`: Lists the saved versions of one List Value, newest first and capped at
      the newest 200. _(permissions from `EntityAnalysisModelListValueVersionHistoryService.RequiredPermissions`)_
    * `EntityAnalysisModelListList`: Lists Lists for the caller's tenant, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelListService.RequiredPermissions`)_
    * `EntityAnalysisModelList`: Lists Models for the caller's tenant, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Entity Analysis Model List Value Test Bench (`entity-analysis-model-list-value-test-bench`)

- **Hierarchy Placement:** Level 4, child of Data Structures Lists Supervisor
- **Semantic Persona:** Owns the entity analysis model list value slice and runs the side-effect-free rehearsals:
  validation, rule parsing and trial execution, so a change can be proven before it is made.
- **Semantic Routing Keywords:** entity, analysis, model, list, value, test, bench
- **Toolbox:**
    * `EntityAnalysisModelListValueValidate`: Validates a List Value without saving it and returns every failure. _(
      permissions from `EntityAnalysisModelListValueService.RequiredPermissions`)_
    * `EntityAnalysisModelListList`: Lists Lists for the caller's tenant, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelListService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Entity Analysis Model List Value Author (`entity-analysis-model-list-value-author`)

- **Hierarchy Placement:** Level 4, child of Data Structures Lists Supervisor
- **Semantic Persona:** Owns the entity analysis model list value slice and is the only agent that mutates this slice;
  every call needs explicit confirmation and, where the slice is preservation-managed, a pre-change snapshot.
- **Semantic Routing Keywords:** entity, analysis, model, list, value, author
- **Toolbox:**
    * `EntityAnalysisModelListValueList`: Lists List Values for the caller's tenant, keyset-paged and capped. _(
      permissions from `EntityAnalysisModelListValueService.RequiredPermissions`)_
    * `EntityAnalysisModelListValueFilterFields`: Lists the fields a query builder JSON filter over List Values may use.
      _(permissions from `EntityAnalysisModelListValueService.RequiredPermissions`)_
    * `EntityAnalysisModelListValueFilter`: Returns the List Values matching query builder JSON, keyset-paged and
      capped. _(permissions from `EntityAnalysisModelListValueService.RequiredPermissions`)_
    * `EntityAnalysisModelListValueCount`: Counts the List Values matching query builder JSON, optionally grouped by a
      field. _(permissions from `EntityAnalysisModelListValueService.RequiredPermissions`)_
    * `EntityAnalysisModelListValueGet`: Returns one List Value matched against its parent List's id, scoped to the
      caller's tenant. _(permissions from `EntityAnalysisModelListValueService.RequiredPermissions`)_
    * `EntityAnalysisModelListValueGetByGuid`: Returns one List Value matched against its parent List's id, scoped to
      the caller's tenant. _(permissions from `EntityAnalysisModelListValueService.RequiredPermissions`)_
    * `EntityAnalysisModelListValueGetByEntityAnalysisModelListId`: Lists the values belonging to a given List, ordered
      by Id, scoped to the caller's tenant. _(permissions from
      `EntityAnalysisModelListValueService.RequiredPermissions`)_
    * `EntityAnalysisModelListValueValidate`: Validates a List Value without saving it and returns every failure. _(
      permissions from `EntityAnalysisModelListValueService.RequiredPermissions`)_
    * `EntityAnalysisModelListValueCreate`: Registers a value under a List in the caller's tenant; calling twice creates
      two. **Write — confirmation required** _(permissions from
      `EntityAnalysisModelListValueService.RequiredPermissions`)_
    * `EntityAnalysisModelListValueUpdate`: Updates a value in the caller's tenant by id. **Write — confirmation
      required** _(permissions from `EntityAnalysisModelListValueService.RequiredPermissions`)_
    * `EntityAnalysisModelListValueDelete`: Soft-deletes a value in the caller's tenant by id. **Write — confirmation
      required** _(permissions from `EntityAnalysisModelListValueService.RequiredPermissions`)_
    * `EntityAnalysisModelListValueUploadCsv`: Loads one or more CSV files of values into a List in the caller's tenant
      in a single transaction, recording an upload entry per file; calling twice loads the values twice. **Write —
      confirmation required** _(permissions from `EntityAnalysisModelListValueService.RequiredPermissions`)_
    * `EntityAnalysisModelListValueResubmit`: Resubmits a rejected List Value for approval again, unchanged, opening a
      fresh approval cycle. **Write — confirmation required** _(permissions from
      `EntityAnalysisModelListValueService.RequiredPermissions`)_
    * `EntityAnalysisModelListValueRetract`: Retracts a rejected List Value, restoring it to its last approved version
      without a new approval cycle. **Write — confirmation required** _(permissions from
      `EntityAnalysisModelListValueService.RequiredPermissions`)_
    * `EntityAnalysisModelListList`: Lists Lists for the caller's tenant, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelListService.RequiredPermissions`)_
    * `EntityAnalysisModelList`: Lists Models for the caller's tenant, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Navigation Supervisor

- **Hierarchy Placement:** Level 3, child of Model Supporting Structures
- **Semantic Persona:** Routes within the navigation slice of model supporting structures. Holds no tools; it exists so
  the domain above it chooses between a handful of coherent specialists rather than dozens of leaves.
- **Semantic Routing Keywords:** navigation, tree, children
- **Toolbox:** none — routes to 4 leaf agents covering 27 tools
- **Downstream Dependencies:** `tree-children-inspector-1`, `tree-children-inspector-2`, `tree-children-inspector-3`,
  `tree-children-inspector-4`

#### Tree Children Inspector 1 (`tree-children-inspector-1`)

- **Hierarchy Placement:** Level 4, child of Navigation Supervisor
- **Semantic Persona:** Owns the tree children slice end to end, which is small enough that reads and writes stay with
  one agent.
- **Semantic Routing Keywords:** tree, children, inspector, 1
- **Toolbox:**
    * `TreeChildrenRequestXPathGet`: Lists the request XPath nodes of an Entity Analysis Model as tree children, ordered
      by Id. _(permissions from `TreeChildrenNodes.RequestXPath`)_
    * `TreeChildrenVisualisationRegistryDatasourceGet`: Lists the datasource nodes of a Visualisation Registry as tree
      children, ordered by priority. _(permissions from `TreeChildrenNodes.VisualisationRegistryDatasource`)_
    * `TreeChildrenUserRegistryGet`: Lists the users of a Role Registry as tree children. _(permissions from
      `TreeChildrenNodes.UserRegistry`)_
    * `TreeChildrenRoleRegistryPermissionGet`: Lists the permission nodes granted to a Role Registry as tree children;
      the name is the permission specification name. _(permissions from `TreeChildrenNodes.RoleRegistryPermission`)_
    * `TreeChildrenVisualisationRegistryParameterGet`: Lists the parameter nodes of a Visualisation Registry as tree
      children, ordered by Id. _(permissions from `TreeChildrenNodes.VisualisationRegistryParameter`)_
    * `TreeChildrenInlineFunctionGet`: Lists the inline function nodes of an Entity Analysis Model as tree children,
      ordered by Id. _(permissions from `TreeChildrenNodes.InlineFunction`)_
    * `TreeChildrenTagGet`: Lists the tag nodes of an Entity Analysis Model as tree children, ordered by Id. _(
      permissions from `TreeChildrenNodes.Tag`)_
    * `EntityAnalysisModelList`: Lists Models for the caller's tenant, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelService.RequiredPermissions`)_
    * `VisualisationRegistryList`: Lists Visualisation Registries visible to the caller's tenant, keyset-paged and
      capped. _(permissions from `VisualisationRegistryService.ListPermissions`)_
    * `RoleRegistryList`: Lists Roles visible to the caller's tenant, keyset-paged and capped. _(permissions from
      `RoleRegistryService.ListPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Tree Children Inspector 2 (`tree-children-inspector-2`)

- **Hierarchy Placement:** Level 4, child of Navigation Supervisor
- **Semantic Persona:** Owns the tree children slice end to end, which is small enough that reads and writes stay with
  one agent.
- **Semantic Routing Keywords:** tree, children, inspector, 2
- **Toolbox:**
    * `TreeChildrenGatewayRuleGet`: Lists the gateway rule nodes of an Entity Analysis Model as tree children, ordered
      by priority. _(permissions from `TreeChildrenNodes.GatewayRule`)_
    * `TreeChildrenExhaustiveGet`: Lists the exhaustive search instance nodes of an Entity Analysis Model as tree
      children, ordered by Id. _(permissions from `TreeChildrenNodes.Exhaustive`)_
    * `TreeChildrenReprocessingGet`: Lists the reprocessing rule nodes of an Entity Analysis Model as tree children. _(
      permissions from `TreeChildrenNodes.Reprocessing`)_
    * `TreeChildrenAdaptationGet`: Lists the HTTP adaptation nodes of an Entity Analysis Model as tree children, ordered
      by Id. _(permissions from `TreeChildrenNodes.Adaptation`)_
    * `TreeChildrenCaseWorkflowGet`: Lists the case workflow nodes of an Entity Analysis Model as tree children, ordered
      by Id. _(permissions from `TreeChildrenNodes.CaseWorkflow`)_
    * `TreeChildrenAbstractionCalculationGet`: Lists the abstraction calculation nodes of an Entity Analysis Model as
      tree children. _(permissions from `TreeChildrenNodes.AbstractionCalculation`)_
    * `TreeChildrenAbstractionRuleGet`: Lists the abstraction rule nodes of an Entity Analysis Model as tree children.
      _(permissions from `TreeChildrenNodes.AbstractionRule`)_
    * `EntityAnalysisModelList`: Lists Models for the caller's tenant, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Tree Children Inspector 3 (`tree-children-inspector-3`)

- **Hierarchy Placement:** Level 4, child of Navigation Supervisor
- **Semantic Persona:** Owns the tree children slice end to end, which is small enough that reads and writes stay with
  one agent.
- **Semantic Routing Keywords:** tree, children, inspector, 3
- **Toolbox:**
    * `TreeChildrenActivationRuleGet`: Lists the activation rule nodes of an Entity Analysis Model as tree children,
      ordered by priority. _(permissions from `TreeChildrenNodes.ActivationRule`)_
    * `TreeChildrenTTLCounterGet`: Lists the TTL counter nodes of an Entity Analysis Model as tree children, ordered by
      Id. _(permissions from `TreeChildrenNodes.TtlCounter`)_
    * `TreeChildrenInlineScriptGet`: Lists the inline script nodes of an Entity Analysis Model as tree children, ordered
      by Id. _(permissions from `TreeChildrenNodes.InlineScript`)_
    * `TreeChildrenSanctionsGet`: Lists the sanction nodes of an Entity Analysis Model as tree children, ordered by Id.
      _(permissions from `TreeChildrenNodes.Sanctions`)_
    * `TreeChildrenListGet`: Lists the list nodes of an Entity Analysis Model, addressed by model Guid, as tree
      children. _(permissions from `TreeChildrenNodes.List`)_
    * `TreeChildrenDictionaryGet`: Lists the dictionary nodes of an Entity Analysis Model, addressed by model Guid, as
      tree children. _(permissions from `TreeChildrenNodes.Dictionary`)_
    * `TreeChildrenCaseWorkflowXPathGet`: Lists the xpath nodes of a Case Workflow as tree children. _(permissions from
      `TreeChildrenNodes.CaseWorkflowXPath`)_
    * `EntityAnalysisModelList`: Lists Models for the caller's tenant, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelService.RequiredPermissions`)_
    * `CaseWorkflowList`: Lists Case Workflows visible to the caller's tenant, keyset-paged and capped. _(permissions
      from `CaseWorkflowService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Tree Children Inspector 4 (`tree-children-inspector-4`)

- **Hierarchy Placement:** Level 4, child of Navigation Supervisor
- **Semantic Persona:** Owns the tree children slice end to end, which is small enough that reads and writes stay with
  one agent.
- **Semantic Routing Keywords:** tree, children, inspector, 4
- **Toolbox:**
    * `TreeChildrenCaseWorkflowFormGet`: Lists the form nodes of a Case Workflow as tree children. _(permissions from
      `TreeChildrenNodes.CaseWorkflowForm`)_
    * `TreeChildrenCaseWorkflowActionGet`: Lists the action nodes of a Case Workflow as tree children. _(permissions
      from `TreeChildrenNodes.CaseWorkflowAction`)_
    * `TreeChildrenCaseWorkflowMacroGet`: Lists the macro nodes of a Case Workflow as tree children. _(permissions from
      `TreeChildrenNodes.CaseWorkflowMacro`)_
    * `TreeChildrenCaseWorkflowFilterGet`: Lists the filter nodes of a Case Workflow as tree children. _(permissions
      from `TreeChildrenNodes.CaseWorkflowFilter`)_
    * `TreeChildrenCaseWorkflowDisplayGet`: Lists the display nodes of a Case Workflow as tree children. _(permissions
      from `TreeChildrenNodes.CaseWorkflowDisplay`)_
    * `TreeChildrenCaseWorkflowStatusGet`: Lists the status nodes of a Case Workflow as tree children. _(permissions
      from `TreeChildrenNodes.CaseWorkflowStatus`)_
    * `CaseWorkflowList`: Lists Case Workflows visible to the caller's tenant, keyset-paged and capped. _(permissions
      from `CaseWorkflowService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Overrides Supervisor

- **Hierarchy Placement:** Level 3, child of Model Supporting Structures
- **Semantic Persona:** Routes within the overrides slice of model supporting structures. Holds no tools; it exists so
  the domain above it chooses between a handful of coherent specialists rather than dozens of leaves.
- **Semantic Routing Keywords:** overrides, entity, analysis, model, override, query
- **Toolbox:** none — routes to 4 leaf agents covering 15 tools
- **Downstream Dependencies:** `entity-analysis-model-override-inspector`, `entity-analysis-model-override-test-bench`,
  `entity-analysis-model-override-author`, `entity-analysis-model-override-query`

#### Entity Analysis Model Override Inspector (`entity-analysis-model-override-inspector`)

- **Hierarchy Placement:** Level 4, child of Overrides Supervisor
- **Semantic Persona:** Owns the entity analysis model override slice and reads only; it never changes anything and is
  the safe default for any question about current state.
- **Semantic Routing Keywords:** entity, analysis, model, override, inspector
- **Toolbox:**
    * `EntityAnalysisModelOverrideList`: Lists Overrides for the caller's tenant, keyset-paged and capped. _(permissions
      from `EntityAnalysisModelOverrideService.RequiredPermissions`)_
    * `EntityAnalysisModelOverrideFilterFields`: Lists the fields a query builder JSON filter over Overrides may use. _(
      permissions from `EntityAnalysisModelOverrideService.RequiredPermissions`)_
    * `EntityAnalysisModelOverrideFilter`: Returns the Overrides matching query builder JSON, keyset-paged and capped.
      _(permissions from `EntityAnalysisModelOverrideService.RequiredPermissions`)_
    * `EntityAnalysisModelOverrideCount`: Counts the Overrides matching query builder JSON, optionally grouped by a
      field. _(permissions from `EntityAnalysisModelOverrideService.RequiredPermissions`)_
    * `EntityAnalysisModelOverrideGet`: Returns one Override by id, scoped to the caller's tenant. _(permissions from
      `EntityAnalysisModelOverrideService.RequiredPermissions`)_
    * `EntityAnalysisModelOverrideGetByEntityAnalysisModelId`: Lists Overrides belonging to a given Model, scoped to the
      caller's tenant. _(permissions from `EntityAnalysisModelOverrideService.RequiredPermissions`)_
    * `EntityAnalysisModelOverrideListVersions`: Lists the saved versions of one Override, newest first and capped at
      the newest 200. _(permissions from `EntityAnalysisModelOverrideVersionHistoryService.RequiredPermissions`)_
    * `EntityAnalysisModelList`: Lists Models for the caller's tenant, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Entity Analysis Model Override Test Bench (`entity-analysis-model-override-test-bench`)

- **Hierarchy Placement:** Level 4, child of Overrides Supervisor
- **Semantic Persona:** Owns the entity analysis model override slice and runs the side-effect-free rehearsals:
  validation, rule parsing and trial execution, so a change can be proven before it is made.
- **Semantic Routing Keywords:** entity, analysis, model, override, test, bench
- **Toolbox:**
    * `EntityAnalysisModelOverrideValidate`: Validates a Override without saving it and returns every failure. _(
      permissions from `EntityAnalysisModelOverrideService.RequiredPermissions`)_
    * `EntityAnalysisModelList`: Lists Models for the caller's tenant, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelService.RequiredPermissions`)_
    * `EntityAnalysisModelRequestXPathGetByOverrideKey`: Lists Request XPaths flagged for Override, scoped to the
      caller's tenant. _(permissions from `EntityAnalysisModelRequestXPathService.OverridePermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Entity Analysis Model Override Author (`entity-analysis-model-override-author`)

- **Hierarchy Placement:** Level 4, child of Overrides Supervisor
- **Semantic Persona:** Owns the entity analysis model override slice and is the only agent that mutates this slice;
  every call needs explicit confirmation and, where the slice is preservation-managed, a pre-change snapshot.
- **Semantic Routing Keywords:** entity, analysis, model, override, author
- **Toolbox:**
    * `EntityAnalysisModelOverrideList`: Lists Overrides for the caller's tenant, keyset-paged and capped. _(permissions
      from `EntityAnalysisModelOverrideService.RequiredPermissions`)_
    * `EntityAnalysisModelOverrideFilterFields`: Lists the fields a query builder JSON filter over Overrides may use. _(
      permissions from `EntityAnalysisModelOverrideService.RequiredPermissions`)_
    * `EntityAnalysisModelOverrideFilter`: Returns the Overrides matching query builder JSON, keyset-paged and capped.
      _(permissions from `EntityAnalysisModelOverrideService.RequiredPermissions`)_
    * `EntityAnalysisModelOverrideCount`: Counts the Overrides matching query builder JSON, optionally grouped by a
      field. _(permissions from `EntityAnalysisModelOverrideService.RequiredPermissions`)_
    * `EntityAnalysisModelOverrideGet`: Returns one Override by id, scoped to the caller's tenant. _(permissions from
      `EntityAnalysisModelOverrideService.RequiredPermissions`)_
    * `EntityAnalysisModelOverrideGetByEntityAnalysisModelId`: Lists Overrides belonging to a given Model, scoped to the
      caller's tenant. _(permissions from `EntityAnalysisModelOverrideService.RequiredPermissions`)_
    * `EntityAnalysisModelOverrideValidate`: Validates a Override without saving it and returns every failure. _(
      permissions from `EntityAnalysisModelOverrideService.RequiredPermissions`)_
    * `EntityAnalysisModelOverrideCreate`: Registers a Override against a Model in the caller's tenant; calling twice
      creates two. **Write — confirmation required** _(permissions from
      `EntityAnalysisModelOverrideService.RequiredPermissions`)_
    * `EntityAnalysisModelOverrideUpdate`: Toggles a Override on or off by row existence; NOT idempotent -- repeat calls
      flip state. **Write — confirmation required** _(permissions from
      `EntityAnalysisModelOverrideService.RequiredPermissions`)_
    * `EntityAnalysisModelOverrideUpdateDeleteExpiryDate`: Updates the Delete Expiry Date of an existing active Override
      in the caller's tenant. **Write — confirmation required** _(permissions from
      `EntityAnalysisModelOverrideService.RequiredPermissions`)_
    * `EntityAnalysisModelOverrideDelete`: Soft-deletes a Override in the caller's tenant by id. **Write — confirmation
      required** _(permissions from `EntityAnalysisModelOverrideService.RequiredPermissions`)_
    * `EntityAnalysisModelOverrideResubmit`: Resubmits a rejected override for approval again, unchanged, opening
      a fresh approval cycle without requiring an edit. **Write — confirmation required** _(permissions from
      `EntityAnalysisModelOverrideService.RequiredPermissions`)_
    * `EntityAnalysisModelOverrideRetract`: Retracts a rejected override, restoring it to its last approved
      version (including bringing it back, if the rejected change was a removal) without opening a new approval cycle.
      **Write — confirmation required** _(permissions from `EntityAnalysisModelOverrideService.RequiredPermissions`)_
    * `EntityAnalysisModelList`: Lists Models for the caller's tenant, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelService.RequiredPermissions`)_
    * `EntityAnalysisModelRequestXPathGetByOverrideKey`: Lists Request XPaths flagged for Override, scoped to the
      caller's tenant. _(permissions from `EntityAnalysisModelRequestXPathService.OverridePermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Entity Analysis Model Override Query (`entity-analysis-model-override-query`)

- **Hierarchy Placement:** Level 4, child of Overrides Supervisor
- **Semantic Persona:** Owns the entity analysis model override query slice end to end, which is small enough that reads
  and writes stay with one agent.
- **Semantic Routing Keywords:** entity, analysis, model, override, query
- **Toolbox:**
    * `EntityAnalysisModelOverrideQueryGet`: Lists tenant models supporting override on a key, flagging active overrides
      for a key value. _(permissions from `EntityAnalysisModelOverrideQueryService.RequiredPermissions`)_
    * `EntityAnalysisModelOverrideQueryGetKeys`: Lists the override keys available for a Model in the caller's tenant.
      _(permissions from `EntityAnalysisModelOverrideQueryService.RequiredPermissions`)_
    * `EntityAnalysisModelOverrideQueryGetValues`: Lists the values held against an override key for a Model in the
      caller's tenant. _(permissions from `EntityAnalysisModelOverrideQueryService.RequiredPermissions`)_
    * `EntityAnalysisModelList`: Lists Models for the caller's tenant, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Reprocessing Supervisor

- **Hierarchy Placement:** Level 3, child of Model Supporting Structures
- **Semantic Persona:** Routes within the reprocessing slice of model supporting structures. Holds no tools; it exists
  so the domain above it chooses between a handful of coherent specialists rather than dozens of leaves.
- **Semantic Routing Keywords:** reprocessing, entity, analysis, model, rule, instance
- **Toolbox:** none — routes to 6 leaf agents covering 23 tools
- **Downstream Dependencies:** `entity-analysis-model-reprocessing-rule-inspector`,
  `entity-analysis-model-reprocessing-rule-test-bench`, `entity-analysis-model-reprocessing-rule-author`,
  `entity-analysis-model-reprocessing-rule-instance-inspector`,
  `entity-analysis-model-reprocessing-rule-instance-test-bench`,
  `entity-analysis-model-reprocessing-rule-instance-author`
- **Cross-Domain Reach:** `completions`, `model-invocation-context-and-dependencies`

#### Entity Analysis Model Reprocessing Rule Inspector (`entity-analysis-model-reprocessing-rule-inspector`)

- **Hierarchy Placement:** Level 4, child of Reprocessing Supervisor
- **Semantic Persona:** Owns the entity analysis model reprocessing rule slice and reads only; it never changes anything
  and is the safe default for any question about current state.
- **Semantic Routing Keywords:** entity, analysis, model, reprocessing, rule, inspector
- **Toolbox:**
    * `EntityAnalysisModelReprocessingRuleList`: Lists Reprocessing Rules for the caller's tenant, keyset-paged and
      capped. _(permissions from `EntityAnalysisModelReprocessingRuleService.RequiredPermissions`)_
    * `EntityAnalysisModelReprocessingRuleFilterFields`: Lists the fields a query builder JSON filter over Reprocessing
      Rules may use. _(permissions from `EntityAnalysisModelReprocessingRuleService.RequiredPermissions`)_
    * `EntityAnalysisModelReprocessingRuleFilter`: Returns the Reprocessing Rules matching query builder JSON,
      keyset-paged and capped. _(permissions from `EntityAnalysisModelReprocessingRuleService.RequiredPermissions`)_
    * `EntityAnalysisModelReprocessingRuleCount`: Counts the Reprocessing Rules matching query builder JSON, optionally
      grouped by a field. _(permissions from `EntityAnalysisModelReprocessingRuleService.RequiredPermissions`)_
    * `EntityAnalysisModelReprocessingRuleGet`: Returns one Reprocessing Rule by id, scoped to the caller's tenant. _(
      permissions from `EntityAnalysisModelReprocessingRuleService.RequiredPermissions`)_
    * `EntityAnalysisModelReprocessingRuleGetByEntityAnalysisModelId`: Lists Reprocessing Rules belonging to a given
      Model, scoped to the caller's tenant. _(permissions from
      `EntityAnalysisModelReprocessingRuleService.RequiredPermissions`)_
    * `EntityAnalysisModelList`: Lists Models for the caller's tenant, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Entity Analysis Model Reprocessing Rule Test Bench (`entity-analysis-model-reprocessing-rule-test-bench`)

- **Hierarchy Placement:** Level 4, child of Reprocessing Supervisor
- **Semantic Persona:** Owns the entity analysis model reprocessing rule slice and runs the side-effect-free rehearsals:
  validation, rule parsing and trial execution, so a change can be proven before it is made.
- **Semantic Routing Keywords:** entity, analysis, model, reprocessing, rule, test, bench
- **Toolbox:**
    * `EntityAnalysisModelReprocessingRuleValidate`: Validates a Reprocessing Rule without saving it and returns every
      failure. _(permissions from `EntityAnalysisModelReprocessingRuleService.EditPermissions`)_
    * `EntityAnalysisModelReprocessingRuleParseRule`: Parses and compiles a Reprocessing Rule's rule text as the engine
      would and returns each located error. _(permissions from
      `EntityAnalysisModelReprocessingRuleService.EditPermissions`)_
    * `EntityAnalysisModelReprocessingRuleExecute`: Runs a Reprocessing Rule against an invocation context as the engine
      would and returns the result. _(permissions from
      `EntityAnalysisModelReprocessingRuleService.EditPermissions`)_
    * `EntityAnalysisModelReprocessingRuleBuildRuleFromBuilderJson`: Runs query builder JSON into a Reprocessing Rule's
      rule text as the browser builder would, and parses it. _(permissions from
      `EntityAnalysisModelReprocessingRuleService.EditPermissions`)_
    * `EntityAnalysisModelList`: Lists Models for the caller's tenant, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelService.RequiredPermissions`)_
    * `EntityAnalysisModelReprocessingRuleList`: Lists Reprocessing Rules for the caller's tenant, keyset-paged and
      capped. _(permissions from `EntityAnalysisModelReprocessingRuleService.RequiredPermissions`)_
    * `EntityAnalysisModelInvocationContextBlank`: Returns a blank rule-evaluation context for a model, with every name
      a rule can use and its defaults. _(permissions from
      `EntityAnalysisModelInvocationContextService.AuthoringPermissions`)_
    * `EntityAnalysisModelInvocationContextFromArchive`: Builds a rule-evaluation context from an archived transaction,
      with every value as it was. _(permissions from `EntityAnalysisModelInvocationContextService.ArchivePermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Entity Analysis Model Reprocessing Rule Author (`entity-analysis-model-reprocessing-rule-author`)

- **Hierarchy Placement:** Level 4, child of Reprocessing Supervisor
- **Semantic Persona:** Owns the entity analysis model reprocessing rule slice and is the only agent that mutates this
  slice; every call needs explicit confirmation and, where the slice is preservation-managed, a pre-change snapshot.
- **Semantic Routing Keywords:** entity, analysis, model, reprocessing, rule, author
- **Toolbox:**
    * `EntityAnalysisModelReprocessingRuleList`: Lists Reprocessing Rules for the caller's tenant, keyset-paged and
      capped. _(permissions from `EntityAnalysisModelReprocessingRuleService.RequiredPermissions`)_
    * `EntityAnalysisModelReprocessingRuleFilterFields`: Lists the fields a query builder JSON filter over Reprocessing
      Rules may use. _(permissions from `EntityAnalysisModelReprocessingRuleService.RequiredPermissions`)_
    * `EntityAnalysisModelReprocessingRuleFilter`: Returns the Reprocessing Rules matching query builder JSON,
      keyset-paged and capped. _(permissions from `EntityAnalysisModelReprocessingRuleService.RequiredPermissions`)_
    * `EntityAnalysisModelReprocessingRuleCount`: Counts the Reprocessing Rules matching query builder JSON, optionally
      grouped by a field. _(permissions from `EntityAnalysisModelReprocessingRuleService.RequiredPermissions`)_
    * `EntityAnalysisModelReprocessingRuleGet`: Returns one Reprocessing Rule by id, scoped to the caller's tenant. _(
      permissions from `EntityAnalysisModelReprocessingRuleService.RequiredPermissions`)_
    * `EntityAnalysisModelReprocessingRuleGetByEntityAnalysisModelId`: Lists Reprocessing Rules belonging to a given
      Model, scoped to the caller's tenant. _(permissions from
      `EntityAnalysisModelReprocessingRuleService.RequiredPermissions`)_
    * `EntityAnalysisModelReprocessingRuleValidate`: Validates a Reprocessing Rule without saving it and returns every
      failure. _(permissions from `EntityAnalysisModelReprocessingRuleService.EditPermissions`)_
    * `EntityAnalysisModelReprocessingRuleParseRule`: Parses and compiles a Reprocessing Rule's rule text as the engine
      would and returns each located error. _(permissions from
      `EntityAnalysisModelReprocessingRuleService.EditPermissions`)_
    * `EntityAnalysisModelReprocessingRuleExecute`: Runs a Reprocessing Rule against an invocation context as the engine
      would and returns the result. _(permissions from
      `EntityAnalysisModelReprocessingRuleService.EditPermissions`)_
    * `EntityAnalysisModelReprocessingRuleBuildRuleFromBuilderJson`: Runs query builder JSON into a Reprocessing Rule's
      rule text as the browser builder would, and parses it. _(permissions from
      `EntityAnalysisModelReprocessingRuleService.EditPermissions`)_
    * `EntityAnalysisModelReprocessingRuleCreate`: Registers a Reprocessing Rule under a Model in the caller's tenant;
      calling twice creates two. **Write — confirmation required** _(permissions from
      `EntityAnalysisModelReprocessingRuleService.EditPermissions`)_
    * `EntityAnalysisModelReprocessingRuleUpdate`: Supersedes a Reprocessing Rule in the caller's tenant by id,
      assigning it a new id, and cancels its unfinished runs. **Write — confirmation required** _(permissions from
      `EntityAnalysisModelReprocessingRuleService.EditPermissions`)_
    * `EntityAnalysisModelReprocessingRuleDelete`: Soft-deletes a Reprocessing Rule in the caller's tenant by id and
      cancels its unfinished runs. **Write — confirmation required** _(permissions from
      `EntityAnalysisModelReprocessingRuleService.EditPermissions`)_
    * `EntityAnalysisModelList`: Lists Models for the caller's tenant, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelService.RequiredPermissions`)_
    * `EntityAnalysisModelInvocationContextBlank`: Returns a blank rule-evaluation context for a model, with every name
      a rule can use and its defaults. _(permissions from
      `EntityAnalysisModelInvocationContextService.AuthoringPermissions`)_
    * `EntityAnalysisModelInvocationContextFromArchive`: Builds a rule-evaluation context from an archived transaction,
      with every value as it was. _(permissions from `EntityAnalysisModelInvocationContextService.ArchivePermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Entity Analysis Model Reprocessing Rule Instance Inspector (`entity-analysis-model-reprocessing-rule-instance-inspector`)

- **Hierarchy Placement:** Level 4, child of Reprocessing Supervisor
- **Semantic Persona:** Owns the entity analysis model reprocessing rule instance slice and reads only; it never changes
  anything and is the safe default for any question about current state.
- **Semantic Routing Keywords:** entity, analysis, model, reprocessing, rule, instance, inspector
- **Toolbox:**
    * `EntityAnalysisModelReprocessingRuleInstanceList`: Lists Reprocessing Rule instances for the caller's tenant,
      keyset-paged and capped. _(permissions from
      `EntityAnalysisModelReprocessingRuleInstanceService.RequiredPermissions`)_
    * `EntityAnalysisModelReprocessingRuleInstanceFilterFields`: Lists the fields a query builder JSON filter over
      Reprocessing Rule Instances may use. _(permissions from
      `EntityAnalysisModelReprocessingRuleInstanceService.RequiredPermissions`)_
    * `EntityAnalysisModelReprocessingRuleInstanceFilter`: Returns the Reprocessing Rule Instances matching query
      builder JSON, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelReprocessingRuleInstanceService.RequiredPermissions`)_
    * `EntityAnalysisModelReprocessingRuleInstanceCount`: Counts the Reprocessing Rule Instances matching query builder
      JSON, optionally grouped by a field. _(permissions from
      `EntityAnalysisModelReprocessingRuleInstanceService.RequiredPermissions`)_
    * `EntityAnalysisModelReprocessingRuleInstanceGet`: Returns one Reprocessing Rule instance by id, scoped to the
      caller's tenant. _(permissions from `EntityAnalysisModelReprocessingRuleInstanceService.RequiredPermissions`)_
    * `EntityAnalysisModelReprocessingRuleInstanceGetByEntityAnalysisModelReprocessingId`: Lists Reprocessing Rule
      instances belonging to a given Reprocessing Rule, scoped to the caller's tenant. _(permissions from
      `EntityAnalysisModelReprocessingRuleInstanceService.RequiredPermissions`)_
    * `EntityAnalysisModelReprocessingRuleList`: Lists Reprocessing Rules for the caller's tenant, keyset-paged and
      capped. _(permissions from `EntityAnalysisModelReprocessingRuleService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Entity Analysis Model Reprocessing Rule Instance Test Bench (`entity-analysis-model-reprocessing-rule-instance-test-bench`)

- **Hierarchy Placement:** Level 4, child of Reprocessing Supervisor
- **Semantic Persona:** Owns the entity analysis model reprocessing rule instance slice and runs the side-effect-free
  rehearsals: validation, rule parsing and trial execution, so a change can be proven before it is made.
- **Semantic Routing Keywords:** entity, analysis, model, reprocessing, rule, instance, test, bench
- **Toolbox:**
    * `EntityAnalysisModelReprocessingRuleInstanceValidate`: Validates a Reprocessing Rule Instance without saving it
      and returns every failure. _(permissions from
      `EntityAnalysisModelReprocessingRuleInstanceService.TriggerPermissions`)_
    * `EntityAnalysisModelReprocessingRuleList`: Lists Reprocessing Rules for the caller's tenant, keyset-paged and
      capped. _(permissions from `EntityAnalysisModelReprocessingRuleService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Entity Analysis Model Reprocessing Rule Instance Author (`entity-analysis-model-reprocessing-rule-instance-author`)

- **Hierarchy Placement:** Level 4, child of Reprocessing Supervisor
- **Semantic Persona:** Owns the entity analysis model reprocessing rule instance slice and is the only agent that
  mutates this slice; every call needs explicit confirmation and, where the slice is preservation-managed, a pre-change
  snapshot.
- **Semantic Routing Keywords:** entity, analysis, model, reprocessing, rule, instance, author
- **Toolbox:**
    * `EntityAnalysisModelReprocessingRuleInstanceList`: Lists Reprocessing Rule instances for the caller's tenant,
      keyset-paged and capped. _(permissions from
      `EntityAnalysisModelReprocessingRuleInstanceService.RequiredPermissions`)_
    * `EntityAnalysisModelReprocessingRuleInstanceFilterFields`: Lists the fields a query builder JSON filter over
      Reprocessing Rule Instances may use. _(permissions from
      `EntityAnalysisModelReprocessingRuleInstanceService.RequiredPermissions`)_
    * `EntityAnalysisModelReprocessingRuleInstanceFilter`: Returns the Reprocessing Rule Instances matching query
      builder JSON, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelReprocessingRuleInstanceService.RequiredPermissions`)_
    * `EntityAnalysisModelReprocessingRuleInstanceCount`: Counts the Reprocessing Rule Instances matching query builder
      JSON, optionally grouped by a field. _(permissions from
      `EntityAnalysisModelReprocessingRuleInstanceService.RequiredPermissions`)_
    * `EntityAnalysisModelReprocessingRuleInstanceGet`: Returns one Reprocessing Rule instance by id, scoped to the
      caller's tenant. _(permissions from `EntityAnalysisModelReprocessingRuleInstanceService.RequiredPermissions`)_
    * `EntityAnalysisModelReprocessingRuleInstanceGetByEntityAnalysisModelReprocessingId`: Lists Reprocessing Rule
      instances belonging to a given Reprocessing Rule, scoped to the caller's tenant. _(permissions from
      `EntityAnalysisModelReprocessingRuleInstanceService.RequiredPermissions`)_
    * `EntityAnalysisModelReprocessingRuleInstanceValidate`: Validates a Reprocessing Rule Instance without saving it
      and returns every failure. _(permissions from
      `EntityAnalysisModelReprocessingRuleInstanceService.TriggerPermissions`)_
    * `EntityAnalysisModelReprocessingRuleInstanceCreate`: Requests a reprocessing run of a Reprocessing Rule, which
      rewrites the archive records it matches; refused while any run on the same Model is unfinished or the rule or
      Model
      is inactive; waits while the platform is held. **Write — confirmation required** _(permissions from
      `EntityAnalysisModelReprocessingRuleInstanceService.TriggerPermissions`)_
    * `EntityAnalysisModelReprocessingRuleInstanceInsertByExistingUpdateUncompleted`: Requests a reprocessing run of a
      Reprocessing Rule, which rewrites the archive records it matches; refused while any run on the same Model is
      unfinished or the rule or Model is inactive; waits while the platform is held. **Write — confirmation required**
      _(permissions from `EntityAnalysisModelReprocessingRuleInstanceService.TriggerPermissions`)_
    * `EntityAnalysisModelReprocessingRuleInstanceDelete`: Stops and soft-deletes a reprocessing run by id; records
      already rewritten stay rewritten. **Write — confirmation required** _(permissions from
      `EntityAnalysisModelReprocessingRuleInstanceService.StopPermissions`)_
    * `EntityAnalysisModelReprocessingRuleList`: Lists Reprocessing Rules for the caller's tenant, keyset-paged and
      capped. _(permissions from `EntityAnalysisModelReprocessingRuleService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

---

## Platform Reliability (`platform-ops`)

#### Platform Reliability

- **Hierarchy Placement:** Level 2, child of Jooby
- **Semantic Persona:** Reads the operational health of the platform: Postgres, Redis, etcd and Patroni, Docker and the
  overlay network, OpenTelemetry, logs and engine throughput counters of the transaction detection engine. Almost
  entirely landlord-only and almost entirely read-only. It does not answer about the BPMN process engine, whose
  processes, instances and tasks route to `case-workflow-admin`.
- **Semantic Routing Keywords:** postgres, redis, etcd, patroni, docker, haproxy, overlay network, telemetry, OTLP, log,
  queue balance, latency, throughput, replication lag, WAF
- **Toolbox:** none — routes to 2 supervisors and 7 leaf agents covering 75 tools
- **Downstream Dependencies:** `first-responder`, `platform-ops.engine-health`, `platform-ops.telemetry`,
  `application-and-container-logs`,
  `containers-load-balancer-and-overlay-network`, `etcd-and-patroni-cluster-state`, `postgres-observability`,
  `resp-observability`, `resp-high-availability`

#### Engine Health Supervisor

- **Hierarchy Placement:** Level 3, child of Platform Reliability
- **Semantic Persona:** Routes within the engine health slice of platform reliability. Holds no tools; it exists so the
  domain above it chooses between a handful of coherent specialists rather than dozens of leaves.
- **Semantic Routing Keywords:** engine health, entity, analysis, model, synchronisation, schedule, capture, queue,
  health, asynchronous, balance, processing, counter, response, time, pipeline, stage, performance, node, status,
  entries, task, http, invoke, warning
- **Toolbox:** none — routes to 4 leaf agents covering 21 tools
- **Downstream Dependencies:** `entity-analysis-model-synchronisation-schedule`, `engine-queue-and-throughput-counters`,
  `invoke-path-performance-and-warnings`, `inbound-queue-admin`

#### Entity Analysis Model Synchronisation Schedule (`entity-analysis-model-synchronisation-schedule`)

- **Hierarchy Placement:** Level 4, child of Engine Health Supervisor
- **Semantic Persona:** Owns the entity analysis model synchronisation schedule slice end to end, which is small enough
  that reads and writes stay with one agent. It holds 1 mutating tool, so a confirmation is required before any of them
  runs.
- **Semantic Routing Keywords:** entity, analysis, model, synchronisation, schedule
- **Toolbox:**
    * `EntityAnalysisModelSynchronisationScheduleGetCurrent`: Returns the most recently scheduled model-synchronisation
      row for the caller's tenant. _(permissions from
      `EntityAnalysisModelSynchronisationScheduleService.RequiredPermissions`)_
    * `EntityAnalysisModelSynchronisationScheduleList`: Lists scheduled model-synchronisation rows for the caller's
      tenant, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelSynchronisationScheduleService.RequiredPermissions`)_
    * `EntityAnalysisModelSynchronisationScheduleFilterFields`: Lists the fields a query builder JSON filter over
      Synchronisation Schedules may use. _(permissions from
      `EntityAnalysisModelSynchronisationScheduleService.RequiredPermissions`)_
    * `EntityAnalysisModelSynchronisationScheduleFilter`: Returns the Synchronisation Schedules matching query builder
      JSON, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelSynchronisationScheduleService.RequiredPermissions`)_
    * `EntityAnalysisModelSynchronisationScheduleCount`: Counts the Synchronisation Schedules matching query builder
      JSON, optionally grouped by a field. _(permissions from
      `EntityAnalysisModelSynchronisationScheduleService.RequiredPermissions`)_
    * `EntityAnalysisModelSynchronisationScheduleCreate`: Schedules model synchronisation across the cluster; calling
      twice creates two rows. **Write — confirmation required** _(permissions from
      `EntityAnalysisModelSynchronisationScheduleService.RequiredPermissions`)_
    * `EntityAnalysisModelSynchronisationScheduleValidate`: Validates a Synchronisation Schedule without saving it and
      returns every failure. _(permissions from
      `EntityAnalysisModelSynchronisationScheduleService.RequiredPermissions`)_
    * `EntityAnalysisModelList`: Lists Models for the caller's tenant, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelService.RequiredPermissions`)_
    * `EntityAnalysisModelSynchronisationNodeStatusEntriesGet`: Lists the tenant's model-synchronisation node statuses
      seen in the last hour, with pending and availability flags. _(permissions from
      `EntityAnalysisModelSynchronisationNodeStatusEntriesService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Engine Queue and Throughput Counters (`engine-queue-and-throughput-counters`)

- **Hierarchy Placement:** Level 4, child of Engine Health Supervisor
- **Semantic Persona:** Owns the engine queue and throughput counters slice end to end, which is small enough that reads
  and writes stay with one agent.
- **Semantic Routing Keywords:** capture, queue, health, entity, analysis, asynchronous, balance, model, processing,
  counter, response, time, pipeline, stage, performance, synchronisation, node, status, entries
- **Toolbox:**
    * `BackgroundJobPerformanceCounterList`: Lists per-minute background job performance rows -- one row per registered
      background job per node per minute, written even when the job did nothing so a dead or stuck job is visible
      instead of… _(permissions from `BackgroundJobPerformanceCounterService.RequiredPermissions`)_
    * `DynamicSqlPerformanceCounterList`: Lists per-minute dynamic SQL performance rows -- one row per consumer
      (AskJooby, DashboardCard, CaseForm, FormValidator and so on) per node per minute, written only when the consumer
      ran a statement… _(permissions from `DynamicSqlPerformanceCounterService.RequiredPermissions`)_
    * `CaptureQueueHealthList`: Lists per-cycle depth and dropped-count snapshots for every bounded in-memory capture
      queue in the observability suite (ModelInvokeWarning, CaseCreationWarning, ArchiverWarning, RespSentinelEvent,
      RespConnectionEvent, OpenTelemetryMetric)… _(permissions from `CaptureQueueHealthService.RequiredPermissions`)_
    * `EntityAnalysisAsynchronousQueueBalanceList`: Lists platform-wide asynchronous processing queue balance rows, most
      recent first, capped at 100000, with optional date-range filters. _(permissions from
      `EntityAnalysisAsynchronousQueueBalanceService.RequiredPermissions`)_
    * `EntityAnalysisModelAsynchronousQueueBalanceList`: Lists per-Model asynchronous processing queue balance rows,
      most recent first, capped at 100000, with optional date-range and Model-name substring filters. _(permissions from
      `EntityAnalysisModelAsynchronousQueueBalanceService.RequiredPermissions`)_
    * `EntityAnalysisModelProcessingCounterList`: Lists per-Model processing counter rows, most recent first, capped at
      100000, with optional date-range and Model-name substring filters. _(permissions from
      `EntityAnalysisModelProcessingCounterService.RequiredPermissions`)_
    * `EntityAnalysisModelResponseTimePipelineCounterList`: Lists per-minute Response Time Pipeline Counter rows for a
      Model, most recent first, capped at 100000, with optional date-range and substring search (StageName) filters,
      scoped to the caller's tenant. _(permissions from
      `EntityAnalysisModelResponseTimePipelineCounterService.RequiredPermissions`)_
    * `EntityAnalysisModelStagePerformanceCounterList`: Lists per-minute Stage Performance Counter rows for a Model,
      most recent first, capped at 100000, with optional date-range and substring search (StageName) filters, scoped to
      the caller's tenant. _(permissions from `EntityAnalysisModelStagePerformanceCounterService.RequiredPermissions`)_
    * `EntityAnalysisModelSynchronisationNodeStatusEntriesGet`: Lists the tenant's model-synchronisation node statuses
      seen in the last hour, with pending and availability flags. _(permissions from
      `EntityAnalysisModelSynchronisationNodeStatusEntriesService.RequiredPermissions`)_
    * `BackgroundQueuePerformanceCounterList`: Lists per-minute background queue rows -- one row per registered
      in-memory queue, buffer, backlog or gauge per node per minute, written even when the queue was empty so a growing
      or… _(permissions from `BackgroundQueuePerformanceCounterService.RequiredPermissions`)_
    * `CacheTtlCounterEntryRemovalBatchList`: Lists TTL counter entry removal batches -- each row is one pass of the TTL
      counter administration that removed expired hash-set entries of a TTL counter from the cache -- most recent
      first,… _(permissions from `CacheTtlCounterEntryRemovalBatchService.RequiredPermissions`)_
    * `LocalCacheInstanceKeyList`: Lists per-key local (in-process) cache counters -- one row per cache key per node per
      flush with the requests and misses the node's local cache saw for that key, the time spent unpacking… _(
      permissions from `LocalCacheInstanceKeyService.RequiredPermissions`)_
    * `LocalCacheInstanceLruList`: Lists local (in-process) cache LRU counters -- one row per node per flush with the
      size and entry count of the node's local cache and the reads, adds, removals, least-recently-used… _(permissions
      from `LocalCacheInstanceLruService.RequiredPermissions`)_
    * `HashCacheAssemblyInstanceJournalList`: Lists hash cache assembly journal rows -- one row per node per observation
      of how many compiled hash-cache assemblies (script hashes) the node holds and how many bytes they occupy -- most
      recent first. _(permissions from `HashCacheAssemblyInstanceJournalService.RequiredPermissions`)_
    * `VisualisationRegistryDatasourceExecutionLogList`: Lists dashboard datasource executions -- one row per execution
      of a dashboard datasource or card query -- most recent first, with the datasource, the dashboard, the user, the
      outcome… _(permissions from `VisualisationRegistryDatasourceExecutionLogService.RequiredPermissions`)_
    * `EntityAnalysisModelList`: Lists Models for the caller's tenant, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelService.RequiredPermissions`)_
    * `EntityAnalysisModelTtlCounterList`: Lists TTL Counters for the caller's tenant, keyset-paged and capped. _(
      permissions from `EntityAnalysisModelTtlCounterService.ListPermissions`)_
    * `VisualisationRegistryDatasourceList`: Lists Datasources for the caller's tenant, keyset-paged and capped. _(
      permissions from `VisualisationRegistryDatasourceService.ListPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Invoke Path Performance and Warnings (`invoke-path-performance-and-warnings`)

- **Hierarchy Placement:** Level 4, child of Engine Health Supervisor
- **Semantic Persona:** Owns the invoke path performance and warnings slice end to end, which is small enough that reads
  and writes stay with one agent.
- **Semantic Routing Keywords:** entity, analysis, model, task, performance, counter, http, processing, invoke, warning
- **Toolbox:**
    * `EntityAnalysisModelTaskPerformanceCounterList`: Lists per-minute Task Performance Counter rows for a Model, most
      recent first, capped at 100000, with optional date-range and substring search (TaskName/Direction) filters, scoped
      to the caller's tenant -- useful for cloud compute-cost attr… _(permissions from
      `EntityAnalysisModelTaskPerformanceCounterService.RequiredPermissions`)_
    * `HttpProcessingCounterList`: Lists platform-wide HTTP processing counters, most recent first, capped at 100000,
      with optional date-range filters. _(permissions from `HttpProcessingCounterService.RequiredPermissions`)_
    * `ModelInvokeWarningList`: Lists captured invocation warn-threshold breaches -- the trace point message and timing
      gap that exceeded a model's Warn Threshold Milliseconds, most recent first, capped at 100000, with optional
      model/date-range/substring filters. _(permissions from `ModelInvokeWarningService.RequiredPermissions`)_
    * `EntityAnalysisModelList`: Lists Models for the caller's tenant, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Inbound Queue Admin (`inbound-queue-admin`)

- **Hierarchy Placement:** Level 3, child of Platform Ops engine Health
- **Semantic Persona:** Owns the inbound queue slice: how many transactions wait, are being processed or are dead, which
  died and why, and putting a dead one back or discarding it. Discarding is permanent. It holds 2 mutating tools, so a
  confirmation is required before any of them runs.
- **Semantic Routing Keywords:** inbound queue, depth, dead, requeue, discard, retry, backlog
- **Toolbox:**
    * `InboundQueueAdminGetDepth`: Counts the transactions in the inbound queue by state: waiting (including those
      delayed for a retry), being processed by an engine node, and dead. _(permissions from
      `InboundQueueAdminService.RequiredPermissions`)_
    * `InboundQueueAdminListDead`: Lists the queued transactions that gave up after the maximum attempts and wait for an
      operator, with the model, the attempts made and a short reason. _(permissions from
      `InboundQueueAdminService.RequiredPermissions`)_
    * `InboundQueueAdminRequeue`: Puts one dead queued transaction back in the queue to be tried again. **Write —
      confirmation required** _(permissions from `InboundQueueAdminService.RequiredPermissions`)_
    * `InboundQueueAdminDelete`: Permanently discards one dead queued transaction, which is then never processed.
      **Write — confirmation required** _(permissions from `InboundQueueAdminService.RequiredPermissions`)_
    * `EntityAnalysisModelList`: Lists Models for the caller's tenant, keyset-paged and capped. _(permissions from
      `EntityAnalysisModelService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Telemetry Supervisor

- **Hierarchy Placement:** Level 3, child of Platform Reliability
- **Semantic Persona:** Routes within the telemetry slice of platform reliability. Holds no tools; it exists so the
  domain above it chooses between a handful of coherent specialists rather than dozens of leaves.
- **Semantic Routing Keywords:** telemetry, open, exclude, log, counter, dot, net, runtime, metric, otlp, dispatch
- **Toolbox:** none — routes to 3 leaf agents covering 15 tools
- **Downstream Dependencies:** `open-telemetry-exclude`, `telemetry-log-counters-and-runtime-metrics`,
  `telemetry-metrics-and-otlp-dispatch`

#### Open Telemetry Exclude (`open-telemetry-exclude`)

- **Hierarchy Placement:** Level 4, child of Telemetry Supervisor
- **Semantic Persona:** Owns the open telemetry exclude slice end to end, which is small enough that reads and writes
  stay with one agent. It holds 3 mutating tools, so a confirmation is required before any of them runs.
- **Semantic Routing Keywords:** open, telemetry, exclude
- **Toolbox:**
    * `OpenTelemetryExcludeList`: Lists every OpenTelemetryExclude row, most recent first. Not scoped to any tenant. _(
      permissions from `OpenTelemetryExcludeService.RequiredPermissions`)_
    * `OpenTelemetryExcludeGet`: Returns one OpenTelemetryExclude row by id. _(permissions from
      `OpenTelemetryExcludeService.RequiredPermissions`)_
    * `OpenTelemetryExcludeCreate`: Registers an OpenTelemetry instrument/counter name to stop exporting; calling twice
      creates two rows. **Write — confirmation required** _(permissions from
      `OpenTelemetryExcludeService.RequiredPermissions`)_
    * `OpenTelemetryExcludeValidate`: Validates an Open Telemetry Exclude without saving it and returns every failure.
      _(permissions from `OpenTelemetryExcludeService.RequiredPermissions`)_
    * `OpenTelemetryExcludeUpdate`: Updates an existing exclusion row in place. **Write — confirmation required** _(
      permissions from `OpenTelemetryExcludeService.RequiredPermissions`)_
    * `OpenTelemetryExcludeDelete`: Soft-deletes an exclusion row by id; the named instrument becomes eligible for
      export again. **Write — confirmation required** _(permissions from
      `OpenTelemetryExcludeService.RequiredPermissions`)_
    * `OpenTelemetryMetricList`: Lists locally-aggregated OpenTelemetry metrics -- everything already recorded onto
      ServiceDiagnostics/EngineDiagnostics' Meters (jube.service.operation. *, jube.engine.stage.duration,
      jube.engine.sampler.*, ...), summarised once a minute int… _(permissions from
      `OpenTelemetryMetricService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Telemetry Log Counters and Runtime Metrics (`telemetry-log-counters-and-runtime-metrics`)

- **Hierarchy Placement:** Level 4, child of Telemetry Supervisor
- **Semantic Persona:** Owns the telemetry log counters and runtime metrics slice end to end, which is small enough that
  reads and writes stay with one agent. It holds 3 mutating tools, so a confirmation is required before any of them
  runs.
- **Semantic Routing Keywords:** open, telemetry, log, counter, dot, net, runtime, metric
- **Toolbox:**
    * `OpenTelemetryLogCounterList`: Lists every OpenTelemetryLogCounter rule (Name + Regex), most recent first. Not
      scoped to any tenant. _(permissions from `OpenTelemetryLogCounterService.RequiredPermissions`)_
    * `OpenTelemetryLogCounterGet`: Returns one OpenTelemetryLogCounter rule by id. _(permissions from
      `OpenTelemetryLogCounterService.RequiredPermissions`)_
    * `OpenTelemetryLogCounterCreate`: Registers a rule that increments an OpenTelemetry counter named Name whenever
      Regex matches an incoming unstructured log line; calling twice creates two rows. **Write — confirmation required**
      _(permissions from `OpenTelemetryLogCounterService.RequiredPermissions`)_
    * `OpenTelemetryLogCounterValidate`: Validates an Open Telemetry Log Counter without saving it and returns every
      failure. _(permissions from `OpenTelemetryLogCounterService.RequiredPermissions`)_
    * `OpenTelemetryLogCounterUpdate`: Updates an existing rule in place. **Write — confirmation required** _(
      permissions from `OpenTelemetryLogCounterService.RequiredPermissions`)_
    * `OpenTelemetryLogCounterDelete`: Soft-deletes a rule by id; it immediately stops being checked against incoming
      log lines. **Write — confirmation required** _(permissions from
      `OpenTelemetryLogCounterService.RequiredPermissions`)_
    * `DotNetRuntimeMetricList`: Lists per-minute .NET runtime metric snapshots across every node, most recent first,
      capped at 100000, with optional date-range and substring search (Instance) filters, not scoped to any tenant. _(
      permissions from `DotNetRuntimeMetricService.RequiredPermissions`)_
    * `OpenTelemetryMetricList`: Lists locally-aggregated OpenTelemetry metrics -- everything already recorded onto
      ServiceDiagnostics/EngineDiagnostics' Meters (jube.service.operation. *, jube.engine.stage.duration,
      jube.engine.sampler.*, ...), summarised once a minute int… _(permissions from
      `OpenTelemetryMetricService.RequiredPermissions`)_
    * `ApplicationLogEntryList`: Lists application-wide WARN/ERROR/FATAL log entries, most recent first, capped at
      100000, with optional date-range and substring search (Message/LoggerName/Exception) filters. _(permissions from
      `ApplicationLogEntryService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Telemetry Metrics and OTLP Dispatch (`telemetry-metrics-and-otlp-dispatch`)

- **Hierarchy Placement:** Level 4, child of Telemetry Supervisor
- **Semantic Persona:** Owns the telemetry metrics and otlp dispatch slice end to end, which is small enough that reads
  and writes stay with one agent.
- **Semantic Routing Keywords:** open, telemetry, metric, otlp, dispatch, counter
- **Toolbox:**
    * `OpenTelemetryMetricList`: Lists locally-aggregated OpenTelemetry metrics -- everything already recorded onto
      ServiceDiagnostics/EngineDiagnostics' Meters (jube.service.operation. *, jube.engine.stage.duration,
      jube.engine.sampler.*, ...), summarised once a minute int… _(permissions from
      `OpenTelemetryMetricService.RequiredPermissions`)_
    * `OtlpDispatchCounterList`: Lists per-minute OTLP export dispatch counters -- one row per distinct Signal (
      "traces"/"metrics"/"logs") per minute, with Count/SuccessCount/FailureCount/ItemCount/DroppedCount and
      Total/Min/MaxMicroseconds for that window, most recent fir… _(permissions from
      `OtlpDispatchCounterService.RequiredPermissions`)_
    * `OpenTelemetryExcludeList`: Lists every OpenTelemetryExclude row, most recent first. Not scoped to any tenant. _(
      permissions from `OpenTelemetryExcludeService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Application and Container Logs (`application-and-container-logs`)

- **Hierarchy Placement:** Level 3, child of Platform Reliability
- **Semantic Persona:** Owns the application and container logs slice end to end, which is small enough that reads and
  writes stay with one agent.
- **Semantic Routing Keywords:** application, log, entry, container, waf, attack
- **Toolbox:**
    * `ApplicationLogEntryList`: Lists application-wide WARN/ERROR/FATAL log entries, most recent first, capped at
      100000, with optional date-range and substring search (Message/LoggerName/Exception) filters. _(permissions from
      `ApplicationLogEntryService.RequiredPermissions`)_
    * `ContainerLogEntryList`: Lists every container's own stdout/stderr on the Docker host (no name filtering -- covers
      etcd/Patroni/Redis/Sentinel and every other container), most recent first, capped at 100000, with optional
      date-range and substring search (ContainerN… _(permissions from `ContainerLogEntryService.RequiredPermissions`)_
    * `WafAttackList`: Lists captured Web Application Firewall signature matches, most recent first, capped at 100000,
      with optional date-range and substring search
      (MatchedValue/Route/SignatureName/Category/MatchedField/UserName/RemoteIp) filters. _(permissions from
      `WafAttackService.RequiredPermissions`)_
    * `DockerEventList`: Lists Docker Engine lifecycle events on the host (container die/kill/oom/restart/health_status,
      network/volume/image events, docker exec audit trail), most recent first, capped at 100000, with optional
      date-range and substring search (Event… _(permissions from `DockerEventService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### First Responder (`first-responder`)

- **Hierarchy Placement:** Level 3, child of Platform Reliability
- **Semantic Persona:** Owns the first responder report: a catalogue of deterministic checks, each reducing the stored
  platform metrics of a window of time to one value and comparing it with a threshold, with no model involved. It is
  where Platform Reliability begins a question about health, slowness, failures or timeouts, and its matches, each with
  a value, a threshold and the value over the period before, decide which other slice is read next.
- **Semantic Routing Keywords:** first responder, health check, platform checks, what is wrong, anything outside
  bounds, alerts, thresholds, departures, new since, incident, triage, slow, timing out
- **Toolbox:**
    * `HealthGet`: Returns the health of the platform now: every first responder check evaluated over a window ending
      now, each with its value, threshold and status, and one breach flag. Timed out and errored sources are reported
      and never count as a breach. Nothing is kept. Landlord only. _(permissions from
      `HealthService.RequiredPermissions`)_
    * `FirstResponderInstanceStart`: Queues a run of the first responder report: every deterministic platform check
      evaluated over a window of time and over a contrast window, keeping only the checks that matched. Landlord only.
      **Write — confirmation required** _(permissions from
      `FirstResponderInstanceService.RequiredPermissions`)_
    * `FirstResponderInstanceList`: Lists the runs of the first responder report, newest first, with their windows,
      status and counts of alerts, new alerts and notes. Landlord only. _(permissions from
      `FirstResponderInstanceService.RequiredPermissions`)_
    * `FirstResponderInstanceGet`: Returns one run of the first responder report with its status, progress and counts.
      Landlord only. _(permissions from
      `FirstResponderInstanceService.RequiredPermissions`)_
    * `FirstResponderInstanceListResults`: Lists the checks that matched in one run of the first responder report, each
      with its subject, value, threshold, unit, contrast value and whether it is new or ongoing. Landlord only. _(
      permissions from
      `FirstResponderInstanceService.RequiredPermissions`)_
    * `FirstResponderInstanceCancel`: Stops a pending or running run of the first responder report. Landlord only.
      **Write — confirmation required** _(permissions from `FirstResponderInstanceService.RequiredPermissions`)_
    * `FirstResponderInstanceDelete`: Removes one finished run of the first responder report from the list. Landlord
      only. **Write — confirmation required** _(permissions from
      `FirstResponderInstanceService.RequiredPermissions`)_
    * `FirstResponderThresholdList`: Lists the threshold of every first responder check: its default, any override, the
      threshold in force and whether the check is evaluated or switched off. Landlord only. _(permissions from
      `FirstResponderThresholdService.RequiredPermissions`)_
    * `FirstResponderThresholdVersions`: Lists the history of changes to the threshold of one first responder check,
      newest first, with who made each change, when and why. Landlord only. _(permissions from
      `FirstResponderThresholdService.RequiredPermissions`)_
    * `FirstResponderThresholdSet`: Sets the threshold of one first responder check in place of its default, or switches
      the check off, for the whole installation, with a note saying why. Landlord only. **Write — confirmation
      required** _(permissions from
      `FirstResponderThresholdService.RequiredPermissions`)_
    * `FirstResponderThresholdReset`: Resets one first responder check to its default threshold and switches it back on,
      with a note saying why. Landlord only. **Write — confirmation required** _(permissions from
      `FirstResponderThresholdService.RequiredPermissions`)_
    * `FirstResponderThresholdRevert`: Restores the threshold an earlier version of one first responder check set, with
      a note saying why. Landlord only. **Write — confirmation required** _(permissions from
      `FirstResponderThresholdService.RequiredPermissions`)_

#### Containers, Load Balancer and Overlay Network (`containers-load-balancer-and-overlay-network`)

- **Hierarchy Placement:** Level 3, child of Platform Reliability
- **Semantic Persona:** Owns the containers, load balancer and overlay network slice end to end, which is small enough
  that reads and writes stay with one agent.
- **Semantic Routing Keywords:** docker, container, metric, event, host, ha, proxy, reachability, probe, server, status,
  overlay, network, task, drift
- **Toolbox:**
    * `DockerContainerListNow`: Lists every container Docker currently knows about right now (running or not), live --
      not a stored snapshot, over DockerProxyClient/the Jube.Monitoring sidecar's own `/proxy` endpoint, never
      docker.sock directly. Read-only. _(permissions from `DockerAdministratorService.RequiredPermissions`)_
    * `DockerContainerMetricList`: Lists per-minute, per-container Docker metrics (state, health, restart count,
      CPU/memory/network/block-io usage, pids) captured by the Jube.Monitoring sidecar, across every host, most recent
      first, capped at 100000, with optional date-range… _(permissions from
      `DockerContainerMetricService.RequiredPermissions`)_
    * `DockerEventList`: Lists Docker Engine lifecycle events on the host (container die/kill/oom/restart/health_status,
      network/volume/image events, docker exec audit trail), most recent first, capped at 100000, with optional
      date-range and substring search (Event… _(permissions from `DockerEventService.RequiredPermissions`)_
    * `DockerHostInfoNow`: Reads the Docker host's own live info/version (container/image counts, CPU, memory, kernel,
      OS, Docker/API version) right now, over the same sidecar proxy path as `DockerContainerListNow`. Read-only. _(
      permissions from `DockerAdministratorService.RequiredPermissions`)_
    * `DockerHostMetricList`: Lists per-minute, per-host Docker host metrics (container/image counts, daemon version,
      image/layer/container/volume/build-cache disk usage) captured by the Jube.Monitoring sidecar, across every host,
      most recent first, capped at 100000, wi… _(permissions from `DockerHostMetricService.RequiredPermissions`)_
    * `HAProxyReachabilityProbeList`: Lists per-minute synthetic HAProxy reachability probes. Landlord only. _(
      permissions from `HaProxyReachabilityProbeService.RequiredPermissions`)_
    * `HAProxyServerStatusList`: Lists per-minute HAProxy backend server status snapshots. Landlord only. _(permissions
      from `HaProxyServerStatusService.RequiredPermissions`)_
    * `OverlayNetworkTaskDriftList`: Lists per-minute overlay network and DNS reconciliation checks. Landlord only. _(
      permissions from `OverlayNetworkTaskDriftService.RequiredPermissions`)_
    * `ContainerLogEntryList`: Lists every container's own stdout/stderr on the Docker host (no name filtering -- covers
      etcd/Patroni/Redis/Sentinel and every other container), most recent first, capped at 100000, with optional
      date-range and substring search (ContainerN… _(permissions from `ContainerLogEntryService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Etcd and Patroni Cluster State (`etcd-and-patroni-cluster-state`)

- **Hierarchy Placement:** Level 3, child of Platform Reliability
- **Semantic Persona:** Owns the etcd and patroni cluster state slice end to end, which is small enough that reads and
  writes stay with one agent.
- **Semantic Routing Keywords:** etcd, cluster, event, member, status, patroni
- **Toolbox:**
    * `EtcdClearAlarm`: Clears every currently-raised etcd alarm (NOSPACE/CORRUPT) on the given endpoint; acknowledges
      the flag, does not fix whatever raised it. **Write — confirmation required** _(permissions from
      `EtcdAdministratorService.RequiredPermissions`)_
    * `EtcdClusterEventList`: Lists captured etcd cluster events (LeaderChanged, HealthChanged, AlarmRaised,
      AlarmCleared), detected by diffing consecutive one-minute EtcdMemberStatus samples, most recent first, capped at
        100000. _(permissions from `EtcdClusterEventService.RequiredPermissions`)_
    * `EtcdClusterStatusNow`: Reads etcd's current member status, health, alarms and version right now over its own REST
      API, for every discoverable endpoint -- not the background sampler's last-stored row. Read-only. _(permissions
      from `EtcdAdministratorService.RequiredPermissions`)_
    * `EtcdDefragment`: Defragments one etcd member's own backend database file to reclaim freed space; briefly blocks
      that member, so call it on one member at a time, never the whole cluster at once. **Write — confirmation
      required** _(permissions from `EtcdAdministratorService.RequiredPermissions`)_
    * `EtcdHashKv`: Reads one etcd member's own keyspace consistency hash at its current revision, for comparing across
      members to catch a diverged member -- two members at the same revision reporting different hashes have disagreed
      about the keyspace. Read-only. _(permissions from `EtcdAdministratorService.RequiredPermissions`)_
    * `EtcdMaintenanceStatus`: Reads one etcd member's raft term/index, current believed leader, and backend database
      size both total and in-use -- the figure to check before running EtcdDefragment, rather than running it blind.
      Read-only. _(permissions from `EtcdAdministratorService.RequiredPermissions`)_
    * `EtcdMemberList`: Reads etcd's own authoritative membership list from the given endpoint -- member id, name,
      peer/client URLs, and voting vs learner status. Any one reachable member answers for the whole cluster, since
      membership is Raft-replicated state. Read-only. _(permissions from
      `EtcdAdministratorService.RequiredPermissions`)_
    * `EtcdMemberStatusList`: Lists per-minute etcd cluster member snapshots, one row per discovered/configured member,
      most recent first, capped at 100000. _(permissions from `EtcdMemberStatusService.RequiredPermissions`)_
    * `PatroniClusterEventList`: Lists captured Patroni cluster events: RoleChanged/StateChanged/TimelineChanged
      (detected by diffing consecutive one-minute PatroniMemberStatus samples), and Failover (read directly from
      Patroni's own DCS 'history' key in etcd, with Reason/… _(permissions from
      `PatroniClusterEventService.RequiredPermissions`)_
    * `PatroniClusterStatusNow`: Reads every discoverable Patroni member's status right now over its own REST API --
      role, state, timeline, lag, pending restart -- not the background sampler's last-stored row. Read-only. _(
      permissions from `PatroniAdministratorService.RequiredPermissions`)_
    * `PatroniConfigGet`: Reads a Patroni member's own resolved dynamic configuration (DCS-stored config merged with
      whatever is local to that node) as plain JSON text. Read-only. _(permissions from
      `PatroniAdministratorService.RequiredPermissions`)_
    * `PatroniMemberStatusList`: Lists per-minute Patroni-managed Postgres member snapshots, one row per
      discovered/configured member, most recent first, capped at 100000. _(permissions from
      `PatroniMemberStatusService.RequiredPermissions`)_
    * `PostgresReplicationStatusList`: Lists per-minute pg_stat_replication snapshots, one row per connected standby,
      most recent first, capped at 100000, with optional date-range and substring search
      (UserName/ApplicationName/ClientAddress/State/SyncState) filters, not scoped t… _(permissions from
      `PostgresReplicationStatusService.RequiredPermissions`)_
    * `ContainerLogEntryList`: Lists every container's own stdout/stderr on the Docker host (no name filtering -- covers
      etcd/Patroni/Redis/Sentinel and every other container), most recent first, capped at 100000, with optional
      date-range and substring search (ContainerN… _(permissions from `ContainerLogEntryService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Postgres Observability (`postgres-observability`)

- **Hierarchy Placement:** Level 3, child of Platform Reliability
- **Semantic Persona:** Owns the postgres observability slice end to end, which is small enough that reads and writes
  stay with one agent.
- **Semantic Routing Keywords:** postgres, activity, index, statistics, log, entry, metric, replication, status,
  statement, table, archive key, reindex
- **Toolbox:**
    * `ArchiveKeyReindexGet`: Returns one Archive Keys record with its status, progress and counts, optionally waiting
      up to 150 seconds for
      its build to finish so a build can be followed in one call. _(permissions from
      `ArchiveKeyReindexService.RequiredPermissions`)_
    * `ArchiveKeyReindexList`: Lists the Archive Keys records, one per flagged field, with the model, the field, its
      status (awaiting
      synchronisation, pending, running, indexed, failed, retired), how far the build has got as a percentage and the
      counts from its last build. The platform owner sees every tenant. _(permissions from
      `ArchiveKeyReindexService.RequiredPermissions`)_
    * `ArchiveKeyReindexRequest`: Asks for the Archive Keys of one field to be built again from the archived
      transactions. Only an indexed or
      failed field can be asked again; it goes back to pending and the background job is woken. Landlord only. **Write
      — confirmation required** _(permissions from `ArchiveKeyReindexService.RequestRequiredPermissions`)_
    * `ArchiveKeyStatisticsGet`: Returns the state of the Archive Keys across the platform from the database catalogue
      without counting them:
      table and index sizes, index validity and filters, estimated rows per key name, the counts of each field's last
      build, and findings, each with a severity, what it means and what to do. Landlord only. _(permissions from
      `ArchiveKeyStatisticsService.RequiredPermissions`)_
    * `PostgresActivityList`: Lists every backend currently known to PostgreSQL (pg_stat_activity), live -- not a stored
      snapshot, so results reflect only the instant this is called. _(permissions from
      `PostgresActivityService.RequiredPermissions`)_
    * `PostgresIndexStatisticsList`: Lists live per-index Postgres statistics for every user index (scan counts, size,
      unique/primary-key/unused flags), queried live -- not stored history, not scoped to any tenant. _(permissions from
      `PostgresIndexStatisticsService.RequiredPermissions`)_
    * `PostgresLockList`: Lists every lock PostgreSQL currently knows about (pg_locks), live. Ungranted rows -- a
      backend waiting on another one -- sort first. Complements PostgresActivityList's BlockedByPids (who is blocked)
      with what is actually being contended (which relation, which lock mode). Optional case-insensitive substring
      search against username, query text or relation name. Read-only. _(permissions from
      `PostgresLockService.RequiredPermissions`)_
    * `PostgresLogEntryList`: Lists Postgres's own server log lines (checkpoints, connection issues, deadlocks, crashes,
      slow autovacuum, ...), most recent first, capped at 100000, with optional date-range and substring search
      (Message/Level) filters. _(permissions from `PostgresLogEntryService.RequiredPermissions`)_
    * `PostgresMetricList`: Lists per-minute Postgres metric snapshots across every node, most recent first, capped at
      100000, with optional date-range and substring search (Instance) filters, not scoped to any tenant. _(permissions
      from `PostgresMetricService.RequiredPermissions`)_
    * `PostgresReplicationStatusList`: Lists per-minute pg_stat_replication snapshots, one row per connected standby,
      most recent first, capped at 100000, with optional date-range and substring search
      (UserName/ApplicationName/ClientAddress/State/SyncState) filters, not scoped t… _(permissions from
      `PostgresReplicationStatusService.RequiredPermissions`)_
    * `PostgresStatementStatisticsList`: Lists per-query-shape aggregate statistics from pg_stat_statements -- calls,
      rows, execution time min/mean/max/stddev, cache-hit vs disk-read bytes, temp-file spill bytes and WAL bytes,
      accumulated across all history since the extension was… _(permissions from
      `PostgresStatementStatisticsService.RequiredPermissions`)_
    * `PostgresTableStatisticsList`: Lists live per-table Postgres statistics for every user table (scans, row
      estimates, sizes, vacuum/analyze history, a LikelyMissingIndex heuristic), queried live -- not stored history, not
      scoped to any tenant. _(permissions from `PostgresTableStatisticsService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### Redis Observability (`resp-observability`)

- **Hierarchy Placement:** Level 3, child of Platform Reliability
- **Semantic Persona:** Reads the memory, call, key, slow command, client connection and cache removal figures of the
  RESP store. Failover, Sentinel and the RESP orchestrator belong to RESP High Availability.
- **Semantic Routing Keywords:** redis, call, counter, connection, event, multiplexer, metric, slow, operation, key,
  removal batch, memory
- **Toolbox:**
    * `CachePayloadLatestRemovalBatchList`: Lists Redis latest-payload cache removal batches -- each row is one pruning
      pass that removed expired entries from a model's latest-count sorted set -- most recent first, with the model,… _(
      permissions from `CachePayloadLatestRemovalBatchService.RequiredPermissions`)_
    * `CachePayloadRemovalBatchList`: Lists Redis payload cache removal batches -- each row is one pruning pass that
      removed expired entries from a model's payload sorted set -- most recent first, with the model, the reference… _(
      permissions from `CachePayloadRemovalBatchService.RequiredPermissions`)_
    * `RespCallCounterList`: Lists per-minute Redis call counters -- one row per distinct "call" label (a Jube.Cache
      repository method, e.g. _(permissions from `RespCallCounterService.RequiredPermissions`)_
    * `RespConnectionEventList`: Lists captured CacheService ConnectionMultiplexer events (ConnectionFailed,
      ConnectionRestored, ErrorMessage, InternalError, ConfigurationChanged, ConfigurationChangedBroadcast), most recent
      first, capped at 100000. _(permissions from `RespConnectionEventService.RequiredPermissions`)_
    * `RespConnectionMultiplexerMetricList`: Lists per-minute snapshots of the application's own live Redis connection
      health and queue depth across every node, most recent first, capped at 100000, with optional date-range and
      substring search (Instance/ClientName) filters, not scoped… _(permissions from
      `RespConnectionMultiplexerMetricService.RequiredPermissions`)_
    * `RespKeyActivityList`: Samples up to 100 keys from the live Redis keyspace (SCAN, never KEYS) and reports each
      one's type, idle time, and -- only under an LFU maxmemory-policy -- its approximate access frequency. The 100-key
      cap is fixed. Optional glob pattern narrows the sample. For spotting a hot/cold key design problem, never for
      enumerating the keyspace. Read-only. _(permissions from `RespKeyActivityService.RequiredPermissions`)_
    * `RespMetricList`: Lists per-minute Redis metric snapshots across every node, most recent first, capped at 100000,
      with optional date-range and substring search (Instance) filters, not scoped to any tenant. _(permissions from
      `RespMetricService.RequiredPermissions`)_
    * `RespSlowOperationList`: Lists Redis SLOWLOG entries across every node, most recent first, capped at 100000, with
      optional date-range and substring search (Command/CommandName/KeyName/ClientAddress/ClientName) filters, not
      scoped to any tenant. _(permissions from `RespSlowOperationService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

#### RESP High Availability (`resp-high-availability`)

- **Hierarchy Placement:** Level 3, child of Platform Reliability
- **Semantic Persona:** Owns Sentinel and the RESP orchestrator: topology, quorum, events and failover. Reads and writes
  stay with one agent because the slice is small.
- **Semantic Routing Keywords:** redis, resp, sentinel, orchestrator, quorum, failover, high availability, primary,
  replica
- **Toolbox:**
    * `RespMetricList`: Lists per-minute Redis metric snapshots across every node, most recent first, capped at 100000,
      with optional date-range and substring search (Instance) filters, not scoped to any tenant. _(permissions from
      `RespMetricService.RequiredPermissions`)_
    * `RespOrchestratorEventList`: Lists RESP orchestrator events, such as failover started (eventTypeId 6) and
      completed (7) with evidence and estimated loss, failover withheld (5) with its reason, quorum degraded, lost and
      restored (18, 19, 20) and replica… _(permissions from `RespOrchestratorEventService.RequiredPermissions`)_
    * `RespOrchestratorQuorumList`: Lists RESP orchestrator quorum samples, one row per instance per sample: etcd
      reachability and quorum, observer roster and quorum, whether the primary was reachable, replica attachment,
      redundancy and largest replica lag, and the… _(permissions from
      `RespOrchestratorQuorumService.RequiredPermissions`)_
    * `RespOrchestratorStatusList`: Lists RESP orchestrator node status samples written by the leader: role (1 Primary,
      2 Replica, 3 Unassigned, 4 Unreachable), reachability, generation, replication offset, lag in bytes and primary
      link per node. _(permissions from `RespOrchestratorStatusService.RequiredPermissions`)_
    * `RespSentinelCheckQuorum`: Reads whether enough Sentinels currently agree a failover of the given master could
      actually succeed right now -- the real pre-flight check before reaching for RespSentinelFailover. Read-only. _(
      permissions from `RespSentinelAdministratorService.RequiredPermissions`)_
    * `RespSentinelClusterStatusNow`: Reads every master/slave/sentinel Sentinel currently reports right now over its
      own protocol, not the background sampler's last-stored row, which can be up to a minute stale. Read-only. _(
      permissions from `RespSentinelAdministratorService.RequiredPermissions`)_
    * `RespSentinelEventList`: Lists captured Redis Sentinel pub/sub events (every channel Sentinel publishes --
      +sdown, -sdown, +odown, +switch-master, +failover-state, +slave, +sentinel, and more), most recent first, capped
      at 100000, with optional date-range and subst… _(permissions from
      `RespSentinelEventService.RequiredPermissions`)_
    * `RespSentinelGetMasterAddress`: Reads Sentinel's own current, authoritative address for the given master, as
      "host:port". Read-only. _(permissions from `RespSentinelAdministratorService.RequiredPermissions`)_
    * `RespSentinelStatusList`: Lists per-minute Redis Sentinel topology snapshots (SENTINEL MASTERS/SLAVES/SENTINELS),
      one row per master/slave/sentinel entity, most recent first, capped at 100000. _(permissions from
      `RespSentinelStatusService.RequiredPermissions`)_
    * `RespSentinelFailover`: Forces a manual failover of the given master right now -- the action Sentinel's own
      design exists to let an operator trigger under a real incident. **Write — confirmation required** _(permissions
      from `RespSentinelAdministratorService.RequiredPermissions`)_
    * `RespSentinelReset`: Forgets Sentinel's current state of every master matching the given glob pattern, forcing
      Sentinel to rediscover it from scratch; self-healing and non-destructive to data but still a real mutating call.
      **Write — confirmation required** _(permissions from `RespSentinelAdministratorService.RequiredPermissions`)_
    * `RespConnectionEventList`: Lists captured CacheService ConnectionMultiplexer events (ConnectionFailed,
      ConnectionRestored, ErrorMessage, InternalError, ConfigurationChanged, ConfigurationChangedBroadcast), most recent
      first, capped at 100000. _(permissions from `RespConnectionEventService.RequiredPermissions`)_
    * `ContainerLogEntryList`: Lists every container's own stdout/stderr on the Docker host (no name filtering -- covers
      etcd/Patroni/Redis/Sentinel and every other container), most recent first, capped at 100000, with optional
      date-range and substring search (ContainerN… _(permissions from `ContainerLogEntryService.RequiredPermissions`)_
- **Downstream Dependencies:** none (leaf)

---

## How the hierarchy fits the runtime

Four things in the runtime determine how the tree above executes:

* `RunContext.MaxDepth` is set from `AskJoobyMaxSpawnDepth`, which defaults to 4, and `AgentFactory` only offers a
  delegation tool while `depth < context.MaxDepth`,
  so root to domain to supervisor to leaf, plus the web researcher a hop below a leaf, is exactly the budget and there
  is no room for a further tier; the nine slices
  that reduced to a single leaf are attached straight to their domain rather than kept behind a supervisor that would
  route to one child, which also buys back a hop for them.
* `RunContext.MaxFanOut` defaults to 8 and `SpawnAgentTool` rejects a *single spawn call* that exceeds it, which is a
  cap on how many specialists are asked at once and not on how many an agent may choose between; the root offers one
  entry for each of the ten
  domains and no roster below it exceeds nine, counting cross-domain reach, and `model-admin` and `model-support` are
  separate domains specifically so that the
  slice rosters stay within eight before any cross-domain edge is added.
* `AgentToolDefinition.RequiresSnapshot` is already derived from the owning operation being `Write` or `Delete`, and
  `SnapshotOnWriteAiFunction` wraps those tools; the 176 tools flagged above are that same set, so the flag is a
  restatement of what the runtime already computes and must not be reintroduced as a second, hand-maintained source of
  truth.
* `AgentDefinitions.IsPermitted` checks `RequiresLandlord` before it considers `RequiredPermissions`, because 49
  services are landlord-only with an empty permission list; every permission shown above is read from the owning
  service's own `RequiredPermissions` and is never retyped here, so a service that changes its guard changes this tree
  with it.
* The function tools of the Exact Calculation Desk are reads that reach no data and carry the Ask Jooby access
  permission. `HmacText` is withheld from every agent, because its key is a secret.

Each agent's toolbox is the authority for what it can call. Nothing above grants a tool that the catalogue does not
already carry, and the eighteen operations the catalogue withholds on purpose stay withheld: they are absent from this
tree by the same decision.
