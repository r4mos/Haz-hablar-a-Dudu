# Docker Sandbox

Entorno Linux aislado donde se compila y verifica este proyecto sin instalar el SDK de .NET en la máquina anfitriona. El workspace se monta desde el host; en modo directo los cambios de archivos aparecen de inmediato.

## Puesta en marcha

1. Crear el sandbox desde el host con la CLI `sbx`. La sintaxis exacta depende de la versión instalada: `sbx --help` en el host la muestra.
2. Identificar el sandbox con el nombre que devuelve `sbx` o con la variable `SANDBOX_NAME` desde dentro del contenedor.
3. Compilar y ejecutar las pruebas con `dotnet build HazHablarADudu.slnx` y `dotnet test HazHablarADudu.Tests/HazHablarADudu.Tests.csproj`.
4. Recoger el ZIP desde `HazHablarADudu.Web/bin/Release/net10.0/publish` para el despliegue.

## Detalles

| Tema | Cómo funciona |
|------|---------------|
| Red | El tráfico saliente pasa por un proxy con política. Una respuesta `403` indica si hace falta aprobación, quitar una regla local o contactar con la política de la organización. |
| Puertos | Un servicio del sandbox no es visible desde el host hasta publicarlo: `sbx ports <sandbox> --publish [IP_HOST:]PUERTO_HOST:PUERTO_SANDBOX/tcp`. El servicio debe escuchar en `0.0.0.0`. |
| Acceso al host | `host.docker.internal` alcanza servicios en `localhost` del host. Dentro del sandbox, `localhost` es el propio contenedor. |
| Credenciales | El proxy inyecta credenciales de GitHub en las operaciones HTTPS. No hace falta iniciar sesión con `gh` dentro del sandbox. |
| Persistencia | `/etc/sandbox-persistent.sh` se carga en cada shell. No conviene añadir scripts de completado: rompen la herramienta de shell. |
| Modos | En modo directo el workspace del host está montado. En modo clone es una copia aislada y los commits no se sincronizan solos con el host. |

## Comprobación

- [ ] `dotnet --version` responde dentro del sandbox.
- [ ] La carpeta `publish` contiene `wwwroot` con los cinco GIF.
- [ ] No quedan directorios temporales ni cachés de herramientas dentro del repositorio.

Para el siguiente paso, consultar [infraestructura](02-infraestructura.md).
