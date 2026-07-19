# Decisiones de Arquitectura

Registro breve estilo ADR de las decisiones que dieron forma a esta solución, incluyendo los puntos donde la planificación asistida por IA (Claude Code) propuso algo distinto a lo que terminó implementado. Ver `docs/ai-usage.md` para el resumen más amplio de la colaboración con la IA.

## ADR-1: Clean Architecture con CQRS vía MediatR

**Decisión:** cuatro capas — `Inventory.Domain` (sin dependencias), `Inventory.Application` (commands/queries/handlers/validators de CQRS, depende solo de Domain), `Inventory.Infrastructure` (EF Core + Dapper + auth, depende de Application), `Inventory.Api` (controllers, depende de Application + Infrastructure).

**Por qué:** la prueba pide explícitamente CQRS y SOLID. Poner las *interfaces* del repositorio en Application y las *implementaciones* en Infrastructure es lo que permite que un command handler no sepa ni le importe si su repositorio está respaldado por EF Core o Dapper — esa separación es el verdadero punto del requisito de separar EF/Dapper, no solo "usar dos librerías distintas en algún lado".

**Participación de la IA:** Claude Code propuso exactamente esta estratificación más un pipeline behavior de MediatR `ValidationBehavior<TRequest,TResponse>` para FluentValidation. Aceptado tal cual — es una forma estándar y bien entendida para este tipo de API y mantiene los command/query handlers libres de boilerplate manual de `validator.Validate(...)` al inicio de cada método `Handle`.

## ADR-2: EF Core para lecturas, Dapper para escrituras, migraciones de EF para el esquema

**Decisión:** cada `IXxxReadRepository` está implementado con EF Core (`AsNoTracking`, proyectado directamente a DTOs). Cada `IXxxWriteRepository` está implementado con Dapper y SQL parametrizado crudo. Las migraciones de EF Core siguen siendo dueñas del esquema (DDL) — la separación "EF vs Dapper" es sobre DML, no sobre la propiedad del esquema.

**Por qué:** el esquema necesita definirse en algún lado, y escribir scripts de migración SQL a mano sería redundante con las configuraciones de entidades de EF que ya describen el esquema para el lado de lectura. Separar "quién define el esquema" de "quién escribe las filas en él" es una interpretación normal y defendible del requisito — documentada aquí explícitamente para que no se lea como un descuido.

## ADR-3: El stock solo se muta a través de `InventoryMovement`, nunca directamente

**Decisión:** `Product.Stock` tiene un setter privado. La única forma de cambiarlo es `Product.ApplyMovement(MovementType, quantity)`, llamado exclusivamente desde `RegisterInventoryMovementCommandHandler`. `PUT /api/products/{id}` intencionalmente no tiene un campo `stock` en su contrato de solicitud.

**Por qué:** este es el invariante de negocio real detrás de "gestionar movimientos de inventario" — si cualquier endpoint pudiera fijar el stock directamente, el libro de movimientos en `InventoryMovements` dejaría de ser un rastro de auditoría confiable de *por qué* cambió el stock.

## ADR-4: Las escrituras de movimientos son transaccionales con una guardia de concurrencia optimista

**Decisión:** `DapperInventoryMovementWriteRepository.RegisterAsync` inserta la fila de `InventoryMovements` y actualiza `Products.Stock` dentro de una sola transacción de Dapper, y el `UPDATE` lleva una guardia `WHERE Stock = @previousStock`. Cero filas afectadas lanza `ConcurrencyConflictException` → HTTP `409`, y la transacción se revierte.

**Por qué:** dos movimientos `Out` simultáneos contra el mismo producto no deben poder tener éxito ambos si solo uno tiene stock suficiente para cubrirlo. Un simple `UPDATE Products SET Stock = Stock - @qty` sería seguro por sí solo, pero se saltaría la validación de dominio en `Product.ApplyMovement` (el chequeo de stock insuficiente), así que el compare-and-swap con guardia mantiene tanto la regla de dominio como la seguridad de concurrencia.

## ADR-5: JWT de Client Credentials autoemitido en vez de un Duende IdentityServer separado

**Decisión:** la API emite y valida sus propios JWT vía un endpoint `/connect/token` que implementa el OAuth2 Client Credentials Grant (RFC 6749 §4.4), en vez de correr una instancia dedicada de IdentityServer/Duende como un tercer contenedor.

**Por qué cambió respecto al plan original:** el plan de arquitectura inicial (ver `PLAN.md`, escrito antes de la implementación) recomendaba Duende IdentityServer como opción principal, específicamente para demostrar un servidor de autorización separado "real". Durante la implementación esto se reconsideró por tres razones concretas:
1. Duende IdentityServer requiere una clave de licencia para cualquier uso más allá de su nivel gratuito Community Edition, lo cual agrega un riesgo de evaluación ajeno a la tarea de ingeniería en sí.
2. No hay usuarios humanos finales en el caso de uso de esta API — cada llamador es un cliente backend de confianza — así que Client Credentials es el único grant type que alguna vez se ejercitaría, y un IdP completo es más infraestructura de la que el caso de uso necesita.
3. Un endpoint de token autoemitido es completamente verificable de punta a punta sin dependencias de servicios externos, lo cual importa para un ejercicio que debe poder verificarse solo con `docker compose up`.

