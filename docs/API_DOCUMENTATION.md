# XXIV Parking — API reference

Generated from the controllers, the request/response models and the OpenAPI document of the backend (`develop`, 2026-11-20): 195 endpoints. Swagger UI with the same endpoints runs at `/swagger`; the raw document is `/swagger/v1/swagger.json`. Requirements: SRS v1.7 (`docs/SRS_v1.7.docx`).

## Conventions

- **Base URL:** the API host, for example `https://localhost:5001` in development. Every route below starts with `/api`.
- **Authentication:** `Authorization: Bearer <JWT>` from `POST /api/users/authenticate`, `/two-factor`, `/login-otp/verify` or `/login-google`. The token carries the user id and the role (`Admin`, `Manager`, `Staff`, `User`). "Public" endpoints need no token.
- **Lot scope:** Manager and Staff endpoints only work on the lots assigned to the caller (`UserLotAccess`); another lot returns **403**. The vehicle-verification permission is chain-wide.
- **On shift:** endpoints marked *on shift* change vehicles or money and are refused with **403** `"You are not on shift"` when a Staff has not started the current shift or the shift has ended (reads still work; `WorkSchedule:RequireShiftForPos=false` turns the check off). Managers and Admins are not checked.
- **JSON:** camelCase property names; times are UTC ISO-8601 (`2026-11-20T03:15:00Z`) unless a field says otherwise; money is VND as a number; status values are the strings listed in [Status values](#status-values).
- **Envelope:** almost every endpoint answers with an `ApiResult<T>`:

```json
{ "succeeded": true, "result": { /* T */ }, "errors": [] }
```

  Each endpoint below gives `T` ("Returns"). Errors use the same envelope with `succeeded: false`, `result: null` and messages in `errors`.
- **Status codes:** `200` success; `400` validation or business rule (message in `errors`); `401` no or expired token; `403` wrong role, other lot or not on shift; `404` not found; `409` concurrent change (retry); `429` rate limit; `500` unexpected error.
- **Rate limits:** public layout and lot endpoints, password reset (5 per window) and the assistant chat (10 per minute per IP) are rate limited.
- **Real-time:** SignalR hubs under `/api/hubs/*` push changes; see [Real-time hubs](#real-time-hubs).

## Contents

- [Authentication](#authentication) (9)
- [Profile, vehicles and account](#profile-vehicles-and-account) (21)
- [Public lots, layout and assistant](#public-lots-layout-and-assistant) (8)
- [Reservations](#reservations) (9)
- [Customer sessions and gate requests](#customer-sessions-and-gate-requests) (8)
- [Payments](#payments) (7)
- [Wallet](#wallet) (4)
- [Notifications](#notifications) (4)
- [Staff: gate, POS and cash drawer](#staff-gate-pos-and-cash-drawer) (30)
- [Staff: booked bay cases](#staff-booked-bay-cases) (4)
- [Vehicle verification](#vehicle-verification) (4)
- [Duty board, leave and payroll](#duty-board-leave-and-payroll) (23)
- [Manager: Staff accounts](#manager-staff-accounts) (7)
- [Manager: operations and approvals](#manager-operations-and-approvals) (7)
- [Manager: pricing](#manager-pricing) (12)
- [Manager: revenue](#manager-revenue) (2)
- [Lots, zones and slots (Admin, Manager)](#lots-zones-and-slots-admin-manager) (17)
- [Admin: accounts](#admin-accounts) (8)
- [Admin: dashboard and revenue](#admin-dashboard-and-revenue) (4)
- [Admin: parking simulation](#admin-parking-simulation) (7)
- [Real-time hubs](#real-time-hubs)
- [Status values](#status-values)
- [Models](#models)

## Authentication

| Method | Route | Access | Summary |
| --- | --- | --- | --- |
| POST | [`/api/users/register`](#post-apiusersregister) | Public | Creates a customer account. |
| POST | [`/api/users/authenticate`](#post-apiusersauthenticate) | Public | Signs in with email and password; returns the tokens, or a two-factor challenge when it is enabled. |
| POST | [`/api/users/two-factor`](#post-apiuserstwo-factor) | Public | Completes a sign-in with the two-factor code sent by email. |
| POST | [`/api/users/two-factor/resend`](#post-apiuserstwo-factorresend) | Public | Sends a new two-factor code for a pending sign-in. |
| POST | [`/api/users/login-otp/request`](#post-apiuserslogin-otprequest) | Public | Sends a one-time sign-in code to the email address. |
| POST | [`/api/users/login-otp/verify`](#post-apiuserslogin-otpverify) | Public | Signs in with the one-time code sent by email. |
| POST | [`/api/users/forgot-password`](#post-apiusersforgot-password) | Public | Emails a password reset link; the answer is the same whether or not the email has an account. |
| POST | [`/api/users/reset-password`](#post-apiusersreset-password) | Public | Sets a new password with the token from the reset link. |
| POST | [`/api/users/login-google`](#post-apiuserslogin-google) | Public | Signs in (or signs up) with a Google ID token. |

### POST /api/users/register

Creates a customer account.

**Access:** Public

**Body** (`application/json`): `CreateUserModel`

| Field | Type | Description |
| --- | --- | --- |
| `userName` | string |  |
| `fullName` | string |  |
| `email` | string |  |
| `password` | string |  |
| `phoneNumber` | string |  |
| `citizenId` | string | Citizen ID (CCCD): 12 digits, one account per Citizen ID. |

**Returns:** `ApiResult<CreateUserResponseModel>` → `result` is [CreateUserResponseModel](#model-createuserresponsemodel)

| Field | Type | Description |
| --- | --- | --- |
| `id` | string (uuid) |  |
| `employeeCode` | string |  |

### POST /api/users/authenticate

Signs in with email and password; returns the tokens, or a two-factor challenge when it is enabled.

**Access:** Public

**Body** (`application/json`): `LoginUserModel`

| Field | Type | Description |
| --- | --- | --- |
| `username` | string |  |
| `email` | string |  |
| `password` | string |  |

**Returns:** `ApiResult<LoginResponseModel>` → `result` is [LoginResponseModel](#model-loginresponsemodel)

| Field | Type | Description |
| --- | --- | --- |
| `userId` | string |  |
| `username` | string |  |
| `fullName` | string |  |
| `email` | string |  |
| `phoneNumber` | string |  |
| `role` | string |  |
| `employeeCode` | string |  |
| `token` | string |  |
| `requiresTwoFactor` | boolean |  |
| `twoFactorToken` | string |  |
| `destination` | string |  |

### POST /api/users/two-factor

Completes a sign-in with the two-factor code sent by email.

**Access:** Public

**Body** (`application/json`): `TwoFactorLoginModel`

| Field | Type | Description |
| --- | --- | --- |
| `twoFactorToken` | string |  |
| `code` | string |  |
| `email` | string |  |
| `rememberMe` | boolean |  |

**Returns:** `ApiResult<LoginResponseModel>` → `result` is [LoginResponseModel](#model-loginresponsemodel)

| Field | Type | Description |
| --- | --- | --- |
| `userId` | string |  |
| `username` | string |  |
| `fullName` | string |  |
| `email` | string |  |
| `phoneNumber` | string |  |
| `role` | string |  |
| `employeeCode` | string |  |
| `token` | string |  |
| `requiresTwoFactor` | boolean |  |
| `twoFactorToken` | string |  |
| `destination` | string |  |

### POST /api/users/two-factor/resend

Sends a new two-factor code for a pending sign-in.

**Access:** Public

**Body** (`application/json`): `ResendTwoFactorModel`

| Field | Type | Description |
| --- | --- | --- |
| `twoFactorToken` | string |  |
| `email` | string |  |

**Returns:** `ApiResult<ResendTwoFactorResponseModel>` → `result` is [ResendTwoFactorResponseModel](#model-resendtwofactorresponsemodel)

| Field | Type | Description |
| --- | --- | --- |
| `succeeded` | boolean |  |
| `twoFactorToken` | string |  |
| `destination` | string |  |
| `message` | string |  |

### POST /api/users/login-otp/request

Sends a one-time sign-in code to the email address.

**Access:** Public

**Body** (`application/json`): `RequestLoginOtpModel`

| Field | Type | Description |
| --- | --- | --- |
| `email` | string |  |

**Returns:** `ApiResult<string>` → `result` is string

### POST /api/users/login-otp/verify

Signs in with the one-time code sent by email.

**Access:** Public

**Body** (`application/json`): `VerifyLoginOtpModel`

| Field | Type | Description |
| --- | --- | --- |
| `email` | string |  |
| `code` | string |  |

**Returns:** `ApiResult<LoginResponseModel>` → `result` is [LoginResponseModel](#model-loginresponsemodel)

| Field | Type | Description |
| --- | --- | --- |
| `userId` | string |  |
| `username` | string |  |
| `fullName` | string |  |
| `email` | string |  |
| `phoneNumber` | string |  |
| `role` | string |  |
| `employeeCode` | string |  |
| `token` | string |  |
| `requiresTwoFactor` | boolean |  |
| `twoFactorToken` | string |  |
| `destination` | string |  |

### POST /api/users/forgot-password

Emails a password reset link; the answer is the same whether or not the email has an account.

**Access:** Public · rate limited (`PasswordResetRateLimit`)

**Body** (`application/json`): `ForgotPasswordModel`

Asks for a password reset link to be emailed.

| Field | Type | Description |
| --- | --- | --- |
| `email` | string |  |

**Returns:** `ApiResult<string>` → `result` is string

### POST /api/users/reset-password

Sets a new password with the token from the reset link.

**Access:** Public · rate limited (`PasswordResetRateLimit`)

**Body** (`application/json`): `ResetPasswordModel`

Sets a new password with the token from the reset link.

| Field | Type | Description |
| --- | --- | --- |
| `email` | string |  |
| `token` | string | The token exactly as it appears in the link (Base64Url). |
| `newPassword` | string |  |
| `confirmPassword` | string |  |

**Returns:** `ApiResult<string>` → `result` is string

### POST /api/users/login-google

Signs in (or signs up) with a Google ID token.

**Access:** Public

**Body** (`application/json`): `GoogleLoginModel`

POST /api/Users/login-google: the ID token (credential) from Google Identity Services.

| Field | Type | Description |
| --- | --- | --- |
| `idToken` | string |  |

**Returns:** `ApiResult<LoginResponseModel>` → `result` is [LoginResponseModel](#model-loginresponsemodel)

| Field | Type | Description |
| --- | --- | --- |
| `userId` | string |  |
| `username` | string |  |
| `fullName` | string |  |
| `email` | string |  |
| `phoneNumber` | string |  |
| `role` | string |  |
| `employeeCode` | string |  |
| `token` | string |  |
| `requiresTwoFactor` | boolean |  |
| `twoFactorToken` | string |  |
| `destination` | string |  |

## Profile, vehicles and account

| Method | Route | Access | Summary |
| --- | --- | --- | --- |
| GET | [`/api/users/profile/deletion-request`](#get-apiusersprofiledeletion-request) | User | The signed-in customer's pending deletion request, or null. |
| POST | [`/api/users/profile/deletion-request`](#post-apiusersprofiledeletion-request) | User | Asks the Admins to delete the signed-in customer's account (one pending request at a time). |
| DELETE | [`/api/users/profile/deletion-request`](#delete-apiusersprofiledeletion-request) | User | Withdraws the signed-in customer's pending deletion request. |
| GET | [`/api/users/profile`](#get-apiusersprofile) | any signed-in user | The signed-in user's profile. |
| PUT | [`/api/users/profile`](#put-apiusersprofile) | any signed-in user | Updates the signed-in user's profile. |
| GET | [`/api/users/profile/check-unique`](#get-apiusersprofilecheck-unique) | any signed-in user | Checks whether a phone number or citizen ID is already used by another account. |
| POST | [`/api/users/profile/avatar`](#post-apiusersprofileavatar) | any signed-in user | Uploads a new profile picture for the signed-in user. |
| GET | [`/api/users/avatars/{avatarId}`](#get-apiusersavatarsavatarid) | Public | Serves a profile photo. Public because an image tag cannot send the sign-in token; the id is a random GUID that changes on every upload, so the response never changes and can be cached for a long time. |
| GET | [`/api/users/profile/vehicles`](#get-apiusersprofilevehicles) | any signed-in user | The signed-in user's vehicles. |
| GET | [`/api/users/profile/vehicles/check-plate`](#get-apiusersprofilevehiclescheck-plate) | any signed-in user | Checks whether a plate can be added (not already registered by another account). |
| POST | [`/api/users/profile/vehicles`](#post-apiusersprofilevehicles) | any signed-in user | Adds a vehicle to the signed-in user's account. |
| PUT | [`/api/users/profile/vehicles/{vehicleId}`](#put-apiusersprofilevehiclesvehicleid) | any signed-in user | Updates one of the signed-in user's vehicles. |
| DELETE | [`/api/users/profile/vehicles/{vehicleId}`](#delete-apiusersprofilevehiclesvehicleid) | any signed-in user | Removes one of the signed-in user's vehicles. |
| PATCH | [`/api/users/profile/vehicles/{vehicleId}/default`](#patch-apiusersprofilevehiclesvehicleiddefault) | any signed-in user | Makes a vehicle the default one for bookings. |
| GET | [`/api/users/profile/vehicle-types`](#get-apiusersprofilevehicle-types) | any signed-in user | Vehicle types a customer can register. |
| PUT | [`/api/users/profile/change-password`](#put-apiusersprofilechange-password) | any signed-in user | Changes the signed-in user's password (the current password is required). |
| GET | [`/api/users/profile/rejected-vehicles`](#get-apiusersprofilerejected-vehicles) | any signed-in user | Registrations Staff rejected in the last 30 days: the vehicle was removed from the fleet, and the note tells the customer why. An entry disappears once its plate is registered again. |
| GET | [`/api/users/profile/vehicles/{vehicleId}/documents`](#get-apiusersprofilevehiclesvehicleiddocuments) | any signed-in user | The vehicle's latest check (null when no papers were uploaded yet). |
| POST | [`/api/users/profile/vehicles/{vehicleId}/documents/{documentType}/{side}`](#post-apiusersprofilevehiclesvehicleiddocumentsdocumenttypeside) | any signed-in user | Uploads or replaces one photo: RegistrationCertificate/Front or CitizenId/Front. |
| POST | [`/api/users/profile/vehicles/{vehicleId}/documents/submit`](#post-apiusersprofilevehiclesvehicleiddocumentssubmit) | any signed-in user | Submits the uploaded papers to the Staff review queue; the decision is pushed over SignalR. |
| GET | [`/api/users/profile/vehicles/{vehicleId}/documents/files/{documentId}`](#get-apiusersprofilevehiclesvehicleiddocumentsfilesdocumentid) | any signed-in user | One of the owner's own uploaded files, for previews. |

### GET /api/users/profile/deletion-request

The signed-in customer's pending deletion request, or null.

**Access:** User

**Returns:** `ApiResult<AccountDeletionRequestModel>` → `result` is [AccountDeletionRequestModel](#model-accountdeletionrequestmodel)

A customer's account deletion request.

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer (int64) |  |
| `reason` | string |  |
| `status` | string |  |
| `requestedAt` | string (date-time, UTC) |  |
| `closedAt` | string (date-time, UTC), nullable |  |

### POST /api/users/profile/deletion-request

Asks the Admins to delete the signed-in customer's account (one pending request at a time).

**Access:** User

**Body** (`application/json`): `CreateAccountDeletionRequestModel`

Body of POST /api/users/profile/deletion-request.

| Field | Type | Description |
| --- | --- | --- |
| `reason` | string | Optional reason, at most 500 characters. |

**Returns:** `ApiResult<AccountDeletionRequestModel>` → `result` is [AccountDeletionRequestModel](#model-accountdeletionrequestmodel)

A customer's account deletion request.

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer (int64) |  |
| `reason` | string |  |
| `status` | string |  |
| `requestedAt` | string (date-time, UTC) |  |
| `closedAt` | string (date-time, UTC), nullable |  |

### DELETE /api/users/profile/deletion-request

Withdraws the signed-in customer's pending deletion request.

**Access:** User

**Returns:** `ApiResult<object>` → `result` is object

### GET /api/users/profile

The signed-in user's profile.

**Access:** any signed-in user

**Returns:** `ApiResult<UserProfileResponseModel>` → `result` is [UserProfileResponseModel](#model-userprofileresponsemodel)

| Field | Type | Description |
| --- | --- | --- |
| `userId` | string |  |
| `fullName` | string |  |
| `phoneNumber` | string |  |
| `email` | string |  |
| `avatarUrl` | string |  |
| `citizenId` | string |  |
| `isActive` | boolean |  |
| `status` | string |  |
| `hasPassword` | boolean |  |
| `role` | string |  |
| `employeeCode` | string |  |
| `createdAt` | string (date-time, UTC), nullable |  |
| `updatedAt` | string (date-time, UTC), nullable |  |
| `vehicles` | array of [VehicleResponseModel](#model-vehicleresponsemodel) |  |

### PUT /api/users/profile

Updates the signed-in user's profile.

**Access:** any signed-in user

**Body** (`application/json`): `UpdateUserProfileModel`

| Field | Type | Description |
| --- | --- | --- |
| `fullName` | string |  |
| `email` | string |  |
| `phoneNumber` | string |  |
| `avatarUrl` | string |  |
| `citizenId` | string | Citizen ID (CCCD); accounts created with Google add it here. Left unchanged when empty. |

**Returns:** `ApiResult<UserProfileResponseModel>` → `result` is [UserProfileResponseModel](#model-userprofileresponsemodel)

| Field | Type | Description |
| --- | --- | --- |
| `userId` | string |  |
| `fullName` | string |  |
| `phoneNumber` | string |  |
| `email` | string |  |
| `avatarUrl` | string |  |
| `citizenId` | string |  |
| `isActive` | boolean |  |
| `status` | string |  |
| `hasPassword` | boolean |  |
| `role` | string |  |
| `employeeCode` | string |  |
| `createdAt` | string (date-time, UTC), nullable |  |
| `updatedAt` | string (date-time, UTC), nullable |  |
| `vehicles` | array of [VehicleResponseModel](#model-vehicleresponsemodel) |  |

### GET /api/users/profile/check-unique

Checks whether a phone number or citizen ID is already used by another account.

**Access:** any signed-in user

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `phone` | query | string | no |  |
| `citizenId` | query | string | no |  |

**Returns:** `ApiResult<ProfileFieldAvailabilityModel>` → `result` is [ProfileFieldAvailabilityModel](#model-profilefieldavailabilitymodel)

| Field | Type | Description |
| --- | --- | --- |
| `isPhoneAvailable` | boolean |  |
| `phoneReason` | string, nullable |  |
| `isCitizenIdAvailable` | boolean |  |
| `citizenIdReason` | string, nullable |  |

### POST /api/users/profile/avatar

Uploads a new profile picture for the signed-in user.

**Access:** any signed-in user

**Body** (`multipart/form-data`):

| Field | Type | Required |
| --- | --- | --- |
| `file` | file | no |

**Returns:** `ApiResult<UserProfileResponseModel>` → `result` is [UserProfileResponseModel](#model-userprofileresponsemodel)

| Field | Type | Description |
| --- | --- | --- |
| `userId` | string |  |
| `fullName` | string |  |
| `phoneNumber` | string |  |
| `email` | string |  |
| `avatarUrl` | string |  |
| `citizenId` | string |  |
| `isActive` | boolean |  |
| `status` | string |  |
| `hasPassword` | boolean |  |
| `role` | string |  |
| `employeeCode` | string |  |
| `createdAt` | string (date-time, UTC), nullable |  |
| `updatedAt` | string (date-time, UTC), nullable |  |
| `vehicles` | array of [VehicleResponseModel](#model-vehicleresponsemodel) |  |

### GET /api/users/avatars/{avatarId}

Serves a profile photo. Public because an image tag cannot send the sign-in token; the id is a random GUID that changes on every upload, so the response never changes and can be cached for a long time.

**Access:** Public

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `avatarId` | path | string (uuid) | yes |  |

**Returns:** the file content (image or PDF) with its media type, not the JSON envelope.

### GET /api/users/profile/vehicles

The signed-in user's vehicles.

**Access:** any signed-in user

**Returns:** `ApiResult<List<VehicleResponseModel>>` → `result` is array of [VehicleResponseModel](#model-vehicleresponsemodel)

| Field | Type | Description |
| --- | --- | --- |
| `vehicleId` | string (uuid) |  |
| `licensePlate` | string |  |
| `vehicleTypeId` | integer |  |
| `vehicleType` | string |  |
| `brand` | string |  |
| `model` | string |  |
| `color` | string |  |
| `citizenId` | string | Citizen ID (CCCD) of the registered owner. |
| `isDefault` | boolean |  |
| `isActive` | boolean |  |
| `verificationStatus` | string | Registration status from the latest paper check: null (no papers submitted yet), Draft, NeedsReview (waiting for Staff), Approved or Rejected. Only an approved vehicle can be booked. |
| `verificationNote` | string | Staff note on the latest decision (the reason when rejected). |
| `createdAt` | string (date-time, UTC) |  |
| `updatedAt` | string (date-time, UTC), nullable |  |

### GET /api/users/profile/vehicles/check-plate

Checks whether a plate can be added (not already registered by another account).

**Access:** any signed-in user

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `plate` | query | string | no |  |
| `excludeVehicleId` | query | string (uuid) | no |  |

**Returns:** `ApiResult<PlateAvailabilityResponseModel>` → `result` is [PlateAvailabilityResponseModel](#model-plateavailabilityresponsemodel)

| Field | Type | Description |
| --- | --- | --- |
| `licensePlate` | string |  |
| `isAvailable` | boolean |  |
| `reason` | string, nullable |  |

### POST /api/users/profile/vehicles

Adds a vehicle to the signed-in user's account.

**Access:** any signed-in user

**Body** (`application/json`): `CreateVehicleModel`

| Field | Type | Description |
| --- | --- | --- |
| `licensePlate` | string |  |
| `vehicleTypeId` | integer |  |
| `brand` | string |  |
| `model` | string |  |
| `color` | string |  |
| `citizenId` | string | Citizen ID (CCCD) of the registered owner on the vehicle papers; defaults to the account's own. |
| `isDefault` | boolean |  |

**Returns:** `ApiResult<VehicleResponseModel>` → `result` is [VehicleResponseModel](#model-vehicleresponsemodel)

| Field | Type | Description |
| --- | --- | --- |
| `vehicleId` | string (uuid) |  |
| `licensePlate` | string |  |
| `vehicleTypeId` | integer |  |
| `vehicleType` | string |  |
| `brand` | string |  |
| `model` | string |  |
| `color` | string |  |
| `citizenId` | string | Citizen ID (CCCD) of the registered owner. |
| `isDefault` | boolean |  |
| `isActive` | boolean |  |
| `verificationStatus` | string | Registration status from the latest paper check: null (no papers submitted yet), Draft, NeedsReview (waiting for Staff), Approved or Rejected. Only an approved vehicle can be booked. |
| `verificationNote` | string | Staff note on the latest decision (the reason when rejected). |
| `createdAt` | string (date-time, UTC) |  |
| `updatedAt` | string (date-time, UTC), nullable |  |

### PUT /api/users/profile/vehicles/{vehicleId}

Updates one of the signed-in user's vehicles.

**Access:** any signed-in user

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `vehicleId` | path | string (uuid) | yes |  |

**Body** (`application/json`): `UpdateVehicleModel`

| Field | Type | Description |
| --- | --- | --- |
| `licensePlate` | string |  |
| `vehicleTypeId` | integer |  |
| `brand` | string |  |
| `model` | string |  |
| `color` | string |  |
| `citizenId` | string | Citizen ID (CCCD) of the registered owner; left unchanged when empty. |
| `isDefault` | boolean |  |
| `isActive` | boolean |  |

**Returns:** `ApiResult<VehicleResponseModel>` → `result` is [VehicleResponseModel](#model-vehicleresponsemodel)

| Field | Type | Description |
| --- | --- | --- |
| `vehicleId` | string (uuid) |  |
| `licensePlate` | string |  |
| `vehicleTypeId` | integer |  |
| `vehicleType` | string |  |
| `brand` | string |  |
| `model` | string |  |
| `color` | string |  |
| `citizenId` | string | Citizen ID (CCCD) of the registered owner. |
| `isDefault` | boolean |  |
| `isActive` | boolean |  |
| `verificationStatus` | string | Registration status from the latest paper check: null (no papers submitted yet), Draft, NeedsReview (waiting for Staff), Approved or Rejected. Only an approved vehicle can be booked. |
| `verificationNote` | string | Staff note on the latest decision (the reason when rejected). |
| `createdAt` | string (date-time, UTC) |  |
| `updatedAt` | string (date-time, UTC), nullable |  |

### DELETE /api/users/profile/vehicles/{vehicleId}

Removes one of the signed-in user's vehicles.

**Access:** any signed-in user

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `vehicleId` | path | string (uuid) | yes |  |

**Returns:** `ApiResult<bool>` → `result` is boolean

### PATCH /api/users/profile/vehicles/{vehicleId}/default

Makes a vehicle the default one for bookings.

**Access:** any signed-in user

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `vehicleId` | path | string (uuid) | yes |  |

**Returns:** `ApiResult<VehicleResponseModel>` → `result` is [VehicleResponseModel](#model-vehicleresponsemodel)

| Field | Type | Description |
| --- | --- | --- |
| `vehicleId` | string (uuid) |  |
| `licensePlate` | string |  |
| `vehicleTypeId` | integer |  |
| `vehicleType` | string |  |
| `brand` | string |  |
| `model` | string |  |
| `color` | string |  |
| `citizenId` | string | Citizen ID (CCCD) of the registered owner. |
| `isDefault` | boolean |  |
| `isActive` | boolean |  |
| `verificationStatus` | string | Registration status from the latest paper check: null (no papers submitted yet), Draft, NeedsReview (waiting for Staff), Approved or Rejected. Only an approved vehicle can be booked. |
| `verificationNote` | string | Staff note on the latest decision (the reason when rejected). |
| `createdAt` | string (date-time, UTC) |  |
| `updatedAt` | string (date-time, UTC), nullable |  |

### GET /api/users/profile/vehicle-types

Vehicle types a customer can register.

**Access:** any signed-in user

**Returns:** `ApiResult<List<VehicleTypeResponseModel>>` → `result` is array of [VehicleTypeResponseModel](#model-vehicletyperesponsemodel)

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer |  |
| `code` | string |  |
| `name` | string |  |
| `description` | string |  |
| `sortOrder` | integer |  |

### PUT /api/users/profile/change-password

Changes the signed-in user's password (the current password is required).

**Access:** any signed-in user

**Body** (`application/json`): `ChangePasswordModel`

| Field | Type | Description |
| --- | --- | --- |
| `currentPassword` | string |  |
| `newPassword` | string |  |
| `confirmPassword` | string |  |

**Returns:** `ApiResult<bool>` → `result` is boolean

### GET /api/users/profile/rejected-vehicles

Registrations Staff rejected in the last 30 days: the vehicle was removed from the fleet, and the note tells the customer why. An entry disappears once its plate is registered again.

**Access:** any signed-in user

**Returns:** `ApiResult<List<RejectedVehicleModel>>` → `result` is array of [RejectedVehicleModel](#model-rejectedvehiclemodel)

A registration Staff rejected: the vehicle left the customer's fleet; the note says why.

| Field | Type | Description |
| --- | --- | --- |
| `verificationId` | string (uuid) |  |
| `vehicleId` | string (uuid) |  |
| `licensePlate` | string |  |
| `brand` | string |  |
| `model` | string |  |
| `reviewNote` | string | Staff's reason for the customer. |
| `decidedAt` | string (date-time, UTC), nullable |  |

### GET /api/users/profile/vehicles/{vehicleId}/documents

The vehicle's latest check (null when no papers were uploaded yet).

**Access:** any signed-in user

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `vehicleId` | path | string (uuid) | yes |  |

**Returns:** `ApiResult<VehicleVerificationModel>` → `result` is [VehicleVerificationModel](#model-vehicleverificationmodel)

A vehicle paper check as the uploader (and Staff) see it.

| Field | Type | Description |
| --- | --- | --- |
| `verificationId` | string (uuid) |  |
| `vehicleId` | string (uuid) |  |
| `licensePlate` | string |  |
| `status` | string | Draft, NeedsReview, Approved or Rejected (legacy checks may still show Pending, Processing or AutoVerified). |
| `statusReason` | string |  |
| `documents` | array of [VehicleDocumentFileModel](#model-vehicledocumentfilemodel) |  |
| `missingDocuments` | array of string | "CitizenId/Front"-style entries still needed before the check can be submitted. |
| `createdAt` | string (date-time, UTC) |  |
| `submittedAt` | string (date-time, UTC), nullable |  |
| `decidedAt` | string (date-time, UTC), nullable |  |
| `reviewNote` | string |  |
| `filesDeleteAt` | string (date-time, UTC), nullable | When the photos will be (or were) deleted under the photo retention rule. |
| `filesDeletedAt` | string (date-time, UTC), nullable |  |

### POST /api/users/profile/vehicles/{vehicleId}/documents/{documentType}/{side}

Uploads or replaces one photo: RegistrationCertificate/Front or CitizenId/Front.

**Access:** any signed-in user

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `vehicleId` | path | string (uuid) | yes |  |
| `documentType` | path | string | yes |  |
| `side` | path | string | yes |  |

**Body** (`multipart/form-data`):

| Field | Type | Required |
| --- | --- | --- |
| `file` | file | no |

**Returns:** `ApiResult<VehicleVerificationModel>` → `result` is [VehicleVerificationModel](#model-vehicleverificationmodel)

A vehicle paper check as the uploader (and Staff) see it.

| Field | Type | Description |
| --- | --- | --- |
| `verificationId` | string (uuid) |  |
| `vehicleId` | string (uuid) |  |
| `licensePlate` | string |  |
| `status` | string | Draft, NeedsReview, Approved or Rejected (legacy checks may still show Pending, Processing or AutoVerified). |
| `statusReason` | string |  |
| `documents` | array of [VehicleDocumentFileModel](#model-vehicledocumentfilemodel) |  |
| `missingDocuments` | array of string | "CitizenId/Front"-style entries still needed before the check can be submitted. |
| `createdAt` | string (date-time, UTC) |  |
| `submittedAt` | string (date-time, UTC), nullable |  |
| `decidedAt` | string (date-time, UTC), nullable |  |
| `reviewNote` | string |  |
| `filesDeleteAt` | string (date-time, UTC), nullable | When the photos will be (or were) deleted under the photo retention rule. |
| `filesDeletedAt` | string (date-time, UTC), nullable |  |

### POST /api/users/profile/vehicles/{vehicleId}/documents/submit

Submits the uploaded papers to the Staff review queue; the decision is pushed over SignalR.

**Access:** any signed-in user

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `vehicleId` | path | string (uuid) | yes |  |

**Returns:** `ApiResult<VehicleVerificationModel>` → `result` is [VehicleVerificationModel](#model-vehicleverificationmodel)

A vehicle paper check as the uploader (and Staff) see it.

| Field | Type | Description |
| --- | --- | --- |
| `verificationId` | string (uuid) |  |
| `vehicleId` | string (uuid) |  |
| `licensePlate` | string |  |
| `status` | string | Draft, NeedsReview, Approved or Rejected (legacy checks may still show Pending, Processing or AutoVerified). |
| `statusReason` | string |  |
| `documents` | array of [VehicleDocumentFileModel](#model-vehicledocumentfilemodel) |  |
| `missingDocuments` | array of string | "CitizenId/Front"-style entries still needed before the check can be submitted. |
| `createdAt` | string (date-time, UTC) |  |
| `submittedAt` | string (date-time, UTC), nullable |  |
| `decidedAt` | string (date-time, UTC), nullable |  |
| `reviewNote` | string |  |
| `filesDeleteAt` | string (date-time, UTC), nullable | When the photos will be (or were) deleted under the photo retention rule. |
| `filesDeletedAt` | string (date-time, UTC), nullable |  |

### GET /api/users/profile/vehicles/{vehicleId}/documents/files/{documentId}

One of the owner's own uploaded files, for previews.

**Access:** any signed-in user

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `vehicleId` | path | string (uuid) | yes |  |
| `documentId` | path | string (uuid) | yes |  |

**Returns:** the file content (image or PDF) with its media type, not the JSON envelope.

## Public lots, layout and assistant

| Method | Route | Access | Summary |
| --- | --- | --- | --- |
| GET | [`/api/public/assistant/status`](#get-apipublicassistantstatus) | Public | Whether to show the chat widget, and whether a model or the plain help search answers. |
| POST | [`/api/public/assistant/chat`](#post-apipublicassistantchat) | Public | Answers the last message of the conversation as Server-Sent Events: `sources` (help sections used), then `delta` pieces of text, then `done` or `error`. |
| GET | [`/api/lot-templates`](#get-apilot-templates) | Public | The ready-made parking buildings (3D models) an Admin picks from when registering a lot. |
| GET | [`/api/public/lots/{lotId}/layout`](#get-apipubliclotslotidlayout) | Public | Published 3D layout: floors, zones and slot cells. Changes only with the version, so cache it. |
| GET | [`/api/public/lots/{lotId}/layout/status`](#get-apipubliclotslotidlayoutstatus) | Public | Live slot statuses and free spaces per zone, to colour the 3D model. |
| GET | [`/api/public/lots/{lotId}/layout/2d`](#get-apipubliclotslotidlayout2d) | Public | 2D fallback when WebGL 2 is missing or slow; detail = slots (default) or zones. |
| GET | [`/api/public/lots`](#get-apipubliclots) | Public | Open lots for guests and customers (name, address, location and free spaces), no sign-in needed. |
| GET | [`/api/public/lots/{id}/prices`](#get-apipubliclotsidprices) | Public | Public prices of a lot, one per vehicle type: what the gates charge now (the lot's Active pricing rule, or the system default). Rate limited like the other public lot data. |

### GET /api/public/assistant/status

Whether to show the chat widget, and whether a model or the plain help search answers.

**Access:** Public

**Returns:** `ApiResult<AssistantStatusModel>` → `result` is [AssistantStatusModel](#model-assistantstatusmodel)

Whether the chat widget should be shown and how it answers right now.

| Field | Type | Description |
| --- | --- | --- |
| `enabled` | boolean |  |
| `mode` | string | "Model" when a language model writes the answers, "SearchOnly" when the help sections are returned as they are. |
| `sections` | integer | Number of help sections loaded. |
| `semanticSearch` | boolean | True when sections are searched by meaning (embeddings), false when by keywords. |

### POST /api/public/assistant/chat

Answers the last message of the conversation as Server-Sent Events: `sources` (help sections used), then `delta` pieces of text, then `done` or `error`.

**Access:** Public · rate limited (`AssistantChatRateLimit`)

**Body** (`application/json`): `AssistantChatRequest`

The conversation so far; the last message is the customer's new question.

| Field | Type | Description |
| --- | --- | --- |
| `messages` | array of [AssistantChatMessage](#model-assistantchatmessage) |  |

**Returns:** a `text/event-stream` (Server-Sent Events) stream of the answer, not the JSON envelope.

### GET /api/lot-templates

The ready-made parking buildings (3D models) an Admin picks from when registering a lot.

**Access:** Public · rate limited (`PublicLayoutRateLimit`)

**Returns:** `ApiResult<IReadOnlyList<LotTemplateResponseModel>>` → `result` is array of [LotTemplateResponseModel](#model-lottemplateresponsemodel)

A ready-made parking building the Admin picks when registering a lot (GET /api/lot-templates).

| Field | Type | Description |
| --- | --- | --- |
| `id` | string | L3S20, L3S50 or L4S30; the same ids the frontend 3D renderer knows. |
| `name` | string |  |
| `summary` | string |  |
| `slotsPerFloor` | integer |  |
| `penaltySlotsPerFloor` | integer | Penalty bays on every level, for towed vehicles; not part of the slot counts below. |
| `carSlots` | integer |  |
| `motorbikeSlots` | integer |  |
| `totalSlots` | integer |  |
| `floors` | array of [LayoutFloorModel](#model-layoutfloormodel) |  |

### GET /api/public/lots/{lotId}/layout

Published 3D layout: floors, zones and slot cells. Changes only with the version, so cache it.

**Access:** Public · rate limited (`PublicLayoutRateLimit`)

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `lotId` | path | integer (int32) | yes |  |

**Returns:** `ApiResult<LayoutResponseModel>` → `result` is [LayoutResponseModel](#model-layoutresponsemodel)

| Field | Type | Description |
| --- | --- | --- |
| `parkingLotId` | integer |  |
| `parkingLotName` | string |  |
| `lotStatus` | string | Lot lifecycle status, so clients can show "Temporarily closed". |
| `version` | integer | Changes when the layout is regenerated; clients cache the layout by it. |
| `templateId` | string | The ready-made model (L3S20, L3S50, L4S30) the 3D renderer draws. |
| `publishedAt` | string (date-time, UTC), nullable |  |
| `updatedAt` | string (date-time, UTC) |  |
| `floors` | array of [LayoutFloorModel](#model-layoutfloormodel) |  |
| `zones` | array of [LayoutZoneModel](#model-layoutzonemodel) |  |
| `slots` | array of [LayoutSlotModel](#model-layoutslotmodel) |  |

### GET /api/public/lots/{lotId}/layout/status

Live slot statuses and free spaces per zone, to colour the 3D model.

**Access:** Public · rate limited (`PublicLayoutRateLimit`)

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `lotId` | path | integer (int32) | yes |  |

**Returns:** `ApiResult<LayoutStatusResponseModel>` → `result` is [LayoutStatusResponseModel](#model-layoutstatusresponsemodel)

| Field | Type | Description |
| --- | --- | --- |
| `parkingLotId` | integer |  |
| `version` | integer | Version of the published layout these statuses belong to. |
| `generatedAt` | string (date-time, UTC) |  |
| `slots` | array of [SlotStatusModel](#model-slotstatusmodel) |  |
| `zones` | array of [ZoneAvailabilityModel](#model-zoneavailabilitymodel) |  |

### GET /api/public/lots/{lotId}/layout/2d

2D fallback when WebGL 2 is missing or slow; detail = slots (default) or zones.

**Access:** Public · rate limited (`PublicLayoutRateLimit`)

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `lotId` | path | integer (int32) | yes |  |
| `detail` | query | string | no |  |

**Returns:** `ApiResult<Layout2DResponseModel>` → `result` is [Layout2DResponseModel](#model-layout2dresponsemodel)

| Field | Type | Description |
| --- | --- | --- |
| `parkingLotId` | integer |  |
| `parkingLotName` | string |  |
| `lotStatus` | string |  |
| `version` | integer |  |
| `detail` | string | slots or zones. |
| `floors` | array of [Layout2DFloorModel](#model-layout2dfloormodel) |  |
| `zoneCounters` | array of [ZoneAvailabilityModel](#model-zoneavailabilitymodel) | Free and total spaces of each active zone, from its live counter (walk-ins have no bay of their own). |

### GET /api/public/lots

Open lots for guests and customers (name, address, location and free spaces), no sign-in needed.

**Access:** Public · rate limited (`PublicLayoutRateLimit`)

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `searchTerm` | query | string | no |  |

**Returns:** `ApiResult<IEnumerable<PublicParkingLotResponseModel>>` → `result` is array of [PublicParkingLotResponseModel](#model-publicparkinglotresponsemodel)

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer |  |
| `code` | string |  |
| `name` | string |  |
| `address` | string |  |
| `city` | string |  |
| `district` | string |  |
| `latitude` | number, nullable | Map position of the lot; null until an Admin sets it (clients then locate the lot by address). |
| `longitude` | number, nullable |  |
| `openTime` | string (time, HH:mm:ss), nullable |  |
| `closeTime` | string (time, HH:mm:ss), nullable |  |
| `is24Hours` | boolean |  |
| `capacity` | integer |  |
| `layoutTemplate` | string |  |
| `imageUrl` | string |  |
| `description` | string |  |
| `phone` | string |  |
| `status` | string | Active, or Maintenance (also when the lot has no Manager and Staff on duty yet). |
| `isBookable` | boolean | False while the lot is under maintenance: it can be viewed but not booked. |
| `maintenanceNotice` | string | Why the lot cannot be booked, in plain words; null when it can. |
| `totalBays` | integer | Bays in the lot's active zones: the zone counters, or the active slots of zones without one. |
| `freeBays` | integer | Bays free right now, from the same zone counters (live). |
| `baysByVehicle` | array of [PublicLotBaysModel](#model-publiclotbaysmodel) | Free and total bays per vehicle family (CAR, MOTORBIKE). Counts only, never plates. |

### GET /api/public/lots/{id}/prices

Public prices of a lot, one per vehicle type: what the gates charge now (the lot's Active pricing rule, or the system default). Rate limited like the other public lot data.

**Access:** Public · rate limited (`PublicLayoutRateLimit`)

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `id` | path | integer (int32) | yes |  |

**Returns:** `ApiResult<IReadOnlyList<PublicLotPriceModel>>` → `result` is array of [PublicLotPriceModel](#model-publiclotpricemodel)

Public price of one vehicle type at a lot (what the gates charge now), for customers.

| Field | Type | Description |
| --- | --- | --- |
| `vehicleTypeId` | integer |  |
| `vehicleTypeCode` | string |  |
| `vehicleTypeName` | string |  |
| `chargeModel` | string | "Block" (same price all day), "DayNight" (block price by the hour it starts) or "PerEntry" (one fee per calendar day). |
| `entryFee` | number | "PerEntry": the fee per calendar day. Other models: added once on top of the blocks. |
| `graceMinutes` | integer |  |
| `firstBlockMinutes` | integer, nullable |  |
| `firstBlockPrice` | number, nullable |  |
| `blockMinutes` | integer |  |
| `blockPrice` | number |  |
| `dayStartTime` | string (time, HH:mm:ss), nullable |  |
| `nightStartTime` | string (time, HH:mm:ss), nullable |  |
| `dayPrice` | number, nullable |  |
| `nightPrice` | number, nullable |  |
| `maxDailyFee` | number, nullable |  |

## Reservations

| Method | Route | Access | Summary |
| --- | --- | --- | --- |
| POST | [`/api/reservations`](#post-apireservations) | User | Books a bay for a date and time (never in the past): "Scheduled" with a departure time, or "PayAsYouGo" with an open departure. Overlapping bookings of the bay answer 409; the deposit deadline starts. |
| GET | [`/api/reservations/forecast`](#get-apireservationsforecast) | User | Expected state of every bay of a lot during the window the customer is about to book, for the 3D model: free, freeing up (the vehicle in it now is expected to leave in time), booked, occupied, out of service or penalty. departureTime is left out for pay-as-you-go. |
| GET | [`/api/reservations/mine`](#get-apireservationsmine) | User | The customer's reservations, newest first; activeOnly=true hides finished and cancelled ones. |
| GET | [`/api/reservations/upcoming`](#get-apireservationsupcoming) | User | The next booking that has not started yet (dashboard card); null when there is none. |
| GET | [`/api/reservations/{id}`](#get-apireservationsid) | User | One reservation of the signed-in customer. |
| PUT | [`/api/reservations/{id}`](#put-apireservationsid) | User | Change the arrival, the departure / booking mode and/or the bay before the change deadline. |
| POST | [`/api/reservations/{id}/cancel`](#post-apireservationsidcancel) | User | Cancel; the deposit is refunded in full when cancelled before the change deadline, otherwise kept. |
| GET | [`/api/reservations/{id}/qr`](#get-apireservationsidqr) | User | Signed QR to check in during the arrival window. |
| POST | [`/api/reservations/{id}/payments`](#post-apireservationsidpayments) | User | Pay the deposit with VNPay or MoMo; redirect the browser to the returned payUrl. |

### POST /api/reservations

Books a bay for a date and time (never in the past): "Scheduled" with a departure time, or "PayAsYouGo" with an open departure. Overlapping bookings of the bay answer 409; the deposit deadline starts.

**Access:** User

**Body** (`application/json`): `CreateReservationModel`

Book a slot picked on the 3D model.

| Field | Type | Description |
| --- | --- | --- |
| `parkingLotId` | integer |  |
| `slotId` | integer |  |
| `vehicleId` | string (uuid) |  |
| `arrivalTime` | string (date-time) | Expected arrival: in the future and at most `MaxLeadDays` days ahead. An offset is honoured; without one UTC is assumed. |
| `bookingMode` | string | "Scheduled" (with `DepartureTime`) or "PayAsYouGo" (default: leave whenever). |
| `departureTime` | string (date-time), nullable | Planned departure of a Scheduled booking; ignored for pay-as-you-go. |
| `payDeposit` | boolean | True (default): pay a deposit within the deadline; the slot is then held 30 minutes after arrival. False: no deposit, the booking is confirmed at once and the slot is held only 15 minutes after arrival. |

**Returns:** `ApiResult<ReservationResponseModel>` → `result` is [ReservationResponseModel](#model-reservationresponsemodel)

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer (int64) |  |
| `code` | string |  |
| `status` | string |  |
| `parkingLotId` | integer |  |
| `parkingLotName` | string |  |
| `parkingLotAddress` | string |  |
| `parkingLotDistrict` | string |  |
| `zoneId` | integer, nullable |  |
| `zoneName` | string |  |
| `slotId` | integer, nullable |  |
| `slotCode` | string |  |
| `vehicleId` | string (uuid) |  |
| `plateNumber` | string |  |
| `vehicleLabel` | string | Brand and model of the booked vehicle, e.g. "Toyota Camry". |
| `arrivalTime` | string (date-time, UTC) |  |
| `bookingMode` | string | "Scheduled" or "PayAsYouGo". |
| `departureTime` | string (date-time, UTC), nullable | Planned departure of a Scheduled booking (null for pay-as-you-go). |
| `isSlotHeld` | boolean | The bay is marked Reserved for this booking now (it is locked shortly before arrival). |
| `checkInFrom` | string (date-time, UTC) | Check-in window. |
| `checkInUntil` | string (date-time, UTC) |  |
| `depositAmount` | number |  |
| `hasDeposit` | boolean | False for a booking made without a deposit (shorter hold, nothing to pay or refund). |
| `holdMinutes` | integer | Minutes the slot is held after the arrival time: 30 with a deposit, 15 without. |
| `holdSeconds` | integer | The same hold in seconds (a simulated hold can be shorter than a minute). |
| `depositDueAt` | string (date-time, UTC), nullable | Pay the deposit before this or the reservation expires. |
| `refundAmount` | number |  |
| `cancelReason` | string |  |
| `cancelledBy` | string |  |
| `createdAt` | string (date-time, UTC) |  |
| `confirmedAt` | string (date-time, UTC), nullable |  |
| `canChange` | boolean | The arrival time / slot can still be changed. |
| `canCancel` | boolean |  |
| `refundIfCancelledNow` | number | What a cancellation now would refund. |
| `pendingPayment` | [PaymentResponseModel](#model-paymentresponsemodel) | The open deposit payment, if one was started. |

### GET /api/reservations/forecast

Expected state of every bay of a lot during the window the customer is about to book, for the 3D model: free, freeing up (the vehicle in it now is expected to leave in time), booked, occupied, out of service or penalty. departureTime is left out for pay-as-you-go.

**Access:** User

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `lotId` | query | integer (int32) | no |  |
| `arrivalTime` | query | string (date-time) | no |  |
| `departureTime` | query | string (date-time) | no |  |

**Returns:** `ApiResult<IReadOnlyList<BayForecastModel>>` → `result` is array of [BayForecastModel](#model-bayforecastmodel)

What a bay of the lot is expected to be during the window a customer is about to book (team rule of 2026-11-17): the 3D model draws these instead of the live status, so a bay booked until 15:00 shows as bookable from 15:30.

| Field | Type | Description |
| --- | --- | --- |
| `slotId` | integer |  |
| `state` | string | Free, FreeingUp, Booked, Occupied, OutOfService or Penalty (see BayForecastState). |
| `bookable` | boolean | True when the window can be booked in this bay. |
| `freeFrom` | string (date-time, UTC), nullable | FreeingUp: when the vehicle in the bay now is expected to be gone (UTC). |
| `parkedThen` | boolean | A vehicle parked in the bay now is still expected there at the arrival time, or is past its planned exit and still there (overdue), so the map keeps drawing that vehicle. A bay Booked for that time only by a booking whose vehicle has not checked in yet is false: the map draws no car there. |

### GET /api/reservations/mine

The customer's reservations, newest first; activeOnly=true hides finished and cancelled ones.

**Access:** User

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `activeOnly` | query | boolean | no |  |

**Returns:** `ApiResult<IReadOnlyList<ReservationResponseModel>>` → `result` is array of [ReservationResponseModel](#model-reservationresponsemodel)

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer (int64) |  |
| `code` | string |  |
| `status` | string |  |
| `parkingLotId` | integer |  |
| `parkingLotName` | string |  |
| `parkingLotAddress` | string |  |
| `parkingLotDistrict` | string |  |
| `zoneId` | integer, nullable |  |
| `zoneName` | string |  |
| `slotId` | integer, nullable |  |
| `slotCode` | string |  |
| `vehicleId` | string (uuid) |  |
| `plateNumber` | string |  |
| `vehicleLabel` | string | Brand and model of the booked vehicle, e.g. "Toyota Camry". |
| `arrivalTime` | string (date-time, UTC) |  |
| `bookingMode` | string | "Scheduled" or "PayAsYouGo". |
| `departureTime` | string (date-time, UTC), nullable | Planned departure of a Scheduled booking (null for pay-as-you-go). |
| `isSlotHeld` | boolean | The bay is marked Reserved for this booking now (it is locked shortly before arrival). |
| `checkInFrom` | string (date-time, UTC) | Check-in window. |
| `checkInUntil` | string (date-time, UTC) |  |
| `depositAmount` | number |  |
| `hasDeposit` | boolean | False for a booking made without a deposit (shorter hold, nothing to pay or refund). |
| `holdMinutes` | integer | Minutes the slot is held after the arrival time: 30 with a deposit, 15 without. |
| `holdSeconds` | integer | The same hold in seconds (a simulated hold can be shorter than a minute). |
| `depositDueAt` | string (date-time, UTC), nullable | Pay the deposit before this or the reservation expires. |
| `refundAmount` | number |  |
| `cancelReason` | string |  |
| `cancelledBy` | string |  |
| `createdAt` | string (date-time, UTC) |  |
| `confirmedAt` | string (date-time, UTC), nullable |  |
| `canChange` | boolean | The arrival time / slot can still be changed. |
| `canCancel` | boolean |  |
| `refundIfCancelledNow` | number | What a cancellation now would refund. |
| `pendingPayment` | [PaymentResponseModel](#model-paymentresponsemodel) | The open deposit payment, if one was started. |

### GET /api/reservations/upcoming

The next booking that has not started yet (dashboard card); null when there is none.

**Access:** User

**Returns:** `ApiResult<ReservationResponseModel>` → `result` is [ReservationResponseModel](#model-reservationresponsemodel)

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer (int64) |  |
| `code` | string |  |
| `status` | string |  |
| `parkingLotId` | integer |  |
| `parkingLotName` | string |  |
| `parkingLotAddress` | string |  |
| `parkingLotDistrict` | string |  |
| `zoneId` | integer, nullable |  |
| `zoneName` | string |  |
| `slotId` | integer, nullable |  |
| `slotCode` | string |  |
| `vehicleId` | string (uuid) |  |
| `plateNumber` | string |  |
| `vehicleLabel` | string | Brand and model of the booked vehicle, e.g. "Toyota Camry". |
| `arrivalTime` | string (date-time, UTC) |  |
| `bookingMode` | string | "Scheduled" or "PayAsYouGo". |
| `departureTime` | string (date-time, UTC), nullable | Planned departure of a Scheduled booking (null for pay-as-you-go). |
| `isSlotHeld` | boolean | The bay is marked Reserved for this booking now (it is locked shortly before arrival). |
| `checkInFrom` | string (date-time, UTC) | Check-in window. |
| `checkInUntil` | string (date-time, UTC) |  |
| `depositAmount` | number |  |
| `hasDeposit` | boolean | False for a booking made without a deposit (shorter hold, nothing to pay or refund). |
| `holdMinutes` | integer | Minutes the slot is held after the arrival time: 30 with a deposit, 15 without. |
| `holdSeconds` | integer | The same hold in seconds (a simulated hold can be shorter than a minute). |
| `depositDueAt` | string (date-time, UTC), nullable | Pay the deposit before this or the reservation expires. |
| `refundAmount` | number |  |
| `cancelReason` | string |  |
| `cancelledBy` | string |  |
| `createdAt` | string (date-time, UTC) |  |
| `confirmedAt` | string (date-time, UTC), nullable |  |
| `canChange` | boolean | The arrival time / slot can still be changed. |
| `canCancel` | boolean |  |
| `refundIfCancelledNow` | number | What a cancellation now would refund. |
| `pendingPayment` | [PaymentResponseModel](#model-paymentresponsemodel) | The open deposit payment, if one was started. |

### GET /api/reservations/{id}

One reservation of the signed-in customer.

**Access:** User

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `id` | path | integer (int64) | yes |  |

**Returns:** `ApiResult<ReservationResponseModel>` → `result` is [ReservationResponseModel](#model-reservationresponsemodel)

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer (int64) |  |
| `code` | string |  |
| `status` | string |  |
| `parkingLotId` | integer |  |
| `parkingLotName` | string |  |
| `parkingLotAddress` | string |  |
| `parkingLotDistrict` | string |  |
| `zoneId` | integer, nullable |  |
| `zoneName` | string |  |
| `slotId` | integer, nullable |  |
| `slotCode` | string |  |
| `vehicleId` | string (uuid) |  |
| `plateNumber` | string |  |
| `vehicleLabel` | string | Brand and model of the booked vehicle, e.g. "Toyota Camry". |
| `arrivalTime` | string (date-time, UTC) |  |
| `bookingMode` | string | "Scheduled" or "PayAsYouGo". |
| `departureTime` | string (date-time, UTC), nullable | Planned departure of a Scheduled booking (null for pay-as-you-go). |
| `isSlotHeld` | boolean | The bay is marked Reserved for this booking now (it is locked shortly before arrival). |
| `checkInFrom` | string (date-time, UTC) | Check-in window. |
| `checkInUntil` | string (date-time, UTC) |  |
| `depositAmount` | number |  |
| `hasDeposit` | boolean | False for a booking made without a deposit (shorter hold, nothing to pay or refund). |
| `holdMinutes` | integer | Minutes the slot is held after the arrival time: 30 with a deposit, 15 without. |
| `holdSeconds` | integer | The same hold in seconds (a simulated hold can be shorter than a minute). |
| `depositDueAt` | string (date-time, UTC), nullable | Pay the deposit before this or the reservation expires. |
| `refundAmount` | number |  |
| `cancelReason` | string |  |
| `cancelledBy` | string |  |
| `createdAt` | string (date-time, UTC) |  |
| `confirmedAt` | string (date-time, UTC), nullable |  |
| `canChange` | boolean | The arrival time / slot can still be changed. |
| `canCancel` | boolean |  |
| `refundIfCancelledNow` | number | What a cancellation now would refund. |
| `pendingPayment` | [PaymentResponseModel](#model-paymentresponsemodel) | The open deposit payment, if one was started. |

### PUT /api/reservations/{id}

Change the arrival, the departure / booking mode and/or the bay before the change deadline.

**Access:** User

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `id` | path | integer (int64) | yes |  |

**Body** (`application/json`): `UpdateReservationModel`

Change the arrival time and/or the slot before the change deadline.

| Field | Type | Description |
| --- | --- | --- |
| `arrivalTime` | string (date-time), nullable |  |
| `bookingMode` | string | Switch between "Scheduled" and "PayAsYouGo"; null keeps the current mode. |
| `departureTime` | string (date-time), nullable | New planned departure (Scheduled only). |
| `slotId` | integer, nullable |  |

**Returns:** `ApiResult<ReservationResponseModel>` → `result` is [ReservationResponseModel](#model-reservationresponsemodel)

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer (int64) |  |
| `code` | string |  |
| `status` | string |  |
| `parkingLotId` | integer |  |
| `parkingLotName` | string |  |
| `parkingLotAddress` | string |  |
| `parkingLotDistrict` | string |  |
| `zoneId` | integer, nullable |  |
| `zoneName` | string |  |
| `slotId` | integer, nullable |  |
| `slotCode` | string |  |
| `vehicleId` | string (uuid) |  |
| `plateNumber` | string |  |
| `vehicleLabel` | string | Brand and model of the booked vehicle, e.g. "Toyota Camry". |
| `arrivalTime` | string (date-time, UTC) |  |
| `bookingMode` | string | "Scheduled" or "PayAsYouGo". |
| `departureTime` | string (date-time, UTC), nullable | Planned departure of a Scheduled booking (null for pay-as-you-go). |
| `isSlotHeld` | boolean | The bay is marked Reserved for this booking now (it is locked shortly before arrival). |
| `checkInFrom` | string (date-time, UTC) | Check-in window. |
| `checkInUntil` | string (date-time, UTC) |  |
| `depositAmount` | number |  |
| `hasDeposit` | boolean | False for a booking made without a deposit (shorter hold, nothing to pay or refund). |
| `holdMinutes` | integer | Minutes the slot is held after the arrival time: 30 with a deposit, 15 without. |
| `holdSeconds` | integer | The same hold in seconds (a simulated hold can be shorter than a minute). |
| `depositDueAt` | string (date-time, UTC), nullable | Pay the deposit before this or the reservation expires. |
| `refundAmount` | number |  |
| `cancelReason` | string |  |
| `cancelledBy` | string |  |
| `createdAt` | string (date-time, UTC) |  |
| `confirmedAt` | string (date-time, UTC), nullable |  |
| `canChange` | boolean | The arrival time / slot can still be changed. |
| `canCancel` | boolean |  |
| `refundIfCancelledNow` | number | What a cancellation now would refund. |
| `pendingPayment` | [PaymentResponseModel](#model-paymentresponsemodel) | The open deposit payment, if one was started. |

### POST /api/reservations/{id}/cancel

Cancel; the deposit is refunded in full when cancelled before the change deadline, otherwise kept.

**Access:** User

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `id` | path | integer (int64) | yes |  |

**Body** (`application/json`): `CancelReservationModel`

| Field | Type | Description |
| --- | --- | --- |
| `reason` | string |  |

**Returns:** `ApiResult<ReservationResponseModel>` → `result` is [ReservationResponseModel](#model-reservationresponsemodel)

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer (int64) |  |
| `code` | string |  |
| `status` | string |  |
| `parkingLotId` | integer |  |
| `parkingLotName` | string |  |
| `parkingLotAddress` | string |  |
| `parkingLotDistrict` | string |  |
| `zoneId` | integer, nullable |  |
| `zoneName` | string |  |
| `slotId` | integer, nullable |  |
| `slotCode` | string |  |
| `vehicleId` | string (uuid) |  |
| `plateNumber` | string |  |
| `vehicleLabel` | string | Brand and model of the booked vehicle, e.g. "Toyota Camry". |
| `arrivalTime` | string (date-time, UTC) |  |
| `bookingMode` | string | "Scheduled" or "PayAsYouGo". |
| `departureTime` | string (date-time, UTC), nullable | Planned departure of a Scheduled booking (null for pay-as-you-go). |
| `isSlotHeld` | boolean | The bay is marked Reserved for this booking now (it is locked shortly before arrival). |
| `checkInFrom` | string (date-time, UTC) | Check-in window. |
| `checkInUntil` | string (date-time, UTC) |  |
| `depositAmount` | number |  |
| `hasDeposit` | boolean | False for a booking made without a deposit (shorter hold, nothing to pay or refund). |
| `holdMinutes` | integer | Minutes the slot is held after the arrival time: 30 with a deposit, 15 without. |
| `holdSeconds` | integer | The same hold in seconds (a simulated hold can be shorter than a minute). |
| `depositDueAt` | string (date-time, UTC), nullable | Pay the deposit before this or the reservation expires. |
| `refundAmount` | number |  |
| `cancelReason` | string |  |
| `cancelledBy` | string |  |
| `createdAt` | string (date-time, UTC) |  |
| `confirmedAt` | string (date-time, UTC), nullable |  |
| `canChange` | boolean | The arrival time / slot can still be changed. |
| `canCancel` | boolean |  |
| `refundIfCancelledNow` | number | What a cancellation now would refund. |
| `pendingPayment` | [PaymentResponseModel](#model-paymentresponsemodel) | The open deposit payment, if one was started. |

### GET /api/reservations/{id}/qr

Signed QR to check in during the arrival window.

**Access:** User

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `id` | path | integer (int64) | yes |  |

**Returns:** `ApiResult<ReservationQrModel>` → `result` is [ReservationQrModel](#model-reservationqrmodel)

Signed reservation QR; the app renders `QrPayload` as a QR code.

| Field | Type | Description |
| --- | --- | --- |
| `reservationId` | integer (int64) |  |
| `code` | string |  |
| `qrPayload` | string |  |
| `validFrom` | string (date-time, UTC) |  |
| `validUntil` | string (date-time, UTC) |  |

### POST /api/reservations/{id}/payments

Pay the deposit with VNPay or MoMo; redirect the browser to the returned payUrl.

**Access:** User

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `id` | path | integer (int64) | yes |  |

**Body** (`application/json`): `CreatePaymentModel`

Start an online payment with VNPay or MoMo.

| Field | Type | Description |
| --- | --- | --- |
| `provider` | string | "VNPay" or "MoMo". |
| `returnUrl` | string | Optional frontend return page; only origins in Payments:AllowedReturnOrigins are accepted. |

**Returns:** `ApiResult<PaymentResponseModel>` → `result` is [PaymentResponseModel](#model-paymentresponsemodel)

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer (int64) |  |
| `code` | string |  |
| `provider` | string | "VNPay", "MoMo" or null for cash. |
| `method` | string |  |
| `purpose` | string |  |
| `channel` | string |  |
| `amount` | number |  |
| `status` | string |  |
| `payUrl` | string | Hosted payment page to redirect to (or show as a QR at the lane). |
| `qrCode` | string | What to encode in a QR for the customer to scan: MoMo's own app QR when the gateway gave one, otherwise the pay page (`PayUrl`). |
| `expiresAt` | string (date-time, UTC), nullable |  |
| `createdAt` | string (date-time, UTC) |  |
| `paidAt` | string (date-time, UTC), nullable |  |
| `reservationId` | integer (int64), nullable |  |
| `sessionId` | integer (int64), nullable |  |
| `refundedAmount` | number |  |
| `refundOfPaymentId` | integer (int64), nullable |  |
| `message` | string |  |
| `exitPass` | string | Signed Exit Pass after an app/kiosk prepayment, for gates that are offline. |
| `exitWindowEndsAt` | string (date-time, UTC), nullable |  |
| `callbackDeadline` | string (date-time, UTC), nullable | When the Staff may switch to another method if no callback came. |

## Customer sessions and gate requests

| Method | Route | Access | Summary |
| --- | --- | --- | --- |
| POST | [`/api/reservations/{reservationId}/check-in-request`](#post-apireservationsreservationidcheck-in-request) | User | Arrived on a confirmed booking, inside its check-in window. |
| POST | [`/api/parking-sessions/{sessionId}/check-out-request`](#post-apiparking-sessionssessionidcheck-out-request) | User | Wants to drive out a vehicle parked on the account. |
| GET | [`/api/gate-requests/mine`](#get-apigate-requestsmine) | User | The customer's requests of the last 12 hours, newest first. |
| POST | [`/api/gate-requests/{requestId}/cancel`](#post-apigate-requestsrequestidcancel) | User | The customer withdraws a gate request that is still waiting for the Staff. |
| GET | [`/api/parking-sessions/history`](#get-apiparking-sessionshistory) | User | Finished sessions (the vehicle left), newest exit first. Query: page (1-based), pageSize (1..50, default 10), from / to (exit time, UTC) and vehicleId. |
| GET | [`/api/parking-sessions/{id}/receipt`](#get-apiparking-sessionsidreceipt) | User | E-receipt of a finished session: fee breakdown, deposit and payments. |
| GET | [`/api/parking-sessions/current`](#get-apiparking-sessionscurrent) | User | Vehicles of the customer inside a lot now (newest entry first), each with the lot, bay, running fee, tariff, open VNPay / MoMo payment and exit pass. Empty when nothing is parked. |
| POST | [`/api/parking-sessions/{id}/payments`](#post-apiparking-sessionsidpayments) | User | Prepay with VNPay or MoMo; once paid an Exit Window and a signed Exit Pass are issued. |

### POST /api/reservations/{reservationId}/check-in-request

Arrived on a confirmed booking, inside its check-in window.

**Access:** User

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `reservationId` | path | integer (int64) | yes |  |

**Returns:** `ApiResult<GateRequestModel>` → `result` is [GateRequestModel](#model-gaterequestmodel)

A check-in or check-out request, with everything the Staff needs to decide at the lane.

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer (int64) |  |
| `isSimulated` | boolean | A walk-in the Admin parking simulation sent to the entry lane (no booking, no account). |
| `kind` | string |  |
| `status` | string |  |
| `parkingLotId` | integer |  |
| `lotName` | string |  |
| `plateNumber` | string |  |
| `vehicleLabel` | string | Brand and model, e.g. "Toyota Camry". |
| `vehicleColor` | string |  |
| `paintColor` | string | Colour the 3D gate cameras and lot map paint this vehicle: registered, or picked from the plate (see VehiclePaint). |
| `vehicleTypeId` | integer, nullable |  |
| `vehicleTypeName` | string |  |
| `customerName` | string |  |
| `customerPhone` | string |  |
| `reservationId` | integer (int64), nullable |  |
| `reservationCode` | string |  |
| `reservationStatus` | string |  |
| `arrivalTime` | string (date-time, UTC), nullable |  |
| `checkInFrom` | string (date-time, UTC), nullable |  |
| `checkInUntil` | string (date-time, UTC), nullable |  |
| `slotCode` | string |  |
| `sessionId` | integer (int64), nullable |  |
| `sessionCode` | string |  |
| `sessionStatus` | string |  |
| `entryTime` | string (date-time, UTC), nullable |  |
| `paidAmount` | number | Paid so far on the session (check-out). |
| `exitWindowEndsAt` | string (date-time, UTC), nullable | Paid: the vehicle may leave until then. |
| `problem` | string | Why the barrier would not open right now (booking outside its window, fee still due...), or null. Staff can still try; the gate rules decide. |
| `createdAt` | string (date-time, UTC) |  |
| `handledAt` | string (date-time, UTC), nullable |  |
| `note` | string |  |

### POST /api/parking-sessions/{sessionId}/check-out-request

Wants to drive out a vehicle parked on the account.

**Access:** User

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `sessionId` | path | integer (int64) | yes |  |

**Returns:** `ApiResult<GateRequestModel>` → `result` is [GateRequestModel](#model-gaterequestmodel)

A check-in or check-out request, with everything the Staff needs to decide at the lane.

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer (int64) |  |
| `isSimulated` | boolean | A walk-in the Admin parking simulation sent to the entry lane (no booking, no account). |
| `kind` | string |  |
| `status` | string |  |
| `parkingLotId` | integer |  |
| `lotName` | string |  |
| `plateNumber` | string |  |
| `vehicleLabel` | string | Brand and model, e.g. "Toyota Camry". |
| `vehicleColor` | string |  |
| `paintColor` | string | Colour the 3D gate cameras and lot map paint this vehicle: registered, or picked from the plate (see VehiclePaint). |
| `vehicleTypeId` | integer, nullable |  |
| `vehicleTypeName` | string |  |
| `customerName` | string |  |
| `customerPhone` | string |  |
| `reservationId` | integer (int64), nullable |  |
| `reservationCode` | string |  |
| `reservationStatus` | string |  |
| `arrivalTime` | string (date-time, UTC), nullable |  |
| `checkInFrom` | string (date-time, UTC), nullable |  |
| `checkInUntil` | string (date-time, UTC), nullable |  |
| `slotCode` | string |  |
| `sessionId` | integer (int64), nullable |  |
| `sessionCode` | string |  |
| `sessionStatus` | string |  |
| `entryTime` | string (date-time, UTC), nullable |  |
| `paidAmount` | number | Paid so far on the session (check-out). |
| `exitWindowEndsAt` | string (date-time, UTC), nullable | Paid: the vehicle may leave until then. |
| `problem` | string | Why the barrier would not open right now (booking outside its window, fee still due...), or null. Staff can still try; the gate rules decide. |
| `createdAt` | string (date-time, UTC) |  |
| `handledAt` | string (date-time, UTC), nullable |  |
| `note` | string |  |

### GET /api/gate-requests/mine

The customer's requests of the last 12 hours, newest first.

**Access:** User

**Returns:** `ApiResult<IReadOnlyList<GateRequestModel>>` → `result` is array of [GateRequestModel](#model-gaterequestmodel)

A check-in or check-out request, with everything the Staff needs to decide at the lane.

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer (int64) |  |
| `isSimulated` | boolean | A walk-in the Admin parking simulation sent to the entry lane (no booking, no account). |
| `kind` | string |  |
| `status` | string |  |
| `parkingLotId` | integer |  |
| `lotName` | string |  |
| `plateNumber` | string |  |
| `vehicleLabel` | string | Brand and model, e.g. "Toyota Camry". |
| `vehicleColor` | string |  |
| `paintColor` | string | Colour the 3D gate cameras and lot map paint this vehicle: registered, or picked from the plate (see VehiclePaint). |
| `vehicleTypeId` | integer, nullable |  |
| `vehicleTypeName` | string |  |
| `customerName` | string |  |
| `customerPhone` | string |  |
| `reservationId` | integer (int64), nullable |  |
| `reservationCode` | string |  |
| `reservationStatus` | string |  |
| `arrivalTime` | string (date-time, UTC), nullable |  |
| `checkInFrom` | string (date-time, UTC), nullable |  |
| `checkInUntil` | string (date-time, UTC), nullable |  |
| `slotCode` | string |  |
| `sessionId` | integer (int64), nullable |  |
| `sessionCode` | string |  |
| `sessionStatus` | string |  |
| `entryTime` | string (date-time, UTC), nullable |  |
| `paidAmount` | number | Paid so far on the session (check-out). |
| `exitWindowEndsAt` | string (date-time, UTC), nullable | Paid: the vehicle may leave until then. |
| `problem` | string | Why the barrier would not open right now (booking outside its window, fee still due...), or null. Staff can still try; the gate rules decide. |
| `createdAt` | string (date-time, UTC) |  |
| `handledAt` | string (date-time, UTC), nullable |  |
| `note` | string |  |

### POST /api/gate-requests/{requestId}/cancel

The customer withdraws a gate request that is still waiting for the Staff.

**Access:** User

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `requestId` | path | integer (int64) | yes |  |

**Returns:** `ApiResult<GateRequestModel>` → `result` is [GateRequestModel](#model-gaterequestmodel)

A check-in or check-out request, with everything the Staff needs to decide at the lane.

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer (int64) |  |
| `isSimulated` | boolean | A walk-in the Admin parking simulation sent to the entry lane (no booking, no account). |
| `kind` | string |  |
| `status` | string |  |
| `parkingLotId` | integer |  |
| `lotName` | string |  |
| `plateNumber` | string |  |
| `vehicleLabel` | string | Brand and model, e.g. "Toyota Camry". |
| `vehicleColor` | string |  |
| `paintColor` | string | Colour the 3D gate cameras and lot map paint this vehicle: registered, or picked from the plate (see VehiclePaint). |
| `vehicleTypeId` | integer, nullable |  |
| `vehicleTypeName` | string |  |
| `customerName` | string |  |
| `customerPhone` | string |  |
| `reservationId` | integer (int64), nullable |  |
| `reservationCode` | string |  |
| `reservationStatus` | string |  |
| `arrivalTime` | string (date-time, UTC), nullable |  |
| `checkInFrom` | string (date-time, UTC), nullable |  |
| `checkInUntil` | string (date-time, UTC), nullable |  |
| `slotCode` | string |  |
| `sessionId` | integer (int64), nullable |  |
| `sessionCode` | string |  |
| `sessionStatus` | string |  |
| `entryTime` | string (date-time, UTC), nullable |  |
| `paidAmount` | number | Paid so far on the session (check-out). |
| `exitWindowEndsAt` | string (date-time, UTC), nullable | Paid: the vehicle may leave until then. |
| `problem` | string | Why the barrier would not open right now (booking outside its window, fee still due...), or null. Staff can still try; the gate rules decide. |
| `createdAt` | string (date-time, UTC) |  |
| `handledAt` | string (date-time, UTC), nullable |  |
| `note` | string |  |

### GET /api/parking-sessions/history

Finished sessions (the vehicle left), newest exit first. Query: page (1-based), pageSize (1..50, default 10), from / to (exit time, UTC) and vehicleId.

**Access:** User

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `Page` | query | integer (int32) | no | 1-based page number. |
| `PageSize` | query | integer (int32) | no | Rows per page, 1..50 (default 10). |
| `From` | query | string (date-time) | no | Only sessions that ended on or after this time (UTC). |
| `To` | query | string (date-time) | no | Only sessions that ended before this time (UTC). |
| `VehicleId` | query | string (uuid) | no | Only sessions of this vehicle. |

**Returns:** `ApiResult<ParkingHistoryPageModel>` → `result` is [ParkingHistoryPageModel](#model-parkinghistorypagemodel)

One page of past sessions, newest exit first, with totals over the whole filter.

| Field | Type | Description |
| --- | --- | --- |
| `items` | array of [ParkingHistoryItemModel](#model-parkinghistoryitemmodel) |  |
| `page` | integer |  |
| `pageSize` | integer |  |
| `totalCount` | integer |  |
| `totalSpent` | number | Fees of every session matching the filter (not only this page). |

### GET /api/parking-sessions/{id}/receipt

E-receipt of a finished session: fee breakdown, deposit and payments.

**Access:** User

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `id` | path | integer (int64) | yes |  |

**Returns:** `ApiResult<ParkingReceiptModel>` → `result` is [ParkingReceiptModel](#model-parkingreceiptmodel)

An e-receipt of a finished session: the history row plus the fee breakdown and the payments.

| Field | Type | Description |
| --- | --- | --- |
| `sessionId` | integer (int64) |  |
| `sessionCode` | string |  |
| `status` | string | Completed, AbnormalClosed or EmergencyExit. |
| `sessionType` | string | WalkIn, Reservation or Whitelist. |
| `entryTime` | string (date-time, UTC) |  |
| `exitTime` | string (date-time, UTC), nullable |  |
| `durationMinutes` | integer |  |
| `parkingLotId` | integer |  |
| `lotName` | string |  |
| `lotDistrict` | string |  |
| `lotAddress` | string |  |
| `zoneName` | string |  |
| `slotCode` | string |  |
| `vehicleId` | string (uuid), nullable |  |
| `plateNumber` | string |  |
| `vehicleTypeName` | string |  |
| `reservationCode` | string |  |
| `finalFee` | number | Total parking fee after discounts, before the deposit. |
| `depositApplied` | number | Reservation deposit counted towards the fee. |
| `paidAmount` | number | Money paid for the session itself (cash and online). |
| `receiptNumber` | string | Invoice number of the receipt, or the session code when nothing was invoiced. |
| `customerName` | string |  |
| `lotPhone` | string |  |
| `originalFee` | number |  |
| `discountAmount` | number |  |
| `zeroFeeReason` | string | Why the fee was zero (grace period, whitelist...), when it was. |
| `issuedAt` | string (date-time, UTC) |  |
| `payments` | array of [ParkingReceiptPaymentModel](#model-parkingreceiptpaymentmodel) |  |

### GET /api/parking-sessions/current

Vehicles of the customer inside a lot now (newest entry first), each with the lot, bay, running fee, tariff, open VNPay / MoMo payment and exit pass. Empty when nothing is parked.

**Access:** User

**Returns:** `ApiResult<IReadOnlyList<CurrentSessionModel>>` → `result` is array of [CurrentSessionModel](#model-currentsessionmodel)

A vehicle of the customer that is inside a lot right now, with everything the app's "active session" card shows: where it is parked, the running fee, the tariff, the open payment and the exit pass.

| Field | Type | Description |
| --- | --- | --- |
| `session` | [SessionResponseModel](#model-sessionresponsemodel) |  |
| `lotName` | string |  |
| `lotAddress` | string |  |
| `lotDistrict` | string |  |
| `lotLatitude` | number, nullable | Map position of the lot, for the directions map; null when the Admin has not set it. |
| `lotLongitude` | number, nullable |  |
| `entryGateName` | string | Name of the entry lane, e.g. "Entry lane 1". |
| `entryMethod` | string | How the entry was identified: "Plate" (ANPR), "Reservation" (booking QR or code) or "Manual". |
| `vehicleLabel` | string | Brand and model of the vehicle, e.g. "Toyota Camry". |
| `bookingMode` | string | "Scheduled" or "PayAsYouGo" when the vehicle came on a booking. |
| `plannedDeparture` | string (date-time, UTC), nullable | Planned departure of a Scheduled booking. |
| `elapsedMinutes` | integer |  |
| `lostTicketPending` | boolean | The ticket was reported lost and the case waits for the Staff decision: no fee is quoted yet (all amounts are 0) and the vehicle cannot be prepaid or checked out until the case is decided. |
| `feeSoFar` | number | Parking fee so far (before the deposit and payments). |
| `depositApplied` | number |  |
| `alreadyPaid` | number |  |
| `amountDue` | number | What paying now would cost (fee minus deposit and payments). |
| `tariff` | [CurrentTariffModel](#model-currenttariffmodel) |  |
| `pendingPayment` | [PaymentResponseModel](#model-paymentresponsemodel) | Open VNPay / MoMo payment started from the app, if any. |
| `exitPass` | [ExitPassModel](#model-exitpassmodel) |  |

### POST /api/parking-sessions/{id}/payments

Prepay with VNPay or MoMo; once paid an Exit Window and a signed Exit Pass are issued.

**Access:** User

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `id` | path | integer (int64) | yes |  |

**Body** (`application/json`): `CreatePaymentModel`

Start an online payment with VNPay or MoMo.

| Field | Type | Description |
| --- | --- | --- |
| `provider` | string | "VNPay" or "MoMo". |
| `returnUrl` | string | Optional frontend return page; only origins in Payments:AllowedReturnOrigins are accepted. |

**Returns:** `ApiResult<PaymentResponseModel>` → `result` is [PaymentResponseModel](#model-paymentresponsemodel)

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer (int64) |  |
| `code` | string |  |
| `provider` | string | "VNPay", "MoMo" or null for cash. |
| `method` | string |  |
| `purpose` | string |  |
| `channel` | string |  |
| `amount` | number |  |
| `status` | string |  |
| `payUrl` | string | Hosted payment page to redirect to (or show as a QR at the lane). |
| `qrCode` | string | What to encode in a QR for the customer to scan: MoMo's own app QR when the gateway gave one, otherwise the pay page (`PayUrl`). |
| `expiresAt` | string (date-time, UTC), nullable |  |
| `createdAt` | string (date-time, UTC) |  |
| `paidAt` | string (date-time, UTC), nullable |  |
| `reservationId` | integer (int64), nullable |  |
| `sessionId` | integer (int64), nullable |  |
| `refundedAmount` | number |  |
| `refundOfPaymentId` | integer (int64), nullable |  |
| `message` | string |  |
| `exitPass` | string | Signed Exit Pass after an app/kiosk prepayment, for gates that are offline. |
| `exitWindowEndsAt` | string (date-time, UTC), nullable |  |
| `callbackDeadline` | string (date-time, UTC), nullable | When the Staff may switch to another method if no callback came. |

## Payments

| Method | Route | Access | Summary |
| --- | --- | --- | --- |
| POST | [`/api/payments/{id}/check`](#post-apipaymentsidcheck) | any signed-in user | Ask the gateway about a pending payment (when no callback arrived within the wait time). |
| GET | [`/api/payments/simulation`](#get-apipaymentssimulation) | Public | Whether this server allows simulated payments (development / testing only), so the UI can show the test button. |
| POST | [`/api/payments/{id}/simulate-success`](#post-apipaymentsidsimulate-success) | any signed-in user | Development / testing only: completes the caller's pending VNPay or MoMo payment as if the gateway confirmed it (deposit confirmed, wallet credited…). Refused when Payments:AllowSimulatedPayments is off. |
| GET | [`/api/payments/vnpay/return`](#get-apipaymentsvnpayreturn) | Public | VNPay return URL parameters (vnp_*), forwarded by the frontend return page. |
| GET | [`/api/payments/vnpay/ipn`](#get-apipaymentsvnpayipn) | Public | VNPay IPN: answers with RspCode as the VNPay docs require. |
| GET | [`/api/payments/momo/return`](#get-apipaymentsmomoreturn) | Public | MoMo redirect URL parameters, forwarded by the frontend return page. |
| POST | [`/api/payments/momo/ipn`](#post-apipaymentsmomoipn) | Public | MoMo IPN (JSON body); MoMo expects HTTP 204. |

### POST /api/payments/{id}/check

Ask the gateway about a pending payment (when no callback arrived within the wait time).

**Access:** any signed-in user

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `id` | path | integer (int64) | yes |  |

**Returns:** `ApiResult<PaymentCallbackResultModel>` → `result` is [PaymentCallbackResultModel](#model-paymentcallbackresultmodel)

Result of a VNPay / MoMo return or IPN after the signature check.

| Field | Type | Description |
| --- | --- | --- |
| `signatureValid` | boolean |  |
| `outcome` | string | "Applied", "AlreadyProcessed", "Failed", "NotFound", "InvalidAmount", "InvalidSignature", "Refunded". |
| `message` | string |  |
| `payment` | [PaymentResponseModel](#model-paymentresponsemodel) |  |

### GET /api/payments/simulation

Whether this server allows simulated payments (development / testing only), so the UI can show the test button.

**Access:** Public

**Returns:** `ApiResult<PaymentSimulationModel>` → `result` is [PaymentSimulationModel](#model-paymentsimulationmodel)

Whether simulated payments are allowed on this server (development / testing only).

| Field | Type | Description |
| --- | --- | --- |
| `enabled` | boolean |  |

### POST /api/payments/{id}/simulate-success

Development / testing only: completes the caller's pending VNPay or MoMo payment as if the gateway confirmed it (deposit confirmed, wallet credited…). Refused when Payments:AllowSimulatedPayments is off.

**Access:** any signed-in user

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `id` | path | integer (int64) | yes |  |

**Returns:** `ApiResult<PaymentCallbackResultModel>` → `result` is [PaymentCallbackResultModel](#model-paymentcallbackresultmodel)

Result of a VNPay / MoMo return or IPN after the signature check.

| Field | Type | Description |
| --- | --- | --- |
| `signatureValid` | boolean |  |
| `outcome` | string | "Applied", "AlreadyProcessed", "Failed", "NotFound", "InvalidAmount", "InvalidSignature", "Refunded". |
| `message` | string |  |
| `payment` | [PaymentResponseModel](#model-paymentresponsemodel) |  |

### GET /api/payments/vnpay/return

VNPay return URL parameters (vnp_*), forwarded by the frontend return page.

**Access:** Public

**Returns:** `ApiResult<PaymentCallbackResultModel>` → `result` is [PaymentCallbackResultModel](#model-paymentcallbackresultmodel)

Result of a VNPay / MoMo return or IPN after the signature check.

| Field | Type | Description |
| --- | --- | --- |
| `signatureValid` | boolean |  |
| `outcome` | string | "Applied", "AlreadyProcessed", "Failed", "NotFound", "InvalidAmount", "InvalidSignature", "Refunded". |
| `message` | string |  |
| `payment` | [PaymentResponseModel](#model-paymentresponsemodel) |  |

### GET /api/payments/vnpay/ipn

VNPay IPN: answers with RspCode as the VNPay docs require.

**Access:** Public

**Returns:** a JSON value without the `ApiResult` envelope.

### GET /api/payments/momo/return

MoMo redirect URL parameters, forwarded by the frontend return page.

**Access:** Public

**Returns:** `ApiResult<PaymentCallbackResultModel>` → `result` is [PaymentCallbackResultModel](#model-paymentcallbackresultmodel)

Result of a VNPay / MoMo return or IPN after the signature check.

| Field | Type | Description |
| --- | --- | --- |
| `signatureValid` | boolean |  |
| `outcome` | string | "Applied", "AlreadyProcessed", "Failed", "NotFound", "InvalidAmount", "InvalidSignature", "Refunded". |
| `message` | string |  |
| `payment` | [PaymentResponseModel](#model-paymentresponsemodel) |  |

### POST /api/payments/momo/ipn

MoMo IPN (JSON body); MoMo expects HTTP 204.

**Access:** Public

**Body** (`application/json`): object

**Returns:** plain content in the format the payment gateway expects (not the JSON envelope).

## Wallet

| Method | Route | Access | Summary |
| --- | --- | --- | --- |
| GET | [`/api/wallet`](#get-apiwallet) | any signed-in user | Gets the current user's wallet balance, pending exit hold, and recent transactions. |
| GET | [`/api/wallet/transactions`](#get-apiwallettransactions) | any signed-in user | Every transaction of the current user's wallet, newest first (at most 500), for the history view. |
| POST | [`/api/wallet/topup`](#post-apiwallettopup) | any signed-in user | Starts a VNPay or MoMo online payment to top up the user's XXIV Wallet. |
| POST | [`/api/wallet/withdraw`](#post-apiwalletwithdraw) | any signed-in user | Withdraws money from the user's wallet to a bank account or MoMo. |

### GET /api/wallet

Gets the current user's wallet balance, pending exit hold, and recent transactions.

**Access:** any signed-in user

**Returns:** `ApiResult<WalletResponseModel>` → `result` is [WalletResponseModel](#model-walletresponsemodel)

| Field | Type | Description |
| --- | --- | --- |
| `balance` | number |  |
| `holdAmount` | number |  |
| `currency` | string |  |
| `status` | string |  |
| `dailyTopUpLimit` | number | Most the customer can top up online per calendar day. |
| `topUpRemainingToday` | number | What is left of today's top-up limit (paid and still-payable top-ups count). |
| `minTopUp` | number | Smallest online top-up accepted. |
| `recentTransactions` | array of [WalletTransactionResponseModel](#model-wallettransactionresponsemodel) |  |

### GET /api/wallet/transactions

Every transaction of the current user's wallet, newest first (at most 500), for the history view.

**Access:** any signed-in user

**Returns:** `ApiResult<IReadOnlyList<WalletTransactionResponseModel>>` → `result` is array of [WalletTransactionResponseModel](#model-wallettransactionresponsemodel)

| Field | Type | Description |
| --- | --- | --- |
| `id` | string |  |
| `title` | string |  |
| `subtitle` | string |  |
| `amount` | number |  |
| `balanceBefore` | number | Wallet balance just before and just after this transaction. |
| `balanceAfter` | number |  |
| `status` | string |  |
| `type` | string |  |
| `method` | string |  |
| `createdAt` | string (date-time, UTC) |  |

### POST /api/wallet/topup

Starts a VNPay or MoMo online payment to top up the user's XXIV Wallet.

**Access:** any signed-in user

**Body** (`application/json`): `TopUpWalletModel`

Request to top up XXIV Wallet using VNPay or MoMo.

| Field | Type | Description |
| --- | --- | --- |
| `amount` | number |  |
| `provider` | string |  |
| `returnUrl` | string |  |

**Returns:** `ApiResult<PaymentResponseModel>` → `result` is [PaymentResponseModel](#model-paymentresponsemodel)

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer (int64) |  |
| `code` | string |  |
| `provider` | string | "VNPay", "MoMo" or null for cash. |
| `method` | string |  |
| `purpose` | string |  |
| `channel` | string |  |
| `amount` | number |  |
| `status` | string |  |
| `payUrl` | string | Hosted payment page to redirect to (or show as a QR at the lane). |
| `qrCode` | string | What to encode in a QR for the customer to scan: MoMo's own app QR when the gateway gave one, otherwise the pay page (`PayUrl`). |
| `expiresAt` | string (date-time, UTC), nullable |  |
| `createdAt` | string (date-time, UTC) |  |
| `paidAt` | string (date-time, UTC), nullable |  |
| `reservationId` | integer (int64), nullable |  |
| `sessionId` | integer (int64), nullable |  |
| `refundedAmount` | number |  |
| `refundOfPaymentId` | integer (int64), nullable |  |
| `message` | string |  |
| `exitPass` | string | Signed Exit Pass after an app/kiosk prepayment, for gates that are offline. |
| `exitWindowEndsAt` | string (date-time, UTC), nullable |  |
| `callbackDeadline` | string (date-time, UTC), nullable | When the Staff may switch to another method if no callback came. |

### POST /api/wallet/withdraw

Withdraws money from the user's wallet to a bank account or MoMo.

**Access:** any signed-in user

**Body** (`application/json`): `WithdrawWalletModel`

Request to withdraw money from XXIV Wallet.

| Field | Type | Description |
| --- | --- | --- |
| `amount` | number |  |
| `method` | string |  |
| `bankName` | string |  |
| `bankAccount` | string |  |

**Returns:** `ApiResult<WalletResponseModel>` → `result` is [WalletResponseModel](#model-walletresponsemodel)

| Field | Type | Description |
| --- | --- | --- |
| `balance` | number |  |
| `holdAmount` | number |  |
| `currency` | string |  |
| `status` | string |  |
| `dailyTopUpLimit` | number | Most the customer can top up online per calendar day. |
| `topUpRemainingToday` | number | What is left of today's top-up limit (paid and still-payable top-ups count). |
| `minTopUp` | number | Smallest online top-up accepted. |
| `recentTransactions` | array of [WalletTransactionResponseModel](#model-wallettransactionresponsemodel) |  |

## Notifications

| Method | Route | Access | Summary |
| --- | --- | --- | --- |
| GET | [`/api/notifications`](#get-apinotifications) | User, Staff, Manager, Admin | Newest notifications (default 30, max 100) and the unread count. |
| POST | [`/api/notifications/{id}/read`](#post-apinotificationsidread) | User, Staff, Manager, Admin | Marks a single notification as read. |
| POST | [`/api/notifications/read-all`](#post-apinotificationsread-all) | User, Staff, Manager, Admin | Marks every unread notification as read; returns the count that changed. |
| DELETE | [`/api/notifications/{id}`](#delete-apinotificationsid) | User, Staff, Manager, Admin | Deletes a single notification. |

### GET /api/notifications

Newest notifications (default 30, max 100) and the unread count.

**Access:** User, Staff, Manager, Admin

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `unreadOnly` | query | boolean | no |  |
| `take` | query | integer (int32) | no |  |

**Returns:** `ApiResult<NotificationListModel>` → `result` is [NotificationListModel](#model-notificationlistmodel)

The newest notifications and how many are still unread.

| Field | Type | Description |
| --- | --- | --- |
| `items` | array of [NotificationModel](#model-notificationmodel) |  |
| `unreadCount` | integer |  |

### POST /api/notifications/{id}/read

Marks a single notification as read.

**Access:** User, Staff, Manager, Admin

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `id` | path | integer (int64) | yes |  |

**Returns:** `ApiResult<NotificationModel>` → `result` is [NotificationModel](#model-notificationmodel)

One notification as the customer sees it.

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer (int64) |  |
| `type` | string |  |
| `title` | string |  |
| `message` | string |  |
| `refType` | string |  |
| `refId` | string |  |
| `eventAt` | string (date-time, UTC), nullable | When the event happened (check-in / check-out time, decision time), UTC. |
| `data` | object (map of string → string) | Extra values for the UI: plateNumber, lotName, entryTime, exitTime, durationMinutes, fee, note. |
| `createdAt` | string (date-time, UTC) |  |
| `readAt` | string (date-time, UTC), nullable |  |

### POST /api/notifications/read-all

Marks every unread notification as read; returns the count that changed.

**Access:** User, Staff, Manager, Admin

**Returns:** `ApiResult<int>` → `result` is integer

### DELETE /api/notifications/{id}

Deletes a single notification.

**Access:** User, Staff, Manager, Admin

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `id` | path | integer (int64) | yes |  |

**Returns:** `ApiResult<object>` → `result` is object

## Staff: gate, POS and cash drawer

| Method | Route | Access | Summary |
| --- | --- | --- | --- |
| GET | [`/api/staff/lots/{lotId}/gate-requests`](#get-apistafflotslotidgate-requests) | Staff, Manager, Admin | Waiting requests of the lot, oldest first; kind = CheckIn or CheckOut (both when empty). |
| POST | [`/api/staff/gate-requests/{requestId}/approve`](#post-apistaffgate-requestsrequestidapprove) | Staff, Manager, Admin (on shift) | Opens the barrier through the normal gate checks; blocking alerts keep the request waiting. |
| POST | [`/api/staff/gate-requests/{requestId}/refuse`](#post-apistaffgate-requestsrequestidrefuse) | Staff, Manager, Admin (on shift) | Refuses the request; the reason is shown to the customer. |
| GET | [`/api/staff/lots`](#get-apistafflots) | Staff | The lot the Staff works at, as assigned by their Manager; empty when unassigned. |
| GET | [`/api/staff/lots/{lotId}/cash-drawer`](#get-apistafflotslotidcash-drawer) | Staff, Manager, Admin (on shift) | The signed-in Staff's cash drawer at the lot: float, cash taken and the running cash total. |
| POST | [`/api/staff/lots/{lotId}/cash-drawer/open`](#post-apistafflotslotidcash-draweropen) | Staff, Manager, Admin (on shift) | Opens the drawer with the float the Staff starts with (the standard float when none is given). |
| POST | [`/api/staff/lots/{lotId}/cash-drawer/close`](#post-apistafflotslotidcash-drawerclose) | Staff, Manager, Admin | Hands the drawer in with the cash total the system kept (nothing is counted); the next drawer opens at once. |
| POST | [`/api/staff/lots/{lotId}/cash-drawer/top-ups`](#post-apistafflotslotidcash-drawertop-ups) | Staff, Manager, Admin (on shift) | Asks the lot's Manager for an amount of cash to add to the open drawer (one waiting request at a time). |
| POST | [`/api/staff/lots/{lotId}/cash-drawer/top-ups/{id}/cancel`](#post-apistafflotslotidcash-drawertop-upsidcancel) | Staff, Manager, Admin (on shift) | Withdraws one's own request before the Manager decides. |
| GET | [`/api/staff/lots/{lotId}/gates`](#get-apistafflotslotidgates) | Staff, Manager, Admin (on shift) | Entry and exit lanes of the lot. |
| GET | [`/api/staff/lots/{lotId}/zone-counters`](#get-apistafflotslotidzone-counters) | Staff, Manager, Admin (on shift) | Zone Counters of the lot. |
| GET | [`/api/staff/lots/{lotId}/sessions`](#get-apistafflotslotidsessions) | Staff, Manager, Admin (on shift) | Open sessions (default) or sessions with a status; optional plate filter. |
| GET | [`/api/staff/lots/{lotId}/sessions/history`](#get-apistafflotslotidsessionshistory) | Staff, Manager, Admin (on shift) | Parking session history for an authorised lot, newest entry first. |
| GET | [`/api/staff/lots/{lotId}/payments`](#get-apistafflotslotidpayments) | Staff, Manager, Admin (on shift) | Parking-fee payments taken at an authorised lot, newest first; method=Cash, Wallet, VNPay or MoMo keeps that method only. |
| GET | [`/api/staff/lots/{lotId}/sessions/lookup`](#get-apistafflotslotidsessionslookup) | Staff, Manager, Admin (on shift) | Exit lane: find the open session by plate, ticket QR or session code. |
| GET | [`/api/staff/lots/{lotId}/reservations`](#get-apistafflotslotidreservations) | Staff, Manager, Admin (on shift) | Today's and upcoming reservations of the lot. |
| GET | [`/api/staff/lots/{lotId}/reservations/lookup`](#get-apistafflotslotidreservationslookup) | Staff, Manager, Admin (on shift) | Entry lane: the reservation behind a scanned QR, a typed code or, when the customer has no code, the vehicle's plate (QR, then code, then plate); returns the reservation code and the booked vehicle to fill the form. |
| POST | [`/api/staff/lots/{lotId}/check-in`](#post-apistafflotslotidcheck-in) | Staff, Manager, Admin (on shift) | All gate checks; "Created" opens the barrier, "Blocked" lists what the Staff must resolve. |
| GET | [`/api/staff/lots/{lotId}/slots/{slotId}/session`](#get-apistafflotslotidslotsslotidsession) | Staff, Manager, Admin (on shift) | The vehicle parked in a bay, for the 3D lot model's popup: customer type, plate, time parked, fee so far. |
| GET | [`/api/staff/lots/{lotId}/sessions/{sessionId}/parked`](#get-apistafflotslotidsessionssessionidparked) | Staff, Manager, Admin (on shift) | The same details by session id: a walk-in counted in its zone has no bay to look it up by. |
| GET | [`/api/staff/sessions/{id}`](#get-apistaffsessionsid) | Staff, Manager, Admin (on shift) | One parking session with its fee, payments and photos. |
| POST | [`/api/staff/sessions/{id}/entry-confirm`](#post-apistaffsessionsidentry-confirm) | Staff, Manager, Admin (on shift) | Loop sensor: the vehicle passed the entry barrier, the session is now valid. |
| POST | [`/api/staff/sessions/{id}/quote`](#post-apistaffsessionsidquote) | Staff, Manager, Admin (on shift) | Fee request at the exit lane or counter: deposit deducted, Exit Window checked. |
| POST | [`/api/staff/sessions/{id}/cancel-payment`](#post-apistaffsessionsidcancel-payment) | Staff, Manager, Admin (on shift) | Cancels the open payment request of a session at the exit lane. |
| POST | [`/api/staff/sessions/{id}/payments/cash`](#post-apistaffsessionsidpaymentscash) | Staff, Manager, Admin (on shift) | Records a cash payment for the session at the exit lane or counter. |
| POST | [`/api/staff/sessions/{id}/payments/online`](#post-apistaffsessionsidpaymentsonline) | Staff, Manager, Admin (on shift) | Dynamic QR (VNPay / MoMo) at the lane for a Guest; show payUrl as a QR code. |
| POST | [`/api/staff/sessions/{id}/check-out`](#post-apistaffsessionsidcheck-out) | Staff, Manager, Admin (on shift) | The vehicle passes the exit barrier (paid or 0 VND). |
| POST | [`/api/staff/sessions/{id}/lost-ticket/papers`](#post-apistaffsessionsidlost-ticketpapers) | Staff, Manager, Admin (on shift) | Lost ticket with the driver's Citizen ID and registration photos; the Staff then approves or refuses it. |
| POST | [`/api/staff/sessions/{id}/lost-ticket/review`](#post-apistaffsessionsidlost-ticketreview) | Staff, Manager, Admin (on shift) | The Staff compared the papers with the vehicle: approve (fine on the bill, vehicle stays) or refuse. |
| GET | [`/api/staff/sessions/{id}/lost-ticket/papers/{kind}`](#get-apistaffsessionsidlost-ticketpaperskind) | Staff, Manager, Admin (on shift) | A paper photo of the vehicle's lost-ticket case: citizen-id or registration. |

### GET /api/staff/lots/{lotId}/gate-requests

Waiting requests of the lot, oldest first; kind = CheckIn or CheckOut (both when empty).

**Access:** Staff, Manager, Admin

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `lotId` | path | integer (int32) | yes |  |
| `kind` | query | string | no |  |

**Returns:** `ApiResult<IReadOnlyList<GateRequestModel>>` → `result` is array of [GateRequestModel](#model-gaterequestmodel)

A check-in or check-out request, with everything the Staff needs to decide at the lane.

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer (int64) |  |
| `isSimulated` | boolean | A walk-in the Admin parking simulation sent to the entry lane (no booking, no account). |
| `kind` | string |  |
| `status` | string |  |
| `parkingLotId` | integer |  |
| `lotName` | string |  |
| `plateNumber` | string |  |
| `vehicleLabel` | string | Brand and model, e.g. "Toyota Camry". |
| `vehicleColor` | string |  |
| `paintColor` | string | Colour the 3D gate cameras and lot map paint this vehicle: registered, or picked from the plate (see VehiclePaint). |
| `vehicleTypeId` | integer, nullable |  |
| `vehicleTypeName` | string |  |
| `customerName` | string |  |
| `customerPhone` | string |  |
| `reservationId` | integer (int64), nullable |  |
| `reservationCode` | string |  |
| `reservationStatus` | string |  |
| `arrivalTime` | string (date-time, UTC), nullable |  |
| `checkInFrom` | string (date-time, UTC), nullable |  |
| `checkInUntil` | string (date-time, UTC), nullable |  |
| `slotCode` | string |  |
| `sessionId` | integer (int64), nullable |  |
| `sessionCode` | string |  |
| `sessionStatus` | string |  |
| `entryTime` | string (date-time, UTC), nullable |  |
| `paidAmount` | number | Paid so far on the session (check-out). |
| `exitWindowEndsAt` | string (date-time, UTC), nullable | Paid: the vehicle may leave until then. |
| `problem` | string | Why the barrier would not open right now (booking outside its window, fee still due...), or null. Staff can still try; the gate rules decide. |
| `createdAt` | string (date-time, UTC) |  |
| `handledAt` | string (date-time, UTC), nullable |  |
| `note` | string |  |

### POST /api/staff/gate-requests/{requestId}/approve

Opens the barrier through the normal gate checks; blocking alerts keep the request waiting.

**Access:** Staff, Manager, Admin (on shift)

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `requestId` | path | integer (int64) | yes |  |

**Body** (`application/json`): `ApproveGateRequestModel`

Staff decision options when opening the barrier for a request.

| Field | Type | Description |
| --- | --- | --- |
| `gateId` | integer, nullable |  |
| `plateConfirmed` | boolean | The Staff checked the plate against the camera (clears LOW_CONFIDENCE / photo checks). |
| `allowWhenFull` | boolean | Let the vehicle in although the zone is full. |
| `allowPlateMismatch` | boolean | Accept a changed vehicle / mismatching exit plate. |
| `overrideReason` | string | Required whenever an override is used; kept in the session log. |

**Returns:** `ApiResult<GateRequestDecisionModel>` → `result` is [GateRequestDecisionModel](#model-gaterequestdecisionmodel)

Outcome of "Open barrier": the request (Completed when the barrier opened, still Waiting when blocked) with the gate result. Check-in leaves the session PendingEntry until the Staff confirms the vehicle passed.

| Field | Type | Description |
| --- | --- | --- |
| `request` | [GateRequestModel](#model-gaterequestmodel) |  |
| `barrierOpen` | boolean |  |
| `checkIn` | [CheckInResultModel](#model-checkinresultmodel) |  |
| `checkOut` | [CheckoutResultModel](#model-checkoutresultmodel) |  |
| `alerts` | array of [GateAlertModel](#model-gatealertmodel) | Blocking alerts the Staff must clear (or refuse the request). |

### POST /api/staff/gate-requests/{requestId}/refuse

Refuses the request; the reason is shown to the customer.

**Access:** Staff, Manager, Admin (on shift)

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `requestId` | path | integer (int64) | yes |  |

**Body** (`application/json`): `RefuseGateRequestModel`

Staff refused the request; the reason is shown to the customer.

| Field | Type | Description |
| --- | --- | --- |
| `reason` | string |  |

**Returns:** `ApiResult<GateRequestModel>` → `result` is [GateRequestModel](#model-gaterequestmodel)

A check-in or check-out request, with everything the Staff needs to decide at the lane.

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer (int64) |  |
| `isSimulated` | boolean | A walk-in the Admin parking simulation sent to the entry lane (no booking, no account). |
| `kind` | string |  |
| `status` | string |  |
| `parkingLotId` | integer |  |
| `lotName` | string |  |
| `plateNumber` | string |  |
| `vehicleLabel` | string | Brand and model, e.g. "Toyota Camry". |
| `vehicleColor` | string |  |
| `paintColor` | string | Colour the 3D gate cameras and lot map paint this vehicle: registered, or picked from the plate (see VehiclePaint). |
| `vehicleTypeId` | integer, nullable |  |
| `vehicleTypeName` | string |  |
| `customerName` | string |  |
| `customerPhone` | string |  |
| `reservationId` | integer (int64), nullable |  |
| `reservationCode` | string |  |
| `reservationStatus` | string |  |
| `arrivalTime` | string (date-time, UTC), nullable |  |
| `checkInFrom` | string (date-time, UTC), nullable |  |
| `checkInUntil` | string (date-time, UTC), nullable |  |
| `slotCode` | string |  |
| `sessionId` | integer (int64), nullable |  |
| `sessionCode` | string |  |
| `sessionStatus` | string |  |
| `entryTime` | string (date-time, UTC), nullable |  |
| `paidAmount` | number | Paid so far on the session (check-out). |
| `exitWindowEndsAt` | string (date-time, UTC), nullable | Paid: the vehicle may leave until then. |
| `problem` | string | Why the barrier would not open right now (booking outside its window, fee still due...), or null. Staff can still try; the gate rules decide. |
| `createdAt` | string (date-time, UTC) |  |
| `handledAt` | string (date-time, UTC), nullable |  |
| `note` | string |  |

### GET /api/staff/lots

The lot the Staff works at, as assigned by their Manager; empty when unassigned.

**Access:** Staff

**Returns:** `ApiResult<IEnumerable<AssignedParkingLotModel>>` → `result` is array of [AssignedParkingLotModel](#model-assignedparkinglotmodel)

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer |  |
| `code` | string |  |
| `name` | string |  |

### GET /api/staff/lots/{lotId}/cash-drawer

The signed-in Staff's cash drawer at the lot: float, cash taken and the running cash total.

**Access:** Staff, Manager, Admin (on shift)

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `lotId` | path | integer (int32) | yes |  |

**Returns:** `ApiResult<CashDrawerModel>` → `result` is [CashDrawerModel](#model-cashdrawermodel)

A Staff cash drawer: the float, the cash taken and the running cash total.

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer (int64), nullable | Null when no drawer is open yet today (Status NotOpened). |
| `parkingLotId` | integer |  |
| `staffUserId` | string |  |
| `staffName` | string |  |
| `businessDate` | string (date, yyyy-MM-dd) |  |
| `closeNo` | integer |  |
| `status` | string | NotOpened, Open, Closed or Confirmed (HasDifference only on drawers closed with a count, before 2026-11-15). |
| `openedAt` | string (date-time, UTC), nullable |  |
| `floatTotal` | number |  |
| `cashCollected` | number | Cash fees this Staff recorded while the drawer was open (the change given back is not kept). |
| `cashPayments` | integer |  |
| `cashTotal` | number | Cash in the drawer: float + cash collected + approved top-ups. Live while open, frozen at the close. |
| `countedTotal` | number, nullable | Only on drawers closed with a banknote count (before 2026-11-15). |
| `difference` | number, nullable | Counted − expected on those older drawers; negative when cash was missing. |
| `differenceReason` | string |  |
| `closedAt` | string (date-time, UTC), nullable |  |
| `confirmedBy` | string |  |
| `confirmedByName` | string |  |
| `confirmedAt` | string (date-time, UTC), nullable |  |
| `confirmNote` | string |  |
| `defaultFloat` | number | The standard float a drawer opened by the system starts with, in VND. |
| `topUpTotal` | number | Cash the Manager approved into this drawer (already in CashTotal). |
| `topUps` | array of [CashTopUpModel](#model-cashtopupmodel) | Every request for more cash made for this drawer, newest first. |

### POST /api/staff/lots/{lotId}/cash-drawer/open

Opens the drawer with the float the Staff starts with (the standard float when none is given).

**Access:** Staff, Manager, Admin (on shift)

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `lotId` | path | integer (int32) | yes |  |

**Body** (`application/json`): `OpenCashDrawerModel`

Opens the Staff's cash drawer with the cash they start with (the float).

| Field | Type | Description |
| --- | --- | --- |
| `float` | number, nullable | The float in VND; the standard float (8,880,000 VND) when left out. |

**Returns:** `ApiResult<CashDrawerModel>` → `result` is [CashDrawerModel](#model-cashdrawermodel)

A Staff cash drawer: the float, the cash taken and the running cash total.

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer (int64), nullable | Null when no drawer is open yet today (Status NotOpened). |
| `parkingLotId` | integer |  |
| `staffUserId` | string |  |
| `staffName` | string |  |
| `businessDate` | string (date, yyyy-MM-dd) |  |
| `closeNo` | integer |  |
| `status` | string | NotOpened, Open, Closed or Confirmed (HasDifference only on drawers closed with a count, before 2026-11-15). |
| `openedAt` | string (date-time, UTC), nullable |  |
| `floatTotal` | number |  |
| `cashCollected` | number | Cash fees this Staff recorded while the drawer was open (the change given back is not kept). |
| `cashPayments` | integer |  |
| `cashTotal` | number | Cash in the drawer: float + cash collected + approved top-ups. Live while open, frozen at the close. |
| `countedTotal` | number, nullable | Only on drawers closed with a banknote count (before 2026-11-15). |
| `difference` | number, nullable | Counted − expected on those older drawers; negative when cash was missing. |
| `differenceReason` | string |  |
| `closedAt` | string (date-time, UTC), nullable |  |
| `confirmedBy` | string |  |
| `confirmedByName` | string |  |
| `confirmedAt` | string (date-time, UTC), nullable |  |
| `confirmNote` | string |  |
| `defaultFloat` | number | The standard float a drawer opened by the system starts with, in VND. |
| `topUpTotal` | number | Cash the Manager approved into this drawer (already in CashTotal). |
| `topUps` | array of [CashTopUpModel](#model-cashtopupmodel) | Every request for more cash made for this drawer, newest first. |

### POST /api/staff/lots/{lotId}/cash-drawer/close

Hands the drawer in with the cash total the system kept (nothing is counted); the next drawer opens at once.

**Access:** Staff, Manager, Admin · allowed after the shift ends

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `lotId` | path | integer (int32) | yes |  |

**Returns:** `ApiResult<CashDrawerModel>` → `result` is [CashDrawerModel](#model-cashdrawermodel)

A Staff cash drawer: the float, the cash taken and the running cash total.

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer (int64), nullable | Null when no drawer is open yet today (Status NotOpened). |
| `parkingLotId` | integer |  |
| `staffUserId` | string |  |
| `staffName` | string |  |
| `businessDate` | string (date, yyyy-MM-dd) |  |
| `closeNo` | integer |  |
| `status` | string | NotOpened, Open, Closed or Confirmed (HasDifference only on drawers closed with a count, before 2026-11-15). |
| `openedAt` | string (date-time, UTC), nullable |  |
| `floatTotal` | number |  |
| `cashCollected` | number | Cash fees this Staff recorded while the drawer was open (the change given back is not kept). |
| `cashPayments` | integer |  |
| `cashTotal` | number | Cash in the drawer: float + cash collected + approved top-ups. Live while open, frozen at the close. |
| `countedTotal` | number, nullable | Only on drawers closed with a banknote count (before 2026-11-15). |
| `difference` | number, nullable | Counted − expected on those older drawers; negative when cash was missing. |
| `differenceReason` | string |  |
| `closedAt` | string (date-time, UTC), nullable |  |
| `confirmedBy` | string |  |
| `confirmedByName` | string |  |
| `confirmedAt` | string (date-time, UTC), nullable |  |
| `confirmNote` | string |  |
| `defaultFloat` | number | The standard float a drawer opened by the system starts with, in VND. |
| `topUpTotal` | number | Cash the Manager approved into this drawer (already in CashTotal). |
| `topUps` | array of [CashTopUpModel](#model-cashtopupmodel) | Every request for more cash made for this drawer, newest first. |

### POST /api/staff/lots/{lotId}/cash-drawer/top-ups

Asks the lot's Manager for an amount of cash to add to the open drawer (one waiting request at a time).

**Access:** Staff, Manager, Admin (on shift)

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `lotId` | path | integer (int32) | yes |  |

**Body** (`application/json`): `RequestCashTopUpModel`

The Staff asks the Manager for cash to add to their open drawer.

| Field | Type | Description |
| --- | --- | --- |
| `amount` | number | The amount in VND. |
| `reason` | string | Optional, e.g. "Small notes for change: 10,000 and 20,000". |

**Returns:** `ApiResult<CashTopUpModel>` → `result` is [CashTopUpModel](#model-cashtopupmodel)

A request for more cash in a Staff cash drawer.

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer (int64) |  |
| `parkingLotId` | integer |  |
| `drawerId` | integer (int64) |  |
| `closeNo` | integer |  |
| `staffUserId` | string |  |
| `staffName` | string |  |
| `total` | number |  |
| `reason` | string |  |
| `status` | string | Pending, Approved, Rejected or Cancelled. |
| `createdAt` | string (date-time, UTC) |  |
| `decidedBy` | string |  |
| `decidedByName` | string |  |
| `decidedAt` | string (date-time, UTC), nullable |  |
| `decisionNote` | string |  |
| `drawerOpen` | boolean | The drawer is still open, so the cash can still go into it. |

### POST /api/staff/lots/{lotId}/cash-drawer/top-ups/{id}/cancel

Withdraws one's own request before the Manager decides.

**Access:** Staff, Manager, Admin (on shift)

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `lotId` | path | integer (int32) | yes |  |
| `id` | path | integer (int64) | yes |  |

**Returns:** `ApiResult<CashTopUpModel>` → `result` is [CashTopUpModel](#model-cashtopupmodel)

A request for more cash in a Staff cash drawer.

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer (int64) |  |
| `parkingLotId` | integer |  |
| `drawerId` | integer (int64) |  |
| `closeNo` | integer |  |
| `staffUserId` | string |  |
| `staffName` | string |  |
| `total` | number |  |
| `reason` | string |  |
| `status` | string | Pending, Approved, Rejected or Cancelled. |
| `createdAt` | string (date-time, UTC) |  |
| `decidedBy` | string |  |
| `decidedByName` | string |  |
| `decidedAt` | string (date-time, UTC), nullable |  |
| `decisionNote` | string |  |
| `drawerOpen` | boolean | The drawer is still open, so the cash can still go into it. |

### GET /api/staff/lots/{lotId}/gates

Entry and exit lanes of the lot.

**Access:** Staff, Manager, Admin (on shift)

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `lotId` | path | integer (int32) | yes |  |

**Returns:** `ApiResult<IReadOnlyList<GateResponseModel>>` → `result` is array of [GateResponseModel](#model-gateresponsemodel)

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer |  |
| `code` | string |  |
| `name` | string |  |
| `direction` | string | "In", "Out" or "Both". |

### GET /api/staff/lots/{lotId}/zone-counters

Zone Counters of the lot.

**Access:** Staff, Manager, Admin (on shift)

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `lotId` | path | integer (int32) | yes |  |

**Returns:** `ApiResult<IReadOnlyList<ZoneCounterModel>>` → `result` is array of [ZoneCounterModel](#model-zonecountermodel)

| Field | Type | Description |
| --- | --- | --- |
| `zoneId` | integer |  |
| `zoneCode` | string |  |
| `zoneName` | string |  |
| `vehicleTypeId` | integer, nullable |  |
| `totalCapacity` | integer |  |
| `occupiedSpaces` | integer |  |
| `availableSpaces` | integer |  |

### GET /api/staff/lots/{lotId}/sessions

Open sessions (default) or sessions with a status; optional plate filter.

**Access:** Staff, Manager, Admin (on shift)

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `lotId` | path | integer (int32) | yes |  |
| `status` | query | string | no |  |
| `plate` | query | string | no |  |

**Returns:** `ApiResult<IReadOnlyList<SessionResponseModel>>` → `result` is array of [SessionResponseModel](#model-sessionresponsemodel)

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer (int64) |  |
| `code` | string |  |
| `parkingLotId` | integer |  |
| `status` | string |  |
| `sessionType` | string |  |
| `plateNumber` | string |  |
| `hasPlate` | boolean |  |
| `vehicleTypeId` | integer, nullable |  |
| `vehicleTypeName` | string |  |
| `paintColor` | string | Colour the 3D gate cameras and lot map paint this vehicle: registered, or picked from the plate (see VehiclePaint). |
| `entryTime` | string (date-time, UTC) |  |
| `entryConfirmedAt` | string (date-time, UTC), nullable |  |
| `entryGateId` | integer |  |
| `zoneId` | integer, nullable |  |
| `zoneName` | string |  |
| `slotId` | integer, nullable |  |
| `slotCode` | string |  |
| `reservationId` | integer (int64), nullable |  |
| `reservationCode` | string |  |
| `isCustomerAccount` | boolean |  |
| `paidAmount` | number |  |
| `finalFee` | number |  |
| `exitWindowEndsAt` | string (date-time, UTC), nullable |  |
| `exitTime` | string (date-time, UTC), nullable |  |
| `isManualEntry` | boolean |  |
| `noPlateReason` | string |  |
| `isLostTicket` | boolean |  |
| `lostTicketStatus` | string | Latest lost-ticket case: Pending, Approved or Rejected; null without a case (or an old one with no status). |
| `lostTicketReportedBy` | string | User id of who reported the latest lost-ticket case; that account cannot decide it. |
| `lostTicketReportedAt` | string (date-time, UTC), nullable |  |
| `lostTicketReason` | string | Why the ticket was reported lost (what the Staff checked). |
| `lostTicketApprovalMode` | string | Who has to decide the open case: Staff (papers uploaded), Manager, or Conditional once approved on the spot. |
| `lostTicketHasPapers` | boolean | The Staff uploaded the Citizen ID and registration photos for the latest case. |
| `lostTicketDecisionNote` | string | The Manager's remarks or rejection reason. |
| `plateMismatch` | boolean |  |
| `isOverdue` | boolean |  |
| `zeroFeeReason` | string |  |
| `overrideNote` | string |  |
| `penaltyReason` | string | WrongBay or Overstay when Staff towed the vehicle out of a booked bay; null otherwise. |
| `penaltyFee` | number | Penalty owed at check-out for the tow (0 when it never was towed). |
| `relocatedAt` | string (date-time, UTC), nullable |  |

### GET /api/staff/lots/{lotId}/sessions/history

Parking session history for an authorised lot, newest entry first.

**Access:** Staff, Manager, Admin (on shift)

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `lotId` | path | integer (int32) | yes |  |
| `plate` | query | string | no |  |
| `page` | query | integer (int32) | no |  |
| `pageSize` | query | integer (int32) | no |  |
| `orderBy` | query | string | no |  |

**Returns:** `ApiResult<StaffSessionHistoryPageModel>` → `result` is [StaffSessionHistoryPageModel](#model-staffsessionhistorypagemodel)

| Field | Type | Description |
| --- | --- | --- |
| `items` | array of [SessionResponseModel](#model-sessionresponsemodel) |  |
| `page` | integer |  |
| `pageSize` | integer |  |
| `totalCount` | integer |  |

### GET /api/staff/lots/{lotId}/payments

Parking-fee payments taken at an authorised lot, newest first; method=Cash, Wallet, VNPay or MoMo keeps that method only.

**Access:** Staff, Manager, Admin (on shift)

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `lotId` | path | integer (int32) | yes |  |
| `method` | query | string | no |  |
| `plate` | query | string | no |  |
| `page` | query | integer (int32) | no |  |
| `pageSize` | query | integer (int32) | no |  |

**Returns:** `ApiResult<StaffPaymentHistoryPageModel>` → `result` is [StaffPaymentHistoryPageModel](#model-staffpaymenthistorypagemodel)

A page of a lot's payment history, newest first.

| Field | Type | Description |
| --- | --- | --- |
| `items` | array of [StaffPaymentHistoryItemModel](#model-staffpaymenthistoryitemmodel) |  |
| `page` | integer |  |
| `pageSize` | integer |  |
| `totalCount` | integer |  |

### GET /api/staff/lots/{lotId}/sessions/lookup

Exit lane: find the open session by plate, ticket QR or session code.

**Access:** Staff, Manager, Admin (on shift)

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `lotId` | path | integer (int32) | yes |  |
| `plate` | query | string | no |  |
| `ticket` | query | string | no |  |
| `code` | query | string | no |  |

**Returns:** `ApiResult<SessionResponseModel>` → `result` is [SessionResponseModel](#model-sessionresponsemodel)

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer (int64) |  |
| `code` | string |  |
| `parkingLotId` | integer |  |
| `status` | string |  |
| `sessionType` | string |  |
| `plateNumber` | string |  |
| `hasPlate` | boolean |  |
| `vehicleTypeId` | integer, nullable |  |
| `vehicleTypeName` | string |  |
| `paintColor` | string | Colour the 3D gate cameras and lot map paint this vehicle: registered, or picked from the plate (see VehiclePaint). |
| `entryTime` | string (date-time, UTC) |  |
| `entryConfirmedAt` | string (date-time, UTC), nullable |  |
| `entryGateId` | integer |  |
| `zoneId` | integer, nullable |  |
| `zoneName` | string |  |
| `slotId` | integer, nullable |  |
| `slotCode` | string |  |
| `reservationId` | integer (int64), nullable |  |
| `reservationCode` | string |  |
| `isCustomerAccount` | boolean |  |
| `paidAmount` | number |  |
| `finalFee` | number |  |
| `exitWindowEndsAt` | string (date-time, UTC), nullable |  |
| `exitTime` | string (date-time, UTC), nullable |  |
| `isManualEntry` | boolean |  |
| `noPlateReason` | string |  |
| `isLostTicket` | boolean |  |
| `lostTicketStatus` | string | Latest lost-ticket case: Pending, Approved or Rejected; null without a case (or an old one with no status). |
| `lostTicketReportedBy` | string | User id of who reported the latest lost-ticket case; that account cannot decide it. |
| `lostTicketReportedAt` | string (date-time, UTC), nullable |  |
| `lostTicketReason` | string | Why the ticket was reported lost (what the Staff checked). |
| `lostTicketApprovalMode` | string | Who has to decide the open case: Staff (papers uploaded), Manager, or Conditional once approved on the spot. |
| `lostTicketHasPapers` | boolean | The Staff uploaded the Citizen ID and registration photos for the latest case. |
| `lostTicketDecisionNote` | string | The Manager's remarks or rejection reason. |
| `plateMismatch` | boolean |  |
| `isOverdue` | boolean |  |
| `zeroFeeReason` | string |  |
| `overrideNote` | string |  |
| `penaltyReason` | string | WrongBay or Overstay when Staff towed the vehicle out of a booked bay; null otherwise. |
| `penaltyFee` | number | Penalty owed at check-out for the tow (0 when it never was towed). |
| `relocatedAt` | string (date-time, UTC), nullable |  |

### GET /api/staff/lots/{lotId}/reservations

Today's and upcoming reservations of the lot.

**Access:** Staff, Manager, Admin (on shift)

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `lotId` | path | integer (int32) | yes |  |
| `status` | query | string | no |  |
| `from` | query | string (date-time) | no |  |
| `to` | query | string (date-time) | no |  |

**Returns:** `ApiResult<IReadOnlyList<ReservationResponseModel>>` → `result` is array of [ReservationResponseModel](#model-reservationresponsemodel)

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer (int64) |  |
| `code` | string |  |
| `status` | string |  |
| `parkingLotId` | integer |  |
| `parkingLotName` | string |  |
| `parkingLotAddress` | string |  |
| `parkingLotDistrict` | string |  |
| `zoneId` | integer, nullable |  |
| `zoneName` | string |  |
| `slotId` | integer, nullable |  |
| `slotCode` | string |  |
| `vehicleId` | string (uuid) |  |
| `plateNumber` | string |  |
| `vehicleLabel` | string | Brand and model of the booked vehicle, e.g. "Toyota Camry". |
| `arrivalTime` | string (date-time, UTC) |  |
| `bookingMode` | string | "Scheduled" or "PayAsYouGo". |
| `departureTime` | string (date-time, UTC), nullable | Planned departure of a Scheduled booking (null for pay-as-you-go). |
| `isSlotHeld` | boolean | The bay is marked Reserved for this booking now (it is locked shortly before arrival). |
| `checkInFrom` | string (date-time, UTC) | Check-in window. |
| `checkInUntil` | string (date-time, UTC) |  |
| `depositAmount` | number |  |
| `hasDeposit` | boolean | False for a booking made without a deposit (shorter hold, nothing to pay or refund). |
| `holdMinutes` | integer | Minutes the slot is held after the arrival time: 30 with a deposit, 15 without. |
| `holdSeconds` | integer | The same hold in seconds (a simulated hold can be shorter than a minute). |
| `depositDueAt` | string (date-time, UTC), nullable | Pay the deposit before this or the reservation expires. |
| `refundAmount` | number |  |
| `cancelReason` | string |  |
| `cancelledBy` | string |  |
| `createdAt` | string (date-time, UTC) |  |
| `confirmedAt` | string (date-time, UTC), nullable |  |
| `canChange` | boolean | The arrival time / slot can still be changed. |
| `canCancel` | boolean |  |
| `refundIfCancelledNow` | number | What a cancellation now would refund. |
| `pendingPayment` | [PaymentResponseModel](#model-paymentresponsemodel) | The open deposit payment, if one was started. |

### GET /api/staff/lots/{lotId}/reservations/lookup

Entry lane: the reservation behind a scanned QR, a typed code or, when the customer has no code, the vehicle's plate (QR, then code, then plate); returns the reservation code and the booked vehicle to fill the form.

**Access:** Staff, Manager, Admin (on shift)

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `lotId` | path | integer (int32) | yes |  |
| `code` | query | string | no |  |
| `qr` | query | string | no |  |
| `plate` | query | string | no |  |

**Returns:** `ApiResult<GateReservationLookupModel>` → `result` is [GateReservationLookupModel](#model-gatereservationlookupmodel)

What the entry lane shows once the Staff scans a reservation QR or types its code: the booking, the booked vehicle (to fill the plate and vehicle type) and whether it can check in right now.

| Field | Type | Description |
| --- | --- | --- |
| `reservation` | [ReservationResponseModel](#model-reservationresponsemodel) |  |
| `vehicleTypeId` | integer |  |
| `vehicleTypeName` | string |  |
| `vehicleBrand` | string |  |
| `vehicleModel` | string |  |
| `vehicleColor` | string |  |
| `customerName` | string |  |
| `canCheckIn` | boolean | True when the booking is confirmed, inside its check-in window and the vehicle is not parked anywhere. |
| `problem` | string | Why it cannot check in (null when it can). |
| `openSessionCode` | string | Open session of the booked vehicle, if it is already inside a lot. |

### POST /api/staff/lots/{lotId}/check-in

All gate checks; "Created" opens the barrier, "Blocked" lists what the Staff must resolve.

**Access:** Staff, Manager, Admin (on shift)

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `lotId` | path | integer (int32) | yes |  |

**Body** (`application/json`): `CheckInModel`

A vehicle at an entry lane. The lane gives the vehicle type; the plate comes from ANPR (with its confidence) or is typed by the Staff. Overrides are the Staff's decisions on the alerts of a previous attempt and need `OverrideReason`.

| Field | Type | Description |
| --- | --- | --- |
| `gateId` | integer, nullable |  |
| `plateNumber` | string |  |
| `noPlate` | boolean | The plate cannot be read or is missing: no ANPR, no duplicate-plate rule; ticket and photo only. |
| `noPlateReason` | string | Required with `NoPlate`: why the plate is unreadable or missing. Not a device failure (that is `IsManual`). |
| `vehicleTypeId` | integer, nullable | Vehicle type of the lane; defaults to the reservation's vehicle. |
| `anprConfidence` | number, nullable | ANPR confidence 0..1 (or 0..100); null when typed by hand. |
| `plateConfirmed` | boolean | The Staff checked or corrected a low-confidence plate. |
| `reservationQr` | string | Scanned reservation QR (signed payload). |
| `reservationCode` | string | Reservation code typed by the Staff (phone flat or other check-in exceptions). |
| `ignoreReservation` | boolean | Enter as a walk-in even though a reservation matched (e.g. arrived early, 4.2.1). |
| `slotId` | integer, nullable | Optional bay picked on the 3D model for a walk-in. |
| `isManual` | boolean | Device failure: entry recorded by hand. |
| `manualReason` | string |  |
| `allowBlacklisted` | boolean |  |
| `allowWhenFull` | boolean |  |
| `allowPlateMismatch` | boolean |  |
| `overrideReason` | string |  |
| `imageUrl` | string |  |

**Returns:** `ApiResult<CheckInResultModel>` → `result` is [CheckInResultModel](#model-checkinresultmodel)

| Field | Type | Description |
| --- | --- | --- |
| `outcome` | string | "Created" (barrier opens, waiting for the sensor) or "Blocked". |
| `barrierOpen` | boolean |  |
| `alerts` | array of [GateAlertModel](#model-gatealertmodel) |  |
| `session` | [SessionResponseModel](#model-sessionresponsemodel) |  |
| `ticket` | string | Signed QR ticket for a Guest (lot code, entry time, lane). |

### GET /api/staff/lots/{lotId}/slots/{slotId}/session

The vehicle parked in a bay, for the 3D lot model's popup: customer type, plate, time parked, fee so far.

**Access:** Staff, Manager, Admin (on shift)

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `lotId` | path | integer (int32) | yes |  |
| `slotId` | path | integer (int32) | yes |  |

**Returns:** `ApiResult<BaySessionModel>` → `result` is [BaySessionModel](#model-baysessionmodel)

The vehicle parked in one bay, as Staff, Managers and Admins see it when they click the bay on the 3D lot model: who parked (customer account or walk-in), how long it has been there and the fee so far. Never served on a public endpoint: it carries the plate.

| Field | Type | Description |
| --- | --- | --- |
| `session` | [SessionResponseModel](#model-sessionresponsemodel) |  |
| `customerType` | string | "Member" (a customer account) or "Guest" (walk-in without an account). |
| `customerName` | string | Full name of the customer account; null for a guest. |
| `elapsedMinutes` | integer |  |
| `feeSoFar` | number, nullable | Parking fee so far (before the deposit and payments); null while it cannot be priced (lost-ticket case, still at the barrier). |
| `depositApplied` | number |  |
| `alreadyPaid` | number |  |
| `amountDue` | number, nullable | What paying now would cost; null when `FeeSoFar` is null. |

### GET /api/staff/lots/{lotId}/sessions/{sessionId}/parked

The same details by session id: a walk-in counted in its zone has no bay to look it up by.

**Access:** Staff, Manager, Admin (on shift)

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `lotId` | path | integer (int32) | yes |  |
| `sessionId` | path | integer (int64) | yes |  |

**Returns:** `ApiResult<BaySessionModel>` → `result` is [BaySessionModel](#model-baysessionmodel)

The vehicle parked in one bay, as Staff, Managers and Admins see it when they click the bay on the 3D lot model: who parked (customer account or walk-in), how long it has been there and the fee so far. Never served on a public endpoint: it carries the plate.

| Field | Type | Description |
| --- | --- | --- |
| `session` | [SessionResponseModel](#model-sessionresponsemodel) |  |
| `customerType` | string | "Member" (a customer account) or "Guest" (walk-in without an account). |
| `customerName` | string | Full name of the customer account; null for a guest. |
| `elapsedMinutes` | integer |  |
| `feeSoFar` | number, nullable | Parking fee so far (before the deposit and payments); null while it cannot be priced (lost-ticket case, still at the barrier). |
| `depositApplied` | number |  |
| `alreadyPaid` | number |  |
| `amountDue` | number, nullable | What paying now would cost; null when `FeeSoFar` is null. |

### GET /api/staff/sessions/{id}

One parking session with its fee, payments and photos.

**Access:** Staff, Manager, Admin (on shift)

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `id` | path | integer (int64) | yes |  |

**Returns:** `ApiResult<SessionResponseModel>` → `result` is [SessionResponseModel](#model-sessionresponsemodel)

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer (int64) |  |
| `code` | string |  |
| `parkingLotId` | integer |  |
| `status` | string |  |
| `sessionType` | string |  |
| `plateNumber` | string |  |
| `hasPlate` | boolean |  |
| `vehicleTypeId` | integer, nullable |  |
| `vehicleTypeName` | string |  |
| `paintColor` | string | Colour the 3D gate cameras and lot map paint this vehicle: registered, or picked from the plate (see VehiclePaint). |
| `entryTime` | string (date-time, UTC) |  |
| `entryConfirmedAt` | string (date-time, UTC), nullable |  |
| `entryGateId` | integer |  |
| `zoneId` | integer, nullable |  |
| `zoneName` | string |  |
| `slotId` | integer, nullable |  |
| `slotCode` | string |  |
| `reservationId` | integer (int64), nullable |  |
| `reservationCode` | string |  |
| `isCustomerAccount` | boolean |  |
| `paidAmount` | number |  |
| `finalFee` | number |  |
| `exitWindowEndsAt` | string (date-time, UTC), nullable |  |
| `exitTime` | string (date-time, UTC), nullable |  |
| `isManualEntry` | boolean |  |
| `noPlateReason` | string |  |
| `isLostTicket` | boolean |  |
| `lostTicketStatus` | string | Latest lost-ticket case: Pending, Approved or Rejected; null without a case (or an old one with no status). |
| `lostTicketReportedBy` | string | User id of who reported the latest lost-ticket case; that account cannot decide it. |
| `lostTicketReportedAt` | string (date-time, UTC), nullable |  |
| `lostTicketReason` | string | Why the ticket was reported lost (what the Staff checked). |
| `lostTicketApprovalMode` | string | Who has to decide the open case: Staff (papers uploaded), Manager, or Conditional once approved on the spot. |
| `lostTicketHasPapers` | boolean | The Staff uploaded the Citizen ID and registration photos for the latest case. |
| `lostTicketDecisionNote` | string | The Manager's remarks or rejection reason. |
| `plateMismatch` | boolean |  |
| `isOverdue` | boolean |  |
| `zeroFeeReason` | string |  |
| `overrideNote` | string |  |
| `penaltyReason` | string | WrongBay or Overstay when Staff towed the vehicle out of a booked bay; null otherwise. |
| `penaltyFee` | number | Penalty owed at check-out for the tow (0 when it never was towed). |
| `relocatedAt` | string (date-time, UTC), nullable |  |

### POST /api/staff/sessions/{id}/entry-confirm

Loop sensor: the vehicle passed the entry barrier, the session is now valid.

**Access:** Staff, Manager, Admin (on shift)

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `id` | path | integer (int64) | yes |  |

**Returns:** `ApiResult<SessionResponseModel>` → `result` is [SessionResponseModel](#model-sessionresponsemodel)

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer (int64) |  |
| `code` | string |  |
| `parkingLotId` | integer |  |
| `status` | string |  |
| `sessionType` | string |  |
| `plateNumber` | string |  |
| `hasPlate` | boolean |  |
| `vehicleTypeId` | integer, nullable |  |
| `vehicleTypeName` | string |  |
| `paintColor` | string | Colour the 3D gate cameras and lot map paint this vehicle: registered, or picked from the plate (see VehiclePaint). |
| `entryTime` | string (date-time, UTC) |  |
| `entryConfirmedAt` | string (date-time, UTC), nullable |  |
| `entryGateId` | integer |  |
| `zoneId` | integer, nullable |  |
| `zoneName` | string |  |
| `slotId` | integer, nullable |  |
| `slotCode` | string |  |
| `reservationId` | integer (int64), nullable |  |
| `reservationCode` | string |  |
| `isCustomerAccount` | boolean |  |
| `paidAmount` | number |  |
| `finalFee` | number |  |
| `exitWindowEndsAt` | string (date-time, UTC), nullable |  |
| `exitTime` | string (date-time, UTC), nullable |  |
| `isManualEntry` | boolean |  |
| `noPlateReason` | string |  |
| `isLostTicket` | boolean |  |
| `lostTicketStatus` | string | Latest lost-ticket case: Pending, Approved or Rejected; null without a case (or an old one with no status). |
| `lostTicketReportedBy` | string | User id of who reported the latest lost-ticket case; that account cannot decide it. |
| `lostTicketReportedAt` | string (date-time, UTC), nullable |  |
| `lostTicketReason` | string | Why the ticket was reported lost (what the Staff checked). |
| `lostTicketApprovalMode` | string | Who has to decide the open case: Staff (papers uploaded), Manager, or Conditional once approved on the spot. |
| `lostTicketHasPapers` | boolean | The Staff uploaded the Citizen ID and registration photos for the latest case. |
| `lostTicketDecisionNote` | string | The Manager's remarks or rejection reason. |
| `plateMismatch` | boolean |  |
| `isOverdue` | boolean |  |
| `zeroFeeReason` | string |  |
| `overrideNote` | string |  |
| `penaltyReason` | string | WrongBay or Overstay when Staff towed the vehicle out of a booked bay; null otherwise. |
| `penaltyFee` | number | Penalty owed at check-out for the tow (0 when it never was towed). |
| `relocatedAt` | string (date-time, UTC), nullable |  |

### POST /api/staff/sessions/{id}/quote

Fee request at the exit lane or counter: deposit deducted, Exit Window checked.

**Access:** Staff, Manager, Admin (on shift)

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `id` | path | integer (int64) | yes |  |

**Body** (`application/json`): `CheckoutQuoteRequestModel`

Ask for the fee at a payment point (exit lane, counter or app): the session becomes "Chờ thanh toán".

| Field | Type | Description |
| --- | --- | --- |
| `gateId` | integer, nullable |  |
| `plateNumber` | string | Plate read at the exit, compared with the entry plate. |
| `anprConfidence` | number, nullable |  |

**Returns:** `ApiResult<CheckoutQuoteModel>` → `result` is [CheckoutQuoteModel](#model-checkoutquotemodel)

| Field | Type | Description |
| --- | --- | --- |
| `session` | [SessionResponseModel](#model-sessionresponsemodel) |  |
| `durationMinutes` | integer |  |
| `fee` | number |  |
| `lostTicketFee` | number |  |
| `exitWindowLateFee` | number |  |
| `penaltyFee` | number | Penalty of a vehicle towed out of a booked bay (0 when it never was). |
| `penaltyReason` | string | WrongBay or Overstay when the vehicle was towed; null otherwise. |
| `depositApplied` | number |  |
| `alreadyPaid` | number |  |
| `amountDue` | number |  |
| `depositRefund` | number | Residual deposit refunded at check-out. |
| `zeroFeeReason` | string |  |
| `canOpenBarrier` | boolean | Paid (or 0 VND) and the plates match: the barrier may open. |
| `alerts` | array of [GateAlertModel](#model-gatealertmodel) |  |
| `days` | array of [FeeDayModel](#model-feedaymodel) |  |
| `pricingRuleId` | integer, nullable | PricingRule id/version, or null for the configured default tariff. |
| `pricingRuleVersion` | integer, nullable |  |

### POST /api/staff/sessions/{id}/cancel-payment

Cancels the open payment request of a session at the exit lane.

**Access:** Staff, Manager, Admin (on shift)

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `id` | path | integer (int64) | yes |  |

**Returns:** `ApiResult<SessionResponseModel>` → `result` is [SessionResponseModel](#model-sessionresponsemodel)

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer (int64) |  |
| `code` | string |  |
| `parkingLotId` | integer |  |
| `status` | string |  |
| `sessionType` | string |  |
| `plateNumber` | string |  |
| `hasPlate` | boolean |  |
| `vehicleTypeId` | integer, nullable |  |
| `vehicleTypeName` | string |  |
| `paintColor` | string | Colour the 3D gate cameras and lot map paint this vehicle: registered, or picked from the plate (see VehiclePaint). |
| `entryTime` | string (date-time, UTC) |  |
| `entryConfirmedAt` | string (date-time, UTC), nullable |  |
| `entryGateId` | integer |  |
| `zoneId` | integer, nullable |  |
| `zoneName` | string |  |
| `slotId` | integer, nullable |  |
| `slotCode` | string |  |
| `reservationId` | integer (int64), nullable |  |
| `reservationCode` | string |  |
| `isCustomerAccount` | boolean |  |
| `paidAmount` | number |  |
| `finalFee` | number |  |
| `exitWindowEndsAt` | string (date-time, UTC), nullable |  |
| `exitTime` | string (date-time, UTC), nullable |  |
| `isManualEntry` | boolean |  |
| `noPlateReason` | string |  |
| `isLostTicket` | boolean |  |
| `lostTicketStatus` | string | Latest lost-ticket case: Pending, Approved or Rejected; null without a case (or an old one with no status). |
| `lostTicketReportedBy` | string | User id of who reported the latest lost-ticket case; that account cannot decide it. |
| `lostTicketReportedAt` | string (date-time, UTC), nullable |  |
| `lostTicketReason` | string | Why the ticket was reported lost (what the Staff checked). |
| `lostTicketApprovalMode` | string | Who has to decide the open case: Staff (papers uploaded), Manager, or Conditional once approved on the spot. |
| `lostTicketHasPapers` | boolean | The Staff uploaded the Citizen ID and registration photos for the latest case. |
| `lostTicketDecisionNote` | string | The Manager's remarks or rejection reason. |
| `plateMismatch` | boolean |  |
| `isOverdue` | boolean |  |
| `zeroFeeReason` | string |  |
| `overrideNote` | string |  |
| `penaltyReason` | string | WrongBay or Overstay when Staff towed the vehicle out of a booked bay; null otherwise. |
| `penaltyFee` | number | Penalty owed at check-out for the tow (0 when it never was towed). |
| `relocatedAt` | string (date-time, UTC), nullable |  |

### POST /api/staff/sessions/{id}/payments/cash

Records a cash payment for the session at the exit lane or counter.

**Access:** Staff, Manager, Admin (on shift)

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `id` | path | integer (int64) | yes |  |

**Body** (`application/json`): `CashPaymentModel`

Cash taken at the exit lane or the counter.

| Field | Type | Description |
| --- | --- | --- |
| `amount` | number | Money received; must cover the amount due (change is given back, only the due amount is recorded). |
| `prepaid` | boolean | True when paid at a counter/kiosk before driving to the exit: opens an Exit Window. |

**Returns:** `ApiResult<PaymentResponseModel>` → `result` is [PaymentResponseModel](#model-paymentresponsemodel)

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer (int64) |  |
| `code` | string |  |
| `provider` | string | "VNPay", "MoMo" or null for cash. |
| `method` | string |  |
| `purpose` | string |  |
| `channel` | string |  |
| `amount` | number |  |
| `status` | string |  |
| `payUrl` | string | Hosted payment page to redirect to (or show as a QR at the lane). |
| `qrCode` | string | What to encode in a QR for the customer to scan: MoMo's own app QR when the gateway gave one, otherwise the pay page (`PayUrl`). |
| `expiresAt` | string (date-time, UTC), nullable |  |
| `createdAt` | string (date-time, UTC) |  |
| `paidAt` | string (date-time, UTC), nullable |  |
| `reservationId` | integer (int64), nullable |  |
| `sessionId` | integer (int64), nullable |  |
| `refundedAmount` | number |  |
| `refundOfPaymentId` | integer (int64), nullable |  |
| `message` | string |  |
| `exitPass` | string | Signed Exit Pass after an app/kiosk prepayment, for gates that are offline. |
| `exitWindowEndsAt` | string (date-time, UTC), nullable |  |
| `callbackDeadline` | string (date-time, UTC), nullable | When the Staff may switch to another method if no callback came. |

### POST /api/staff/sessions/{id}/payments/online

Dynamic QR (VNPay / MoMo) at the lane for a Guest; show payUrl as a QR code.

**Access:** Staff, Manager, Admin (on shift)

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `id` | path | integer (int64) | yes |  |

**Body** (`application/json`): `LanePaymentModel`

Online payment started by the Staff at a lane (dynamic QR for a Guest).

| Field | Type | Description |
| --- | --- | --- |
| `provider` | string |  |
| `prepaid` | boolean | Paid at a counter/kiosk before driving to the exit: opens an Exit Window. |

**Returns:** `ApiResult<PaymentResponseModel>` → `result` is [PaymentResponseModel](#model-paymentresponsemodel)

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer (int64) |  |
| `code` | string |  |
| `provider` | string | "VNPay", "MoMo" or null for cash. |
| `method` | string |  |
| `purpose` | string |  |
| `channel` | string |  |
| `amount` | number |  |
| `status` | string |  |
| `payUrl` | string | Hosted payment page to redirect to (or show as a QR at the lane). |
| `qrCode` | string | What to encode in a QR for the customer to scan: MoMo's own app QR when the gateway gave one, otherwise the pay page (`PayUrl`). |
| `expiresAt` | string (date-time, UTC), nullable |  |
| `createdAt` | string (date-time, UTC) |  |
| `paidAt` | string (date-time, UTC), nullable |  |
| `reservationId` | integer (int64), nullable |  |
| `sessionId` | integer (int64), nullable |  |
| `refundedAmount` | number |  |
| `refundOfPaymentId` | integer (int64), nullable |  |
| `message` | string |  |
| `exitPass` | string | Signed Exit Pass after an app/kiosk prepayment, for gates that are offline. |
| `exitWindowEndsAt` | string (date-time, UTC), nullable |  |
| `callbackDeadline` | string (date-time, UTC), nullable | When the Staff may switch to another method if no callback came. |

### POST /api/staff/sessions/{id}/check-out

The vehicle passes the exit barrier (paid or 0 VND).

**Access:** Staff, Manager, Admin (on shift)

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `id` | path | integer (int64) | yes |  |

**Body** (`application/json`): `CheckoutModel`

The vehicle passes the exit barrier.

| Field | Type | Description |
| --- | --- | --- |
| `gateId` | integer, nullable |  |
| `plateNumber` | string |  |
| `photoChecked` | boolean | The Staff compared entry and exit photos (required for vehicles without a plate). |
| `allowPlateMismatch` | boolean |  |
| `overrideReason` | string |  |
| `isManual` | boolean |  |
| `manualReason` | string |  |

**Returns:** `ApiResult<CheckoutResultModel>` → `result` is [CheckoutResultModel](#model-checkoutresultmodel)

| Field | Type | Description |
| --- | --- | --- |
| `session` | [SessionResponseModel](#model-sessionresponsemodel) |  |
| `barrierOpen` | boolean |  |
| `depositRefund` | number |  |
| `alerts` | array of [GateAlertModel](#model-gatealertmodel) |  |

### POST /api/staff/sessions/{id}/lost-ticket/papers

Lost ticket with the driver's Citizen ID and registration photos; the Staff then approves or refuses it.

**Access:** Staff, Manager, Admin (on shift)

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `id` | path | integer (int64) | yes |  |

**Body** (`multipart/form-data`):

| Field | Type | Required |
| --- | --- | --- |
| `reason` | string | no |
| `citizenId` | file | no |
| `registration` | file | no |

**Returns:** `ApiResult<SessionResponseModel>` → `result` is [SessionResponseModel](#model-sessionresponsemodel)

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer (int64) |  |
| `code` | string |  |
| `parkingLotId` | integer |  |
| `status` | string |  |
| `sessionType` | string |  |
| `plateNumber` | string |  |
| `hasPlate` | boolean |  |
| `vehicleTypeId` | integer, nullable |  |
| `vehicleTypeName` | string |  |
| `paintColor` | string | Colour the 3D gate cameras and lot map paint this vehicle: registered, or picked from the plate (see VehiclePaint). |
| `entryTime` | string (date-time, UTC) |  |
| `entryConfirmedAt` | string (date-time, UTC), nullable |  |
| `entryGateId` | integer |  |
| `zoneId` | integer, nullable |  |
| `zoneName` | string |  |
| `slotId` | integer, nullable |  |
| `slotCode` | string |  |
| `reservationId` | integer (int64), nullable |  |
| `reservationCode` | string |  |
| `isCustomerAccount` | boolean |  |
| `paidAmount` | number |  |
| `finalFee` | number |  |
| `exitWindowEndsAt` | string (date-time, UTC), nullable |  |
| `exitTime` | string (date-time, UTC), nullable |  |
| `isManualEntry` | boolean |  |
| `noPlateReason` | string |  |
| `isLostTicket` | boolean |  |
| `lostTicketStatus` | string | Latest lost-ticket case: Pending, Approved or Rejected; null without a case (or an old one with no status). |
| `lostTicketReportedBy` | string | User id of who reported the latest lost-ticket case; that account cannot decide it. |
| `lostTicketReportedAt` | string (date-time, UTC), nullable |  |
| `lostTicketReason` | string | Why the ticket was reported lost (what the Staff checked). |
| `lostTicketApprovalMode` | string | Who has to decide the open case: Staff (papers uploaded), Manager, or Conditional once approved on the spot. |
| `lostTicketHasPapers` | boolean | The Staff uploaded the Citizen ID and registration photos for the latest case. |
| `lostTicketDecisionNote` | string | The Manager's remarks or rejection reason. |
| `plateMismatch` | boolean |  |
| `isOverdue` | boolean |  |
| `zeroFeeReason` | string |  |
| `overrideNote` | string |  |
| `penaltyReason` | string | WrongBay or Overstay when Staff towed the vehicle out of a booked bay; null otherwise. |
| `penaltyFee` | number | Penalty owed at check-out for the tow (0 when it never was towed). |
| `relocatedAt` | string (date-time, UTC), nullable |  |

### POST /api/staff/sessions/{id}/lost-ticket/review

The Staff compared the papers with the vehicle: approve (fine on the bill, vehicle stays) or refuse.

**Access:** Staff, Manager, Admin (on shift)

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `id` | path | integer (int64) | yes |  |

**Body** (`application/json`): `LostTicketReviewModel`

The Staff's decision after comparing the papers with the vehicle.

| Field | Type | Description |
| --- | --- | --- |
| `approve` | boolean |  |
| `note` | string | Required when refusing. |

**Returns:** `ApiResult<SessionResponseModel>` → `result` is [SessionResponseModel](#model-sessionresponsemodel)

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer (int64) |  |
| `code` | string |  |
| `parkingLotId` | integer |  |
| `status` | string |  |
| `sessionType` | string |  |
| `plateNumber` | string |  |
| `hasPlate` | boolean |  |
| `vehicleTypeId` | integer, nullable |  |
| `vehicleTypeName` | string |  |
| `paintColor` | string | Colour the 3D gate cameras and lot map paint this vehicle: registered, or picked from the plate (see VehiclePaint). |
| `entryTime` | string (date-time, UTC) |  |
| `entryConfirmedAt` | string (date-time, UTC), nullable |  |
| `entryGateId` | integer |  |
| `zoneId` | integer, nullable |  |
| `zoneName` | string |  |
| `slotId` | integer, nullable |  |
| `slotCode` | string |  |
| `reservationId` | integer (int64), nullable |  |
| `reservationCode` | string |  |
| `isCustomerAccount` | boolean |  |
| `paidAmount` | number |  |
| `finalFee` | number |  |
| `exitWindowEndsAt` | string (date-time, UTC), nullable |  |
| `exitTime` | string (date-time, UTC), nullable |  |
| `isManualEntry` | boolean |  |
| `noPlateReason` | string |  |
| `isLostTicket` | boolean |  |
| `lostTicketStatus` | string | Latest lost-ticket case: Pending, Approved or Rejected; null without a case (or an old one with no status). |
| `lostTicketReportedBy` | string | User id of who reported the latest lost-ticket case; that account cannot decide it. |
| `lostTicketReportedAt` | string (date-time, UTC), nullable |  |
| `lostTicketReason` | string | Why the ticket was reported lost (what the Staff checked). |
| `lostTicketApprovalMode` | string | Who has to decide the open case: Staff (papers uploaded), Manager, or Conditional once approved on the spot. |
| `lostTicketHasPapers` | boolean | The Staff uploaded the Citizen ID and registration photos for the latest case. |
| `lostTicketDecisionNote` | string | The Manager's remarks or rejection reason. |
| `plateMismatch` | boolean |  |
| `isOverdue` | boolean |  |
| `zeroFeeReason` | string |  |
| `overrideNote` | string |  |
| `penaltyReason` | string | WrongBay or Overstay when Staff towed the vehicle out of a booked bay; null otherwise. |
| `penaltyFee` | number | Penalty owed at check-out for the tow (0 when it never was towed). |
| `relocatedAt` | string (date-time, UTC), nullable |  |

### GET /api/staff/sessions/{id}/lost-ticket/papers/{kind}

A paper photo of the vehicle's lost-ticket case: citizen-id or registration.

**Access:** Staff, Manager, Admin (on shift)

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `id` | path | integer (int64) | yes |  |
| `kind` | path | string | yes |  |

**Returns:** the file content (image or PDF) with its media type, not the JSON envelope.

## Staff: booked bay cases

| Method | Route | Access | Summary |
| --- | --- | --- | --- |
| GET | [`/api/staff/lots/{lotId}/booked-bay-cases`](#get-apistafflotslotidbooked-bay-cases) | Staff, Manager, Admin (on shift) | Cases of the lot, open ones first; `openOnly=false` adds the resolved ones. |
| POST | [`/api/staff/booked-bay-cases/{id}/tow`](#post-apistaffbooked-bay-casesidtow) | Staff, Manager, Admin (on shift) | Tows the offending vehicle to a free penalty bay (or a free walk-in bay when every penalty bay is taken): the booking keeps its bay and the vehicle owes the penalty of its pricing rule at check-out. |
| POST | [`/api/staff/booked-bay-cases/{id}/reassign`](#post-apistaffbooked-bay-casesidreassign) | Staff, Manager, Admin (on shift) | Moves the booking to a free bay of its vehicle type; the customer is told and gets the first hour free. |
| POST | [`/api/staff/booked-bay-cases/{id}/compensate`](#post-apistaffbooked-bay-casesidcompensate) | Staff, Manager, Admin (on shift) | No bay of the vehicle type is free: cancels the booking, refunds the deposit and pays the compensation to the wallet. |

### GET /api/staff/lots/{lotId}/booked-bay-cases

Cases of the lot, open ones first; `openOnly=false` adds the resolved ones.

**Access:** Staff, Manager, Admin (on shift)

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `lotId` | path | integer (int32) | yes |  |
| `openOnly` | query | boolean | no |  |

**Returns:** `ApiResult<IReadOnlyList<BookedBayCaseModel>>` → `result` is array of [BookedBayCaseModel](#model-bookedbaycasemodel)

A walk-in parked in a booked bay, as the lot's Staff see it on the Exceptions screen: the booking, the walk-in, the money at stake and the free bays the booking can move to.

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer (int64) |  |
| `status` | string | Open, Reassigned, Compensated or Closed. |
| `parkingLotId` | integer |  |
| `createdAt` | string (date-time, UTC) |  |
| `resolvedAt` | string (date-time, UTC), nullable |  |
| `resolvedByName` | string | Name of who resolved it, or "System". |
| `resolutionNote` | string |  |
| `reservationId` | integer (int64) |  |
| `reservationCode` | string |  |
| `reservationStatus` | string |  |
| `arrivalTime` | string (date-time, UTC) |  |
| `holdEndsAt` | string (date-time, UTC) |  |
| `customerName` | string |  |
| `bookedPlate` | string | Plate of the booked vehicle. |
| `vehicleTypeId` | integer, nullable |  |
| `vehicleTypeName` | string |  |
| `bayId` | integer |  |
| `bayCode` | string |  |
| `newBayId` | integer, nullable |  |
| `newBayCode` | string |  |
| `walkInSessionId` | integer (int64) |  |
| `walkInSessionCode` | string |  |
| `walkInPlate` | string |  |
| `walkInEntryTime` | string (date-time, UTC) |  |
| `walkInInside` | boolean | The walk-in is still inside the lot. |
| `depositHeld` | number | Deposit still held for the booking (what a cancellation refunds). |
| `depositRefunded` | number |  |
| `compensationAmount` | number | What a cancellation pays now, from the lot's pricing rule of the vehicle type. |
| `compensationPaid` | number |  |
| `freeBays` | array of [BookedBayOptionModel](#model-bookedbayoptionmodel) | Free bays of the booked vehicle type the booking can move to (open cases only). Empty: cancel and compensate. |
| `towBays` | array of [BookedBayOptionModel](#model-bookedbayoptionmodel) | Bays the offending vehicle can be towed to (open cases only), best first: free penalty bays, then, when every penalty bay is taken, free walk-in bays. Empty: move the booking instead, or compensate. |
| `offence` | string | WrongBay (a walk-in) or Overstay (a booking that stayed past its time): what towing would charge for. |
| `penaltyFee` | number | The penalty a tow adds to the offending vehicle's fee now (open), or what it was charged (Relocated). |
| `towedToBayId` | integer, nullable | Bay the offending vehicle was towed to (Relocated). |
| `towedToBayCode` | string |  |

### POST /api/staff/booked-bay-cases/{id}/tow

Tows the offending vehicle to a free penalty bay (or a free walk-in bay when every penalty bay is taken): the booking keeps its bay and the vehicle owes the penalty of its pricing rule at check-out.

**Access:** Staff, Manager, Admin (on shift)

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `id` | path | integer (int64) | yes |  |

**Body** (`application/json`): `TowVehicleModel`

Tow the offending vehicle out of the booked bay; without a bay, the first free penalty bay (or walk-in bay) is used.

| Field | Type | Description |
| --- | --- | --- |
| `slotId` | integer, nullable |  |
| `note` | string |  |

**Returns:** `ApiResult<BookedBayCaseModel>` → `result` is [BookedBayCaseModel](#model-bookedbaycasemodel)

A walk-in parked in a booked bay, as the lot's Staff see it on the Exceptions screen: the booking, the walk-in, the money at stake and the free bays the booking can move to.

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer (int64) |  |
| `status` | string | Open, Reassigned, Compensated or Closed. |
| `parkingLotId` | integer |  |
| `createdAt` | string (date-time, UTC) |  |
| `resolvedAt` | string (date-time, UTC), nullable |  |
| `resolvedByName` | string | Name of who resolved it, or "System". |
| `resolutionNote` | string |  |
| `reservationId` | integer (int64) |  |
| `reservationCode` | string |  |
| `reservationStatus` | string |  |
| `arrivalTime` | string (date-time, UTC) |  |
| `holdEndsAt` | string (date-time, UTC) |  |
| `customerName` | string |  |
| `bookedPlate` | string | Plate of the booked vehicle. |
| `vehicleTypeId` | integer, nullable |  |
| `vehicleTypeName` | string |  |
| `bayId` | integer |  |
| `bayCode` | string |  |
| `newBayId` | integer, nullable |  |
| `newBayCode` | string |  |
| `walkInSessionId` | integer (int64) |  |
| `walkInSessionCode` | string |  |
| `walkInPlate` | string |  |
| `walkInEntryTime` | string (date-time, UTC) |  |
| `walkInInside` | boolean | The walk-in is still inside the lot. |
| `depositHeld` | number | Deposit still held for the booking (what a cancellation refunds). |
| `depositRefunded` | number |  |
| `compensationAmount` | number | What a cancellation pays now, from the lot's pricing rule of the vehicle type. |
| `compensationPaid` | number |  |
| `freeBays` | array of [BookedBayOptionModel](#model-bookedbayoptionmodel) | Free bays of the booked vehicle type the booking can move to (open cases only). Empty: cancel and compensate. |
| `towBays` | array of [BookedBayOptionModel](#model-bookedbayoptionmodel) | Bays the offending vehicle can be towed to (open cases only), best first: free penalty bays, then, when every penalty bay is taken, free walk-in bays. Empty: move the booking instead, or compensate. |
| `offence` | string | WrongBay (a walk-in) or Overstay (a booking that stayed past its time): what towing would charge for. |
| `penaltyFee` | number | The penalty a tow adds to the offending vehicle's fee now (open), or what it was charged (Relocated). |
| `towedToBayId` | integer, nullable | Bay the offending vehicle was towed to (Relocated). |
| `towedToBayCode` | string |  |

### POST /api/staff/booked-bay-cases/{id}/reassign

Moves the booking to a free bay of its vehicle type; the customer is told and gets the first hour free.

**Access:** Staff, Manager, Admin (on shift)

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `id` | path | integer (int64) | yes |  |

**Body** (`application/json`): `ReassignBookedBayModel`

Move the booking to another free bay of its type.

| Field | Type | Description |
| --- | --- | --- |
| `slotId` | integer |  |
| `note` | string |  |

**Returns:** `ApiResult<BookedBayCaseModel>` → `result` is [BookedBayCaseModel](#model-bookedbaycasemodel)

A walk-in parked in a booked bay, as the lot's Staff see it on the Exceptions screen: the booking, the walk-in, the money at stake and the free bays the booking can move to.

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer (int64) |  |
| `status` | string | Open, Reassigned, Compensated or Closed. |
| `parkingLotId` | integer |  |
| `createdAt` | string (date-time, UTC) |  |
| `resolvedAt` | string (date-time, UTC), nullable |  |
| `resolvedByName` | string | Name of who resolved it, or "System". |
| `resolutionNote` | string |  |
| `reservationId` | integer (int64) |  |
| `reservationCode` | string |  |
| `reservationStatus` | string |  |
| `arrivalTime` | string (date-time, UTC) |  |
| `holdEndsAt` | string (date-time, UTC) |  |
| `customerName` | string |  |
| `bookedPlate` | string | Plate of the booked vehicle. |
| `vehicleTypeId` | integer, nullable |  |
| `vehicleTypeName` | string |  |
| `bayId` | integer |  |
| `bayCode` | string |  |
| `newBayId` | integer, nullable |  |
| `newBayCode` | string |  |
| `walkInSessionId` | integer (int64) |  |
| `walkInSessionCode` | string |  |
| `walkInPlate` | string |  |
| `walkInEntryTime` | string (date-time, UTC) |  |
| `walkInInside` | boolean | The walk-in is still inside the lot. |
| `depositHeld` | number | Deposit still held for the booking (what a cancellation refunds). |
| `depositRefunded` | number |  |
| `compensationAmount` | number | What a cancellation pays now, from the lot's pricing rule of the vehicle type. |
| `compensationPaid` | number |  |
| `freeBays` | array of [BookedBayOptionModel](#model-bookedbayoptionmodel) | Free bays of the booked vehicle type the booking can move to (open cases only). Empty: cancel and compensate. |
| `towBays` | array of [BookedBayOptionModel](#model-bookedbayoptionmodel) | Bays the offending vehicle can be towed to (open cases only), best first: free penalty bays, then, when every penalty bay is taken, free walk-in bays. Empty: move the booking instead, or compensate. |
| `offence` | string | WrongBay (a walk-in) or Overstay (a booking that stayed past its time): what towing would charge for. |
| `penaltyFee` | number | The penalty a tow adds to the offending vehicle's fee now (open), or what it was charged (Relocated). |
| `towedToBayId` | integer, nullable | Bay the offending vehicle was towed to (Relocated). |
| `towedToBayCode` | string |  |

### POST /api/staff/booked-bay-cases/{id}/compensate

No bay of the vehicle type is free: cancels the booking, refunds the deposit and pays the compensation to the wallet.

**Access:** Staff, Manager, Admin (on shift)

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `id` | path | integer (int64) | yes |  |

**Body** (`application/json`): `CompensateBookedBayModel`

No bay is left: cancel the booking, refund the deposit and pay the compensation into the wallet.

| Field | Type | Description |
| --- | --- | --- |
| `note` | string |  |

**Returns:** `ApiResult<BookedBayCaseModel>` → `result` is [BookedBayCaseModel](#model-bookedbaycasemodel)

A walk-in parked in a booked bay, as the lot's Staff see it on the Exceptions screen: the booking, the walk-in, the money at stake and the free bays the booking can move to.

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer (int64) |  |
| `status` | string | Open, Reassigned, Compensated or Closed. |
| `parkingLotId` | integer |  |
| `createdAt` | string (date-time, UTC) |  |
| `resolvedAt` | string (date-time, UTC), nullable |  |
| `resolvedByName` | string | Name of who resolved it, or "System". |
| `resolutionNote` | string |  |
| `reservationId` | integer (int64) |  |
| `reservationCode` | string |  |
| `reservationStatus` | string |  |
| `arrivalTime` | string (date-time, UTC) |  |
| `holdEndsAt` | string (date-time, UTC) |  |
| `customerName` | string |  |
| `bookedPlate` | string | Plate of the booked vehicle. |
| `vehicleTypeId` | integer, nullable |  |
| `vehicleTypeName` | string |  |
| `bayId` | integer |  |
| `bayCode` | string |  |
| `newBayId` | integer, nullable |  |
| `newBayCode` | string |  |
| `walkInSessionId` | integer (int64) |  |
| `walkInSessionCode` | string |  |
| `walkInPlate` | string |  |
| `walkInEntryTime` | string (date-time, UTC) |  |
| `walkInInside` | boolean | The walk-in is still inside the lot. |
| `depositHeld` | number | Deposit still held for the booking (what a cancellation refunds). |
| `depositRefunded` | number |  |
| `compensationAmount` | number | What a cancellation pays now, from the lot's pricing rule of the vehicle type. |
| `compensationPaid` | number |  |
| `freeBays` | array of [BookedBayOptionModel](#model-bookedbayoptionmodel) | Free bays of the booked vehicle type the booking can move to (open cases only). Empty: cancel and compensate. |
| `towBays` | array of [BookedBayOptionModel](#model-bookedbayoptionmodel) | Bays the offending vehicle can be towed to (open cases only), best first: free penalty bays, then, when every penalty bay is taken, free walk-in bays. Empty: move the booking instead, or compensate. |
| `offence` | string | WrongBay (a walk-in) or Overstay (a booking that stayed past its time): what towing would charge for. |
| `penaltyFee` | number | The penalty a tow adds to the offending vehicle's fee now (open), or what it was charged (Relocated). |
| `towedToBayId` | integer, nullable | Bay the offending vehicle was towed to (Relocated). |
| `towedToBayCode` | string |  |

## Vehicle verification

| Method | Route | Access | Summary |
| --- | --- | --- | --- |
| GET | [`/api/vehicle-verifications`](#get-apivehicle-verifications) | Staff, Manager, Admin | Checks with the given status: NeedsReview (default, oldest first), Approved or Rejected (newest first). |
| GET | [`/api/vehicle-verifications/{verificationId}`](#get-apivehicle-verificationsverificationid) | Staff, Manager, Admin | One vehicle registration check with its documents and photos. |
| GET | [`/api/vehicle-verifications/{verificationId}/files/{documentId}`](#get-apivehicle-verificationsverificationidfilesdocumentid) | Staff, Manager, Admin | Downloads one uploaded document of a registration check (never cached). |
| POST | [`/api/vehicle-verifications/{verificationId}/review`](#post-apivehicle-verificationsverificationidreview) | Staff, Manager, Admin (on shift) | Approves or rejects a check waiting for review; a rejection needs a note for the customer. |

### GET /api/vehicle-verifications

Checks with the given status: NeedsReview (default, oldest first), Approved or Rejected (newest first).

**Access:** Staff, Manager, Admin

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `status` | query | string | no |  |

**Returns:** `ApiResult<List<VehicleVerificationReviewModel>>` → `result` is array of [VehicleVerificationReviewModel](#model-vehicleverificationreviewmodel)

A check in the Staff review queue, with the account and vehicle data to compare the papers with.

| Field | Type | Description |
| --- | --- | --- |
| `verificationId` | string (uuid) |  |
| `vehicleId` | string (uuid) |  |
| `licensePlate` | string |  |
| `status` | string | Draft, NeedsReview, Approved or Rejected (legacy checks may still show Pending, Processing or AutoVerified). |
| `statusReason` | string |  |
| `documents` | array of [VehicleDocumentFileModel](#model-vehicledocumentfilemodel) |  |
| `missingDocuments` | array of string | "CitizenId/Front"-style entries still needed before the check can be submitted. |
| `createdAt` | string (date-time, UTC) |  |
| `submittedAt` | string (date-time, UTC), nullable |  |
| `decidedAt` | string (date-time, UTC), nullable |  |
| `reviewNote` | string |  |
| `filesDeleteAt` | string (date-time, UTC), nullable | When the photos will be (or were) deleted under the photo retention rule. |
| `filesDeletedAt` | string (date-time, UTC), nullable |  |
| `customerName` | string |  |
| `customerCitizenId` | string |  |
| `customerDateOfBirth` | string (date, yyyy-MM-dd), nullable |  |
| `vehicleType` | string |  |
| `brand` | string |  |
| `model` | string |  |
| `color` | string |  |
| `ownerCitizenId` | string | Citizen ID of the registered owner typed on the vehicle form (may differ from the customer's). |

### GET /api/vehicle-verifications/{verificationId}

One vehicle registration check with its documents and photos.

**Access:** Staff, Manager, Admin

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `verificationId` | path | string (uuid) | yes |  |

**Returns:** `ApiResult<VehicleVerificationReviewModel>` → `result` is [VehicleVerificationReviewModel](#model-vehicleverificationreviewmodel)

A check in the Staff review queue, with the account and vehicle data to compare the papers with.

| Field | Type | Description |
| --- | --- | --- |
| `verificationId` | string (uuid) |  |
| `vehicleId` | string (uuid) |  |
| `licensePlate` | string |  |
| `status` | string | Draft, NeedsReview, Approved or Rejected (legacy checks may still show Pending, Processing or AutoVerified). |
| `statusReason` | string |  |
| `documents` | array of [VehicleDocumentFileModel](#model-vehicledocumentfilemodel) |  |
| `missingDocuments` | array of string | "CitizenId/Front"-style entries still needed before the check can be submitted. |
| `createdAt` | string (date-time, UTC) |  |
| `submittedAt` | string (date-time, UTC), nullable |  |
| `decidedAt` | string (date-time, UTC), nullable |  |
| `reviewNote` | string |  |
| `filesDeleteAt` | string (date-time, UTC), nullable | When the photos will be (or were) deleted under the photo retention rule. |
| `filesDeletedAt` | string (date-time, UTC), nullable |  |
| `customerName` | string |  |
| `customerCitizenId` | string |  |
| `customerDateOfBirth` | string (date, yyyy-MM-dd), nullable |  |
| `vehicleType` | string |  |
| `brand` | string |  |
| `model` | string |  |
| `color` | string |  |
| `ownerCitizenId` | string | Citizen ID of the registered owner typed on the vehicle form (may differ from the customer's). |

### GET /api/vehicle-verifications/{verificationId}/files/{documentId}

Downloads one uploaded document of a registration check (never cached).

**Access:** Staff, Manager, Admin

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `verificationId` | path | string (uuid) | yes |  |
| `documentId` | path | string (uuid) | yes |  |

**Returns:** the file content (image or PDF) with its media type, not the JSON envelope.

### POST /api/vehicle-verifications/{verificationId}/review

Approves or rejects a check waiting for review; a rejection needs a note for the customer.

**Access:** Staff, Manager, Admin (on shift)

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `verificationId` | path | string (uuid) | yes |  |

**Body** (`application/json`): `ReviewVehicleVerificationModel`

Staff decision on a check waiting for review.

| Field | Type | Description |
| --- | --- | --- |
| `approve` | boolean |  |
| `note` | string | Required when rejecting: the reason shown to the customer. |

**Returns:** `ApiResult<VehicleVerificationReviewModel>` → `result` is [VehicleVerificationReviewModel](#model-vehicleverificationreviewmodel)

A check in the Staff review queue, with the account and vehicle data to compare the papers with.

| Field | Type | Description |
| --- | --- | --- |
| `verificationId` | string (uuid) |  |
| `vehicleId` | string (uuid) |  |
| `licensePlate` | string |  |
| `status` | string | Draft, NeedsReview, Approved or Rejected (legacy checks may still show Pending, Processing or AutoVerified). |
| `statusReason` | string |  |
| `documents` | array of [VehicleDocumentFileModel](#model-vehicledocumentfilemodel) |  |
| `missingDocuments` | array of string | "CitizenId/Front"-style entries still needed before the check can be submitted. |
| `createdAt` | string (date-time, UTC) |  |
| `submittedAt` | string (date-time, UTC), nullable |  |
| `decidedAt` | string (date-time, UTC), nullable |  |
| `reviewNote` | string |  |
| `filesDeleteAt` | string (date-time, UTC), nullable | When the photos will be (or were) deleted under the photo retention rule. |
| `filesDeletedAt` | string (date-time, UTC), nullable |  |
| `customerName` | string |  |
| `customerCitizenId` | string |  |
| `customerDateOfBirth` | string (date, yyyy-MM-dd), nullable |  |
| `vehicleType` | string |  |
| `brand` | string |  |
| `model` | string |  |
| `color` | string |  |
| `ownerCitizenId` | string | Citizen ID of the registered owner typed on the vehicle form (may differ from the customer's). |

## Duty board, leave and payroll

| Method | Route | Access | Summary |
| --- | --- | --- | --- |
| GET | [`/api/manager/lots/{lotId}/duty/week`](#get-apimanagerlotslotiddutyweek) | Manager | One week of the board (Monday to Sunday) with the lot's Staff. |
| GET | [`/api/manager/lots/{lotId}/duty/candidates`](#get-apimanagerlotslotiddutycandidates) | Manager | Who can take a shift, with the reason someone cannot. |
| PUT | [`/api/manager/lots/{lotId}/duty/cells`](#put-apimanagerlotslotiddutycells) | Manager | Puts someone on a shift (or leaves it empty) for that date only or for every week from that date. |
| GET | [`/api/manager/lots/{lotId}/duty/leave-requests`](#get-apimanagerlotslotiddutyleave-requests) | Manager | Leave requests of the lot: waiting ones first, with the shifts that need someone else. |
| POST | [`/api/manager/lots/{lotId}/duty/leave-requests/{id}/approve`](#post-apimanagerlotslotiddutyleave-requestsidapprove) | Manager | Approves a leave request and puts the chosen people on its shifts (shifts without one stay empty). |
| POST | [`/api/manager/lots/{lotId}/duty/leave-requests/{id}/reject`](#post-apimanagerlotslotiddutyleave-requestsidreject) | Manager | Rejects a leave request with a reason. |
| GET | [`/api/staff/duty/status`](#get-apistaffdutystatus) | Staff | Whether the Staff is on shift (the POS is open), the shift they can start and the next one. |
| GET | [`/api/staff/duty/week`](#get-apistaffdutyweek) | Staff | One week of the lot's board, read only. |
| POST | [`/api/staff/duty/shifts/start`](#post-apistaffdutyshiftsstart) | Staff | Checks in to the shift that is open now (from 30 minutes before it starts). |
| GET | [`/api/staff/duty/leave`](#get-apistaffdutyleave) | Staff | The Staff's leave requests and paid leave left this year. |
| GET | [`/api/staff/duty/leave/preview`](#get-apistaffdutyleavepreview) | Staff | The shifts a leave would cover and its paid / unpaid days, or why it cannot be sent. |
| POST | [`/api/staff/duty/leave`](#post-apistaffdutyleave) | Staff | Asks the Manager for leave. |
| POST | [`/api/staff/duty/leave/{id}/cancel`](#post-apistaffdutyleaveidcancel) | Staff | Withdraws a request the Manager has not decided yet. |
| GET | [`/api/admin/duty/leave-balances`](#get-apiadmindutyleave-balances) | Admin |  |
| PUT | [`/api/admin/duty/leave-balances/{employeeId}/{year}`](#put-apiadmindutyleave-balancesemployeeidyear) | Admin |  |
| GET | [`/api/payroll/mine`](#get-apipayrollmine) | Staff, Manager | Payslips paid to the signed-in person (real and simulated), newest first. |
| GET | [`/api/payroll/simulation`](#get-apipayrollsimulation) | Staff, Manager | Whether the simulate button is available. |
| POST | [`/api/payroll/simulate`](#post-apipayrollsimulate) | Staff, Manager | Creates a paid, simulated payslip for the signed-in person: base salary and/or overtime hours. |
| GET | [`/api/payroll/slips/{id}`](#get-apipayrollslipsid) | Staff, Manager | One of the signed-in person's payslips. |
| GET | [`/api/admin/payroll`](#get-apiadminpayroll) | Admin | Payslips of a month (yyyy-MM-01); a month still running shows estimates. Simulated payslips are included unless asked not to. |
| POST | [`/api/admin/payroll/pay-all`](#post-apiadminpayrollpay-all) | Admin | Pays every unpaid payslip of a finished month. |
| GET | [`/api/admin/payroll/slips/{id}`](#get-apiadminpayrollslipsid) | Admin |  |
| POST | [`/api/admin/payroll/adjustments`](#post-apiadminpayrolladjustments) | Admin | Adds an amount (+ or −) with a reason to a month that is not paid yet. |

### GET /api/manager/lots/{lotId}/duty/week

One week of the board (Monday to Sunday) with the lot's Staff.

**Access:** Manager

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `lotId` | path | integer (int32) | yes |  |
| `start` | query | string (date) | no |  |

**Returns:** `ApiResult<DutyWeekModel>` → `result` is [DutyWeekModel](#model-dutyweekmodel)

| Field | Type | Description |
| --- | --- | --- |
| `parkingLotId` | integer |  |
| `lotName` | string |  |
| `timeZoneId` | string |  |
| `weekStart` | string (date, yyyy-MM-dd) |  |
| `today` | string (date, yyyy-MM-dd) |  |
| `cells` | array of [DutyCellModel](#model-dutycellmodel) |  |
| `staff` | array of [DutyStaffModel](#model-dutystaffmodel) | Manager only: Staff of the lot to choose from. |
| `emptyShifts` | integer |  |
| `pendingLeaveRequests` | integer |  |

### GET /api/manager/lots/{lotId}/duty/candidates

Who can take a shift, with the reason someone cannot.

**Access:** Manager

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `lotId` | path | integer (int32) | yes |  |
| `date` | query | string (date) | no |  |
| `slot` | query | integer (int32) | no |  |
| `excludeEmployeeId` | query | integer (int32) | no |  |

**Returns:** `ApiResult<IReadOnlyList<DutyCandidateModel>>` → `result` is array of [DutyCandidateModel](#model-dutycandidatemodel)

| Field | Type | Description |
| --- | --- | --- |
| `employeeId` | integer |  |
| `fullName` | string |  |
| `employeeCode` | string |  |
| `employmentType` | string |  |
| `eligible` | boolean |  |
| `warning` | string |  |
| `blockedReason` | string |  |
| `shiftsThisWeek` | integer |  |

### PUT /api/manager/lots/{lotId}/duty/cells

Puts someone on a shift (or leaves it empty) for that date only or for every week from that date.

**Access:** Manager

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `lotId` | path | integer (int32) | yes |  |

**Body** (`application/json`): `DutyCellInput`

| Field | Type | Description |
| --- | --- | --- |
| `date` | string (date, yyyy-MM-dd) |  |
| `slot` | integer |  |
| `employeeId` | integer, nullable | Null leaves the shift empty. |
| `scope` | string | "Day" (this date only) or "Following" (this and following weeks). |
| `reason` | string |  |

**Returns:** `ApiResult<DutyWeekModel>` → `result` is [DutyWeekModel](#model-dutyweekmodel)

| Field | Type | Description |
| --- | --- | --- |
| `parkingLotId` | integer |  |
| `lotName` | string |  |
| `timeZoneId` | string |  |
| `weekStart` | string (date, yyyy-MM-dd) |  |
| `today` | string (date, yyyy-MM-dd) |  |
| `cells` | array of [DutyCellModel](#model-dutycellmodel) |  |
| `staff` | array of [DutyStaffModel](#model-dutystaffmodel) | Manager only: Staff of the lot to choose from. |
| `emptyShifts` | integer |  |
| `pendingLeaveRequests` | integer |  |

### GET /api/manager/lots/{lotId}/duty/leave-requests

Leave requests of the lot: waiting ones first, with the shifts that need someone else.

**Access:** Manager

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `lotId` | path | integer (int32) | yes |  |

**Returns:** `ApiResult<IReadOnlyList<LeaveRequestModel>>` → `result` is array of [LeaveRequestModel](#model-leaverequestmodel)

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer |  |
| `employeeId` | integer |  |
| `employeeName` | string |  |
| `employmentType` | string |  |
| `fromDate` | string (date, yyyy-MM-dd) |  |
| `toDate` | string (date, yyyy-MM-dd) |  |
| `reason` | string |  |
| `status` | string |  |
| `decisionReason` | string |  |
| `createdAt` | string (date-time, UTC) |  |
| `decidedAt` | string (date-time, UTC), nullable |  |
| `paidDays` | integer |  |
| `unpaidDays` | integer |  |
| `shifts` | array of [LeaveShiftModel](#model-leaveshiftmodel) | Pending: the shifts that need someone else. |

### POST /api/manager/lots/{lotId}/duty/leave-requests/{id}/approve

Approves a leave request and puts the chosen people on its shifts (shifts without one stay empty).

**Access:** Manager

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `lotId` | path | integer (int32) | yes |  |
| `id` | path | integer (int32) | yes |  |

**Body** (`application/json`): `LeaveDecisionInput`

| Field | Type | Description |
| --- | --- | --- |
| `reason` | string |  |
| `replacements` | array of [LeaveReplacementInput](#model-leavereplacementinput) |  |

**Returns:** `ApiResult<IReadOnlyList<LeaveRequestModel>>` → `result` is array of [LeaveRequestModel](#model-leaverequestmodel)

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer |  |
| `employeeId` | integer |  |
| `employeeName` | string |  |
| `employmentType` | string |  |
| `fromDate` | string (date, yyyy-MM-dd) |  |
| `toDate` | string (date, yyyy-MM-dd) |  |
| `reason` | string |  |
| `status` | string |  |
| `decisionReason` | string |  |
| `createdAt` | string (date-time, UTC) |  |
| `decidedAt` | string (date-time, UTC), nullable |  |
| `paidDays` | integer |  |
| `unpaidDays` | integer |  |
| `shifts` | array of [LeaveShiftModel](#model-leaveshiftmodel) | Pending: the shifts that need someone else. |

### POST /api/manager/lots/{lotId}/duty/leave-requests/{id}/reject

Rejects a leave request with a reason.

**Access:** Manager

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `lotId` | path | integer (int32) | yes |  |
| `id` | path | integer (int32) | yes |  |

**Body** (`application/json`): `LeaveDecisionInput`

| Field | Type | Description |
| --- | --- | --- |
| `reason` | string |  |
| `replacements` | array of [LeaveReplacementInput](#model-leavereplacementinput) |  |

**Returns:** `ApiResult<IReadOnlyList<LeaveRequestModel>>` → `result` is array of [LeaveRequestModel](#model-leaverequestmodel)

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer |  |
| `employeeId` | integer |  |
| `employeeName` | string |  |
| `employmentType` | string |  |
| `fromDate` | string (date, yyyy-MM-dd) |  |
| `toDate` | string (date, yyyy-MM-dd) |  |
| `reason` | string |  |
| `status` | string |  |
| `decisionReason` | string |  |
| `createdAt` | string (date-time, UTC) |  |
| `decidedAt` | string (date-time, UTC), nullable |  |
| `paidDays` | integer |  |
| `unpaidDays` | integer |  |
| `shifts` | array of [LeaveShiftModel](#model-leaveshiftmodel) | Pending: the shifts that need someone else. |

### GET /api/staff/duty/status

Whether the Staff is on shift (the POS is open), the shift they can start and the next one.

**Access:** Staff

**Returns:** `ApiResult<DutyStatusModel>` → `result` is [DutyStatusModel](#model-dutystatusmodel)

What the signed-in Staff member can do now.

| Field | Type | Description |
| --- | --- | --- |
| `requireShiftForPos` | boolean |  |
| `onShift` | boolean | Checked in to a shift that has not ended: the POS is open. |
| `canStart` | boolean |  |
| `current` | [DutyShiftModel](#model-dutyshiftmodel) | The shift being worked, or the one whose start window is open. |
| `next` | [DutyShiftModel](#model-dutyshiftmodel) |  |
| `employmentType` | string |  |

### GET /api/staff/duty/week

One week of the lot's board, read only.

**Access:** Staff

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `start` | query | string (date) | no |  |

**Returns:** `ApiResult<DutyWeekModel>` → `result` is [DutyWeekModel](#model-dutyweekmodel)

| Field | Type | Description |
| --- | --- | --- |
| `parkingLotId` | integer |  |
| `lotName` | string |  |
| `timeZoneId` | string |  |
| `weekStart` | string (date, yyyy-MM-dd) |  |
| `today` | string (date, yyyy-MM-dd) |  |
| `cells` | array of [DutyCellModel](#model-dutycellmodel) |  |
| `staff` | array of [DutyStaffModel](#model-dutystaffmodel) | Manager only: Staff of the lot to choose from. |
| `emptyShifts` | integer |  |
| `pendingLeaveRequests` | integer |  |

### POST /api/staff/duty/shifts/start

Checks in to the shift that is open now (from 30 minutes before it starts).

**Access:** Staff

**Returns:** `ApiResult<DutyStatusModel>` → `result` is [DutyStatusModel](#model-dutystatusmodel)

What the signed-in Staff member can do now.

| Field | Type | Description |
| --- | --- | --- |
| `requireShiftForPos` | boolean |  |
| `onShift` | boolean | Checked in to a shift that has not ended: the POS is open. |
| `canStart` | boolean |  |
| `current` | [DutyShiftModel](#model-dutyshiftmodel) | The shift being worked, or the one whose start window is open. |
| `next` | [DutyShiftModel](#model-dutyshiftmodel) |  |
| `employmentType` | string |  |

### GET /api/staff/duty/leave

The Staff's leave requests and paid leave left this year.

**Access:** Staff

**Returns:** `ApiResult<MyLeaveModel>` → `result` is [MyLeaveModel](#model-myleavemodel)

| Field | Type | Description |
| --- | --- | --- |
| `balance` | [LeaveBalanceModel](#model-leavebalancemodel) |  |
| `requests` | array of [LeaveRequestModel](#model-leaverequestmodel) |  |
| `noLeaveUntil` | string (date, yyyy-MM-dd), nullable | First month after joining mid-month: no leave. |

### GET /api/staff/duty/leave/preview

The shifts a leave would cover and its paid / unpaid days, or why it cannot be sent.

**Access:** Staff

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `from` | query | string (date) | no |  |
| `to` | query | string (date) | no |  |

**Returns:** `ApiResult<LeavePreviewModel>` → `result` is [LeavePreviewModel](#model-leavepreviewmodel)

| Field | Type | Description |
| --- | --- | --- |
| `fromDate` | string (date, yyyy-MM-dd) |  |
| `toDate` | string (date, yyyy-MM-dd) |  |
| `calendarDays` | integer |  |
| `shifts` | array of [LeaveShiftModel](#model-leaveshiftmodel) |  |
| `paidDays` | integer |  |
| `unpaidDays` | integer |  |
| `problem` | string | Why the request cannot be sent; null when it can. |

### POST /api/staff/duty/leave

Asks the Manager for leave.

**Access:** Staff

**Body** (`application/json`): `LeaveRequestInput`

| Field | Type | Description |
| --- | --- | --- |
| `fromDate` | string (date, yyyy-MM-dd) |  |
| `toDate` | string (date, yyyy-MM-dd) |  |
| `reason` | string |  |

**Returns:** `ApiResult<LeaveRequestModel>` → `result` is [LeaveRequestModel](#model-leaverequestmodel)

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer |  |
| `employeeId` | integer |  |
| `employeeName` | string |  |
| `employmentType` | string |  |
| `fromDate` | string (date, yyyy-MM-dd) |  |
| `toDate` | string (date, yyyy-MM-dd) |  |
| `reason` | string |  |
| `status` | string |  |
| `decisionReason` | string |  |
| `createdAt` | string (date-time, UTC) |  |
| `decidedAt` | string (date-time, UTC), nullable |  |
| `paidDays` | integer |  |
| `unpaidDays` | integer |  |
| `shifts` | array of [LeaveShiftModel](#model-leaveshiftmodel) | Pending: the shifts that need someone else. |

### POST /api/staff/duty/leave/{id}/cancel

Withdraws a request the Manager has not decided yet.

**Access:** Staff

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `id` | path | integer (int32) | yes |  |

**Returns:** `ApiResult<MyLeaveModel>` → `result` is [MyLeaveModel](#model-myleavemodel)

| Field | Type | Description |
| --- | --- | --- |
| `balance` | [LeaveBalanceModel](#model-leavebalancemodel) |  |
| `requests` | array of [LeaveRequestModel](#model-leaverequestmodel) |  |
| `noLeaveUntil` | string (date, yyyy-MM-dd), nullable | First month after joining mid-month: no leave. |

### GET /api/admin/duty/leave-balances

**Access:** Admin

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `year` | query | integer (int32) | no |  |

**Returns:** `ApiResult<IReadOnlyList<LeaveBalanceRowModel>>` → `result` is array of [LeaveBalanceRowModel](#model-leavebalancerowmodel)

| Field | Type | Description |
| --- | --- | --- |
| `employeeId` | integer |  |
| `userId` | string |  |
| `fullName` | string |  |
| `employeeCode` | string |  |
| `lotName` | string |  |
| `employmentType` | string |  |
| `year` | integer |  |
| `entitledDays` | integer |  |
| `paidDaysUsed` | integer |  |
| `revision` | integer |  |

### PUT /api/admin/duty/leave-balances/{employeeId}/{year}

**Access:** Admin

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `employeeId` | path | integer (int32) | yes |  |
| `year` | path | integer (int32) | yes |  |

**Body** (`application/json`): `LeaveBalanceInput`

| Field | Type | Description |
| --- | --- | --- |
| `entitledDays` | integer |  |
| `revision` | integer |  |

**Returns:** `ApiResult<IReadOnlyList<LeaveBalanceRowModel>>` → `result` is array of [LeaveBalanceRowModel](#model-leavebalancerowmodel)

| Field | Type | Description |
| --- | --- | --- |
| `employeeId` | integer |  |
| `userId` | string |  |
| `fullName` | string |  |
| `employeeCode` | string |  |
| `lotName` | string |  |
| `employmentType` | string |  |
| `year` | integer |  |
| `entitledDays` | integer |  |
| `paidDaysUsed` | integer |  |
| `revision` | integer |  |

### GET /api/payroll/mine

Payslips paid to the signed-in person (real and simulated), newest first.

**Access:** Staff, Manager

**Returns:** `ApiResult<IReadOnlyList<PaySlipModel>>` → `result` is array of [PaySlipModel](#model-payslipmodel)

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer (int64) |  |
| `employeeId` | integer |  |
| `employeeName` | string |  |
| `employeeCode` | string |  |
| `parkingLotId` | integer, nullable |  |
| `lotName` | string |  |
| `month` | string (date, yyyy-MM-dd) |  |
| `kind` | string |  |
| `baseAmount` | number |  |
| `deductions` | number |  |
| `overtime` | number |  |
| `adjustments` | number |  |
| `netAmount` | number |  |
| `status` | string | "Unpaid" or "Paid"; "Estimate" for a month that has not ended. |
| `isSimulated` | boolean |  |
| `paidAt` | string (date-time, UTC), nullable |  |
| `lines` | array of [PayLineModel](#model-paylinemodel) |  |

### GET /api/payroll/simulation

Whether the simulate button is available.

**Access:** Staff, Manager

**Returns:** `ApiResult<object>` → `result` is object

### POST /api/payroll/simulate

Creates a paid, simulated payslip for the signed-in person: base salary and/or overtime hours.

**Access:** Staff, Manager

**Body** (`application/json`): `SimulatePayInput`

| Field | Type | Description |
| --- | --- | --- |
| `includeBase` | boolean |  |
| `overtimeHours` | integer | Whole hours, 0–200. |

**Returns:** `ApiResult<PaySlipModel>` → `result` is [PaySlipModel](#model-payslipmodel)

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer (int64) |  |
| `employeeId` | integer |  |
| `employeeName` | string |  |
| `employeeCode` | string |  |
| `parkingLotId` | integer, nullable |  |
| `lotName` | string |  |
| `month` | string (date, yyyy-MM-dd) |  |
| `kind` | string |  |
| `baseAmount` | number |  |
| `deductions` | number |  |
| `overtime` | number |  |
| `adjustments` | number |  |
| `netAmount` | number |  |
| `status` | string | "Unpaid" or "Paid"; "Estimate" for a month that has not ended. |
| `isSimulated` | boolean |  |
| `paidAt` | string (date-time, UTC), nullable |  |
| `lines` | array of [PayLineModel](#model-paylinemodel) |  |

### GET /api/payroll/slips/{id}

One of the signed-in person's payslips.

**Access:** Staff, Manager

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `id` | path | integer (int64) | yes |  |

**Returns:** `ApiResult<PaySlipModel>` → `result` is [PaySlipModel](#model-payslipmodel)

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer (int64) |  |
| `employeeId` | integer |  |
| `employeeName` | string |  |
| `employeeCode` | string |  |
| `parkingLotId` | integer, nullable |  |
| `lotName` | string |  |
| `month` | string (date, yyyy-MM-dd) |  |
| `kind` | string |  |
| `baseAmount` | number |  |
| `deductions` | number |  |
| `overtime` | number |  |
| `adjustments` | number |  |
| `netAmount` | number |  |
| `status` | string | "Unpaid" or "Paid"; "Estimate" for a month that has not ended. |
| `isSimulated` | boolean |  |
| `paidAt` | string (date-time, UTC), nullable |  |
| `lines` | array of [PayLineModel](#model-paylinemodel) |  |

### GET /api/admin/payroll

Payslips of a month (yyyy-MM-01); a month still running shows estimates. Simulated payslips are included unless asked not to.

**Access:** Admin

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `month` | query | string (date) | no |  |
| `lotId` | query | integer (int32) | no |  |
| `kind` | query | string | no |  |
| `status` | query | string | no |  |
| `includeSimulated` | query | boolean | no |  |

**Returns:** `ApiResult<PayrollReportModel>` → `result` is [PayrollReportModel](#model-payrollreportmodel)

| Field | Type | Description |
| --- | --- | --- |
| `month` | string (date, yyyy-MM-dd) |  |
| `monthEnded` | boolean | The month is over, so it can be paid. |
| `unpaidCount` | integer |  |
| `unpaidTotal` | number |  |
| `paidTotal` | number |  |
| `simulatedTotal` | number |  |
| `slips` | array of [PaySlipModel](#model-payslipmodel) |  |

### POST /api/admin/payroll/pay-all

Pays every unpaid payslip of a finished month.

**Access:** Admin

**Body** (`application/json`): `PayAllInput`

| Field | Type | Description |
| --- | --- | --- |
| `month` | string (date, yyyy-MM-dd) | Any date in the month; the first day is used. |

**Returns:** `ApiResult<PayAllResultModel>` → `result` is [PayAllResultModel](#model-payallresultmodel)

| Field | Type | Description |
| --- | --- | --- |
| `month` | string (date, yyyy-MM-dd) |  |
| `paidCount` | integer |  |
| `total` | number |  |

### GET /api/admin/payroll/slips/{id}

**Access:** Admin

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `id` | path | integer (int64) | yes |  |

**Returns:** `ApiResult<PaySlipModel>` → `result` is [PaySlipModel](#model-payslipmodel)

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer (int64) |  |
| `employeeId` | integer |  |
| `employeeName` | string |  |
| `employeeCode` | string |  |
| `parkingLotId` | integer, nullable |  |
| `lotName` | string |  |
| `month` | string (date, yyyy-MM-dd) |  |
| `kind` | string |  |
| `baseAmount` | number |  |
| `deductions` | number |  |
| `overtime` | number |  |
| `adjustments` | number |  |
| `netAmount` | number |  |
| `status` | string | "Unpaid" or "Paid"; "Estimate" for a month that has not ended. |
| `isSimulated` | boolean |  |
| `paidAt` | string (date-time, UTC), nullable |  |
| `lines` | array of [PayLineModel](#model-paylinemodel) |  |

### POST /api/admin/payroll/adjustments

Adds an amount (+ or −) with a reason to a month that is not paid yet.

**Access:** Admin

**Body** (`application/json`): `PayAdjustmentInput`

| Field | Type | Description |
| --- | --- | --- |
| `employeeId` | integer |  |
| `month` | string (date, yyyy-MM-dd) |  |
| `amount` | number |  |
| `reason` | string |  |

**Returns:** `ApiResult<PayrollReportModel>` → `result` is [PayrollReportModel](#model-payrollreportmodel)

| Field | Type | Description |
| --- | --- | --- |
| `month` | string (date, yyyy-MM-dd) |  |
| `monthEnded` | boolean | The month is over, so it can be paid. |
| `unpaidCount` | integer |  |
| `unpaidTotal` | number |  |
| `paidTotal` | number |  |
| `simulatedTotal` | number |  |
| `slips` | array of [PaySlipModel](#model-payslipmodel) |  |

## Manager: Staff accounts

| Method | Route | Access | Summary |
| --- | --- | --- | --- |
| GET | [`/api/manager/staff`](#get-apimanagerstaff) | Manager | Staff of the Manager's lots, filtered by lot, active state and a search term. |
| GET | [`/api/manager/staff/{id}`](#get-apimanagerstaffid) | Manager | One Staff account of the Manager's lots. |
| POST | [`/api/manager/staff`](#post-apimanagerstaff) | Manager | Creates a Staff account in one of the lots the Manager manages. |
| PUT | [`/api/manager/staff/{id}`](#put-apimanagerstaffid) | Manager | Updates a Staff member's personal and employment details. |
| PUT | [`/api/manager/staff/{id}/lot`](#put-apimanagerstaffidlot) | Manager | Moves a Staff member to another lot managed by the same Manager. |
| PATCH | [`/api/manager/staff/{id}/status`](#patch-apimanagerstaffidstatus) | Manager | Activates or locks a Staff account. |
| DELETE | [`/api/manager/staff/{id}`](#delete-apimanagerstaffid) | Manager | Soft delete: locks the account and marks the employee Terminated. |

### GET /api/manager/staff

Staff of the Manager's lots, filtered by lot, active state and a search term.

**Access:** Manager

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `parkingLotId` | query | integer (int32) | no |  |
| `isActive` | query | boolean | no |  |
| `searchTerm` | query | string | no |  |

**Returns:** `ApiResult<IEnumerable<EmployeeAccountResponseModel>>` → `result` is array of [EmployeeAccountResponseModel](#model-employeeaccountresponsemodel)

A Manager or Staff account with the lots it covers.

| Field | Type | Description |
| --- | --- | --- |
| `id` | string |  |
| `userName` | string |  |
| `fullName` | string |  |
| `email` | string |  |
| `phoneNumber` | string |  |
| `role` | string |  |
| `employeeCode` | string |  |
| `isActive` | boolean |  |
| `status` | string | Employee record status: Active, Inactive or Terminated. |
| `createdAt` | string (date-time, UTC), nullable |  |
| `employmentType` | string | Staff: "FullTime" (monthly salary) or "Backup" (paid by the hour). |
| `parkingLots` | array of [AssignedParkingLotModel](#model-assignedparkinglotmodel) | Managers: the lots they manage. Staff: the lot they work at. |

### GET /api/manager/staff/{id}

One Staff account of the Manager's lots.

**Access:** Manager

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `id` | path | string | yes |  |

**Returns:** `ApiResult<EmployeeAccountResponseModel>` → `result` is [EmployeeAccountResponseModel](#model-employeeaccountresponsemodel)

A Manager or Staff account with the lots it covers.

| Field | Type | Description |
| --- | --- | --- |
| `id` | string |  |
| `userName` | string |  |
| `fullName` | string |  |
| `email` | string |  |
| `phoneNumber` | string |  |
| `role` | string |  |
| `employeeCode` | string |  |
| `isActive` | boolean |  |
| `status` | string | Employee record status: Active, Inactive or Terminated. |
| `createdAt` | string (date-time, UTC), nullable |  |
| `employmentType` | string | Staff: "FullTime" (monthly salary) or "Backup" (paid by the hour). |
| `parkingLots` | array of [AssignedParkingLotModel](#model-assignedparkinglotmodel) | Managers: the lots they manage. Staff: the lot they work at. |

### POST /api/manager/staff

Creates a Staff account in one of the lots the Manager manages.

**Access:** Manager

**Body** (`application/json`): `CreateStaffAccountModel`

Manager creates a Staff account in one of the lots they manage.

| Field | Type | Description |
| --- | --- | --- |
| `userName` | string | Optional; derived from the email when empty. |
| `fullName` | string |  |
| `email` | string |  |
| `phoneNumber` | string |  |
| `password` | string |  |
| `confirmPassword` | string |  |
| `parkingLotId` | integer |  |
| `employmentType` | string | "FullTime" (default, monthly salary) or "Backup" (paid by the hour). |

**Returns:** `ApiResult<EmployeeAccountResponseModel>` → `result` is [EmployeeAccountResponseModel](#model-employeeaccountresponsemodel)

A Manager or Staff account with the lots it covers.

| Field | Type | Description |
| --- | --- | --- |
| `id` | string |  |
| `userName` | string |  |
| `fullName` | string |  |
| `email` | string |  |
| `phoneNumber` | string |  |
| `role` | string |  |
| `employeeCode` | string |  |
| `isActive` | boolean |  |
| `status` | string | Employee record status: Active, Inactive or Terminated. |
| `createdAt` | string (date-time, UTC), nullable |  |
| `employmentType` | string | Staff: "FullTime" (monthly salary) or "Backup" (paid by the hour). |
| `parkingLots` | array of [AssignedParkingLotModel](#model-assignedparkinglotmodel) | Managers: the lots they manage. Staff: the lot they work at. |

### PUT /api/manager/staff/{id}

Updates a Staff member's personal and employment details.

**Access:** Manager

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `id` | path | string | yes |  |

**Body** (`application/json`): `UpdateEmployeeAccountModel`

Admin edits a Manager, or a Manager edits one of their Staff.

| Field | Type | Description |
| --- | --- | --- |
| `fullName` | string |  |
| `email` | string |  |
| `phoneNumber` | string |  |
| `employmentType` | string | Staff only, optional: "FullTime" or "Backup". |

**Returns:** `ApiResult<EmployeeAccountResponseModel>` → `result` is [EmployeeAccountResponseModel](#model-employeeaccountresponsemodel)

A Manager or Staff account with the lots it covers.

| Field | Type | Description |
| --- | --- | --- |
| `id` | string |  |
| `userName` | string |  |
| `fullName` | string |  |
| `email` | string |  |
| `phoneNumber` | string |  |
| `role` | string |  |
| `employeeCode` | string |  |
| `isActive` | boolean |  |
| `status` | string | Employee record status: Active, Inactive or Terminated. |
| `createdAt` | string (date-time, UTC), nullable |  |
| `employmentType` | string | Staff: "FullTime" (monthly salary) or "Backup" (paid by the hour). |
| `parkingLots` | array of [AssignedParkingLotModel](#model-assignedparkinglotmodel) | Managers: the lots they manage. Staff: the lot they work at. |

### PUT /api/manager/staff/{id}/lot

Moves a Staff member to another lot managed by the same Manager.

**Access:** Manager

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `id` | path | string | yes |  |

**Body** (`application/json`): `AssignStaffParkingLotModel`

Manager moves a Staff member to another lot they manage.

| Field | Type | Description |
| --- | --- | --- |
| `parkingLotId` | integer |  |

**Returns:** `ApiResult<EmployeeAccountResponseModel>` → `result` is [EmployeeAccountResponseModel](#model-employeeaccountresponsemodel)

A Manager or Staff account with the lots it covers.

| Field | Type | Description |
| --- | --- | --- |
| `id` | string |  |
| `userName` | string |  |
| `fullName` | string |  |
| `email` | string |  |
| `phoneNumber` | string |  |
| `role` | string |  |
| `employeeCode` | string |  |
| `isActive` | boolean |  |
| `status` | string | Employee record status: Active, Inactive or Terminated. |
| `createdAt` | string (date-time, UTC), nullable |  |
| `employmentType` | string | Staff: "FullTime" (monthly salary) or "Backup" (paid by the hour). |
| `parkingLots` | array of [AssignedParkingLotModel](#model-assignedparkinglotmodel) | Managers: the lots they manage. Staff: the lot they work at. |

### PATCH /api/manager/staff/{id}/status

Activates or locks a Staff account.

**Access:** Manager

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `id` | path | string | yes |  |

**Body** (`application/json`): `UpdateUserStatusModel`

| Field | Type | Description |
| --- | --- | --- |
| `isActive` | boolean |  |

**Returns:** `ApiResult<EmployeeAccountResponseModel>` → `result` is [EmployeeAccountResponseModel](#model-employeeaccountresponsemodel)

A Manager or Staff account with the lots it covers.

| Field | Type | Description |
| --- | --- | --- |
| `id` | string |  |
| `userName` | string |  |
| `fullName` | string |  |
| `email` | string |  |
| `phoneNumber` | string |  |
| `role` | string |  |
| `employeeCode` | string |  |
| `isActive` | boolean |  |
| `status` | string | Employee record status: Active, Inactive or Terminated. |
| `createdAt` | string (date-time, UTC), nullable |  |
| `employmentType` | string | Staff: "FullTime" (monthly salary) or "Backup" (paid by the hour). |
| `parkingLots` | array of [AssignedParkingLotModel](#model-assignedparkinglotmodel) | Managers: the lots they manage. Staff: the lot they work at. |

### DELETE /api/manager/staff/{id}

Soft delete: locks the account and marks the employee Terminated.

**Access:** Manager

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `id` | path | string | yes |  |

**Returns:** `ApiResult<bool>` → `result` is boolean

## Manager: operations and approvals

| Method | Route | Access | Summary |
| --- | --- | --- | --- |
| GET | [`/api/manager/lots/{lotId}/cash-closes`](#get-apimanagerlotslotidcash-closes) | Manager, Admin | Staff cash closes of the lot: waiting for confirmation by default, or one status. |
| POST | [`/api/manager/cash-closes/{id}/confirm`](#post-apimanagercash-closesidconfirm) | Manager, Admin | Confirms a Staff cash close (never one's own); a difference needs a note. |
| GET | [`/api/manager/lots/{lotId}/cash-top-ups`](#get-apimanagerlotslotidcash-top-ups) | Manager, Admin | Staff requests for more banknotes in their drawer: waiting ones by default, or one status. |
| POST | [`/api/manager/cash-top-ups/{id}/approve`](#post-apimanagercash-top-upsidapprove) | Manager, Admin | Approves a request: the banknotes count as cash put into the Staff's open drawer. |
| POST | [`/api/manager/cash-top-ups/{id}/reject`](#post-apimanagercash-top-upsidreject) | Manager, Admin | Rejects a request with a reason the Staff sees. |
| GET | [`/api/manager/lots/{lotId}/occupancy`](#get-apimanagerlotslotidoccupancy) | Manager, Admin | Live occupied and free bays of a lot the Manager runs: in total, per vehicle family and per zone. |
| GET | [`/api/manager/lots/{lotId}/reservations`](#get-apimanagerlotslotidreservations) | Manager, Admin | Reservations of a lot, filtered by status and arrival time range. |

### GET /api/manager/lots/{lotId}/cash-closes

Staff cash closes of the lot: waiting for confirmation by default, or one status.

**Access:** Manager, Admin

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `lotId` | path | integer (int32) | yes |  |
| `status` | query | string | no |  |

**Returns:** `ApiResult<IReadOnlyList<CashDrawerModel>>` → `result` is array of [CashDrawerModel](#model-cashdrawermodel)

A Staff cash drawer: the float, the cash taken and the running cash total.

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer (int64), nullable | Null when no drawer is open yet today (Status NotOpened). |
| `parkingLotId` | integer |  |
| `staffUserId` | string |  |
| `staffName` | string |  |
| `businessDate` | string (date, yyyy-MM-dd) |  |
| `closeNo` | integer |  |
| `status` | string | NotOpened, Open, Closed or Confirmed (HasDifference only on drawers closed with a count, before 2026-11-15). |
| `openedAt` | string (date-time, UTC), nullable |  |
| `floatTotal` | number |  |
| `cashCollected` | number | Cash fees this Staff recorded while the drawer was open (the change given back is not kept). |
| `cashPayments` | integer |  |
| `cashTotal` | number | Cash in the drawer: float + cash collected + approved top-ups. Live while open, frozen at the close. |
| `countedTotal` | number, nullable | Only on drawers closed with a banknote count (before 2026-11-15). |
| `difference` | number, nullable | Counted − expected on those older drawers; negative when cash was missing. |
| `differenceReason` | string |  |
| `closedAt` | string (date-time, UTC), nullable |  |
| `confirmedBy` | string |  |
| `confirmedByName` | string |  |
| `confirmedAt` | string (date-time, UTC), nullable |  |
| `confirmNote` | string |  |
| `defaultFloat` | number | The standard float a drawer opened by the system starts with, in VND. |
| `topUpTotal` | number | Cash the Manager approved into this drawer (already in CashTotal). |
| `topUps` | array of [CashTopUpModel](#model-cashtopupmodel) | Every request for more cash made for this drawer, newest first. |

### POST /api/manager/cash-closes/{id}/confirm

Confirms a Staff cash close (never one's own); a difference needs a note.

**Access:** Manager, Admin

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `id` | path | integer (int64) | yes |  |

**Body** (`application/json`): `ConfirmCashCloseModel`

| Field | Type | Description |
| --- | --- | --- |
| `note` | string | Optional; required only for an older close that was counted with a difference. |

**Returns:** `ApiResult<CashDrawerModel>` → `result` is [CashDrawerModel](#model-cashdrawermodel)

A Staff cash drawer: the float, the cash taken and the running cash total.

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer (int64), nullable | Null when no drawer is open yet today (Status NotOpened). |
| `parkingLotId` | integer |  |
| `staffUserId` | string |  |
| `staffName` | string |  |
| `businessDate` | string (date, yyyy-MM-dd) |  |
| `closeNo` | integer |  |
| `status` | string | NotOpened, Open, Closed or Confirmed (HasDifference only on drawers closed with a count, before 2026-11-15). |
| `openedAt` | string (date-time, UTC), nullable |  |
| `floatTotal` | number |  |
| `cashCollected` | number | Cash fees this Staff recorded while the drawer was open (the change given back is not kept). |
| `cashPayments` | integer |  |
| `cashTotal` | number | Cash in the drawer: float + cash collected + approved top-ups. Live while open, frozen at the close. |
| `countedTotal` | number, nullable | Only on drawers closed with a banknote count (before 2026-11-15). |
| `difference` | number, nullable | Counted − expected on those older drawers; negative when cash was missing. |
| `differenceReason` | string |  |
| `closedAt` | string (date-time, UTC), nullable |  |
| `confirmedBy` | string |  |
| `confirmedByName` | string |  |
| `confirmedAt` | string (date-time, UTC), nullable |  |
| `confirmNote` | string |  |
| `defaultFloat` | number | The standard float a drawer opened by the system starts with, in VND. |
| `topUpTotal` | number | Cash the Manager approved into this drawer (already in CashTotal). |
| `topUps` | array of [CashTopUpModel](#model-cashtopupmodel) | Every request for more cash made for this drawer, newest first. |

### GET /api/manager/lots/{lotId}/cash-top-ups

Staff requests for more banknotes in their drawer: waiting ones by default, or one status.

**Access:** Manager, Admin

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `lotId` | path | integer (int32) | yes |  |
| `status` | query | string | no |  |

**Returns:** `ApiResult<IReadOnlyList<CashTopUpModel>>` → `result` is array of [CashTopUpModel](#model-cashtopupmodel)

A request for more cash in a Staff cash drawer.

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer (int64) |  |
| `parkingLotId` | integer |  |
| `drawerId` | integer (int64) |  |
| `closeNo` | integer |  |
| `staffUserId` | string |  |
| `staffName` | string |  |
| `total` | number |  |
| `reason` | string |  |
| `status` | string | Pending, Approved, Rejected or Cancelled. |
| `createdAt` | string (date-time, UTC) |  |
| `decidedBy` | string |  |
| `decidedByName` | string |  |
| `decidedAt` | string (date-time, UTC), nullable |  |
| `decisionNote` | string |  |
| `drawerOpen` | boolean | The drawer is still open, so the cash can still go into it. |

### POST /api/manager/cash-top-ups/{id}/approve

Approves a request: the banknotes count as cash put into the Staff's open drawer.

**Access:** Manager, Admin

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `id` | path | integer (int64) | yes |  |

**Body** (`application/json`): `DecideCashTopUpModel`

| Field | Type | Description |
| --- | --- | --- |
| `note` | string | Optional when approving, required when rejecting. |

**Returns:** `ApiResult<CashTopUpModel>` → `result` is [CashTopUpModel](#model-cashtopupmodel)

A request for more cash in a Staff cash drawer.

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer (int64) |  |
| `parkingLotId` | integer |  |
| `drawerId` | integer (int64) |  |
| `closeNo` | integer |  |
| `staffUserId` | string |  |
| `staffName` | string |  |
| `total` | number |  |
| `reason` | string |  |
| `status` | string | Pending, Approved, Rejected or Cancelled. |
| `createdAt` | string (date-time, UTC) |  |
| `decidedBy` | string |  |
| `decidedByName` | string |  |
| `decidedAt` | string (date-time, UTC), nullable |  |
| `decisionNote` | string |  |
| `drawerOpen` | boolean | The drawer is still open, so the cash can still go into it. |

### POST /api/manager/cash-top-ups/{id}/reject

Rejects a request with a reason the Staff sees.

**Access:** Manager, Admin

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `id` | path | integer (int64) | yes |  |

**Body** (`application/json`): `DecideCashTopUpModel`

| Field | Type | Description |
| --- | --- | --- |
| `note` | string | Optional when approving, required when rejecting. |

**Returns:** `ApiResult<CashTopUpModel>` → `result` is [CashTopUpModel](#model-cashtopupmodel)

A request for more cash in a Staff cash drawer.

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer (int64) |  |
| `parkingLotId` | integer |  |
| `drawerId` | integer (int64) |  |
| `closeNo` | integer |  |
| `staffUserId` | string |  |
| `staffName` | string |  |
| `total` | number |  |
| `reason` | string |  |
| `status` | string | Pending, Approved, Rejected or Cancelled. |
| `createdAt` | string (date-time, UTC) |  |
| `decidedBy` | string |  |
| `decidedByName` | string |  |
| `decidedAt` | string (date-time, UTC), nullable |  |
| `decisionNote` | string |  |
| `drawerOpen` | boolean | The drawer is still open, so the cash can still go into it. |

### GET /api/manager/lots/{lotId}/occupancy

Live occupied and free bays of a lot the Manager runs: in total, per vehicle family and per zone.

**Access:** Manager, Admin

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `lotId` | path | integer (int32) | yes |  |

**Returns:** `ApiResult<LotOccupancyModel>` → `result` is [LotOccupancyModel](#model-lotoccupancymodel)

Live occupancy of one lot from its zone counters (walk-ins and bookings alike).

| Field | Type | Description |
| --- | --- | --- |
| `parkingLotId` | integer |  |
| `totalBays` | integer |  |
| `occupiedBays` | integer |  |
| `freeBays` | integer |  |
| `occupancyRate` | number | Occupied bays over total bays, 0-100, one decimal. |
| `baysByVehicle` | array of [PublicLotBaysModel](#model-publiclotbaysmodel) | Free and total bays per vehicle family (CAR, MOTORBIKE). |
| `zones` | array of [LotZoneOccupancyModel](#model-lotzoneoccupancymodel) |  |

### GET /api/manager/lots/{lotId}/reservations

Reservations of a lot, filtered by status and arrival time range.

**Access:** Manager, Admin

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `lotId` | path | integer (int32) | yes |  |
| `status` | query | string | no |  |
| `from` | query | string (date-time) | no |  |
| `to` | query | string (date-time) | no |  |

**Returns:** `ApiResult<IReadOnlyList<ReservationResponseModel>>` → `result` is array of [ReservationResponseModel](#model-reservationresponsemodel)

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer (int64) |  |
| `code` | string |  |
| `status` | string |  |
| `parkingLotId` | integer |  |
| `parkingLotName` | string |  |
| `parkingLotAddress` | string |  |
| `parkingLotDistrict` | string |  |
| `zoneId` | integer, nullable |  |
| `zoneName` | string |  |
| `slotId` | integer, nullable |  |
| `slotCode` | string |  |
| `vehicleId` | string (uuid) |  |
| `plateNumber` | string |  |
| `vehicleLabel` | string | Brand and model of the booked vehicle, e.g. "Toyota Camry". |
| `arrivalTime` | string (date-time, UTC) |  |
| `bookingMode` | string | "Scheduled" or "PayAsYouGo". |
| `departureTime` | string (date-time, UTC), nullable | Planned departure of a Scheduled booking (null for pay-as-you-go). |
| `isSlotHeld` | boolean | The bay is marked Reserved for this booking now (it is locked shortly before arrival). |
| `checkInFrom` | string (date-time, UTC) | Check-in window. |
| `checkInUntil` | string (date-time, UTC) |  |
| `depositAmount` | number |  |
| `hasDeposit` | boolean | False for a booking made without a deposit (shorter hold, nothing to pay or refund). |
| `holdMinutes` | integer | Minutes the slot is held after the arrival time: 30 with a deposit, 15 without. |
| `holdSeconds` | integer | The same hold in seconds (a simulated hold can be shorter than a minute). |
| `depositDueAt` | string (date-time, UTC), nullable | Pay the deposit before this or the reservation expires. |
| `refundAmount` | number |  |
| `cancelReason` | string |  |
| `cancelledBy` | string |  |
| `createdAt` | string (date-time, UTC) |  |
| `confirmedAt` | string (date-time, UTC), nullable |  |
| `canChange` | boolean | The arrival time / slot can still be changed. |
| `canCancel` | boolean |  |
| `refundIfCancelledNow` | number | What a cancellation now would refund. |
| `pendingPayment` | [PaymentResponseModel](#model-paymentresponsemodel) | The open deposit payment, if one was started. |

## Manager: pricing

| Method | Route | Access | Summary |
| --- | --- | --- | --- |
| GET | [`/api/manager/lots/{lotId}/pricing-rules`](#get-apimanagerlotslotidpricing-rules) | Manager, Admin | Retrieves all pricing rules for a lot, optionally filtered by status. |
| GET | [`/api/manager/lots/{lotId}/pricing-rules/{id}`](#get-apimanagerlotslotidpricing-rulesid) | Manager, Admin | Gets a specific pricing rule by ID for a lot. |
| POST | [`/api/manager/lots/{lotId}/pricing-rules`](#post-apimanagerlotslotidpricing-rules) | Manager, Admin | Creates a new pricing rule for a lot. |
| PUT | [`/api/manager/lots/{lotId}/pricing-rules/{id}`](#put-apimanagerlotslotidpricing-rulesid) | Manager, Admin | Updates a pricing rule. A new price is live at once and, for an Active rule, every customer is told. |
| PATCH | [`/api/manager/lots/{lotId}/pricing-rules/{id}/status`](#patch-apimanagerlotslotidpricing-rulesidstatus) | Manager, Admin | Updates the status of a pricing rule (e.g. Draft -> Active, Active -> Inactive, or Archived). |
| DELETE | [`/api/manager/lots/{lotId}/pricing-rules/{id}`](#delete-apimanagerlotslotidpricing-rulesid) | Manager, Admin | Soft deletes / archives a pricing rule. |
| GET | [`/api/manager/lots/{lotId}/pricing-rules/history`](#get-apimanagerlotslotidpricing-ruleshistory) | Manager, Admin | The lot's pricing history, newest first: every price change, status change and draft, with who and when. |
| GET | [`/api/manager/lots/{lotId}/pricing-rules/drafts`](#get-apimanagerlotslotidpricing-rulesdrafts) | Manager, Admin | The lot's open price drafts: price changes saved for later, not charged by the gates. |
| POST | [`/api/manager/lots/{lotId}/pricing-rules/{id}/drafts`](#post-apimanagerlotslotidpricing-rulesiddrafts) | Manager, Admin | Saves a price change of a rule as a draft. Nothing changes at the gates until it is applied. |
| PUT | [`/api/manager/lots/{lotId}/pricing-rules/{id}/drafts/{draftId}`](#put-apimanagerlotslotidpricing-rulesiddraftsdraftid) | Manager, Admin | Replaces the values and note of an open draft; it is then based on the rule's current version. |
| POST | [`/api/manager/lots/{lotId}/pricing-rules/{id}/drafts/{draftId}/apply`](#post-apimanagerlotslotidpricing-rulesiddraftsdraftidapply) | Manager, Admin | Applies an open draft: its prices go live at once, exactly like saving them on the rule, and the draft closes. |
| DELETE | [`/api/manager/lots/{lotId}/pricing-rules/{id}/drafts/{draftId}`](#delete-apimanagerlotslotidpricing-rulesiddraftsdraftid) | Manager, Admin | Discards an open draft. The draft is kept as a record but no longer listed. |

### GET /api/manager/lots/{lotId}/pricing-rules

Retrieves all pricing rules for a lot, optionally filtered by status.

**Access:** Manager, Admin

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `lotId` | path | integer (int32) | yes | The parking lot. |
| `status` | query | string | no | Optional rule status filter (Draft, Active, Inactive, Archived). |

**Returns:** `ApiResult<IReadOnlyList<PricingRuleModel>>` → `result` is array of [PricingRuleModel](#model-pricingrulemodel)

Detailed DTO for a pricing rule / tariff configuration.

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer |  |
| `code` | string |  |
| `name` | string |  |
| `parkingLotId` | integer, nullable |  |
| `zoneId` | integer, nullable |  |
| `vehicleTypeId` | integer |  |
| `vehicleTypeCode` | string |  |
| `vehicleTypeName` | string |  |
| `chargeModel` | string | "Block" (default), "Hourly", "PerEntry", or "DayNight". |
| `entryFee` | number |  |
| `firstBlockMinutes` | integer, nullable |  |
| `firstBlockPrice` | number, nullable |  |
| `blockMinutes` | integer, nullable |  |
| `blockPrice` | number, nullable |  |
| `dayStartTime` | string (time, HH:mm:ss), nullable |  |
| `nightStartTime` | string (time, HH:mm:ss), nullable |  |
| `dayPrice` | number, nullable |  |
| `nightPrice` | number, nullable |  |
| `maxDailyFee` | number, nullable |  |
| `graceMinutes` | integer |  |
| `overnightSurcharge` | number |  |
| `overstayAfterHours` | integer, nullable |  |
| `overstaySurchargePerDay` | number |  |
| `lostTicketFee` | number |  |
| `noShowFee` | number |  |
| `bookedBayCompensation` | number | Paid into the customer's XXIV wallet when a walk-in took their booked bay and no other bay was free. |
| `penaltyFee` | number | Owed at check-out by a vehicle towed out of a booked bay (a walk-in in the wrong bay, or an overstay). |
| `currency` | string |  |
| `priority` | integer |  |
| `effectiveFrom` | string (date-time, UTC) |  |
| `effectiveTo` | string (date-time, UTC), nullable |  |
| `status` | string | "Draft", "Active", "Inactive", "Archived". |
| `versionNo` | integer |  |
| `approvedBy` | string |  |
| `approvedAt` | string (date-time, UTC), nullable |  |
| `createdBy` | string |  |
| `createdAt` | string (date-time, UTC) |  |
| `updatedAt` | string (date-time, UTC), nullable |  |
| `priceUpdateStatus` | string | What happened to the charging fields of the last update, one of `PriceUpdateStatuses`: "Applied" (live now) or "Unchanged" (same as the live price). Null outside an update response. |

### GET /api/manager/lots/{lotId}/pricing-rules/{id}

Gets a specific pricing rule by ID for a lot.

**Access:** Manager, Admin

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `lotId` | path | integer (int32) | yes |  |
| `id` | path | integer (int32) | yes |  |

**Returns:** `ApiResult<PricingRuleModel>` → `result` is [PricingRuleModel](#model-pricingrulemodel)

Detailed DTO for a pricing rule / tariff configuration.

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer |  |
| `code` | string |  |
| `name` | string |  |
| `parkingLotId` | integer, nullable |  |
| `zoneId` | integer, nullable |  |
| `vehicleTypeId` | integer |  |
| `vehicleTypeCode` | string |  |
| `vehicleTypeName` | string |  |
| `chargeModel` | string | "Block" (default), "Hourly", "PerEntry", or "DayNight". |
| `entryFee` | number |  |
| `firstBlockMinutes` | integer, nullable |  |
| `firstBlockPrice` | number, nullable |  |
| `blockMinutes` | integer, nullable |  |
| `blockPrice` | number, nullable |  |
| `dayStartTime` | string (time, HH:mm:ss), nullable |  |
| `nightStartTime` | string (time, HH:mm:ss), nullable |  |
| `dayPrice` | number, nullable |  |
| `nightPrice` | number, nullable |  |
| `maxDailyFee` | number, nullable |  |
| `graceMinutes` | integer |  |
| `overnightSurcharge` | number |  |
| `overstayAfterHours` | integer, nullable |  |
| `overstaySurchargePerDay` | number |  |
| `lostTicketFee` | number |  |
| `noShowFee` | number |  |
| `bookedBayCompensation` | number | Paid into the customer's XXIV wallet when a walk-in took their booked bay and no other bay was free. |
| `penaltyFee` | number | Owed at check-out by a vehicle towed out of a booked bay (a walk-in in the wrong bay, or an overstay). |
| `currency` | string |  |
| `priority` | integer |  |
| `effectiveFrom` | string (date-time, UTC) |  |
| `effectiveTo` | string (date-time, UTC), nullable |  |
| `status` | string | "Draft", "Active", "Inactive", "Archived". |
| `versionNo` | integer |  |
| `approvedBy` | string |  |
| `approvedAt` | string (date-time, UTC), nullable |  |
| `createdBy` | string |  |
| `createdAt` | string (date-time, UTC) |  |
| `updatedAt` | string (date-time, UTC), nullable |  |
| `priceUpdateStatus` | string | What happened to the charging fields of the last update, one of `PriceUpdateStatuses`: "Applied" (live now) or "Unchanged" (same as the live price). Null outside an update response. |

### POST /api/manager/lots/{lotId}/pricing-rules

Creates a new pricing rule for a lot.

**Access:** Manager, Admin

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `lotId` | path | integer (int32) | yes |  |

**Body** (`application/json`): `CreatePricingRuleModel`

Request DTO to create a new pricing rule for a parking lot.

| Field | Type | Description |
| --- | --- | --- |
| `code` | string |  |
| `name` | string |  |
| `zoneId` | integer, nullable |  |
| `vehicleTypeId` | integer |  |
| `chargeModel` | string |  |
| `entryFee` | number |  |
| `firstBlockMinutes` | integer, nullable |  |
| `firstBlockPrice` | number, nullable |  |
| `blockMinutes` | integer, nullable |  |
| `blockPrice` | number, nullable |  |
| `dayStartTime` | string (time, HH:mm:ss), nullable |  |
| `nightStartTime` | string (time, HH:mm:ss), nullable |  |
| `dayPrice` | number, nullable |  |
| `nightPrice` | number, nullable |  |
| `maxDailyFee` | number, nullable |  |
| `graceMinutes` | integer |  |
| `overnightSurcharge` | number |  |
| `overstayAfterHours` | integer, nullable |  |
| `overstaySurchargePerDay` | number |  |
| `lostTicketFee` | number |  |
| `noShowFee` | number |  |
| `bookedBayCompensation` | number | Paid into the customer's XXIV wallet when a walk-in took their booked bay and no other bay was free. |
| `penaltyFee` | number, nullable | Owed at check-out by a vehicle towed out of a booked bay. Left out: the default of the vehicle type (new rule) or the current value. |
| `currency` | string |  |
| `priority` | integer |  |
| `effectiveFrom` | string (date-time, UTC), nullable |  |
| `effectiveTo` | string (date-time, UTC), nullable |  |
| `status` | string |  |

**Returns:** `ApiResult<PricingRuleModel>` → `result` is [PricingRuleModel](#model-pricingrulemodel)

Detailed DTO for a pricing rule / tariff configuration.

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer |  |
| `code` | string |  |
| `name` | string |  |
| `parkingLotId` | integer, nullable |  |
| `zoneId` | integer, nullable |  |
| `vehicleTypeId` | integer |  |
| `vehicleTypeCode` | string |  |
| `vehicleTypeName` | string |  |
| `chargeModel` | string | "Block" (default), "Hourly", "PerEntry", or "DayNight". |
| `entryFee` | number |  |
| `firstBlockMinutes` | integer, nullable |  |
| `firstBlockPrice` | number, nullable |  |
| `blockMinutes` | integer, nullable |  |
| `blockPrice` | number, nullable |  |
| `dayStartTime` | string (time, HH:mm:ss), nullable |  |
| `nightStartTime` | string (time, HH:mm:ss), nullable |  |
| `dayPrice` | number, nullable |  |
| `nightPrice` | number, nullable |  |
| `maxDailyFee` | number, nullable |  |
| `graceMinutes` | integer |  |
| `overnightSurcharge` | number |  |
| `overstayAfterHours` | integer, nullable |  |
| `overstaySurchargePerDay` | number |  |
| `lostTicketFee` | number |  |
| `noShowFee` | number |  |
| `bookedBayCompensation` | number | Paid into the customer's XXIV wallet when a walk-in took their booked bay and no other bay was free. |
| `penaltyFee` | number | Owed at check-out by a vehicle towed out of a booked bay (a walk-in in the wrong bay, or an overstay). |
| `currency` | string |  |
| `priority` | integer |  |
| `effectiveFrom` | string (date-time, UTC) |  |
| `effectiveTo` | string (date-time, UTC), nullable |  |
| `status` | string | "Draft", "Active", "Inactive", "Archived". |
| `versionNo` | integer |  |
| `approvedBy` | string |  |
| `approvedAt` | string (date-time, UTC), nullable |  |
| `createdBy` | string |  |
| `createdAt` | string (date-time, UTC) |  |
| `updatedAt` | string (date-time, UTC), nullable |  |
| `priceUpdateStatus` | string | What happened to the charging fields of the last update, one of `PriceUpdateStatuses`: "Applied" (live now) or "Unchanged" (same as the live price). Null outside an update response. |

### PUT /api/manager/lots/{lotId}/pricing-rules/{id}

Updates a pricing rule. A new price is live at once and, for an Active rule, every customer is told.

**Access:** Manager, Admin

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `lotId` | path | integer (int32) | yes | The parking lot the rule belongs to. |
| `id` | path | integer (int32) | yes | The pricing rule. |

**Body** (`application/json`): `UpdatePricingRuleModel`

Request DTO to update an existing pricing rule.

| Field | Type | Description |
| --- | --- | --- |
| `name` | string |  |
| `zoneId` | integer, nullable |  |
| `vehicleTypeId` | integer |  |
| `chargeModel` | string |  |
| `entryFee` | number |  |
| `firstBlockMinutes` | integer, nullable |  |
| `firstBlockPrice` | number, nullable |  |
| `blockMinutes` | integer, nullable |  |
| `blockPrice` | number, nullable |  |
| `dayStartTime` | string (time, HH:mm:ss), nullable |  |
| `nightStartTime` | string (time, HH:mm:ss), nullable |  |
| `dayPrice` | number, nullable |  |
| `nightPrice` | number, nullable |  |
| `maxDailyFee` | number, nullable |  |
| `graceMinutes` | integer |  |
| `overnightSurcharge` | number |  |
| `overstayAfterHours` | integer, nullable |  |
| `overstaySurchargePerDay` | number |  |
| `lostTicketFee` | number |  |
| `noShowFee` | number |  |
| `bookedBayCompensation` | number | Paid into the customer's XXIV wallet when a walk-in took their booked bay and no other bay was free. |
| `penaltyFee` | number, nullable | Owed at check-out by a vehicle towed out of a booked bay. Left out: the default of the vehicle type (new rule) or the current value. |
| `priority` | integer |  |
| `effectiveFrom` | string (date-time, UTC) |  |
| `effectiveTo` | string (date-time, UTC), nullable |  |
| `status` | string |  |
| `reason` | string |  |

**Returns:** `ApiResult<PricingRuleModel>` → `result` is [PricingRuleModel](#model-pricingrulemodel)

Detailed DTO for a pricing rule / tariff configuration.

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer |  |
| `code` | string |  |
| `name` | string |  |
| `parkingLotId` | integer, nullable |  |
| `zoneId` | integer, nullable |  |
| `vehicleTypeId` | integer |  |
| `vehicleTypeCode` | string |  |
| `vehicleTypeName` | string |  |
| `chargeModel` | string | "Block" (default), "Hourly", "PerEntry", or "DayNight". |
| `entryFee` | number |  |
| `firstBlockMinutes` | integer, nullable |  |
| `firstBlockPrice` | number, nullable |  |
| `blockMinutes` | integer, nullable |  |
| `blockPrice` | number, nullable |  |
| `dayStartTime` | string (time, HH:mm:ss), nullable |  |
| `nightStartTime` | string (time, HH:mm:ss), nullable |  |
| `dayPrice` | number, nullable |  |
| `nightPrice` | number, nullable |  |
| `maxDailyFee` | number, nullable |  |
| `graceMinutes` | integer |  |
| `overnightSurcharge` | number |  |
| `overstayAfterHours` | integer, nullable |  |
| `overstaySurchargePerDay` | number |  |
| `lostTicketFee` | number |  |
| `noShowFee` | number |  |
| `bookedBayCompensation` | number | Paid into the customer's XXIV wallet when a walk-in took their booked bay and no other bay was free. |
| `penaltyFee` | number | Owed at check-out by a vehicle towed out of a booked bay (a walk-in in the wrong bay, or an overstay). |
| `currency` | string |  |
| `priority` | integer |  |
| `effectiveFrom` | string (date-time, UTC) |  |
| `effectiveTo` | string (date-time, UTC), nullable |  |
| `status` | string | "Draft", "Active", "Inactive", "Archived". |
| `versionNo` | integer |  |
| `approvedBy` | string |  |
| `approvedAt` | string (date-time, UTC), nullable |  |
| `createdBy` | string |  |
| `createdAt` | string (date-time, UTC) |  |
| `updatedAt` | string (date-time, UTC), nullable |  |
| `priceUpdateStatus` | string | What happened to the charging fields of the last update, one of `PriceUpdateStatuses`: "Applied" (live now) or "Unchanged" (same as the live price). Null outside an update response. |

### PATCH /api/manager/lots/{lotId}/pricing-rules/{id}/status

Updates the status of a pricing rule (e.g. Draft -> Active, Active -> Inactive, or Archived).

**Access:** Manager, Admin

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `lotId` | path | integer (int32) | yes |  |
| `id` | path | integer (int32) | yes |  |

**Body** (`application/json`): `SetPricingRuleStatusModel`

Request DTO to change the lifecycle status of a pricing rule.

| Field | Type | Description |
| --- | --- | --- |
| `status` | string |  |
| `reason` | string |  |

**Returns:** `ApiResult<PricingRuleModel>` → `result` is [PricingRuleModel](#model-pricingrulemodel)

Detailed DTO for a pricing rule / tariff configuration.

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer |  |
| `code` | string |  |
| `name` | string |  |
| `parkingLotId` | integer, nullable |  |
| `zoneId` | integer, nullable |  |
| `vehicleTypeId` | integer |  |
| `vehicleTypeCode` | string |  |
| `vehicleTypeName` | string |  |
| `chargeModel` | string | "Block" (default), "Hourly", "PerEntry", or "DayNight". |
| `entryFee` | number |  |
| `firstBlockMinutes` | integer, nullable |  |
| `firstBlockPrice` | number, nullable |  |
| `blockMinutes` | integer, nullable |  |
| `blockPrice` | number, nullable |  |
| `dayStartTime` | string (time, HH:mm:ss), nullable |  |
| `nightStartTime` | string (time, HH:mm:ss), nullable |  |
| `dayPrice` | number, nullable |  |
| `nightPrice` | number, nullable |  |
| `maxDailyFee` | number, nullable |  |
| `graceMinutes` | integer |  |
| `overnightSurcharge` | number |  |
| `overstayAfterHours` | integer, nullable |  |
| `overstaySurchargePerDay` | number |  |
| `lostTicketFee` | number |  |
| `noShowFee` | number |  |
| `bookedBayCompensation` | number | Paid into the customer's XXIV wallet when a walk-in took their booked bay and no other bay was free. |
| `penaltyFee` | number | Owed at check-out by a vehicle towed out of a booked bay (a walk-in in the wrong bay, or an overstay). |
| `currency` | string |  |
| `priority` | integer |  |
| `effectiveFrom` | string (date-time, UTC) |  |
| `effectiveTo` | string (date-time, UTC), nullable |  |
| `status` | string | "Draft", "Active", "Inactive", "Archived". |
| `versionNo` | integer |  |
| `approvedBy` | string |  |
| `approvedAt` | string (date-time, UTC), nullable |  |
| `createdBy` | string |  |
| `createdAt` | string (date-time, UTC) |  |
| `updatedAt` | string (date-time, UTC), nullable |  |
| `priceUpdateStatus` | string | What happened to the charging fields of the last update, one of `PriceUpdateStatuses`: "Applied" (live now) or "Unchanged" (same as the live price). Null outside an update response. |

### DELETE /api/manager/lots/{lotId}/pricing-rules/{id}

Soft deletes / archives a pricing rule.

**Access:** Manager, Admin

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `lotId` | path | integer (int32) | yes |  |
| `id` | path | integer (int32) | yes |  |

**Returns:** `ApiResult<bool>` → `result` is boolean

### GET /api/manager/lots/{lotId}/pricing-rules/history

The lot's pricing history, newest first: every price change, status change and draft, with who and when.

**Access:** Manager, Admin

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `lotId` | path | integer (int32) | yes | The parking lot. |
| `ruleId` | query | integer (int32) | no | Only this rule's history, when set. |
| `take` | query | integer (int32) | no | How many entries, 1 to 500 (default 100). |

**Returns:** `ApiResult<IReadOnlyList<PricingRuleHistoryModel>>` → `result` is array of [PricingRuleHistoryModel](#model-pricingrulehistorymodel)

One entry of a lot's pricing history: who changed which rule, when, and what changed.

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer (int64) |  |
| `pricingRuleId` | integer |  |
| `ruleName` | string |  |
| `vehicleTypeCode` | string |  |
| `vehicleTypeName` | string |  |
| `changeType` | string | One of `PricingHistoryChangeTypes`. |
| `versionNo` | integer, nullable | The rule version after the change, when the row records it. |
| `draftId` | integer, nullable | The draft the row is about (draft rows and applied drafts), when known. |
| `changedBy` | string |  |
| `changedByName` | string |  |
| `changedByRole` | string | "Admin" or "Manager" when the account is known. |
| `changedAt` | string (date-time, UTC) |  |
| `reason` | string |  |
| `changes` | array of [PricingFieldChangeModel](#model-pricingfieldchangemodel) | The fields that changed. For a created rule, its starting values (old value null); for a draft, what it proposes compared with the live prices at that time. |

### GET /api/manager/lots/{lotId}/pricing-rules/drafts

The lot's open price drafts: price changes saved for later, not charged by the gates.

**Access:** Manager, Admin

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `lotId` | path | integer (int32) | yes |  |

**Returns:** `ApiResult<IReadOnlyList<PricingRuleDraftModel>>` → `result` is array of [PricingRuleDraftModel](#model-pricingruledraftmodel)

A price change saved as a draft for one pricing rule.

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer |  |
| `pricingRuleId` | integer |  |
| `values` | [UpdatePricingRuleModel](#model-updatepricingrulemodel) | The proposed values, in the same shape as a rule update. |
| `note` | string |  |
| `baseVersionNo` | integer | The rule version the draft was based on. |
| `currentVersionNo` | integer | The rule's live version now; when it is newer than `BaseVersionNo` the prices changed since. |
| `status` | string | "Open", "Applied" or "Discarded". |
| `createdBy` | string |  |
| `createdByName` | string | The full name of the Manager who saved the draft, when known. |
| `createdAt` | string (date-time, UTC) |  |
| `updatedAt` | string (date-time, UTC), nullable |  |

### POST /api/manager/lots/{lotId}/pricing-rules/{id}/drafts

Saves a price change of a rule as a draft. Nothing changes at the gates until it is applied.

**Access:** Manager, Admin

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `lotId` | path | integer (int32) | yes | The parking lot the rule belongs to. |
| `id` | path | integer (int32) | yes | The pricing rule. |

**Body** (`application/json`): `SavePricingRuleDraftModel`

Request to save (create or update) a price change as a draft.

| Field | Type | Description |
| --- | --- | --- |
| `values` | [UpdatePricingRuleModel](#model-updatepricingrulemodel) | The proposed values, in the same shape as a rule update. |
| `note` | string | Optional note, up to 500 characters. |

**Returns:** `ApiResult<PricingRuleDraftModel>` → `result` is [PricingRuleDraftModel](#model-pricingruledraftmodel)

A price change saved as a draft for one pricing rule.

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer |  |
| `pricingRuleId` | integer |  |
| `values` | [UpdatePricingRuleModel](#model-updatepricingrulemodel) | The proposed values, in the same shape as a rule update. |
| `note` | string |  |
| `baseVersionNo` | integer | The rule version the draft was based on. |
| `currentVersionNo` | integer | The rule's live version now; when it is newer than `BaseVersionNo` the prices changed since. |
| `status` | string | "Open", "Applied" or "Discarded". |
| `createdBy` | string |  |
| `createdByName` | string | The full name of the Manager who saved the draft, when known. |
| `createdAt` | string (date-time, UTC) |  |
| `updatedAt` | string (date-time, UTC), nullable |  |

### PUT /api/manager/lots/{lotId}/pricing-rules/{id}/drafts/{draftId}

Replaces the values and note of an open draft; it is then based on the rule's current version.

**Access:** Manager, Admin

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `lotId` | path | integer (int32) | yes |  |
| `id` | path | integer (int32) | yes |  |
| `draftId` | path | integer (int32) | yes |  |

**Body** (`application/json`): `SavePricingRuleDraftModel`

Request to save (create or update) a price change as a draft.

| Field | Type | Description |
| --- | --- | --- |
| `values` | [UpdatePricingRuleModel](#model-updatepricingrulemodel) | The proposed values, in the same shape as a rule update. |
| `note` | string | Optional note, up to 500 characters. |

**Returns:** `ApiResult<PricingRuleDraftModel>` → `result` is [PricingRuleDraftModel](#model-pricingruledraftmodel)

A price change saved as a draft for one pricing rule.

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer |  |
| `pricingRuleId` | integer |  |
| `values` | [UpdatePricingRuleModel](#model-updatepricingrulemodel) | The proposed values, in the same shape as a rule update. |
| `note` | string |  |
| `baseVersionNo` | integer | The rule version the draft was based on. |
| `currentVersionNo` | integer | The rule's live version now; when it is newer than `BaseVersionNo` the prices changed since. |
| `status` | string | "Open", "Applied" or "Discarded". |
| `createdBy` | string |  |
| `createdByName` | string | The full name of the Manager who saved the draft, when known. |
| `createdAt` | string (date-time, UTC) |  |
| `updatedAt` | string (date-time, UTC), nullable |  |

### POST /api/manager/lots/{lotId}/pricing-rules/{id}/drafts/{draftId}/apply

Applies an open draft: its prices go live at once, exactly like saving them on the rule, and the draft closes.

**Access:** Manager, Admin

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `lotId` | path | integer (int32) | yes |  |
| `id` | path | integer (int32) | yes |  |
| `draftId` | path | integer (int32) | yes |  |

**Returns:** `ApiResult<PricingRuleModel>` → `result` is [PricingRuleModel](#model-pricingrulemodel)

Detailed DTO for a pricing rule / tariff configuration.

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer |  |
| `code` | string |  |
| `name` | string |  |
| `parkingLotId` | integer, nullable |  |
| `zoneId` | integer, nullable |  |
| `vehicleTypeId` | integer |  |
| `vehicleTypeCode` | string |  |
| `vehicleTypeName` | string |  |
| `chargeModel` | string | "Block" (default), "Hourly", "PerEntry", or "DayNight". |
| `entryFee` | number |  |
| `firstBlockMinutes` | integer, nullable |  |
| `firstBlockPrice` | number, nullable |  |
| `blockMinutes` | integer, nullable |  |
| `blockPrice` | number, nullable |  |
| `dayStartTime` | string (time, HH:mm:ss), nullable |  |
| `nightStartTime` | string (time, HH:mm:ss), nullable |  |
| `dayPrice` | number, nullable |  |
| `nightPrice` | number, nullable |  |
| `maxDailyFee` | number, nullable |  |
| `graceMinutes` | integer |  |
| `overnightSurcharge` | number |  |
| `overstayAfterHours` | integer, nullable |  |
| `overstaySurchargePerDay` | number |  |
| `lostTicketFee` | number |  |
| `noShowFee` | number |  |
| `bookedBayCompensation` | number | Paid into the customer's XXIV wallet when a walk-in took their booked bay and no other bay was free. |
| `penaltyFee` | number | Owed at check-out by a vehicle towed out of a booked bay (a walk-in in the wrong bay, or an overstay). |
| `currency` | string |  |
| `priority` | integer |  |
| `effectiveFrom` | string (date-time, UTC) |  |
| `effectiveTo` | string (date-time, UTC), nullable |  |
| `status` | string | "Draft", "Active", "Inactive", "Archived". |
| `versionNo` | integer |  |
| `approvedBy` | string |  |
| `approvedAt` | string (date-time, UTC), nullable |  |
| `createdBy` | string |  |
| `createdAt` | string (date-time, UTC) |  |
| `updatedAt` | string (date-time, UTC), nullable |  |
| `priceUpdateStatus` | string | What happened to the charging fields of the last update, one of `PriceUpdateStatuses`: "Applied" (live now) or "Unchanged" (same as the live price). Null outside an update response. |

### DELETE /api/manager/lots/{lotId}/pricing-rules/{id}/drafts/{draftId}

Discards an open draft. The draft is kept as a record but no longer listed.

**Access:** Manager, Admin

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `lotId` | path | integer (int32) | yes |  |
| `id` | path | integer (int32) | yes |  |
| `draftId` | path | integer (int32) | yes |  |

**Returns:** `ApiResult<bool>` → `result` is boolean

## Manager: revenue

| Method | Route | Access | Summary |
| --- | --- | --- | --- |
| GET | [`/api/manager/reports/revenue`](#get-apimanagerreportsrevenue) | Manager | Settled revenue of the Manager's lots (or one lot) over a date range. |
| GET | [`/api/manager/reports/revenue/all-time`](#get-apimanagerreportsrevenueall-time) | Manager | Total revenue since the first parking session of the Manager's lots (or of one lot), split by payment method. |

### GET /api/manager/reports/revenue

Settled revenue of the Manager's lots (or one lot) over a date range.

**Access:** Manager

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `startDate` | query | string | no |  |
| `endDate` | query | string | no |  |
| `parkingLotId` | query | integer (int32) | no |  |

**Returns:** `ApiResult<ManagerRevenueReportResponse>` → `result` is [ManagerRevenueReportResponse](#model-managerrevenuereportresponse)

| Field | Type | Description |
| --- | --- | --- |
| `managerUserId` | string |  |
| `startDate` | string |  |
| `endDate` | string |  |
| `totalRevenue` | number |  |
| `totalCompensation` | number | Compensations paid in the period, already subtracted from `TotalRevenue`. |
| `totalSessions` | integer |  |
| `byLot` | array of [ParkingLotRevenueModel](#model-parkinglotrevenuemodel) |  |
| `paymentMethods` | array of [PaymentMethodBreakdownModel](#model-paymentmethodbreakdownmodel) |  |

### GET /api/manager/reports/revenue/all-time

Total revenue since the first parking session of the Manager's lots (or of one lot), split by payment method.

**Access:** Manager

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `parkingLotId` | query | integer (int32) | no |  |

**Returns:** `ApiResult<ManagerRevenueReportResponse>` → `result` is [ManagerRevenueReportResponse](#model-managerrevenuereportresponse)

| Field | Type | Description |
| --- | --- | --- |
| `managerUserId` | string |  |
| `startDate` | string |  |
| `endDate` | string |  |
| `totalRevenue` | number |  |
| `totalCompensation` | number | Compensations paid in the period, already subtracted from `TotalRevenue`. |
| `totalSessions` | integer |  |
| `byLot` | array of [ParkingLotRevenueModel](#model-parkinglotrevenuemodel) |  |
| `paymentMethods` | array of [PaymentMethodBreakdownModel](#model-paymentmethodbreakdownmodel) |  |

## Lots, zones and slots (Admin, Manager)

| Method | Route | Access | Summary |
| --- | --- | --- | --- |
| GET | [`/api/lots`](#get-apilots) | Admin, Manager | Lists parking lots, filtered by a search term and status; deleted lots only on request. |
| GET | [`/api/v1/parking/lots/capacity`](#get-apiv1parkinglotscapacity) | Admin, Manager | Real-time occupancy and performance of every active lot for the Admin Lot Performance dashboard. |
| GET | [`/api/lots/{id}`](#get-apilotsid) | Admin, Manager | One parking lot with its configuration. |
| POST | [`/api/lots`](#post-apilots) | Admin | Registers a new parking lot. |
| PUT | [`/api/lots/{id}`](#put-apilotsid) | Admin | Only Admins configure a lot; Managers operate it (status below). |
| PUT | [`/api/lots/{id}/template`](#put-apilotsidtemplate) | Admin | Builds the zones, slots and 3D layout from a ready-made model, for a lot that has no zones yet. |
| PATCH | [`/api/lots/{id}/status`](#patch-apilotsidstatus) | Admin | Operational: open, temporarily close or put the lot into maintenance (Admin only). |
| DELETE | [`/api/lots/{id}`](#delete-apilotsid) | Admin | Soft-deletes a parking lot; it stays in the history but can no longer be used. |
| GET | [`/api/slots`](#get-apislots) | Admin, Manager | Lists parking bays, filtered by zone, vehicle type, status and active state. |
| GET | [`/api/zones/{zoneId}/slots`](#get-apizoneszoneidslots) | Admin, Manager | Bays of one zone. |
| GET | [`/api/slots/{id}`](#get-apislotsid) | Admin, Manager | One parking bay. |
| PUT | [`/api/slots/{id}`](#put-apislotsid) | Admin | Updates a bay's configuration: code, vehicle type and the vehicle it is dedicated to. |
| PATCH | [`/api/slots/{id}/status`](#patch-apislotsidstatus) | Admin, Manager | Operational: put a bay into or out of maintenance. |
| GET | [`/api/zones`](#get-apizones) | Admin, Manager | Lists zones, all or of one lot. |
| GET | [`/api/lots/{lotId}/zones`](#get-apilotslotidzones) | Admin, Manager | Zones of one lot. |
| GET | [`/api/zones/{id}`](#get-apizonesid) | Admin, Manager | One zone. |
| PUT | [`/api/zones/{id}`](#put-apizonesid) | Admin | Updates a zone's configuration: name, zone type, floor and capacity. |

### GET /api/lots

Lists parking lots, filtered by a search term and status; deleted lots only on request.

**Access:** Admin, Manager

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `searchTerm` | query | string | no |  |
| `status` | query | string | no |  |
| `includeDeleted` | query | boolean | no |  |

**Returns:** `ApiResult<IEnumerable<ParkingLotResponseModel>>` → `result` is array of [ParkingLotResponseModel](#model-parkinglotresponsemodel)

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer |  |
| `code` | string |  |
| `name` | string |  |
| `address` | string |  |
| `city` | string |  |
| `district` | string |  |
| `latitude` | number, nullable |  |
| `longitude` | number, nullable |  |
| `openTime` | string (time, HH:mm:ss), nullable |  |
| `closeTime` | string (time, HH:mm:ss), nullable |  |
| `is24Hours` | boolean |  |
| `capacity` | integer |  |
| `layoutTemplate` | string |  |
| `imageUrl` | string |  |
| `description` | string |  |
| `phone` | string |  |
| `status` | string | What everyone sees: an Active lot without an active Manager and Staff is reported as Maintenance. `StoredStatus` keeps the status the Admin set. |
| `storedStatus` | string | The status saved on the lot (Active, Maintenance, TemporarilyClosed, Closed, Inactive). |
| `isStaffed` | boolean | True when the lot has an active Manager and at least one active Staff member. |
| `isBookable` | boolean | True when customers can book it: open and staffed. |
| `closedFrom` | string (date-time, UTC), nullable |  |
| `closedUntil` | string (date-time, UTC), nullable |  |
| `closureReason` | string |  |
| `maintenanceNotice` | string |  |
| `partnerId` | integer, nullable |  |
| `managerUserId` | string |  |
| `timeZoneId` | string |  |
| `isDeleted` | boolean |  |
| `createdAt` | string (date-time, UTC) |  |
| `updatedAt` | string (date-time, UTC), nullable |  |
| `createdBy` | string |  |
| `totalZones` | integer |  |
| `totalSlots` | integer |  |

### GET /api/v1/parking/lots/capacity

Real-time occupancy and performance of every active lot for the Admin Lot Performance dashboard.

**Access:** Admin, Manager

**Returns:** `ApiResult<IReadOnlyList<ParkingLotCapacityModel>>` → `result` is array of [ParkingLotCapacityModel](#model-parkinglotcapacitymodel)

Real-time occupancy and performance data of one parking lot.

| Field | Type | Description |
| --- | --- | --- |
| `id` | string |  |
| `code` | string |  |
| `name` | string |  |
| `address` | string |  |
| `managerOnDuty` | string |  |
| `status` | string | OPEN, FULL, MAINTENANCE, or CLOSED. |
| `lastUpdated` | string |  |
| `overallOccupancyPercentage` | number |  |
| `capacityByVehicle` | array of [VehicleCapacityDetailModel](#model-vehiclecapacitydetailmodel) |  |
| `zones` | array of [ZoneCapacityDetailModel](#model-zonecapacitydetailmodel) |  |
| `layoutTemplate` | string |  |
| `recentHourlyFlow` | array of [HourlyFlowModel](#model-hourlyflowmodel) |  |

### GET /api/lots/{id}

One parking lot with its configuration.

**Access:** Admin, Manager

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `id` | path | integer (int32) | yes |  |

**Returns:** `ApiResult<ParkingLotResponseModel>` → `result` is [ParkingLotResponseModel](#model-parkinglotresponsemodel)

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer |  |
| `code` | string |  |
| `name` | string |  |
| `address` | string |  |
| `city` | string |  |
| `district` | string |  |
| `latitude` | number, nullable |  |
| `longitude` | number, nullable |  |
| `openTime` | string (time, HH:mm:ss), nullable |  |
| `closeTime` | string (time, HH:mm:ss), nullable |  |
| `is24Hours` | boolean |  |
| `capacity` | integer |  |
| `layoutTemplate` | string |  |
| `imageUrl` | string |  |
| `description` | string |  |
| `phone` | string |  |
| `status` | string | What everyone sees: an Active lot without an active Manager and Staff is reported as Maintenance. `StoredStatus` keeps the status the Admin set. |
| `storedStatus` | string | The status saved on the lot (Active, Maintenance, TemporarilyClosed, Closed, Inactive). |
| `isStaffed` | boolean | True when the lot has an active Manager and at least one active Staff member. |
| `isBookable` | boolean | True when customers can book it: open and staffed. |
| `closedFrom` | string (date-time, UTC), nullable |  |
| `closedUntil` | string (date-time, UTC), nullable |  |
| `closureReason` | string |  |
| `maintenanceNotice` | string |  |
| `partnerId` | integer, nullable |  |
| `managerUserId` | string |  |
| `timeZoneId` | string |  |
| `isDeleted` | boolean |  |
| `createdAt` | string (date-time, UTC) |  |
| `updatedAt` | string (date-time, UTC), nullable |  |
| `createdBy` | string |  |
| `totalZones` | integer |  |
| `totalSlots` | integer |  |

### POST /api/lots

Registers a new parking lot.

**Access:** Admin

**Body** (`application/json`): `CreateParkingLotModel`

| Field | Type | Description |
| --- | --- | --- |
| `code` | string |  |
| `name` | string |  |
| `address` | string |  |
| `city` | string |  |
| `district` | string |  |
| `latitude` | number, nullable | Map position of the lot entrance (WGS 84); both or neither. Null: the map finds the lot by address. |
| `longitude` | number, nullable |  |
| `openTime` | string (time, HH:mm:ss), nullable |  |
| `closeTime` | string (time, HH:mm:ss), nullable |  |
| `is24Hours` | boolean |  |
| `layoutTemplate` | string | Ready-made building model (GET /api/lot-templates); zones, slots and capacity come from it. |
| `imageUrl` | string |  |
| `description` | string |  |
| `phone` | string |  |
| `managerUserId` | string |  |
| `timeZoneId` | string |  |

**Returns:** `ApiResult<ParkingLotResponseModel>` → `result` is [ParkingLotResponseModel](#model-parkinglotresponsemodel)

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer |  |
| `code` | string |  |
| `name` | string |  |
| `address` | string |  |
| `city` | string |  |
| `district` | string |  |
| `latitude` | number, nullable |  |
| `longitude` | number, nullable |  |
| `openTime` | string (time, HH:mm:ss), nullable |  |
| `closeTime` | string (time, HH:mm:ss), nullable |  |
| `is24Hours` | boolean |  |
| `capacity` | integer |  |
| `layoutTemplate` | string |  |
| `imageUrl` | string |  |
| `description` | string |  |
| `phone` | string |  |
| `status` | string | What everyone sees: an Active lot without an active Manager and Staff is reported as Maintenance. `StoredStatus` keeps the status the Admin set. |
| `storedStatus` | string | The status saved on the lot (Active, Maintenance, TemporarilyClosed, Closed, Inactive). |
| `isStaffed` | boolean | True when the lot has an active Manager and at least one active Staff member. |
| `isBookable` | boolean | True when customers can book it: open and staffed. |
| `closedFrom` | string (date-time, UTC), nullable |  |
| `closedUntil` | string (date-time, UTC), nullable |  |
| `closureReason` | string |  |
| `maintenanceNotice` | string |  |
| `partnerId` | integer, nullable |  |
| `managerUserId` | string |  |
| `timeZoneId` | string |  |
| `isDeleted` | boolean |  |
| `createdAt` | string (date-time, UTC) |  |
| `updatedAt` | string (date-time, UTC), nullable |  |
| `createdBy` | string |  |
| `totalZones` | integer |  |
| `totalSlots` | integer |  |

### PUT /api/lots/{id}

Only Admins configure a lot; Managers operate it (status below).

**Access:** Admin

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `id` | path | integer (int32) | yes |  |

**Body** (`application/json`): `UpdateParkingLotModel`

| Field | Type | Description |
| --- | --- | --- |
| `name` | string |  |
| `address` | string |  |
| `city` | string |  |
| `district` | string |  |
| `latitude` | number, nullable | Map position of the lot entrance (WGS 84); both or neither. Null: the map finds the lot by address. |
| `longitude` | number, nullable |  |
| `openTime` | string (time, HH:mm:ss), nullable |  |
| `closeTime` | string (time, HH:mm:ss), nullable |  |
| `is24Hours` | boolean |  |
| `imageUrl` | string |  |
| `description` | string |  |
| `phone` | string |  |
| `managerUserId` | string |  |
| `timeZoneId` | string |  |

**Returns:** `ApiResult<ParkingLotResponseModel>` → `result` is [ParkingLotResponseModel](#model-parkinglotresponsemodel)

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer |  |
| `code` | string |  |
| `name` | string |  |
| `address` | string |  |
| `city` | string |  |
| `district` | string |  |
| `latitude` | number, nullable |  |
| `longitude` | number, nullable |  |
| `openTime` | string (time, HH:mm:ss), nullable |  |
| `closeTime` | string (time, HH:mm:ss), nullable |  |
| `is24Hours` | boolean |  |
| `capacity` | integer |  |
| `layoutTemplate` | string |  |
| `imageUrl` | string |  |
| `description` | string |  |
| `phone` | string |  |
| `status` | string | What everyone sees: an Active lot without an active Manager and Staff is reported as Maintenance. `StoredStatus` keeps the status the Admin set. |
| `storedStatus` | string | The status saved on the lot (Active, Maintenance, TemporarilyClosed, Closed, Inactive). |
| `isStaffed` | boolean | True when the lot has an active Manager and at least one active Staff member. |
| `isBookable` | boolean | True when customers can book it: open and staffed. |
| `closedFrom` | string (date-time, UTC), nullable |  |
| `closedUntil` | string (date-time, UTC), nullable |  |
| `closureReason` | string |  |
| `maintenanceNotice` | string |  |
| `partnerId` | integer, nullable |  |
| `managerUserId` | string |  |
| `timeZoneId` | string |  |
| `isDeleted` | boolean |  |
| `createdAt` | string (date-time, UTC) |  |
| `updatedAt` | string (date-time, UTC), nullable |  |
| `createdBy` | string |  |
| `totalZones` | integer |  |
| `totalSlots` | integer |  |

### PUT /api/lots/{id}/template

Builds the zones, slots and 3D layout from a ready-made model, for a lot that has no zones yet.

**Access:** Admin

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `id` | path | integer (int32) | yes |  |

**Body** (`application/json`): `ApplyLotTemplateModel`

Admin applies a template to a lot that has no zones yet (lots registered before templates).

| Field | Type | Description |
| --- | --- | --- |
| `layoutTemplate` | string |  |

**Returns:** `ApiResult<ParkingLotResponseModel>` → `result` is [ParkingLotResponseModel](#model-parkinglotresponsemodel)

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer |  |
| `code` | string |  |
| `name` | string |  |
| `address` | string |  |
| `city` | string |  |
| `district` | string |  |
| `latitude` | number, nullable |  |
| `longitude` | number, nullable |  |
| `openTime` | string (time, HH:mm:ss), nullable |  |
| `closeTime` | string (time, HH:mm:ss), nullable |  |
| `is24Hours` | boolean |  |
| `capacity` | integer |  |
| `layoutTemplate` | string |  |
| `imageUrl` | string |  |
| `description` | string |  |
| `phone` | string |  |
| `status` | string | What everyone sees: an Active lot without an active Manager and Staff is reported as Maintenance. `StoredStatus` keeps the status the Admin set. |
| `storedStatus` | string | The status saved on the lot (Active, Maintenance, TemporarilyClosed, Closed, Inactive). |
| `isStaffed` | boolean | True when the lot has an active Manager and at least one active Staff member. |
| `isBookable` | boolean | True when customers can book it: open and staffed. |
| `closedFrom` | string (date-time, UTC), nullable |  |
| `closedUntil` | string (date-time, UTC), nullable |  |
| `closureReason` | string |  |
| `maintenanceNotice` | string |  |
| `partnerId` | integer, nullable |  |
| `managerUserId` | string |  |
| `timeZoneId` | string |  |
| `isDeleted` | boolean |  |
| `createdAt` | string (date-time, UTC) |  |
| `updatedAt` | string (date-time, UTC), nullable |  |
| `createdBy` | string |  |
| `totalZones` | integer |  |
| `totalSlots` | integer |  |

### PATCH /api/lots/{id}/status

Operational: open, temporarily close or put the lot into maintenance (Admin only).

**Access:** Admin

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `id` | path | integer (int32) | yes |  |

**Body** (`application/json`): `UpdateParkingLotStatusModel`

| Field | Type | Description |
| --- | --- | --- |
| `status` | string |  |
| `closureReason` | string |  |
| `maintenanceNotice` | string |  |
| `closedFrom` | string (date-time, UTC), nullable |  |
| `closedUntil` | string (date-time, UTC), nullable |  |

**Returns:** `ApiResult<bool>` → `result` is boolean

### DELETE /api/lots/{id}

Soft-deletes a parking lot; it stays in the history but can no longer be used.

**Access:** Admin

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `id` | path | integer (int32) | yes |  |

**Returns:** `ApiResult<bool>` → `result` is boolean

### GET /api/slots

Lists parking bays, filtered by zone, vehicle type, status and active state.

**Access:** Admin, Manager

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `zoneId` | query | integer (int32) | no |  |
| `vehicleTypeId` | query | integer (int32) | no |  |
| `status` | query | string | no |  |
| `isActive` | query | boolean | no |  |

**Returns:** `ApiResult<IEnumerable<SlotResponseModel>>` → `result` is array of [SlotResponseModel](#model-slotresponsemodel)

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer |  |
| `zoneId` | integer |  |
| `zoneCode` | string |  |
| `zoneName` | string |  |
| `parkingLotId` | integer |  |
| `parkingLotCode` | string |  |
| `vehicleTypeId` | integer |  |
| `vehicleTypeCode` | string |  |
| `vehicleTypeName` | string |  |
| `code` | string |  |
| `status` | string |  |
| `dedicatedVehicleId` | string (uuid), nullable |  |
| `dedicatedNote` | string |  |
| `isActive` | boolean |  |
| `kind` | string | Standard or Penalty (kept for towed vehicles, never booked). |

### GET /api/zones/{zoneId}/slots

Bays of one zone.

**Access:** Admin, Manager

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `zoneId` | path | integer (int32) | yes |  |

**Returns:** `ApiResult<IEnumerable<SlotResponseModel>>` → `result` is array of [SlotResponseModel](#model-slotresponsemodel)

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer |  |
| `zoneId` | integer |  |
| `zoneCode` | string |  |
| `zoneName` | string |  |
| `parkingLotId` | integer |  |
| `parkingLotCode` | string |  |
| `vehicleTypeId` | integer |  |
| `vehicleTypeCode` | string |  |
| `vehicleTypeName` | string |  |
| `code` | string |  |
| `status` | string |  |
| `dedicatedVehicleId` | string (uuid), nullable |  |
| `dedicatedNote` | string |  |
| `isActive` | boolean |  |
| `kind` | string | Standard or Penalty (kept for towed vehicles, never booked). |

### GET /api/slots/{id}

One parking bay.

**Access:** Admin, Manager

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `id` | path | integer (int32) | yes |  |

**Returns:** `ApiResult<SlotResponseModel>` → `result` is [SlotResponseModel](#model-slotresponsemodel)

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer |  |
| `zoneId` | integer |  |
| `zoneCode` | string |  |
| `zoneName` | string |  |
| `parkingLotId` | integer |  |
| `parkingLotCode` | string |  |
| `vehicleTypeId` | integer |  |
| `vehicleTypeCode` | string |  |
| `vehicleTypeName` | string |  |
| `code` | string |  |
| `status` | string |  |
| `dedicatedVehicleId` | string (uuid), nullable |  |
| `dedicatedNote` | string |  |
| `isActive` | boolean |  |
| `kind` | string | Standard or Penalty (kept for towed vehicles, never booked). |

### PUT /api/slots/{id}

Updates a bay's configuration: code, vehicle type and the vehicle it is dedicated to.

**Access:** Admin

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `id` | path | integer (int32) | yes |  |

**Body** (`application/json`): `UpdateSlotModel`

| Field | Type | Description |
| --- | --- | --- |
| `vehicleTypeId` | integer, nullable |  |
| `code` | string |  |
| `dedicatedVehicleId` | string (uuid), nullable |  |
| `dedicatedNote` | string |  |
| `isActive` | boolean, nullable |  |

**Returns:** `ApiResult<SlotResponseModel>` → `result` is [SlotResponseModel](#model-slotresponsemodel)

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer |  |
| `zoneId` | integer |  |
| `zoneCode` | string |  |
| `zoneName` | string |  |
| `parkingLotId` | integer |  |
| `parkingLotCode` | string |  |
| `vehicleTypeId` | integer |  |
| `vehicleTypeCode` | string |  |
| `vehicleTypeName` | string |  |
| `code` | string |  |
| `status` | string |  |
| `dedicatedVehicleId` | string (uuid), nullable |  |
| `dedicatedNote` | string |  |
| `isActive` | boolean |  |
| `kind` | string | Standard or Penalty (kept for towed vehicles, never booked). |

### PATCH /api/slots/{id}/status

Operational: put a bay into or out of maintenance.

**Access:** Admin, Manager

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `id` | path | integer (int32) | yes |  |

**Body** (`application/json`): `UpdateSlotStatusModel`

| Field | Type | Description |
| --- | --- | --- |
| `status` | string |  |

**Returns:** `ApiResult<bool>` → `result` is boolean

### GET /api/zones

Lists zones, all or of one lot.

**Access:** Admin, Manager

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `lotId` | query | integer (int32) | no |  |

**Returns:** `ApiResult<IEnumerable<ZoneResponseModel>>` → `result` is array of [ZoneResponseModel](#model-zoneresponsemodel)

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer |  |
| `parkingLotId` | integer |  |
| `parkingLotCode` | string |  |
| `parkingLotName` | string |  |
| `code` | string |  |
| `name` | string |  |
| `zoneType` | string |  |
| `floorNo` | integer, nullable |  |
| `capacity` | integer |  |
| `maxReservationSlots` | integer, nullable |  |
| `layoutJson` | string |  |
| `isActive` | boolean |  |
| `createdAt` | string (date-time, UTC) |  |
| `updatedAt` | string (date-time, UTC), nullable |  |
| `totalSlots` | integer |  |

### GET /api/lots/{lotId}/zones

Zones of one lot.

**Access:** Admin, Manager

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `lotId` | path | integer (int32) | yes |  |

**Returns:** `ApiResult<IEnumerable<ZoneResponseModel>>` → `result` is array of [ZoneResponseModel](#model-zoneresponsemodel)

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer |  |
| `parkingLotId` | integer |  |
| `parkingLotCode` | string |  |
| `parkingLotName` | string |  |
| `code` | string |  |
| `name` | string |  |
| `zoneType` | string |  |
| `floorNo` | integer, nullable |  |
| `capacity` | integer |  |
| `maxReservationSlots` | integer, nullable |  |
| `layoutJson` | string |  |
| `isActive` | boolean |  |
| `createdAt` | string (date-time, UTC) |  |
| `updatedAt` | string (date-time, UTC), nullable |  |
| `totalSlots` | integer |  |

### GET /api/zones/{id}

One zone.

**Access:** Admin, Manager

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `id` | path | integer (int32) | yes |  |

**Returns:** `ApiResult<ZoneResponseModel>` → `result` is [ZoneResponseModel](#model-zoneresponsemodel)

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer |  |
| `parkingLotId` | integer |  |
| `parkingLotCode` | string |  |
| `parkingLotName` | string |  |
| `code` | string |  |
| `name` | string |  |
| `zoneType` | string |  |
| `floorNo` | integer, nullable |  |
| `capacity` | integer |  |
| `maxReservationSlots` | integer, nullable |  |
| `layoutJson` | string |  |
| `isActive` | boolean |  |
| `createdAt` | string (date-time, UTC) |  |
| `updatedAt` | string (date-time, UTC), nullable |  |
| `totalSlots` | integer |  |

### PUT /api/zones/{id}

Updates a zone's configuration: name, zone type, floor and capacity.

**Access:** Admin

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `id` | path | integer (int32) | yes |  |

**Body** (`application/json`): `UpdateZoneModel`

| Field | Type | Description |
| --- | --- | --- |
| `name` | string |  |
| `zoneType` | string |  |
| `floorNo` | integer, nullable |  |
| `capacity` | integer |  |
| `maxReservationSlots` | integer, nullable |  |
| `layoutJson` | string |  |
| `isActive` | boolean, nullable |  |

**Returns:** `ApiResult<ZoneResponseModel>` → `result` is [ZoneResponseModel](#model-zoneresponsemodel)

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer |  |
| `parkingLotId` | integer |  |
| `parkingLotCode` | string |  |
| `parkingLotName` | string |  |
| `code` | string |  |
| `name` | string |  |
| `zoneType` | string |  |
| `floorNo` | integer, nullable |  |
| `capacity` | integer |  |
| `maxReservationSlots` | integer, nullable |  |
| `layoutJson` | string |  |
| `isActive` | boolean |  |
| `createdAt` | string (date-time, UTC) |  |
| `updatedAt` | string (date-time, UTC), nullable |  |
| `totalSlots` | integer |  |

## Admin: accounts

| Method | Route | Access | Summary |
| --- | --- | --- | --- |
| GET | [`/api/admin/customers`](#get-apiadmincustomers) | Admin | Customer accounts for the Admin (pending deletion requests first), matched on name, user name, email or phone. |
| POST | [`/api/admin/managers`](#post-apiadminmanagers) | Admin | Creates a Manager account and, when lots are given, assigns those lots to it. |
| GET | [`/api/admin/managers`](#get-apiadminmanagers) | Admin | Lists Manager accounts, filtered by active state and a search term (name, email or phone). |
| GET | [`/api/admin/managers/{id}`](#get-apiadminmanagersid) | Admin | One Manager account with the lots it manages. |
| PUT | [`/api/admin/managers/{id}`](#put-apiadminmanagersid) | Admin | Updates a Manager's personal and employment details. |
| PUT | [`/api/admin/managers/{id}/lots`](#put-apiadminmanagersidlots) | Admin | Sets every lot the Manager manages (one Manager per lot; other lots are released). |
| GET | [`/api/admin/users`](#get-apiadminusers) | Admin | Lists internal accounts (Admin, Manager, Staff), filtered by role, active state and a search term. |
| PATCH | [`/api/admin/users/{id}/status`](#patch-apiadminusersidstatus) | Admin | Activates or locks an account (internal or customer); Admins cannot lock their own account. Locking a customer completes their pending account deletion request. |

### GET /api/admin/customers

Customer accounts for the Admin (pending deletion requests first), matched on name, user name, email or phone.

**Access:** Admin

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `searchTerm` | query | string | no |  |

**Returns:** `ApiResult<IReadOnlyList<CustomerAccountModel>>` → `result` is array of [CustomerAccountModel](#model-customeraccountmodel)

One customer account in the Admin's User Accounts list.

| Field | Type | Description |
| --- | --- | --- |
| `id` | string |  |
| `userName` | string |  |
| `fullName` | string |  |
| `email` | string |  |
| `phoneNumber` | string |  |
| `role` | string |  |
| `isActive` | boolean |  |
| `deletionRequest` | [AccountDeletionRequestModel](#model-accountdeletionrequestmodel) | The customer's pending deletion request, or null. |

### POST /api/admin/managers

Creates a Manager account and, when lots are given, assigns those lots to it.

**Access:** Admin

**Body** (`application/json`): `CreateEmployeeAccountModel`

| Field | Type | Description |
| --- | --- | --- |
| `userName` | string |  |
| `fullName` | string |  |
| `email` | string |  |
| `password` | string |  |
| `phoneNumber` | string |  |
| `assignedParkingLot` | string |  |
| `parkingLotIds` | array of integer | POST /admin/managers only: lots the new Manager takes over straight away. |

**Returns:** `ApiResult<CreateUserResponseModel>` → `result` is [CreateUserResponseModel](#model-createuserresponsemodel)

| Field | Type | Description |
| --- | --- | --- |
| `id` | string (uuid) |  |
| `employeeCode` | string |  |

### GET /api/admin/managers

Lists Manager accounts, filtered by active state and a search term (name, email or phone).

**Access:** Admin

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `isActive` | query | boolean | no |  |
| `searchTerm` | query | string | no |  |

**Returns:** `ApiResult<IEnumerable<EmployeeAccountResponseModel>>` → `result` is array of [EmployeeAccountResponseModel](#model-employeeaccountresponsemodel)

A Manager or Staff account with the lots it covers.

| Field | Type | Description |
| --- | --- | --- |
| `id` | string |  |
| `userName` | string |  |
| `fullName` | string |  |
| `email` | string |  |
| `phoneNumber` | string |  |
| `role` | string |  |
| `employeeCode` | string |  |
| `isActive` | boolean |  |
| `status` | string | Employee record status: Active, Inactive or Terminated. |
| `createdAt` | string (date-time, UTC), nullable |  |
| `employmentType` | string | Staff: "FullTime" (monthly salary) or "Backup" (paid by the hour). |
| `parkingLots` | array of [AssignedParkingLotModel](#model-assignedparkinglotmodel) | Managers: the lots they manage. Staff: the lot they work at. |

### GET /api/admin/managers/{id}

One Manager account with the lots it manages.

**Access:** Admin

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `id` | path | string | yes |  |

**Returns:** `ApiResult<EmployeeAccountResponseModel>` → `result` is [EmployeeAccountResponseModel](#model-employeeaccountresponsemodel)

A Manager or Staff account with the lots it covers.

| Field | Type | Description |
| --- | --- | --- |
| `id` | string |  |
| `userName` | string |  |
| `fullName` | string |  |
| `email` | string |  |
| `phoneNumber` | string |  |
| `role` | string |  |
| `employeeCode` | string |  |
| `isActive` | boolean |  |
| `status` | string | Employee record status: Active, Inactive or Terminated. |
| `createdAt` | string (date-time, UTC), nullable |  |
| `employmentType` | string | Staff: "FullTime" (monthly salary) or "Backup" (paid by the hour). |
| `parkingLots` | array of [AssignedParkingLotModel](#model-assignedparkinglotmodel) | Managers: the lots they manage. Staff: the lot they work at. |

### PUT /api/admin/managers/{id}

Updates a Manager's personal and employment details.

**Access:** Admin

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `id` | path | string | yes |  |

**Body** (`application/json`): `UpdateEmployeeAccountModel`

Admin edits a Manager, or a Manager edits one of their Staff.

| Field | Type | Description |
| --- | --- | --- |
| `fullName` | string |  |
| `email` | string |  |
| `phoneNumber` | string |  |
| `employmentType` | string | Staff only, optional: "FullTime" or "Backup". |

**Returns:** `ApiResult<EmployeeAccountResponseModel>` → `result` is [EmployeeAccountResponseModel](#model-employeeaccountresponsemodel)

A Manager or Staff account with the lots it covers.

| Field | Type | Description |
| --- | --- | --- |
| `id` | string |  |
| `userName` | string |  |
| `fullName` | string |  |
| `email` | string |  |
| `phoneNumber` | string |  |
| `role` | string |  |
| `employeeCode` | string |  |
| `isActive` | boolean |  |
| `status` | string | Employee record status: Active, Inactive or Terminated. |
| `createdAt` | string (date-time, UTC), nullable |  |
| `employmentType` | string | Staff: "FullTime" (monthly salary) or "Backup" (paid by the hour). |
| `parkingLots` | array of [AssignedParkingLotModel](#model-assignedparkinglotmodel) | Managers: the lots they manage. Staff: the lot they work at. |

### PUT /api/admin/managers/{id}/lots

Sets every lot the Manager manages (one Manager per lot; other lots are released).

**Access:** Admin

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `id` | path | string | yes |  |

**Body** (`application/json`): `AssignParkingLotsModel`

Admin sets the full list of lots a Manager manages; lots left out lose this Manager.

| Field | Type | Description |
| --- | --- | --- |
| `parkingLotIds` | array of integer |  |

**Returns:** `ApiResult<EmployeeAccountResponseModel>` → `result` is [EmployeeAccountResponseModel](#model-employeeaccountresponsemodel)

A Manager or Staff account with the lots it covers.

| Field | Type | Description |
| --- | --- | --- |
| `id` | string |  |
| `userName` | string |  |
| `fullName` | string |  |
| `email` | string |  |
| `phoneNumber` | string |  |
| `role` | string |  |
| `employeeCode` | string |  |
| `isActive` | boolean |  |
| `status` | string | Employee record status: Active, Inactive or Terminated. |
| `createdAt` | string (date-time, UTC), nullable |  |
| `employmentType` | string | Staff: "FullTime" (monthly salary) or "Backup" (paid by the hour). |
| `parkingLots` | array of [AssignedParkingLotModel](#model-assignedparkinglotmodel) | Managers: the lots they manage. Staff: the lot they work at. |

### GET /api/admin/users

Lists internal accounts (Admin, Manager, Staff), filtered by role, active state and a search term.

**Access:** Admin

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `role` | query | string | no |  |
| `isActive` | query | boolean | no |  |
| `searchTerm` | query | string | no |  |

**Returns:** `ApiResult<IEnumerable<UserResponseModel>>` → `result` is array of [UserResponseModel](#model-userresponsemodel)

| Field | Type | Description |
| --- | --- | --- |
| `id` | string |  |
| `userName` | string |  |
| `fullName` | string |  |
| `email` | string |  |
| `phoneNumber` | string |  |
| `role` | string |  |
| `employeeCode` | string |  |
| `isActive` | boolean |  |
| `createdAt` | string (date-time, UTC), nullable | When the employee record was created; null for customer accounts. |

### PATCH /api/admin/users/{id}/status

Activates or locks an account (internal or customer); Admins cannot lock their own account. Locking a customer completes their pending account deletion request.

**Access:** Admin

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `id` | path | string | yes |  |

**Body** (`application/json`): `UpdateUserStatusModel`

| Field | Type | Description |
| --- | --- | --- |
| `isActive` | boolean |  |

**Returns:** `ApiResult<bool>` → `result` is boolean

## Admin: dashboard and revenue

| Method | Route | Access | Summary |
| --- | --- | --- | --- |
| GET | [`/api/admin/dashboard/overview`](#get-apiadmindashboardoverview) | Admin | Network totals for the Admin dashboard: lots, capacity, occupancy, sessions and revenue. |
| GET | [`/api/admin/dashboard/hubs`](#get-apiadmindashboardhubs) | Admin | Per-lot performance cards of the Admin dashboard: occupancy, traffic and revenue of each lot. |
| GET | [`/api/admin/reports/revenue`](#get-apiadminreportsrevenue) | Admin | Settled revenue of every lot (or one lot) over a date range, optionally for one vehicle type. |
| GET | [`/api/admin/reports/revenue/timeseries`](#get-apiadminreportsrevenuetimeseries) | Admin | Settled revenue per day, week, month or year of the range, split into cars and motorbikes and by lot. |

### GET /api/admin/dashboard/overview

Network totals for the Admin dashboard: lots, capacity, occupancy, sessions and revenue.

**Access:** Admin

**Returns:** `ApiResult<DashboardOverviewDto>` → `result` is [DashboardOverviewDto](#model-dashboardoverviewdto)

Network-wide headline numbers shown on the top cards of the Admin dashboard.

| Field | Type | Description |
| --- | --- | --- |
| `totalGrossRevenue` | number | Gross revenue in VND across all lots. |
| `networkLoadFactor` | number | Share of occupied bays across the whole network, as a percentage (0-100). |
| `totalBays` | integer |  |
| `occupiedBays` | integer |  |
| `activeUsers` | integer | Number of active customer accounts. |
| `activeStaff` | integer | Number of active Manager and Staff accounts. |

### GET /api/admin/dashboard/hubs

Per-lot performance cards of the Admin dashboard: occupancy, traffic and revenue of each lot.

**Access:** Admin

**Returns:** `ApiResult<List<HubPerformanceDto>>` → `result` is array of [HubPerformanceDto](#model-hubperformancedto)

Performance of one parking lot (hub) on the Admin dashboard.

| Field | Type | Description |
| --- | --- | --- |
| `lotId` | integer |  |
| `lotName` | string |  |
| `location` | string |  |
| `totalBays` | integer |  |
| `occupiedBays` | integer |  |
| `occupancyRate` | number | Share of occupied bays in this lot, as a percentage (0-100). |
| `todayRevenue` | number | Revenue in VND collected today. |
| `mTDRevenue` | number | Revenue in VND collected since the first day of the current month (month-to-date). |

### GET /api/admin/reports/revenue

Settled revenue of every lot (or one lot) over a date range, optionally for one vehicle type.

**Access:** Admin

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `startDate` | query | string | no |  |
| `endDate` | query | string | no |  |
| `parkingLotId` | query | integer (int32) | no |  |
| `vehicleType` | query | string | no |  |

**Returns:** `ApiResult<AdminRevenueReportResponse>` → `result` is [AdminRevenueReportResponse](#model-adminrevenuereportresponse)

| Field | Type | Description |
| --- | --- | --- |
| `startDate` | string |  |
| `endDate` | string |  |
| `systemTotalRevenue` | number |  |
| `systemTotalCompensation` | number | Compensations paid in the period, already subtracted from `SystemTotalRevenue`. |
| `systemTotalSessions` | integer |  |
| `activeLotsCount` | integer |  |
| `byLot` | array of [ParkingLotRevenueModel](#model-parkinglotrevenuemodel) |  |
| `paymentMethods` | array of [PaymentMethodBreakdownModel](#model-paymentmethodbreakdownmodel) |  |
| `byVehicleType` | array of [VehicleKindRevenueModel](#model-vehiclekindrevenuemodel) | Revenue and sessions of cars (4 and 7 seats) and motorbikes; OTHER only when above 0. |

### GET /api/admin/reports/revenue/timeseries

Settled revenue per day, week, month or year of the range, split into cars and motorbikes and by lot.

**Access:** Admin

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `startDate` | query | string | no |  |
| `endDate` | query | string | no |  |
| `parkingLotId` | query | integer (int32) | no |  |
| `vehicleType` | query | string | no |  |
| `granularity` | query | string | no |  |

**Returns:** `ApiResult<AdminRevenueTimeSeriesResponse>` → `result` is [AdminRevenueTimeSeriesResponse](#model-adminrevenuetimeseriesresponse)

Settled revenue of a date range cut into days, weeks (Monday to Sunday), months or years.

| Field | Type | Description |
| --- | --- | --- |
| `startDate` | string |  |
| `endDate` | string |  |
| `granularity` | string | "DAY", "WEEK", "MONTH" or "YEAR". |
| `points` | array of [RevenueTimeSeriesPointModel](#model-revenuetimeseriespointmodel) | Every period of the range, oldest first, empty ones included; the first and last are clipped to the range. |

## Admin: parking simulation

| Method | Route | Access | Summary |
| --- | --- | --- | --- |
| GET | [`/api/admin/simulation/walk-ins`](#get-apiadminsimulationwalk-ins) | Admin | Simulated walk-ins still inside (all lots, or one), with how many left and what they paid. |
| POST | [`/api/admin/simulation/walk-ins`](#post-apiadminsimulationwalk-ins) | Admin | Sends a batch of walk-ins with random plates through the lot's entry lane; each leaves after its stay. |
| POST | [`/api/admin/simulation/walk-ins/check-out-all`](#post-apiadminsimulationwalk-inscheck-out-all) | Admin | Every simulated vehicle (of one lot, or of all) pays and leaves now. |
| POST | [`/api/admin/simulation/walk-ins/occupy-booked-bay`](#post-apiadminsimulationwalk-insoccupy-booked-bay) | Admin | A simulated walk-in parks in the bay of a confirmed booking (the next one, the one given, or the one in this bay). |
| POST | [`/api/admin/simulation/walk-ins/bay`](#post-apiadminsimulationwalk-insbay) | Admin | One simulated walk-in for a free bay picked on the 3D model: it waits at the entry lane for the Staff. |
| GET | [`/api/admin/simulation`](#get-apiadminsimulation) | Admin | Current simulation settings (seconds used instead of real minutes) and the normal values they replace. |
| PUT | [`/api/admin/simulation`](#put-apiadminsimulation) | Admin | Turns the simulation on or off and sets the shortened times for fees and booking deadlines. |

### GET /api/admin/simulation/walk-ins

Simulated walk-ins still inside (all lots, or one), with how many left and what they paid.

**Access:** Admin

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `lotId` | query | integer (int32) | no |  |

**Returns:** `ApiResult<WalkInSimulationOverviewModel>` → `result` is [WalkInSimulationOverviewModel](#model-walkinsimulationoverviewmodel)

| Field | Type | Description |
| --- | --- | --- |
| `inside` | array of [SimulatedWalkInModel](#model-simulatedwalkinmodel) | Simulated vehicles still inside, newest entry first. |
| `completedCount` | integer | Simulated vehicles that paid and left. |
| `revenue` | number | What the simulated vehicles paid (parking fee, lost-ticket fines, late fees). |
| `totalBays` | integer, nullable | Bays of the lot in active zones; null when no lot is chosen. |
| `freeBays` | integer, nullable | Bays of the lot a vehicle can park in now: the most vehicles one batch can send; null when no lot is chosen. |

### POST /api/admin/simulation/walk-ins

Sends a batch of walk-ins with random plates through the lot's entry lane; each leaves after its stay.

**Access:** Admin

**Body** (`application/json`): `DeployWalkInsModel`

Admin simulation: send a batch of walk-in vehicles into a lot through the real entry lane.

| Field | Type | Description |
| --- | --- | --- |
| `lotId` | integer |  |
| `count` | integer | How many vehicles to send in: from 1 up to the lot's free bays; the batch stops when a zone is full. |
| `fillLot` | boolean | Fill the lot: one vehicle for every bay a walk-in may take (Count is ignored). Car bays get 4- or 7-seat cars in the ratio of the two car shares, motorbike bays get motorbikes. |
| `carPercent` | integer | Share of 4-seat cars in the batch, 0 to 100. |
| `car7Percent` | integer | Share of 7-seat cars in the batch, 0 to 100; with the 4-seat share at most 100, the rest are motorbikes. |
| `minStayHours` | number | Shortest stay in hours. While the parking simulation is on, one hour lasts one pricing block. |
| `maxStayHours` | number | Longest stay in hours (at most 72). |
| `noPlatePercent` | integer | Share of vehicles whose plate cannot be read, 0 to 100 (paper ticket only). The Admin screen no longer offers it. |

**Returns:** `ApiResult<DeployWalkInsResultModel>` → `result` is [DeployWalkInsResultModel](#model-deploywalkinsresultmodel)

| Field | Type | Description |
| --- | --- | --- |
| `requested` | integer |  |
| `entered` | integer |  |
| `stoppedReason` | string | Why the batch stopped early (a full zone, a closed lot), in plain words; null when all entered. |

### POST /api/admin/simulation/walk-ins/check-out-all

Every simulated vehicle (of one lot, or of all) pays and leaves now.

**Access:** Admin

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `lotId` | query | integer (int32) | no |  |

**Returns:** `ApiResult<WalkInCheckOutResultModel>` → `result` is [WalkInCheckOutResultModel](#model-walkincheckoutresultmodel)

| Field | Type | Description |
| --- | --- | --- |
| `checkedOut` | integer |  |
| `skipped` | integer | Vehicles that could not leave yet (a lost ticket waiting for the Staff decision, for instance). |

### POST /api/admin/simulation/walk-ins/occupy-booked-bay

A simulated walk-in parks in the bay of a confirmed booking (the next one, the one given, or the one in this bay).

**Access:** Admin

| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| `lotId` | query | integer (int32) | no |  |
| `reservationId` | query | integer (int64) | no |  |
| `slotId` | query | integer (int32) | no |  |

**Returns:** `ApiResult<BookedBayTakenModel>` → `result` is [BookedBayTakenModel](#model-bookedbaytakenmodel)

A simulated walk-in now stands in a booked bay: a case is open for the lot's Staff and the booking's customer was told their bay is taken.

| Field | Type | Description |
| --- | --- | --- |
| `sessionId` | integer (int64) |  |
| `plate` | string |  |
| `bayCode` | string |  |
| `reservationId` | integer (int64) |  |
| `reservationCode` | string |  |
| `caseId` | integer (int64), nullable | The case opened for the lot's Staff (Exceptions & Alerts); null when one was already open. |

### POST /api/admin/simulation/walk-ins/bay

One simulated walk-in for a free bay picked on the 3D model: it waits at the entry lane for the Staff.

**Access:** Admin

**Body** (`application/json`): `DeployWalkInToBayModel`

One simulated walk-in parked in a bay the Admin picked on the 3D model.

| Field | Type | Description |
| --- | --- | --- |
| `lotId` | integer |  |
| `slotId` | integer | The bay: free, not held, not booked and not where the model draws a walk-in without a bay. |
| `vehicleTypeCode` | string | CAR_4, CAR_7 or MOTORBIKE; it must fit the bay. Null picks the bay's own type. |
| `minStayHours` | number | Shortest stay in hours. While the parking simulation is on, one hour lasts one pricing block. |
| `maxStayHours` | number | Longest stay in hours (at most 72). |

**Returns:** `ApiResult<GateRequestModel>` → `result` is [GateRequestModel](#model-gaterequestmodel)

A check-in or check-out request, with everything the Staff needs to decide at the lane.

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer (int64) |  |
| `isSimulated` | boolean | A walk-in the Admin parking simulation sent to the entry lane (no booking, no account). |
| `kind` | string |  |
| `status` | string |  |
| `parkingLotId` | integer |  |
| `lotName` | string |  |
| `plateNumber` | string |  |
| `vehicleLabel` | string | Brand and model, e.g. "Toyota Camry". |
| `vehicleColor` | string |  |
| `paintColor` | string | Colour the 3D gate cameras and lot map paint this vehicle: registered, or picked from the plate (see VehiclePaint). |
| `vehicleTypeId` | integer, nullable |  |
| `vehicleTypeName` | string |  |
| `customerName` | string |  |
| `customerPhone` | string |  |
| `reservationId` | integer (int64), nullable |  |
| `reservationCode` | string |  |
| `reservationStatus` | string |  |
| `arrivalTime` | string (date-time, UTC), nullable |  |
| `checkInFrom` | string (date-time, UTC), nullable |  |
| `checkInUntil` | string (date-time, UTC), nullable |  |
| `slotCode` | string |  |
| `sessionId` | integer (int64), nullable |  |
| `sessionCode` | string |  |
| `sessionStatus` | string |  |
| `entryTime` | string (date-time, UTC), nullable |  |
| `paidAmount` | number | Paid so far on the session (check-out). |
| `exitWindowEndsAt` | string (date-time, UTC), nullable | Paid: the vehicle may leave until then. |
| `problem` | string | Why the barrier would not open right now (booking outside its window, fee still due...), or null. Staff can still try; the gate rules decide. |
| `createdAt` | string (date-time, UTC) |  |
| `handledAt` | string (date-time, UTC), nullable |  |
| `note` | string |  |

### GET /api/admin/simulation

Current simulation settings (seconds used instead of real minutes) and the normal values they replace.

**Access:** Admin

**Returns:** `ApiResult<ParkingSimulationResponseModel>` → `result` is [ParkingSimulationResponseModel](#model-parkingsimulationresponsemodel)

The simulation as the Admin screen shows it.

| Field | Type | Description |
| --- | --- | --- |
| `enabled` | boolean |  |
| `blockSeconds` | integer |  |
| `depositHoldSeconds` | integer |  |
| `holdSeconds` | integer |  |
| `depositPaymentSeconds` | integer |  |
| `earlyArrivalSeconds` | integer |  |
| `cancelRefundSeconds` | integer |  |
| `exitWindowSeconds` | integer |  |
| `normal` | [ParkingSimulationDefaultsModel](#model-parkingsimulationdefaultsmodel) |  |
| `updatedAt` | string (date-time, UTC), nullable |  |
| `updatedBy` | string |  |

### PUT /api/admin/simulation

Turns the simulation on or off and sets the shortened times for fees and booking deadlines.

**Access:** Admin

**Body** (`application/json`): `UpdateParkingSimulationModel`

What the Admin saves on the Parking Simulation screen.

| Field | Type | Description |
| --- | --- | --- |
| `enabled` | boolean |  |
| `blockSeconds` | integer |  |
| `depositHoldSeconds` | integer |  |
| `holdSeconds` | integer |  |
| `depositPaymentSeconds` | integer |  |
| `earlyArrivalSeconds` | integer |  |
| `cancelRefundSeconds` | integer |  |
| `exitWindowSeconds` | integer |  |

**Returns:** `ApiResult<ParkingSimulationResponseModel>` → `result` is [ParkingSimulationResponseModel](#model-parkingsimulationresponsemodel)

The simulation as the Admin screen shows it.

| Field | Type | Description |
| --- | --- | --- |
| `enabled` | boolean |  |
| `blockSeconds` | integer |  |
| `depositHoldSeconds` | integer |  |
| `holdSeconds` | integer |  |
| `depositPaymentSeconds` | integer |  |
| `earlyArrivalSeconds` | integer |  |
| `cancelRefundSeconds` | integer |  |
| `exitWindowSeconds` | integer |  |
| `normal` | [ParkingSimulationDefaultsModel](#model-parkingsimulationdefaultsmodel) |  |
| `updatedAt` | string (date-time, UTC), nullable |  |
| `updatedBy` | string |  |

## Real-time hubs

SignalR hubs (WebSockets, falling back to long polling). Authenticated hubs read the JWT from the `access_token` query string.

| Hub | Route | Access | Client calls | Description |
| --- | --- | --- | --- | --- |

Server-to-client events (method names the client subscribes to with `connection.on(...)`):

| Event | Sent by |
| --- | --- |
| `DutyScheduleChanged` | SignalRParkingRealtimeNotifier |
| `GateRequestChanged` | SignalRParkingRealtimeNotifier |
| `LayoutChanged` | SignalRLotRealtimeNotifier |
| `LotLiveChanged` | SignalRLotRealtimeNotifier |
| `LotPriceChanged` | SignalRLotRealtimeNotifier |
| `LotStatusChanged` | SignalRLotRealtimeNotifier |
| `NotificationCreated` | SignalRUserNotificationNotifier |
| `OpsAlert` | SignalRParkingRealtimeNotifier |
| `PaymentChanged` | SignalRParkingRealtimeNotifier |
| `ReservationChanged` | SignalRParkingRealtimeNotifier |
| `SessionChanged` | SignalRParkingRealtimeNotifier |
| `SlotStatusChanged` | SignalRLotRealtimeNotifier |
| `VerificationChanged` | SignalRVehicleVerificationNotifier |
| `ZoneCounterChanged` | SignalRParkingRealtimeNotifier |

## Status values

String constants returned in `status` and similar fields (`src/PMS.Application/Models/Operations/ParkingStatuses.cs` and the model folders).

| Constant set | Values |
| --- | --- |
| `AccountDeletionRequestStatuses` | `Pending`, `Completed`, `Cancelled` |
| `AssistantModes` | `Model`, `SearchOnly` |
| `BookedBayCaseStatus` | `Open`, `Reassigned`, `Relocated`, `Compensated`, `Closed` |
| `BookingMode` | `Scheduled`, `PayAsYouGo` |
| `CashCloseStatus` | `Open`, `Closed`, `HasDifference`, `Confirmed` |
| `CashTopUpStatus` | `Pending`, `Approved`, `Rejected`, `Cancelled` |
| `EmploymentTypes` | `FullTime`, `Backup`, `Manager` |
| `GateRequestKind` | `CheckIn`, `CheckOut` |
| `GateRequestStatus` | `Waiting`, `Completed`, `Refused`, `Cancelled` |
| `LostTicketCaseStatus` | `Pending`, `Approved`, `Rejected` |
| `LotStatus` | `Active`, `Maintenance`, `TemporarilyClosed`, `Closed`, `Inactive` |
| `NotificationTypes` | `VehicleApproved`, `VehicleRejected`, `CheckIn`, `CheckOut`, `PriceChanged`, `BookedBayTaken`, `BookedBayReassigned`, `BookedBayFreed`, `BookingCancelledByLot`, `DepositRefunded`, `CompensationPaid`, `DepartureSoon`, `DepartureOverdue`, `BookingBayMoved`, `CashDrawerClosed`, `VehicleTowed`, `LotAlmostFull`, `LotFull`, `LotSpaceAvailable`, `AccountDeletionRequested`, `LotPricingChanged` |
| `PaymentChannel` | `App`, `Kiosk`, `Lane` |
| `PaymentMethod` | `Cash`, `Online`, `Wallet` |
| `PaymentProviders` | `VNPay`, `MoMo`, `Wallet` |
| `PaymentPurpose` | `Deposit`, `ParkingFee`, `Refund`, `WalletTopUp`, `Compensation` |
| `PaymentStatus` | `Pending`, `Succeeded`, `Failed`, `Expired`, `RefundPending`, `Refunded` |
| `PenaltyReason` | `WrongBay`, `Overstay` |
| `PlateListType` | `Whitelist`, `Blacklist` |
| `PriceUpdateStatuses` | `Applied`, `Unchanged` |
| `PricingHistoryChangeTypes` | `Create`, `Update`, `StatusChange`, `Delete`, `DraftSaved`, `DraftUpdated`, `DraftDiscarded` |
| `PricingRuleDraftStatuses` | `Open`, `Applied`, `Discarded` |
| `ReservationStatus` | `PendingDeposit`, `Confirmed`, `CheckedIn`, `Completed`, `Cancelled`, `LotCancelled`, `Expired`, `NoShow` |
| `SessionStatus` | `PendingEntry`, `Active`, `LostTicketPending`, `PendingPayment`, `Paid`, `Completed`, `AbnormalClosed`, `EmergencyExit`, `Cancelled` |
| `SessionType` | `WalkIn`, `Reservation`, `Whitelist` |
| `SlotKind` | `Standard`, `Penalty` |
| `SlotStatus` | `Available`, `Reserved`, `Occupied`, `Maintenance` |
| `VehicleDocumentKinds` | `RegistrationCertificate`, `CitizenId`, `Front`, `Back` |
| `VehicleVerificationStatus` | `Draft`, `Pending`, `Processing`, `AutoVerified`, `NeedsReview`, `Approved`, `Rejected` |
| `ViolationType` | `LostTicket`, `Abandoned` |

## Models

Nested types used in the fields above. Enums are serialised as numbers unless noted.

### Model: AccountDeletionRequestModel

A customer's account deletion request.

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer (int64) |  |
| `reason` | string |  |
| `status` | string |  |
| `requestedAt` | string (date-time, UTC) |  |
| `closedAt` | string (date-time, UTC), nullable |  |

### Model: AdminRevenueReportResponse

| Field | Type | Description |
| --- | --- | --- |
| `startDate` | string |  |
| `endDate` | string |  |
| `systemTotalRevenue` | number |  |
| `systemTotalCompensation` | number | Compensations paid in the period, already subtracted from `SystemTotalRevenue`. |
| `systemTotalSessions` | integer |  |
| `activeLotsCount` | integer |  |
| `byLot` | array of [ParkingLotRevenueModel](#model-parkinglotrevenuemodel) |  |
| `paymentMethods` | array of [PaymentMethodBreakdownModel](#model-paymentmethodbreakdownmodel) |  |
| `byVehicleType` | array of [VehicleKindRevenueModel](#model-vehiclekindrevenuemodel) | Revenue and sessions of cars (4 and 7 seats) and motorbikes; OTHER only when above 0. |

### Model: AdminRevenueTimeSeriesResponse

Settled revenue of a date range cut into days, weeks (Monday to Sunday), months or years.

| Field | Type | Description |
| --- | --- | --- |
| `startDate` | string |  |
| `endDate` | string |  |
| `granularity` | string | "DAY", "WEEK", "MONTH" or "YEAR". |
| `points` | array of [RevenueTimeSeriesPointModel](#model-revenuetimeseriespointmodel) | Every period of the range, oldest first, empty ones included; the first and last are clipped to the range. |

### Model: AssignedParkingLotModel

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer |  |
| `code` | string |  |
| `name` | string |  |

### Model: AssistantChatMessage

| Field | Type | Description |
| --- | --- | --- |
| `role` | string | "user" or "assistant". |
| `content` | string |  |

### Model: AssistantStatusModel

Whether the chat widget should be shown and how it answers right now.

| Field | Type | Description |
| --- | --- | --- |
| `enabled` | boolean |  |
| `mode` | string | "Model" when a language model writes the answers, "SearchOnly" when the help sections are returned as they are. |
| `sections` | integer | Number of help sections loaded. |
| `semanticSearch` | boolean | True when sections are searched by meaning (embeddings), false when by keywords. |

### Model: BayForecastModel

What a bay of the lot is expected to be during the window a customer is about to book (team rule of 2026-11-17): the 3D model draws these instead of the live status, so a bay booked until 15:00 shows as bookable from 15:30.

| Field | Type | Description |
| --- | --- | --- |
| `slotId` | integer |  |
| `state` | string | Free, FreeingUp, Booked, Occupied, OutOfService or Penalty (see BayForecastState). |
| `bookable` | boolean | True when the window can be booked in this bay. |
| `freeFrom` | string (date-time, UTC), nullable | FreeingUp: when the vehicle in the bay now is expected to be gone (UTC). |
| `parkedThen` | boolean | A vehicle parked in the bay now is still expected there at the arrival time, or is past its planned exit and still there (overdue), so the map keeps drawing that vehicle. A bay Booked for that time only by a booking whose vehicle has not checked in yet is false: the map draws no car there. |

### Model: BaySessionModel

The vehicle parked in one bay, as Staff, Managers and Admins see it when they click the bay on the 3D lot model: who parked (customer account or walk-in), how long it has been there and the fee so far. Never served on a public endpoint: it carries the plate.

| Field | Type | Description |
| --- | --- | --- |
| `session` | [SessionResponseModel](#model-sessionresponsemodel) |  |
| `customerType` | string | "Member" (a customer account) or "Guest" (walk-in without an account). |
| `customerName` | string | Full name of the customer account; null for a guest. |
| `elapsedMinutes` | integer |  |
| `feeSoFar` | number, nullable | Parking fee so far (before the deposit and payments); null while it cannot be priced (lost-ticket case, still at the barrier). |
| `depositApplied` | number |  |
| `alreadyPaid` | number |  |
| `amountDue` | number, nullable | What paying now would cost; null when `FeeSoFar` is null. |

### Model: BookedBayCaseModel

A walk-in parked in a booked bay, as the lot's Staff see it on the Exceptions screen: the booking, the walk-in, the money at stake and the free bays the booking can move to.

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer (int64) |  |
| `status` | string | Open, Reassigned, Compensated or Closed. |
| `parkingLotId` | integer |  |
| `createdAt` | string (date-time, UTC) |  |
| `resolvedAt` | string (date-time, UTC), nullable |  |
| `resolvedByName` | string | Name of who resolved it, or "System". |
| `resolutionNote` | string |  |
| `reservationId` | integer (int64) |  |
| `reservationCode` | string |  |
| `reservationStatus` | string |  |
| `arrivalTime` | string (date-time, UTC) |  |
| `holdEndsAt` | string (date-time, UTC) |  |
| `customerName` | string |  |
| `bookedPlate` | string | Plate of the booked vehicle. |
| `vehicleTypeId` | integer, nullable |  |
| `vehicleTypeName` | string |  |
| `bayId` | integer |  |
| `bayCode` | string |  |
| `newBayId` | integer, nullable |  |
| `newBayCode` | string |  |
| `walkInSessionId` | integer (int64) |  |
| `walkInSessionCode` | string |  |
| `walkInPlate` | string |  |
| `walkInEntryTime` | string (date-time, UTC) |  |
| `walkInInside` | boolean | The walk-in is still inside the lot. |
| `depositHeld` | number | Deposit still held for the booking (what a cancellation refunds). |
| `depositRefunded` | number |  |
| `compensationAmount` | number | What a cancellation pays now, from the lot's pricing rule of the vehicle type. |
| `compensationPaid` | number |  |
| `freeBays` | array of [BookedBayOptionModel](#model-bookedbayoptionmodel) | Free bays of the booked vehicle type the booking can move to (open cases only). Empty: cancel and compensate. |
| `towBays` | array of [BookedBayOptionModel](#model-bookedbayoptionmodel) | Bays the offending vehicle can be towed to (open cases only), best first: free penalty bays, then, when every penalty bay is taken, free walk-in bays. Empty: move the booking instead, or compensate. |
| `offence` | string | WrongBay (a walk-in) or Overstay (a booking that stayed past its time): what towing would charge for. |
| `penaltyFee` | number | The penalty a tow adds to the offending vehicle's fee now (open), or what it was charged (Relocated). |
| `towedToBayId` | integer, nullable | Bay the offending vehicle was towed to (Relocated). |
| `towedToBayCode` | string |  |

### Model: BookedBayOptionModel

| Field | Type | Description |
| --- | --- | --- |
| `slotId` | integer |  |
| `code` | string |  |
| `zoneName` | string |  |
| `kind` | string | Standard or Penalty. |

### Model: BookedBayTakenModel

A simulated walk-in now stands in a booked bay: a case is open for the lot's Staff and the booking's customer was told their bay is taken.

| Field | Type | Description |
| --- | --- | --- |
| `sessionId` | integer (int64) |  |
| `plate` | string |  |
| `bayCode` | string |  |
| `reservationId` | integer (int64) |  |
| `reservationCode` | string |  |
| `caseId` | integer (int64), nullable | The case opened for the lot's Staff (Exceptions & Alerts); null when one was already open. |

### Model: CashDrawerModel

A Staff cash drawer: the float, the cash taken and the running cash total.

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer (int64), nullable | Null when no drawer is open yet today (Status NotOpened). |
| `parkingLotId` | integer |  |
| `staffUserId` | string |  |
| `staffName` | string |  |
| `businessDate` | string (date, yyyy-MM-dd) |  |
| `closeNo` | integer |  |
| `status` | string | NotOpened, Open, Closed or Confirmed (HasDifference only on drawers closed with a count, before 2026-11-15). |
| `openedAt` | string (date-time, UTC), nullable |  |
| `floatTotal` | number |  |
| `cashCollected` | number | Cash fees this Staff recorded while the drawer was open (the change given back is not kept). |
| `cashPayments` | integer |  |
| `cashTotal` | number | Cash in the drawer: float + cash collected + approved top-ups. Live while open, frozen at the close. |
| `countedTotal` | number, nullable | Only on drawers closed with a banknote count (before 2026-11-15). |
| `difference` | number, nullable | Counted − expected on those older drawers; negative when cash was missing. |
| `differenceReason` | string |  |
| `closedAt` | string (date-time, UTC), nullable |  |
| `confirmedBy` | string |  |
| `confirmedByName` | string |  |
| `confirmedAt` | string (date-time, UTC), nullable |  |
| `confirmNote` | string |  |
| `defaultFloat` | number | The standard float a drawer opened by the system starts with, in VND. |
| `topUpTotal` | number | Cash the Manager approved into this drawer (already in CashTotal). |
| `topUps` | array of [CashTopUpModel](#model-cashtopupmodel) | Every request for more cash made for this drawer, newest first. |

### Model: CashTopUpModel

A request for more cash in a Staff cash drawer.

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer (int64) |  |
| `parkingLotId` | integer |  |
| `drawerId` | integer (int64) |  |
| `closeNo` | integer |  |
| `staffUserId` | string |  |
| `staffName` | string |  |
| `total` | number |  |
| `reason` | string |  |
| `status` | string | Pending, Approved, Rejected or Cancelled. |
| `createdAt` | string (date-time, UTC) |  |
| `decidedBy` | string |  |
| `decidedByName` | string |  |
| `decidedAt` | string (date-time, UTC), nullable |  |
| `decisionNote` | string |  |
| `drawerOpen` | boolean | The drawer is still open, so the cash can still go into it. |

### Model: CheckInResultModel

| Field | Type | Description |
| --- | --- | --- |
| `outcome` | string | "Created" (barrier opens, waiting for the sensor) or "Blocked". |
| `barrierOpen` | boolean |  |
| `alerts` | array of [GateAlertModel](#model-gatealertmodel) |  |
| `session` | [SessionResponseModel](#model-sessionresponsemodel) |  |
| `ticket` | string | Signed QR ticket for a Guest (lot code, entry time, lane). |

### Model: CheckoutQuoteModel

| Field | Type | Description |
| --- | --- | --- |
| `session` | [SessionResponseModel](#model-sessionresponsemodel) |  |
| `durationMinutes` | integer |  |
| `fee` | number |  |
| `lostTicketFee` | number |  |
| `exitWindowLateFee` | number |  |
| `penaltyFee` | number | Penalty of a vehicle towed out of a booked bay (0 when it never was). |
| `penaltyReason` | string | WrongBay or Overstay when the vehicle was towed; null otherwise. |
| `depositApplied` | number |  |
| `alreadyPaid` | number |  |
| `amountDue` | number |  |
| `depositRefund` | number | Residual deposit refunded at check-out. |
| `zeroFeeReason` | string |  |
| `canOpenBarrier` | boolean | Paid (or 0 VND) and the plates match: the barrier may open. |
| `alerts` | array of [GateAlertModel](#model-gatealertmodel) |  |
| `days` | array of [FeeDayModel](#model-feedaymodel) |  |
| `pricingRuleId` | integer, nullable | PricingRule id/version, or null for the configured default tariff. |
| `pricingRuleVersion` | integer, nullable |  |

### Model: CheckoutResultModel

| Field | Type | Description |
| --- | --- | --- |
| `session` | [SessionResponseModel](#model-sessionresponsemodel) |  |
| `barrierOpen` | boolean |  |
| `depositRefund` | number |  |
| `alerts` | array of [GateAlertModel](#model-gatealertmodel) |  |

### Model: CreateUserResponseModel

| Field | Type | Description |
| --- | --- | --- |
| `id` | string (uuid) |  |
| `employeeCode` | string |  |

### Model: CurrentSessionModel

A vehicle of the customer that is inside a lot right now, with everything the app's "active session" card shows: where it is parked, the running fee, the tariff, the open payment and the exit pass.

| Field | Type | Description |
| --- | --- | --- |
| `session` | [SessionResponseModel](#model-sessionresponsemodel) |  |
| `lotName` | string |  |
| `lotAddress` | string |  |
| `lotDistrict` | string |  |
| `lotLatitude` | number, nullable | Map position of the lot, for the directions map; null when the Admin has not set it. |
| `lotLongitude` | number, nullable |  |
| `entryGateName` | string | Name of the entry lane, e.g. "Entry lane 1". |
| `entryMethod` | string | How the entry was identified: "Plate" (ANPR), "Reservation" (booking QR or code) or "Manual". |
| `vehicleLabel` | string | Brand and model of the vehicle, e.g. "Toyota Camry". |
| `bookingMode` | string | "Scheduled" or "PayAsYouGo" when the vehicle came on a booking. |
| `plannedDeparture` | string (date-time, UTC), nullable | Planned departure of a Scheduled booking. |
| `elapsedMinutes` | integer |  |
| `lostTicketPending` | boolean | The ticket was reported lost and the case waits for the Staff decision: no fee is quoted yet (all amounts are 0) and the vehicle cannot be prepaid or checked out until the case is decided. |
| `feeSoFar` | number | Parking fee so far (before the deposit and payments). |
| `depositApplied` | number |  |
| `alreadyPaid` | number |  |
| `amountDue` | number | What paying now would cost (fee minus deposit and payments). |
| `tariff` | [CurrentTariffModel](#model-currenttariffmodel) |  |
| `pendingPayment` | [PaymentResponseModel](#model-paymentresponsemodel) | Open VNPay / MoMo payment started from the app, if any. |
| `exitPass` | [ExitPassModel](#model-exitpassmodel) |  |

### Model: CurrentTariffModel

The price list the running fee follows.

| Field | Type | Description |
| --- | --- | --- |
| `graceMinutes` | integer | Free when the whole stay is at most this long. |
| `blockMinutes` | integer | Length of one paid block (60 = per started hour). |
| `blockPrice` | number |  |
| `maxDailyFee` | number, nullable | Cap per calendar day, if any. |

### Model: CustomerAccountModel

One customer account in the Admin's User Accounts list.

| Field | Type | Description |
| --- | --- | --- |
| `id` | string |  |
| `userName` | string |  |
| `fullName` | string |  |
| `email` | string |  |
| `phoneNumber` | string |  |
| `role` | string |  |
| `isActive` | boolean |  |
| `deletionRequest` | [AccountDeletionRequestModel](#model-accountdeletionrequestmodel) | The customer's pending deletion request, or null. |

### Model: DashboardOverviewDto

Network-wide headline numbers shown on the top cards of the Admin dashboard.

| Field | Type | Description |
| --- | --- | --- |
| `totalGrossRevenue` | number | Gross revenue in VND across all lots. |
| `networkLoadFactor` | number | Share of occupied bays across the whole network, as a percentage (0-100). |
| `totalBays` | integer |  |
| `occupiedBays` | integer |  |
| `activeUsers` | integer | Number of active customer accounts. |
| `activeStaff` | integer | Number of active Manager and Staff accounts. |

### Model: DeployWalkInsResultModel

| Field | Type | Description |
| --- | --- | --- |
| `requested` | integer |  |
| `entered` | integer |  |
| `stoppedReason` | string | Why the batch stopped early (a full zone, a closed lot), in plain words; null when all entered. |

### Model: DutyCandidateModel

| Field | Type | Description |
| --- | --- | --- |
| `employeeId` | integer |  |
| `fullName` | string |  |
| `employeeCode` | string |  |
| `employmentType` | string |  |
| `eligible` | boolean |  |
| `warning` | string |  |
| `blockedReason` | string |  |
| `shiftsThisWeek` | integer |  |

### Model: DutyCellModel

One shift of one date on the board.

| Field | Type | Description |
| --- | --- | --- |
| `date` | string (date, yyyy-MM-dd) |  |
| `slot` | integer |  |
| `startsAt` | string (date-time, UTC) |  |
| `endsAt` | string (date-time, UTC) |  |
| `employeeId` | integer, nullable |  |
| `employeeName` | string |  |
| `employmentType` | string |  |
| `isOneDayChange` | boolean | The shift was changed for this date only (it differs from the weekly pattern). |
| `onLeaveName` | string | Who is on approved leave for this shift (the person replaced). |
| `leavePending` | boolean | The person on the shift has asked for leave on this date (Manager and the person only). |
| `attendanceStatus` | string | "Working", "Completed", "Absent" or null (only the person themselves and the Manager). |
| `isLate` | boolean | Started after the shift began. |
| `checkInAt` | string (date-time, UTC), nullable |  |
| `checkOutAt` | string (date-time, UTC), nullable |  |
| `isPast` | boolean |  |
| `isMine` | boolean |  |

### Model: DutyShiftModel

| Field | Type | Description |
| --- | --- | --- |
| `parkingLotId` | integer |  |
| `lotName` | string |  |
| `date` | string (date, yyyy-MM-dd) |  |
| `slot` | integer |  |
| `startsAt` | string (date-time, UTC) |  |
| `endsAt` | string (date-time, UTC) |  |
| `attendanceStatus` | string |  |
| `isLate` | boolean |  |
| `checkInAt` | string (date-time, UTC), nullable |  |
| `checkOutAt` | string (date-time, UTC), nullable |  |

### Model: DutyStaffModel

| Field | Type | Description |
| --- | --- | --- |
| `employeeId` | integer |  |
| `userId` | string |  |
| `fullName` | string |  |
| `employeeCode` | string |  |
| `employmentType` | string |  |
| `isActive` | boolean |  |

### Model: DutyStatusModel

What the signed-in Staff member can do now.

| Field | Type | Description |
| --- | --- | --- |
| `requireShiftForPos` | boolean |  |
| `onShift` | boolean | Checked in to a shift that has not ended: the POS is open. |
| `canStart` | boolean |  |
| `current` | [DutyShiftModel](#model-dutyshiftmodel) | The shift being worked, or the one whose start window is open. |
| `next` | [DutyShiftModel](#model-dutyshiftmodel) |  |
| `employmentType` | string |  |

### Model: DutyWeekModel

| Field | Type | Description |
| --- | --- | --- |
| `parkingLotId` | integer |  |
| `lotName` | string |  |
| `timeZoneId` | string |  |
| `weekStart` | string (date, yyyy-MM-dd) |  |
| `today` | string (date, yyyy-MM-dd) |  |
| `cells` | array of [DutyCellModel](#model-dutycellmodel) |  |
| `staff` | array of [DutyStaffModel](#model-dutystaffmodel) | Manager only: Staff of the lot to choose from. |
| `emptyShifts` | integer |  |
| `pendingLeaveRequests` | integer |  |

### Model: EmployeeAccountResponseModel

A Manager or Staff account with the lots it covers.

| Field | Type | Description |
| --- | --- | --- |
| `id` | string |  |
| `userName` | string |  |
| `fullName` | string |  |
| `email` | string |  |
| `phoneNumber` | string |  |
| `role` | string |  |
| `employeeCode` | string |  |
| `isActive` | boolean |  |
| `status` | string | Employee record status: Active, Inactive or Terminated. |
| `createdAt` | string (date-time, UTC), nullable |  |
| `employmentType` | string | Staff: "FullTime" (monthly salary) or "Backup" (paid by the hour). |
| `parkingLots` | array of [AssignedParkingLotModel](#model-assignedparkinglotmodel) | Managers: the lots they manage. Staff: the lot they work at. |

### Model: ExitPassModel

The exit pass the customer shows at the exit lane. Every vehicle inside a lot has one from the moment it checked in: the lane scans it to find the session, then charges what is still due. After a prepayment it also proves the fee is paid until `ValidUntil` (works offline).

| Field | Type | Description |
| --- | --- | --- |
| `sessionId` | integer (int64) |  |
| `sessionCode` | string |  |
| `token` | string | Signed token to render as a QR code. |
| `prepaid` | boolean | The fee is paid: the barrier opens without charging (until `ValidUntil`). |
| `validUntil` | string (date-time, UTC), nullable | End of the Exit Window after a prepayment; null when the fee is paid at the exit. |
| `amountDue` | number | Still to pay at the exit lane (0 when prepaid or free). |

### Model: FeeDayModel

| Field | Type | Description |
| --- | --- | --- |
| `date` | string (date, yyyy-MM-dd) |  |
| `minutes` | integer |  |
| `blocks` | integer |  |
| `amount` | number |  |
| `capped` | boolean |  |

### Model: GateAlertModel

| Field | Type | Description |
| --- | --- | --- |
| `code` | string | LOT_CLOSED, PLATE_REQUIRED, LOW_CONFIDENCE, DUPLICATE_SESSION, BLACKLISTED, WHITELISTED, RESERVATION_INVALID, RESERVATION_OUTSIDE_WINDOW, RESERVATION_PLATE_MISMATCH, ZONE_FULL, SLOT_UNAVAILABLE. |
| `message` | string |  |
| `blocking` | boolean | The barrier stays closed until this is resolved. |
| `canOverride` | boolean | The Staff may let the vehicle in anyway with a reason. |
| `relatedSessionId` | integer (int64), nullable | The other session for DUPLICATE_SESSION, so the Staff can look at it. |

### Model: GateRequestDecisionModel

Outcome of "Open barrier": the request (Completed when the barrier opened, still Waiting when blocked) with the gate result. Check-in leaves the session PendingEntry until the Staff confirms the vehicle passed.

| Field | Type | Description |
| --- | --- | --- |
| `request` | [GateRequestModel](#model-gaterequestmodel) |  |
| `barrierOpen` | boolean |  |
| `checkIn` | [CheckInResultModel](#model-checkinresultmodel) |  |
| `checkOut` | [CheckoutResultModel](#model-checkoutresultmodel) |  |
| `alerts` | array of [GateAlertModel](#model-gatealertmodel) | Blocking alerts the Staff must clear (or refuse the request). |

### Model: GateRequestModel

A check-in or check-out request, with everything the Staff needs to decide at the lane.

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer (int64) |  |
| `isSimulated` | boolean | A walk-in the Admin parking simulation sent to the entry lane (no booking, no account). |
| `kind` | string |  |
| `status` | string |  |
| `parkingLotId` | integer |  |
| `lotName` | string |  |
| `plateNumber` | string |  |
| `vehicleLabel` | string | Brand and model, e.g. "Toyota Camry". |
| `vehicleColor` | string |  |
| `paintColor` | string | Colour the 3D gate cameras and lot map paint this vehicle: registered, or picked from the plate (see VehiclePaint). |
| `vehicleTypeId` | integer, nullable |  |
| `vehicleTypeName` | string |  |
| `customerName` | string |  |
| `customerPhone` | string |  |
| `reservationId` | integer (int64), nullable |  |
| `reservationCode` | string |  |
| `reservationStatus` | string |  |
| `arrivalTime` | string (date-time, UTC), nullable |  |
| `checkInFrom` | string (date-time, UTC), nullable |  |
| `checkInUntil` | string (date-time, UTC), nullable |  |
| `slotCode` | string |  |
| `sessionId` | integer (int64), nullable |  |
| `sessionCode` | string |  |
| `sessionStatus` | string |  |
| `entryTime` | string (date-time, UTC), nullable |  |
| `paidAmount` | number | Paid so far on the session (check-out). |
| `exitWindowEndsAt` | string (date-time, UTC), nullable | Paid: the vehicle may leave until then. |
| `problem` | string | Why the barrier would not open right now (booking outside its window, fee still due...), or null. Staff can still try; the gate rules decide. |
| `createdAt` | string (date-time, UTC) |  |
| `handledAt` | string (date-time, UTC), nullable |  |
| `note` | string |  |

### Model: GateReservationLookupModel

What the entry lane shows once the Staff scans a reservation QR or types its code: the booking, the booked vehicle (to fill the plate and vehicle type) and whether it can check in right now.

| Field | Type | Description |
| --- | --- | --- |
| `reservation` | [ReservationResponseModel](#model-reservationresponsemodel) |  |
| `vehicleTypeId` | integer |  |
| `vehicleTypeName` | string |  |
| `vehicleBrand` | string |  |
| `vehicleModel` | string |  |
| `vehicleColor` | string |  |
| `customerName` | string |  |
| `canCheckIn` | boolean | True when the booking is confirmed, inside its check-in window and the vehicle is not parked anywhere. |
| `problem` | string | Why it cannot check in (null when it can). |
| `openSessionCode` | string | Open session of the booked vehicle, if it is already inside a lot. |

### Model: GateResponseModel

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer |  |
| `code` | string |  |
| `name` | string |  |
| `direction` | string | "In", "Out" or "Both". |

### Model: HourlyFlowModel

Recent hourly vehicle traffic flow (check-ins and check-outs).

| Field | Type | Description |
| --- | --- | --- |
| `hour` | string |  |
| `checkIns` | integer |  |
| `checkOuts` | integer |  |

### Model: HubPerformanceDto

Performance of one parking lot (hub) on the Admin dashboard.

| Field | Type | Description |
| --- | --- | --- |
| `lotId` | integer |  |
| `lotName` | string |  |
| `location` | string |  |
| `totalBays` | integer |  |
| `occupiedBays` | integer |  |
| `occupancyRate` | number | Share of occupied bays in this lot, as a percentage (0-100). |
| `todayRevenue` | number | Revenue in VND collected today. |
| `mTDRevenue` | number | Revenue in VND collected since the first day of the current month (month-to-date). |

### Model: Layout2DCellModel

| Field | Type | Description |
| --- | --- | --- |
| `slotId` | integer |  |
| `code` | string |  |
| `zoneId` | integer |  |
| `vehicleTypeCode` | string |  |
| `row` | integer |  |
| `col` | integer |  |
| `rotation` | integer |  |
| `status` | string |  |
| `vehicleColor` | string | Colour to paint the vehicle parked here, the same the gate cameras use (see VehiclePaint); null when the bay is empty. Never a plate. |
| `parkedVehicleTypeCode` | string | Type of the vehicle parked here, which a car bay does not fix (CAR_4 or CAR_7); null when none is known. |
| `bookedLater` | boolean | Free now but booked for later (its hold has not started): the map draws counted walk-ins in bays without a booking first, as the entry lane and the simulation park them. Never who booked it. |
| `kind` | string | Standard or Penalty (a bay kept for towed vehicles, never booked). |

### Model: Layout2DFloorModel

| Field | Type | Description |
| --- | --- | --- |
| `floorNo` | integer |  |
| `name` | string |  |
| `kind` | string |  |
| `rows` | integer |  |
| `cols` | integer |  |
| `total` | integer |  |
| `free` | integer |  |
| `penaltyTotal` | integer | Penalty bays on this level (not in Total / Free). |
| `penaltyFree` | integer |  |
| `cells` | array of [Layout2DCellModel](#model-layout2dcellmodel) | Filled when detail = slots. |
| `zoneBlocks` | array of [Layout2DZoneBlockModel](#model-layout2dzoneblockmodel) | Filled when detail = zones. |

### Model: Layout2DResponseModel

| Field | Type | Description |
| --- | --- | --- |
| `parkingLotId` | integer |  |
| `parkingLotName` | string |  |
| `lotStatus` | string |  |
| `version` | integer |  |
| `detail` | string | slots or zones. |
| `floors` | array of [Layout2DFloorModel](#model-layout2dfloormodel) |  |
| `zoneCounters` | array of [ZoneAvailabilityModel](#model-zoneavailabilitymodel) | Free and total spaces of each active zone, from its live counter (walk-ins have no bay of their own). |

### Model: Layout2DZoneBlockModel

The cells a zone covers on one floor, as a bounding box of rows and columns.

| Field | Type | Description |
| --- | --- | --- |
| `zoneId` | integer |  |
| `code` | string |  |
| `name` | string |  |
| `minRow` | integer |  |
| `maxRow` | integer |  |
| `minCol` | integer |  |
| `maxCol` | integer |  |
| `total` | integer |  |
| `free` | integer |  |

### Model: LayoutFloorModel

| Field | Type | Description |
| --- | --- | --- |
| `floorNo` | integer | 0 = ground level. |
| `name` | string |  |
| `kind` | string | car, motorbike or mixed. |
| `rows` | integer |  |
| `cols` | integer |  |

### Model: LayoutResponseModel

| Field | Type | Description |
| --- | --- | --- |
| `parkingLotId` | integer |  |
| `parkingLotName` | string |  |
| `lotStatus` | string | Lot lifecycle status, so clients can show "Temporarily closed". |
| `version` | integer | Changes when the layout is regenerated; clients cache the layout by it. |
| `templateId` | string | The ready-made model (L3S20, L3S50, L4S30) the 3D renderer draws. |
| `publishedAt` | string (date-time, UTC), nullable |  |
| `updatedAt` | string (date-time, UTC) |  |
| `floors` | array of [LayoutFloorModel](#model-layoutfloormodel) |  |
| `zones` | array of [LayoutZoneModel](#model-layoutzonemodel) |  |
| `slots` | array of [LayoutSlotModel](#model-layoutslotmodel) |  |

### Model: LayoutSlotModel

A placed slot: geometry plus the business data needed to colour and pick it. Never a plate.

| Field | Type | Description |
| --- | --- | --- |
| `slotId` | integer |  |
| `code` | string |  |
| `zoneId` | integer |  |
| `vehicleTypeCode` | string |  |
| `floorNo` | integer |  |
| `row` | integer |  |
| `col` | integer |  |
| `rotation` | integer |  |
| `modelUrl` | string |  |
| `kind` | string | Standard or Penalty (a bay kept for towed vehicles, never booked). |

### Model: LayoutStatusResponseModel

| Field | Type | Description |
| --- | --- | --- |
| `parkingLotId` | integer |  |
| `version` | integer | Version of the published layout these statuses belong to. |
| `generatedAt` | string (date-time, UTC) |  |
| `slots` | array of [SlotStatusModel](#model-slotstatusmodel) |  |
| `zones` | array of [ZoneAvailabilityModel](#model-zoneavailabilitymodel) |  |

### Model: LayoutZoneModel

| Field | Type | Description |
| --- | --- | --- |
| `zoneId` | integer |  |
| `code` | string |  |
| `name` | string |  |
| `zoneType` | string |  |
| `floorNo` | integer, nullable |  |

### Model: LeaveBalanceModel

| Field | Type | Description |
| --- | --- | --- |
| `year` | integer |  |
| `entitledDays` | integer |  |
| `paidDaysUsed` | integer |  |
| `maxDaysPerMonth` | integer |  |
| `daysThisMonth` | integer |  |

### Model: LeaveBalanceRowModel

| Field | Type | Description |
| --- | --- | --- |
| `employeeId` | integer |  |
| `userId` | string |  |
| `fullName` | string |  |
| `employeeCode` | string |  |
| `lotName` | string |  |
| `employmentType` | string |  |
| `year` | integer |  |
| `entitledDays` | integer |  |
| `paidDaysUsed` | integer |  |
| `revision` | integer |  |

### Model: LeavePreviewModel

| Field | Type | Description |
| --- | --- | --- |
| `fromDate` | string (date, yyyy-MM-dd) |  |
| `toDate` | string (date, yyyy-MM-dd) |  |
| `calendarDays` | integer |  |
| `shifts` | array of [LeaveShiftModel](#model-leaveshiftmodel) |  |
| `paidDays` | integer |  |
| `unpaidDays` | integer |  |
| `problem` | string | Why the request cannot be sent; null when it can. |

### Model: LeaveReplacementInput

| Field | Type | Description |
| --- | --- | --- |
| `date` | string (date, yyyy-MM-dd) |  |
| `slot` | integer |  |
| `employeeId` | integer, nullable |  |

### Model: LeaveRequestModel

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer |  |
| `employeeId` | integer |  |
| `employeeName` | string |  |
| `employmentType` | string |  |
| `fromDate` | string (date, yyyy-MM-dd) |  |
| `toDate` | string (date, yyyy-MM-dd) |  |
| `reason` | string |  |
| `status` | string |  |
| `decisionReason` | string |  |
| `createdAt` | string (date-time, UTC) |  |
| `decidedAt` | string (date-time, UTC), nullable |  |
| `paidDays` | integer |  |
| `unpaidDays` | integer |  |
| `shifts` | array of [LeaveShiftModel](#model-leaveshiftmodel) | Pending: the shifts that need someone else. |

### Model: LeaveShiftModel

| Field | Type | Description |
| --- | --- | --- |
| `date` | string (date, yyyy-MM-dd) |  |
| `slot` | integer |  |
| `startsAt` | string (date-time, UTC) |  |
| `endsAt` | string (date-time, UTC) |  |

### Model: LoginResponseModel

| Field | Type | Description |
| --- | --- | --- |
| `userId` | string |  |
| `username` | string |  |
| `fullName` | string |  |
| `email` | string |  |
| `phoneNumber` | string |  |
| `role` | string |  |
| `employeeCode` | string |  |
| `token` | string |  |
| `requiresTwoFactor` | boolean |  |
| `twoFactorToken` | string |  |
| `destination` | string |  |

### Model: LotOccupancyModel

Live occupancy of one lot from its zone counters (walk-ins and bookings alike).

| Field | Type | Description |
| --- | --- | --- |
| `parkingLotId` | integer |  |
| `totalBays` | integer |  |
| `occupiedBays` | integer |  |
| `freeBays` | integer |  |
| `occupancyRate` | number | Occupied bays over total bays, 0-100, one decimal. |
| `baysByVehicle` | array of [PublicLotBaysModel](#model-publiclotbaysmodel) | Free and total bays per vehicle family (CAR, MOTORBIKE). |
| `zones` | array of [LotZoneOccupancyModel](#model-lotzoneoccupancymodel) |  |

### Model: LotTemplateResponseModel

A ready-made parking building the Admin picks when registering a lot (GET /api/lot-templates).

| Field | Type | Description |
| --- | --- | --- |
| `id` | string | L3S20, L3S50 or L4S30; the same ids the frontend 3D renderer knows. |
| `name` | string |  |
| `summary` | string |  |
| `slotsPerFloor` | integer |  |
| `penaltySlotsPerFloor` | integer | Penalty bays on every level, for towed vehicles; not part of the slot counts below. |
| `carSlots` | integer |  |
| `motorbikeSlots` | integer |  |
| `totalSlots` | integer |  |
| `floors` | array of [LayoutFloorModel](#model-layoutfloormodel) |  |

### Model: LotZoneOccupancyModel

One active zone of a lot and its live counter.

| Field | Type | Description |
| --- | --- | --- |
| `zoneId` | integer |  |
| `zoneName` | string |  |
| `vehicleType` | string | CAR or MOTORBIKE, from the zone's bays; null when it has none. |
| `totalBays` | integer |  |
| `occupiedBays` | integer |  |
| `freeBays` | integer |  |

### Model: ManagerRevenueReportResponse

| Field | Type | Description |
| --- | --- | --- |
| `managerUserId` | string |  |
| `startDate` | string |  |
| `endDate` | string |  |
| `totalRevenue` | number |  |
| `totalCompensation` | number | Compensations paid in the period, already subtracted from `TotalRevenue`. |
| `totalSessions` | integer |  |
| `byLot` | array of [ParkingLotRevenueModel](#model-parkinglotrevenuemodel) |  |
| `paymentMethods` | array of [PaymentMethodBreakdownModel](#model-paymentmethodbreakdownmodel) |  |

### Model: MyLeaveModel

| Field | Type | Description |
| --- | --- | --- |
| `balance` | [LeaveBalanceModel](#model-leavebalancemodel) |  |
| `requests` | array of [LeaveRequestModel](#model-leaverequestmodel) |  |
| `noLeaveUntil` | string (date, yyyy-MM-dd), nullable | First month after joining mid-month: no leave. |

### Model: NotificationListModel

The newest notifications and how many are still unread.

| Field | Type | Description |
| --- | --- | --- |
| `items` | array of [NotificationModel](#model-notificationmodel) |  |
| `unreadCount` | integer |  |

### Model: NotificationModel

One notification as the customer sees it.

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer (int64) |  |
| `type` | string |  |
| `title` | string |  |
| `message` | string |  |
| `refType` | string |  |
| `refId` | string |  |
| `eventAt` | string (date-time, UTC), nullable | When the event happened (check-in / check-out time, decision time), UTC. |
| `data` | object (map of string → string) | Extra values for the UI: plateNumber, lotName, entryTime, exitTime, durationMinutes, fee, note. |
| `createdAt` | string (date-time, UTC) |  |
| `readAt` | string (date-time, UTC), nullable |  |

### Model: ParkedVehicleModel

What the map draws of a parked vehicle. Never a plate.

| Field | Type | Description |
| --- | --- | --- |
| `vehicleColor` | string | Colour to paint it: the registered colour, or one picked from the plate for an unregistered vehicle (see VehiclePaint). Never a plate. |
| `vehicleTypeCode` | string | CAR_4, CAR_7 or MOTORBIKE; null when unknown. |
| `sessionId` | integer (int64) | The open session of this vehicle, so Staff, Managers and Admins can open its details from the 3D model even when it has no bay (a counted walk-in). Only an internal number: the details endpoint checks role and lot. |

### Model: ParkingHistoryItemModel

A finished parking session as the customer sees it in the history table.

| Field | Type | Description |
| --- | --- | --- |
| `sessionId` | integer (int64) |  |
| `sessionCode` | string |  |
| `status` | string | Completed, AbnormalClosed or EmergencyExit. |
| `sessionType` | string | WalkIn, Reservation or Whitelist. |
| `entryTime` | string (date-time, UTC) |  |
| `exitTime` | string (date-time, UTC), nullable |  |
| `durationMinutes` | integer |  |
| `parkingLotId` | integer |  |
| `lotName` | string |  |
| `lotDistrict` | string |  |
| `lotAddress` | string |  |
| `zoneName` | string |  |
| `slotCode` | string |  |
| `vehicleId` | string (uuid), nullable |  |
| `plateNumber` | string |  |
| `vehicleTypeName` | string |  |
| `reservationCode` | string |  |
| `finalFee` | number | Total parking fee after discounts, before the deposit. |
| `depositApplied` | number | Reservation deposit counted towards the fee. |
| `paidAmount` | number | Money paid for the session itself (cash and online). |
| `receiptNumber` | string | Invoice number of the receipt, or the session code when nothing was invoiced. |

### Model: ParkingHistoryPageModel

One page of past sessions, newest exit first, with totals over the whole filter.

| Field | Type | Description |
| --- | --- | --- |
| `items` | array of [ParkingHistoryItemModel](#model-parkinghistoryitemmodel) |  |
| `page` | integer |  |
| `pageSize` | integer |  |
| `totalCount` | integer |  |
| `totalSpent` | number | Fees of every session matching the filter (not only this page). |

### Model: ParkingLotCapacityModel

Real-time occupancy and performance data of one parking lot.

| Field | Type | Description |
| --- | --- | --- |
| `id` | string |  |
| `code` | string |  |
| `name` | string |  |
| `address` | string |  |
| `managerOnDuty` | string |  |
| `status` | string | OPEN, FULL, MAINTENANCE, or CLOSED. |
| `lastUpdated` | string |  |
| `overallOccupancyPercentage` | number |  |
| `capacityByVehicle` | array of [VehicleCapacityDetailModel](#model-vehiclecapacitydetailmodel) |  |
| `zones` | array of [ZoneCapacityDetailModel](#model-zonecapacitydetailmodel) |  |
| `layoutTemplate` | string |  |
| `recentHourlyFlow` | array of [HourlyFlowModel](#model-hourlyflowmodel) |  |

### Model: ParkingLotResponseModel

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer |  |
| `code` | string |  |
| `name` | string |  |
| `address` | string |  |
| `city` | string |  |
| `district` | string |  |
| `latitude` | number, nullable |  |
| `longitude` | number, nullable |  |
| `openTime` | string (time, HH:mm:ss), nullable |  |
| `closeTime` | string (time, HH:mm:ss), nullable |  |
| `is24Hours` | boolean |  |
| `capacity` | integer |  |
| `layoutTemplate` | string |  |
| `imageUrl` | string |  |
| `description` | string |  |
| `phone` | string |  |
| `status` | string | What everyone sees: an Active lot without an active Manager and Staff is reported as Maintenance. `StoredStatus` keeps the status the Admin set. |
| `storedStatus` | string | The status saved on the lot (Active, Maintenance, TemporarilyClosed, Closed, Inactive). |
| `isStaffed` | boolean | True when the lot has an active Manager and at least one active Staff member. |
| `isBookable` | boolean | True when customers can book it: open and staffed. |
| `closedFrom` | string (date-time, UTC), nullable |  |
| `closedUntil` | string (date-time, UTC), nullable |  |
| `closureReason` | string |  |
| `maintenanceNotice` | string |  |
| `partnerId` | integer, nullable |  |
| `managerUserId` | string |  |
| `timeZoneId` | string |  |
| `isDeleted` | boolean |  |
| `createdAt` | string (date-time, UTC) |  |
| `updatedAt` | string (date-time, UTC), nullable |  |
| `createdBy` | string |  |
| `totalZones` | integer |  |
| `totalSlots` | integer |  |

### Model: ParkingLotRevenueModel

| Field | Type | Description |
| --- | --- | --- |
| `parkingLotId` | integer |  |
| `parkingLotName` | string |  |
| `totalRevenue` | number | Fees collected minus `Compensation`. |
| `compensation` | number | Compensations the lot paid customers whose booked bay a walk-in took. |
| `totalSessions` | integer |  |
| `managerUserId` | string |  |

### Model: ParkingReceiptModel

An e-receipt of a finished session: the history row plus the fee breakdown and the payments.

| Field | Type | Description |
| --- | --- | --- |
| `sessionId` | integer (int64) |  |
| `sessionCode` | string |  |
| `status` | string | Completed, AbnormalClosed or EmergencyExit. |
| `sessionType` | string | WalkIn, Reservation or Whitelist. |
| `entryTime` | string (date-time, UTC) |  |
| `exitTime` | string (date-time, UTC), nullable |  |
| `durationMinutes` | integer |  |
| `parkingLotId` | integer |  |
| `lotName` | string |  |
| `lotDistrict` | string |  |
| `lotAddress` | string |  |
| `zoneName` | string |  |
| `slotCode` | string |  |
| `vehicleId` | string (uuid), nullable |  |
| `plateNumber` | string |  |
| `vehicleTypeName` | string |  |
| `reservationCode` | string |  |
| `finalFee` | number | Total parking fee after discounts, before the deposit. |
| `depositApplied` | number | Reservation deposit counted towards the fee. |
| `paidAmount` | number | Money paid for the session itself (cash and online). |
| `receiptNumber` | string | Invoice number of the receipt, or the session code when nothing was invoiced. |
| `customerName` | string |  |
| `lotPhone` | string |  |
| `originalFee` | number |  |
| `discountAmount` | number |  |
| `zeroFeeReason` | string | Why the fee was zero (grace period, whitelist...), when it was. |
| `issuedAt` | string (date-time, UTC) |  |
| `payments` | array of [ParkingReceiptPaymentModel](#model-parkingreceiptpaymentmodel) |  |

### Model: ParkingReceiptPaymentModel

A settled payment on a receipt: the reservation deposit or the parking fee.

| Field | Type | Description |
| --- | --- | --- |
| `paymentCode` | string |  |
| `purpose` | string | Deposit or ParkingFee. |
| `method` | string | Cash or Online. |
| `provider` | string | VNPay or MoMo for online payments. |
| `amount` | number |  |
| `paidAt` | string (date-time, UTC), nullable |  |

### Model: ParkingSimulationDefaultsModel

The normal (non-simulated) values, shown next to each simulated one.

| Field | Type | Description |
| --- | --- | --- |
| `depositHoldMinutes` | integer |  |
| `holdMinutes` | integer |  |
| `depositPaymentMinutes` | integer |  |
| `earlyArrivalMinutes` | integer |  |
| `cancelRefundMinutes` | integer |  |
| `exitWindowMinutes` | integer |  |

### Model: ParkingSimulationResponseModel

The simulation as the Admin screen shows it.

| Field | Type | Description |
| --- | --- | --- |
| `enabled` | boolean |  |
| `blockSeconds` | integer |  |
| `depositHoldSeconds` | integer |  |
| `holdSeconds` | integer |  |
| `depositPaymentSeconds` | integer |  |
| `earlyArrivalSeconds` | integer |  |
| `cancelRefundSeconds` | integer |  |
| `exitWindowSeconds` | integer |  |
| `normal` | [ParkingSimulationDefaultsModel](#model-parkingsimulationdefaultsmodel) |  |
| `updatedAt` | string (date-time, UTC), nullable |  |
| `updatedBy` | string |  |

### Model: PayAllResultModel

| Field | Type | Description |
| --- | --- | --- |
| `month` | string (date, yyyy-MM-dd) |  |
| `paidCount` | integer |  |
| `total` | number |  |

### Model: PayLineModel

One line of a payslip: the base salary, a deduction, extra hours or an adjustment.

| Field | Type | Description |
| --- | --- | --- |
| `kind` | string | "Base", "Absence", "UnpaidLeave", "ExtraHours", "Hours", "Adjustment" or "Simulated". |
| `label` | string |  |
| `quantity` | number |  |
| `unitAmount` | number |  |
| `amount` | number |  |
| `details` | array of string | Dates or shifts the line comes from, e.g. "2026-11-05" or "2026-11-20 12:00–18:00". |

### Model: PaySlipModel

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer (int64) |  |
| `employeeId` | integer |  |
| `employeeName` | string |  |
| `employeeCode` | string |  |
| `parkingLotId` | integer, nullable |  |
| `lotName` | string |  |
| `month` | string (date, yyyy-MM-dd) |  |
| `kind` | string |  |
| `baseAmount` | number |  |
| `deductions` | number |  |
| `overtime` | number |  |
| `adjustments` | number |  |
| `netAmount` | number |  |
| `status` | string | "Unpaid" or "Paid"; "Estimate" for a month that has not ended. |
| `isSimulated` | boolean |  |
| `paidAt` | string (date-time, UTC), nullable |  |
| `lines` | array of [PayLineModel](#model-paylinemodel) |  |

### Model: PaymentCallbackResultModel

Result of a VNPay / MoMo return or IPN after the signature check.

| Field | Type | Description |
| --- | --- | --- |
| `signatureValid` | boolean |  |
| `outcome` | string | "Applied", "AlreadyProcessed", "Failed", "NotFound", "InvalidAmount", "InvalidSignature", "Refunded". |
| `message` | string |  |
| `payment` | [PaymentResponseModel](#model-paymentresponsemodel) |  |

### Model: PaymentMethodBreakdownModel

| Field | Type | Description |
| --- | --- | --- |
| `method` | string | Frontend payment method category: "CASH", "QR_BANKING", "RFID_WALLET", or "OTHER". |
| `amount` | number | Net revenue in VND collected via this method for eligible sessions. |
| `percentage` | number | Percentage share of total revenue rounded to 1 decimal place. |

### Model: PaymentResponseModel

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer (int64) |  |
| `code` | string |  |
| `provider` | string | "VNPay", "MoMo" or null for cash. |
| `method` | string |  |
| `purpose` | string |  |
| `channel` | string |  |
| `amount` | number |  |
| `status` | string |  |
| `payUrl` | string | Hosted payment page to redirect to (or show as a QR at the lane). |
| `qrCode` | string | What to encode in a QR for the customer to scan: MoMo's own app QR when the gateway gave one, otherwise the pay page (`PayUrl`). |
| `expiresAt` | string (date-time, UTC), nullable |  |
| `createdAt` | string (date-time, UTC) |  |
| `paidAt` | string (date-time, UTC), nullable |  |
| `reservationId` | integer (int64), nullable |  |
| `sessionId` | integer (int64), nullable |  |
| `refundedAmount` | number |  |
| `refundOfPaymentId` | integer (int64), nullable |  |
| `message` | string |  |
| `exitPass` | string | Signed Exit Pass after an app/kiosk prepayment, for gates that are offline. |
| `exitWindowEndsAt` | string (date-time, UTC), nullable |  |
| `callbackDeadline` | string (date-time, UTC), nullable | When the Staff may switch to another method if no callback came. |

### Model: PaymentSimulationModel

Whether simulated payments are allowed on this server (development / testing only).

| Field | Type | Description |
| --- | --- | --- |
| `enabled` | boolean |  |

### Model: PayrollReportModel

| Field | Type | Description |
| --- | --- | --- |
| `month` | string (date, yyyy-MM-dd) |  |
| `monthEnded` | boolean | The month is over, so it can be paid. |
| `unpaidCount` | integer |  |
| `unpaidTotal` | number |  |
| `paidTotal` | number |  |
| `simulatedTotal` | number |  |
| `slips` | array of [PaySlipModel](#model-payslipmodel) |  |

### Model: PlateAvailabilityResponseModel

| Field | Type | Description |
| --- | --- | --- |
| `licensePlate` | string |  |
| `isAvailable` | boolean |  |
| `reason` | string, nullable |  |

### Model: PricingFieldChangeModel

One changed field. Values are the raw JSON values (numbers, "HH:mm:ss" times, text, or null).

| Field | Type | Description |
| --- | --- | --- |
| `field` | string | camelCase field name of the rule, e.g. "blockPrice", "maxDailyFee", "status". |
| `oldValue` | object, nullable |  |
| `newValue` | object, nullable |  |

### Model: PricingRuleDraftModel

A price change saved as a draft for one pricing rule.

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer |  |
| `pricingRuleId` | integer |  |
| `values` | [UpdatePricingRuleModel](#model-updatepricingrulemodel) | The proposed values, in the same shape as a rule update. |
| `note` | string |  |
| `baseVersionNo` | integer | The rule version the draft was based on. |
| `currentVersionNo` | integer | The rule's live version now; when it is newer than `BaseVersionNo` the prices changed since. |
| `status` | string | "Open", "Applied" or "Discarded". |
| `createdBy` | string |  |
| `createdByName` | string | The full name of the Manager who saved the draft, when known. |
| `createdAt` | string (date-time, UTC) |  |
| `updatedAt` | string (date-time, UTC), nullable |  |

### Model: PricingRuleHistoryModel

One entry of a lot's pricing history: who changed which rule, when, and what changed.

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer (int64) |  |
| `pricingRuleId` | integer |  |
| `ruleName` | string |  |
| `vehicleTypeCode` | string |  |
| `vehicleTypeName` | string |  |
| `changeType` | string | One of `PricingHistoryChangeTypes`. |
| `versionNo` | integer, nullable | The rule version after the change, when the row records it. |
| `draftId` | integer, nullable | The draft the row is about (draft rows and applied drafts), when known. |
| `changedBy` | string |  |
| `changedByName` | string |  |
| `changedByRole` | string | "Admin" or "Manager" when the account is known. |
| `changedAt` | string (date-time, UTC) |  |
| `reason` | string |  |
| `changes` | array of [PricingFieldChangeModel](#model-pricingfieldchangemodel) | The fields that changed. For a created rule, its starting values (old value null); for a draft, what it proposes compared with the live prices at that time. |

### Model: PricingRuleModel

Detailed DTO for a pricing rule / tariff configuration.

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer |  |
| `code` | string |  |
| `name` | string |  |
| `parkingLotId` | integer, nullable |  |
| `zoneId` | integer, nullable |  |
| `vehicleTypeId` | integer |  |
| `vehicleTypeCode` | string |  |
| `vehicleTypeName` | string |  |
| `chargeModel` | string | "Block" (default), "Hourly", "PerEntry", or "DayNight". |
| `entryFee` | number |  |
| `firstBlockMinutes` | integer, nullable |  |
| `firstBlockPrice` | number, nullable |  |
| `blockMinutes` | integer, nullable |  |
| `blockPrice` | number, nullable |  |
| `dayStartTime` | string (time, HH:mm:ss), nullable |  |
| `nightStartTime` | string (time, HH:mm:ss), nullable |  |
| `dayPrice` | number, nullable |  |
| `nightPrice` | number, nullable |  |
| `maxDailyFee` | number, nullable |  |
| `graceMinutes` | integer |  |
| `overnightSurcharge` | number |  |
| `overstayAfterHours` | integer, nullable |  |
| `overstaySurchargePerDay` | number |  |
| `lostTicketFee` | number |  |
| `noShowFee` | number |  |
| `bookedBayCompensation` | number | Paid into the customer's XXIV wallet when a walk-in took their booked bay and no other bay was free. |
| `penaltyFee` | number | Owed at check-out by a vehicle towed out of a booked bay (a walk-in in the wrong bay, or an overstay). |
| `currency` | string |  |
| `priority` | integer |  |
| `effectiveFrom` | string (date-time, UTC) |  |
| `effectiveTo` | string (date-time, UTC), nullable |  |
| `status` | string | "Draft", "Active", "Inactive", "Archived". |
| `versionNo` | integer |  |
| `approvedBy` | string |  |
| `approvedAt` | string (date-time, UTC), nullable |  |
| `createdBy` | string |  |
| `createdAt` | string (date-time, UTC) |  |
| `updatedAt` | string (date-time, UTC), nullable |  |
| `priceUpdateStatus` | string | What happened to the charging fields of the last update, one of `PriceUpdateStatuses`: "Applied" (live now) or "Unchanged" (same as the live price). Null outside an update response. |

### Model: ProfileFieldAvailabilityModel

| Field | Type | Description |
| --- | --- | --- |
| `isPhoneAvailable` | boolean |  |
| `phoneReason` | string, nullable |  |
| `isCitizenIdAvailable` | boolean |  |
| `citizenIdReason` | string, nullable |  |

### Model: PublicLotBaysModel

Free and total bays of one vehicle family in a lot.

| Field | Type | Description |
| --- | --- | --- |
| `vehicleType` | string | CAR (4- and 7-seat cars share bays) or MOTORBIKE. |
| `totalBays` | integer |  |
| `freeBays` | integer |  |

### Model: PublicLotPriceModel

Public price of one vehicle type at a lot (what the gates charge now), for customers.

| Field | Type | Description |
| --- | --- | --- |
| `vehicleTypeId` | integer |  |
| `vehicleTypeCode` | string |  |
| `vehicleTypeName` | string |  |
| `chargeModel` | string | "Block" (same price all day), "DayNight" (block price by the hour it starts) or "PerEntry" (one fee per calendar day). |
| `entryFee` | number | "PerEntry": the fee per calendar day. Other models: added once on top of the blocks. |
| `graceMinutes` | integer |  |
| `firstBlockMinutes` | integer, nullable |  |
| `firstBlockPrice` | number, nullable |  |
| `blockMinutes` | integer |  |
| `blockPrice` | number |  |
| `dayStartTime` | string (time, HH:mm:ss), nullable |  |
| `nightStartTime` | string (time, HH:mm:ss), nullable |  |
| `dayPrice` | number, nullable |  |
| `nightPrice` | number, nullable |  |
| `maxDailyFee` | number, nullable |  |

### Model: PublicParkingLotResponseModel

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer |  |
| `code` | string |  |
| `name` | string |  |
| `address` | string |  |
| `city` | string |  |
| `district` | string |  |
| `latitude` | number, nullable | Map position of the lot; null until an Admin sets it (clients then locate the lot by address). |
| `longitude` | number, nullable |  |
| `openTime` | string (time, HH:mm:ss), nullable |  |
| `closeTime` | string (time, HH:mm:ss), nullable |  |
| `is24Hours` | boolean |  |
| `capacity` | integer |  |
| `layoutTemplate` | string |  |
| `imageUrl` | string |  |
| `description` | string |  |
| `phone` | string |  |
| `status` | string | Active, or Maintenance (also when the lot has no Manager and Staff on duty yet). |
| `isBookable` | boolean | False while the lot is under maintenance: it can be viewed but not booked. |
| `maintenanceNotice` | string | Why the lot cannot be booked, in plain words; null when it can. |
| `totalBays` | integer | Bays in the lot's active zones: the zone counters, or the active slots of zones without one. |
| `freeBays` | integer | Bays free right now, from the same zone counters (live). |
| `baysByVehicle` | array of [PublicLotBaysModel](#model-publiclotbaysmodel) | Free and total bays per vehicle family (CAR, MOTORBIKE). Counts only, never plates. |

### Model: RejectedVehicleModel

A registration Staff rejected: the vehicle left the customer's fleet; the note says why.

| Field | Type | Description |
| --- | --- | --- |
| `verificationId` | string (uuid) |  |
| `vehicleId` | string (uuid) |  |
| `licensePlate` | string |  |
| `brand` | string |  |
| `model` | string |  |
| `reviewNote` | string | Staff's reason for the customer. |
| `decidedAt` | string (date-time, UTC), nullable |  |

### Model: ResendTwoFactorResponseModel

| Field | Type | Description |
| --- | --- | --- |
| `succeeded` | boolean |  |
| `twoFactorToken` | string |  |
| `destination` | string |  |
| `message` | string |  |

### Model: ReservationQrModel

Signed reservation QR; the app renders `QrPayload` as a QR code.

| Field | Type | Description |
| --- | --- | --- |
| `reservationId` | integer (int64) |  |
| `code` | string |  |
| `qrPayload` | string |  |
| `validFrom` | string (date-time, UTC) |  |
| `validUntil` | string (date-time, UTC) |  |

### Model: ReservationResponseModel

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer (int64) |  |
| `code` | string |  |
| `status` | string |  |
| `parkingLotId` | integer |  |
| `parkingLotName` | string |  |
| `parkingLotAddress` | string |  |
| `parkingLotDistrict` | string |  |
| `zoneId` | integer, nullable |  |
| `zoneName` | string |  |
| `slotId` | integer, nullable |  |
| `slotCode` | string |  |
| `vehicleId` | string (uuid) |  |
| `plateNumber` | string |  |
| `vehicleLabel` | string | Brand and model of the booked vehicle, e.g. "Toyota Camry". |
| `arrivalTime` | string (date-time, UTC) |  |
| `bookingMode` | string | "Scheduled" or "PayAsYouGo". |
| `departureTime` | string (date-time, UTC), nullable | Planned departure of a Scheduled booking (null for pay-as-you-go). |
| `isSlotHeld` | boolean | The bay is marked Reserved for this booking now (it is locked shortly before arrival). |
| `checkInFrom` | string (date-time, UTC) | Check-in window. |
| `checkInUntil` | string (date-time, UTC) |  |
| `depositAmount` | number |  |
| `hasDeposit` | boolean | False for a booking made without a deposit (shorter hold, nothing to pay or refund). |
| `holdMinutes` | integer | Minutes the slot is held after the arrival time: 30 with a deposit, 15 without. |
| `holdSeconds` | integer | The same hold in seconds (a simulated hold can be shorter than a minute). |
| `depositDueAt` | string (date-time, UTC), nullable | Pay the deposit before this or the reservation expires. |
| `refundAmount` | number |  |
| `cancelReason` | string |  |
| `cancelledBy` | string |  |
| `createdAt` | string (date-time, UTC) |  |
| `confirmedAt` | string (date-time, UTC), nullable |  |
| `canChange` | boolean | The arrival time / slot can still be changed. |
| `canCancel` | boolean |  |
| `refundIfCancelledNow` | number | What a cancellation now would refund. |
| `pendingPayment` | [PaymentResponseModel](#model-paymentresponsemodel) | The open deposit payment, if one was started. |

### Model: RevenueTimeSeriesLotModel

| Field | Type | Description |
| --- | --- | --- |
| `parkingLotId` | integer |  |
| `parkingLotName` | string |  |
| `totalRevenue` | number | Fees minus `Compensation`. |
| `compensation` | number |  |
| `totalSessions` | integer |  |
| `carSessions` | integer |  |
| `motorbikeSessions` | integer |  |

### Model: RevenueTimeSeriesPointModel

| Field | Type | Description |
| --- | --- | --- |
| `startDate` | string | First day of the period (yyyy-MM-dd). |
| `endDate` | string | Last day of the period, inclusive (yyyy-MM-dd). |
| `totalRevenue` | number | Fees minus `Compensation` (car and motorbike revenue are net of their own compensations too). |
| `compensation` | number | Compensations paid in the period to customers whose booked bay a walk-in took. |
| `totalSessions` | integer |  |
| `carRevenue` | number |  |
| `carSessions` | integer |  |
| `motorbikeRevenue` | number |  |
| `motorbikeSessions` | integer |  |
| `byLot` | array of [RevenueTimeSeriesLotModel](#model-revenuetimeserieslotmodel) | Lots with at least one settled session or compensation in the period, sorted by name. |

### Model: SessionResponseModel

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer (int64) |  |
| `code` | string |  |
| `parkingLotId` | integer |  |
| `status` | string |  |
| `sessionType` | string |  |
| `plateNumber` | string |  |
| `hasPlate` | boolean |  |
| `vehicleTypeId` | integer, nullable |  |
| `vehicleTypeName` | string |  |
| `paintColor` | string | Colour the 3D gate cameras and lot map paint this vehicle: registered, or picked from the plate (see VehiclePaint). |
| `entryTime` | string (date-time, UTC) |  |
| `entryConfirmedAt` | string (date-time, UTC), nullable |  |
| `entryGateId` | integer |  |
| `zoneId` | integer, nullable |  |
| `zoneName` | string |  |
| `slotId` | integer, nullable |  |
| `slotCode` | string |  |
| `reservationId` | integer (int64), nullable |  |
| `reservationCode` | string |  |
| `isCustomerAccount` | boolean |  |
| `paidAmount` | number |  |
| `finalFee` | number |  |
| `exitWindowEndsAt` | string (date-time, UTC), nullable |  |
| `exitTime` | string (date-time, UTC), nullable |  |
| `isManualEntry` | boolean |  |
| `noPlateReason` | string |  |
| `isLostTicket` | boolean |  |
| `lostTicketStatus` | string | Latest lost-ticket case: Pending, Approved or Rejected; null without a case (or an old one with no status). |
| `lostTicketReportedBy` | string | User id of who reported the latest lost-ticket case; that account cannot decide it. |
| `lostTicketReportedAt` | string (date-time, UTC), nullable |  |
| `lostTicketReason` | string | Why the ticket was reported lost (what the Staff checked). |
| `lostTicketApprovalMode` | string | Who has to decide the open case: Staff (papers uploaded), Manager, or Conditional once approved on the spot. |
| `lostTicketHasPapers` | boolean | The Staff uploaded the Citizen ID and registration photos for the latest case. |
| `lostTicketDecisionNote` | string | The Manager's remarks or rejection reason. |
| `plateMismatch` | boolean |  |
| `isOverdue` | boolean |  |
| `zeroFeeReason` | string |  |
| `overrideNote` | string |  |
| `penaltyReason` | string | WrongBay or Overstay when Staff towed the vehicle out of a booked bay; null otherwise. |
| `penaltyFee` | number | Penalty owed at check-out for the tow (0 when it never was towed). |
| `relocatedAt` | string (date-time, UTC), nullable |  |

### Model: SimulatedWalkInModel

One simulated walk-in still inside a lot.

| Field | Type | Description |
| --- | --- | --- |
| `sessionId` | integer (int64) |  |
| `sessionCode` | string |  |
| `lotId` | integer |  |
| `lotName` | string |  |
| `plate` | string | Plate read at the entry; empty when the vehicle has no readable plate. |
| `hasPlate` | boolean |  |
| `vehicleTypeName` | string |  |
| `zoneName` | string |  |
| `entryTime` | string (date-time, UTC) |  |
| `plannedExitAt` | string (date-time, UTC), nullable | When the simulation drives it out. |
| `status` | string |  |
| `lostTicket` | boolean |  |

### Model: SlotResponseModel

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer |  |
| `zoneId` | integer |  |
| `zoneCode` | string |  |
| `zoneName` | string |  |
| `parkingLotId` | integer |  |
| `parkingLotCode` | string |  |
| `vehicleTypeId` | integer |  |
| `vehicleTypeCode` | string |  |
| `vehicleTypeName` | string |  |
| `code` | string |  |
| `status` | string |  |
| `dedicatedVehicleId` | string (uuid), nullable |  |
| `dedicatedNote` | string |  |
| `isActive` | boolean |  |
| `kind` | string | Standard or Penalty (kept for towed vehicles, never booked). |

### Model: SlotStatusModel

| Field | Type | Description |
| --- | --- | --- |
| `slotId` | integer |  |
| `status` | string | Available, Occupied, Reserved or Maintenance. |

### Model: StaffPaymentHistoryItemModel

One parking-fee payment taken at a lot (counter, exit lane, app or wallet).

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer (int64) |  |
| `code` | string |  |
| `paidAt` | string (date-time, UTC), nullable |  |
| `sessionId` | integer (int64), nullable |  |
| `sessionCode` | string |  |
| `plateNumber` | string |  |
| `method` | string | Cash, Wallet, VNPay or MoMo. |
| `channel` | string | Lane, Kiosk (counter) or App. |
| `amount` | number |  |
| `status` | string |  |
| `collectedByName` | string | The Staff who took the payment; null for online payments and for simulated vehicles (paid by the system). |
| `isSimulated` | boolean | A walk-in sent by the Admin parking simulation: demo traffic, paid automatically at the exit lane. |

### Model: StaffPaymentHistoryPageModel

A page of a lot's payment history, newest first.

| Field | Type | Description |
| --- | --- | --- |
| `items` | array of [StaffPaymentHistoryItemModel](#model-staffpaymenthistoryitemmodel) |  |
| `page` | integer |  |
| `pageSize` | integer |  |
| `totalCount` | integer |  |

### Model: StaffSessionHistoryPageModel

| Field | Type | Description |
| --- | --- | --- |
| `items` | array of [SessionResponseModel](#model-sessionresponsemodel) |  |
| `page` | integer |  |
| `pageSize` | integer |  |
| `totalCount` | integer |  |

### Model: UpdatePricingRuleModel

Request DTO to update an existing pricing rule.

| Field | Type | Description |
| --- | --- | --- |
| `name` | string |  |
| `zoneId` | integer, nullable |  |
| `vehicleTypeId` | integer |  |
| `chargeModel` | string |  |
| `entryFee` | number |  |
| `firstBlockMinutes` | integer, nullable |  |
| `firstBlockPrice` | number, nullable |  |
| `blockMinutes` | integer, nullable |  |
| `blockPrice` | number, nullable |  |
| `dayStartTime` | string (time, HH:mm:ss), nullable |  |
| `nightStartTime` | string (time, HH:mm:ss), nullable |  |
| `dayPrice` | number, nullable |  |
| `nightPrice` | number, nullable |  |
| `maxDailyFee` | number, nullable |  |
| `graceMinutes` | integer |  |
| `overnightSurcharge` | number |  |
| `overstayAfterHours` | integer, nullable |  |
| `overstaySurchargePerDay` | number |  |
| `lostTicketFee` | number |  |
| `noShowFee` | number |  |
| `bookedBayCompensation` | number | Paid into the customer's XXIV wallet when a walk-in took their booked bay and no other bay was free. |
| `penaltyFee` | number, nullable | Owed at check-out by a vehicle towed out of a booked bay. Left out: the default of the vehicle type (new rule) or the current value. |
| `priority` | integer |  |
| `effectiveFrom` | string (date-time, UTC) |  |
| `effectiveTo` | string (date-time, UTC), nullable |  |
| `status` | string |  |
| `reason` | string |  |

### Model: UserProfileResponseModel

| Field | Type | Description |
| --- | --- | --- |
| `userId` | string |  |
| `fullName` | string |  |
| `phoneNumber` | string |  |
| `email` | string |  |
| `avatarUrl` | string |  |
| `citizenId` | string |  |
| `isActive` | boolean |  |
| `status` | string |  |
| `hasPassword` | boolean |  |
| `role` | string |  |
| `employeeCode` | string |  |
| `createdAt` | string (date-time, UTC), nullable |  |
| `updatedAt` | string (date-time, UTC), nullable |  |
| `vehicles` | array of [VehicleResponseModel](#model-vehicleresponsemodel) |  |

### Model: UserResponseModel

| Field | Type | Description |
| --- | --- | --- |
| `id` | string |  |
| `userName` | string |  |
| `fullName` | string |  |
| `email` | string |  |
| `phoneNumber` | string |  |
| `role` | string |  |
| `employeeCode` | string |  |
| `isActive` | boolean |  |
| `createdAt` | string (date-time, UTC), nullable | When the employee record was created; null for customer accounts. |

### Model: VehicleCapacityDetailModel

Capacity breakdown for a vehicle family (CAR, MOTORBIKE).

| Field | Type | Description |
| --- | --- | --- |
| `vehicleType` | string |  |
| `totalSlots` | integer |  |
| `occupiedSlots` | integer |  |
| `availableSlots` | integer |  |
| `maintenanceSlots` | integer |  |

### Model: VehicleDocumentFileModel

One uploaded file (its bytes are fetched from the file endpoint).

| Field | Type | Description |
| --- | --- | --- |
| `documentId` | string (uuid) |  |
| `documentType` | string |  |
| `side` | string |  |
| `fileName` | string |  |
| `contentType` | string |  |
| `sizeBytes` | integer (int64) |  |
| `uploadedAt` | string (date-time, UTC) |  |
| `isAvailable` | boolean | False once the photo was deleted (30 days after the decision). |

### Model: VehicleKindRevenueModel

Revenue of one vehicle family: "CAR" (CAR_4 and CAR_7), "MOTORBIKE" or "OTHER" (no vehicle type recorded).

| Field | Type | Description |
| --- | --- | --- |
| `vehicleType` | string |  |
| `totalRevenue` | number |  |
| `totalSessions` | integer |  |

### Model: VehicleResponseModel

| Field | Type | Description |
| --- | --- | --- |
| `vehicleId` | string (uuid) |  |
| `licensePlate` | string |  |
| `vehicleTypeId` | integer |  |
| `vehicleType` | string |  |
| `brand` | string |  |
| `model` | string |  |
| `color` | string |  |
| `citizenId` | string | Citizen ID (CCCD) of the registered owner. |
| `isDefault` | boolean |  |
| `isActive` | boolean |  |
| `verificationStatus` | string | Registration status from the latest paper check: null (no papers submitted yet), Draft, NeedsReview (waiting for Staff), Approved or Rejected. Only an approved vehicle can be booked. |
| `verificationNote` | string | Staff note on the latest decision (the reason when rejected). |
| `createdAt` | string (date-time, UTC) |  |
| `updatedAt` | string (date-time, UTC), nullable |  |

### Model: VehicleTypeResponseModel

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer |  |
| `code` | string |  |
| `name` | string |  |
| `description` | string |  |
| `sortOrder` | integer |  |

### Model: VehicleVerificationModel

A vehicle paper check as the uploader (and Staff) see it.

| Field | Type | Description |
| --- | --- | --- |
| `verificationId` | string (uuid) |  |
| `vehicleId` | string (uuid) |  |
| `licensePlate` | string |  |
| `status` | string | Draft, NeedsReview, Approved or Rejected (legacy checks may still show Pending, Processing or AutoVerified). |
| `statusReason` | string |  |
| `documents` | array of [VehicleDocumentFileModel](#model-vehicledocumentfilemodel) |  |
| `missingDocuments` | array of string | "CitizenId/Front"-style entries still needed before the check can be submitted. |
| `createdAt` | string (date-time, UTC) |  |
| `submittedAt` | string (date-time, UTC), nullable |  |
| `decidedAt` | string (date-time, UTC), nullable |  |
| `reviewNote` | string |  |
| `filesDeleteAt` | string (date-time, UTC), nullable | When the photos will be (or were) deleted under the photo retention rule. |
| `filesDeletedAt` | string (date-time, UTC), nullable |  |

### Model: VehicleVerificationReviewModel

A check in the Staff review queue, with the account and vehicle data to compare the papers with.

| Field | Type | Description |
| --- | --- | --- |
| `verificationId` | string (uuid) |  |
| `vehicleId` | string (uuid) |  |
| `licensePlate` | string |  |
| `status` | string | Draft, NeedsReview, Approved or Rejected (legacy checks may still show Pending, Processing or AutoVerified). |
| `statusReason` | string |  |
| `documents` | array of [VehicleDocumentFileModel](#model-vehicledocumentfilemodel) |  |
| `missingDocuments` | array of string | "CitizenId/Front"-style entries still needed before the check can be submitted. |
| `createdAt` | string (date-time, UTC) |  |
| `submittedAt` | string (date-time, UTC), nullable |  |
| `decidedAt` | string (date-time, UTC), nullable |  |
| `reviewNote` | string |  |
| `filesDeleteAt` | string (date-time, UTC), nullable | When the photos will be (or were) deleted under the photo retention rule. |
| `filesDeletedAt` | string (date-time, UTC), nullable |  |
| `customerName` | string |  |
| `customerCitizenId` | string |  |
| `customerDateOfBirth` | string (date, yyyy-MM-dd), nullable |  |
| `vehicleType` | string |  |
| `brand` | string |  |
| `model` | string |  |
| `color` | string |  |
| `ownerCitizenId` | string | Citizen ID of the registered owner typed on the vehicle form (may differ from the customer's). |

### Model: WalkInCheckOutResultModel

| Field | Type | Description |
| --- | --- | --- |
| `checkedOut` | integer |  |
| `skipped` | integer | Vehicles that could not leave yet (a lost ticket waiting for the Staff decision, for instance). |

### Model: WalkInSimulationOverviewModel

| Field | Type | Description |
| --- | --- | --- |
| `inside` | array of [SimulatedWalkInModel](#model-simulatedwalkinmodel) | Simulated vehicles still inside, newest entry first. |
| `completedCount` | integer | Simulated vehicles that paid and left. |
| `revenue` | number | What the simulated vehicles paid (parking fee, lost-ticket fines, late fees). |
| `totalBays` | integer, nullable | Bays of the lot in active zones; null when no lot is chosen. |
| `freeBays` | integer, nullable | Bays of the lot a vehicle can park in now: the most vehicles one batch can send; null when no lot is chosen. |

### Model: WalletResponseModel

| Field | Type | Description |
| --- | --- | --- |
| `balance` | number |  |
| `holdAmount` | number |  |
| `currency` | string |  |
| `status` | string |  |
| `dailyTopUpLimit` | number | Most the customer can top up online per calendar day. |
| `topUpRemainingToday` | number | What is left of today's top-up limit (paid and still-payable top-ups count). |
| `minTopUp` | number | Smallest online top-up accepted. |
| `recentTransactions` | array of [WalletTransactionResponseModel](#model-wallettransactionresponsemodel) |  |

### Model: WalletTransactionResponseModel

| Field | Type | Description |
| --- | --- | --- |
| `id` | string |  |
| `title` | string |  |
| `subtitle` | string |  |
| `amount` | number |  |
| `balanceBefore` | number | Wallet balance just before and just after this transaction. |
| `balanceAfter` | number |  |
| `status` | string |  |
| `type` | string |  |
| `method` | string |  |
| `createdAt` | string (date-time, UTC) |  |

### Model: ZoneAvailabilityModel

| Field | Type | Description |
| --- | --- | --- |
| `zoneId` | integer |  |
| `total` | integer |  |
| `free` | integer |  |
| `walkIns` | array of [ParkedVehicleModel](#model-parkedvehiclemodel) | The vehicles counted in this zone without a bay of their own, oldest entry first. Only the 2D plan with detail = slots fills it. |

### Model: ZoneCapacityDetailModel

Zone occupancy details for the modal dialog.

| Field | Type | Description |
| --- | --- | --- |
| `zoneId` | string |  |
| `zoneName` | string |  |
| `totalSlots` | integer |  |
| `occupiedSlots` | integer |  |
| `status` | string | AVAILABLE, WARNING, or FULL. |

### Model: ZoneCounterModel

| Field | Type | Description |
| --- | --- | --- |
| `zoneId` | integer |  |
| `zoneCode` | string |  |
| `zoneName` | string |  |
| `vehicleTypeId` | integer, nullable |  |
| `totalCapacity` | integer |  |
| `occupiedSpaces` | integer |  |
| `availableSpaces` | integer |  |

### Model: ZoneResponseModel

| Field | Type | Description |
| --- | --- | --- |
| `id` | integer |  |
| `parkingLotId` | integer |  |
| `parkingLotCode` | string |  |
| `parkingLotName` | string |  |
| `code` | string |  |
| `name` | string |  |
| `zoneType` | string |  |
| `floorNo` | integer, nullable |  |
| `capacity` | integer |  |
| `maxReservationSlots` | integer, nullable |  |
| `layoutJson` | string |  |
| `isActive` | boolean |  |
| `createdAt` | string (date-time, UTC) |  |
| `updatedAt` | string (date-time, UTC), nullable |  |
| `totalSlots` | integer |  |

