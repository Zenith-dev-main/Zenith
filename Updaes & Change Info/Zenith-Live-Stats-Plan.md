# Zenith live usage statistics — plan and database draft

Status: client, API, database migrations, dashboard and setup tooling implemented locally on December 24, 2026. Collection remains OFF by default. The separate free Supabase project zenith-stats (uxfuvsjutytekznfxgob) now contains the private schema, limited logins and cron jobs. Hosted SQL checks passed with all test data rolled back. The restricted aws-2-us-east-1 pooler connections are verified, the Vercel service is deployed and public endpoints are live. Updated native builds use default-on usage-v2 notices only when no saved choice exists, with opt-out controls and saved opt-outs preserved; legacy usage-v1 opt-in clients remain supported. The original opt-in proposal below is retained as design history and is superseded on that point. Fun source was not read or changed. See Zenith-Live-Stats-Guide.md for deployment and use.

## Starting implementation (before this work)

The original statistics surface was a placeholder, followed by a downloads-only page. Current components/statistics.tsx shows real GitHub release downloads and says no gameplay telemetry is collected. GET /api/v1/stats returns download statistics with null usage fields. The session, heartbeat and end POST routes currently return 501 without storing events.

Migrations 0001/0002 contain unused anonymous-session, aggregate and telemetry-settings scaffolding. The default telemetry setting is disabled. The new draft uses an isolated zenith_usage schema in the same hosted PostgreSQL database, rather than quietly activating those legacy objects or altering release/account data. Do not modify already-applied migration files. The existing release-service role deliberately has no private-session access and should stay that way.

## What the website should show

| Metric | Actual meaning |
| --- | --- |
| Active Zenith sessions | Consenting mod processes with a recent accepted heartbeat, not distinct people. |
| Sessions started today | Accepted session starts since 00:00 UTC, with retries counted once. A restart can create another session. |
| Peak observed active sessions | Highest count observed by the minute sampler for the displayed UTC day. This is a sampled peak, not an exact instantaneous maximum. |
| Activity graph | Five-minute observed peaks for the past 24 hours, then daily activity/peaks over 7, 30 or 90 days. |
| Version breakdown | Session starts by allowlisted build version and stable/beta/preview channel, with small groups suppressed. |
| Downloads | Existing GitHub asset download counts, kept separate from sessions, installations and people. |

Do not display a made-up unique-user or installed-user total. Without a persistent identity, separate people cannot be reliably deduplicated. Keep uniqueUsers null. Label the dashboard Optional usage statistics and explain that non-participating users are absent.

Use cards for active sessions, today's starts, observed peak and downloads, followed by the graph and version bars. Include as-of time and sampling explanation. For low samples display Insufficient sample, for stale/unavailable data display Unavailable, and for collection being disabled display Not enabled. Missing intervals remain gaps; never turn a backend failure into a zero or fill history with demo data.

## Minimal telemetry

Collection is OFF by default and requires an explicit choice in Settings > Network & Privacy > Usage Statistics. Explain the exact fields, endpoints, timing, retention and limitations before enabling. The choice and consent revision save locally in a dedicated consent record. Menu-state imports and default-enabled mod restoration must not silently opt a user in. A changed consent revision asks again before sending.

Allowed data: menu version, release channel, consent revision, an in-memory random session secret, sequence number and server-observed request times. Server timestamps establish the reporting day and expiry. No player/account/Photon/Steam/Discord IDs, names, room codes, IP addresses in the application database, hardware IDs, installed-mod inventory, microphone data, Jarvis text, coordinates, screenshots or per-feature activity.

HTTP infrastructure necessarily sees network addresses. Review provider/WAF access logging and retention separately; do not promise that the hosting provider never processes an IP. Redact Authorization, request bodies and session secrets from application logs. Random session tokens are temporary pseudonymous identifiers, not proof of complete anonymity.

The mod generates a fresh 32-byte cryptographically random bearer secret after consent for each process/session lifetime. It stays in memory, never in the DLL, logs, preferences, URLs or exports. The server stores only its SHA-256 hash. Reusing this secret for a retried start makes the start idempotent. No account sign-in or embedded privileged/shared API key is needed. The token does not authenticate an official binary; counts remain abuse-limited estimates, not fraud-proof people counts.

## Lifecycle and API

