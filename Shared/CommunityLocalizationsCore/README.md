# Community Localizations Core

Shared helper mod for the language packs in this repository. It translates text that other mods write directly into their panels, which I18NEverywhere cannot reach because that text never goes through the game's localization dictionary.

**Status:** prototype. Only the ParkManager panel is supported, and it has not been tested in the game yet.

## How it works

1. `FixedTextUISystem.cs` looks for `FixedText/<locale>/<ModName>.json` in every enabled mod and sends the tables of the active language to the UI.
2. `CommunityLocalizationsCore.mjs` replaces the text inside the panels listed in `TARGETS`. Nothing else on screen is changed, and the original text returns when the language changes.

The UI module is plain JavaScript, so building the mod does not need Node.js or npm.

## Adding translations to a language pack

Create `FixedText/<locale>/ParkManager.json` in the language pack. Use the exact English text as the key and `{0}`, `{1}`... for the parts that change:

```json
{
  "Build park": "Construir parque",
  "{0} points · ready for planning": "{0} pontos · pronto para planear"
}
```

Keep this folder outside `Localization/`, because I18NEverywhere loads every JSON file in there. The pack's `.csproj` must also copy it to the output:

```xml
<None Include="FixedText/**/*.json">
	<CopyToOutputDirectory>Always</CopyToOutputDirectory>
</None>
```

## Supporting another mod

Add an entry to `TARGETS` in `CommunityLocalizationsCore.mjs` with CSS selectors that match only that mod's panels, then add a JSON file with the same name to each language pack.

## Before publishing

1. Test it in the game with ParkManager and one language pack enabled.
2. Add `Properties/Thumbnail.png`.
3. Publish this mod first, then add its ID as a dependency in each language pack's `PublishConfiguration.xml`.
