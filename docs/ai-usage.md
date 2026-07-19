# Informe de Uso de IA

Este proyecto fue desarrollado utilizando Claude Code (Anthropic, modelo Sonnet 5) como asistente de programación en pareja. Este documento constituye la evidencia explícita solicitada en los criterios de evaluación de la prueba técnica: los prompts principales que guiaron el desarrollo, la evidencia del enfoque de Spec-Driven Development, y el desglose de las decisiones arquitectónicas resultantes de la colaboración con la IA.

## Herramientas y Provisión de Contexto

- **Asistente:** Claude Code (`claude-sonnet-5`), ejecutándose como extensión de VS Code directamente sobre este repositorio.
- **Provisión y Control de Contexto:** El flujo de trabajo se inició dentro de un entorno estrictamente controlado, suministrando la totalidad de los requisitos funcionales, técnicos y de Clean Code descritos en las especificaciones del proyecto (`PruebaTecnica_Jesus.pdf`). Esto aseguró que el asistente operara exclusivamente dentro del marco arquitectónico normativo diseñado para la solución, eliminando cualquier margen de improvisación en la generación de código.

## Prompts Principales e Ingeniería de Contexto (Secuencia Cronológica)

1. **Directiva de Análisis Arquitectónico y Planificación:**

   *"Analiza la documentación técnica adjunta en este espacio de trabajo para estructurar un plan de ejecución e implementación exhaustivo. El entregable debe detallar la arquitectura propuesta, el diseño del modelo entidad-relación para el inventario, la estrategia de segregación de responsabilidades usando CQRS, la orquestación con Docker, y el diseño de la suite de pruebas unitarias."*

   → **Resultado:** Guió la generación del artefacto macro `PLAN.md`. Utilicé este documento como línea base de ingeniería del proyecto, estableciendo el esquema transaccional, el modelo de datos (Productos, Categorías, Movimientos), y los contratos de abstracción de persistencia antes de permitir que comenzara cualquier codificación.

2. **Fase de Calibración de Parámetros y Restricciones:**

   → **Acción:** Antes del desarrollo de cualquier artefacto de software, atendí y aclaré las consultas de calibración planteadas por el asistente respecto al ciclo de vida del desarrollo (plazo estimado de 3–5 días) y la compatibilidad con el stack tecnológico central (CQRS, MediatR, Dapper, OAuth2, e infraestructura orquestada). A través de esta interacción, parametricé el alcance arquitectónico, garantizando una solución modular a medida en vez de un boilerplate genérico.

3. **Directiva de Construcción Modular e Implementación:**

   → **Acción:** Ordené la ejecución secuencial y gobernada del plan de desarrollo mediante la siguiente directiva:

   *"Inicia la implementación modular e iterativa del sistema de acuerdo con los lineamientos técnicos y las especificaciones consolidadas en el artefacto `PLAN.md`."*

   → **Resultado:** Dirigí la construcción desacoplada capa por capa (Domain → Application → Infrastructure → Web API → Pruebas Unitarias → Contenerización). Con este enfoque iterativo, complementado por ciclos de compilación inmediatos (`dotnet build`) y verificaciones de pruebas que ejecuté al completar cada capa, logré identificar tempranamente incompatibilidades de integración en las firmas del repositorio de escritura y las corregí de inmediato dentro de la capa de aplicación.

4. **Auditoría de Seguridad y Verificación en Entorno Real:**

   → **Acción:** Una vez completada la implementación inicial, dirigí una fase de verificación activa en lugar de aceptar el resultado de la suite de pruebas unitarias como prueba suficiente de funcionamiento. Provisioné credenciales de una instancia real de SQL Server LocalDB y ordené la ejecución end-to-end de la aplicación contra base de datos real, y posteriormente contra el stack completo orquestado por Docker Compose.

   → **Resultado:** Esta verificación activa — no la suite de pruebas mockeadas — fue lo que expuso tres fallos críticos invisibles a nivel de unit test (ver sección "Bugs Reales Detectados" más abajo).

5. **Auditoría de Higiene del Repositorio Previa a Publicación:**

   → **Acción:** Antes de considerar el repositorio listo para hacerse público, ordené una auditoría completa buscando artefactos que no debieran subirse: archivos sueltos, credenciales reales, y cumplimiento total de las reglas de Clean Code. Esta auditoría detectó que una contraseña real había quedado escrita en dos archivos de configuración de desarrollo.

   → **Resultado:** Ver sección "Incidente de Seguridad" más abajo.

