# VikashERP-WSAM

Open VikashERP.Wasm.sln in this directory. It contains the standalone WebAssembly web app and its API, Application, Domain, Infrastructure, and SharedKernel projects. The legacy Blazor Server solution and its backend remain in the [original VikashERP repository](https://github.com/Rishabhks45/VikashERP).

The copied API uses https://localhost:7014 (HTTP port 5264). WASM uses https://localhost:7298 (HTTP port 5091) and uses the copied HTTPS API in Development. Run the API and WASM separately with their https launch profiles. Use the .NET 10 SDK, Node.js and a trusted local development certificate.

Before starting the copied API, set ConnectionStrings__DefaultConnection, Jwt__SecretKey and any needed Encryption__MasterKey and SendGridSettings secrets in the API environment; use a separate database, not the legacy production database. The copied API does not inherit the original API's credentials. Configure ClientApp__BaseUrl and Cors__WebOrigins__0 for the new hosted web origin. In the published WASM wwwroot/appsettings.json, set ApiSettings:BaseUrl to the new API's HTTPS origin; only leave it blank for an intentional same-origin API proxy. Never place secrets in the static WASM configuration.

Build from this folder: dotnet build VikashERP.Wasm.sln -c Release.
Run the auth checks: dotnet run --project Tests/VikashERP.Web.Wasm.Auth.Tests -c Release.

The WASM API and legacy Server API are independent. Runtime uploads, deployment secrets and database contents are not part of this repository. When moving an existing deployment, keep its runtime assets and configure the new deployment separately.

Source snapshot: original WASM feature branch at f12740c.

## Staff accounts database prerequisite

Before starting this version of the standalone API against a database created from an older schema, apply the idempotent `backend/VikashERP.SharedKernel/Database/AddProtectedAdminFlag.sql` script to the database used by that API. It preserves existing flags and adds the column only when absent. Fresh SQL installs include the column in `Tables/Users.sql`. The application does not run this script on startup.

See [WASM deployment](WASM_DEPLOYMENT.md) for hosting and environment configuration.
