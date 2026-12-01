# Práctica programada 4: Pruebas y seguridad del API

**Curso:** SC-701 Programación Avanzada Web (.NET)  
**Rama:** `practica4`

---

## Parte C: Investigación

### 1. Sal (*salt*) en el hash de contraseñas y PBKDF2 con SHA-256

Una sal (*salt*) es un valor aleatorio y único que se genera para cada contraseña antes de aplicar la función de hash y se almacena junto con el resultado derivado. Su propósito principal es garantizar que dos usuarios con la misma contraseña produzcan hashes completamente distintos, evitando así ataques con tablas arcoíris (*rainbow tables*) precalculadas y dificultando el descifrado masivo simultáneo cuando se filtra una base de datos. En nuestro proyecto (`Abstracciones/Seguridad/HasherPassword.cs`), se utiliza PBKDF2-HMAC-SHA256 con 100 000 iteraciones y una sal aleatoria de 16 bytes. Actualmente, la guía *Password Storage Cheat Sheet* de OWASP recomienda un mínimo de **600 000 iteraciones** para PBKDF2-HMAC-SHA256 (y sugiere priorizar Argon2id si no existe un requisito estricto de cumplimiento FIPS-140). En mi opinión, 100 000 iteraciones es aceptable para fines educativos y pruebas locales rápidas, pero en un entorno de producción resulta insuficiente frente al poder de cálculo actual en GPUs; debería elevarse al menos a 600 000 iteraciones o migrarse a Argon2id.

- **Fuente:** OWASP Cheat Sheet Series — *Password Storage Cheat Sheet*: https://cheatsheetseries.owasp.org/cheatsheets/Password_Storage_Cheat_Sheet.html

### 2. JWT contra sesión con cookie

Los tokens JWT permiten autenticación sin estado (*stateless*): toda la información necesaria para identificar al usuario y sus roles viaja firmada en cada solicitud, lo cual ofrece la ventaja de escalar horizontalmente múltiples instancias del API y atender clientes variados (SPA, móviles, microservicios) sin mantener un almacén central de sesiones. Sin embargo, su principal riesgo es que un token robado sigue siendo válido hasta que expire, ya que revocarlo de forma inmediata rompe la naturaleza *stateless* (requiere listas de revocación), además de ser vulnerable a robo por XSS si se guarda en `localStorage`. Por otro lado, una sesión tradicional con cookie ofrece la ventaja de control total e invalidación instantánea desde el servidor (basta eliminar la sesión al cerrar sesión o detectar un compromiso) y protege el identificador frente a JavaScript mediante el atributo `HttpOnly`. Su riesgo principal es que exige sincronizar estado en el servidor al escalar y expone la aplicación a ataques CSRF si no se configuran correctamente `SameSite` y tokens antifalsificación.

- **Fuentes:**
  - RFC 7519 — *JSON Web Token (JWT)*: https://datatracker.ietf.org/doc/html/rfc7519
  - OWASP Cheat Sheet Series — *Session Management Cheat Sheet*: https://cheatsheetseries.owasp.org/cheatsheets/Session_Management_Cheat_Sheet.html

### 3. ¿Qué es un *claim*? Claims en `GeneradorTokenJwt` y por qué no incluir contraseñas

Un *claim* es una afirmación estructurada (un par clave-valor) contenida en el *payload* de un JWT que declara atributos sobre la identidad del usuario o metadatos del propio token, como su emisor y fecha de expiración. En `API/Seguridad/GeneradorTokenJwt.cs`, además de los claims estándar del descriptor (`iss` emisor, `aud` audiencia y `exp` expiración), nuestro token incluye cuatro claims explícitos en `ClaimsIdentity`: `ClaimTypes.NameIdentifier` (el `Id` del usuario), `ClaimTypes.Name` (su nombre), `ClaimTypes.Email` (su correo) y `ClaimTypes.Role` (su rol, consultado por `[Authorize(Roles = ...)]`). Nunca debe incluirse una contraseña ni su hash dentro de un JWT porque un JWT firmado (JWS) únicamente está codificado en Base64Url para proteger su integridad, **no está cifrado**: cualquier persona que intercepte el token puede decodificar su contenido en segundos. Incluir la clave expondría directamente la cuenta, e incluir el hash permitiría realizar ataques de fuerza bruta fuera de línea sin límite de intentos.

- **Fuentes:**
  - RFC 7519 — *JSON Web Token (JWT), Section 4 (JWT Claims)*: https://datatracker.ietf.org/doc/html/rfc7519#section-4
  - Microsoft Learn — *Claims-based authorization in ASP.NET Core*: https://learn.microsoft.com/en-us/aspnet/core/security/authorization/claims

### 4. Diferencia entre HTTP 401 y HTTP 403 con evidencias del API

El código **401 Unauthorized** indica un problema de **autenticación**: el servidor no sabe quién está realizando la solicitud porque no se envió un token, el token expiró o su firma/credenciales no son válidas. En nuestras evidencias de la Parte B, al ejecutar `PUT /api/clientes/1` sin encabezado `Authorization` (`docs/evidencia/evidencia1-put-sin-token-401.png`), el API devuelve `401 Unauthorized` porque no pudo identificar al usuario. En cambio, el código **403 Forbidden** indica un problema de **autorización**: el servidor sí verificó la identidad del usuario mediante un token válido, pero su rol no cuenta con permisos para ejecutar la acción solicitada. Esto se observa en `docs/evidencia/evidencia2-put-agente-403.png`, donde `agente@soporte.local` envía un token válido con rol `Agente` a `PUT /api/clientes/1` y recibe `403 Forbidden`, mientras que los roles permitidos (`Supervisor` y `Admin`) obtienen `204 No Content`.

