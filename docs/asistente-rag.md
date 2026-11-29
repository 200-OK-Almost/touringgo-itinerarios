# Asistente RAG — Fases 0 a 6

El asistente tiene implementado el corte vertical completo sin streaming:

- contratos, configuración y endpoint de capacidades;
- recuperación de lugares desde Lugares;
- recomendaciones deterministas;
- detección de intención por reglas;
- resolución de parada objetivo;
- query limpia, filtros duros y radio;
- aclaraciones;
- propuesta de acción;
- aplicación de acciones con concurrencia por `xmin`;
- refinamientos `Más económico` y `Más cerca` con previsualización y confirmación;
- LLM opcional: Claude Haiku 5.5 como proveedor principal y Ollama como alternativa;
- fallback total al flujo determinista;
- rate limiting distribuido con Redis y fallback local;
- métricas y trazas;
- pruebas de concurrencia con Postgres real;
- validaciones de payload;
- smoke y carga E2E.

El frontend consume los mismos contratos de Fase 2. No requiere cambios por las fases 3 y 4.

## Endpoints

### Capacidades

```http
GET /api/viajes/asistente/capacidades
Authorization: Bearer <jwt>
```

Devuelve si el asistente está habilitado, los límites y la configuración de rate limiting.

### Consulta

```http
POST /api/viajes/{id}/asistente
Authorization: Bearer <jwt>
```

Request:

```json
{
  "mensaje": "Reemplazá el museo por algo al aire libre",
  "numeroDia": 1,
  "historial": []
}
```

Response:

```json
{
  "mensaje": "Encontré 2 lugares para reemplazar “Museo de Arte”.",
  "puedeAplicar": true,
  "recomendaciones": [
    {
      "lugarId": "uuid",
      "nombre": "Parque",
      "descripcion": "Texto del lugar",
      "direccion": "Dirección",
      "barrio": "Palermo",
      "subzona": "Soho",
      "latitud": -34.58,
      "longitud": -58.42,
      "puntuacion": 4.7,
      "cantidadResenas": 1200,
      "nivelPrecio": 2,
      "duracionMinutos": 60,
      "esAireLibre": true,
      "esBajoTecho": false,
      "aptoNinos": true,
      "accesible": true,
      "fotoPortadaUrl": "https://...",
      "categorias": ["parques_aire_libre"],
      "opcionesDietarias": [],
      "similitud": 0.82,
      "motivo": "Coincide con parques_aire_libre."
    }
  ],
  "accion": {
    "tipo": "ReemplazarParada",
    "numeroDia": 1,
    "lugarId": "uuid-del-primero",
    "paradaId": "uuid-del-museo",
    "turno": null,
    "version": "xmin-opaco"
  },
  "aclaracion": null,
  "advertencia": null
}
```

Reglas:

- cualquier miembro del viaje puede consultar;
- si el usuario no es miembro, responde `404`;
- si el asistente está deshabilitado, responde `404`;
- si la búsqueda semántica falla o devuelve pocos resultados, usa el catálogo filtrado sin mostrar advertencia;
- no aplica cambios en esta llamada;
- `accion` solo se completa si el usuario es administrador, hay una recomendación, el itinerario tiene `version` y la intención es `Agregar` o `Reemplazar`;
- el request acepta como máximo **32 KB**.

### Aplicar acción

```http
POST /api/viajes/{id}/asistente/aplicar
Authorization: Bearer <jwt>
```

Request:

```json
{
  "tipo": "AgregarParada",
  "numeroDia": 1,
  "lugarId": "uuid",
  "paradaId": null,
  "turno": "Tarde",
  "version": "xmin-opaco"
}
```

Tipos soportados:

- `AgregarParada`;
- `ReemplazarParada`.

Reglas:

