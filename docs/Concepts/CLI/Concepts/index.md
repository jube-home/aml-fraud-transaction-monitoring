---
layout: default
title: CLI Concepts
nav_order: 1
parent: CLI
grand_parent: Concepts
---

# CLI Concepts

The Command Line Interface (CLI), the `Jube.CLI` project, is a console application that provides administrative functions from the terminal. It is a more disciplined means of delivering what would otherwise be done with SQL.

Functions are switches starting with `-`, followed by their parameters, and they may be chained in one call. The switches are read in the order given, so a switch that sets a value, such as a connection string or an option, must come before the switch that uses it.

## Every switch

| Switch | Name | Parameters | What it does |
|---|---|---|---|
| `-cs` | Connection String | The Postgres connection string | Sets the database connection for the call. Put it first, as the database functions require it. |
| `-upf` | Upgrade Preflight | None, with `-cs` | Reads the database read-only before an upgrade and prints what the upgrade will meet: row counts of `Archive`, `ArchiveKey`, `Case`, `CaseEvent` and `CaseFile`, activation rules with a fractional response elevation or a notification, case workflow forms, displays and XPaths, case workflows keyed on a field that is not an archive key, and visualisation datasources whose SQL names a table version 2 renames. Lines marked Refused stop the upgrade: PostgreSQL below 16, a missing `pg_stat_statements`, `vector` or `pg_trgm` extension, or a permission identifier the upgrade inserts already taken on a version 1 database. Exits 0 when nothing refuses, 1 when something does, 2 when the database cannot be read. The migrating node runs the same checks before it migrates and does not start when one refuses. |
| `-urpr` | User Registry Password Reset | Salt (`PasswordHashingKey`), user name, new password | Resets the password of a user. See [CLI Password Reset](../PasswordReset/index.html). |
| `-rsc` | RESP Source Connection | Connection string | The RESP server to read. |
| `-rtc` | RESP Target Connection | Connection string | The RESP server to write. |
| `-rmc` | RESP Migrate Copy | None | Copies every key from the source to the target, then verifies. Put it last. |
| `-rmv` | RESP Migrate Verify | None | Compares source and target without writing. Put it last. |
| `-rov` | RESP Overwrite | None | Allows a copy into a target that already holds keys. |
| `-rnv` | RESP No Verify | None | Does not verify at the end of a copy. |
| `-rbs` | RESP Batch Size | Number, default 250 | Keys scanned and in flight at a time. |
| `-rps` | RESP Page Size | Number, default 10000 | Members of one large key read and written at a time. |
| `-rtt` | RESP Time To Live Tolerance | Milliseconds, default 3000 | Tolerance on remaining time to live when verifying. |
| `-rpi` | RESP Progress Interval | Seconds, default 5 | Time between progress lines. |
| `-rrf` | RESP Report File | File path | Writes every mismatch and the summary to a file. |

The RESP switches move the cache from one server to another and are described, with their defaults, behaviour and exit codes, in [CLI RESP Key Migration](../RespKeyMigration/index.html). The CLI exits with 0 on success and non-zero on failure.

If a parameter contains space characters, wrap it in double quotation marks, as is done for the connection string here:

```shell
dotnet Jube.CLI.dll -cs "Host=127.0.0.1;Database=test;Search Path=jube,public;Username=postgres;Password=secret;Pooling=true;Minimum Pool Size=0;Maximum Pool Size=100;" -urpr ExtraSuperSecretRandomKey Administrator StrongPassword
```
