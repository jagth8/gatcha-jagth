# CLAUDE.md — Statua Nagród (Reward Statue) add-on

Guide for Claude / AI coding tools working on this Unity add-on. Read it before changing code.

## What this is
A gacha add-on for Unity 6 (6000.x, no APIs newer than 6.3 LTS). Everything lives in `Assets/StatuaNagrod/`.
Author: Jagth (native Polish speaker, Unity beginner): explain things simply and give exact class, file and menu names.

## Layout and assemblies
- `Runtime/` (`StatuaNagrod.Runtime`): ScriptableObject data + **pure C#** logic (`Runtime/Logic`, no UnityEngine UI/Input). Namespace `StatuaNagrod`.
- `Gameplay/` (`StatuaNagrod.Gameplay`): player window (uGUI built in code: `StatueWindow`, `UiBuilder`), `StatueInteractable`, `PlayerStateHolder`, events.
- `Editor/` (`StatuaNagrod.EditorTools`): Studio window, validators, menus, localization tables.
- `Tests/Editor/` (`StatuaNagrod.Tests`): EditMode tests. `Demo/` (`StatuaNagrod.Demo`): optional demo scripts.
- Docs: `README.md`, `Assets/StatuaNagrod/PRZENOSZENIE.md` (porting notes, Polish).

## Rules that must not break
1. One rule for chances: `chance = weight / sum of weights` (`PoolMath`). Weights are reduced by the GCD. One pull uses exactly one random number (`SplitMix64Random`), so ×10 equals ten single pulls with the same seed.
2. A pull is atomic: validate the whole pool, work on a copy of the state, swap it in at the end, save, and roll back if saving fails (`StatueSession`).
3. Definitions are ScriptableObjects and the game never changes them; player state (`PlayerState`) is separate.
4. Keep `Runtime/Logic` free of UnityEngine UI/Input. Add or change logic together with an EditMode test.
5. Never edit the user's game scripts from the add-on; use events (`StatueEvents`) and generated bridge scripts.
6. Keep `.meta` files in the repo (GUIDs).

## Localization (Polish / English / Japanese)
- **Player window and runtime messages:** write the Polish text through `Texts.T("…")` or `Texts.F("… {0}", arg)`; the Polish text is the key. Add a row to `Runtime/Logic/RuntimeTextTable.cs` (`Add(t, "Polish", "English", "日本語")`). Placeholders `{0}`, `{1}` must match in all languages (a test checks it). Plurals: `PolishText.Plural(count, one, few, many)` (English uses one/many, Japanese the last form).
- **Editor/Studio texts:** `Loc.T/Loc.F` with the tables `Editor/Localization/LocTexts*.cs`.
- Tests `LocalizationTests` and `RuntimeTextsTests` fail when a literal has no translation.

## Working with Unity
You usually cannot run Unity: ask the user to focus the Editor, then to report the Console and Test Runner (Window → General → Test Runner → EditMode → Run All). Fix what they report. Do not claim "it works" before they confirm.

## Style
Small focused files, clear names, comments in Polish are fine. Keep the existing style (4 spaces, braces on new lines).