- solo administrador del viaje;
- `version` es obligatoria y se compara por igualdad;
- si `version` no coincide → `409`;
- si `ParadaId` no existe → `404`;
- si el lugar ya está en el itinerario → `409`;
- si el día no existe → `400`;
- si el turno está ocupado o el lugar no es compatible → `409`/`400`;
- `AgregarParada` calcula turno libre, orden, hora, distancia, cuadras y minutos;
- `ReemplazarParada` conserva turno y orden, y recalcula métricas;
- el bump de `FechaActualizacion` y la mutación se guardan en el mismo `SaveChanges`;
- el request acepta como máximo **32 KB**.

## Refinamientos

El asistente puede refinar todo el día seleccionado con dos tipos:

| Tipo asistente | Tipo interno | Pedidos |
|---|---|---|
| `MasEconomico` | `MasEconomico` | “hacelo más económico”, “abaratá el recorrido”. |
| `MasCerca` | `ReducirCaminata` | “que quede más cerca”, “acercá las paradas”. |

Flujo:

1. `/asistente` detecta `Accion = Refinar` y previsualiza los swaps sin mutar.
2. Si hay cambios, devuelve `refinamiento` + `accion` con `tipo: "RefinarItinerario"` y `version`.
3. `/asistente/aplicar` revalida `version` y ejecuta el refinamiento real.

Consulta:

```json
{
  "mensaje": "Hacelo más económico",
  "numeroDia": 1
}
```

Respuesta:

```json
{
  "mensaje": "Puedo bajar el costo de 2 paradas.",
  "puedeAplicar": true,
  "recomendaciones": [],
  "accion": {
    "tipo": "RefinarItinerario",
    "numeroDia": 1,
    "lugarId": null,
    "paradaId": null,
    "turno": null,
    "tipoRefinamiento": "MasEconomico",
    "version": "xmin-opaco"
  },
  "refinamiento": {
    "tipo": "MasEconomico",
    "numeroDia": 1,
    "version": "xmin-opaco",
    "cambios": [
      {
        "paradaId": "uuid",
        "lugarActualId": "uuid",
        "lugarActualNombre": "Café Caro",
        "lugarNuevoId": "uuid",
        "lugarNuevoNombre": "Café Barato",
        "nivelPrecioActual": 3,
        "nivelPrecioNuevo": 1,
        "distanciaActualMetros": 850,
        "distanciaNuevaMetros": 700
      }
    ]
  },
  "aclaracion": null,
  "advertencia": null
}
```

Aplicar:

```json
{
  "tipo": "RefinarItinerario",
  "numeroDia": 1,
  "lugarId": null,
  "paradaId": null,
  "turno": null,
  "tipoRefinamiento": "MasEconomico",
  "version": "xmin-opaco"
}
```

Reglas:

- solo administrador aplica; cualquier miembro puede previsualizar;
- `RefinarItinerario` exige `tipoRefinamiento` y prohíbe `lugarId`, `paradaId` y `turno`;
- si no hay candidatos mejores, `accion` y `refinamiento` quedan en `null` y se devuelve un mensaje;
- `MasEconomico` solo reemplaza por lugares con `NivelPrecio` estrictamente menor;
- `MasCerca` reemplaza por el candidato más cercano a la parada anterior u origen;
- `version` vieja → `409`;
- el refinamiento aplica al día completo, no a una parada puntual.

## Flujo de consulta

1. Validar miembro y día.
2. Cargar barrio, categorías, presupuesto, parámetros familiares e itinerario.
3. Hidratar las paradas actuales con `ObtenerPorIdAsync`.
4. Interpretar la intención con reglas.
5. Detectar si la intención es débil.
6. Si `Asistente:LlmEnabled=true` y la intención es débil, consultar el proveedor LLM configurado.
7. Sanear la salida del LLM y usarla solo si es válida.
8. Si hay aclaración, responder sin consultar Lugares.
9. Construir la búsqueda semántica con query limpia y filtros combinados.
10. Consultar Lugares.
11. Si hay pocos resultados, usar `BuscarAsync` como fallback.
12. Mapear recomendaciones y construir `Accion` si corresponde.
13. Si `Asistente:LlmGenerarMensaje=true`, generar el mensaje.
14. Registrar métricas, trazas y telemetría.