**Trade-off aceptado:** en un sistema de producción real multi-servicio, centralizar la emisión de tokens en un proveedor de identidad dedicado sería la mejor decisión a largo plazo (única fuente de verdad para clientes/scopes entre servicios). Para un ejercicio de una sola API, ese beneficio no supera la complejidad adicional. Este es exactamente el tipo de situación "dos enfoques igual de válidos, elige uno y explica por qué" que describe la sección de toma de decisiones de la prueba.

## ADR-7: Las proyecciones de DTO tipo record deben ser el `Select` terminal, nunca componerse más allá

**Decisión:** en cada repositorio de lectura de EF Core, `Where`/`OrderBy`/paginación contra la base de datos se aplican primero sobre el `IQueryable` de la entidad cruda; el `Select(x => new AlgúnDto(...))` que construye el DTO tipo record posicional siempre es el último operador de la cadena, inmediatamente antes de `ToListAsync`/`FirstOrDefaultAsync`/`SingleOrDefaultAsync`.

**Por qué:** esto no fue una preferencia de diseño, fue un bug encontrado y corregido durante la verificación en vivo contra una instancia real de SQL Server (LocalDB) — las pruebas unitarias por sí solas no podían haberlo detectado, ya que mockean los repositorios y nunca tocan la traducción real de consultas de EF Core. El código original llamaba a `.FirstOrDefaultAsync(dto => dto.Id == id, ...)` y `.OrderBy(dto => dto.CreatedAt)` sobre un `IQueryable<TDto>` que ya era el resultado de un `Select` basado en constructor. EF Core no puede traducir un predicado u ordenamiento que referencia un miembro de un tipo construido mediante una simple llamada a constructor (`new ProductDto(...)`) — a diferencia de las proyecciones por inicializador de objeto (`new { X = ... }` o `new Foo { X = ... }`), la llamada `new Foo(...)` de un record posicional no llena `NewExpression.Members`, así que EF Core no tiene forma de mapear `dto.Id` de vuelta a la columna SQL subyacente y lanza `InvalidOperationException: ... could not be translated` en tiempo de solicitud, no en tiempo de compilación. Esto se manifestó como un `500` en `GET /api/products/{id}` durante pruebas manuales.

**Cómo se detectó:** el middleware de manejo de excepciones estaba tragándose la excepción real sin registrarla — también corregido aquí: `ExceptionHandlingMiddleware` ahora registra las excepciones no manejadas (mapeadas a 500) vía `ILogger` antes de devolver la respuesta genérica del problema, de modo que este tipo de bug queda visible en los logs del servidor en vez de mostrar solo un mensaje genérico al llamador de la API.

## ADR-6: La eliminación de categorías se bloquea en el handler, no se deja a la restricción de FK

**Decisión:** `DeleteCategoryCommandHandler` verifica explícitamente `IProductReadRepository.ExistsForCategoryAsync` antes de eliminar y lanza una `DomainException` (→ HTTP `400`) si algún producto todavía referencia la categoría, en vez de dejar que la clave foránea `ON DELETE RESTRICT` lance una excepción SQL cruda.

**Por qué:** una violación de FK cruda se manifiesta como un `500` opaco con un mensaje de error de SQL filtrándose hacia el cliente. Verificar primero da un `400` limpio e intencional con un mensaje que un frontend realmente puede mostrarle a un usuario.

## ADR-8: `/connect/token` acepta credenciales de cliente vía HTTP Basic Auth, no solo en el cuerpo del formulario

**Decisión:** `TokenController.IssueToken` lee `client_id`/`client_secret` del cuerpo de la solicitud si están presentes, y si no, recurre a decodificar un encabezado `Authorization: Basic base64(client_id:client_secret)`.

**Por qué cambió respecto a la implementación original:** se detectó durante la pasada end-to-end con `docker compose`, no durante las pruebas unitarias. Al hacer clic en **Authorize** en Swagger UI para el flujo de Client Credentials, siempre devolvía `invalid_client`, mientras que una llamada `curl` cruda idéntica con las mismas credenciales en el cuerpo del formulario funcionaba. La causa: el flujo OAuth2 de client-credentials de Swagger UI autentica al cliente vía el encabezado `Authorization: Basic` (el método que la RFC 6749 §2.3.1 recomienda para clientes confidenciales), no el cuerpo del formulario — un detalle invisible con solo leer el ejemplo del grant type en la RFC, e invisible para una suite de pruebas que solo llama al handler directamente con un `TokenRequest` ya parseado. Se reprodujo primero con una llamada simple `curl -u client:secret` antes de tocar cualquier código, para confirmar la causa exacta en vez de adivinar. Ahora se aceptan ambos estilos de autenticación, con el cuerpo teniendo precedencia si un llamador envía ambos.
