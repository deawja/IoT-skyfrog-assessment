---
name: frontend-engineering
description: Design, implement, debug, or review web pages, React components, and browser interactions in an existing or new frontend. Use for responsive layouts, accessible controls, design systems, client-side API flows, and frontend tests. Exclude backend-only, infrastructure-only, and standalone graphic design tasks.
---

# Frontend engineering

## Establish the task

Identify who uses the interface, what they must accomplish, and the observable sign of success. For a review, report prioritized findings with locations, reproduction steps and impact. For an explanation, answer from the code. Make changes when requested.

Before implementation, read applicable repository instructions. Locate the owning package, lockfile, scripts, entry point, routes, styling, neighboring components, data client and tests. Trace one similar interaction end to end. Check the working tree and preserve unrelated edits. Verify the actual framework and rendering model. Never assume Next.js. For a new workspace, follow the user's stack and choose the smallest setup that meets the brief.

## Choose the relevant guidance

Read only the resources that apply, combining them for cross-cutting work.

- For layout, visual identity, accessibility or interactions, read [Interface design](references/interface.md).
- For React, TypeScript, data flows or library choices, read [Implementation](references/implementation.md).
- For a complex screen with several roles or failure paths, adapt the [screen and state template](templates/screen.md) in working notes. Skip generating a planning document unless requested.
- For implementation checks or a quality audit, use [Verification](references/verification.md).

## Deliver the change

1. Turn the request into concrete acceptance checks. Resolve routine gaps from existing patterns. Ask when different interpretations materially change behavior or scope.
2. Preserve the product's architecture, language, navigation and visual conventions unless the task changes them. Sketch the primary path and its recovery path before styling. For a small bug, reproduce it first.
3. Implement the smallest complete change through the real entry point. Reuse installed dependencies and local primitives. Justify any new dependency by a specific unmet need. Keep unrelated migrations and refactors out of scope.
4. Exercise the affected behavior. Fix regressions and repeat the relevant checks. Report what changed, checks actually run with results, and any remaining limitations. Never claim a test passed without executing it.