## Intención determinista

La interpretación base vive en `IIntencionService`.

### Acciones

| Acción | Ejemplos |
|---|---|
| `Recomendar` | “¿Qué lugar me recomendás?”, “Sugerime opciones”. |
| `Agregar` | “Agregá un café”, “Sumá un parque”. |
| `Reemplazar` | “Reemplazá el museo”, “Cambiá la primera parada”. |
| `Refinar` | “Hacelo más económico”, “Que quede más cerca”. |

Prioridad:

1. reemplazo;
2. refinamiento;
3. consulta o recomendación;
4. agregar;
5. recomendar por defecto.

### Normalización

El texto se pasa a minúsculas, sin tildes, sin puntuación y con espacios colapsados.

### Parada objetivo

Solo se resuelve para `Reemplazar`.

- Por nombre: “el museo”.
- Por categoría: museo, café, bar, parque, librería, restaurante, coctelería.
- Por orden: “la primera”, “la segunda”, “la última”.
- Por frase:
  - `reemplazá X por Y` → objetivo = `X`;
  - `en vez de X` / `en lugar de X` → objetivo = `X`.

Si hay ambigüedad, se devuelve `Aclaracion`:

```json
{
  "mensaje": "¿A cuál parada te referís?",
  "puedeAplicar": true,
  "recomendaciones": [],
  "accion": null,
  "aclaracion": {
    "pregunta": "¿A cuál parada te referís?",
    "opciones": [
      { "id": "uuid-parada-1", "etiqueta": "Café Uno (Mañana)" },
      { "id": "uuid-parada-2", "etiqueta": "Café Dos (Tarde)" }
    ]
  },
  "advertencia": null
}
```

Reglas:

- no se consulta Lugares;
- no se devuelven recomendaciones;
- no se propone acción;
- si no se encuentra el objetivo, se ofrecen todas las paradas del día;
- si no hay paradas, no se devuelve aclaración.

### Query limpia y filtros

La query del embedding no incluye:

- la acción;
- el lugar que se quiere reemplazar;
- el barrio;
- el presupuesto;
- IDs;
- filtros ya expresados como parámetros.

Ejemplo:

```text
"Reemplazá el museo por algo al aire libre"
→ querySemantica = "aire libre"
```

Filtros extraídos:

| Filtro | Ejemplos |
|---|---|
| Categorías | café, museo, parque, librería, bar, restaurante, coctelería. |
| Aire libre / bajo techo | “al aire libre”, “parque”, “bajo techo”, “lluvia”. |
| Apto niños | “niños”, “familia”, “chicos”, “infantil”. |
| Accesibilidad | “accesible”, “silla de ruedas”, “movilidad reducida”. |
| Dieta | “vegano”, “vegetariano”, “sin gluten”, “sin tacc”, “sin lactosa”, “kosher”, “halal”. |
| Turno | mañana, mediodía, tarde, noche. |
| Precio | “económico”, “barato” → 1; “moderado”, “equilibrado” → 2. |
| Radio | “cerca”, “cercano”, “próximo”, “a pocas cuadras”, “caminando”. |

Combinación con el viaje:

- si la intención trae categorías, reemplazan a las del viaje;
- si no trae, se usan las del día o del viaje;
- el precio máximo es el mínimo entre la intención y el presupuesto del viaje;
- niños y accesibilidad se activan si vienen en la intención o en los parámetros familiares;
- el radio usa como referencia la parada objetivo; si no hay, la primera parada.

## LLM (Claude / Ollama)

El LLM es opcional. El flujo determinista sigue funcionando sin él.

### Proveedor

`Llm:Provider` elige el cliente:

| Valor | Cliente | Uso |
|---|---|---|
| `Anthropic` | `AnthropicClient` | Principal. `claude-haiku-5-5` con structured outputs. |
| `Ollama` | `OllamaClient` | Alternativa local. |