1. On opt-in, generate the secret and POST a start for an allowlisted version/channel and current consent revision. Retries reuse the same secret.
2. Send a heartbeat approximately every 60 seconds with modest jitter and an increasing sequence number. No event runs per rendered frame.
3. Consider a session active for 180 seconds after its last accepted report, provided it is not ended, expired or on a disabled version/consent revision.
4. End best-effort when the plugin shuts down. Crashes disappear from the active count after the reporting window. Never wait for analytics before the game can close.
5. On opt-out, cancel the reporting loop and send withdrawal. Remove the raw session row; retain only a short-lived token-hash revocation record to reject delayed in-flight requests. Already detached aggregate counts remain.
6. Absolute session lifetime is six hours. Continuing participation after expiry creates a new secret/session and increments starts again; do not label starts as daily users.

| Endpoint | Planned behavior |
| --- | --- |
| POST /api/v1/telemetry/session | Strict version/channel/consent allowlist; bearer hash; idempotent start. |
| POST /api/v1/telemetry/heartbeat | Monotonic sequence, expiry/consent checks and per-token frequency limit. |
| POST /api/v1/telemetry/end | Idempotent end; works even while global collection is disabled. |
| DELETE /api/v1/telemetry/session | Withdraw and remove the raw row; revoke token for 24 hours. |
| GET /api/v1/stats | Merge usage summary and downloads with independent availability indicators. |
| GET /api/v1/stats/daily | Bounded daily history or five-minute intraday series for the requested supported range. |
| GET /api/v1/stats/versions | Bounded, suppressed version/channel aggregates. |

POST/DELETE responses use no-store. Public aggregate GETs can use a 30-second shared cache; browser polling every 60 seconds pauses in hidden tabs. The client checks as-of freshness even when a cached response is served. Do not reuse the current process-local prototype-wide 300-request budget as production protection; it is neither distributed nor endpoint-specific.

Request bodies should be at most 1 KiB, strictly validated, and reject extra fields. Never accept arbitrary event names or client timestamps. Use short request timeouts, one request in flight, exponential backoff with jitter and bounded retries. Drop telemetry during outages rather than buffering gameplay activity or replaying old intervals. The menu remains fully functional offline or when telemetry is off.

## Database draft

Files in the website repository:

- database/drafts/0004_live_usage.DRAFT.sql
- database/drafts/live-usage-roles.DRAFT.sql
- database/drafts/check-live-usage.mjs

They are deliberately outside database/migrations, so the existing migration command cannot auto-apply them. Collection defaults to disabled, no versions are seeded, and no scheduler or login membership is installed. The schema creation is a one-time migration draft, not a repeatable setup script.

| Private table | Contents |
| --- | --- |
| settings | Disabled kill switch, consent revision, reporting window, suppression threshold and retention. |
| allowed_versions | Admin-managed known version/channel pairs; prevents arbitrary version cardinality. |
| sessions | Random internal row ID, bearer hash, version/channel, consent revision, sequence, server times and six-hour expiry. |
| revoked_tokens | Token hashes only, expiring after 24 hours; blocks late starts after ending/withdrawal. |
| minute_samples | One private count snapshot per minute; duplicate sampler runs do not create extra samples. |
| daily | Atomic accepted starts and sampled overall peak per UTC date. |
| version_daily | Atomic starts and sampled peak per version/channel/date. Overall peak is never calculated by summing version peaks. |

Database functions cover start_session, heartbeat, end_session, capture_sample, public_summary, public_history, public_intraday and apply_retention. Start and aggregate updates occur together; retried starts do not increment counters twice. A single grouped capture supplies total and version counts so they use the same cohort. Cleanup never recomputes historical starts from remaining raw rows.

All tables have RLS enabled and no public/browser table policies or grants. Security-definer RPCs use an empty search path and qualified private tables. PUBLIC execution is revoked. The role draft creates separate NOLOGIN API, aggregate-reader and worker roles, with function execution only. A later administrator must connect dedicated server logins to the intended roles; never grant them to anon/authenticated or place database credentials in Zenith.

The existing release/database pool must not silently gain write access to all private data. Add explicit server-only telemetry connection configuration for the limited roles, reuse the existing pg library, keep pooling bounded and use the hosted provider's secure connection configuration. Reader credentials cannot accept events; ingest credentials cannot list sessions or read raw tables; worker credentials cannot expose them through the public API.

## Suppression, retention and limits

