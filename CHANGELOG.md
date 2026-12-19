# Changelog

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