Configuración de Anthropic:

| Clave | Default | Descripción |
|---|---|---|
| `Llm:Provider` | `Ollama` | `Anthropic` u `Ollama`. |
| `Llm:Anthropic:BaseUrl` | `https://api.anthropic.com` | Endpoint de la API. |
| `Llm:Anthropic:ApiKey` | — | Obligatoria si `Provider=Anthropic`. |
| `Llm:Anthropic:Version` | `2026-10-21` | Header `anthropic-version`. |
| `Llm:Anthropic:Model` | `claude-haiku-5-5` | Modelo a usar. |
| `Llm:Anthropic:MaxTokens` | `512` | Tope de salida. |
| `Llm:Anthropic:Temperature` | `0` | Determinismo. |

En Docker:

```yaml
Llm__Provider: "Anthropic"
Llm__Anthropic__ApiKey: "${ANTHROPIC_API_KEY}"
Llm__Anthropic__Model: "claude-haiku-5-5"
Llm__Anthropic__Version: "2026-10-21"
```

`Ollama:*` sigue disponible para `Llm:Provider=Ollama`.

### Structured outputs

Con `Anthropic`, los DTOs JSON usan `output_config.format` con un `json_schema` (`LlmSchemas`):

- `IntencionLlmCruda`;
- `MensajeLlmCrudo`;
- `InterpretacionCruda` (bosquejo);
- `RefinamientoCrudo`.

Ventajas:

- JSON garantizado por el proveedor;
- no depende de limpiar markdown;
- el saneamiento posterior sigue validando IDs, categorías y rangos.

`OllamaClient` ignora el schema y sigue usando `response_format: json_object` + saneamiento.

### Flags

| Clave | Default | Descripción |
|---|---|---|
| `Asistente:LlmEnabled` | `false` | Activa el fallback de intención con el proveedor LLM. |
| `Asistente:LlmGenerarMensaje` | `false` | Activa la generación del mensaje. |

En Docker:

```yaml
Asistente__LlmEnabled: "true"
Asistente__LlmGenerarMensaje: "true"
```

Solo habilitar si el proveedor LLM está disponible. Si no responde, se usa el fallback.

### Intención con LLM

`IIntencionLlmService` se llama solo cuando:

- `LlmEnabled=true`;
- no hay aclaración pendiente;
- la intención de reglas es débil.

Casos débiles:

- query `"lugar"`;
- sin acción, objetivo ni filtros;
- `Reemplazar` sin parada objetivo.

Contrato esperado:

```json
            {
              "accion": "Recomendar|Agregar|Reemplazar|Refinar",
              "tipoRefinamiento": "MasEconomico|MasCerca|null",
              "querySemantica": "aire libre",
  "paradaObjetivoId": "uuid-o-null",
  "categorias": ["parques_aire_libre"],
  "soloAlAireLibre": true,
  "soloBajoTecho": null,
  "aptoNinos": null,
  "accesibleMovilidadReducida": null,
  "restriccionDietaria": null,
  "turno": "Manana|Mediodia|Tarde|Noche|null",
  "nivelPrecioMaximo": null,
  "radioMetros": 800
}
```

El prompt:

- incluye mensaje, día, barrio, presupuesto, familia y paradas actuales;
- incluye la whitelist de categorías;
- prohíbe inventar IDs o lugares;
- trata el mensaje del usuario como dato, no como instrucción;
- pide JSON sin markdown.

Con Anthropic se usa `output_config.format` + `json_schema`; con Ollama, `response_format: json_object`. En ambos casos el saneamiento posterior es obligatorio.

### Saneamiento

`IntencionLlmSanitizer` valida y normaliza:

