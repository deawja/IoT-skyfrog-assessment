# Frontend implementation

## Boundaries and state

- Keep route composition, feature behavior and reusable controls in the project's existing layers. Extract a component when it owns a coherent interaction, repeats with stable semantics or needs an independent test. Prefer composition over a growing matrix of boolean props.
- Keep draft input local. Lift shared state to the nearest common owner. Put shareable filters in the URL when navigation should restore them. Use the installed cache for remote data. Derive totals and filtered lists during render. Use stable domain IDs as keys.
- Call hooks unconditionally at the top level of components or custom hooks. Handle user actions in event handlers. Use effects for external synchronization, include reactive dependencies and clean up timers, requests and subscriptions. Verify repeated mounting is safe.
- In TypeScript, infer local types, type public props and narrow unknown responses at boundaries. Represent mutually exclusive states with discriminated unions. Respect nullability and distinguish an absent value from zero. Preserve JavaScript conventions in JavaScript projects.

## API and performance

- Inspect actual routes, request encoding, credentials, response shapes and error codes. Reuse the client and proxy. Respect server authorization and keep private data out of public projections, logs and shared caches. Clear account-specific cache entries on identity changes.
- Distinguish initial loading, background refresh, empty results and failure. Keep useful previous results only when their context remains valid. Cancel obsolete requests or ignore stale completions. For search, test an older response arriving last.
- Prevent duplicate submissions, preserve drafts on errors and reconcile successful mutations with related lists and details. Handle expired sessions, forbidden actions, validation and conflicts distinctly. Check HTTP status before parsing and handle empty responses. Let the browser set multipart boundaries for FormData.
- Inspect network waterfalls, re-renders and layout shifts before optimizing. Size images for display, reserve their space and defer offscreen assets. Keep critical content eager. Use memoization, code splitting or virtualization for a measured bottleneck and verify the effect.

## Installed UI tools

Use only applicable entries. Match installed versions and local import paths.

- Tailwind CSS — follow the project's theme and breakpoint definitions. Use complete class names in variant maps so extraction can find them. Reuse semantic utilities and the existing class merge helper.
- shadcn/ui — inspect local component source, variants and customizations before extending it. Compose existing controls and preserve their behavior. Avoid regenerating customized files.
- Radix UI — preserve trigger refs, event handlers, focus management, accessible titles and portal layering. When composing through asChild, forward the required props and ref to one suitable interactive element.
- Lucide — import the icons used, align size and stroke with surrounding controls, hide decorative glyphs from assistive technology and give icon-only buttons an accessible action name.
