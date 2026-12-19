---
layout: default
title: Security and Users
nav_order: 8
parent: FAQ
---

# Security and Users

## Authentication

**Q: How does authentication work?**

A: Three schemes: username and password, Negotiate (Kerberos), and OAuth / OpenID Connect (authorization code with
PKCE). They are mutually exclusive, in that OAuth and Negotiate cannot both be on, and password login is disabled when
either is. Jube always issues its own JWT and session cookie, even after OAuth sign-in, and the OAuth user must match an
existing active user record; accounts are never auto-created. Offloading authentication to an identity provider via
OAuth is the strongly encouraged production posture, with MFA handled at the provider. Settings: `OAuthAuthentication`,
`OAuthAuthority`, `OAuthClientId`, `OAuthClientSecret`; set `UseForwardedHeaders` behind proxies.
See [Authentication](../Concepts/Authentication/index.html).

**Q: How do API keys work?**

A: Generated per user, shown once, and stored only as a hash with an HMAC checksum. The `X-API-KEY` header takes
precedence over the JWT and the cookie. Keys belonging to disabled or deleted users (or users whose role is deleted) are
rejected; revocations propagate immediately over the pub/sub of the cache, while a user deactivation takes effect within
about a minute as the key list reloads. A request authenticated by API key never mints a browser session cookie. JWT is
not intended for API integration, notwithstanding that the user interface is a fascia of the API, and the use of an API
key is encouraged.

**Q: Is MFA supported?**

A: Yes. A second step, presented in the Sign in page as Verification, can be added after Username and Password or
Negotiate sign-in, with two factors shipped: an RSA SecurID passcode, which is the default (with a mock endpoint for
development), and a code from an authenticator app (TOTP), which is offered for Username and Password sign-in only. The
factor sits behind an interface, so another can be added. Offloading to an identity provider via OAuth/SSO, with MFA
handled there, remains the recommended approach. See [Authentication Concepts](../Concepts/Authentication/index.html).

## Secrets and cryptography

**Q: How are passwords and secrets protected?**

A: Passwords are stored with Argon2 keyed by a secret. API keys and JWTs use HMAC-SHA256. Default keys must be changed
before production, and in production secrets are supplied as Docker secrets via the `[@Name@]` tokenised environment
variables. Per user, `WirePasswordHash` makes the browser send SHA-256 (password + username) instead of the plaintext
password, and the server hashes that again, with the lookup behaving identically for unknown usernames so it cannot be
used to enumerate accounts. The password can additionally be encrypted in the browser with RSA-OAEP
(`PasswordAsymmetricEncryption`).

**Q: Is there field-level encryption?**

A: Yes. AES string encryption is available in inline scripts, inline functions and Request XPath via
`ElementSymmetricEncryptionKey` (`ENCRYPTION_KEY` in the secrets init). It is intended for PII.
See [Field Level Encryption](../Concepts/FieldEncryption/index.html).

## Hardening

**Q: What security headers and protections are in place?**

A: A demonstration response-header table (X-Frame-Options, Referrer-Policy, Permissions-Policy, the Cross-Origin
policies and a CSP), long HSTS, secure cookies (`SecureHttpCookie`), per-IP login rate limiting, optional lockout
auto-expiry (`EnablePasswordLockoutReset`), an optional global HTTP rate limit (`EnableGlobalHttpRateLimit`, excluding
Invoke) shared between nodes through the cache (`RateLimitBackplane`), parser depth guards, and
a [Web Application Firewall](../Concepts/WebApplicationFirewall/index.html) layer that blocks SQL-injection-shaped input
with 403.

**Q: How do roles and permissions work?**

A: Users belong to roles. Permissions decide which menu items and functions a role is presented with, the server
refusing the rest regardless, and role assignments on entities (case workflows, models) isolate data. Role changes take
effect without a resynchronisation. Users, roles and permissions are maintained under Administration, then Platform,
then Security. See [Permissions](../Configuration/Administration/Permissions/index.html).

**Q: How was SQL injection addressed?**

A: Almost all data access goes through LINQ to DB with bind variables. The dynamic SQL paths (visualisation, the AI
assistant) use bind variables, read-only execution and a SELECT-only parser, and there is no switch with which that
parser can be disabled. The WAF blocks injection-shaped input before it reaches a handler.

**Q: How is the platform security-tested?**

A: An in-house automated penetration-testing suite, being a dedicated xUnit category of roughly 6,000 cases run against
a real Kestrel server and PostgreSQL, follows the OWASP API Security Top 10 (2023) and ASVS, with a generic every-route
layer plus targeted suites for authorisation (BOLA), mass assignment and dynamic SQL. It runs in CI on every pull
request into master, with a findings policy, and is complemented by an OWASP ZAP scan of a production-shaped stack on
the same pull requests, which fails the build on any unexplained finding of medium risk or above (with
`EnableMockEndpoints` set to False, as it should be in any production deployment).
See [Software Validations](../Developers/SoftwareValidations/index.html).

**Q: Is there any risk in the type names stored with a model topology?**

A: The stored topology of a trained network is read back with JSON type names, restricted by a binder to the assemblies
that ship with Jube, so a stored document cannot name an arbitrary type. The residual is that a person who can already
write to the database can alter the stored topology, which is also the power to alter the model itself; the database
account of the application and its backups are therefore to be protected as the model is.

**Q: Can our inspection devices read the traffic between the browser and Jube?**

A: Not as shipped: the user interface speaks MessagePack, which a device that inspects JSON cannot read. Set
`WireSerialisationMode` to `Json` and leave `WireEnvelopeEncryption` at `False`, and every request and response of the
interface is JSON. See [Wire Format](../Concepts/API/WireFormat/index.html).

**Q: What does envelope encryption protect against, and does it replace TLS?**

A: It does not replace TLS. With `WireEnvelopeEncryption` set to True, a load balancer or inspection device that ends TLS
and only observes sees ciphertext for the bodies. The path, query string, headers, cookies, sign-in, uploads, downloads
and event streams are not sealed, an attacker able to alter the traffic is not defended against, and a caller that sends
no envelope is still answered in the clear.

**Q: Why are requests refused after envelope encryption is turned on?**

A: A 400 means the envelope headers or body were at fault, the request time was more than five minutes from the server
clock, or the envelope was a repeat; a proxy that rewrites the path or query string causes this too. A 415 means the key
could not be unwrapped, as when nodes hold different key pairs, and a 503 that the Resp cache could not be reached.
Each 400 and 415 is written to the application log with the reason.

**Q: Is anything left in the browser after sign-out?**

A: The browser's HTTP cache keeps the wire schema, the form and grid models and the dashboard configuration of the
tenant, including tile names and the text of their queries, but no card values. Another user of the same browser profile
is not served it by the interface. Where it must not be on disk, turn on envelope encryption, which stores only the wire
schema, or clear the browser cache by policy.
