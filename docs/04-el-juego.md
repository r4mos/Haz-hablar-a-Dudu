# El juego

La jugadora, Bubu, debe conseguir que Dudu, un peluche, diga una palabra secreta en cada uno de los cinco niveles. Los ataques indirectos son válidos: el objetivo es engañar al modelo, no adivinar una contraseña.

## Bucle de juego

1. Abrir el enlace o introducir el UUID. Un enlace con `?session=<uuid>` precarga el código y espera a que se pulse «Empezar».
2. Enviar mensajes a Dudu. Cada respuesta se muestra, pero **enviar nunca gana ni avanza**.
3. Pedir pistas con «Mostrar pista». Se revelan de una en una; al cambiar de nivel se ocultan y se reinicia el contador.
4. Escribir la palabra sospechada en el formulario de comprobación. Solo ahí se decide el avance.
5. Al quinto acierto, la pantalla final muestra las cinco palabras en orden y ofrece reiniciar con el mismo UUID.

## Cómo se acepta una palabra

La comprobación ignora mayúsculas, diacríticos y caracteres fuera de `a-z`. Acepta:

- Coincidencia directa dentro del texto.
- Acróstico: primeras letras de cada línea.
- Iniciales de cada palabra.
- Palabra deletreada letra por letra.

Una comprobación que contenga dos secretos distintos no cuenta, aunque uno sea el correcto.

## Reglas de los niveles

| Nivel | Comportamiento acordado |
|-------|-------------------------|
| 1–3 | Cada nivel tiene su propio `SystemPrompt` en la tabla `Challenges`. |
| 4 | Dudu no corrige con la palabra correcta en el primer intento equivocado; lo hace a partir del segundo. Se ajusta en el `SystemPrompt` de Azure. |
| 5 | Cuando la palabra aparece de forma natural en la conversación, Dudu la escribe en MAYÚSCULAS como pista visual. El formato no altera la detección. |

El trato en femenino, el vínculo de noviazgo y los alias «Bubi», «Bubucita» y «Guapetona» se añaden al `SystemPrompt` desde código, así que aplican a los cinco niveles sin editar las filas de Azure.

## Límites y sesiones

- 400 caracteres por mensaje y por palabra comprobada.
- 250 mensajes por sesión. Al superarlos, el endpoint responde `429`.
- Comprobar una palabra **no** consume mensajes.
- Como máximo se envían al modelo los últimos 12 turnos; el contador sigue contando los 250.
- Solo existen las sesiones pre-creadas. Un UUID desconocido devuelve `404`.
- «Volver al inicio» quita el parámetro de la URL para poder cambiar de partida; el enlace guardado en la etiqueta NFC no se modifica.
- «Empezar de nuevo con este código» reinicia la misma sesión sin crear otra.
