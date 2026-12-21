---
layout: default
title: Benchmarks
nav_order: 12
parent: Developers
---

# Benchmarks

Measured behaviour of the components Jube depends on, with the conditions of each measurement, so that a deployer can
repeat it on their own hardware. The figures compare configurations on one machine. They are not a capacity guarantee.

## Garnet tiered storage, a study of an unsupported option

This is a study of an option that is not supported. Redis is the only supported Resp server, and nothing here is a
deployment instruction. Garnet is an ambition of the platform, described
under [Garnet](../../Concepts/Architecture/index.html#garnet), because its tiered storage would let the cache payload,
invoke idempotency records and [message queue](../../Concepts/Architecture/index.html#message-queues) bodies, which are
strings, spill to disk. The measurements are kept as the evidence of why it is not supported: the store log of Garnet
grows with every string value written, whether or not the value is deleted later, and in the measurements below neither
compaction nor record revivification could shrink it. Compaction failed with a `NullReferenceException` and stopped
further checkpoints, and revivification lost data. Redis holds every key in memory under `maxmemory` with
`maxmemory-policy noeviction`, so size the memory of the Resp server for the whole of the longest outage the message
queues are to ride out (about 14 KB for each transaction held while the database is down, on every node holding the
data).

The study is of Garnet started with `--storage-tier`, by which string values that do not fit in memory are held on disk;
without it Garnet discards data silently once it is full. Lists, hashes, sets and sorted sets, the queue lists of
message ids among them, are objects and stay in memory.

### Version and settings

Garnet 2.2.10. The defaults below are those reported by `GarnetServer --help` and `defaults.conf` of that version.

| Setting                      | Default | Effect                                                                                                                                           |
|------------------------------|---------|--------------------------------------------------------------------------------------------------------------------------------------------------|
| `-m`, `--memory`             | `16g`   | Memory of the main log, strings and objects together. Not a limit on the memory of the process.                                                  |
| `-p`, `--page`               | `16m`   | Size of a page of the log.                                                                                                                       |
| `-s`, `--segment`            | `1g`    | Size of each file of the log on disk.                                                                                                            |
| `-i`, `--index`              | `128m`  | Size of the hash index. Every key has an index entry in memory, whether or not its value is on disk.                                             |
| `--index-max-size`           | not set | Size to which the index may grow. Not set, the index does not grow.                                                                              |
| `--mutable-percent`          | `90`    | Share of the log memory in which records are updated in place.                                                                                   |
| `--readcache`                | off     | A separate cache of records read from disk, sized by `--readcache-memory` (`1g`).                                                                |
| `--compaction-type`          | `None`  | How old files of the log are reclaimed. `Lookup` keeps live records. `Shift` discards them.                                                      |
| `--compaction-max-segments`  | `32`    | Number of log files above which compaction acts.                                                                                                 |
| `--compaction-freq`          | `0`     | Seconds between background compactions. At `0` compaction runs before a checkpoint.                                                              |
| `--compaction-force-delete`  | off     | Deletes compacted files without waiting for a checkpoint, which can lose data on recovery.                                                       |
| `--aof-memory`               | `128m`  | Memory buffer of the append only file.                                                                                                           |
| `--aof-segment-size`         | `1g`    | Size of each file of the append only file.                                                                                                       |
| `--aof-size-limit`           | not set | Size of the append only file at which a checkpoint is taken and the file truncated. Not set, it grows without limit until a checkpoint is taken. |
| `--index-overflow-threshold` | `300`   | Overflow of the index, as a percentage of its size, at which writes are refused.                                                                 |
| `--repl-sync-timeout`        | `5`     | Seconds allowed for the operations by which a replica synchronises.                                                                              |
| `--checkpoint-freq`          | `0`     | Seconds between automatic checkpoints, `0` being none.                                                                                           |

### Flags of the study

The flags of the Garnet service that the study ran, in addition to `--storage-tier`, `--logdir`, the append only file
and recovery:

| Profile                           | Flags                                                                                            |
|-----------------------------------|--------------------------------------------------------------------------------------------------|
| `docker-compose.yml`              | `-m ${RespMemory:-2g} --aof-size-limit 8g --index-max-size 64g --index-overflow-threshold 10000` |
| `Jube.Cluster/docker-compose.yml` | `-m ${RESP_MEMORY:-8g} --index-max-size 64g --index-overflow-threshold 10000`                    |

`-m` is to be about half of the memory available to Garnet. Strings move to disk by themselves beyond it. Lists, hashes,
sets and sorted sets have to fit within it, and the index is memory beyond it. `-m` does not spill by itself on a node
that cannot hold its value: the default of `16g` needs about 32 GB.

### Test conditions

| Item           | Value                                                                                                                                                                           |
|----------------|---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Machine        | AMD Ryzen AI 7 PRO 450, 16 threads, 90 GB of memory, NVMe disk (WD_BLACK SN850X, encrypted), Linux 7.3, Docker 29.9                                                             |
| Container      | One Garnet node, memory limit 6 GB with no swap (12 GB for the in memory baseline)                                                                                              |
| Server flags   | `--storage-tier --logdir /data --checkpointdir /data --aof --aof-commit-freq 1000 --recover --object-scan-count-limit 10000 --minthreads 4`, plus the flags of the profile      |
| Dataset        | 2,000,000 strings of 1,638 bytes and 800,000 of 5,017 bytes, 7.3 GB of random values (baseline: 600,000 and 200,000, 2 GB)                                                      |
| Load generator | A .NET 10 console program using StackExchange.Redis 2.11.8, on the same machine, 4 connections, 64 operations in flight                                                         |
| Hot reads      | Random keys among the last written (50,000 of 1.6 KB, 20,000 of 5 KB)                                                                                                           |
| Cold reads     | Random keys among the first written (1,000,000 of 1.6 KB, 400,000 of 5 KB)                                                                                                      |
| Queue pattern  | 300,000 messages, bodies alternately 1.6 KB and 5 KB. Enqueue: `MULTI`, `SET` body, `RPUSH` id, `EXEC`. Drain in batches of 1,000: `LMOVE`, `MGET`, then `MULTI`, `DEL`, `EXEC` |

The machine was shared with other work, the load average (given in the tables) ranging from 1 to 18. Differences of less
than about a factor of 1.5 between two profiles are within the noise: the same `-m 1g` profile gave 148,000 and 222,000
hot reads a second in two runs. The operating system's file cache was not dropped, so a cold read here is a read of a
record that Garnet no longer holds in memory and not necessarily a read from the disk. A slower disk, or a network
volume, gives slower cold reads.

### Reads and writes

Thousands of operations a second, with the 99th percentile in milliseconds in brackets. The median was between 0.2 and
0.6 ms in every cell. Reads are from the second of two rounds of 8 seconds.

| Profile                              | Load | Hot GET 1.6 KB | Cold GET 1.6 KB | Hot GET 5 KB | Cold GET 5 KB | SET 1.6 KB | SET 5 KB  |
|--------------------------------------|------|----------------|-----------------|--------------|---------------|------------|-----------|
| Baseline, everything in memory       | 3    | 254 (0.9)      | 245 (0.9)       | 147 (1.3)    | 138 (1.4)     | 244 (0.8)  | 130 (2.8) |
| `-m 512m`                            | 4    | 145 (1.6)      | 137 (1.7)       | 91 (2.3)     | 86 (2.3)      | 157 (1.6)  | 86 (5.5)  |
| `-m 1g`                              | 1    | 222 (0.8)      | 228 (0.8)       | 162 (1.1)    | 134 (1.2)     | 242 (0.7)  | 130 (2.5) |
| `-m 3g`                              | 18   | 177 (1.2)      | 162 (1.2)       | 101 (1.7)    | 101 (1.7)     | 178 (1.0)  | 94 (2.9)  |
| `-m 1g`, read cache 512 MB           | 2    | 205 (1.3)      | 158 (1.6)       | 118 (1.7)    | 95 (2.2)      | 179 (1.1)  | 86 (4.5)  |
| `-m 1g`, compaction at checkpoint    | 3    | 249 (0.8)      | 221 (0.9)       | 174 (1.0)    | 128 (1.4)     | 210 (2.0)  | 129 (2.6) |
| `-m 1g`, compaction every 30 seconds | 2    | 165 (1.4)      | 161 (1.2)       | 104 (1.7)    | 50 (3.0)      | 191 (0.9)  | 96 (3.1)  |

In the first round after loading, cold reads were slower: 96,000 to 171,000 a second for 1.6 KB (99th percentile 1.4 to
2.6 ms) and 66,000 to 107,000 for 5 KB, in the two `-m 1g` runs.

### Queue pattern, memory and disk

| Profile                               | Enqueue a second (p99 ms) | Drained a second | Process memory after load | Disk after load | Disk after the queue runs |
|---------------------------------------|---------------------------|------------------|---------------------------|-----------------|---------------------------|
| Baseline, everything in memory (2 GB) | 76,000 (4.9)              | 51,000           | 2.3 GB                    | 2.1 GB          | 10.7 GB                   |
| `-m 512m`                             | 64,000 (9.7)              | 32,000           | 0.9 GB                    | 13.7 GB         | 21.1 GB                   |
| `-m 1g`                               | 96,000 (6.0)              | 48,000           | 1.4 GB                    | 13.2 GB         | 23.5 GB                   |
| `-m 3g`                               | 77,000 (6.8)              | 32,000           | 3.5 GB                    | 11.4 GB         | 19.4 GB                   |
| `-m 1g`, read cache 512 MB            | 71,000 (9.0)              | 42,000           | 1.4 GB, 2.0 GB after use  | 13.2 GB         | 20.9 GB                   |
| `-m 1g`, compaction at checkpoint     | 92,000 (6.5)              | 46,000           | 1.4 GB                    | 13.2 GB         | 15.2 GB                   |

Process memory was about `-m` plus 0.4 GB with 2.8 million keys.

### Space reclaimed

7.3 GB of values were written, occupying 13.1 GB of disk, then every key was deleted and checkpoints taken with
`BGSAVE`.

| Flags                                                        | After load | After delete, no checkpoint | After checkpoint |
|--------------------------------------------------------------|------------|-----------------------------|------------------|
| `-m 1g`                                                      | 13.1 GB    | not freed                   | 7.3 GB           |
| `-m 1g --compaction-type Lookup --compaction-max-segments 4` | 13.1 GB    | not freed                   | 4.2 GB           |

Deleting a key frees no disk. A checkpoint truncates the append only file. Only compaction removes old files of the log,
and it keeps up to `--compaction-max-segments` of them, so that at the default of 32 nothing is removed until the log
passes 32 GB. Without `--aof-size-limit`, `--checkpoint-freq` or a `BGSAVE`, no checkpoint is taken and neither happens.

### Integrity and failure

* In every tiered profile all values read back byte for byte, before and after a `kill -9` and restart, and no queued id
  was without its body.
* `kill -9` five seconds after 200,000 enqueues lost nothing, in four runs. `kill -9` immediately after a burst of
  enqueues lost the newest of them, up to about 93,000 messages, being those acknowledged within the last second or so
  and not yet committed under `--aof-commit-freq 1000`.
* With `-m` at its default of `16g` in a container limited to 6 GB, the server raised `OutOfMemoryException` after about
  4.3 GB of values and refused writes, in three runs of three. In the one run in which load continued, it stopped
  answering and exited with a segmentation fault. Acknowledged values read back after a restart with `-m 1g` (checked in
  the other two runs). The .NET runtime limits its heap to 75% of the memory limit of the container, so `--storage-tier`
  does not protect a node whose `-m` is more than the container can hold.

### The single compose file flags

The flags of `docker-compose.yml` with `-m 2g`, in a container limited to 6 GB, the machine under heavy other load (load
average 26 to 36), so the rates are far below those of the tables above and are not to be compared with them. 2,200,000
values of 5 KB, 2,000,000 of 1.6 KB and a further 200,000 of 5 KB were written, about 15 GB.

| Measure                                         | Result                                                     |
|-------------------------------------------------|------------------------------------------------------------|
| Moved to disk without any action                | Yes: process memory 2.4 to 2.7 GB, disk 20.5 GB after load |
| Hot GET 1.6 KB / 5 KB, second round             | 46,000 / 42,000 a second, p99 12 ms                        |
| Cold GET 1.6 KB / 5 KB, second round            | 37,000 / 26,000 a second, p99 15 to 17 ms                  |
| Enqueue / drain, 300,000 messages               | 30,000 / 22,000 a second                                   |
| Values read back, also after `kill -9`          | All, byte for byte                                         |
| Append only file                                | Truncated by a checkpoint after passing 8 GB               |
| Log on disk after every key but 200,000 deleted | Not reduced: 23 GB                                         |

Deleting a key frees no disk. A checkpoint truncates the append only file. Nothing here removes old files of the log, so
the volume has to be sized for all that is written to disk, and watched.

Compaction (`--compaction-type Lookup --compaction-max-segments 8`) does remove them and is not enabled. With it, two
runs of the same workload raised `NullReferenceException` inside compaction, after which no checkpoint completed,
`BGSAVE` answered that one was already in progress and the append only file was no longer truncated; one further run
never reclaimed disk. Other runs reclaimed it without error. Values read back in all of them.

### Disk growth in steady state

The pattern of the application, drained as fast as it is filled: for each message `SET` of a 1.6 KB payload, `SET` of a
body (1.6 or 5 KB) with `RPUSH` of its id, `DEL` of the payload 100,000 messages earlier, and `LMOVE`, `MGET` and `DEL`
by the consumer, with never more than 4,000 messages queued. Flags of `docker-compose.yml`, `-m 2g`, 3,000,000 messages:

| After     | Log on disk | Log address written to | Append only file | Checkpoints |
|-----------|-------------|------------------------|------------------|-------------|
| 1,000,000 | 3.4 GB      | 5.5 GB                 | 5.8 GB           | none yet    |
| 2,000,000 | 8.2 GB      | 10.6 GB                | 2.8 GB           | 2.0 GB      |
| 3,000,000 | 13.0 GB     | 15.6 GB                | 8.1 GB           | 2.0 GB      |

The log grows by 5.0 GB for each million messages and is not reused, although no more than a few hundred megabytes are
live. A deleted body is written to disk with the rest of its page even when it was consumed at once. The append only
file is bounded by `--aof-size-limit`, having been seen at up to 9.7 GB with a limit of 8 GB, and the checkpoints by
`-m`.

### Revivification

Revivification (`--reviv`, or `--reviv-bin-record-sizes` with `--reviv-bin-record-counts`) reuses the space of deleted
records while they are still in the mutable part of memory; records already on disk are not reused. It slowed the growth
of the log, to about 0.5 GB per million messages with `--reviv` and to nothing with larger bins (sizes
`64,128,256,512,1024,1704,2048,4096,5120,8192,16384`, 65,536 records each). **It is not enabled, because live values are
lost on restart.**

After `kill -9` and restart with 300,000 messages, `-m 512m` and `--aof-size-limit 512m`, 50,000 payloads should be
present and the deleted ones absent. Values lost from before the last two seconds of writing:

| Kill                      | Without revivification | `--reviv`                    | Larger bins                 |
|---------------------------|------------------------|------------------------------|-----------------------------|
| 10 s after the last write | none in 7 of 7         | 233 to 50,000 in 3 of 5 read | 43,951 and 48,626 in 2 of 3 |
| During writing            | none in 3 of 3         | none in 3 of 3               | 12 and 41 in 2 of 3         |

In the worst run with `--reviv` the replay of the append only file failed with a `NullReferenceException`, all 50,000
live payloads were lost and 24,159 deleted ones came back. In two further runs with `--reviv` the server connection was
lost while the values were being read back after the restart. No value was read with wrong content. With 3,000,000
messages and the flags of `docker-compose.yml`, 56,987 of 100,000 payloads were lost with `--reviv` and 99,440 with the
larger bins, without any error in the log. During writing, every configuration also loses up to about the last second of
acknowledged writes, which is the append only file commit interval.

### Key index

`--index-max-size 64g` allows the index to double as it fills, to about four billion keys at about 16 bytes a key. It
takes no memory until it grows.

| Check                                                                                  | Result                                                     |
|----------------------------------------------------------------------------------------|------------------------------------------------------------|
| 40,000,000 tiny keys written from a 16 MB index (`--index-resize-freq 1` for the test) | Grew five times to 512 MB, no write refused, all read back |
| 80,000,000 keys from the default 128 MB index, then `kill -9`, with both index flags   | Grew to 1 GB, all read back before and after the restart   |
| The same restart without `--index-overflow-threshold 10000`                            | Server started, 27,575,343 of 80,000,000 keys missing      |

The last row is why the two flags go together. On replay of the append only file the index does not grow, and at the
default threshold replay stops once the starting index is full, with only a `AofProcessor.RecoverReplay` line in the
log. With the threshold at 10,000 a starting index of 128 MB holds about a billion keys during replay. Replay with long
chains is slower: 50 seconds for 80,000,000 keys.

### Cluster

One primary and one replica, 2,400,000 values of 5 KB, with `-m 2g`:

| Flags                                     | Replica restarted                           | Replica with an empty volume | Takeover and read back |
|-------------------------------------------|---------------------------------------------|------------------------------|------------------------|
| `-m` only                                 | Synchronised in 39 s                        | Synchronised in 40 s         | All values             |
| `-m` and both index flags                 | Synchronised in 68 s                        | Synchronised in 67 s         | All values             |
| Also `--aof-size-limit 8g` and compaction | Failed: `RetrieveStoreCheckpoint` timed out | Not reached                  | Not reached            |

For this reason the cluster sets neither a limit on the append only file nor compaction.

### Not covered

More than one replica, a longer `--repl-sync-timeout`, failover under load, a cold or network disk, collections larger
than `-m`, an index beyond 1 GB, billions of keys, `--page`, `--mutable-percent`, and runs of more than a few minutes.

### Reproducing

1. Start the pinned image with a memory limit (`docker run --memory 6g --memory-swap 6g`), a named volume on `/data`,
   the server flags above and the flags of the profile.
2. Write the dataset with pipelined `SET`, deriving each value from its key so that it can be checked.
3. Time `GET` over the hot and cold ranges and `SET` over the hot range, twice, then run the queue pattern.
4. Read every value back with `MGET`, `docker kill` the container during a backlog, start it again on the same volume,
   drain and read back again. Record the number of ids drained.
5. Read process memory from `VmRSS` and disk from `du` on `/data`, before and after deleting every key, then after
   `BGSAVE`.

## Ask Jooby model benchmark, the method

The benchmark of the models Ask Jooby can run on is administered
from [Administering Ask Jooby](../../AskJooby/Administering/ModelBenchmark.md). This section is the method, so that a
figure can be repeated.

A model profile holds the endpoint and model. A compatibility check runs 19 probes against it (the blocking ones being
the seven the main chat role needs) and a benchmark runs the golden asks of `golden-asks.json` through the real agent
with the model of the profile. Both are carried out by a background job that claims a pending run, heartbeats while it
works and is swept when its node stops, and both can be cancelled by the same mechanism the first responder run uses.
Each ask is scored by the golden ask judge; asks lost to provider errors are classified and counted apart, never as
failures of the model. Runs are comparable only when their corpus hash and documentation build agree with the baseline
run.

### Viability score, version 1

`BenchmarkViabilityScore` computes one figure of capability relative to the baseline run from stored results; nothing is
stored but the results, so the weights can change without a run. A failed blocking compatibility probe gives 0 and names
the probe. Without a baseline run there is no score. Each component is the candidate as a ratio of the baseline, clamped
to 0-100, and the score is the weighted mean of the components present.

| Component        | Weight | Ratio                                                                                                                                 |
|------------------|--------|---------------------------------------------------------------------------------------------------------------------------------------|
| Tool recall      | 50     | candidate tool recall over baseline tool recall                                                                                       |
| Tool correctness | 20     | tool recall divided by one plus wasted calls per ask and one plus unexpected write calls, candidate over baseline                     |
| Reliability      | 15     | (one less flake rate) times (one less the share of asks lost to errors), candidate over baseline                                      |
| Efficiency       | 10     | mean of baseline tokens per ask over candidate tokens per ask and one plus baseline wasted calls over one plus candidate wasted calls |
| Latency          | 5      | baseline median time over candidate median time, left out when either is absent                                                       |

The band is the Wilson interval at 95 percent of the candidate tool recall, carried through the score with the other
components held; with fewer than 20 scored asks the result is flagged as too few asks. The weights and the minimum are
constants of `BenchmarkViabilityWeights`, and a test pins that the weights sum to 100.
