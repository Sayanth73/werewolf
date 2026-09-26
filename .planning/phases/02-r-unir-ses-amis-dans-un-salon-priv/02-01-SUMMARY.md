---
phase: 02-r-unir-ses-amis-dans-un-salon-priv
plan: "01"
subsystem: multiplayer
tags: [unity, mono, tls, lobby, tcp, bouncycastle]
requires:
  - phase: 01-prendre-place-autour-du-feu
    provides: Unity desktop Player, Campfire scene, build and test runners
provides:
  - Versioned private invitation and bounded framed TLS transport
  - Ephemeral pinned session certificate working in Unity Mono Player
  - Host-authoritative lobby with unique identities and ordered public presence
  - Two-process Mac Player TLS and admission evidence
affects: [02-02-lobby-ui, 02-03-seat-sync, phase-03, phase-04, phase-05]
tech-stack:
  added: [BouncyCastle.Cryptography 2.7.0 netstandard2.0]
  patterns: [main-thread Pump for network events, per-peer pinned TLS, explicit binary DTOs]
key-files:
  created:
    - Unity/Assets/Scripts/Multiplayer/LobbyProtocol.cs
    - Unity/Assets/Scripts/Multiplayer/TlsTransport.cs
    - Unity/Assets/Scripts/Multiplayer/SessionCertificate.cs
    - Unity/Assets/Scripts/Multiplayer/LobbySession.cs
    - Unity/Assets/Scripts/Multiplayer/MultiplayerEvidence.cs
    - tools/unity/multiplayer_probe.py
  modified: []
key-decisions:
  - Unity Mono does not support CertificateRequest here; use official BouncyCastle.Cryptography 2.7.0 with DER/3DES PKCS#12 import after runtime validation.
  - Keep host authority and an invitation-scoped CSPRNG secret; expose only revisioned public presence to guests.
requirements-completed: [LOBBY-01, LOBBY-02, LOBBY-03, LOBBY-04]
duration: 24min
completed: 2026-09-26
---

# Phase 2 Plan 01: Private Lobby Transport Summary

**Two distinct Mac Mono Players established pinned TLS and joined one authoritative private lobby with the same ordered presence list.**

## Performance

- Started: 2026-09-26T04:00:23Z
- Completed: 2026-09-26T04:24:00Z
- Tasks: 3/3
- Source, test, and probe files: 8, plus Unity metadata and the conditional crypto DLL/license/provenance

## Accomplishments

- `WW1` invitations carry an endpoint, port, lobby GUID, 32-byte random admission secret, certificate SHA-256 pin, and 8-byte copy checksum. The strict Base64URL parser rejects malformed, altered, oversized, noncanonical, and unsupported inputs. Pseudonyms normalize to NFC and reject markup, controls, and invisible formatting.
- Each host session creates a fresh RSA 2048/SHA-256 certificate and private key. Unity Mono's `CertificateRequest` path failed in PlayMode; the approved BouncyCastle fallback generated a DER-encoded legacy-compatible PKCS#12 that imported with a usable private key. `SslStream` then authenticated in both PlayMode and real Players. No plaintext fallback exists.
- The host assigns IDs, checks the admission secret in constant time, limits presence to twelve including itself, compacts lobby seats after departure, rejects guest authority frames, and sends immutable public snapshots with increasing revisions. TLS and Hello have 5-second deadlines; frames, sockets, concurrent handshakes, event queues, writes, and liveness are bounded.
- The QA component uses the same `LobbySession` APIs intended for the future menu. It is active only with `--qa-multiplayer` and reports IDs, counts, state, version, process ID, certificate route, and outcome. The invitation passes only through a temporary 0600 file inside a 0700 directory; the runner removes it even on failure.

## RED and GREEN

- RED protocol: 4 executed EditMode cases failed expected assertions, with no compiler errors: `artifacts/tests/20260926T040131Z-d425d5c8/results.xml`.
- RED admission: 1 executed PlayMode case failed the expected real-session assertion, with no compiler errors: `artifacts/tests/20260926T041031Z-024c06ab/results.xml`.
- GREEN protocol: 4/4 EditMode, `artifacts/tests/20260926T041846Z-382517fa/results.xml`.
- GREEN transport/admission: 11/11 PlayMode, `artifacts/tests/20260926T042247Z-8a902d53/results.xml`. This includes the wrong pin and wrong secret, malformed frame lengths 0/negative/over limit, truncated stream, cancellation, reusable port, forged client Snapshot, 12/13 capacity, 16 concurrent attempts staying under the cap, host loss, and retry.
- `python3 tools/unity/multiplayer_probe.py --self-test` passed private-file permissions, cleanup, and report-schema checks.

