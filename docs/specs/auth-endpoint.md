# Spec: OAuth2 Token Endpoint

Written before implementation to fix the exact grant this API supports, since "authenticate with OAuth2" is ambiguous on its own.

## Decision

This API only exposes the **Client Credentials Grant** (RFC 6749 §4.4). There are no end users signing in through this API — callers are trusted backend clients (e.g. an internal admin tool, a warehouse integration job), so a full authorization-code / login-screen flow would model a use case that does not exist here. See `docs/architecture-decisions.md` for the comparison against running a separate Duende IdentityServer instance and why this project issues its own tokens instead.

## Endpoint

### `POST /connect/token`
- Auth: none (this is the endpoint that grants auth).
- Content type: `application/x-www-form-urlencoded`.
- Request fields: `grant_type=client_credentials`, `client_id`, `client_secret`. Per RFC 6749 §2.3.1, `client_id`/`client_secret` may instead be sent via the `Authorization: Basic base64(client_id:client_secret)` header — the endpoint accepts either, body fields taking precedence if both are present. This matters in practice: Swagger UI's OAuth2 "Authorize" dialog for the Client Credentials flow sends credentials via the Basic Auth header, not the form body, so supporting only the body form breaks the in-browser "Authorize" flow even though a raw body-only `curl` call works fine.
- Rules:
  - `grant_type` must be exactly `client_credentials`; anything else is rejected.
  - `client_id` / `client_secret` are validated against the single client configured via the `OAuth__ClientId` / `OAuth__ClientSecret` environment variables — there is no multi-tenant client store, by design, since this API has exactly one caller type.
- Success: `200 OK` with a standard OAuth2 token response:
  ```json
  { "access_token": "...", "token_type": "Bearer", "expires_in": 3600 }
  ```
- Errors:
  - `400 { "error": "unsupported_grant_type" }` if `grant_type` is not `client_credentials`.
  - `401 { "error": "invalid_client" }` if the client id/secret pair does not match.

## Token contract

Issued tokens are JWTs signed with HMAC-SHA256 using `OAuth__SigningKey`, with `iss`/`aud` set from `OAuth__Issuer` / `OAuth__Audience`, and a `client_id` claim identifying the caller. Every other endpoint in the API validates this same token via `AddJwtBearer` with matching issuer/audience/signing-key configuration — there is no network call to a separate identity service at request time, which keeps the API self-contained for this exercise.
