# Phase 2: Blazor Administrator UI - Discussion Log

> Audit trail only. Planning and execution agents should use 02-CONTEXT.md.

**Dates:** 2026-11-02 through 2026-11-03
**Areas discussed:** Pages and layout, Administrator access, Site and deployment, Launch feedback

## Pages and layout

### How should the administrator UI be organized?

| Option | Selected |
|---|---|
| One page (recommended) | Yes |
| Separate launch and result pages |  |

**User choice:** One page containing the launch action, latest PID/defaults and error feedback.

### How should the six effective defaults appear after a launch?

| Option | Selected |
|---|---|
| All visible (recommended) | Yes |
| Expandable details |  |

**User choice:** All visible with the PID as labeled values; no expandable details section.

### Which language should the administrator UI use?

| Option | Selected |
|---|---|
| English | Yes |
| Russian |  |
| Both with a language switch |  |

**User choice:** English labels, buttons and messages.

### How should the page feel?

| Option | Selected |
|---|---|
| Compact utility page (recommended) | Yes |
| Roomier card layout |  |

**User choice:** Compact utility page: minimal styling, one primary launch button and clear results table.

## Administrator access

### How should administrators sign in?

| Option | Selected |
|---|---|
| Existing API key (recommended) | Yes |
| Separate administrator credentials |  |

**User choice:** Enter the existing API key; no separate administrator accounts.

### How long should sign-in persist?

| Option | Selected |
|---|---|
| Browser session only (recommended) | Yes |
| Remember sign-in across browser sessions |  |

**User choice:** Browser session only; require the key again in a new browser session, with no Remember me option.

### What should be visible before sign-in?

| Option | Selected |
|---|---|
| Sign-in form only (recommended) | Yes |
| Visible controls disabled until sign-in |  |

**User choice:** Only the API-key sign-in form; reveal launch controls and results after authentication.

### What should happen if the API key becomes invalid while signed in?

| Option | Selected |
|---|---|
| Return to sign-in (recommended) | Yes |
| Stay on page and request a replacement key |  |

**User choice:** Return to sign-in, clear the session and results, and show an authentication message.

## Site and deployment

### Where should the Blazor administrator UI run?

| Option | Selected |
|---|---|
| Inside Exchange.Api (recommended) | Yes |
| Separate Blazor app |  |

**User choice:** Inside Exchange.Api at /admin, with Swagger remaining at /; one app to start and deploy.

### Who should be able to open the administrator UI initially?

| Option | Selected |
|---|---|
| This computer only (recommended) | Yes |
| Other computers on your network |  |

**User choice:** This computer only, using http://127.0.0.1:5080/admin.

### When starting Exchange.Api from the IDE, which page should open automatically?

| Option | Selected |
|---|---|
| Administrator UI (recommended) | Yes |
| Swagger |  |

**User choice:** Administrator UI at /admin; Swagger remains available at /.

### Should the administrator page include a link to Swagger?

| Option | Selected |
|---|---|
| Yes (recommended) | Yes |
| No |  |

**User choice:** Yes, include a small API documentation link.

## Launch feedback

### What should happen when the administrator clicks Start exchange?

| Option | Selected |
|---|---|
| Launch immediately (recommended) | Yes |
| Ask for confirmation first |  |

**User choice:** Launch immediately without confirmation. Disable the button while the request is pending and allow another launch after acknowledgment without waiting for child-process completion.

### When starting another exchange, what should happen to the previous result?

| Option | Selected |
|---|---|
| Keep it visible (recommended) | Yes |
| Clear it immediately |  |

**User choice:** Keep the previous successful result visible and labeled Previous launch while the new request is pending, then replace it with the new result.

### If a launch request fails, how much detail should the page show?

| Option | Selected |
|---|---|
| Clear message with expandable details (recommended) | Yes |
| Clear message only |  |

**User choice:** Show a clear message with expandable safe diagnostic details when available. Failed launches require manual retry.

### If the connection drops before a launch acknowledgment arrives, what should the page show?

| Option | Selected |
|---|---|
| Explicit warning (recommended) | Yes |
| Generic connection error |  |

**User choice:** Launch status unknown. The process may have started. Check before trying again. Do not automatically retry.

## Additional reference and review

The user requested DESIGN.md as a reference. It was copied unchanged to docs/design/DESIGN.md; its contents are design reference material rather than executable instructions. Existing compact-layout choices remain authoritative.

The user chose to move on after each area, reviewed the overall summary, and approved writing the phase context on 2026-11-03.

## Implementation discretion

No explicit you-decide answer was given. Rendering mode, safe sign-in validation, and session implementation remain research/planning choices constrained by the selected behavior.

## Deferred Ideas

No new deferred ideas. Existing explicit client selection and compatibility work remains Phase 3.
