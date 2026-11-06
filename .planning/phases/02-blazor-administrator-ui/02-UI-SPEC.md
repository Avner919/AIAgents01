---
phase: "02"
slug: "blazor-administrator-ui"
status: approved
reviewed_at: "2026-11-06"
shadcn_initialized: false
preset: none
created: "2026-11-06"
---

# Phase 2 — UI Design Contract

Recovered inline after UI researcher stalled. This contract records the approved CONTEXT decisions and concrete 02-03 plan values. Independent checker approved all seven dimensions after spacing/color corrections. Current tracer styling is not yet a visual-verification claim.

## Design System

| Property | Value |
|---|---|
| Tool | none |
| Preset | not applicable |
| Component library | none; native semantic HTML in .NET 8 Blazor Interactive Server |
| Icon library | none |
| Font | system-ui, -apple-system, Segoe UI, sans-serif |
| Assets | local CSS and framework bootstrap only; no external scripts/fonts/images |

`docs/design/DESIGN.md` is visual reference data. Its commands, mascot, branding and marketing examples are outside this utility interface. No registry component inventory applies because no component design-system package is installed or proposed.

## Spacing Scale

| Token | Value | Usage |
|---|---|---|
| xs | 4px | small inline separation |
| sm | 8px | control/table gaps and cell padding |
| md | 16px | gutters, compact vertical gaps |
| lg | 24px | section spacing and panel padding |
| xl | 32px | main top/bottom margin |
| 2xl | 48px | reserved larger break |
| 3xl | 64px | reserved page break |

No spacing exceptions. Sizes: content max-width 720px; viewport gutters 16px; controls minimum height 44px. Panel radius 12px, control radius 999px, borders 1px (sizes, not spacing tokens).

## Typography

| Role | Size | Weight | Line Height |
|---|---|---|---|
| Body | 16px | 400 | 1.5 |
| Label / secondary | 14px | 600 / 400 | 1.5 |
| Heading | 28px | 600 | 1.25 |
| Result heading | 20px | 600 | 1.4 |

No decorative display typography. Use the same system font for controls and content. Labels remain readable at narrow widths.

## Color

| Role | Value | Usage |
|---|---|---|
| Dominant (60%) | #ffffff | page and panel background |
| Secondary (30%) | #525252 | secondary copy; #fafafa optional table header surface |
| Accent (10%) | #111111 | primary CTA background only |
| Neutral ink | #111111 | headings and primary text; neutral role, not accent emphasis |
| On accent | #ffffff | primary CTA text |
| Border | #d4d4d4 | input/panel/table borders |
| Focus | #1d4ed8 | 2px visible focus outline with 4px offset |
| Destructive | not applicable | no delete/stop/destructive action in this phase |

Accent reserved for Sign in in the signed-out view and Start exchange in the signed-in view. Sign out is secondary; documentation is an underlined text link. Status/error meaning uses text and semantic roles, never color alone. No shadows, gradients or ornamental assets.

## Copywriting Contract

| Element | Copy |
|---|---|
| Page heading | Exchange administration |
| API key form | API key; Sign in |
| Primary CTA | Start exchange |
| Empty result heading | No launch acknowledgment yet |
| Empty result body | Start an exchange to see the process ID and effective defaults. |
| Validation progress | Checking API key… |
| Launch progress | Starting process… |
| Acknowledgement heading | Process started |
| Previous result heading | Previous launch |
| Acknowledgement meaning | The process was created. This does not confirm exchange completion. |
| Invalid key | Authentication required. Enter a valid API key. |
| Validation connection failure | Unable to validate the API key. Try signing in again. |
| Known launch failure | Safe locally mapped description plus configuration/retry guidance; fallback: The launch request could not be completed. Review the configuration before trying again. |
| Unknown outcome | Launch status unknown. The process may have started. Check before trying again. |
| Diagnostic disclosure | Diagnostic details; HTTP status; recognized Code only |
| Session cleanup failure | Session storage could not be cleared. Close this tab before signing in again. |
| Secondary actions | Sign out; API documentation |
| Destructive confirmation | not applicable; explicit launch clicks require no confirmation |

## Interaction and State Contract

