# API Versioning Policy

## 1. Breaking Changes
A change is breaking if it requires existing clients to update their code to avoid failure. Examples include:
* Removing or renaming a response field or request parameter.
* Changing a HTTP status code.
* Tightening validation rules on existing endpoints.
* Changing the default sort order of returned data.

## 2. Additive (Non-Breaking) Changes
Changes that do not break existing client integrations are non-breaking. Examples include:
* Adding a new optional request field or query parameter.
* Adding an entirely new API endpoint.
* Adding a new field to an existing JSON response payload.

## 3. Sunset Window
When a new major API version (V2) is released, the previous version (V1) will remain fully operational for a minimum sunset window of 6 months. This ensures rural training centres on quarterly maintenance schedules have sufficient time to migrate.

## 4. Communication Plan
To ensure clients are aware of deprecations and shutdowns, we will:
* Include Deprecation, Sunset, and Link HTTP headers in V1 responses from day one of V2.
* Publish a detailed entry in the CHANGELOG.
* Send a direct email notification to every team holding an active API key.
* Send a calendar invite for the final V1 shutdown date to affected stakeholders.

## 5. Skipping Versions
Clients are not forced to migrate through every intermediate version. Upgrading directly from V1 to V3 is fully supported, provided the client meets all requirements of the target version.