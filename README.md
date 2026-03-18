# WsSussOut — SignalR vs Polling PoC

## Decision

> WS is king for latency, but throughput can be a more complicated story. For now polling will
> work, but if we want to widen our pipes or get totally buttery UI/UX, we will break the WS
> glass. As for Blazor, we save it for another day.

**Chosen path: REST polling, React frontend.**
SignalR infrastructure remains in the codebase — switching is additive when the time comes.

---

## What this PoC explored

- WebSocket (SignalR) push vs REST polling for a machine-control UI
- Blazor Server as a combined API + UI host (retained as reference, not the chosen path)
- The tradeoffs around latency, bandwidth, missed events, and maintenance burden

---

## Architecture

```
WsSussOut/
├── ControlLayer/          classlib — simulated machine (no UI deps)
├── WsSussOut.Blazor/      reference only — Blazor UI + SignalR hub + REST API in one process
└── react-client/          chosen path — Vite + React, polls REST API
```

### How it fits together

```
react-client  ──── HTTP polling ────▶  WsSussOut.Blazor
              ──── WS (SignalR) ────▶  /hubs/machine        (available, not primary)
                                            │
                                       SimulatedMachine
                                            │
                                       ControlLayer
```

`WsSussOut.Blazor` hosts the REST API, SignalR hub, and Blazor UI in one process.
Blazor components inject `SimulatedMachine` directly — no network hop.
The hub exists for external clients (React, future consumers).

---

## Run

### Server (required)
```sh
dotnet run --project WsSussOut.Blazor --launch-profile http
# → http://localhost:5002
# Exposes: /api/machine/snapshot, /api/machine/command, /hubs/machine, Blazor UI
```

### React client
```sh
cd react-client && npm run dev
# → http://localhost:5173
# Routes: /polling  /signalr  /compare
# Vite proxies /api and /hubs to localhost:5002
```

---

## Tradeoffs observed

| | SignalR | Polling |
|---|---|---|
| Position smoothness | ~30fps push | Configurable — 33ms matches SignalR rate |
| State change latency | <10ms | Up to poll interval |
| Diagnostic burst (800 events/s) | All received | ~1 in N captured |
| Per-message size | ~129B (WS frame) | ~285B (headers + body) |
| Bandwidth at 30Hz | ~3.9 KB/s | ~23 KB/s (request + response headers) |
| Failure visibility | Silent drop — needs watchdog | HTTP status codes, TanStack Query retry |
| Network | 1 persistent WS connection | N HTTP requests |

Polling failure visibility is a genuine advantage — stale data that looks live is worse than
an obvious error, especially in a machine-control context.

---

## If you need to switch to SignalR later

The `ControlBridgeService` and `MachineHub` are already wired up. On the React side, `useSignalR`
hook and `SignalRPanel` exist and work. The switch is additive — REST endpoints stay for non-browser
consumers, SignalR adds push on top.

Break the glass for: high client count, safety-critical state visibility, sub-second command
feedback, or diagnostic capture.
