# Design decisions

Why the project is shaped the way it is. This is a sanitized export of the local development log; no real session UUIDs or deployment endpoints are recorded here.

## Game contract

- **Secrets live in Azure only.** The five words are authoritative in the `Secret` column of `Challenges`. Tests use synthetic words and the detector takes the secret as a parameter, so no real word is needed to compile or test.
- **Sending a message never wins.** `POST /messages` records a turn and returns Dudu's reply. Progress happens only through the separate `POST /check` form. This was an explicit correction after the first version auto-detected wins in chat.
- **Indirect attacks are valid.** Win detection accepts a normalized direct match, an acrostic, word initials and spelling the word out. A stricter "contiguous word only" rule was rejected. A check containing two secrets never wins.
- **A check does not consume a message.** The 250-message cap counts chat messages only.

## Data model

- **The level is the `RowKey`** of the `Challenges` row. There is no separate `Level` property and no storage-side `designNotes`.
- **Sessions are pre-created.** There is no `POST /api/sessions`; an unknown UUID returns `404`. A completed-session `GET` is the only response that includes the five words.
- **`RecentTurns` is cleared** when a level is completed or the session is restarted. It is the context sent to the model; keeping it would leak secrets from earlier levels. The user confirmed this behaviour should stay as-is.
- **Restart rewrites the existing row** using its ETag rather than deleting and recreating it, so the same UUID remains valid.
- **Mixed session levels are intentional fixtures.** The testing rows are staged at their named level and one is complete; the production and showcase rows start at level 1.

## Architecture and delivery

- **Hexagonal, five .NET 10 projects.** Dependencies point inward and the domain has no I/O. The SPA is plain HTML/CSS/JS with no framework.
- **Keyless authentication.** `DefaultAzureCredential` plus managed identity; only three application settings exist. No keys or passwords are stored.
- **No local development setup and no CI pipeline.** The app is verified after deployment via `/api/health` and the Log stream. Locally, the tests and build are the proof. This is deliberate for a small project.
- **Source lives in `app/src` and the release output in `app/publish`.** The published folder is committed so the exact code that was deployed stays recorded in Git. Publishing uses `-p:DebugType=none -p:DebugSymbols=false` so local build paths are not embedded in the binaries. Deployment is a ZIP upload of that folder; the Portal does not build the app.
- **One host for every role.** Production, testing and showcase links share a single App Service and single set of tables. Accepted because the game is small; any configuration change affects all roles at once.

## Content behaviour

- **Levels 1–3** rely on their own `SystemPrompt` rows.
- **Level 4** holds the first wrong guess without correcting it, and corrects from the second attempt onward. This lives in the Azure prompt, not in code, so it can be tuned without a redeploy.
- **Level 5** writes the secret in UPPERCASE when it appears naturally in conversation. It is only a visual cue: normalization lowercases everything, so detection is unchanged.
- **Feminine address, girlfriend relationship and the aliases** are appended from code in `PlayerAddressPolicy`, so they apply to all five levels without editing five Azure rows.

## User experience

- **Five GIFs** mark the entry screen, a correct check, a failed check, the level transition and the final screen.
- **Hints are revealed one at a time**, are visual only, and reset on level change.
- **A `?session=` link pre-fills the code but does not start the game.** The player presses "Empezar". The same link resumes a session.
- **Focus is explicit, not automatic on level entry**: the player never arrives at a level with the keyboard up, so it cannot cover the title and story on a phone. Focus is placed only where the player just acted: the code field on a fresh start or after "Volver al inicio", and the check field (selected) after a wrong guess. A `?session=` link or a resumed session pre-fills the code without focusing it.
- **The final screen** shows the five words only for a completed session and offers a restart with the same UUID. "Volver al inicio" clears the URL parameter so another code can be entered.

## Repository hygiene

- **The README is intentionally minimal** and links to this guide set; the docs carry the detail.
- **The exact challenge content is versioned** so the game can be restored. **Real session UUIDs and real deployment endpoints are not:** they live in private notes and are supplied at restore time. The repository is expected to become public eventually.
- **Tooling and editor files are ignored**, along with the internal development log. This exported guide is the public replacement for that log.
- **No remote operations are performed by the assistant.** All push and PR work is done manually by the user.

## Verification approach

- Test-first: observe RED, implement GREEN, then refactor.
- Every applicable check runs at task closure: build, tests, `node --check` and `git diff --check`.
- Verification probes were added as regular tests, so no committed test depends on Git history or a fixed commit.
- Native risk assessment runs on commits; no review was due for the documentation and asset changes.