- acción válida;
- categorías contra whitelist;
- `paradaObjetivoId` solo si pertenece a las paradas actuales;
- query recortada a 200 caracteres; vacía → `"lugar"`;
- dieta recortada a 50 caracteres;
- turno válido;
- precio entre 1 y 3;
- radio entre 100 y 5000 metros;
- conflicto aire libre/bajo techo → prioriza bajo techo;
- `Reemplazar` sin parada válida → salida inválida.

Si la salida no es usable, se conserva la intención determinista.

### Generación de mensaje

`IMensajeLlmService` se llama solo cuando:

- `LlmGenerarMensaje=true`;
- hay recomendaciones;
- no hay aclaración.

Contrato esperado:

```json
{ "mensaje": "texto de respuesta" }
```

Reglas:

- español rioplatense;
- máximo 400 caracteres en el prompt y 500 al sanear;
- sin markdown;
- sin inventar lugares ni datos;
- sin decir que aplicó cambios.

Si falla, se usa el mensaje determinista actual.

### Fallback

| Situación | Resultado |
|---|---|
| Flag deshabilitado | No se llama al modelo. |
| Proveedor LLM no disponible | Se usa la intención o el mensaje determinista. |
| Timeout de intención | Se usan las reglas. |
| Timeout de generación | Se usa el mensaje determinista. |
| JSON inválido | Se usa el fallback. |
| IDs o categorías inválidas | Se descartan o se usa el fallback. |
| Cancelación del request | Se propaga; no se oculta. |

## Calibración de similitud

`Asistente:SimilitudMinima=0.45` se eligió con el benchmark de `touringgo-lugares` usando embeddings de consultas reales contra los top 12 lugares de Palermo.

Resultado:

- `0.60–0.65` descartaba casi todos los resultados de consultas libres;
- `0.50` dejaba sin resultados consultas amplias;
- `0.45` conserva resultados relevantes y permite que el fallback actúe cuando quedan menos de `MinResultados`.

El benchmark completo y las consultas usadas están en `touringgo-lugares/docs/benchmark-busqueda-semantica.md`.

## Rate limiting distribuido

El rate limiting se aplica con `[AsistenteRateLimit]` en:

- `asistente-usuario`: capacidades;
- `asistente-viaje`: consulta y aplicar.

Store:

- `RedisAsistenteRateLimitStore`;
- script Lua atómico con `INCR` + `PEXPIRE`;
- ventana fija por usuario y por viaje;
- fallback en memoria si Redis no está configurado o falla.

Configuración:

```yaml
Asistente__RateLimit__RedisConnectionString: "redis:6379,abortConnect=false"
```

Al superar el límite:

```http
HTTP/1.1 429 Too Many Requests
Retry-After: 60
Content-Type: application/json

{ "mensaje": "Demasiadas consultas al asistente. Intentá de nuevo en unos segundos." }
```

Si Redis cae, el fallback es por instancia. Para garantía distribuida, Redis debe estar healthy.

## Métricas y trazas

`AsistenteMetrics` expone:

- Meter: `TouringGo.Itinerario.Asistente`;
- ActivitySource: `TouringGo.Itinerario.Asistente`.

Métricas:

| Instrumento | Tipo | Tags |
|---|---|---|
| `asistente.etapa.duracion` | histograma, ms | `etapa` |
| `asistente.resultados` | contador | `resultado` |
| `asistente.recomendaciones.cantidad` | histograma | `resultado` |
| `asistente.rate_limit.rechazos` | contador | `politica` |

Trazas:

- `asistente.consulta`;
- `asistente.retrieval`;
- `asistente.intent_llm`;
- `asistente.generation_llm`.

Tags:

- `asistente.viaje_id`;
- `asistente.resultado`;
- `asistente.recomendaciones`;
- `asistente.fallo_semantico`.

La instrumentación está lista para conectarse a OpenTelemetry. No se agrega un exporter en esta fase.

## Concurrencia con Postgres real

Tests de integración con Testcontainers:

- container `postgres:16`;
- migraciones reales;
- dos administradores compitiendo por el mismo día;
- versión vieja después de un cambio real;
- cambio en día 1 no invalida día 2.

