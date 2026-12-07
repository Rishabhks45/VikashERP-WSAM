# VikashERP browser authentication contract checks

Run from the repository root using the .NET 10 SDK:

```sh
dotnet run --project Tests/VikashERP.Web.Wasm.Auth.Tests
```

This executable links the actual Web authentication implementation and uses
in-memory test doubles for JavaScript storage and HTTP. It covers sign-in,
session and remember-me persistence, claims and role restoration, renewal and
single read retry, no write replay, and sign-out. A failed assertion exits
with a nonzero code. No production API, shared account, or database is contacted.

This suite does not replace running the WASM app against an isolated API in a
browser, including password reset, cross-origin configuration, or validation
of actual API-issued credentials.
