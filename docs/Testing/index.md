---
layout: default
title: Testing
nav_order: 9
has_children: true
---

# Testing

To test the platform by hand, start with the [Manual Testing Guide](ManualTestingGuide.md): how to rebuild and start, who to sign in as, and an ordered checklist with the expected result of each step.

A catalogue of the automated test suite, grouped by platform area. Each page covers one area, with a table per test
class listing every test and what it verifies. The catalogue is a statement of behaviour as much as of coverage: a test
named here is a guarantee the platform makes, so the tables double as a fine-grained functional specification of the
areas they cover.

Each class entry states the fully qualified test class, the number of tests, and where applicable the test category and
the xunit collection. A Kind of Fact is a single scenario; Theory is data-driven and runs once per supplied case, so the
real execution count is higher than the number of rows.

The categories partition the suite by the infrastructure a test needs. Unit tests run against no external services.
Service tests run against a real Postgres database and, where relevant, a real Redis cache. PenTest tests exercise the
running HTTP surface adversarially. AskJooby tests cover the agent layer, and Volume tests exercise bulk data paths.

Every test class carries a Category, on itself or on a base class, because the continuous integration filters select by category and a class with none runs in no gate; `TestClassCategoryConventionTests` fails when a concrete test class has none. Tag a class Unit when it needs no database, Redis, network or external program, and Service otherwise.

Service tests normally run as the superuser that owns the test database, which ignores grants. The tests of Preservation and of the Process services run their system under test as the restricted application role instead when `JubeTestApplicationConnectionString` names a login with that role's grants: the role holds SELECT, INSERT and UPDATE on every table and no DELETE, exactly as `Jube.Cluster/database.sh` creates it, so a physical delete the application is not allowed to run fails the test with SQLSTATE 42501 as it would in a deployment. `Jube.Tests/Infrastructure/DatabaseFixture/RestrictedApplicationRole.sql` applies the grants to a migrated test database, `JubeTestConnectionString` stays the superuser that seeds data and cleans up, and `JubeTestApplicationConnectionString` is the same database as the restricted login. The script grants no DELETE at all, as `database.sh` does, and `NoPhysicalDeleteByApplicationRoleConventionTests` fails if either script grants it to the application role or if any application code outside the documented erasure and retention purge code issues a DELETE, in LINQ or raw SQL.

The catalogue is kept exact by the suite itself: `TestDocumentationTests` fails the build when a test exists without a
row in these tables, when a documented test no longer exists, or when a class is documented on more than one page.