- **Fuente:** RFC 9110 — *HTTP Semantics (Sections 15.5.2 y 15.5.4)*: https://datatracker.ietf.org/doc/html/rfc9110#name-401-unauthorized

### 5. Protección de la clave de firma del JWT (`Jwt:Clave`)

La clave simétrica `Jwt:Clave` nunca debe escribirse en `appsettings.json` porque ese archivo forma parte del repositorio Git; si la clave se sube una sola vez (incluso en un repositorio privado o si luego se borra en otro commit), queda expuesta en el historial y cualquiera que la obtenga puede firmar tokens válidos arbitrariamente, suplantando incluso al rol `Admin`. En entornos de desarrollo local en .NET se almacena fuera de la carpeta del proyecto mediante **Secret Manager (User Secrets)** con el comando `dotnet user-secrets set "Jwt:Clave" "..." --project API`, lo cual evita que entre en el control de versiones. En un servidor real o en producción debe almacenarse en un gestor de secretos dedicado como **Azure Key Vault** (o inyectarse de forma segura mediante variables de entorno del proveedor, por ejemplo `Jwt__Clave` en Azure App Service enlazada a Key Vault, con acceso restringido por identidad administrada).

- **Fuente:** Microsoft Learn — *Safe storage of app secrets in development in ASP.NET Core*: https://learn.microsoft.com/en-us/aspnet/core/security/app-secrets

---

## Parte B: Lista de evidencias (`PUT /api/clientes/1`)

Las peticiones quedaron documentadas en `API/API.http` y se ejecutaron contra el API local después de correr la semilla idempotente (`dotnet run --project API -- --seed --yes`), la cual agregó únicamente al usuario faltante `supervisor@soporte.local`.

| # | Petición | Resultado obtenido | Captura |
|---|---|---|---|
| 1 | `PUT /api/clientes/1` sin token | `401 Unauthorized` | ![Evidencia 1 - 401](docs/evidencia/evidencia1-put-sin-token-401.png) |
| 2 | `PUT /api/clientes/1` con token de `Agente` | `403 Forbidden` | ![Evidencia 2 - 403](docs/evidencia/evidencia2-put-agente-403.png) |
| 3 | `PUT /api/clientes/1` con token de `Supervisor` | `204 No Content` | ![Evidencia 3 - 204 Supervisor](docs/evidencia/evidencia3-put-supervisor-204.png) |
| 4 | `PUT /api/clientes/1` con token de `Admin` | `204 No Content` | ![Evidencia 4 - 204 Admin](docs/evidencia/evidencia4-put-admin-204.png) |

---

## Extra: Pruebas de integración con `WebApplicationFactory<Program>`

Se creó el proyecto `Pruebas.Integracion` (agregado a `API.slnx`) con el paquete `Microsoft.AspNetCore.Mvc.Testing` para levantar el pipeline completo del API en memoria y verificar:
1. `POST /api/auth/login` con credenciales incorrectas devuelve `401 Unauthorized` con `Content-Type: application/problem+json` y un cuerpo `ProblemDetails` válido (`Status = 401`, `Title` y `Detail`).
2. `PUT /api/clientes/1` (ruta protegida) sin token devuelve `401 Unauthorized`.

### Qué se investigó y qué problemas se encontraron

- **Visibilidad de `Program` con *top-level statements*:** al referenciar `WebApplicationFactory<Program>` desde otro proyecto, el compilador no veía la clase `Program` porque las instrucciones de nivel superior generan una clase `internal`. Se investigó la documentación oficial de ASP.NET Core sobre pruebas de integración y se resolvió agregando `public partial class Program { }` al final de `API/Program.cs`.
- **Aislamiento total de SQL Server y de secretos locales:** al arrancar el API en memoria, `Program.cs` intenta ejecutar migraciones automáticas (`Base:MigrarAlIniciar = true`), exige `Jwt:Clave` si `Seguridad:Exigir = true`, y `AuthController` termina consultando `UsuarioDA` contra SQL Server. Para cumplir con que las pruebas no dependan de la base de datos real ni de User Secrets, se creó `ApiWebApplicationFactory` sobrescribiendo `ConfigureAppConfiguration` (desactivando `Base:MigrarAlIniciar`, activando `Seguridad:Exigir` y generando una clave efímera aleatoria en memoria con `RandomNumberGenerator.GetBytes(32)`) y `ConfigureTestServices` (reemplazando `IUsuarioDA` por un doble en memoria `UsuarioDAEnMemoria`).

- **Fuente:** Microsoft Learn — *Integration tests in ASP.NET Core*: https://learn.microsoft.com/en-us/aspnet/core/test/integration-tests

---

## Declaración de uso de herramientas de apoyo (Sección 9)

Se utilizó el asistente de inteligencia artificial **Antigravity (Gemini)** como herramienta de apoyo para:
- Analizar la estructura existente del proyecto `SistemaSoporte` y contrastarla con los requisitos de la práctica.
- Estructurar las pruebas unitarias con xUnit y Moq (Parte A), la configuración de `ApiWebApplicationFactory` en memoria (Extra) y la semilla idempotente por correo (Parte B).
- Verificar la compilación, ejecución de pruebas (`dotnet test`) y automatizar la captura de evidencias HTTP contra el API local.

Todo el código generado, las pruebas y las respuestas de investigación fueron revisados y comprendidos en detalle.
