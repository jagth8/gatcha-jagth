# Working with Claude (or another AI) on this add-on

## Set up (once)
1. Put the add-on in a Unity project (copy `Assets/StatuaNagrod/` + `Assets/StatuaNagrod.meta`), or clone this repository next to your project.
2. Open the **project folder** in Claude Code (terminal, desktop or web) or another AI coding tool. It reads `CLAUDE.md` automatically.
3. Keep Unity open. After the AI changes files, click the Unity window, wait for compilation, then paste the **Console** errors and the **Test Runner** result back to the AI.

## Starter prompts
Copy one and replace the parts in brackets.

**Get to know the project**
> Read CLAUDE.md and the README. Summarize in simple words how a pull works, then tell me which files I would change to [add a new currency / change pity rules].

**Plug it into my game**
> I have a Unity 6 game with my own inventory class `[MyInventory]`. Connect the Reward Statue: write a bridge script that gives the rewards from `StatueEvents.OnPullStarted` to my inventory, and tell me exactly what to drag where in the Inspector.

**Change the rules**
> Change [soft pity so it starts after 30 pulls]. Keep `Runtime/Logic` pure C#, add EditMode tests first, and tell me which tests I should see in the Test Runner.

**Add a language**
> Add [German] to the player window and the Studio. Use the table in `Runtime/Logic/RuntimeTextTable.cs` and `Editor/Localization`, keep all `{0}` placeholders, and extend the tests.

**Use my own art**
> I have sprites for [rewards and the statue]. Show me step by step where to assign them in the Studio (Grafiki tab) and fix anything that looks wrong in the window.

**Something broke**
> Unity shows this error: [paste the Console text]. Find the cause first, explain it simply, then fix it with the smallest change.

## Tips
- Ask for one change at a time and re-run the tests after each.
- Tell the AI your Unity version and whether you use the new Input System.
- Commit before big changes, so you can go back.
