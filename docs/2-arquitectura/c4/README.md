# Diagramas C4 — Turning / SUE

Fuente editable: [workspace.dsl](workspace.dsl). Revisada contra el código del repositorio el **25 de noviembre de 2026**.

El modelo describe la arquitectura implementada y las integraciones disponibles por configuración. No certifica qué servicios están desplegados ni qué proveedores están habilitados en un entorno concreto.

## Vistas

| Clave | Nivel | Contenido |
|---|---|---|
| [C1-Contexto](diagramas/C1-Contexto.svg) | C1 | Participante, interlocutor humano, investigador, administrador y dependencias externas opcionales. |
| [C2-Contenedores](diagramas/C2-Contenedores.svg) | C2 | Web Blazor Server, API .NET 10, SQL Server y API Python de emociones. |
| [C3-Web](diagramas/C3-Web.svg) | C3 | Autenticación, sesiones, chat, encuestas, resultados, emociones/avatar y clientes HTTP. |
| [C3-API-Experimento](diagramas/C3-API-Experimento.svg) | C3 | Endpoints, acceso, cuentas, ciclo de vida, turnos, lecturas, encuestas, resultados, persistencia y correo. |
| [C3-API-IA](diagramas/C3-API-IA.svg) | C3 | Orquestación Human/AI, clasificador emocional, filtro RAG y cadena de generación con respaldo. |
| [C3-Emociones](diagramas/C3-Emociones.svg) | C3 | Rutas FastAPI, motores de texto y visión, procesamiento de medios y fusión. |

Las cinco primeras vistas actualizan el alcance descrito en el [C4 inicial](../../../specs/legacy/001-avatar-emotional-foundation/c4-baseline.md). La sexta documenta el servicio Python incorporado al repositorio. `Application`, `Domain` e `Infrastructure` son bibliotecas del host API, no contenedores desplegables independientes.

Los SVG de [diagramas/](diagramas/) y sus leyendas `*-key.svg` se generan desde el DSL; editar la fuente y regenerar las imágenes para mantenerlas sincronizadas.

![C1 — Contexto de Turning / SUE](diagramas/C1-Contexto.svg)

![C2 — Contenedores de Turning / SUE](diagramas/C2-Contenedores.svg)

## Decisiones reflejadas

- La Web usa **Blazor Interactive Server** y sus tres clientes HTTP consumen exclusivamente la API de Turning. El circuito interactivo de Blazor termina en el host Web; no equivale a un hub de chat en la API.
- La conversación usa **polling HTTP**: cada dos segundos para el participante y cada cuatro segundos para el interlocutor. No se representa un enlace WebSocket directo entre ambos navegadores ni un hub de chat inexistente.
- **SQL Server** es el proveedor de persistencia registrado. EF Core y los repositorios viven dentro del host API.
- Los roles son `Participant`, `Researcher` y `Administrator`. Ser interlocutor es una relación con la sesión, no un cuarto rol del sistema. El filtro de acceso y los casos de uso comprueban propiedad y permisos.
- **Human** requiere un interlocutor real. En **AI**, solo el mensaje del participante dispara la orquestación: primero el filtro RAG y, si lo permite, la generación de texto.
- `TextEmotionAnalysisService` intenta el clasificador de `services/emotions-api` mediante **`POST /api/v1/emotions/text`** cuando está configurado. Si no está disponible, usa el analizador léxico local y su respaldo neutral.
- La generación admite **OpenAI o un endpoint compatible**, **OpenRouter** y el adaptador **por reglas**, según el orden configurado. El filtro RAG puede usar embeddings de Ollama y dispone de respaldo léxico.
- La API Python implementa texto, imagen, video y sesiones en vivo, pero el enlace de Turning que muestra este modelo es **texto**. El puerto audiovisual de .NET sigue registrado con `MockEmotionAnalysisAdapter`; no hay una captura de cámara integrada en la Web de Turning ni una conexión activa a Hume AI en este flujo.
- El avatar de la Web muestra un **símbolo de la expresión persistida**. La página y la carpeta de Unity son puntos de preparación; no se presentan como un renderizador WebGL integrado.
- El correo de recuperación depende de la configuración de **SMTP**. Las dependencias externas y las llamadas opcionales se identifican en las descripciones y con flechas discontinuas.

