# Memory Crumbs – Gameplay Systems Showcase

Memory Crumbs is a cozy first-person escape room game I'm building in Unity (C#).
You inherit your grandmother's house, the door jams shut behind you, and her letter turns the house into a treasure hunt for a hidden spare key.

This repo contains the gameplay scripts. The full Unity project is private because it uses third-party assets.

![Interaction and inventory](Fridge.png)
![Item inspection](Inspect.png)

## Start here
- `Interaction/IInteractable.cs` + `Interaction/PlayerInteractor.cs` – interface-based interaction system
- `Items/ItemCombiner.cs` + `Items/CombineRecipe.cs` – recipe-based item combining
- `Items/ItemInspector.cs` – inspect mode with rotate and zoom
- `Puzzles/PuzzleBase.cs` – shared base for all puzzles
- `Editor/ItemIconGenerator.cs` – custom editor tool for generating item icons

## Systems

**Player** (`Player/`) – first-person controller, body and sitting on seats.

**Interaction** (`Interaction/`, `World/`) – one `IInteractable` interface for everything the player can use: doors, lids, an oven with a working door and knob, a crafting station, readable letters and more.

**Items & inventory** (`Items/`) – item data, an inventory with hotbar input, picking up and dropping, combining items through recipes, placing items into receivers, and an inspection mode.

**Puzzles** (`Puzzles/`) – a shared `PuzzleBase`, a focus system for puzzle close-ups, and a code lock with rotating dials.

**Story & progress** (`Diary/`, `Progress/`) – collectible diary pages, a progress manager and milestone triggers.

**UI** (`UI/`) – interaction prompts, inventory bar and panel, inspect view, diary, notes and on-screen messages.

**Tools** (`Editor/`) – an editor tool that generates item icons automatically.

## Tech
Unity 3D · C# · Git

## Contact
Mihály Fábrik · misi.fabrik.21@gmail.com · [Portfolio](https://kriptykk21.github.io) · [LinkedIn](https://www.linkedin.com/in/mihaly-fabrik-dev/) · [GitHub](https://github.com/Kriptykk21)
