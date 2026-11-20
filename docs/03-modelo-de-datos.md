# Modelo de datos

Dos tablas en Azure Table Storage. El nivel de una sesión es el `RowKey` del desafío, no una propiedad separada.

## Challenges

| Propiedad | Tipo | Uso |
|-----------|------|-----|
| `PartitionKey` | String | Siempre `challenge`. |
| `RowKey` | String | Del 1 al 5: es el nivel. |
| `Title`, `Story` | String | Texto que ve la jugadora. |
| `Secret` | String | Palabra secreta. Solo existe en Azure. |
| `SystemPrompt` | String | Instrucciones del modelo para ese nivel. |
| `Hints` | String | Array JSON de dos pistas. |

## Sessions

| Propiedad | Tipo | Uso |
|-----------|------|-----|
| `PartitionKey` | String | Siempre `session`. |
| `RowKey` | String | UUID entregado a la jugadora. |
| `CurrentLevel` | Int32 | Empieza en 1. |
| `MessageCount` | Int32 | Empieza en 0. Cuenta todos los mensajes enviados. |
| `IsComplete` | Boolean | Empieza en `false`. |
| `RecentTurns` | String | Array JSON de los últimos turnos; empieza como `[]`. |

Cada turno es un par `{"Role":"user","Text":"..."}` o `{"Role":"assistant","Text":"..."}`. Se conservan como máximo 12 turnos. Se escriben en la tabla con cada mensaje y se vacían al completar un nivel o al reiniciar: ese historial es el contexto que recibe el modelo y conservarlo entre niveles mezclaría secretos ya usados.

## Ciclo de vida

| Acción | Efecto |
|--------|--------|
| Enviar mensaje | Añade un turno de la jugadora y otro de Dudu, incrementa `MessageCount` y guarda la fila. |
| Comprobar palabra fallida | No cambia la sesión. |
| Comprobar palabra correcta | Avanza de nivel, o marca `IsComplete` en el nivel 5, y vacía `RecentTurns`. No incrementa `MessageCount`. |
| Reiniciar | Reescribe la misma fila con nivel 1, contador 0, sin historial y sin completar. No crea otra fila. |

Si dos secretos aparecen en una misma comprobación, esta no cuenta como victoria.

## API

| Método | Ruta | Cuerpo |
|--------|------|--------|
| GET | `/api/health` | — |
| GET | `/api/sessions/{uuid}` | — |
| POST | `/api/sessions/{uuid}/messages` | `{"message":"..."}` |
| POST | `/api/sessions/{uuid}/check` | `{"word":"..."}` |
| POST | `/api/sessions/{uuid}/restart` | — |

`GET /api/sessions/{uuid}` no devuelve secretos mientras la sesión está en curso. Solo una sesión completada incluye las cinco palabras, para la pantalla final. La comprobación y el reinicio reutilizan el ETag de la fila para evitar escrituras perdidas.

Las reglas que deciden si una palabra gana están en [el juego](04-el-juego.md).