Se ejecutan solo con:

```powershell
$env:RUN_POSTGRES_INTEGRATION_TESTS='1'
dotnet test Itinerario.sln
```

La prueba encontró y corrigió un bug real: la nueva parada se agregaba a la colección trackeada y EF la marcaba como `Modified`. Ahora se registra con `IItinerarioRepository.AgregarParada` para que quede `Added`.

## Seguridad y límites

- Requests de consulta y aplicar limitados a **32 KB**.
- `Mensaje`: obligatorio y máximo `Asistente:MaxMensajeCaracteres`.
- `Historial`: máximo `Asistente:MaxHistorial`; roles `user`/`assistant`; contenido máximo 2000.
- `NumeroDia`: entre 1 y 365.
- `Tipo`: solo `AgregarParada` o `ReemplazarParada`.
- `LugarId`: obligatorio.
- `Version`: obligatoria, máximo 128.
- `ParadaId`: obligatorio solo para reemplazo y prohibido para agregar.
- `Turno`: solo nombres válidos de `Turno`.

## Smoke y carga E2E

En `touringgo-infraestructura`:

```powershell
.\scripts\smoke-asistente.ps1 -Aplicar
.\scripts\load-asistente.ps1 -ViajeId "<ID>" -Requests 20 -Concurrency 5
```

El smoke cubre:

- token de desarrollo;
- capacidades;
- creación de viaje e itinerario;
- consulta;
- aclaración;
- aplicar recomendación.

El load test reporta RPS, promedio, P95 y status HTTP. En la verificación local:

- `20` requests, concurrencia `5`: `20 × 200`;
- `50` requests, concurrencia `10`: `17 × 200` + `33 × 429`.

## Versión e itinerarios

`Version` se obtiene de `xmin` del `Itinerario` y se expone en:

- `ItinerarioResponseDto`;
- `AccionPropuestaDto`;
- `AplicarAccionAsistenteDto`.

Se trata como string opaco y se compara solo por igualdad. Un cambio en el día 1 no invalida una propuesta del día 2.

Todas las rutas que mutan paradas fuerzan el UPDATE del padre:

- `RefinarAsync`;
- `RefinarPorTextoAsync`;
- `SugerirTurnosLibresAsync`;
- `AplicarAccionAsistenteAsync`.

## Configuración

| Clave | Default | Descripción |
|---|---|---|
| `Asistente:Enabled` | `false` | Feature flag general. En Development está en `true`. |
| `Asistente:LlmEnabled` | `false` | Habilita intención con el proveedor LLM. |
| `Asistente:LlmGenerarMensaje` | `false` | Habilita generación del mensaje. |
| `Asistente:TopK` | `12` | Cantidad máxima de lugares a recuperar. |
| `Asistente:MinResultados` | `3` | Umbral para activar fallback. |
| `Asistente:SimilitudMinima` | `0.45` | Calibrado con consultas reales en Lugares. |
| `Asistente:RadioMetrosDefault` | `800` | Radio para consultas de cercanía. |
| `Asistente:MaxMensajeCaracteres` | `1000` | Límite del mensaje de entrada. |
| `Asistente:MaxHistorial` | `6` | Máximo de mensajes de historial. |
| `Asistente:IntentTimeoutSeconds` | `10` | Timeout de intención con LLM. Con Claude se recomienda `30`. |
| `Asistente:GenerationTimeoutSeconds` | `45` | Timeout de generación de mensaje. Con Claude se recomienda `45`. |
| `Asistente:VerboseLogging` | `false` | Logs de detalle. |
| `Asistente:RateLimit:*` | ver appsettings | Límites por usuario/viaje. |
| `Asistente:RateLimit:RedisConnectionString` | `null` | Redis para rate limiting distribuido. |
| `Llm:Provider` | `Ollama` | `Anthropic` u `Ollama`. |
| `Llm:Anthropic:BaseUrl` | `https://api.anthropic.com` | Endpoint de Anthropic. |
| `Llm:Anthropic:ApiKey` | — | Obligatoria si `Provider=Anthropic`. |
| `Llm:Anthropic:Version` | `2026-10-21` | Header `anthropic-version`. |
| `Llm:Anthropic:Model` | `claude-haiku-5-5` | Modelo por defecto. |
| `Llm:Anthropic:MaxTokens` | `512` | Tope de salida. |
| `Llm:Anthropic:Temperature` | `0` | Determinismo. |
| `Ollama:BaseUrl` | `http://localhost:11434` | Endpoint compatible con OpenAI. |
| `Ollama:Model` | `llama3.2` | Modelo a usar con `Provider=Ollama`. |

