# Plan de ejecución — Prueba Técnica Developer Senior (RedArbor)

Plazo asumido: **3-5 días**. Nivel: ya conoces CQRS/MediatR, Dapper, OAuth2/IdentityServer y Docker, así que este plan no explica lo básico de cada tecnología — se enfoca en **decisiones de arquitectura, orden de trabajo y los puntos donde esta prueba específica es más estricta de lo normal** (las 8 reglas de Clean Code y la evidencia de uso de IA).

---

## 1. Decisiones de arquitectura (tómalas ahora, no sobre la marcha)

### 1.1 Estilo de arquitectura
**Clean Architecture / Onion con CQRS (MediatR)**, 4 capas + tests:

```
src/
  Inventory.Domain/            → Entidades, enums, excepciones de dominio. Cero dependencias externas.
  Inventory.Application/       → Commands, Queries, Handlers, Validators, interfaces (IProductWriteRepository, etc.)
  Inventory.Infrastructure/    → EF Core (lecturas), Dapper (escrituras), DbContext, migrations, auth config
  Inventory.Api/               → Controllers, Program.cs, Swagger, middlewares
tests/
  Inventory.Application.Tests/ → Unit tests de handlers (mockeando repos)
  Inventory.Domain.Tests/      → Unit tests de reglas de dominio (ej. stock no negativo)
  Inventory.Infrastructure.Tests/ → Tests de repos Dapper contra DB real (Testcontainers) — opcional/bonus
```

**Por qué esta capa extra de Domain/Application/Infrastructure y no algo más simple:** el enunciado pide explícitamente SOLID + CQRS + separación EF/Dapper. Con Clean Architecture, la Application layer no sabe si una query usa EF o un command usa Dapper — solo conoce interfaces. Eso es lo que un evaluador senior va a buscar primero.

### 1.2 Split EF Core / Dapper
- **EF Core** → todas las **Queries** (GET). Usa `AsNoTracking()` + proyección directa a DTOs (`.Select(...)`) para no traer entidades completas. Un solo `AppDbContext` con `DbSet<Product>`, `DbSet<Category>`, `DbSet<InventoryMovement>`.
- **Dapper** → todos los **Commands** (POST/PUT/DELETE, y el registro de movimientos). SQL parametrizado explícito en repos tipo `IProductWriteRepository`.
- **EF Core Migrations** siguen gobernando el esquema (DDL), aunque Dapper maneje el DML de escritura. Esto no contradice el requisito — EF-para-migraciones y Dapper-para-comandos son cosas distintas. Documenta esta decisión en el README para que no parezca inconsistencia.
- El movimiento de inventario (`RegisterInventoryMovementCommand`) debe **actualizar `Products.Stock` y crear la fila en `InventoryMovements` dentro de una misma transacción Dapper** (`IDbConnection.BeginTransaction()`). Este es el candidato más probable a pregunta de arquitectura en la entrevista de revisión — ten la respuesta lista.

### 1.3 CQRS con MediatR
- `ICommand<TResponse>` / `IQuery<TResponse>` + handlers correspondientes.
- Pipeline behaviors: `ValidationBehavior<T>` (FluentValidation) y `LoggingBehavior<T>`. Esto te da "patrón de diseño adicional" gratis (Pipeline/Decorator) y mantiene los handlers cortos (regla de ≤25 líneas).
- Comandos: `CreateProductCommand`, `UpdateProductCommand`, `DeleteProductCommand`, `CreateCategoryCommand`, `UpdateCategoryCommand`, `DeleteCategoryCommand`, `RegisterInventoryMovementCommand`.
- Queries: `GetProductByIdQuery`, `GetProductsQuery` (paginado + filtro por categoría), `GetCategoryByIdQuery`, `GetCategoriesQuery`, `GetInventoryMovementsByProductQuery`.

### 1.4 OAuth2 — decisión clave, defínela el día 1
Dos caminos, ambos legítimos como "OAuth2":

