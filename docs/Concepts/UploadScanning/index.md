---
layout: default
title: Upload Scanning
nav_order: 9
parent: Security and Governance
grand_parent: Concepts
---

# Upload Scanning

Jube can have files scanned for malware as they come in. The scanner is not part of Jube. Jube sends the content to a
scanner over the network, either to a ClamAV daemon or to an ICAP gateway such as the one an organisation already runs,
and accepts the content only when the answer is that it is clean.

Scanning is controlled by one switch, `EnableUploadScan`, which is off by default. While it is off no scanner is
contacted, nothing is probed and nothing is recorded. The Docker Compose stack turns it on and runs a scanner beside
Jube.

## What is scanned

| Content                                                                                                    | Where                 |
|------------------------------------------------------------------------------------------------------------|-----------------------|
| Files attached to a case note or to case research, whether by a person or by an agent                      | Case page             |
| Ask Jooby attachments, being text, PDF, images and pasted content                                          | Ask Jooby             |
| Exhaustive training dataset uploads, CSV and JSON                                                          | Exhaustive datasets   |
| Sanctions lists uploaded by hand                                                                           | Sanctions loader page |
| Sanctions lists downloaded over HTTP or read from a directory by the loader                                | Sanctions loader      |
| The dataset files carried inside a preservation package, both when it is previewed and when it is imported | Preservation          |
| List value CSV files                                                                                       | Lists                 |
| Dictionary key and value CSV files                                                                         | Dictionaries          |
| Process and decision diagrams (BPMN and DMN)                                                               | Process definitions   |

The following are not files and are not scanned: transaction payloads sent to the invoke endpoints, typed imports such
as entity risk ratings and case report profiles, text entered into forms, files Jube itself generates, the results of
web searches handed to a model, and the Svirfd feed. The chunks of a preservation package are encrypted, so the package
is scanned after it is decrypted. A file stored before scanning was switched on is not scanned afterwards.

## What happens when a file is refused

Scanning fails closed. With the switch on, content that does not receive a clean verdict is not accepted, whatever the
reason, including a scanner that is down, still loading its signatures or misconfigured. The person uploading sees one
of three messages.

| Message                                                      | Reason                                                                              |
|--------------------------------------------------------------|-------------------------------------------------------------------------------------|
| The file was rejected by the malware scan.                   | The scanner found a threat, or an ICAP gateway blocked the content.                 |
| The file could not be scanned, so it was not accepted.       | The scanner could not be reached, did not answer in time or answered with an error. |
| The file is too large to be scanned, so it was not accepted. | The content is larger than `UploadScanMaxBytes`, or than the limit of the scanner.  |

Case files and Ask Jooby attachments show the second message for content too large to be scanned. A preservation package
says that a file inside it was rejected, or that the package could not be scanned, and nothing is imported. A sanctions
list refused by the loader is not parsed, its import is marked failed, and a file read from a directory is left where it
is.

The name the scanner gave a threat is not shown to the user or to an agent.

## Settings

Every setting is an [Environment Variable](../EnvironmentVariables/index.html) and is read on each scan, so an override
made on the environment settings page takes effect on the next upload. The probe interval is the exception, being read
at start.

`UploadScanProvider` chooses the protocol.

### ClamAv

Set `UploadScanHost` and, where the daemon does not listen on 3310, `UploadScanPort`. Jube sends the content with the
clamd `INSTREAM` command.

clamd has no authentication and no encryption. Keep it on a private network that only Jube can reach, never publish its
port, or put a TLS terminator in front of it and set `UploadScanTls`.

`UploadScanMaxBytes` must not exceed `StreamMaxLength` and `MaxFileSize` of the daemon, and the daemon should have
`AlertExceedsMax yes`. Without it a daemon can pass content that exceeds its own limits without having scanned it. The
default of 25 MiB matches the stock `StreamMaxLength`, which is smaller than the largest dataset upload and sanctions
list, so raise both together if those are to be accepted.

### Icap

Set `UploadScanProvider=Icap`, `UploadScanHost`, `UploadScanPort` where it is not 1344, and `UploadScanIcapService` to
the service path the gateway publishes. `UploadScanIcapMethod` selects `RESPMOD` or `REQMOD`. One connection is made per
scan, with no preview, and Jube sends `Allow: 204`.

Only status 204 is taken to mean clean. A 200 is always a refusal, because the gateway has changed or replaced the
content. A gateway that answers 200 with the unchanged content, rather than 204, refuses every upload; configure it to
honour `Allow: 204`. The request carries the file extension only, never the file name, the user or the address of the
client.

A gateway that asks for an API key can be sent one extra header, named by `UploadScanIcapHeaderName` with the value in
`UploadScanIcapHeaderValue`.

The ICAP client follows RFC 3507 and products differ, so validate it against your gateway before switching it on, by
uploading a clean file and the EICAR test file.

## Transport security and secrets

`UploadScanTls` makes the connection TLS from the first byte, for either provider. The certificate of the scanner is
always validated, against the system trust store or against `UploadScanTlsCaFile`. `UploadScanTlsServerName` gives the
name to check when it differs from the host. For mutual TLS set `UploadScanTlsClientCertificateFile` and
`UploadScanTlsClientCertificatePassword`.

Give `UploadScanIcapHeaderValue` and `UploadScanTlsClientCertificatePassword` as `[@Token@]` references to secret files,
so that the value never appears in the environment or on the environment settings page. A reference whose file is not
found refuses every upload.

## What is recorded

Each refusal writes one row to the `UploadScanEvent` table and one line to the audit log, holding the source, the
outcome, the provider, the tenant, the user, the size, the SHA-256 of the content, the file extension, the duration, the
name of the threat and the node. Content and file names are never recorded. Clean scans are counted in the
`upload_scan.count` and `upload_scan.duration` metrics and are not stored.

While scanning is on and `EnableUploadScanProbe` is True, each node asks the scanner whether it is there every
`WaitUploadScanProbe` milliseconds, and records a row only when it does not answer.

[First Responder](../../Configuration/Administration/FirstResponder/index.html) reports a scanner that did not answer,
uploads refused because they could not be scanned, and uploads the scan rejected. A scanner outage does not take a node
out of the load balancer.

## The scanner in Docker Compose

The default stack runs ClamAV in a container of its own and sets `UploadScanMaxBytes` to 128 MiB, matching the limits
given to the daemon. The container needs at least 3 GiB of memory and is limited to 4 GiB. It loads its signatures for a
few minutes after the first start, and uploads are refused with the second message until it has done so. Nothing else in
Jube waits for it. The container publishes no port.

Set `DockerComposeEnableUploadScan=False` to turn scanning off. The container still starts; start the stack with its
service scaled to zero, or delete its service block, to save the memory. Every other setting can be changed by the
Compose variable of the same name, prefixed `DockerCompose` (`DockerComposeEnableUploadScanProbe` for the probe switch),
which is also how to point the stack at an ICAP gateway.

The image carries signatures from the day it was built, and the container tries to update them daily. On a site without
internet access set `CLAMAV_NO_FRESHCLAMD=true` on the scanner service and take a newer image to refresh them, or mount
a `freshclam.conf` that names a private mirror.

ClamAV is licensed under the GPL version 2. Jube speaks to it over the network and neither links nor ships it; the image
is pulled from its publisher by whoever runs the stack.

## Kubernetes

Set `uploadScan.scanner.enabled=true` on the [Helm chart](../../GettingStarted/DeployingWithHelm/index.html) to run
ClamAV in the cluster. It is off by default. An ICAP gateway needs nothing from the chart beyond the `UploadScan`
settings in `env.common` and the secret files they refer to.