## Real Player Evidence

- Final Mac arm64 Mono and Windows x64 Mono builds both succeeded: `artifacts/builds/20260926T042307Z-a5370729/`.
- Mac archive SHA-256: `ce7e83293d0b8d19212e2debf4b04c815b05cc24ec024b3b018eacd5749d2668`; Windows archive SHA-256: `40305e81617076ed145487566dcd5b4d086826ba4fa39cf10956f27ea6b7a9e8`.
- Final Mac Player TLS: `artifacts/multiplayer/20260926T042348Z-0058144b/result.json`, two distinct PIDs and certificate route `BouncyCastle.Cryptography/2.7.0`.
- Final Mac Player admission: `artifacts/multiplayer/20260926T042357Z-4819f879/result.json`, two distinct PIDs, unique local IDs, same host ID and ordered two-player list at revision 2.
- Windows was built but not run. The Player trials were loopback on one Mac; they do not validate LAN, Internet, NAT, Windows runtime, or two human operators. Those remain for later verification.

## Task Commits

1. Task 1 RED: `cc284f7` — failing invitation/nickname tests.
2. Task 1 GREEN: `213385f` — codecs and private two-Player probe.
3. Task 3 RED: `0237bc5` — failing real-session admission test (recorded before admission logic).
4. Task 2 GREEN: `4fec53a` — pinned TLS and Mono certificate fallback.
5. Task 3 GREEN: `05e0444` — authoritative admission and presence.
6. Additional verification: `58b8fa1` — concurrent admission and interrupted transport tests.
7. Typed pin error and spoofed authority test: `0ac3f34`.

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 3 - Blocking platform behavior] `CertificateRequest` unsupported in Unity Mono**
- Found during Task 2; PlayMode XML: `artifacts/tests/20260926T040353Z-f01cb80c/results.xml`.
- Used the plan's conditional official NuGet fallback. Package URL, version, archive/DLL hashes and license are recorded in `Unity/Assets/Plugins/BouncyCastle/PROVENANCE.md`. The first PKCS#12 import and `CopyWithPrivateKey` paths failed; DER/3DES PKCS#12 imported and completed a real TLS handshake.
- Verified in final Mac Player TLS and admission reports. No plaintext mode was added.

**2. [Rule 1 - Error mapping] Pin mismatch initially surfaced as generic transport failure**
- Found during Task 3 negative tests; transport now maps an observed pin callback rejection to `CertificateMismatch`.
- Verified by `WrongPinMapsToCertificateMismatch` in the 11/11 PlayMode XML.

**3. [Rule 1 - Parser boundaries] Edge newline could be trimmed from an invitation or nickname**
- Found during Task 3 input audit; invitation trim is restricted to literal border spaces, and controls are checked before nickname trim.
- Verified by 4/4 EditMode XML.

## Issues and Verification Limits

- One PlayMode run executed 9/9 tests successfully but the unchanged `run_tests.py` reported failure because its broad `Compilation failed` string matched URP ray-tracing shader warnings during package import. A fresh rerun produced 9/9 green and the final 11/11 run was green. No source compilation error was present in that XML.
- The GSD `state.record-metric` handler could not locate a metrics table in this project's existing prose-form `STATE.md`; the 02-01 metric was recorded in that section manually. Plan advancement, progress, decisions, roadmap, requirements, and session were updated through SDK handlers.
- Sequence enforcement and the 64-message/256-KiB saturation paths are implemented and inspected, but no dedicated synthetic sequence-falsification or queue-saturation test was run. The protocol remains bounded by those guards; later stress testing should exercise them with hostile peers.
- No visual menu is delivered in this plan. `02-02` must connect the normal create/join UI to `LobbySession`; the LOBBY requirements are fulfilled here at transport/session API and Player-probe level, with the interactive user journey pending.

## Known Stubs

None in the delivered transport/session path. Empty strings in QA report initialization represent fields intentionally absent in a TLS-only scenario; they do not drive UI rendering.

## Self-Check: PASSED

All named source files, final XMLs, Player reports, and the seven task commits exist. The final Player reports contain only the expected non-secret schema. Unity asset files added by this plan have matching `.meta` files.

## Next Plan Readiness

`LobbySession.HostAsync`, `JoinAsync`, `LeaveAsync`, `Pump`, `State`, `Error`, `LocalPlayerId`, `PublicSnapshot`, and `HostInvitation` are ready for the 02-02 menu. Keep `Pump` on Unity's main thread and use the session's public projection directly. Apple-design remains mandatory for that UI. Internet routing and physical Mac/Windows acceptance remain separate tests.
