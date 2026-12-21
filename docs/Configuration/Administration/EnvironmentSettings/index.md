---
layout: default
title: Environment Settings
nav_order: 9
parent: Administration
grand_parent: Configuration
---

# Environment Settings

An environment variable is fixed when a process starts, so a running node cannot see a variable that has been changed
since. The Environment settings page is how a landlord changes a setting of a running platform without a restart: it
shows what every running instance is using, and lets the landlord set an override for a setting, for one instance or for
all of them. Each instance reads its overrides every few seconds and applies them to itself.

The page is in the Platform hub of Administration, is available to the landlord only, and stays available while the
platform is held, because moving the platform to a new database or a new cache server is done from it.
See [Platform Hold](../PlatformHold/index.html).

## Where a value comes from

A setting has one running value in an instance, and that value comes from the first of these that exists:

| Order | Source               | Meaning                                                                                      |
|-------|----------------------|----------------------------------------------------------------------------------------------|
| 1     | Default              | The value built into the platform.                                                           |
| 2     | Environment variable | The variable of the same name in the environment of the process, which replaces the default. |
| 3     | Override             | The value a landlord set on this page, which replaces the environment variable.              |

An override therefore wins over the environment variable, and clearing it hands the setting back to the environment
variable, or to the default when there is none. The name of a setting is the name of its environment variable, as listed
in [Environment Variables](../../../Concepts/EnvironmentVariables/index.html).

## What the page shows

An instance is a running node, named by its host name. Every instance reports the full set of settings it is running, so
the page first asks which instance to show and then lists its settings, each with:

| Column        | Meaning                                                             |
|---------------|---------------------------------------------------------------------|
| Setting       | The name of the setting. The box above the list narrows it by name. |
| Running value | What the instance is using now, as configured.                      |
| Source        | Default, Environment variable or Override.                          |
| Override      | The override that has been set, if any.                             |

Every value is shown exactly as it is configured. Nothing is masked or hidden and no setting is treated differently from
another. This is safe because a secret never appears in a setting: secrets live only in Docker Secrets, and a setting
that needs one carries only a token that names the secret, written `[@Name@]`. The page shows that token, and the
platform replaces it with the secret only inside the process, after the value has been read. The resolved secret is
never written to the table or shown on the page.

Choose Edit on a setting to set or clear its override. The editor shows the running value and the source, and has these
controls:

| Control                                           | Effect                                                                                                                                                    |
|---------------------------------------------------|-----------------------------------------------------------------------------------------------------------------------------------------------------------|
| Override                                          | The value to run instead of the environment variable, at most 4,000 characters. The key must be a setting the platform knows; an unknown name is refused. |
| Apply to every instance that reports this setting | Sets the same override on every instance, not only the one chosen.                                                                                        |
| Save override                                     | Records the override. An empty value cannot be saved: use Clear override to go back to the environment variable.                                          |
| Clear override                                    | Removes the override.                                                                                                                                     |

An edit carries the version of the override as it was read. If another landlord changed the same override in the
meantime, the edit is refused with a message and the list is refreshed, so that two landlords cannot save over each
other. Every change is kept as a row in an append-only history, with the user, the time, the value and whether it
applied to all instances.

## How an instance applies an override

Every instance runs a refresh on a timer. The interval is `EnvironmentSettingRefreshSeconds`, 15 seconds by default; 0
stops the refresh, so the node then neither reports nor applies overrides. On each tick the instance:

1. Reads its complete set of overrides in one query, over the connection string it is using at that moment.
2. Builds a complete candidate of its settings: the default, then the environment variable, then the overrides, with
   every token replaced from the secrets path.
3. Runs the same checks it ran at start. Only if every check passes does it swap to the candidate, in one step. A
   candidate that fails a check is refused whole, the running settings are kept, and the refusal is logged once, naming
   the check and never a value.
4. Writes back, over the connection string it is using after the swap, the whole set it is now running.

So an instance never runs a partial set of overrides. When one change moves the connection string and other settings
together, the other overrides have already been read under the old connection string and are applied in the same swap.

The first tick runs as the instance starts, which is how the table is first filled. The first run is the seeding, and an
instance that is added to a running platform appears on the page within one interval.

## The write-back and a new database

The write-back is what lets the platform carry its settings to a database it has just been pointed at. Each tick the
instance writes its running value and its source for every setting, and writes every override for which the database has
no row or holds a lower version than the instance holds in memory. A row with an equal or higher version is a newer edit
made by a landlord and is left alone. No setting is named in this code and none is treated specially, so a database the
instance has just moved to receives everything the instance is running, at the versions it already held. This is why a
change of the connection string, made as an ordinary override, brings every other override with it. The runbooks
in [Platform Hold](../PlatformHold/index.html) rely on it.

## Which settings take effect at once

Most settings are read each time they are used, so an override takes effect on the next use. A setting that a component
copies once when it starts, such as the settings that build the logging configuration or the thread pool, or the enable
setting that decides at start whether a background job runs, is changed in the table but is used only after the next
restart. [Environment Variables](../../../Concepts/EnvironmentVariables/index.html) lists the groups.

The connection strings are read at the time of use. A change of `ConnectionString` or of `ReportConnectionString` also
clears the pools of connections to the database, so the next connection is made to the new one, and a change of
`RespConnectionString` reconnects to the new cache server. The platform hold runbooks describe both.

An override is applied after the process has started, so it does not replace the value in the compose file, the Helm
values or the environment. When an override names a store that has replaced the old one, also change the deployment
value before the next restart. A node that restarts first connects with whatever the deployment says, and only moves to
the override when it next refreshes.

## What the page cannot do

The table holds no secret and the page cannot set one. A new secret is added to Docker Secrets and named in a setting by
its token. A node reads only its own overrides, so a node that is not in the list, for instance one that has not started
since the table was added, cannot be given an override from the page.
