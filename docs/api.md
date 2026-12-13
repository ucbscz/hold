# API Reference

The API is a REST contract under `/api`. Collection resources use short, lowercase, one-word plural nouns, and the current user's cart is the only singleton resource. Examples: `/api/equipos`, `/api/grupos`, and `/api/carrito`.

## Conventions

- JSON property names retain the backend DTO contract.
- Collection queries use `GET`; creation uses `POST`; full updates use `PUT`; and deletion uses `DELETE`.
- Partial state changes use `PATCH`.
- Nested resources describe ownership, for example `/api/grupos/{id}/comentarios`.
- Filters use query parameters instead of action routes such as `buscar`, `por-grupo`, or `historial`.
- Routes are lowercase. Previous mixed-case client routes and earlier API routes are not supported or redirected.
- Protected browser routes require the signed access cookie. Root operations require `administrador`. Loan and user management also allow `administrador_laboratorio`; it cannot grant or modify administrator privileges, delete users/loans, access other administrative tables or change configuration.

## Client Routes

The Angular application uses lowercase Spanish paths with one-word segments and no hyphens. `/login` is the explicit authentication exception.

| Route             | Purpose                         |
| ----------------- | ------------------------------- |
| `/login`          | Authenticate an existing user.  |
| `/registro`       | Register a new user.            |
| `/inicio`         | Browse the equipment catalog.   |
| `/equipo/{id}`    | View one equipment group.       |
| `/carrito`        | Review and schedule a request.  |
| `/reserva`        | Review and sign the contract.   |
| `/perfil`         | View and edit the user profile. |
| `/historial`      | Review the user's loans.        |
| `/administracion` | Open the administration panel.  |
| `/terminos`       | Read the terms and conditions.  |
| `/privacidad`     | Read the privacy policy.        |
| `/verificar`      | Confirm a local account email.  |
| `/recuperar`      | Reset a forgotten password.     |

## Response Contract

Successful responses include a status code and a `Value` payload:

```json
{
  "Status": 200,
  "Value": { "Id": 1, "Nombre": "Osciloscopio" },
  "Errors": [],
  "ValidationErrors": []
}
```

Validation and domain failures preserve the same structure:

```json
{
  "Status": 400,
  "Value": null,
  "Errors": ["Carnet ya existe"],
  "ValidationErrors": []
}
```