- Default minimum public sample: 10. Active counts at/above this threshold round down to a multiple of five; smaller values are null with a suppression flag.
- Small daily totals/peaks and version groups are suppressed. Five-minute buckets require at least three captured minute samples before displaying a value.
- These rules reduce precision and small-group exposure; they are not a formal anonymity/differential-privacy guarantee. Avoid extra filter dimensions and public raw-event access.
- Raw session rows: 24 hours by default. Withdrawal removes the raw row immediately after its request succeeds.
- Revocation hashes: 24 hours. Minute samples: seven days. Daily/version aggregates: 365 days by default. Public history is initially bounded to 90 days.
- Session storage cap: 50,000 retained rows. Revocation-cap exhaustion disables collection rather than allowing delayed requests to recreate withdrawn sessions. No failure blocks gameplay.
- Version registration remains administrator controlled. Keep a small active build list; do not accept client-created build identifiers, custom design names or extra dimensions.

## Scheduling and cost

Use hosted database jobs for a capture every minute and retention every hour; no process or tunnel runs on the developer's PC. Supabase Cron can run database functions directly, so this does not require an HTTP request from the scheduler. Configure it only after staging validation and confirm the installed extension and job-owner permissions. Monitor job failures, clean job-run history and mark snapshots unavailable after 150 seconds without a fresh capture.

Source: https://supabase.com/docs/guides/cron and https://supabase.com/docs/guides/cron/quickstart

At 100 continuously active consenting sessions and one heartbeat per minute, heartbeat traffic alone is approximately 144,000 requests/day. This is a sizing estimate, not a price quote. Measure actual consented concurrency and hosted quotas before launch. If necessary, increase the heartbeat interval and reporting window together and update the public definition; do not claim instant counts at lower reporting frequency. Cache the public dashboard independently from ingest traffic.

A distributed ingress budget and per-token limit are launch requirements. Use a trusted-edge limiter with transient network information; do not write raw IPs into the analytics tables or trust a client-supplied forwarding header. Enforce global circuit breakers, version allowlists, bounded storage and database request timeouts. Random bearer secrets alone cannot stop scripts from inventing sessions. Do not add fingerprinting as a hidden workaround.

## Files and implementation phases

1. Review and database staging. Apply the draft only to a disposable/staging database, attach the limited roles, seed intended test versions and run the isolated checks. Verify the real hosted RLS/extension behavior; PGlite checks alone cannot prove production configuration.
2. Backend implementation. Add backend/telemetry.mjs and strict request schemas, extend app/api/v1/[...path]/route.ts, add distributed rate limits and separate pool/role configuration. Keep collection disabled. Ensure a GitHub/download outage cannot hide otherwise healthy usage data or vice versa.
3. Native client. Add Core/UsageTelemetry.cs and a consent/settings entry under Mods/Settings using the existing scheduler, menu confirmation UI, file manager and UnityWebRequest. No new plugin, IMGUI window, always-running local server or changes under Fun. Read the version from Constantss and supply an explicit build channel.
4. Website restoration. Expand components/statistics.tsx, add summary cards/chart/version rows and freshness/consent coverage labels; update site-pages metadata and relevant API contracts. Preserve current real download counters and every unrelated page.
5. Consent/privacy review. Update the actual website privacy/terms text and in-game disclosure to match implemented fields, infrastructure logs, retention, opt-out and session-count limitations. Do not change the current no-telemetry statement before this feature actually launches, and do not leave it unchanged afterward.
6. Controlled rollout. Enable only a test version/channel first. Verify accept/retry/replay/end/withdraw/offline/kill-switch/stale-data behavior and hosted costs. Enable general opt-in only after evidence is correct. Keep a rollback that disables collection without rolling back the rest of the menu or website.

## Verification and release gates

The isolated draft check has passed disabled defaults, consent revision checks, unknown-version rejection, idempotent starts, heartbeat throttling/replay handling, bounded expiry constraints, duplicate sampling, suppression, raw-row withdrawal, token revocation including end-before-start, stale snapshots, history bounds and role isolation. It creates only an in-memory PostgreSQL-compatible database and never reads production credentials.

Before launch add concurrent start/withdraw and sampler tests on real PostgreSQL, UTC midnight tests, cleanup/retention boundary tests, consent-version changes, token rotation, forced crashes, backend outages, distributed limiter checks, log redaction and opt-out with requests in flight. Verify the public API can never expose session rows/tokens and does not report stale or suppressed values as zero.

No existing data can honestly populate historical usage from before launch. Start the graph at the first real sample. This plan and the database draft do not enable telemetry, alter the existing hosted database, install jobs, rebuild Zenith or publish a changed website.
