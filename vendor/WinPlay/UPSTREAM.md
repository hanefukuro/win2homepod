# WinPlay protocol engine

- Source: https://github.com/dineshdhotrad/WinPlay
- Commit: 76c130aa7a61ae19f7d40f763ed2181136b83cc2
- License: GPL-3.0-or-later; see LICENSE and THIRD_PARTY_NOTICES.md.
- Only WinPlay.Core is used. Win2HomePod adds a Windows Forms interface,
  all-or-nothing receiver startup, common-source branching, input metering,
  and persistent Windows default-output recovery.

Local engine changes (2026-10-16):
- `Raop/RaopSession.cs`: selectable 100..2000 ms latency applied to SETUP
  and RTP-to-PTP playback mapping; receiver latency diagnostics and public
  retransmit/send-failure counters. Channel routing and pairing are unchanged.
- `Audio/LoopbackAudioSource.cs`: explicit WASAPI endpoint, 20 ms event-driven
  capture, bounded preroll (50 ms target), live queue trimming from over 120 ms to 50 ms, and
  queue/drop/underrun/callback-gap telemetry.

Local engine changes (2026-10-22, issue #7):
- `Raop/RtpTimeline.cs`: immutable content-sample to monotonic-clock mapping,
  absolute packet deadlines, and PTP sync packets derived from a single clock
  sample rather than the packet-delivery counter. Signed calculations cover
  announcements before startup and modular RTP timestamps cover wraparound.
- `Raop/RaopSession.cs`: separate receiver preparation from audio-pump startup;
  accept a shared timeline for coordinated playback. The single-receiver API
  remains available. PTP latency-field spacing and legacy NTP sync are unchanged.
- `Raop/GroupSession.cs`: prepare receivers and create every audio branch before
  starting members on the same timeline, retaining best-effort member failures.
- `WinPlay.Core.csproj`: expose internals to the hardware-free timing test assembly.
