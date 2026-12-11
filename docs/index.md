---
layout: default
title: Welcome
nav_order: 1
---

<p align="center">
  <img src="banner.png" alt="Jube. Open-source agentic AI for transaction monitoring. Just ask Jooby." width="100%">
</p>

# Jube

**Open-source agentic AI for transaction monitoring. “Just ask Jooby.”** Real-time AML and fraud monitoring, run by a
Herd of AI agents called Joobriks, with outcomes a regulator can follow.

**Ask Jooby.** No menu to learn, no query language, no ticket to raise. Type the question the way you'd ask a colleague,
and the Herd does the legwork, showing every step. 150+ Joobriks across five domains, 700+ real platform functions, and
every step validated by the platform before anything reaches you.

**The platform underneath.** Jube was real-time transaction monitoring long before Jooby arrived. Every Joobrik stands
on it, and all of it is in the open: explainable ML, hybrid detection (rules, velocity and sanctions, plus supervised
and unsupervised ML), real-time and horizontally scalable, case management, a rule builder compliance can edit,
cloud-native and multi-tenant, on your infrastructure with no lock-in.

## Quickstart

With Docker installed, Jube is a copy and paste away. It builds from source, so give the first start a few minutes.

```bash
git clone https://github.com/jube-home/aml-fraud-transaction-monitoring
cd aml-fraud-transaction-monitoring
export DockerComposePostgresPassword='IMPORTANT:_ChangeThisKey_SuperSecretPasswordToChangeForPg'
export DockerComposeProcessEnginePassword='IMPORTANT:_ChangeThisKey_SuperSecretPasswordToChangeForTheProcessEngine_1'
export DockerComposeJWTKey='IMPORTANT:_ChangeThisKey_et8WMyVE3qE0Fxie4dDMGMGLf5nOFaVjQ1UmLQ8L0ouKJoN8ADRaXmcWU1DpeoAu0njC4F4ASCxreCgucaM85dHKV4vIZa3zzDqkkrAzRdAd3sTtXRLhj1U3GPUA9BEL_UsingThisKeyIsDangerous'
export DockerComposeApiHmacKey='IMPORTANT:_ChangeThisKey_et8WMyVE3qE0Fxie4dDMGMGLf5nOFaVjQ1UmLQ8L0ouKJoN8ADRaXmcWU1DpeoAu0njC4F4ASCxreCgucaM85dHKV4vIZa3zzDqkkrAzRdAd3sTtXRLhj1U3GPUA9BEL_UsingThisKeyIsDangerous'
export DockerComposePasswordHashingKey='IMPORTANT:_ChangeThisKey_et8WMyVE3qE0Fxie4dDMGMGLf5nOFaVjQ1UmLQ8L0ouKJoN8ADRaXmcWU1DpeoAu0njC4F4ASCxreCgucaM85dHKV4vIZa3zzDqkkrAzRdAd3sTtXRLhj1U3GPUA9BEL_UsingThisKeyIsDangerous'
export DockerComposeElementSymmetricEncryptionKey='IMPORTANT:_ChangeThisKey_et8WMyVE3qE0Fxie4dDMGMGLf5nOFaVjQ1UmLQ8L0ouKJoN8ADRaXmcWU1DpeoAu0njC4F4ASCxreCgucaM85dHKV4vIZa3zzDqkkrAzRdAd3sTtXRLhj1U3GPUA9BEL_UsingThisKeyIsDangerous'
export DockerComposeEnableAskJooby=False
export DockerComposeAskJoobyApiKey='OPTIONAL_IMPORTANT:_ChangeThisKey_et8WMyVE3qE0Fxie4dDMGMGLf5nOFaVjQ1UmLQ8L0ouKJoN8ADRaXmcWU1DpeoAu0njC4F4ASCxreCgucaM85dHKV4vIZa3zzDqkkrAzRdAd3sTtXRLhj1U3GPUA9BEL_UsingThisKeyIsDangerous'
docker compose up -d
```

1. **Change every value.** They are placeholders, not defaults. Make each key at least as long as the
   example. [What each key does](Concepts/EnvironmentVariables/index.md).
2. **Open [localhost:5001](http://localhost:5001).** Sign in as `Administrator / Administrator` and change it on first
   login.

**Want Ask Jooby?** OpenRouter is the default provider, but it can be changed to any OpenAI-compatible endpoint.
Put $20 on an OpenRouter account, paste in your key as `DockerComposeAskJoobyApiKey`, set
`DockerComposeEnableAskJooby=True`, and Ask Jooby is alive.

**Ready for production?** The single-node stack is for evaluation; [Jube Cluster](GettingStarted/DeployingWithJubeCluster/index.md) takes the same platform to
scale. It is a highly available, quorum-based Docker Swarm cluster: multiple Jube instances behind HAProxy,
PostgreSQL under Patroni and a Redis cache with replicas under Sentinel, failing over automatically. Add capacity as volume grows, update
online one member at a time, and recover to any point in time from continuous WAL archiving.

**Upgrading from version 1?** [Upgrading from version 1 to version 2](GettingStarted/Upgrading/index.md) lists what changes for a deployment that is running version 1, what to do first and how to check it.

**Testing it by hand?** The [Manual Testing Guide](Developers/Testing/ManualTestingGuide.md) takes you from a rebuild to an ordered checklist of what to click and what to expect.

## Licence

[AGPLv3](https://github.com/jube-home/aml-fraud-transaction-monitoring/blob/master/LICENSE).
