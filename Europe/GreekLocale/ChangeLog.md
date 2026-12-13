Fix: in version 0.4.0, Albanian, Bosnian, Bulgarian, Macedonian, Montenegrin, Serbian and Slovenian showed blank menu buttons and raw keys such as Options.SECTION[...] instead of text. Greek was not affected.
Cause: empty translation template files were included in the mod by mistake. I18NEverywhere loaded them after the translations and overwrote the text with empty strings.
Solution: the templates are no longer packaged. Just update the mod and restart the game.
