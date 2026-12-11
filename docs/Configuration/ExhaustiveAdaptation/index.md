---
layout: default
title: Exhaustive Adaptation
nav_order: 5
has_children: true
parent: Configuration
---

## Monitoring threshold

It is set in the band at the top of the adaptation's page, by a holder of permission 16, at any stage of training. The monitoring threshold is the score at or above which the score of the adaptation counts as a breach. Empty means 0.5. A change is a new version which, where approvals are required, has to be approved before the engine uses it, from the next model synchronisation. Activation Rules read the breach as `ThresholdBreach`, as described in [Governing and Monitoring a Model](../Models/GoverningAndMonitoring/index.html).

## Governance and monitoring

An Exhaustive adaptation carries its own governance statement and score drift checks. Open them with the Governance and monitoring button on its record, or from the Governance card of its model, as described in [Governing and Monitoring a Model](../Models/GoverningAndMonitoring/index.html).