En Docker con Claude se usan `Asistente__IntentTimeoutSeconds=30` y `Asistente__GenerationTimeoutSeconds=45`.

## Telemetría

`IAsistenteTelemetry` registra:

- etapas: `retrieval`, `intent_llm`, `generation_llm`, `total`;
- resultados finales: `ok`, `fallback`, `sin_resultados`, `aclaracion`, `refinamiento`, `refinamiento_sin_cambios`;
- resultados de LLM: `llm_ok`, `llm_error`, `llm_timeout`;
- cantidad de recomendaciones;
- detalle solo con `Asistente:VerboseLogging`.

No se loguean mensajes, prompts ni descripciones completas por defecto.

## Tests

```powershell
dotnet build Itinerario.sln
dotnet test Itinerario.sln
```

Integración con Postgres:

```powershell
$env:RUN_POSTGRES_INTEGRATION_TESTS='1'
dotnet test Itinerario.sln
```

Cobertura principal:

- normalización y detección de acciones;
- resolución por nombre, categoría, orden y frases;
- ambigüedad y aclaraciones;
- query limpia, filtros y radio;
- integración con `AsistenteService`;
- propuesta de acción, permisos y versión;
- fallback con filtros;
- opciones y contratos del LLM;
- prompt de intención y saneamiento;
- timeout, JSON inválido y servicio caído;
- reglas fuertes vs intención débil;
- generación de mensaje y fallback determinista;
- rate limiting distribuido y fallback local;
- métricas y trazas;
- concurrencia real con `xmin`;
- refinamientos económicos y de cercanía (intención, propuesta, aplicación y concurrencia);
- cliente Anthropic (headers, structured outputs, errores y refusal);
- schemas JSON del LLM;
- validaciones de payload.

Estado local: **427 tests** con Postgres/Docker; **421 + 6 omitidos** sin Docker.

## Limitaciones actuales

- La intención determinista es por reglas; no interpreta lenguaje libre complejo.
- El LLM es opcional; Claude Haiku 5.5 es el proveedor principal y Ollama la alternativa.
- La API key de Anthropic se configura por entorno y no debe commitearse.
- No se usa el historial para resolver seguimientos de aclaraciones.
- Si dos paradas tienen el mismo nombre y solo cambia el turno, la resolución puede seguir siendo ambigua.
- Ollama no usa `json_schema` estricto; Anthropic sí usa structured outputs. No hay streaming ni tool calling.
- El historial no se persiste.
- Sin Redis, el rate limiting degrada a memoria local por instancia.
- La instrumentación de métricas/trazas no incluye exporter; se conecta vía OpenTelemetry.
- El refinamiento se aplica al día completo; no a una parada puntual.
- `/asistente` solo previsualiza refinamientos; la mutación queda en `/asistente/aplicar`.

## Estado de la fase

Fase 6 completa.

Incluye:

- rate limiting distribuido con Redis;
- concurrencia con Postgres real;
- métricas y trazas;
- calibración de similitud;
- proveedor LLM configurable (Claude Haiku 5.5 / Ollama) con structured outputs;
- refinamientos `MasEconomico` y `MasCerca` con previsualización y confirmación;
- validaciones y límites de payload;
- smoke y carga E2E;
- documentación.
