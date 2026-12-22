---
layout: default
title: CLI RESP Key Migration
nav_order: 3
parent: CLI
grand_parent: Concepts
---

# CLI RESP Key Migration

The CLI copies every key of a RESP database from one server to another, and checks the copy. It is the copy step of
moving the cache from one server to another, from one RESP server to another, described
in [Platform Hold](../../../Configuration/Administration/PlatformHold/index.html). A Redis `DUMP` cannot be restored
into every RESP server, so the CLI reads each key by its type and writes it with the command for that type, carrying the
time to live.

Use it while the platform is held and every node is quiesced, so that the keys do not change underfoot. It only reads
the source. It never flushes or deletes anything on the source, and it never flushes the target.

## Functions

| Function | Name                        | Description                                                                                                                                                                              |
|----------|-----------------------------|------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| -rsc     | RESP Source Connection      | The StackExchange.Redis connection string of the server to read, including `defaultDatabase` for the logical database. The password, if any, is part of the string and is never printed. |
| -rtc     | RESP Target Connection      | The connection string of the server to write, in the same format.                                                                                                                        |
| -rmc     | RESP Migrate Copy           | Copy every key from the source database to the target database, then verify the copy. Takes no parameter.                                                                                |
| -rmv     | RESP Migrate Verify         | Compare the source and the target, key by key, without writing to either. Takes no parameter.                                                                                            |
| -rov     | RESP Overwrite              | Allow the copy into a target that already holds keys. A key that exists on both sides is deleted on the target and written again whole, never merged. Takes no parameter.                |
| -rnv     | RESP No Verify              | Do not verify at the end of the copy. Takes no parameter.                                                                                                                                |
| -rbs     | RESP Batch Size             | The number of keys scanned, and kept in flight, at a time. The default is 250.                                                                                                           |
| -rps     | RESP Page Size              | The number of members, fields or elements of one large key read and written at a time. The default is 10000.                                                                             |
| -rtt     | RESP Time To Live Tolerance | The tolerance, in milliseconds, between the remaining time to live of a key on the two sides when verifying. The default is 3000.                                                        |
| -rpi     | RESP Progress Interval      | The seconds between progress lines. The default is 5.                                                                                                                                    |
| -rrf     | RESP Report File            | A file to write every mismatch to, and the summary. The screen lists only the first 25 mismatches.                                                                                       |

As with `-cs`, the options and the two connection strings are read in the order they are given, and the function that
does the work uses the options set before it, so put `-rmc` or `-rmv` last. The exit code is 0 only when everything
succeeded, 1 when a copy or a verify failed or the target was refused, and 2 when an argument is wrong.

## Copy

```shell
dotnet Jube.CLI.dll -rsc "old-server:6379,defaultDatabase=1" -rtc "new-server:6379,defaultDatabase=1" -rmc
```

The copy refuses to start in these cases, and writes nothing:

* The target database already holds keys. The message gives the count. Copy to an empty database, or pass `-rov`.
* The source and the target have the same endpoint and database number. Two different names for one server are not
  detected, so take care that they are two servers.
* A connection string cannot be read, or either server cannot be reached. The message names the side and the exception,
  and never the connection string.

Then it scans the source with a cursor (`SCAN`, never `KEYS`) in batches, and reads every key of a batch at once so that
the commands are pipelined. Memory stays bounded by the batch size and the page size, whatever the size of the store. A
hash is read with `HSCAN`, a set with `SSCAN`, a sorted set with `ZRANGE` by rank with scores, and a list with `LRANGE`,
a page at a time, and each page is written before the next is read. Each key in flight holds up to one page in memory,
so lower `-rps` or `-rbs` when many keys are large. A string larger than 4 MiB is read with `GETRANGE` and written with
`SET` and `APPEND`.

| Type       | Read                 | Written         |
|------------|----------------------|-----------------|
| String     | `GET`, or `GETRANGE` | `SET`, `APPEND` |
| Hash       | `HSCAN`              | `HSET`          |
| Set        | `SSCAN`              | `SADD`          |
| Sorted set | `ZRANGE` with scores | `ZADD`          |
| List       | `LRANGE`             | `RPUSH`         |

The platform writes these five types only. Strings are copied as bytes, not text, so binary values and the empty string
are exact. Scores are copied as doubles and are exact. Lists keep their order.

