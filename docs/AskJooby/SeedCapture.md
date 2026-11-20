---
layout: default
title: Capturing a conversation as a seed
nav_order: 25
parent: Ask Jooby
---

# Capturing a conversation as a seed

## The situation

A seeded conversation is training material placed in the demonstration tenant by a migration. It has to be real, so it is captured from a conversation that was actually run, not written by hand. This page is for a developer who has a good conversation, on a live Jooby or in the golden ask runner, and wants it to ship with the product. The exporter is `Jube.Migrations/SeedTools/capture_to_seed.py` and needs only Python 3.

## What a seed records

Every seeded conversation has a row in `AskJoobySeedProvenance` that says how it was produced. **Mode** is 1 for a live model, 2 for a stub endpoint that speaks the model protocol and 3 for a scripted model. **RagBuild** names the documentation corpus the answers were grounded in, as the chunk count and a short hash of the chunk hashes, so that a seed made while the corpus was stale can be found and replaced after the corpus is rebuilt. A scripted seed is never presented as live: the transcript, the tool calls, the plan, the delegations, the stop reason and the health grade are the real turn path, but the words of the model's replies came from a script.

## Capture from a database

1. Find the conversation Guid in `AskJoobyConversation`.
2. Run the capture command against a database that holds it, giving the seed key, the area, the mode and the corpus build:

```
python3 Jube.Migrations/SeedTools/capture_to_seed.py capture --psql "docker exec -i <container> psql -U <user> -d <db>" --conversation-guid <guid> --seed-key cases.my-example.r1 --area cases --mode live --rag-build rag-117683:43c9b917d739 --out captures/cases.my-example.r1.json
```

The capture file holds the conversation, its messages, runs, tool calls, model calls, cost, routing and turn events as they are stored. The golden ask runner writes the same format when `JubeGoldenCaptureDirectory` is set (see [Golden asks](GoldenAsks.md)).

## Export to a migration

```
python3 Jube.Migrations/SeedTools/capture_to_seed.py export captures --version 2026112008100000 --class-name SeedAskJoobyConversationsExample --out Jube.Migrations/Branches/DemonstrationSeed/SeedAskJoobyConversationsExample.cs
```

The migration is a normal one in house style: an empty `Down`, written for the demonstration tenant, created by `Administrator`, with the conversation Guid derived from the seed key so that a second run finds the conversation it already placed and does nothing. Timestamps are written relative to the moment the migration runs, so the conversation and its runs appear recent and keep their spacing.

## What the exporter refuses

It refuses a capture that is not from the demonstration tenant, that is owned by a user who is not one of the seeded users, that has no mode or no corpus build, or that fails the scrub check, which looks for email addresses other than `example.invalid`, bearer tokens, API keys, JSON web tokens, private keys and password assignments. It does not alter demonstration data, because that is what the seed is meant to show.

## Replacing a seed

Never edit a shipped migration. To replace a seed, for example after the corpus is rebuilt, capture again under the next revision of the key (`.r2`) and export with `--supersedes cases.my-example.r1`. The new migration logically deletes the old conversation and its provenance row, because the application role has no DELETE, and places the new one. Conversations are retained for regulatory compliance and are never added to erasure.
