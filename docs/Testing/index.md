---
layout: default
title: Testing
nav_order: 9
has_children: true
---

# Testing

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

Service tests normally run as the superuser that owns the test database, which ignores grants. The tests of Preservation and of the Process services run their system under test as the restricted application role instead when `JubeTestApplicationConnectionString` names a login with that role's grants: the role holds SELECT, INSERT and UPDATE on every table and no DELETE, exactly as `Jube.Cluster/database.sh` creates it, so a physical delete the application is not allowed to run fails the test with SQLSTATE 42501 as it would in a deployment. `Jube.Tests/Infrastructure/DatabaseFixture/RestrictedApplicationRole.sql` applies the grants to a migrated test database, `JubeTestConnectionString` stays the superuser that seeds data and cleans up, and `JubeTestApplicationConnectionString` is the same database as the restricted login. The script also carries a short, commented list of tables outside the process feature that a Preservation import still deletes from physically (the approval history and the exhaustive dataset tables); each is a known defect, granted only so the rest of an import can be tested as the restricted role, and a line is to be removed when its table is made to delete logically.

The catalogue is kept exact by the suite itself: `TestDocumentationTests` fails the build when a test exists without a
row in these tables, when a documented test no longer exists, or when a class is documented on more than one page.
