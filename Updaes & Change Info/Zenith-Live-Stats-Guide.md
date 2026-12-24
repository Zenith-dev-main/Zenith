# Zenith optional live statistics

Live as of December 24, 2026. The website is connected to its dedicated Supabase project. Updated native builds default to ON only when no saved choice exists. Saved opt-outs remain OFF; older builds retain opt-in. No Fun source was read or changed, and no local server or tunnel is needed.

## Use it

Open Settings > Network & Privacy > Usage Statistics in Zenith 1.4.0. A startup notice and first-menu details show the reporting state. The first report waits ten seconds. Select Stop / Remove to opt out, or review both pages and select Turn On to re-enable it. Reporting preferences are separate from Save Menu State and imported designs. Stop / Remove saves the OFF choice and requests deletion of the current raw session. Restart the game after replacing a DLL.

https://www.zenith-menu.org/statistics

The dashboard shows reporting active sessions, today's starts, sampled peaks, version breakdowns and 24-hour/7/30/90-day history. GitHub downloads remain separate and continue working independently. Sessions are not unique people or installations. Groups below ten are suppressed; active counts and sampled peaks are rounded down to multiples of five. Missing intervals stay blank, and snapshots older than 150 seconds become unavailable.

## Data and lifecycle

The consent file, Zenith/usage-consent.json, contains only the choice, notice revision, update time, default/explicit provenance and whether the notice was shown. A random 32-byte session bearer stays in memory. The server stores its hash. Reports contain the build version/channel, usage-v2 notice (legacy opt-in clients retain usage-v1) and sequence, with server-generated times. No player/account/room/hardware IDs, microphone recordings, Jarvis text or mod-use history are collected.

The client sends about once per minute with jitter, one request in flight, a five-second timeout and bounded backoff during outages. Sessions expire after six hours; renewal/restart can count as another session. Shutdown sends a best-effort end. Crashes leave the active window after about three minutes.

Opt-out stops reporting immediately and requests removal of the current raw row. Offline removal is explicitly unconfirmed. Raw records become eligible for deletion after 24 hours and are removed by the hourly job; detached aggregates remain. The menu works with reporting off.

## Hosted project

- Organization: ChudAI.
- Project: zenith-stats, uxfuvsjutytekznfxgob, us-east-1, Free plan quoted at $0/month when created.
- Pooler: aws-2-us-east-1.pooler.supabase.com, transaction mode, port 6543.
- Vercel: existing zenith-chudai project and www.zenith-menu.org production domain.
- Allowlist: version 1.4.0, preview channel.
- Database schema: zenith_usage; existing release/account/game schemas were not altered.

All stats tables have RLS enabled. The ingestion and aggregate-reader logins can execute only their required functions; neither can SELECT raw sessions or Vault secrets. anon/authenticated have no usage-schema access. Credentials were generated inside the database and retained encrypted in Supabase Vault; only restricted database URLs and the rate-limit secret were uploaded to server-only Vercel variables. No credentials are embedded in the DLL, browser bundle, public URLs or Git-tracked files.

The ignored .vercel/.env.usage-server file is retained privately for deployment maintenance. The additional bootstrap credential cache was removed after setup. Keep the server file private; never paste it into chat or copy it into a client environment. The application does not need access to Vault.

## Jobs and retention

- zenith-usage-capture runs every minute and captures a coherent total/version snapshot.
- zenith-usage-retention runs hourly: raw rows older than 24 hours, revocation hashes older than 24 hours, minute samples older than seven days, daily/version aggregates older than 365 days and budget digests older than two hours are removed.
- zenith-usage-job-history runs daily and trims only these jobs' run history older than seven days.

Shared atomic database budgets limit requests across deployments. They use a daily keyed digest of the trusted Vercel network address, never a raw-IP history table. Global limits and raw/revocation capacity caps bound storage. Session tokens do not prove an official binary; counts remain estimates. Hosting logs and backups have separate provider retention and must not contain Authorization values or raw request bodies.

TLS verifies both the chain and hostname using the official Supabase CA. Source: https://supabase-downloads.s3-ap-southeast-1.amazonaws.com/prod/ssl/prod-ca-2021.crt. No verification was disabled.

## Maintenance

Website source: the Zenith-website checkout.

Production schema files are database/migrations/0004_live_usage.sql and 0005_usage_ingress.sql, with function roles in database/usage-roles.sql. Supabase bootstrap logins are documented in database/supabase-logins.sql; do not rerun that creation script on an existing project. Historical database/drafts SQL files are not deployment inputs.

Use Node 24 and scripts/configure-usage.mjs to upload the existing restricted server settings when needed, then scripts/website.mjs publish to validate and redeploy. scripts/setup-usage.mjs is the administrator-URL setup alternative; it refuses localhost and protects applied migrations with hashes. scripts/connect-usage.mjs is a disabled-configuration bootstrap check requiring explicitly supplied private credential cache and the exact USAGE_POOLER_HOST; do not use it to replace an already enabled deployment configuration during routine publishing.

For a future version, update the allowlist only after the native version/channel and disclosure are verified. A material change to collected data requires an updated notice and appropriate controls.

## Stop collection

Set USAGE_TELEMETRY_ENABLED=0 in the server environment and redeploy, and set zenith_usage.settings.enabled=false in Supabase. Keep restricted ingestion credentials temporarily so end/withdraw cleanup can work. Leave retention running. Do not delete the schema or alter release/account data as a rollback shortcut.

## Verification

Both real restricted pooler connections passed with strict TLS; raw-session SELECT was denied. Hosted permissions, idempotency and withdrawal/revocation checks passed. The accepted-start SQL test ran inside a rolled-back transaction and left no sessions or session-start aggregates.

Website typecheck, all 38 tests and the production build passed. The production summary/history/version APIs return available data, download totals remain available, unsupported-version starts and absent-session heartbeats are rejected, and withdrawal returns 204. These API checks created no session starts. The minute scheduler produces fresh snapshots; Supabase security/performance/health checks reported no issues.

Native Release build outputs to MO with zero warnings/errors. Actual in-game disclosure layout, opt-in reporting and Unity shutdown still require game/VR testing; website and database checks do not substitute for that.

Current source corrections: Punch now matches ChudOS, Favorite Input defaults to Trigger with grip/face-button/joystick options, and Frozone/Overpowered spelling is corrected. The default-on preference uses usage-v2 notices and does not silently replace a stored opt-out.
