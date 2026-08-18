# Arabic Localization Mod for Cities: Skylines II

A full Arabic (ar-SA) localization for Cities: Skylines II — translation **and** a complete right-to-left (RTL) mirror of the game's UI, not just translated text. Panels, toolbars, sliders, charts and layouts are flipped to read naturally right-to-left, the way an Arabic-speaking player expects.

## Translation Progress

* **Vanilla (base game):** 22,120 / 22,120 (**100.0%**)
* **Creator Packs (9 packs):** 650 / 650 (**100.0%**)
* **Bridges and Ports (expansion):** 1,426 / 1,426 (**100.0%**)

The most-used parts of the game are already translated and mirrored: the citizen info panel (state, condition, happiness, occupation, wealth — with correct Arabic grammatical gender), all Infoview categories/legends/tooltips, the per-service info panels (Water, Electricity, Police, Education, Pollution, etc.), tool tooltips used while building, the Economy panel (budgets, taxes, loans), and the Paradox account/login screens. Broader coverage (asset names/descriptions, statistics, options menu, tutorials) is ongoing.

## A Note from the Creator

I am not a native Arabic speaker myself. This mod comes from a wish to see Cities: Skylines II properly usable — RTL layout included, not just translated words — for Arabic-speaking players. Translations are contributed and reviewed by the community on [Crowdin](https://crowdin.com/project/community-localizations-csii) for free. You can also contact me directly on Discord at **Ti4goc#0001**.

## Why RTL is a Technical Challenge

Creating a true Right-to-Left experience in *Cities: Skylines II* is highly complex due to the game's UI engine (Cohtml). By default, the engine lacks native support for Complex Text Layout (CTL) required for RTL languages. Standard web development properties, such as CSS `direction: rtl` or `unicode-bidi`, are frequently ignored, stripped, or overridden by the engine's hardcoded Left-to-Right (LTR) logic. This naturally causes issues like inverted sentences, broken word wrapping on multi-line paragraphs, and misplaced punctuation. To overcome these deep-rooted engine limitations, this mod relies on extensive UI reverse-engineering, complex CSS structural overrides, and manual layout patching to force the text and interface to display correctly.

## Requirements

You must install **I18NEverywhere**, which enables this mod to translate other mods alongside the base game.

## Compatibility Warning

Do not enable this mod together with another custom language localization mod (for example, a Dutch, Portuguese, Thai, or other non-built-in language locale mod) at the same time, unless that mod's SystemLanguage tag is guaranteed distinct from this one. Two custom locale mods sharing the same internal language tag can crash the game on startup.

## Features

* Full right-to-left (RTL) mirroring of the game's UI: toolbar, info panels, infoviews, economy panel, tax sliders, notifications, radio player and more
* Arabic translation without changing the game's underlying visuals or gameplay
* Bidi-safe formatting for mixed Arabic/number strings
* Mods translated automatically via I18NEverywhere
* Consistent glossary throughout — from base game to mods
* Additional translations maintained on [Crowdin](https://crowdin.com/project/community-localizations-csii)
* Frequent updates

## DLC Support

Creator Packs and the Bridges and Ports expansion are included in this release and continue to receive community updates.

## Thumbnail Credits

The flag used in this mod's thumbnail comes from [kapowaz/square-flags](https://github.com/kapowaz/square-flags). The thumbnail background was generated with AI.

## Source

Source code available on [GitHub](https://github.com/Ti4goc/Community-Localizations-CSII).


## Latest Update

Creator Packs and Bridges and Ports translations updated in this release.