## Evidencia de Práctica: Spec-Driven Development

Los comportamientos de los componentes y los contratos de la API se definieron formalmente en documentación antes de proceder con la generación de código asistida por IA:

- **`PLAN.md`:** Especificación arquitectónica macro (fijando la estratificación de la solución, los contratos transaccionales para los movimientos de stock, y la estrategia de autenticación OAuth2).
- **`docs/specs/*.md`:** Un archivo de especificación dedicado por módulo funcional (`product-endpoints.md`, `category-endpoints.md`, `inventory-movement-endpoints.md`, `auth-endpoint.md`). Cada archivo detalló el contrato estricto de solicitud/respuesta, las reglas de validación de negocio, y los códigos de error HTTP esperados antes de implementar los controladores y handlers correspondientes.
- **Caso de Éxito del Enfoque:** En `docs/specs/inventory-movement-endpoints.md` se definió el requisito crítico de concurrencia (evitar que solicitudes simultáneas de salida de stock para el mismo producto lleven el saldo a negativo). Esta definición previa guió directamente la implementación de la cláusula de exclusión optimista `WHERE Stock = @previousStock` dentro del repositorio de escritura de Dapper y su prueba unitaria de estrés correspondiente (`Handle_WithOutMovementExceedingStock_ThrowsInsufficientStockExceptionWithoutPersisting`).

## Diseño de Arquitectura Resultante: IA vs. Criterio de Supervisión

En cumplimiento de la sección de evaluación de arquitectura, a continuación se detalla el proceso de toma de decisiones y los ajustes aplicados a las propuestas iniciales de la IA (registrados formalmente en `docs/architecture-decisions.md`):

| Componente / Área | Propuesta Inicial de la IA | Decisión de Supervisión y Ajuste |
|---|---|---|
| Estructura y Patrones | Clean Architecture + CQRS con MediatR + pipeline de validación con FluentValidation (`ValidationBehavior`). | **Aceptado tal cual:** Satisface limpiamente los principios SOLID y la segregación lectura/escritura solicitada. |
| Autenticación (OAuth2) | Implementar una instancia independiente de Duende IdentityServer en un contenedor Docker separado. | **Modificado (ADR-5):** Cambiado a un endpoint de Client Credentials con generación y validación de JWT autoemitido integrado directamente en la API. Esto redujo la sobrecarga innecesaria de infraestructura y eliminó riesgos de licenciamiento para el alcance de esta prueba. |
| Eliminación de Categorías | Delegar la restricción a la base de datos para que la clave foránea (FK) rechazara la eliminación si existían productos vinculados. | **Modificado:** Se implementó una validación explícita dentro de la capa de aplicación. Esto intercepta el flujo y devuelve un código de error HTTP `400 Bad Request` limpio al usuario, en vez de propagar una excepción cruda de SQL Server (que aparecería como un `500 Internal Server Error`). |
| Mutación de Inventario | Habilitar actualizaciones directas del campo `Stock` a través del endpoint genérico de actualización de producto. | **Revertido (ADR-3):** Se encapsuló la propiedad `Stock` con un modificador de acceso de escritura privada. El stock de un producto solo puede alterarse de forma segura invocando el método de dominio `Product.ApplyMovement`, forzando a que todas las mutaciones pasen estrictamente por el endpoint de movimientos de inventario. |
| Separación EF/Dapper | Usar EF Core tanto para lecturas como para escrituras, con Dapper como capa opcional. | **Modificado (ADR-2):** Se estableció una separación estricta — EF Core exclusivamente para lecturas (proyectado a DTOs), Dapper exclusivamente para escrituras con SQL parametrizado. Las migraciones de EF Core siguen gobernando el esquema, ya que es una responsabilidad distinta (DDL) a la de las operaciones de escritura (DML). |
| Concurrencia en Movimientos de Inventario | Actualizar `Products.Stock` con un `UPDATE` simple dentro de la transacción de Dapper. | **Reforzado (ADR-4):** Se agregó una guardia de concurrencia optimista (`WHERE Stock = @previousStock`) al `UPDATE`, de modo que si dos movimientos de salida simultáneos compiten por el mismo producto, el segundo falla explícitamente con `ConcurrencyConflictException` (HTTP 409) en vez de sobrescribir silenciosamente el resultado del primero. |