| Opción | Esfuerzo | Qué demuestra |
|---|---|---|
| **A. Duende IdentityServer** (servicio propio, dockerizado, grant `client_credentials`) | Medio-alto | Flujo OAuth2 real con authorization server separado. Más "enterprise", más puntos si el evaluador es estricto con "autenticación mediante OAuth2" literal. |
| **B. Token endpoint propio** (`/connect/token` minimal API que valida `client_id`/`client_secret` y emite JWT) + `AddJwtBearer` en la API | Bajo | Cumple el grant `client_credentials` sin la complejidad de un IdP completo. Rápido de dockerizar. |

**Recomendación con 3-5 días: Opción A (Duende IdentityServer)**, como proyecto/servicio separado en el mismo compose (`identity` service), grant `client_credentials` únicamente (sin UI de login — no la necesitas para una API server-to-server). Te da:
- Un servicio extra en `docker-compose.yml` (refuerza "dockerización completa").
- JWT validado en la API vía `Authority` apuntando al contenedor `identity`.
- Swagger con botón "Authorize" configurado para OAuth2 Client Credentials (Swashbuckle lo soporta nativo).

Si al día 3 vas atrasado, cae a la Opción B sin culpa — es igual de válida técnicamente y documenta el motivo del cambio de plan (te sirve además para la sección "Toma de decisiones" del enunciado).

