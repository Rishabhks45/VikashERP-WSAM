# VikashERP WebAssembly development and hosting

This guide covers the standalone WASM frontend and its API in this repository. The original Blazor Server application and API are separate.

## Build and run

- Use .NET 10 SDK and Node.js 20+ with npm. The separate `VikashERP.Web.Wasm` project uses the lockfile, compiles Tailwind CSS locally via MSBuild, and does not require the Tailwind CDN.
- Start this repository's API with an **isolated database** and its HTTPS development profile. Configure connection strings and JWT signing settings on the API host only. Use a browser-trusted local certificate (for example, `dotnet dev-certs https --trust` where supported).
- Run `dotnet run --project VikashERP.Web.Wasm --launch-profile https`. The frontend development config points to `https://localhost:7014/`. The WASM HTTPS origin is `https://localhost:7298`; it is separate from the original Server project at `https://localhost:7297`. In the local API environment, configure an unused `Cors__WebOrigins__<index>` entry for `https://localhost:7298` (and for `http://localhost:5091` only if using the WASM HTTP profile). Do not overwrite an existing allowed origin. Adjust the public development API URL if your local API uses another origin.
- Publish with `dotnet publish VikashERP.Web.Wasm/VikashERP.Web.Wasm.csproj -c Release -o artifacts/vikasherp-web`. Deploy the contents of the resulting `wwwroot` to a static host. The frontend does not need an ASP.NET server process.

## Production configuration

1. Set `ApiSettings:BaseUrl` in the published frontend `appsettings.json` to the API origin (HTTPS). Its empty value uses the current origin, suitable only when that host already routes API requests to the backend. This file is public; never put credentials, private configuration or signing keys in it.
2. If hosted on separate origins, set server-side `Cors__WebOrigins__0` to the exact HTTPS frontend origin, with no path. Add more numbered entries only for approved environments. Existing development origins remain as they were.
3. Serve `.wasm` with `application/wasm`, preserve static asset URLs and configure SPA fallback to `index.html` only for frontend navigation routes. Do not rewrite missing assets or API requests into successful HTML responses. If serving under a path prefix rather than an origin root, review existing root-relative route links first.
4. Validate direct links such as `/login`, `/products` and `/reset-password` in a real browser before rollout. Confirm the API's existing password-reset links resolve to the approved Web URL.

## Session behavior

Unlike the original Server project's auth cookie, a standalone browser frontend sends the existing access token to the API. Sessions use browser session storage unless Remember me is selected, in which case the existing refresh flow can restore a session after closing the browser. Existing cookies do not transfer into the WASM implementation; sign in separately when opening the WASM app. The browser claim parser is used only for UI routing and display; the API still validates requests and policies. Safe reads may replay once after successful refresh, but financial writes are not replayed. A network failure while sending a financial write should be reconciled against the current record before manually retrying.
