# Changelog

## 3.6.0

- Added a map brush for terrain, natural backwalls and fog, plus geyser placement. Fog changes saved visibility; it does not pause simulation.
- Neutronium can be placed but is protected from removal or replacement by default. Enable removal under Settings → General if needed.
- Save up to three region blueprints and paste them across colonies. Instant paste replaces terrain and has no undo; back up first. Build orders only queue eligible buildings and may not reproduce the source.
- Added a coordinate ruler, planning grid, whole-world framing, previewed border leveling and a visual-only straight terrain option.
- Added a visual Debug panel for simulation speed, construction controls, spawning, teleportation and map tools. It does not require the game's Debug or Sandbox mode.

## 3.5.0

Added
- Placing from the generator uses the same window at the right as the map tools, with the things that apply to the chosen entry: mass and temperature, plant growth and mutation, critter age and taming, egg progress, food freshness, condition of equipment, and building materials. Each entry keeps its values until another colony is loaded.
- Recently used entries are one click away while placing.
- Duplicants placed from the generator can be designed: person, name, interests, traits and reactions.
- Choose starting duplicants, with the same designer. Off by default.
- The printing pod can be rerolled, one card or all, and its duplicants and care packages chosen. Off by default.
- Reset settings.

Changed
- Settings are sorted into pages. Options in the Mods menu opens the same pages, so every setting can be changed there too.
- The console can no longer be opened while a new colony's duplicants are still being chosen.

## 3.4.0

- Descriptions open beside the list instead of over it. The first appears after half a second (it was two), and the next one at once. Map tools now have descriptions too.
- The button in the Mods menu is called Options and has the size and place it has for other mods.
- Language, fast blueprint printing and the defaults for new colonies can also be changed in the colony, under Settings.
- A saved hover delay of exactly two seconds, the old default, is changed to the new default once.

## 3.3.0

- Map tools start with one click. Their settings are only in the small tool window, which now also switches between tools.
- A right click puts the current tool away and returns to the map, as with the game's own tools. Holding the right button still pans. Esc returns to the console.
- Sampling continues in Fill with the sampled material, mass and temperature.
- Tools and colony switches share one page. Difficulty moved to Settings.
- Choosing one of the game's tools ends the console's tool, and the other way round.
- The tool window stays where it was dragged.

## 3.2.0

Fixed
- Destroy → Critters did nothing, because the game keeps critters on no grid layer.
- Destroy → Plants missed most plants, and Destroy → Buildings removed them. Objects are now sorted by what they are.
- Exploring while the fog preview was on was lost when the fog was restored or the colony saved.
- One patch that failed after a game update stopped the whole mod. Now only the affected switch is turned off, and it says so.
- The title bar showed an old version number.
- An error during a large batch placement was covered by the result message.
- Unreadable settings were overwritten. They are now kept as a `.bad` file first.

Added
- Map tools outline the cells they will change. Temperature and Destroy can be painted by holding the mouse button.
- Undo for the last Fill, Temperature or Destroy stroke. Terrain and temperature come back; destroyed objects do not.
- Favorites and recently used entries in the generator, and separate categories for buildings and living things.
- The key that opens the console can be changed in Settings.

Changed
- Colony switches show their state as switches, with their description on hover.
- The sidebar sections are named after what they contain, and the empty one is gone.
- The duplicant page shows values in two columns.
- Items marked for compost no longer appear as duplicates. Parts the game builds by itself are listed under Other.
- The theme, widgets and main window were rewritten.
