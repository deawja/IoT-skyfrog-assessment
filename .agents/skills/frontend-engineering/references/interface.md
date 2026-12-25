# Interface design

## Composition and visual identity

- Start with actual content, the most frequent decision and the next action. A review queue benefits from aligned rows, filters and visible status. A reading view needs a clear title, comfortable measure and an obvious way to continue.
- Use the existing visual system. When direction is open, choose a recognizable feature grounded in the subject, such as a circuit diagram alongside a wiring step. Remove decoration that could be transplanted onto any product. Avoid automatic hero sections, repeated card grids, gradient blobs and gratuitous badges.
- Group by proximity and alignment before adding borders. Give the main action distinct emphasis. Set density by frequency of use and input method. Keep destructive actions distinct from routine controls.

## Tokens and type

- Map recurring values to existing tokens. For a new system, connect palette values to semantic roles such as surface, text, accent, danger and focus. Introduce component tokens only for independently changing decisions. Test each supported theme.
- Use lightness for hierarchy, chroma for emphasis and consistent hues for meaning. Pair status colors with text or symbols. Aim for WCAG AA contrast of 4.5:1 for regular text, 3:1 for large text and 3:1 for essential control boundaries and indicators.
- Choose a small type scale and consistent spacing rhythm. Check real glyph coverage, line height and fallback metrics across supported languages. Test Thai combining marks, long names, unbroken URLs and numeric alignment where relevant.

## Adaptation and interaction

- Begin with the narrowest usable flow. Use intrinsic sizing, flexible tracks and wrapping. Move a breakpoint to where content collides. Preserve reading and keyboard order as columns collapse. Give wide tables and code their own labeled scroll region when two-dimensional layout matters.
- Prefer native links, buttons, inputs and headings. Supply visible labels, accessible names and useful alternatives for meaningful images. Explain errors beside fields and associate them programmatically. Announce asynchronous results without stealing focus.
- Provide visible keyboard focus, touch alternatives to hover and a non-drag way to reorder. Aim for 44 CSS pixel touch targets where space permits. Check smaller targets for separation. Keep focused controls clear of sticky bars and the software keyboard.
- Make pressed, selected, busy, invalid and disabled states distinguishable. Explain blocked actions. Preserve user input on failure. For dialogs, move focus inside, contain it while modal, support Escape where appropriate and restore focus on close.
- Use short transitions to explain a state change. Prefer opacity and transform, honor reduced motion and keep the outcome understandable with motion disabled. Avoid layout jumps while images or async results load.
