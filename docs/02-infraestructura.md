# Infraestructura

Todos los recursos se crean a mano en Azure Portal. El repositorio solo contiene la aplicación: no hay plantillas de infraestructura como código.

## Orden de creación

1. Grupo de recursos.
2. Cuenta de almacenamiento con las tablas `Challenges` y `Sessions`.
3. Recurso de Azure AI Foundry con el modelo desplegado.
4. App Service con identidad administrada asignada por el sistema.
5. Asignaciones de roles, ajustes de la aplicación y presupuesto.

## Comprobación en el portal

| Recurso | Ajuste |
|---------|--------|
| App Service | HTTPS Only activado, ARR affinity desactivado, Authentication desactivado. |
| Identidad administrada | Activada. |
| Cuenta de almacenamiento | Rol *Storage Table Data Contributor* para la identidad del App Service. |
| Foundry | Rol *Cognitive Services User* para la misma identidad. |
| Presupuesto | Límite mensual con alerta al 75 %. |

Esperar de 5 a 15 minutos después de asignar roles: la propagación no es inmediata.

## Datos iniciales

- `Challenges`: cinco filas, con `RowKey` del 1 al 5, que contienen título, secreto, historia, prompt del modelo y pistas. Las palabras secretas existen solo aquí, en Azure.
- `Sessions`: se crean a mano las filas que se vayan a repartir. Este proyecto juega con dos códigos pre-creados. No hay endpoint para crear otros nuevos y un UUID desconocido devuelve `404`.

No pegar secretos ni UUIDs reales en el repositorio ni en esta documentación.

## Configuración

| Ajuste | Valor |
|--------|-------|
| `TABLES_ENDPOINT` | `https://<cuenta>.table.core.windows.net/` |
| `AI_ENDPOINT` | Endpoint de Foundry, incluido `/openai/v1/`. |
| `AI_DEPLOYMENT` | Nombre del modelo desplegado. |

No hay claves ni contraseñas: la autenticación usa `DefaultAzureCredential` con la identidad administrada.

## Publicación y verificación

1. Publicar `HazHablarADudu.Web` en Release. El resultado queda en `HazHablarADudu.Web/bin/Release/net10.0/publish`, carpeta ignorada por Git.
2. Subir ese contenido como ZIP desde VS Code con la extensión de Azure App Service. No hace falta recompilar en el portal.
3. Abrir `/api/health`. La respuesta `{"status":"ok","tables":"ok"}` confirma que la tabla es accesible; un `503` apunta a la identidad o al rol asignado.
4. Abrir el sitio, introducir un UUID pre-creado y enviar un mensaje. El *Log stream* del portal muestra errores de token o permisos en la primera petición.

## Coste

El límite de 250 mensajes por sesión, la ventana de 12 turnos enviada al modelo y la alerta de presupuesto contienen el gasto. Subir de plan tiene un impacto significativo y debe ser una decisión explícita.

La estructura de las tablas está en [modelo de datos](03-modelo-de-datos.md).