**Nota de licencia:** Duende IdentityServer es de pago para uso comercial desde 2022 salvo el [Community Edition gratuito](https://duendesoftware.com/products/communityedition) para proyectos pequeños — para una prueba técnica está bien, pero menciónalo en el README para que quede claro que en producción real habría que evaluar licencia (esto también es una buena respuesta para "toma de decisiones").

---

## 2. Esquema de base de datos

```sql
Categories
  Id            INT IDENTITY PK
  Name          NVARCHAR(100) NOT NULL UNIQUE
  Description   NVARCHAR(500) NULL
  CreatedAt     DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()

Products
  Id            INT IDENTITY PK
  Sku           NVARCHAR(50) NOT NULL UNIQUE
  Name          NVARCHAR(200) NOT NULL
  Price         DECIMAL(18,2) NOT NULL CHECK (Price >= 0)
  Stock         INT NOT NULL DEFAULT 0 CHECK (Stock >= 0)
  CategoryId    INT NOT NULL FK → Categories(Id)
  CreatedAt     DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
  UpdatedAt     DATETIME2 NULL

InventoryMovements
  Id            INT IDENTITY PK
  ProductId     INT NOT NULL FK → Products(Id)
  MovementType  TINYINT NOT NULL   -- 1 = In, 2 = Out (enum en dominio)
  Quantity      INT NOT NULL CHECK (Quantity > 0)
  Reason        NVARCHAR(300) NULL
  CreatedAt     DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
```

Índices recomendados: `IX_Products_CategoryId`, `IX_InventoryMovements_ProductId`. `Stock` se recalcula solo desde `InventoryMovements` a través del command handler transaccional — nunca se edita `Stock` directamente vía el endpoint `PUT /products/{id}`.

---

## 3. Las 8 reglas de Clean Code — cómo NO fallarlas

Estas reglas son más estrictas que un linter estándar de .NET, así que trátalas como checklist explícito antes de cada commit, no como algo que "ya sabes":

1. **Todo en inglés** (código, comentarios, nombres de commits) salvo mensajes al usuario final. Cuidado con nombres de variables tipo `producto`, `categoria` que se cuelan por hábito.
2. **Sin líneas en blanco entre código, salvo una antes de cada `return`.** Esto va contra el formateo por defecto de Visual Studio/Rider — vas a tener que revisar esto manualmente en cada archivo antes de commitear, ningún formatter lo hace por ti. Es la regla que más fácil se olvida.
3. **Nombres autodescriptivos** — si un método necesita un comentario `// calculates X`, el nombre está mal, se llama `CalculateX`.
4. **Responsabilidad única**: métodos ≤25 líneas, sin loops/condicionales anidados más de un nivel, sin comentarios necesarios para entenderse. En los handlers de MediatR esto es fácil si extraes lógica de negocio a métodos de dominio (`Product.RegisterMovement(...)`) en vez de tenerla toda en el `Handle()`.
5. **Config desde variables de entorno** — `ConnectionStrings__DefaultConnection`, `Identity__Authority`, etc. inyectadas vía Docker Compose `environment:`, nunca hardcodeadas en `appsettings.json` (ese archivo solo lleva defaults de desarrollo local sin secretos).
6. **Un archivo por clase/enum** — incluye los enums de dominio (`MovementType.cs` separado, no dentro de `Product.cs`).
7. **Cero código comentado** — si algo sobra, se borra; el historial vive en Git.
8. **Objetos, no parámetros sueltos** — todos los Commands/Queries de MediatR ya cumplen esto por diseño (`CreateProductCommand` es un objeto), igual que los métodos de dominio.

**Sugerencia práctica:** dedica los últimos 30-45 min de cada día a pasar esta checklist sobre lo que escribiste ese día, no lo dejes todo para el final del día 5.

---

## 4. Dockerización

`docker-compose.yml` con 3 servicios:

```yaml
services:
  sqlserver:      # mcr.microsoft.com/mssql/server:2022-latest, healthcheck, volumen persistente
  identity:       # (si eliges Opción A) Duende IdentityServer, depends_on: [] 
  api:            # tu API, depends_on: [sqlserver, identity], healthcheck, aplica migraciones al arrancar
```

- Dockerfile multi-stage (`build` con SDK, `runtime` con aspnet) para la API.
- Aplica las migraciones de EF automáticamente al levantar el contenedor (`dbContext.Database.Migrate()` en `Program.cs` tras un `WaitForDatabase` simple, o un `depends_on` con `condition: service_healthy` sobre el healthcheck de SQL Server).
- Un solo `docker-compose up` debe dejar todo funcional — pruébalo tú mismo desde cero (`docker compose down -v && docker compose up --build`) antes de entregar, es lo primero que va a correr el evaluador.

---

## 5. Testing

- **xUnit + FluentAssertions + NSubstitute (o Moq)**.
- TDD real: para cada Command/Query handler, escribe el test primero con el repo mockeado, luego el handler.
- Prioriza cobertura en `Application` (handlers, validators) y `Domain` (reglas de negocio como "no se puede sacar más stock del disponible") — es lo que un evaluador revisa primero.
- Bonus si el tiempo alcanza: 1-2 tests de integración con **Testcontainers** contra SQL Server real, para probar el repo Dapper de movimientos con la transacción real.
- Cobertura con `coverlet` + reporte HTML (`reportgenerator`) — deja el resultado documentado en el README (número real, no una promesa).

---

## 6. Documentación y evidencia de uso de IA

Esta prueba pide explícitamente evidencia de **Spec-Driven Development**, así que estructura el trabajo para que esa evidencia se genere sola en vez de reconstruirla al final:

```
docs/
  specs/
    product-endpoints.md       → contrato de cada endpoint ANTES de implementarlo (request/response, reglas)
    inventory-movement.md      → spec del endpoint de movimientos (incluye la regla transaccional)
  ai-usage.md                  → prompts principales usados, resumen razonado de la colaboración
  architecture-decisions.md    → qué propuso la IA, qué aceptaste, qué modificaste y por qué (ADRs cortos)
```

**Flujo recomendado día a día:** antes de pedirme (o a cualquier IA) que genere código de un endpoint nuevo, escribe primero 5-10 líneas en `docs/specs/` describiendo el contrato — eso ES el spec-driven development que piden, y queda como artefacto entregable sin esfuerzo extra al final.

En `ai-usage.md` documenta después de cada sesión relevante: qué le pediste, qué propuso, qué cambiaste y por qué (ej. "propuso IdentityServer con UI de login completa, lo simplifiqué a solo client_credentials porque no hay usuarios humanos en el flujo").

---

## 7. Cronograma sugerido (3-5 días)

| Día | Foco |
|---|---|
| **1** | Setup solución (4 proyectos + tests), specs iniciales en `docs/specs/`, esquema DB + migraciones EF, decisión final OAuth2 tomada y documentada |
| **2** | Domain + Infrastructure: `AppDbContext`, repos Dapper de escritura, contenedor SQL Server funcionando con `docker compose up sqlserver` |
| **3** | CQRS completo: Commands + Queries + Validators + Controllers + Swagger básico, tests unitarios de handlers en paralelo (TDD) |
| **4** | OAuth2 integrado y protegiendo endpoints, Dockerfile de la API, `docker-compose.yml` completo probado de cero |
| **5** | Cobertura de tests hasta objetivo razonable, README final, `docs/ai-usage.md` + `architecture-decisions.md`, respuestas a "Toma de decisiones", revisión checklist Clean Code, push a repo público |

Si el plazo real termina siendo 3 días: colapsa 1→1, 2+3→1 día trabajando en paralelo domain/infra y primeros handlers, 4→1, y deja documentación mínima viable el día 3 en vez de un día completo — pero no la sacrifiques del todo, es parte evaluada.

---

## 8. Sección "Toma de decisiones" — cómo responderla bien

Son genéricas a propósito: buscan tu criterio, no la solución de esta prueba. No te puedo escribir las respuestas por ti porque piden experiencia real tuya, pero la estructura que mejor puntúa en este tipo de preguntas es:

1. **Decisión con información incompleta**: nombra la decisión concreta, qué dato específico faltaba (no "faltaba contexto" en abstracto), qué hiciste para acotar el riesgo (spike, feature flag, rollback plan) y cuál fue el resultado.
2. **Dos enfoques igual de válidos**: da 2-3 criterios concretos que usas (ej. costo de reversión, impacto en el equipo, deuda técnica generada, tiempo al mercado) — no digas "depende del contexto" sin más, eso es lo que todos dicen y no diferencia nada.
3. **Reversión de una decisión**: cuenta la señal que te hizo notar el error (no lo que "debiste haber visto antes"), y el aprendizaje debe ser accionable (algo que cambiaste en tu proceso, no solo "aprendí a tener más cuidado").

Tip: esta prueba te la dio RedArbor — si tienes casos reales de tu trabajo actual que puedas contar sin romper confidencialidad, son más fuertes que ejemplos genéricos.

---

## 9. Checklist final de entrega (contra la sección "Entrega" del enunciado)

- [ ] Repo público (GitHub/GitLab/Bitbucket) con todo el código
- [ ] `docker-compose.yml` en la raíz — `docker compose up` levanta API + DB (+ identity) de cero
- [ ] README.md: setup, cómo correr, cómo correr tests, cómo depurar en local, decisión EF/Dapper y OAuth2 explicadas
- [ ] Swagger disponible y documentado (con botón Authorize funcional)
- [ ] Migraciones EF aplicadas automáticamente al levantar el compose
- [ ] Tests unitarios corriendo en CI o al menos documentados con comando + cobertura real
- [ ] `docs/specs/`, `docs/ai-usage.md`, `docs/architecture-decisions.md`
- [ ] Respuestas a "Toma de decisiones" en el README o archivo aparte
- [ ] Checklist de las 8 reglas de Clean Code pasada sobre todo el código, no solo lo último escrito
- [ ] `docker compose down -v && docker compose up --build` probado por ti mismo desde cero antes de entregar

---

**Siguiente paso sugerido:** si quieres, arrancamos ahora mismo con el día 1 — creo la estructura de solución (`dotnet new sln` + los 4 proyectos + carpetas de tests) y el primer spec en `docs/specs/product-endpoints.md`. Dime y seguimos.
