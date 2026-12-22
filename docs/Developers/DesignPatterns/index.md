---
layout: default
title: Enterprise Application Patterns
nav_order: 3
parent: Developers
---

# Patterns of Enterprise Application Architecture in Jube

Martin Fowler's *Patterns of Enterprise Application Architecture* (Addison-Wesley, 2002, ISBN 978-0-321-12742-6, ISBN-10
0-321-12742-0) names the recurring arrangements of business software: how it is layered, how objects reach a database,
how concurrent changes are kept apart. Jube uses many of them, and naming them is a quick way into the code for a person
who validates or extends the platform. This page says how Jube applies each, in its own words; the book is the place to
read what the patterns are.

## Layering

| Pattern                        | How Jube applies it                                                                                                                                                                                                                                                                                             |
|--------------------------------|-----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Service Layer                  | `Jube.Service` holds every operation the platform can perform. Endpoints, background jobs, process steps and Ask Jooby tools all call the same service, so permission checks, validation and auditing happen once, wherever the request came from. See [Service Layer and DTO Model](../ServiceLayer/index.md). |
| Remote Facade                  | The API endpoints are a thin face over the services: they authenticate, accept a request as JSON or MessagePack, call one operation and translate the result into a status code.                                                                                                                                |
| Data Transfer Object           | `Jube.Dto` holds the shapes that cross the wire. They also carry the layout the forms of the user interface are drawn from, so a screen and the API cannot drift apart.                                                                                                                                         |
| Separated Interface and Plugin | The code that calls does not depend on the code that does. Process steps are executors chosen by topic, and a multi-factor provider sits behind an interface, as do inline scripts and the model protocols.                                                                                                     |

## Reaching the database

| Pattern                                | How Jube applies it                                                                                                                                                                                           |
|----------------------------------------|---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Repository                             | One class in `Jube.Data/Repository` for each table, holding the reads and writes of that table, scoped to the tenant of the caller.                                                                           |
| Query Object                           | A read or write that spans tables lives in `Jube.Data/Query` as an object named for what it asks. The filters built in the user interface are also turned into queries, with the values passed as parameters. |
| Data Mapper                            | The classes in `Jube.Data/Poco` are mapped to tables by LINQ to DB. The same classes state the schema, which is how the [schema pages](../../Schema/index.md) are produced without a database.                |
| Identity Field and Foreign Key Mapping | Rows have an integer identity, with a Guid beside it where a thing must keep its identity as it moves between installations.                                                                                  |
| Metadata Mapping                       | The column types, comments, indexes and constraints are written as attributes on the mapped classes and checked against the migrations.                                                                       |

Jube adds one rule of its own that the book does not name: rows are deleted logically, with who and when, and the
application's database account cannot delete them.

## Keeping concurrent work apart

| Pattern                  | How Jube applies it                                                                                                                                                                                                                             |
|--------------------------|-------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Optimistic Offline Lock  | Records carry a version and earlier versions are kept. Where a save states the version it read, as for Ask Jooby settings and prompt additions, a change somebody else made in the meantime is refused with status 409 rather than overwritten. |
| Pessimistic Offline Lock | A case is locked to the person working it, so that two analysts do not decide it at once. A supervisor may break a stale lock.                                                                                                                  |
| Coarse-Grained Lock      | Claiming a process task locks its case, so one lock covers the case and the work upon it.                                                                                                                                                       |

## Sessions, boundaries and test doubles

| Pattern              | How Jube applies it                                                                                                                                                                         |
|----------------------|---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Client Session State | The session is a signed token held by the client, so any node can serve any request. The server keeps the means to revoke it. See [Authentication](../../Concepts/Authentication/index.md). |
| Gateway              | Access to Postgres and the RESP cache goes through wrappers that retry and recover, so a failover is handled in one place.                                                                  |
| Service Stub         | The platform carries mock endpoints standing in for outside systems, such as a second factor or a scoring model, switched off unless asked for.                                             |

## Where Jube departs

* **Domain Model.** Behaviour is not mainly placed on rich domain objects. The model that evaluates a transaction is
  configuration, compiled into code and run in memory by the engine, and the services around it are closer to
  Transaction Script.
* **Unit of Work.** There is no general object that tracks changes and writes them at the end. Where several writes must
  succeed together a service opens a database transaction explicitly.
* **Server-side presentation.** There is no template or page controller in the server: the user interface is a single
  page application that reads the API.