A key of any other type, such as a stream, or a type from a module, is not copied. It is printed by name, the copy
carries on with the other keys, and the run fails with a non-zero exit. Keys are never skipped silently. Hash field
expiry (`HEXPIRE`) is not read or copied, as the platform does not use it.

The time to live is read with `PTTL` before the key is read, and the remaining milliseconds, less the time the copy of
that key took, are set with `PEXPIRE` once the key is written, or with `SET ... PX` for a string. A key without a time
to live stays without one. A key that expires between the read and the write is not created. It is counted as expired in
the summary and is not a failure.

Progress lines are written at the interval, with the number of keys and the rate. At the end the summary gives the keys
read, the keys copied by type, how many had a time to live, how many expired on the way, and every unsupported or failed
key. Up to 100 failures are tolerated before the copy stops. Then the copy verifies, unless `-rnv` is given, and ends
with `RESP COPY OK` or `RESP COPY FAILED`.

If a key is scanned twice, which a cursor scan may do, the second sight is left alone unless `-rov` is given, and the
summary says so. Verify compares the content of such a key, so nothing is lost.

## Verify

```shell
dotnet Jube.CLI.dll -rsc "old-server:6379,defaultDatabase=1" -rtc "new-server:6379,defaultDatabase=1" -rrf /var/tmp/resp-verify.tsv -rmv
```

Verify is read only on both sides. For every key on the source it checks that the key exists on the target, that its
type is the same, that its content is the same, and that its time to live agrees. Then it scans the target for keys that
are not on the source.

Content is compared by a SHA-256 digest computed by the CLI as the key is read a page at a time, so that only the digest
is held, and the content of a key never has to be sent from one server to the other. The canonical form is the bytes of
a string, the ordered members and scores of a sorted set (the score as the bits of the double), and the ordered elements
of a list. A hash and a set have no order, so each field with its value, or each member, is hashed, and the hashes are
added together, so that the digest does not depend on the order the server returns them in, and a repeated entry that a
scan returns twice is counted once. A key whose scan cannot be reconciled with its length is reported as one that could
not be compared.

The rule for the time to live is this. A key that has no expiry on the source must have none on the target. A key that
has an expiry on the source must have one on the target, and the two remaining times, read together, must differ by no
more than the tolerance, 3000 ms unless `-rtt` says otherwise. The copy sets the expiry of the target at the moment the
source would expire, so the remaining times are equal apart from the time the commands take. A target that expires early
or late by more than the tolerance fails, as does one that lost its expiry or gained one.

A key that has legitimately expired is counted as expired and is not a failure. That is a key that was on the source
when it was scanned and has gone when it is read, or is about to expire within the tolerance and is gone from the
target, or is on the target only and is about to expire within the tolerance. Expired keys are left out of both digests,
and the summary says how many there were.

The result is this summary, and then a `RESP VERIFY PASS` or `RESP VERIFY FAIL` line, with exit code 0 or 1:

* The key count of both sides, with the count of each type.
* The number matched exactly, and the number expired.
* The number missing from the target, only on the target, of a different type, of different content, of a different time
  to live, of an unsupported type, and that could not be compared.
* The first 25 mismatches, each with its kind, the key name and a reason. The report file, if `-rrf` is given, holds
  every mismatch as a line of tab separated kind, key and reason, and then the summary.
* The source keyspace digest and the target keyspace digest, each 64 hexadecimal characters.

The keyspace digest covers every key name, key type and content, and not the time to live, in an order that does not
matter. When the verify passes the two are equal. Record them with the date of the migration. They are the same on every
run while the data is the same, so they can be recomputed at any later time against either server.

Verify passes only when there is nothing in any of the mismatch lists. A key of an unsupported type on the source fails
the verify, as it was never copied.

## Limits

* Cluster is not supported. A connection to a cluster is refused. Use a single primary, or the service name of Sentinel
  with the Sentinel endpoints, as in the connection string of the platform, and the CLI connects to the primary that
  Sentinel names.
* One logical database is copied, the `defaultDatabase` of each connection string.
* Streams, modules and hash field expiry are not supported, as described above.
* The source is read with the same commands as Redis. A server that has disabled `SCAN` is not supported.