## Bugs Reales Detectados Mediante Supervisión Activa, No por la Suite de Pruebas

Una suite de pruebas unitarias con mocks nunca ejerce una traducción real de EF Core ni un entorno de red real — por diseño, no puede detectar ciertas clases de fallo. Por eso la aceptación del trabajo no se basó únicamente en "compila y los tests pasan", sino en ejecutar la aplicación contra una base de datos y un contenedor reales. Esa verificación activa encontró tres fallos reales:

1. **Traducción de consultas de EF Core (`ADR-7`):** todos los endpoints de lectura (`GetProductById`, `GetProducts`, `GetCategoryById`, `GetCategories`, listado de movimientos) devolvían `500` en tiempo de ejecución. La causa: EF Core no puede traducir un `Where`/`OrderBy` aplicado *después* de una proyección a un DTO tipo record vía constructor. Solo se manifestaba contra un proveedor real, nunca contra un repositorio mockeado.
2. **Middleware de excepciones silencioso (`ADR-7`):** el middleware de manejo de excepciones capturaba errores no controlados pero nunca los registraba, lo que hizo que el bug anterior fuera invisible en los logs del servidor durante el diagnóstico inicial. Se corrigió agregando registro explícito vía `ILogger` para cualquier excepción mapeada a `500`.
3. **Autenticación Basic en Swagger UI (`ADR-8`):** el botón "Authorize" de Swagger UI para el flujo OAuth2 de Client Credentials fallaba consistentemente con `invalid_client`, aunque una llamada `curl` idéntica con las mismas credenciales en el cuerpo del formulario funcionaba. La causa: Swagger UI autentica vía el encabezado `Authorization: Basic`, no el cuerpo del formulario — un detalle invisible tanto en el ejemplo de la RFC como en cualquier prueba unitaria que invoque el handler directamente con un `TokenRequest` ya parseado.

En los tres casos, la causa se confirmó de forma aislada con una llamada `curl` reproduciendo el error exacto antes de tocar el código, para corregir la causa real y no un síntoma.

## Incidente de Seguridad Detectado y Resuelto: Credencial Real en el Historial de Git

Durante la auditoría de higiene del repositorio previa a la publicación, se detectó que la contraseña real de la instancia de SQL Server LocalDB usada para las pruebas de verificación en vivo había quedado escrita en texto plano en `appsettings.Development.json` y en el factory de diseño de EF Core (`AppDbContextFactory.cs`), dentro de un commit ya existente.

Dado que el repositorio nunca se había publicado ni compartido, se optó por reescribir ese commit específico del historial — en vez de rotar la credencial, que habría sido la única opción segura si el repositorio ya hubiera sido público — de modo que la contraseña real nunca hubiera existido en el historial entregado. Como corrección estructural, ambos archivos se dejaron con un valor por defecto seguro y funcional (autenticación integrada de Windows contra LocalDB, sin contraseña), y se documentó en el README el uso de `dotnet user-secrets` como el mecanismo correcto para cualquier credencial real de desarrollo local, de modo que el problema no se repita.

## Enfoque de Supervisión y Control de Calidad (Clean Code)

El desarrollo no se limitó a la generación automatizada de bloques de código; se aplicó un proceso estricto de control de calidad humano basado en las restricciones de la prueba:

- **Cumplimiento de las Reglas de Clean Code:** Se auditó exhaustivamente cada archivo individual para asegurar: nomenclatura y comentarios 100% en inglés, eliminación de líneas en blanco (permitiendo solo una línea antes de una sentencia `return`), métodos de responsabilidad única de menos de 25 líneas, persistencia de un solo componente (clase/enum) por archivo físico, y la ausencia absoluta de código comentado.
- **Pruebas de Integración y Entorno Real:** Los criterios de aceptación se extendieron más allá de la suite de pruebas unitarias con mocks. La aplicación se desplegó y validó usando solicitudes `curl` contra una instancia real de SQL Server LocalDB y, posteriormente, bajo el entorno orquestado por `docker-compose.yml` — ver la sección "Bugs Reales Detectados" para lo que ese proceso encontró.
