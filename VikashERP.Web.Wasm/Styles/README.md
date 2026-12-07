# Web styles

Use Node.js 20 or newer. A regular Web build or publish runs the locked npm
restore when needed and compiles optimized Tailwind CSS into
`wwwroot/css/tailwind.css`. Do not commit that generated file.
For styling-only iteration, run `npm ci` and `npm run css:watch` from
`VikashERP.Web.Wasm`. Use a normal publish (without `--no-build`) after changing styles.

Use `bg-canvas` for the workspace, `bg-surface` for panels, `text-ink` and
`text-muted` for text, and `border-line` for dividers. The `dark` class on
the root HTML element switches those semantic tokens. Primary actions use
`bg-primary text-white hover:bg-primary-hover`; inline links use `text-link`.
Status copy on plain surfaces uses the higher-contrast `text-success-text`,
`text-warning-text`, or `text-danger-text` tokens.

Keep complete class names in Razor, C#, HTML or JavaScript (for example,
`isActive ? "bg-primary text-white" : "bg-surface text-ink"`).
Do not concatenate a utility class from fragments, because the compiler
cannot discover the resulting class. For finite values that cannot be
expressed as literals, declare the exact set in a Tailwind `@source inline`
directive. Never turn API response values into arbitrary CSS classes.