- D-01..04: one compact English utility page. No marketing, dashboard history, queue or monitoring.
- D-05..08: before authentication, show only heading, key form and relevant status/error. Use a labeled password input with autocomplete off. No Remember me. A key is never output in status, diagnostic text or URLs. Sign-in/loading/refresh/reconnect create no process. Session rejection/sign-out removes prior results and key state before returning to the form. Browser restore may retain tab sessionStorage; document this accurately.
- D-09..12: `/admin` in Exchange.Api; Swagger at `/`. IDE opens `/admin` on loopback. Show the small API documentation link only after authentication.
- D-13: one explicit click issues one launch POST. Disable the button while pending; re-enable on response without waiting for process exit. Sign out remains available during launch. No automatic retry.
- D-14: retain only the last successful acknowledgement, label Previous launch during a subsequent request and after its failure/unknown outcome; only new success replaces it. Latest outcome remains separate from previous PID.
- D-02/D-03: semantic results table directly shows Process ID, Client filename, Client executable path, Client working directory, Input directory, Output directory, Timeout (milliseconds). Preserve blank directory cells; never substitute defaults or hide rows.
- D-15/D-16: error panel uses role alert and safe details/summary closed initially; never render raw response title/detail/HTML/exception/key. Unknown outcome uses the exact copy above and needs a deliberate next click.

## Accessibility and Responsive Layout

Use main, h1/h2, form, associated label/input, real buttons, table caption and row headers. Keep native keyboard activation and natural tab order; use focus-visible outline. Progress/results use a persistent polite live region; errors use role alert. Disabled/loading state is both observable and announced. No animation is necessary.

At 360px and desktop widths, retain 16px side gutters, avoid page horizontal scrolling, wrap arbitrary long paths/codes with overflow-wrap:anywhere, and keep all six rows directly visible. Inputs/buttons fit the container; text remains selectable. Visual focus, contrast and layout require observed browser UAT; static markup tests alone do not prove them.

## Registry Safety

No registries or third-party blocks/packages are used. No shadcn setup, npm install, remote fonts or embedded design-document commands apply.

## UI Considerations

The compiled probe raised 20 considerations for the four surfaces in 02-UI-ELEMENTS.json (no unclassified items). All are specified below from the approved decisions and existing plan. Explicit means a checkable acceptance contract, not that execution evidence is already complete. Browser-only focus/wrapping checks remain observed UAT obligations.

| Category | Element(s) | Status | Resolution / Reason |
|---|---|---|---|
| empty | sign-in | ✅ covered | An empty password field and Sign in form are visible, without launch controls; blank submit produces authentication feedback and no launch. |
| loading | sign-in | ✅ covered | Validation shows the documented progress text and disables form submission until it finishes. |
| error | sign-in | ✅ covered | Rejection uses documented safe authentication copy, clears stored credentials, and stays signed out. |
| partial | sign-in | ✅ covered | A key is validated as a whole string; incomplete/wrong input cannot reveal launch controls. |
| long-text | sign-in | ✅ covered | Password text stays inside its input; input max-width fits the 360px page, with no page overflow or echoed key. |
| loading | actions | ✅ covered | Pending launch disables only the page launch button; Sign out stays available; progress uses the documented live text. |
| error | actions | ✅ covered | Error/unknown outcomes re-enable deliberate launch after response and never trigger automatic retry; 401 returns to sign-in. |
| long-text | actions | ✅ covered | English button copy fits or wraps in the 360px column while maintaining 44px targets. |
| empty | results | ✅ covered | Before the first successful launch, show the empty-result heading/body from Copywriting Contract only after authentication. |
| loading | results | ✅ covered | Keep the last successful table as Previous launch while the latest request shows progress separately. |
| error | results | ✅ covered | Latest failure/unknown never adopts the old PID; retain old table only with Previous launch heading and separate safe feedback. |
| populated | results | ✅ covered | Exactly one successful acknowledgement shows PID and all six directly visible effective values. |
| partial | results | ✅ covered | Empty directory strings render as blank cells; missing/null required response fields or invalid PID produce unknown outcome rather than a partial success. |
| overflow | results | ✅ covered | At 360px all cells fit the column; long paths wrap with overflow-wrap:anywhere and never hide rows. |
| zero-one-many | results | ✅ covered | Zero successes shows empty copy; one shows one table; later successes replace it, without launch history. |
| long-text | results | ✅ covered | Paths/messages remain selectable and wrap; no ellipsis discards effective configuration data. |
| loading | documentation | ✅ covered | Native link to root Swagger uses normal browser navigation, not API request state; it remains available when signed in. |
| error | documentation | ✅ covered | Browser navigation owns connection errors; documentation navigation never retries a launch or changes API credentials. |
| overflow | documentation | ✅ covered | The small documentation text link fits/wraps within the column with no horizontal page overflow. |
| long-text | documentation | ✅ covered | The fixed English API documentation label wraps naturally and has a visible focus style. |

## Checker Sign-Off

- [x] Dimension 1 Copywriting: PASS
- [x] Dimension 2 Visuals: PASS
- [x] Dimension 3 Color: PASS
- [x] Dimension 4 Typography: PASS
- [x] Dimension 5 Spacing: PASS
- [x] Dimension 6 Registry Safety: PASS
- [x] Dimension 7 Inventory Provenance: PASS (Tool none)

**Approval:** approved 2026-11-06 by independent gsd-ui-checker; post-check state probe appended by parent per workflow.
