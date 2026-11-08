---
name: frontend-react-vite
description: Implement user interfaces in Tickly.Web using its current React 19, Vite 8, JavaScript/JSX, ESLint, and CSS setup; establish patterns without assuming absent libraries.
---

# Tickly.Web — React + Vite

## Actual starting point (verified)
`src/Tickly.Web` is currently the default React + Vite starter, not a completed frontend architecture.
- React and React DOM `^19.3.1`.
- Vite `^8.3.5`, `@vitejs/plugin-react`.
- JavaScript ES modules and `.jsx` components; no TypeScript configuration/files in the supplied project.
- `src/main.jsx` mounts `<App />` inside React `StrictMode`.
- `src/App.jsx` is the starter counter/docs page.
- Styles are plain CSS in `src/index.css` and `src/App.css`.
- ESLint 10 with recommended JS, React Hooks, and React Refresh rules.
- No router, UI component library, CSS framework, API client, query/cache library, state-management library, form library, or frontend test runner is currently installed.

Treat these as facts about this snapshot only; re-check package.json and source before each substantial frontend change.

## Non-negotiable workflow
1. Inspect `package.json`, `src/main.jsx`, `src/App.jsx`, global CSS, and the nearest existing component/feature.
2. Preserve JavaScript/JSX unless the task explicitly asks to migrate to TypeScript. Do not create `.tsx` files without first adding and configuring TypeScript.
3. Do not install libraries merely because they are popular. If routing, server-state, forms, or UI primitives are needed, explain the need and propose the smallest dependency choice before introducing it.
4. Keep components focused and composable. Avoid giant page components and premature abstractions.
5. Keep UI state in React state/hooks; never mutate state objects/arrays directly.
6. Use semantic HTML, accessible labels, keyboard-operable controls, meaningful button types, and useful alt text.
7. Handle loading, empty, error, success, and disabled states for asynchronous workflows.
8. Keep presentation separate from API/network concerns. Avoid embedding fetch logic and business rules throughout JSX.
9. Keep styles scoped by component/page conventions that emerge. The current starter uses global `index.css` and app-level `App.css`; no CSS Modules or styling system is configured.
10. Run `npm run lint` and `npm run build` from `src/Tickly.Web` after changes.

## Suggested growth path (not yet existing conventions)
When adding the first real feature, establish a small feature-oriented structure and document the choice. A reasonable starting point, only if it fits the feature, is:
- `src/features/<feature>/components/`
- `src/features/<feature>/pages/`
- `src/features/<feature>/hooks/`
- `src/features/<feature>/api/`
- `src/shared/components/`
- `src/shared/lib/`
- `src/app/` for app shell/configuration

Do not create all these folders empty or migrate the starter before a concrete use case needs them. Keep route/page-specific code close to the feature. Prefer named exports for reusable components/hooks if that becomes the local convention; follow the first established pattern consistently.

## React implementation guidance
- Use function components and hooks.
- Keep component props explicit and minimal.
- Use functional state updates when next state depends on previous state.
- Derive values during render instead of storing redundant derived state.
- Keep effects for synchronization with external systems, not for ordinary derived calculations or event handling.
- Clean up subscriptions, timers, and event listeners.
- Avoid unstable object/function dependencies in effects; memoize only when it solves a real identity/performance problem.
- Use stable keys for lists.
- Do not suppress React Hooks lint rules without a documented reason.

## JavaScript conventions
- Follow the existing single-quoted imports and semicolon-free style.
- Use `const` by default; use `let` only for reassignment.
- Prefer descriptive names and early returns.
- Avoid `any`-like unvalidated dynamic data; validate API responses at the boundary when practical.
- Do not mix CommonJS with the project's ES module configuration.

## CSS and responsive UI
- Inspect existing CSS variables, reset/base styles, and responsive breakpoints before changing them.
- Prefer reusable CSS custom properties for repeated tokens; avoid scattered magic values.
- Build responsive layouts mobile-first where practical.
- Include visible focus states and sufficient contrast.
- Respect reduced-motion preferences for nonessential animation.
- Avoid inline styles for large styling systems; use CSS files consistent with the current setup.
- Do not replace the existing styling approach with Tailwind, CSS-in-JS, or a component framework unless explicitly agreed.

## Tooling
Scripts in `package.json`:
- `npm run dev` — Vite dev server.
- `npm run lint` — `eslint .`.
- `npm run build` — `vite build`.
- `npm run preview` — preview production build.

No `test` script currently exists. Do not invent one in documentation or claim a test suite is available.
