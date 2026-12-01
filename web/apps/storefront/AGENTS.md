# Agent guidance: the Storefront frontend (React)

A single-page app: Vite, React, TypeScript, TanStack Router, Query, Form and Table.
The .NET host serves it on the same origin as its API. The only contract with the backend is `openapi.json`.

## Commands

Run them in `web/apps/storefront/`.

| Command | What it does |
| --- | --- |
| `npm ci` | Installs the exact versions of `package-lock.json` |
| `npm run check` | Typecheck and lint. Run it after every change. |
| `npm run build` | Typecheck, then build to `dist/` |
| `npm run generate` | Regenerates `src/client/` from `openapi.json` |
| `npm run dev` | Starts Vite on `PORT` (5173 when unset). Open the app through the host, not through this port. |
| `npm run typecheck` / `npm run lint` | The two halves of `check` |

`npm run dev` and `npm run build` also rewrite `src/routeTree.gen.ts` from the files in `src/routes/`.
After you add, move or delete a route file, run `npm run build` and commit the route tree.

## Layout

```text
openapi.json       the contract, written by the backend build. Never edit it.
src/main.tsx       starts the app: API client setup, query client, router
src/routes/        one file per URL. Glue only.
src/features/      auth, shell, shop, orders, profile. All UI and logic live here. The header and its nav links are in shell.
src/lib/           small helpers that know no feature: API client setup, error messages, formats
src/client/        the generated API client. Never edit it.
src/styles.css     the one stylesheet
```

## Rules

Lint enforces rules 1 to 5. A lint error that names one of them means the design is wrong, not the lint config.

1. **Dependencies point down only:** `main.tsx` > `routes` > `features` > `lib` > `client`. A file never imports from a layer above its own.
2. **A feature exports only through its `index.ts`.** A route, `main.tsx` or another feature imports `../features/<name>` and nothing deeper. Inside one feature, import files directly.
3. **A route file is glue only.** It holds the loader, the params and one page component from a feature. It holds no HTML elements and no logic. The loader calls a `load<Page>` function of the feature.
4. **Never type a backend URL and never call `fetch`.** Use the functions in `src/client/sdk.gen.ts` and the query and mutation options in `src/client/@tanstack/react-query.gen.ts`.
5. **Sign-in and sign-out are browser navigations, not API calls.** Their two paths live in `src/features/auth/urls.ts` and nowhere else. Use `SignInPage` and `SignOutButton`. Do not call the generated `login` or `logout`.
6. **Never edit `src/client/` or `src/routeTree.gen.ts`.** To change the client, change the backend, let it rewrite `openapi.json`, then run `npm run generate`. Commit the result.
7. **Server data lives in TanStack Query.** Do not copy it into `useState`. After a mutation, invalidate the query keys it changes, with the generated `...QueryKey()` functions. There is no client state library. Do not add one.
8. **Permissions are the strings that `/bff/user` returns**, such as `orders:place`. Hide a control the user may not use: `const can = useCan(); can('orders:place')`. Guard a loader with `can(await ensureSession(queryClient), '...')`. Never check a role. The backend does the enforcing. Add a new string to the `Permission` type in `src/features/auth/permissions.ts`.
9. **Every mutating request carries the antiforgery header.** `src/lib/api-client.ts` adds `X-XSRF-TOKEN` from the `XSRF-TOKEN` cookie to every request that is not a GET. Do not add the header anywhere else and do not remove the interceptor.
10. **Requests go to the page's own origin.** Do not set a base URL. Do not add a proxy or an `hmr` port to `vite.config.ts`: the host forwards requests to Vite, not the other way round.
11. **Forms use TanStack Form and mirror the backend's shape rules** for the user's benefit, with `onChange` validators. The rule itself lives in the backend. Keep the mirrored limits in the feature's `*-rules.ts` file and take them from `openapi.json`.
12. **A form shows every problem in one `FormErrors` block:** its own validation messages first, otherwise the server's. `problemMessages(error)` reads the `errors` map of a validation failure, or the `title` of any other failure.
13. **Tables use TanStack Table.** Define `features` and `columns` at module scope, or memoize them.
14. **Keep the `data-testid` attributes.** The end-to-end tests find elements by them. Give a new control a new one.
15. **Plain CSS in `src/styles.css`.** No UI kit, no CSS framework, no design system.
16. **Do not create a `shared`, `common` or `utils` folder.** Code used by one feature stays in that feature. Tolerate duplication until the third copy, then move it to `src/lib/`.