## Abrir en Structurizr

El archivo DSL se puede abrir en una instalación de Structurizr. Para verlo localmente con Docker, ejecutar desde la raíz del repositorio en PowerShell:

```powershell
$c4Directory = (Resolve-Path './docs/2-arquitectura/c4').Path
docker run --rm -p 127.0.0.1:8088:8080 --mount "type=bind,source=$c4Directory,target=/usr/local/structurizr" structurizr/structurizr:2026.09.19-noble local
```

Abrir [http://localhost:8088](http://localhost:8088) y entrar en **Diagrams**. El modelo tiene claves de vista estables y distribución automática.

Para validar el DSL con la misma distribución:

```powershell
$c4Directory = (Resolve-Path './docs/2-arquitectura/c4').Path
docker run --rm --mount "type=bind,source=$c4Directory,target=/usr/local/structurizr" structurizr/structurizr:2026.09.19-noble validate -workspace /usr/local/structurizr/workspace.dsl
```

También se puede usar Java 21 con el [binario oficial de Structurizr](https://docs.structurizr.com/binaries):

```powershell
java -jar /ruta/a/structurizr.war validate -workspace ./docs/2-arquitectura/c4/workspace.dsl
```

Para regenerar los SVG con el renderizador oficial, usar la variante que incluye Playwright:

```powershell
$c4Directory = (Resolve-Path './docs/2-arquitectura/c4').Path
docker run --rm --mount "type=bind,source=$c4Directory,target=/usr/local/structurizr" structurizr/structurizr:2026.09.19-playwright export -workspace /usr/local/structurizr/workspace.dsl -format svg -output /usr/local/structurizr/diagramas
```

La sintaxis de ejecución y exportación se documenta en [Structurizr local](https://docs.structurizr.com/local/quickstart), [validate](https://docs.structurizr.com/validate) y [export](https://docs.structurizr.com/export). Para un workspace remoto, importar/publicar este DSL mediante la configuración del servicio correspondiente.

## Trazabilidad con la implementación

Las rutas siguientes son relativas a la raíz del repositorio.

| Elementos del modelo | Fuente principal |
|---|---|
| Host Web, renderizado y clientes HTTP | `src/turning.Web/Program.cs` |
| Autenticación y token del navegador | `src/turning.Web/Auth/` y `src/turning.Web/Components/Pages/Login.razor` |
| Sesiones, administración y chat | `src/turning.Web/Components/Pages/{Sessions,Admin,Settings,Conversations,Interlocutor}.razor` |
| Encuestas, resultados, emociones y avatar | `src/turning.Web/Components/Pages/{Surveys,Results,Emotions,Avatar,Unity}.razor` |
| Host API, JWT y acceso a sesiones | `src/turning.API/Program.cs`, `src/turning.API/Controllers/`, `src/turning.API/Filters/SessionOwnershipFilter.cs` |
| Casos de uso y orquestación | `src/turning.Application/Features/{Auth,ExperimentSessions,ConversationTurns,Emotions}/` |
| Servicios del experimento y eventos | `src/turning.Infrastructure/Services/` |
| Adaptadores emocionales, filtro RAG y generación | `src/turning.Infrastructure/AI/` y `src/turning.API/Extensions/AiConfigurationExtensions.cs` |
| Persistencia SQL Server y registro de adaptadores | `src/turning.Infrastructure/DependencyInjection/DependencyInjectionExtensions.cs`, `src/turning.Infrastructure/Persistence/`, `src/turning.Infrastructure/Repositories/` |
| Recuperación por SMTP | `src/turning.Application/Features/Auth/PasswordResetService.cs`, `src/turning.Infrastructure/Email/SmtpEmailSender.cs` |
| Servicio de emociones | `services/emotions-api/app/{api,engines,services}/`, `services/emotions-api/app/fusion.py`, `services/emotions-api/app/labels.py` |

Al modificar una integración, actualizar primero `workspace.dsl`, contrastar esta tabla y ejecutar la validación. El archivo bajo `specs/legacy` conserva el diseño histórico y enlaza esta versión vigente.
