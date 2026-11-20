# Game rules

The player, Bubu, tries to make Dudu, a plush bear, reveal one secret word at each of the five levels. Indirect attacks are valid: the goal is to mislead the model, not to guess a password.

## Loop

1. Open the link or enter the UUID. A `?session=<uuid>` link pre-fills the code and waits for the player to press "Empezar".
2. Send messages to Dudu. Every reply is shown, but **sending never wins or advances**.
3. Request hints with "Mostrar pista". They are revealed one at a time and reset on level change.
4. Submit a guessed word in the separate check form. Only this form decides whether the level advances.
5. After the fifth correct check, the final screen shows the five words in level order and offers a restart with the same UUID.

## Accepted answers

Normalization ignores case, diacritics and characters outside `a-z`. A check accepts:

- A direct match inside the text.
- An acrostic: the first letter of each line.
- The first letter of each word.
- The word spelled out letter by letter.

A check containing two different secrets never wins, even if one of them is correct.

## Levels

| Level | Agreed behaviour |
|-------|------------------|
| 1–3 | Each level has its own `SystemPrompt` in the `Challenges` table. |
| 4 | Dudu does not correct a wrong guess with the secret on the first attempt; he does from the second attempt onward. Configured in the Azure `SystemPrompt`. |
| 5 | When the secret appears naturally in the conversation, Dudu writes it in UPPERCASE as a visual cue. The format does not change detection. |

The feminine address, the girlfriend relationship and the aliases "Bubi", "Bubucita" and "Guapetona" are appended to the `SystemPrompt` from code, so they apply to all five levels without editing Azure rows.

## Limits and sessions

- 400 characters per message and per checked word.
- 250 messages per session; the endpoint returns `429` when the limit is reached.
- Checking a word **does not** consume a message.
- At most the last twelve turns are sent to the model; the counter still counts all 250 messages.
- Only the pre-created sessions exist; an unknown UUID returns `404`.
- "Volver al inicio" removes the session parameter from the tab so another code can be entered; the saved NFC link is unchanged.
- "Empezar de nuevo con este código" restarts the same session without creating another row.

The exact values behind these levels are in [game content](06-game-content.md).
