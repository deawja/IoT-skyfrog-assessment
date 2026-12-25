# Verification

Choose checks based on the changed behavior and repository requirements. Run from the owning package using its package manager. Record the actual command, outcome and any blocked coverage.

## Build and component checks

- Inspect scripts, CI and test configuration. Run the applicable build, lint, type checks and focused tests. A bundler can succeed without checking types. If a script is missing, inspect the existing tooling for an equivalent and report any gap.
- Use the existing component runner and user-event helpers. Query by role and accessible name. Exercise a meaningful transition, such as validation followed by correction, and assert the visible result. Mock at the network boundary when supported. Test empty, slow or failed requests when they change the interaction.
- For a regression, reproduce the original failure and check the corrected behavior. Add a focused test when it prevents recurrence. Distinguish pre-existing failures using evidence from the same environment.

## Browser and accessibility

1. Use the existing Playwright configuration, fixtures and development server when available. Confirm the server URL and safe test data. Use isolated accounts for role-specific flows. Avoid changing real user records.
2. Drive the real route with role or label locators. Wait for observable outcomes with retrying assertions. Avoid fixed sleeps. Exercise success and a likely failure, then refresh or navigate back when persistence matters. Inspect console errors and failed requests.
3. Check a narrow phone, a wide desktop and widths around the layout change. Include 320 CSS pixels for reflow where applicable. Inspect long localized content, clipped overlays, accidental horizontal scrolling and keyboard reachability. Compare screenshots at matching viewport and state when visual fidelity matters.
4. Navigate by keyboard through the changed flow. Check focus order, activation, modal dismissal, validation messages and recovery. Inspect accessible names, contrast, reduced motion and enlarged text. Run the project's automated accessibility checks when available. Record manual coverage separately.
5. If Playwright is unavailable, use an available browser for targeted checks. If no browser runs, report which interactions remain unverified. Keep screenshots and traces free of sensitive data.

For example, adapt these Playwright assertions to the actual labels and seeded data in a retry flow.

```ts
await page.getByRole('button', { name: 'Retry' }).click()
await expect(page.getByRole('alert')).toHaveCount(0)
await expect(page.getByRole('heading', { name: 'Circuit basics' })).toBeVisible()
```