Unexpected errors follow [RFC 9457 Problem Details](https://www.rfc-editor.org/rfc/rfc9457) with the `application/problem+json` media type. `detail` is a safe message for the user and never contains internal exception data. `traceId` is the W3C trace identifier of the request; the same value appears in the server log entry that holds the full exception.

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.6.1",
  "title": "An error occurred while processing your request.",
  "status": 500,
  "detail": "Error interno del servidor. Por favor intenta de nuevo más tarde.",
  "traceId": "4bf92f3577b34da6a3ce929d0e0e4736"
}
```

The web client shows that identifier as the error code of any `5xx` response, so a reported failure can be located in the logs.

| Status                  | Meaning                                           |
| ----------------------- | ------------------------------------------------- |
| `200 OK`                | Request completed successfully.                   |
| `201 Created`           | Resource created successfully.                    |
| `204 No Content`        | Resource deleted successfully.                    |
| `400 Bad Request`       | Validation or business-rule failure.              |
| `401 Unauthorized`      | Missing or invalid credentials.                   |
| `403 Forbidden`         | Authenticated user does not have permission.      |
| `404 Not Found`         | Resource does not exist or is not visible.        |
| `409 Conflict`          | Duplicate catalog name/code or referenced record. |
| `429 Too Many Requests` | Rate limit exceeded; respect `Retry-After`.       |

## Authentication

Successful local and external-provider authentication writes an access cookie and a rotating refresh cookie. Both are `HttpOnly`, `SameSite=Strict`, scoped to API paths and marked `Secure` outside Development. Authentication responses contain the safe user projection and never expose either token to JavaScript. API clients must preserve cookies between requests.

| Method | Route                            | Purpose                                                         |
| ------ | -------------------------------- | --------------------------------------------------------------- |
| `POST` | `/api/usuarios`                  | Register a local user or complete an external registration.     |
| `POST` | `/api/auth/login`                | Authenticate a verified local account and create a session.     |
| `POST` | `/api/auth/refresh`              | Rotate the access and refresh tokens.                           |
| `POST` | `/api/auth/logout`               | Revoke the refresh token and clear both session cookies.        |
| `POST` | `/api/auth/verificar`            | Consume a single-use local email-verification token.            |
| `POST` | `/api/auth/reenviar`             | Issue a replacement token without disclosing account presence.  |
| `POST` | `/api/auth/recuperar`            | Send a password reset link without disclosing account presence. |
| `POST` | `/api/auth/restablecer`          | Consume a single-use password reset token.                      |
| `GET`  | `/api/auth/externo`              | Start authentication with the configured identity provider.     |
| `GET`  | `/api/auth/<provider>/callback`  | OAuth middleware callback registered with the provider.         |
| `GET`  | `/api/auth/externo/resultado`    | Complete the server-side provider result.                       |
| `POST` | `/api/auth/externo/intercambiar` | Exchange the short-lived code for a session or registration.    |

Local accounts are created with `EmailVerificado = false`. Verification links expire after 24 hours, store only a SHA-256 token hash and become unusable after confirmation. Resend responses are intentionally identical for existing and unknown accounts. The external identity provider accepts only identities from `Authentication:InstitutionalDomain`, uses middleware correlation/state protection and returns a ten-minute, single-use exchange code instead of placing JWT credentials in a URL. Existing local accounts are linked by their verified institutional email; new identities must complete carnet, career and contact information before the user record is created. The frontend sends credentials only to the same-origin `/api` proxy and retries one request after a successful cookie rotation when an access token expires.

## Users and Notifications

| Method   | Route                              | Purpose                                        |
| -------- | ---------------------------------- | ---------------------------------------------- |
| `GET`    | `/api/usuarios`                    | List users. Administrator only.                |
| `GET`    | `/api/usuarios/perfil`             | Get the authenticated user's profile.          |
| `PUT`    | `/api/usuarios/perfil`             | Update the authenticated user's profile.       |
| `GET`    | `/api/usuarios/{carnet}`           | Get a user by carnet.                          |
| `PUT`    | `/api/usuarios/{carnet}`           | Update a user.                                 |
| `PATCH`  | `/api/usuarios/{carnet}/bloqueo`   | Block or unblock a user. Administrator only.   |
| `DELETE` | `/api/usuarios/{carnet}`           | Soft-delete a user. Administrator only.        |
| `GET`    | `/api/notificaciones`              | List notifications for the authenticated user. |
| `PATCH`  | `/api/notificaciones/{id}/lectura` | Mark one notification as read.                 |
| `PATCH`  | `/api/notificaciones/lectura`      | Mark all notifications as read.                |

Notification details show `Emisor`: the full name of the administrator who performed the action, or `Sistema` when it was generated automatically. Block and unblock operations notify the affected user.

Both management roles can list, create, update and block borrowers. Laboratory administrators cannot create, promote, edit or block either administrator role. Anonymous registration never grants privileged roles. `administrativo` is a borrower, not an administrator. Only root can delete users.

`POST /api/usuarios` may accept optional identity-card images and a signature during registration. After registration, only `GET /api/usuarios/perfil` and `PUT /api/usuarios/perfil` expose or accept those documents. The byte arrays are encrypted at rest and returned only to their owner. Generic user lists, login responses, refresh responses, and administrative user responses omit them. A saved signature is inserted automatically into future contract drafts; finalized contracts retain their own immutable encrypted copy.

## Equipment Catalog

All CRUD operations for the following resources use `GET /`, `GET /{id}`, `POST /`, `PUT /{id}`, and `DELETE /{id}`. Write operations are administrator-only.

| Resource              | Base route            |
| --------------------- | --------------------- |
| Categories            | `/api/categorias`     |
| Careers               | `/api/carreras`       |
| Accessories           | `/api/accesorios`     |
| Components            | `/api/componentes`    |
| Maintenance companies | `/api/empresas`       |
| Furniture             | `/api/muebles`        |
| Lockers               | `/api/gaveteros`      |
| Equipment units       | `/api/equipos`        |
| Equipment groups      | `/api/grupos`         |
| Maintenance records   | `/api/mantenimientos` |
| Rooms / environments  | `/api/ambientes`      |
| Acquisition origins   | `/api/procedencias`   |

Additional catalog routes:

| Method | Route                                    | Purpose                                                     |
| ------ | ---------------------------------------- | ----------------------------------------------------------- |
| `GET`  | `/api/equipos?pagina=1&tamanoPagina=500` | List equipment units ordered by id, up to 500 per page.     |
| `GET`  | `/api/equipos?grupoId={id}`              | List equipment units in a group.                            |
| `GET`  | `/api/equipos?gaveteroId={id}`           | List equipment units in a locker.                           |
| `GET`  | `/api/equipos/{id}/prestamos`            | Get equipment loan records. Administrator only.             |
| `GET`  | `/api/gaveteros?muebleId={id}`           | List lockers in a furniture item.                           |
| `GET`  | `/api/grupos?nombre=&categoria=`         | Search equipment groups.                                    |
| `GET`  | `/api/grupos/{id}/componentes?pagina=1`  | Authenticated component inspection, 100 items per page.     |
| `POST` | `/api/grupos/importar`                   | Root-only product metadata preview from a public HTTPS URL. |

`GET /api/usuarios`, `GET /api/prestamos` and `GET /api/equipos` accept `pagina` (from 1) and `tamanoPagina` (1 to 500, default 500). Clients request the next page while the current one is full; loan pages count distinct loans, so a page can contain more rows than loans.

Equipment group payloads expose `TiempoMaximoPrestamoDias` (1 to 365). This group-level value applies to every physical unit in the group and is required for create and update operations. Groups accept an optional `IdCarrera` that must reference an existing career, and read payloads return its `CodigoCarrera`.

Career payloads are `{ "Id": 1, "Nombre": "...", "Codigo": "IMT" }`. `Codigo` is required, has 2 to 10 uppercase letters or digits, and is unique among active careers. `GET /api/carreras` is public so registration can list careers.

`POST /api/grupos/importar` accepts `{ "Url": "https://..." }` and never persists data. It extracts JSON-LD Product or OpenGraph metadata into a preview that the administrator must review and submit through the regular group endpoint. Requests reject credentials, non-HTTPS URLs, nonstandard ports, local/private/reserved addresses and unsafe redirects; DNS is revalidated at connection time, redirects are limited to three, the timeout is eight seconds, and the response is limited to one megabyte of HTML.

Room and origin payloads are `{ "Id": 1, "Nombre": "Sala principal" }`. Equipment writes use nullable `IdAmbiente` and `IdProcedencia`; read DTOs retain `Ubicacion`/`Procedencia` as resolved names. Catalog deletion fails with 409 when equipment references the entry. `CodigoUcb` is optional and unique when provided; serial numbers are never generated. `CostoReferencia` is expressed in the local currency.

## Comments

| Method   | Route                                               | Purpose                                                |
| -------- | --------------------------------------------------- | ------------------------------------------------------ |
| `GET`    | `/api/grupos/{id}/comentarios`                      | List group comments. Supports `orden`.                 |
| `POST`   | `/api/grupos/{id}/comentarios`                      | Add an authenticated comment or reply.                 |
| `POST`   | `/api/grupos/{id}/comentarios/{comentarioId}/likes` | Toggle the authenticated user's like.                  |
| `DELETE` | `/api/grupos/{id}/comentarios/{comentarioId}`       | Delete an own comment or any comment as administrator. |

## Loans, Availability, and Contracts

| Method   | Route                                      | Purpose                                                                     |
| -------- | ------------------------------------------ | --------------------------------------------------------------------------- |
| `GET`    | `/api/prestamos`                           | List all loans for administrators or own loans for regular users.           |
| `GET`    | `/api/prestamos/{id}`                      | Get a loan.                                                                 |
| `POST`   | `/api/prestamos`                           | Create a loan request.                                                      |
| `PATCH`  | `/api/prestamos/{id}/estado`               | Managers change state; owners may only cancel their pending/approved loans. |
| `PATCH`  | `/api/prestamos/{id}/observacion`          | Managers update `{ "Observacion": "..." }`, max 1024 characters; audited.   |
| `PATCH`  | `/api/prestamos/{id}/guardado`             | Owners save or remove a loan template with `{ "Guardado": true }`.          |
| `DELETE` | `/api/prestamos/{id}`                      | Soft-delete a loan.                                                         |
| `GET`    | `/api/prestamos/elegibilidad`              | Get reservation eligibility for the authenticated user.                     |
| `GET`    | `/api/prestamos?carnet=&estado=&guardado=` | Filter loans; non-admin users are restricted to their own carnet.           |
| `POST`   | `/api/contratos`                           | Upload or create a contract for a loan. Multipart form data.                |
| `GET`    | `/api/contratos/{prestamoId}`              | Get a contract by loan id.                                                  |
| `DELETE` | `/api/contratos/{prestamoId}`              | Delete a contract.                                                          |
| `POST`   | `/api/carrito/disponibilidad`              | Calculate availability after validating each group's maximum duration.      |
| `POST`   | `/api/carrito/disponibilidad/calendario`   | Calculate daily availability for the reservation calendar.                  |
| `POST`   | `/api/avisos`                              | Create an availability watch for the authenticated user.                    |

Rejection requires a nonempty `Observacion` (max 1024), stored as `MotivoRechazo`. `AutorizadoPor` records the approving actor and `EntregadoPor` the delivery actor; clients cannot supply these identities when creating loans. Pending loans precede other states; within a priority, teachers precede administrative borrowers, then students, newest request first. Priority never overrides availability.

Visible uses are internal (`Universidad`, or `Clase` for class details) and external (`Casa`). Internal start/end must fall on the same date in the configured region time zone (`Region:TimeZoneId`) and within the configured opening hours. External use respects the equipment group's maximum duration.

Contract retrieval uses the **loan ID**, not the contract ID, and is restricted to its owner or either management role. New contract HTML includes `img[data-carnet="frente"]`, `img[data-carnet="atras"]` and the user signature; only sanitized inline raster images are retained. The institutional signature is never sent to the browser while drafting: the server replaces institutional identity fields and inserts its protected signature before persisting the final contract. The client offers HTML download and isolated contract/identity-card printing, also usable as browser PDF export. These documents contain personal data and are not public assets.

## Pickup Location and Inventory Catalogs

`/api/ambientes` accepts optional `CarnetAdministrador`, referencing an enabled `administrador_laboratorio`, and returns `NombreAdministrador` (full name). `/api/procedencias` keeps its name-only catalog. Existing root-only mutation permissions and administrative auditing apply to both catalogs.

Furniture payloads (`/api/muebles`) include nullable `IdAmbiente` and read-only `NombreAmbiente`. The location hierarchy is ambiente → mueble → gavetero → equipo. Loan responses include `UbicacionEquipo`, `NombreMueble`, `NombreGavetero`, `UbicacionMueble` (a reference within the room), and `AdministradorAmbiente` (full name). The furniture environment takes precedence over legacy `Equipo.IdAmbiente`. Missing assignments remain null; clients show an explicit unassigned state. Owners can inspect pickup locations for approved/active loans and existing contracts from every history status.

The root role is displayed as **Administrador general**; its API/authorization value remains `administrador`.

## Weekly and Special Opening Hours

`GET /api/configuracion` remains public; `PUT /api/configuracion` remains root-only. The existing payload adds `Horarios`, an array of `{ DiaSemana, Fecha, Abierto, InicioMinutos, FinMinutos }`. `Fecha` is nullable ISO `YYYY-MM-DD`; `DiaSemana` is 0 (Sunday) through 6. A date exception takes precedence over a weekday rule. Without either, the global hours apply Monday through Saturday. Minimum duration is at least 30 minutes. All reservation enforcement uses the configured region time zone.

The contract responsible is linked to an active user through `CarnetJefeCarrera`. When not assigned, the first available general administrator ordered by carnet is proposed. `NombreJefeCarrera` is derived from that user's full name, never trusted from the client. Changing the responsible requires their signature. Public configuration uses a dedicated response DTO without the responsible's name, identifier, or signature; only root can read or change them. The signature is protected at rest with the persistent Data Protection key ring. Configuration responses use `Cache-Control: no-store`.

## Security Boundaries

Module `Api` layers accept purpose-specific request DTOs and return DTOs rather than persistence entities. Authentication requests contain only email and password. JWT claims contain only the subject identifier, role, token identifier, and issuance metadata; names and email addresses are excluded. The default user mapper omits password hashes, profile images, identity-card images, and signatures; only the authenticated profile flow explicitly decrypts and returns that user's documents. Login, refresh, administrative lists, cache entries, and generic user reads do not contain those documents.

Application services enforce ownership and role rules before calling persistence. Each module's `Domain` owns its entities, its `Infrastructure` owns EF Core persistence, and `Shared` provides cache, protected storage, and external integrations. `Domain` namespaces have no dependency on `Application`, `Infrastructure`, or `Api`. Stored contract HTML is allowlist-sanitized by the server and rendered through Angular's sanitizer without a trust bypass. Unhandled exceptions return generic messages; the server log keeps the exception with its stack trace, linked to the response by its trace identifier, while expected `4xx` exceptions log only their type and trace identifier. CI verifies these dependency and DTO boundaries and rejects a database schema containing dumped table data.

`GET /api/configuracion/responsables?buscar=nombre` is root-only. It returns up to 30 active, non-blocked users as `{ Carnet, Nombre }`, ordered by name. Search accepts up to 100 characters and matches name parts case-insensitively. Refine the query for additional results. The schema stores `configuraciones_sistema.carnet_jefe_carrera` as a nullable foreign key to `usuarios.carnet`.

The global limit is 180 requests/minute per authenticated identity or anonymous IP; authentication/registration additionally use 10/minute per IP. Limits are process-local and reject immediately without queueing. Multi-replica deployments need a shared gateway limit.

## Audit and Health

| Method | Route            | Purpose                                                                                                                                                                                                                                           |
| ------ | ---------------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| `GET`  | `/api/auditoria` | Query audit entries. Administrator only. Supports `buscar`, `entidad`, `actor` (name or carnet), `accion`, `desde`, and `hasta`; change details include previous and new values while credentials and stored identity documents remain protected. |
| `GET`  | `/api/health`    | Health check for the API and database.                                                                                                                                                                                                            |

## Business Rules

| Area               | Rule                                                                                                                                               |
| ------------------ | -------------------------------------------------------------------------------------------------------------------------------------------------- |
| Users              | `Carnet` and `Email` are required and unique. `Telefono` is unique when provided.                                                                  |
| Passwords          | Minimum 8 characters, at least one uppercase letter, one number, and one special character.                                                        |
| Equipment          | `CodigoImt` is assigned when the unit is created and cannot be changed later.                                                                      |
| Loans              | Users, equipment groups, start date, and return date are required.                                                                                 |
| Availability       | Only loans in `aprobado`, `activo` or `atrasado` state block capacity.                                                                             |
| Approval           | Availability is revalidated before a pending loan can be approved.                                                                                 |
| Blocking           | A blocked user cannot create a loan because the reservation validation reads the current PostgreSQL state.                                         |
| Audit              | Administrative and loan workflow mutations record actor, action, entity, timestamp, and relevant detail. Automatic actions use `Sistema` as actor. |
| Automatic blocking | Overdue loans only add or remove their own automatic block; an existing administrative block and its reason are preserved.                         |

```text
pendiente -> aprobado -> activo -> finalizado
    |             |          |
    |             |          +-> atrasado -> finalizado
    |             +-> cancelado
    +-> rechazado
```
