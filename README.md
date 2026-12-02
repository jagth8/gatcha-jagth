# Reward Statue ("Statua Nagród") for Unity

Hi, I'm Jagth
I decided to share what I'm working on, a free gatcha making tool for unity
and a demo ready 'game' envoirment working in unity too. Claude work, so every fix is at hand.
Report bugs if there's any. It has tool in 3 languages; ENGLISH/JAPANESE/POLISH  

If you want suport me, then hit my kofi https://ko-fi.com/jagth
any financial help will do it :)

A reusable gacha system for Unity: a statue where the player spends tokens to pull rewards from a pool.
Built for monster-collecting games in the style of Pokémon Masters EX, but it works for any game that needs
weighted pulls with pity, banners and exchange points.

> **Status:** written and unit-tested by one author, but not yet battle-tested across projects.
> The Studio window, validators and the **player window** (statue, materials, exchange, inventory) are available in
> **Polish, English and Japanese**. Only the Unity menu item names (*Tools → Statua Nagród → …*) are Polish.
> Please open an issue for anything that breaks.
>
> 🇯🇵 [日本語の README はこちら](README.ja.md) · 🤖 [Working on it with Claude / AI](docs/AI_PROMPTS.md) · 🎮 Playable demo project: [monster-game-demo](https://github.com/jagth8/monster-game-demo)

## Features

- **Reward pools** with integer weights (`chance = weight / total`). One pull consumes exactly one random number,
  so a ×10 pull equals ten single pulls with the same seed.
- **Pity:** hard guarantee after N pulls without a rare reward, plus optional **soft pity** (rising chance).
- **Rate-up levels** (a level that boosts the weight of chosen rewards) and a **quantity multiplier** (×10 events).
- **Banners:** featured rewards with a configurable share of the "rare or better" chance, an optional **50/50 guarantee**,
  an own pool per banner, **banner points** earned per pull and an **exchange shop** for points.
- **Seasons:** a different pool per season.
- **Monster materials:** put monster drops into the statue and get a pool computed from what you inserted (mixes, manual combinations).
- **Your own art:** optional sprite fields for rewards, materials, banners, statues (portrait and window background), seasons and pools,
  plus a `RarityFrameSet` for rarity frames around reward icons. The Studio has a **Graphics** tab ("Grafiki") where you assign all of them in one place.
- **Many statues:** every statue has its own drop pool, banners, price per pull and per multi-pull, and its own currency.
  The active banner is stored per statue, so two statues can run different banners at the same time.
- **Separate currency balances** (e.g. crystals and coins): a `CurrencyDefinition` asset with a name in three Polish plural forms (1 / 2-4 / 5+),
  an icon, a stable ID and a starting amount. Every currency has its own player balance; a statue with no currency charges tokens (old saves keep working).
  Add more currencies at any time in the Studio.
- **Studio start menu, banner and statue creators:** the Studio opens on a **Start** tab with big buttons: *Dodaj nowy baner* (name, image, featured drops,
  points, 50/50 in one form), *Nowa statua* (name, portrait, currency, prices, start from a copy of another pool), *Statua*, *Grafiki* and *Podgląd statuy* (a simple preview scene).
- **Add to your game from the Studio** (Start → *Dodaj do gry*): place a statue in the open scene (with the needed systems), save it as a prefab,
  swap the default 3D capsule / 2D square for your own model, and generate a bridge script that copies rewards into your own inventory.
  The add-on never edits your game scripts.
- **Inventory pockets and special items:** the statue window has an **Inventory** view with four pockets (Materials, Currency, Key items, Event keys),
  sortable by name or amount. A **special item** (e.g. a golden key, any name and picture) opens a chest from its own pool; the creator turns
  "20% legendary, 30% rare…" into pool weights. **Event keys** are downloaded from a JSON file on your own server (https only) and unlock banners until they expire.
- **Seeded simulator and exact calculator** that use the same engine as the game, a **link map** and a **project validator**.
  Simulator sessions (settings + result) can be saved to JSON and compared with a later run.
- **Save/load** (checksummed JSON with a backup file), pull **events** for plugging in your own inventory, reveal effects.
- Pure C# logic (`Runtime` assembly has no UnityEngine UI/Input dependencies), covered by EditMode tests.

## Requirements

- Unity 6000.x (code avoids APIs newer than Unity 6.3 LTS).
- **Input System** package, with *Active Input Handling* set to "Input System Package (New)".
- **Unity UI** (uGUI). TextMesh Pro is not required.

## Install

1. Copy the `Assets/StatuaNagrod/` folder **and** `Assets/StatuaNagrod.meta` from this repository into your project's `Assets` folder (the `Demo` subfolder is optional).
   Keep the `.meta` files: they hold the GUIDs.
2. Wait for compilation, then run **Tools → Statua Nagród → Przenoszenie → Sprawdź zgodność projektu** (compatibility check).
3. Optional: **Window → General → Test Runner → EditMode → Run All**.

## Quick start

1. **Tools → Statua Nagród → Utwórz przykładowe dane** creates sample rewards, pools, statues and a banner.
2. **Tools → Statua Nagród → Utwórz scenę demo** builds a playable demo scene (walk up to a statue and press `E`).
3. **Tools → Statua Nagród → Studio (nowe okno)** opens the editor window. It starts on the **Start** tab (add a banner, edit the statue,
   graphics, preview); the other tabs are statue (pool), banners, graphics, materials, links, calculator, simulator and checks.
4. **Tools → Statua Nagród → Utwórz scenę podglądu statuy** builds a minimal scene without a game world: only the statue window (it reopens by itself)
   and a test panel to add currency, materials and items, and to switch statue, season, banner, rate-up level and multiplier.

To use it in your own scene: add a `PlayerStateHolder` object, put `StatueInteractable` on a statue and assign a `StatueDefinition`.

## Language of the player window

The player window follows `RuntimeTexts.Current` (Polish by default). Set it from your game, e.g. from your settings menu:

```csharp
using StatuaNagrod;

RuntimeTexts.Current = TextLanguage.English;   // or TextLanguage.Japanese / TextLanguage.Polish
RuntimeTexts.Add("Moja waluta", "My currency", "私の通貨");   // optional: your own names
```

The window re-translates the next time it opens. The text table is `Runtime/Logic/RuntimeTextTable.cs`; the code uses the Polish text as the key,
so to add a language, add one more column there. Texts that you typed into assets (reward names, statue names) are shown as you wrote them.
Japanese needs a font with Japanese glyphs; Unity's default font falls back to the operating system font on Windows, but if you see squares, assign a CJK font.

## Plugging in your game

Pulls report through static events. Copy rewards into your own inventory in `OnPullStarted`:

```csharp
using StatuaNagrod;
using StatuaNagrod.Gameplay;
using UnityEngine;

public class MyInventoryBridge : MonoBehaviour
{
    private void OnEnable()  { StatueEvents.OnPullStarted += OnPull; }
    private void OnDisable() { StatueEvents.OnPullStarted -= OnPull; }

    private void OnPull(PullStartedInfo info)
    {
        foreach (PullOutcome outcome in info.Outcomes)
            MyInventory.Add(outcome.RewardId, outcome.Amount);   // your class
    }
}
```

Choose the active banner, season, rate-up level and multiplier from your game:

```csharp
PlayerStateHolder.Current.SetActiveBanner("banner_spring");   // "" disables the banner
PlayerStateHolder.Current.SetSeason("B");
PlayerStateHolder.Current.SetOgnikLevel(3);                   // rate-up level
PlayerStateHolder.Current.SetQuantityMultiplier(10);          // not saved: set it after loading
```

Details (save file, events, effects, banners, art, porting checklist) are in [`Assets/StatuaNagrod/PRZENOSZENIE.md`](Assets/StatuaNagrod/PRZENOSZENIE.md) (Polish).

## Notes on banners

- A banner's featured share applies to rewards of its minimum rarity (default *Rare*) and above.
  Featured rewards are raised just enough to reach the share and are never lowered.
- Banner points are earned per token pull (not from materials or exchanges). Whether points expire is up to your game.
- The exact-odds **Calculator does not model banners**. Use the **Banners** tab (pulls needed to get a featured reward at 50 %, 90 % and 99 %)
  and the **Simulator** instead.

## Repository layout

Everything lives in `Assets/StatuaNagrod/`:

| Folder | Content |
|---|---|
| `Runtime/` | Data (ScriptableObjects), pure C# logic, player state and saving |
| `Gameplay/` | Player window, statue interaction, events, reveal effect |
| `Editor/` | Studio window, validators, menus, sample data, localization |
| `Tests/` | EditMode tests |
| `Demo/` | Optional demo scripts |

## Working on it with Claude (or another AI)

This repository ships a [`CLAUDE.md`](CLAUDE.md) with the architecture and rules, and ready prompts in [`docs/AI_PROMPTS.md`](docs/AI_PROMPTS.md):
open the folder of your Unity project in Claude Code (or any AI coding tool), paste a starter prompt and describe what you want to change.

## License

[MIT](LICENSE) — free to use in commercial and non-commercial games.
