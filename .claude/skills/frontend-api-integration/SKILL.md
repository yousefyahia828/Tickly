---
name: frontend-api-integration
description: Integrate Tickly.Web with Tickly.Api, including route contracts, access-token handling, refresh cookies, errors, and SignalR.
---

# Tickly frontend ↔ API integration

## Verify contracts from backend source
The API maps all discovered endpoints under `api/` in `src/Tickly.Api/Program.cs`. Endpoint route strings are relative to that group. Examples:
- `POST /api/auth/login`
- `POST /api/auth/refresh`
- `GET /api/users/me`
- Todo routes such as `/api/todos/{id}` and `/api/todos/create`
- `GET /api/notifications`

Always verify the exact route, verb, DTO shape, response status, authorization policy, and query parameters in the feature's `Endpoint` before writing frontend code. Do not infer the full API from a route name.

## Authentication facts
- Login returns an access token in JSON (`Response(string AccessToken)`).
- Login sets a refresh token in an HttpOnly cookie named `refresh_token`.
- Refresh reads that cookie and returns a new access token; it rotates the refresh token cookie.
- Cookie options in `Authentication/CookieHelpers.cs`: path `/api/auth`, HttpOnly, Secure, SameSite=None, expiry set from token expiry.
- The browser cannot and should not read the HttpOnly refresh cookie. Never store or expose the refresh token in JavaScript.
- The API uses JWT bearer authentication. Inspect token provider and endpoint authorization requirements before implementing token lifetime/claims behavior.

## Browser integration implications
- For refresh requests, browser fetch/XHR must be configured to send credentials (e.g. `credentials: 'include'`) when cross-origin. The API host must have matching credentialed CORS policy and origin configuration; inspect actual hosting configuration before assuming it is configured.
- Because the cookie is Secure and SameSite=None, local HTTP development may behave differently from HTTPS. Prefer the configured HTTPS dev setup; do not weaken cookie security as a workaround.
- Keep the access token in the least-exposed runtime location that fits the chosen app architecture. Do not put access or refresh tokens in localStorage/sessionStorage without an explicit security decision. Prefer in-memory handling where practical; discuss reload/refresh behavior.
- Do not add an auth library unless the task warrants it. Document token refresh concurrency and retry behavior if implementing a shared client.
- Never automatically retry non-idempotent requests after a 401 unless the request can safely be replayed and the refresh logic is coordinated.

## API client pattern
The project has no API client yet. For the first integration, introduce one small shared module only if multiple components need it or auth/error handling must be centralized. It should:
- Resolve the API base URL from Vite environment variables (`import.meta.env.VITE_...`) with a clear development default only if the correct API origin is verified.
- Set JSON headers only when sending JSON; do not force a body/content-type on GET.
- Attach the current access token for protected requests.
- Parse response bodies defensively (JSON, empty, and non-JSON).
- Surface backend ProblemDetails/error responses to UI without leaking internal stack traces.
- Handle 204/201/400/401/403/404/409/429 and 5xx according to actual endpoint contracts.
- Pass `AbortSignal` where cancellation/unmount matters.
- Keep DTO field names and enum serialization aligned with backend JSON serialization. The backend serializes enums as strings.

## SignalR
Backend hubs are mapped at:
- `/hubs/email-notification`
- `/hubs/notifications`

Both hub classes require authorization. No frontend SignalR package or client implementation is present in this snapshot. Before adding realtime behavior, verify hub authentication requirements and package/version compatibility. Do not assume hub event names or payload contracts from the empty hub classes; inspect publishers and notification service first.

## Reference files
- `src/Tickly.Api/Program.cs`
- `src/Tickly.Api/Authentication/CookieHelpers.cs`
- `src/Tickly.Api/Authentication/TokenProvider.cs`
- `src/Tickly.Api/Users/Features/Auth/Login.cs`
- `src/Tickly.Api/Users/Features/Auth/Refresh.cs`
- `src/Tickly.Api/Users/Features/Info/GetProfile.cs`
- `src/Tickly.Api/Common/CustomResults.cs`
- `src/Tickly.Api/Realtime/`
- `src/Tickly.Api/Notifications/`
