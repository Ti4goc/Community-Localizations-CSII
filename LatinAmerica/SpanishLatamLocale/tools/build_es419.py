import json, re

SRC = r"C:\Users\ti4go.PCTIAGO\Downloads\official_locales_json\locale_exports\es-ES.json"
DST = r"C:\Dev\Community Localizations CSII\SpanishLatamLocale\Localization\es-419\Vanilla\es-419.json"

# word-family substitution map: canonical Spain form -> canonical LatAm form
# applied case-preservingly, whole word only (\b...\b), case-insensitively.
WORD_MAP = {
    # parking (very high frequency: ~325 occurrences)
    "aparcamientos": "estacionamientos",
    "aparcamiento": "estacionamiento",
    "aparcarlas": "estacionarlas",
    "aparcarlos": "estacionarlos",
    "aparcarla": "estacionarla",
    "aparcarlo": "estacionarlo",
    "aparcados": "estacionados",
    "aparcadas": "estacionadas",
    "aparcado": "estacionado",
    "aparcada": "estacionada",
    "aparcará": "estacionará",
    "aparcar": "estacionar",
    "aparquen": "estacionen",
    "aparque": "estacione",

    # car (~385 occurrences)
    "coches": "autos",
    "coche": "auto",

    # city hall (~12)
    "ayuntamientos": "municipalidades",
    "ayuntamiento": "municipalidad",

    # ticket (~26)
    "billetes": "boletos",
    "billete": "boleto",

    # traffic jam (~28)
    "atascos": "embotellamientos",
    "atasco": "embotellamiento",

    # computer (~2)
    "ordenadores": "computadoras",
    "ordenador": "computadora",

    # van (~28)
    "furgonetas": "camionetas",
    "furgoneta": "camioneta",

    # dual carriageway -> highway (~5)
    "autovías": "autopistas",
    "autovía": "autopista",

    # "coger" ("to take/grab") is neutral in Spain but vulgar (sexual) in
    # Mexico, most of Central America, Argentina, and beyond - avoided
    # throughout the target region. Exhaustively checked every conjugation
    # across the whole file (~12 occurrences, all in this "grab/take"
    # sense - drag-a-node UI instructions, "catch a taxi", "take up
    # cycling", "the cops caught me"); none needed sexual-sense filtering
    # since that meaning never appears in this game's text.
    "cogido": "atrapado",
    "coger": "tomar",
    "coge": "toma",

    # "Guadalete" (a river in Cádiz, Spain, tied to the 711 AD battle
    # that ended Visigothic Spain) is used 12 times as flavor text for
    # generated surnames and place names - the only name in the whole
    # random-name pool tied to specifically Iberian history/geography
    # rather than a generic-sounding word. Swapped for "Guadalupe",
    # which keeps the same "Guada-" pattern but resonates positively
    # and is common as both a surname and place name across Latin
    # America (Virgen de Guadalupe, many town names, etc.).
    "guadalete": "Guadalupe",

    # concrete (~63)
    "hormigón": "concreto",

    # roof: "tejado" (Spain-preferred) -> "techo" (everyday LatAm term).
    # Both nouns are masculine, so no agreement risk. (~111)
    "tejados": "techos",
    "tejado": "techo",

    # "pulsar" (press a button) is Spain's usual choice for input prompts;
    # LatAm game localizations (Nintendo, PlayStation, Xbox included)
    # consistently use "presionar" instead. (~64)
    "pulsando": "presionando",
    "pulsado": "presionado",
    "pulsada": "presionada",
    "pulsar": "presionar",
    "pulsa": "presiona",

    # landfill (~30, multi-word replacement, gender-safe)
    "vertederos": "rellenos sanitarios",
    "vertedero": "relleno sanitario",
}

# Context-dependent word: "instituto" means research "institute" (keep as-is,
# e.g. "Instituto de investigación médica") almost everywhere in this file,
# EXCEPT in High School related entries, where it means the Spain-specific
# term for secondary school and should read "liceo" instead. Applied only to
# keys matching a High School pattern so the research-institute meaning is
# never touched.
HIGH_SCHOOL_KEY_PATTERN = re.compile(r"high.?school", re.IGNORECASE)
INSTITUTO_PATTERN = re.compile(r"\b(institutos|instituto)\b", re.IGNORECASE)

# "solar" is Spain's word for a building "Lot" (the game's plot/parcel
# concept - Agriculture Lot, Ore Lot, the "Toggle Selected Lot Edit"
# shortcut, the landfill tutorial's expandable dump site, etc.). Elsewhere
# in the file "solar" is the adjective meaning "solar" (energy, panels,
# power plants, sun elevation angle) and must stay untouched. Since both
# meanings share the exact same word, this is handled per-key rather than
# with a global substitution. "Lote" is the standard LatAm term for a
# plot/parcel of land, understood everywhere in the region.
SOLAR_LOT_KEYS = {
    "Assets.DESCRIPTION[ParkingLot03]",
    "Assets.NAME[Agriculture Lot - Field]",
    "Assets.NAME[Agriculture Lot]",
    "Assets.NAME[Forestry Lot]",
    "Assets.NAME[Oil Lot - Navigation]",
    "Assets.NAME[Oil Lot]",
    "Assets.NAME[Ore Lot - Navigation]",
    "Assets.NAME[Ore Lot]",
    "Options.OPTION[Shortcuts/Toggle Selected Lot Edit/binding]",
    "Options.OPTION[InputSettings.Keyboard.Shortcuts/Toggle Selected Lot Edit/binding]",
    "Options.OPTION_DESCRIPTION[InputSettings.Keyboard.Shortcuts/Toggle Selected Lot Edit/binding]",
    "Options.OPTION[InputSettings.Gamepad.Shortcuts/Toggle Selected Lot Edit/binding]",
    "Options.OPTION_DESCRIPTION[InputSettings.Gamepad.Shortcuts/Toggle Selected Lot Edit/binding]",
    "ToolOptions.TOOLTIP[LotGrid]",
    "Tutorials.DESCRIPTION[GarbageTutorialIntroLandfill]",
    "Tutorials.DESCRIPTION[GarbageTutorialLandfill]",
    "Tutorials.TITLE[GarbageTutorialLandfillAdjustment]",
    "Tutorials.DESCRIPTION[GarbageTutorialLandfillAdjustment]",
    "Tutorials.TRIGGER[GarbageTutorialLandfillAdjustmentTrigger]",
}
SOLAR_PATTERN = re.compile(r"\b(solares|solar)\b", re.IGNORECASE)

# Chirper/LifePath entries are informal, in-character "tweets" written with
# Spain-specific slang and idioms (tío, mola, dar caña, vale as a filler,
# un pelín, coger = "to catch [an illness]" reading oddly next to #chungo).
# These can't be fixed with safe word-boundary substitution without breaking
# grammar or hashtags, so they get full-value overrides instead, applied
# after the general pass.
EXACT_OVERRIDES = {
    "Chirper.POLICIES[Paid Parking]:0":
        "¡Ay, por favor! Este estacionamiento antes era gratis. Lo único "
        "que quieren los que mandan es cobrar por todo.",

    "LifePath.CITIZEN_FAILED_SCHOOL:1":
        "Uy, no lo logré. Tuve que abandonar mis estudios de {LINK_1}. "
        "#triste",

    "Chirper.BIKE_INITIATIVE:4":
        "¡El ciclismo es genial y las autoridades de la ciudad lo "
        "confirman! #IniciativaDeCiclismoUrbano",

    "Chirper.LOWEST_TEMP_20:0":
        "¿Soy yo o hace mucho #calor aquí? ¡Que alguien le suba al aire "
        "acondicionado!",

    "Chirper.DIRTY_WATER:3":
        "Bueno, está claro que esta #agua está de todo menos #limpia. "
        "¿Alguien puede hacer algo?",

    "Chirper.POLICIES[Water Use Awareness]:0":
        "¿No puedo usar el agua? Bueno, entonces #NoHayDucha.",

    "Chirper.SERVICES_CITIZEN[Prison]:0":
        "Bueno, ahora tenemos una #prisión, ¿pero qué pasa si los presos "
        "se #escapan? :O",

    "LifePath.CITIZEN_SENTENCED_TO_PRISON:4":
        "Bueno, #condenado. Supongo que ahora tendré tiempo de leerme "
        "todos mis libros.",

    "Chirper.BIKE_INITIATIVE:3":
        "Igual la iniciativa de ciclismo urbano aumenta un poquito el "
        "tráfico, pero le da a la población una nueva forma de disfrutar "
        "la ciudad. Desde luego, vale la pena.",

    "LifePath.CITIZEN_GOT_SICK_BY_EVENT:0":
        "Me contagié de {LINK_1}. Qué #feo.",

    # single-word hashtag: "relleno sanitario" (2 words) would break a
    # hashtag, so this one entry keeps a single-word LatAm equivalent
    # instead of the formal building-name term used everywhere else.
    "Chirper.SERVICES_GARBAGE[Landfill]:0":
        "El nuevo #basurero ya está en funcionamiento. ¡No te olvides de "
        "sacar la basura para la recogida!",

    # --- Gap in the official es-ES source itself: these 48 entries were
    # left completely untranslated (plain English) in Colossal's own
    # Spanish localization - confirmed by comparing against the pt-PT
    # locale mod, which has them fully translated. Not a regionalism,
    # a genuine missing-translation bug being fixed here. Covers the
    # Fences/Hedges sub-service (added in a DLC after es-ES's last full
    # pass), the contour-lines toggle, and 4 shop names.
    "Assets.NAME[BootAndBug]": "Bota y Bicho",
    "Assets.NAME[BurlyAndBrawny]": "Fuerte y Fornido",
    "Assets.NAME[FullOfFoods]": "Repleto de Comida",
    "Assets.NAME[THELawAndAccounting]": "LA Ley y Contabilidad",

    "Main.TOOLTIP_DESCRIPTION_CONTOUR_LINES":
        "Activa o desactiva la visibilidad de las líneas de contorno del "
        "terreno.",
    "Options.OPTION_DESCRIPTION[InputSettings.Keyboard.Shortcuts/Toggle Global Contour Lines/binding]":
        "Activa o desactiva la visibilidad de las líneas de contorno del "
        "terreno.",
    "Options.OPTION_DESCRIPTION[InputSettings.Gamepad.Shortcuts/Toggle Global Contour Lines/binding]":
        "Activa o desactiva la visibilidad de las líneas de contorno del "
        "terreno.",

    "Assets.SUB_SERVICE_DESCRIPTION[Fences]":
        "Cercas para viviendas y negocios que ofrecen privacidad y "
        "decoración.",
    "Assets.DESCRIPTION[FenceIndustrialHigh01]":
        "Una cerca alta de malla metálica con varias hileras de alambre "
        "de púas en la parte superior.",
    "Assets.DESCRIPTION[FenceIndustrialHigh02]":
        "Una cerca de acero alta y resistente.",
    "Assets.DESCRIPTION[FenceIndustrialLow01]":
        "Una cerca de madera baja y sencilla con tablas horizontales y "
        "postes resistentes.",
    "Assets.DESCRIPTION[FenceResidentialHigh01]":
        "Una cerca de madera alta hecha de tablas muy juntas entre sí.",
    "Assets.DESCRIPTION[FenceResidentialLow01]":
        "Una cerca de madera clásica de estacas con tablillas puntiagudas.",
    "Assets.DESCRIPTION[HedgeHigh01]":
        "Un seto alto con hojas crecidas sin podar.",
    "Assets.DESCRIPTION[HedgeHigh02]":
        "Un seto alto con hojas bien podadas.",
    "Assets.DESCRIPTION[HedgeLow01]":
        "Un seto bajo con hojas crecidas sin podar.",
    "Assets.DESCRIPTION[HedgeLow02]":
        "Un seto bajo con hojas bien podadas.",

    "Assets.NAME[EU_FenceResidentialHigh01]":
        "Cerca alta de concreto y ladrillo (UE)",
    "Assets.DESCRIPTION[EU_FenceResidentialHigh01]":
        "Una cerca alta de estilo europeo, hecha de concreto y ladrillo, "
        "con barrotes metálicos.",
    "Assets.NAME[EU_FenceResidentialHigh02]":
        "Cerca alta de piedra y concreto con pilares decorativos (UE)",
    "Assets.DESCRIPTION[EU_FenceResidentialHigh02]":
        "Una cerca alta de estilo europeo, hecha de piedra y concreto, "
        "con pilares decorativos.",
    "Assets.DESCRIPTION[EU_FenceResidentialHigh03]":
        "Una cerca alta de concreto de estilo europeo, con forma "
        "ondulada.",
    "Assets.NAME[EU_FenceResidentialHigh04]":
        "Cerca alta de concreto y ladrillo con recortes decorativos (UE)",
    "Assets.DESCRIPTION[EU_FenceResidentialHigh04]":
        "Una cerca alta de estilo europeo, hecha de concreto y ladrillo, "
        "con recortes decorativos.",
    "Assets.NAME[EU_FenceResidentialHigh05]":
        "Cerca alta de concreto con barandales metálicos decorativos (UE)",
    "Assets.DESCRIPTION[EU_FenceResidentialHigh05]":
        "Una cerca alta de concreto de estilo europeo, con barandales "
        "metálicos decorativos y pilares.",
    "Assets.NAME[EU_FenceResidentialHigh06]":
        "Cerca alta de piedra con techo de tejas (UE)",
    "Assets.DESCRIPTION[EU_FenceResidentialHigh06]":
        "Una cerca alta de piedra de estilo europeo, con techo de tejas "
        "y recortes redondeados con barrotes metálicos.",

    "Assets.DESCRIPTION[EU_FenceResidentialLow01]":
        "Una cerca baja de concreto de estilo europeo, con barrotes "
        "metálicos.",
    "Assets.NAME[EU_FenceResidentialLow01]":
        "Cerca baja de concreto con barrotes metálicos (UE)",
    "Assets.NAME[EU_FenceResidentialLow02]":
        "Cerca baja de piedra con pilares decorativos (UE)",
    "Assets.DESCRIPTION[EU_FenceResidentialLow02]":
        "Una cerca baja de piedra de estilo europeo, con pilares "
        "decorativos.",
    "Assets.DESCRIPTION[EU_FenceResidentialLow03]":
        "Una cerca baja de concreto de estilo europeo, con forma "
        "ondulada.",
    "Assets.NAME[EU_FenceResidentialLow04]":
        "Cerca baja de concreto con recortes decorativos (UE)",
    "Assets.DESCRIPTION[EU_FenceResidentialLow04]":
        "Una cerca baja de concreto de estilo europeo, con recortes "
        "decorativos.",
    "Assets.NAME[EU_FenceResidentialLow05]":
        "Cerca baja de concreto con barandales metálicos decorativos (UE)",
    "Assets.DESCRIPTION[EU_FenceResidentialLow05]":
        "Una cerca baja de concreto de estilo europeo, con barandales "
        "metálicos decorativos y pilares.",
    "Assets.NAME[EU_FenceResidentialLow06]":
        "Cerca baja de piedra con techo de tejas (UE)",
    "Assets.DESCRIPTION[EU_FenceResidentialLow06]":
        "Una cerca baja de piedra de estilo europeo, con techo de tejas "
        "y recortes redondeados con barrotes metálicos.",

    "Assets.NAME[NA_FenceResidentialHigh01]":
        "Cerca alta de concreto con recortes decorativos (NA)",
    "Assets.DESCRIPTION[NA_FenceResidentialHigh01]":
        "Una cerca alta de concreto de estilo norteamericano, con "
        "recortes decorativos.",
    "Assets.NAME[NA_FenceResidentialHigh02]":
        "Cerca alta de ladrillo con enrejado metálico decorativo (NA)",
    "Assets.DESCRIPTION[NA_FenceResidentialHigh02]":
        "Una cerca alta de ladrillo de estilo norteamericano, rematada "
        "con un enrejado metálico decorativo.",
    "Assets.DESCRIPTION[NA_FenceResidentialHigh03]":
        "Una cerca alta de madera de estilo norteamericano, con tablas "
        "verticales en listones.",
    "Assets.DESCRIPTION[NA_FenceResidentialHigh04]":
        "Una cerca alta de madera de estilo norteamericano, con tablas "
        "verticales macizas.",
    "Assets.DESCRIPTION[NA_FenceResidentialHigh05]":
        "Una cerca alta de aluminio de estilo norteamericano, con "
        "barandales gruesos.",

    "Assets.DESCRIPTION[NA_FenceResidentialLow03]":
        "Una cerca baja de madera de estilo norteamericano, con tablas "
        "verticales en listones.",
    "Assets.DESCRIPTION[NA_FenceResidentialLow04]":
        "Una cerca baja de madera de estilo norteamericano, con tablas "
        "verticales macizas.",
    "Assets.DESCRIPTION[NA_FenceResidentialLow05]":
        "Una cerca baja de aluminio de estilo norteamericano, con "
        "barandales gruesos.",

    # 5 more fence entries missed by the first sweep - these short "A
    # simple ... fence." sentences didn't match the marker-word regex
    # used to find the first batch. Found by re-scanning for any
    # non-accented string starting with "A "/"An "/"The ".
    "Assets.DESCRIPTION[FenceIndustrialLow02]":
        "Una cerca de metal resistente.",
    "Assets.DESCRIPTION[FenceResidentialHigh02]":
        "Una cerca de metal alta y sencilla.",
    "Assets.DESCRIPTION[FenceResidentialLow02]":
        "Una cerca de metal baja y sencilla.",
    "Assets.DESCRIPTION[NA_FenceResidentialLow01]":
        "Una cerca baja de concreto de estilo norteamericano.",
    "Assets.DESCRIPTION[NA_FenceResidentialLow02]":
        "Una cerca baja de ladrillo de estilo norteamericano.",

    # 10 more fence NAME entries missed by the first sweep - only their
    # DESCRIPTION siblings were caught the first time round.
    "Assets.NAME[EU_FenceResidentialHigh03]":
        "Cerca alta de concreto ondulada (UE)",
    "Assets.NAME[EU_FenceResidentialLow03]":
        "Cerca baja de concreto ondulada (UE)",
    "Assets.NAME[NA_FenceResidentialHigh03]":
        "Cerca alta de madera en listones (NA)",
    "Assets.NAME[NA_FenceResidentialHigh04]":
        "Cerca alta de madera maciza (NA)",
    "Assets.NAME[NA_FenceResidentialHigh05]":
        "Cerca alta de aluminio (NA)",
    "Assets.NAME[NA_FenceResidentialLow01]":
        "Cerca baja de concreto (NA)",
    "Assets.NAME[NA_FenceResidentialLow02]":
        "Cerca baja de ladrillo (NA)",
    "Assets.NAME[NA_FenceResidentialLow03]":
        "Cerca baja de madera en listones (NA)",
    "Assets.NAME[NA_FenceResidentialLow04]":
        "Cerca baja de madera maciza (NA)",
    "Assets.NAME[NA_FenceResidentialLow05]":
        "Cerca baja de aluminio (NA)",

    # --- More copy-paste bugs in the official es-ES source, found by
    # diffing the EN source of every pair of keys that share an identical
    # ES translation: when the EN text genuinely differs but the ES text
    # is byte-identical, the ES translator copy-pasted the wrong entry.
    # Confirmed real (not a false positive from paraphrased-but-equivalent
    # EN) either by comparing against the pt-PT locale mod, or against a
    # same-pattern sibling key elsewhere in this same file that WAS
    # translated correctly.
    "Infoviews.INFOMODE_TOOLTIP[Tram Stops]":
        "Las **paradas de tranvía** son los elementos principales de una "
        "**línea de tranvía**. Los tranvías circulan de parada en "
        "parada, recogiendo y dejando **pasajeros** por el camino. "
        "Varias líneas pueden usar las mismas paradas.\r\nLas **líneas "
        "de tranvía** también necesitan una conexión a una **cochera de "
        "tranvías** para funcionar correctamente.",

    "Assets.NAME[IndustrialOreDistantGroupSFX]":
        "Efectos de sonido: Minero industrial, grupo lejano",
    "Assets.NAME[TransportlineStartSFX]":
        "Efectos de sonido: Inicio línea de transporte",
    "Assets.NAME[Invisible Road Path - 2xTwoway]":
        "Carretera de vehículos invisible: x2 Doble sentido",

    "Assets.NAME[VentilationDuctWallConnection01]":
        "Conexión a pared de conducto de ventilación 01",
    "Assets.NAME[VentilationDuctWallConnection02]":
        "Conexión a pared de conducto de ventilación 02",
    "Assets.NAME[VentilationDuctWallConnection03]":
        "Conexión a pared de conducto de ventilación 03",
    "Assets.NAME[VentilationDuctWallConnection04]":
        "Conexión a pared de conducto de ventilación 04",

    "Assets.NAME[IndustrialACMachineWall01]":
        "Aire acondicionado industrial de pared 01",
    "Assets.NAME[IndustrialACMachineWall02]":
        "Aire acondicionado industrial de pared 02",
    "Assets.NAME[IndustrialACMachineWall03]":
        "Aire acondicionado industrial de pared 03",
    "Assets.NAME[IndustrialACMachineWall04]":
        "Aire acondicionado industrial de pared 04",

    # The "Concrete" resource is called "Hormigón"/"Concreto" (after our
    # LatAm swap) everywhere else in the file (Resources.TITLE,
    # EconomyPanel production chain), but these 5 StatisticsPanel entries
    # inexplicably said "Cemento" instead - a different material (cement
    # is an ingredient of concrete, not the same resource). Fixed for
    # consistency with the resource's name everywhere else it's shown.
    "StatisticsPanel.STAT_TITLE[ProcessingCountConcrete]": "Concreto",
    "StatisticsPanel.STAT_TITLE[ProcessingMaxWorkersConcrete]": "Concreto",
    "StatisticsPanel.STAT_TITLE[ProcessingWealthConcrete]": "Concreto",
    "StatisticsPanel.STAT_TITLE[ProcessingWorkersConcrete]": "Concreto",
    "StatisticsPanel.STAT_TITLE[TradeConcrete]": "Concreto",

    # Debug-only statistics labels left untranslated in the official
    # source (visible only with the debug menu enabled). Translated for
    # completeness, keeping the "(Debug)" tag as pt-PT does.
    "StatisticsPanel.STAT_TITLE[MovedAwayReasonNoAdults]": "Sin adultos (Debug)",
    "StatisticsPanel.STAT_TITLE[MovedAwayReasonNoMoney]": "Sin dinero (Debug)",
    "StatisticsPanel.STAT_TITLE[MovedAwayReasonNoSuitableProperty]":
        "Sin propiedad adecuada (Debug)",
    "StatisticsPanel.STAT_TITLE[MovedAwayReasonNotHappy]": "Infeliz (Debug)",
    "StatisticsPanel.STAT_TITLE[MovedAwayReasonTouristNoHotel]":
        "Turista sin hotel (Debug)",
    "StatisticsPanel.STAT_TITLE[MovedAwayReasonTouristNoMoney]":
        "Turista sin dinero (Debug)",
    "StatisticsPanel.STAT_TITLE[MovedAwayReasonTouristNoTarget]":
        "Turista sin destino (Debug)",
    "StatisticsPanel.STAT_TITLE[MovedAwayReasonTripNeedNotMovedIn]":
        "No mudado por necesidad de viaje (Debug)",
    "StatisticsPanel.STAT_TITLE[MovedAwayReason]": "Motivo de partida (Debug)",

    # Typo in the official source: "traseúntes" -> "transeúntes" (passersby).
    "Assets.DESCRIPTION[EU_ResidentialMediumRowSignature03]":
        "Este bonito edificio de estilo clásico le sube el ánimo a los "
        "transeúntes.",

    # Gender-agreement bug introduced by the ordenador->computadora word
    # swap itself: "ordenadores avanzados" (masc.) became "computadoras
    # avanzados" (fem. noun, masc. adjective) since the word map only
    # swaps the noun, not agreeing adjectives elsewhere in the sentence.
    # Bug in the official source: 3/4/5-lane suspension bridge pillars
    # dropped "Pilar de" (Pillar of), unlike every other lane-count and
    # bridge-type variant - EN confirms all of them should say "...
    # Bridge Pillar".
    # Duplicated "EU" prefix (as well as the correct trailing suffix
    # every sibling arrow entry has) - source bug.
    "Assets.NAME[EU RoadArrow Right180]":
        "Flecha direccional hacia la derecha a 180º EU",
    "Assets.NAME[EU RoadArrow Right45]":
        "Flecha direccional hacia la derecha a 45º EU",
    "Assets.NAME[EU RoadArrow Right90]":
        "Flecha direccional hacia la derecha a 90º EU",

    "Assets.NAME[3LaneSuspensionBridgePillar]":
        "Pilar de puente en suspensión de 3 carriles",
    "Assets.NAME[4LaneSuspensionBridgePillar]":
        "Pilar de puente en suspensión de 4 carriles",
    "Assets.NAME[5LaneSuspensionBridgePillar]":
        "Pilar de puente en suspensión de 5 carriles",

    "Assets.DESCRIPTION[ServerFarm01]":
        "Filas y columnas de poder computacional que proporcionan los "
        "inmensos recursos necesarios para gestionar el tráfico de la "
        "red. \r\nPuede mejorarse con cables de fibra óptica y "
        "computadoras avanzadas.",

    # --- Common category audit ---
    # es-ES uses Spain/continental-Europe number formatting (comma decimal,
    # space-separated thousands). The Unicode CLDR standard for es-419
    # (and everyday usage across Latin America) is period decimal, comma
    # thousands - the same convention as English. This affects every
    # number shown in the game (money, population, stats, etc.), so it's
    # worth getting right rather than leaving Spain's convention in place.
    "Common.DECIMAL_SEPARATOR": ".",
    "Common.THOUSANDS_SEPARATOR": ",",

    # Disambiguate from the game's built-in "Español" (es-ES) in the
    # language picker - without this, two identical "Español" entries
    # would appear in the list with no way to tell them apart.
    "Common.LANGUAGE_NAME": "Español (Latinoamérica)",

    # Official es-ES bug: EU_WindowHatch03 Narrow L/R and plain R mistranslate
    # the EN "L"/"R" (Left/Right) suffixes as "grande"/"mediana" (large/medium)
    # instead of "izquierda"/"derecha", breaking the pattern used consistently
    # by every other EU_WindowHatch0N variant (01, 02) in the same family.
    "Assets.NAME[EU_WindowHatch03NarrowL]": "Escotilla izquierda estrecha EU 03",
    "Assets.NAME[EU_WindowHatch03NarrowR]": "Escotilla derecha estrecha EU 03",
    "Assets.NAME[EU_WindowHatch03R]": "Escotilla derecha EU 03",

    # Official es-ES bug: number mismatch - EN source says "2", ES source says "3".
    "Assets.NAME[Highway Crosswalk Lane 2]": "Carril de paso de cebra de autopista 2",

    # Official es-ES source has a stray trailing space after "Interruptrón".
    "Assets.NAME[IndustrialManufacturingSignature07]": "Interruptrón",

    # Official es-ES copy-paste bug: JunkPile02/03 were translated as "Coche
    # desguazado" (junk CAR, matching the unrelated JunkCar family) instead of
    # "Pila de desguace" (junk PILE, matching their own sibling JunkPile01).
    "Assets.NAME[JunkPile02]": "Pila de desguace 02",
    "Assets.NAME[JunkPile03]": "Pila de desguace 03",

    # Official es-ES source has a stray trailing space after "Mármol".
    "Assets.NAME[NA_CommercialHighSignature02]": "Maravilla de Mármol",

    # Official es-ES copy-paste bug: OfficeLow01_L1_2x4 was translated as
    # "2x2" instead of "2x4" (EN source clearly says "L1 2x4").
    "Assets.NAME[OfficeLow01_L1_2x4]": "Oficina baja 01 - N1 2x4",

    # --- Citizen/pet name-generator pools -----------------------------
    # Two categories of issue found reviewing these pools against en-US:
    # (1) Official es-ES duplicate-translation bugs: two distinct EN source
    #     names were both translated to the same Spanish name, so the pool
    #     effectively has fewer unique entries than intended and the same
    #     name can appear twice for unrelated citizens/pets.
    # (2) Names that are authentic Spanish but hyper-regional to Spain
    #     (Basque: Iker, Asier, Yeray*, Aitor, Mikel, Ainhoa, Ainara, Leire;
    #     Catalan: Pau, Jordi, Laia; Galician: Xosé; Canary Islands/Guanche:
    #     Jonay, Yaiza) - virtually unknown as given names in Latin America
    #     and would read as foreign to the target audience. Replaced with
    #     names common across Mexico/Central America/South America.
    #     (*Yeray romani/Guanche origin, specific to the Canary Islands.)
    "Assets.CITIZEN_NAME_MALE:30": "Emiliano",     # was "Pau" (Catalan)
    "Assets.CITIZEN_NAME_MALE:42": "Maximiliano",  # was "Iker" (Basque)
    "Assets.CITIZEN_NAME_MALE:45": "Agustín",      # was "Asier" (Basque)
    "Assets.CITIZEN_NAME_MALE:50": "Leonardo",     # dup of idx17 "Iván"
    "Assets.CITIZEN_NAME_MALE:62": "Ezequiel",     # was "Yeray" (Canary)
    "Assets.CITIZEN_NAME_MALE:65": "Emilio",       # was "Aitor" (Basque)
    "Assets.CITIZEN_NAME_MALE:74": "Renato",       # was "Mikel" (Basque)
    "Assets.CITIZEN_NAME_MALE:75": "Facundo",      # was "Jordi" (Catalan)
    "Assets.CITIZEN_NAME_MALE:76": "Bautista",     # was "Borja" (Spain-only)
    "Assets.CITIZEN_NAME_MALE:82": "Ariel",        # was "Xosé" (Galician)
    "Assets.CITIZEN_NAME_MALE:98": "Thiago",       # was "Jonay" (Canary)

    "Assets.CITIZEN_NAME_FEMALE:37": "Ximena",     # was "Laia" (Catalan)
    "Assets.CITIZEN_NAME_FEMALE:59": "Camila",     # was "Amaia" (Basque)
    "Assets.CITIZEN_NAME_FEMALE:64": "Fernanda",   # was "Ainhoa" (Basque)
    "Assets.CITIZEN_NAME_FEMALE:67": "Renata",     # was "Ainara" (Basque)
    "Assets.CITIZEN_NAME_FEMALE:68": "Antonella",  # was "Leire" (Basque)
    "Assets.CITIZEN_NAME_FEMALE:78": "Guadalupe",  # dup of idx28 "Patricia"
    "Assets.CITIZEN_NAME_FEMALE:99": "Micaela",    # was "Yaiza" (Canary)

    "Assets.ANIMAL_NAME_DOG:24": "Bruna",          # dup of idx2 "Linda"

    # --- Street/alley/highway name pool (shared base word list) -------
    # STREET_NAME, ALLEY_NAME and HIGHWAY_NAME are the same underlying
    # 210-word nature/place vocabulary rendered with a different prefix
    # ("Calle"/"Carretera"/"Autopista"). Official es-ES collapsed 5 pairs
    # of distinct EN base words into the same Spanish word, so the fix is
    # applied identically across all three categories at each index.
    "Assets.STREET_NAME:130": "Calle de la Ribera",       # was dup of idx15 "Arroyo" (EN: Brookside)
    "Assets.ALLEY_NAME:130": "Carretera de la Ribera",
    "Assets.HIGHWAY_NAME:130": "Autopista de la Ribera",
    "Assets.STREET_NAME:194": "Calle del Pacanal",         # was dup of idx52 "Pacana" (EN: Pecanwood)
    "Assets.ALLEY_NAME:194": "Carretera del Pacanal",
    "Assets.HIGHWAY_NAME:194": "Autopista del Pacanal",
    "Assets.STREET_NAME:176": "Calle del Nogalar",         # was dup of idx104 "Nogal" (EN: Hickorywood)
    "Assets.ALLEY_NAME:176": "Carretera del Nogalar",
    "Assets.HIGHWAY_NAME:176": "Autopista del Nogalar",
    "Assets.STREET_NAME:209": "Calle del Sauzal",          # was dup of idx106 "Sauce" (EN: Willowbrook)
    "Assets.ALLEY_NAME:209": "Carretera del Sauzal",
    "Assets.HIGHWAY_NAME:209": "Autopista del Sauzal",
    "Assets.STREET_NAME:206": "Calle Zarzosa",             # was dup of idx127 "Zarzal" (EN: Thornbury)
    "Assets.ALLEY_NAME:206": "Carretera Zarzosa",
    "Assets.HIGHWAY_NAME:206": "Autopista Zarzosa",

    # --- Bridge/dam name pool (shared base word list) ------------------
    # Same pattern: BRIDGE_NAME and DAM_NAME share one 210-word list, and
    # official es-ES collapsed 2 pairs of distinct EN base words together.
    "Assets.BRIDGE_NAME:167": "Puente de la Corona",   # was dup of idx26 "Real" (EN: Kingsley)
    "Assets.DAM_NAME:167": "Presa de la Corona",
    "Assets.BRIDGE_NAME:127": "Puente de la Rada",     # was dup of idx116 "Ensenada" (EN: Carlingford)
    "Assets.DAM_NAME:127": "Presa de la Rada",

    # --- Chirper review -------------------------------------------------
    # Two classes of issue found reviewing the Chirper feed (341 entries):
    #
    # (1) Regionalisms hidden inside CamelCase hashtags. The global WORD_MAP
    # substitution is \b-bounded, so it never matches a word glued directly
    # to the next one with no separator (e.g. "AparcamientoDeBicis" has no
    # boundary between "Aparcamiento" and "De"). Confirmed only 4 such
    # leaks exist in the whole file, all here.
    "Chirper.BIKE_NO_PARKING:1": "¡Las autoridades de la ciudad tendrían que tener como prioridad hacer sitios para estacionar las bicicletas! #EstacionamientoDeBicis",
    "Chirper.BIKE_NO_PARKING:2": "¡Yo creo que la gente usaría más la bici y los patinetes si tuviera dónde estacionarlos! #DóndeEstacionar",
    "Chirper.BIKES_ROADS:1": "¡Fuera bicicletas de nuestras carreteras! #ElAsfaltoParaLosAutos",
    "Chirper.BIKES_ROADS:2": "Estoy hasta la coronilla de ciclistas. La ciudad tiene que hacer algo al respecto, que tienen las carreteras acaparadas. Igual poner carriles bici. Y cuanto más lejos de mi auto, mejor. #JusticiaParaLosAutos",

    # (2) Genuine vosotros conjugations that slipped through (verb endings
    # and imperatives aren't word-substitutable the way nouns are, so the
    # WORD_MAP approach can't catch these - each is a manual grammar fix).
    # This directly contradicts the mod's own advertised "ustedes instead
    # of vosotros" feature, so worth fixing wherever found. Confirmed via a
    # full-file regex sweep for -áis/-éis endings and vuestro/a(s) that
    # these are the only 9 genuine hits (everything else was a false
    # positive from nouns like "baterías"/"tuberías" coincidentally
    # containing "erías").
    "Chirper.BRAND_RENTED_STORE:2": "¡Hoy abrimos a lo grande! Nos encuentran en {LINK_1}. #BuscamosPersonal",
    "Chirper.BRAND_RENTED_STORE:6": "Asiduos y nuevos clientes, nos encuentran en {LINK_1}.",
    "Chirper.BRAND_RENTED_FACTORY:9": "¡Hoy abrimos a lo grande! Nos encuentran en {LINK_1}. #ilusión #novedad #oportunidades",
    "Chirper.HIGHEST_TEMP_NEG_15:1": "Disfruten del invierno mientras se pueda, ¡que dentro de nada llega el bochorno!",
    "Chirper.BRAND_RENTED_STORE:10": "¡Apuesten por el comercio local! Nuestros clientes son nuestra familia. ¡Vengan a vernos en {LINK_1}! #BuscamosPersonal",
    "Chirper.BRAND_RENTED_OFFICE:4": "¡Echen un ojo a las #ofertas de empleo en nuestras nuevas oficinas de {LINK_1}!",
    "LifePath.CITIZEN_MADE_BABY_COUPLE:0": "¡Miren, {LINK_1} y yo vamos a tener un bebé! Se llamará {LINK_2}.",
    "LifePath.CITIZEN_MADE_BABY_COUPLE:4": "¡Miren! ¡{LINK_1} y yo hemos tenido un bebé! Se llamará {LINK_2}.",

    # (3) Idioms and interjections specific to Spain, unfamiliar or (in one
    # case) actively misleading for a Latin American audience.
    "Chirper.BIKE_NO_PARKING:0": "Uy, cómo me gustaría moverme en #bici por la ciudad, pero es que no tengo dónde estacionarla.",  # "Buah" is a Spain-only interjection
    "Chirper.BIKEBAN:4": "¡Rayos! ¡Y yo que iba a llevar la bici al taller a que le dieran la puesta a punto de este año! #bicicletas #restricción #política",  # "Jolín" is a Spain-only interjection
    "Chirper.BIKES_ROADS:3": "¡¿Cómo voy a conducir a toda velocidad si tengo que ir esquivando ciclistas que van a paso de tortuga?!",  # "a toda pastilla" is a Spain-only idiom
    "Chirper.BIKE_NO_PARKING:3": "¡Ay, por favor! ¿Tanto cuesta poner un par de soportes para bicicletas? #SoportesParaBicicletas",  # "Venga ya" is a Spain-only interjection
    "Chirper.BRAND_RENTED_OFFICE:8": "¡Hemos abierto unas #oficinas nuevas en {LINK_1} que son una maravilla! Echen un vistazo a nuestras #OfertasDeEmpleo.",  # "la pera limonera" is a Spain-only idiom, plus vosotros fix
    # "birria" is a beloved traditional dish in Mexico and Central America
    # (a slow-cooked meat stew) - using it here to mean "garbage/junk" (the
    # Spain-only colloquial sense) risks reading as a confusing or even
    # unintentionally funny false friend for a large share of this mod's
    # audience.
    "Chirper.UNRELIABLE_POST_SERVICE:0": "¡Otro paquete que tarda siglos en llegarme! Vaya porquería de servicio de #correos tiene esta ciudad.",

    # --- LifePath review -------------------------------------------------
    # Same three issue classes found reviewing all 130 LifePath entries.
    #
    # "curro" (Spain-only slang for "job") has no single Latin American
    # equivalent that works region-wide (chamba in Mexico, laburo in
    # Argentina, pega in Chile...), so the safe neutral choice is the plain
    # word "trabajo", understood everywhere without sounding foreign.
    "LifePath.CITIZEN_BECAME_UNEMPLOYED:0": "Perdí mi trabajo en {LINK_1}. ¿Alguien me recomienda un sitio mejor?",
    "LifePath.CITIZEN_BECAME_UNEMPLOYED:1": "Me quedé sin trabajo. Me han echado de {LINK_1}. Necesito un #trabajo nuevo.",
    "LifePath.CITIZEN_BECAME_UNEMPLOYED:4": "Guau. No me lo esperaba. {LINK_1} dio por finalizado mi contrato. Me he quedado sin #trabajo de la nada.",
    "LifePath.CITIZEN_STARTED_WORKING:0": "¡Hala, mi nuevo trabajo en {LINK_1} es #increíble!",
    "LifePath.CITIZEN_STARTED_WORKING:3": "Creo que esto va a ir de maravilla. Tengo un nuevo trabajo en {LINK_1}",
    # "pasma" (Spain-only slang for "the cops") and "chirona" (Spain-only
    # slang for "jail/the clink") are both unfamiliar in Latin America.
    "LifePath.CITIZEN_GOT_ARRESTED:4": "Iba muy lento. #mehapilladolapoli",
    "LifePath.CITIZEN_SENTENCED_TO_PRISON:2": "Agg, me van a #encerrar en la cárcel. ¡Mándenme paquetes de ayuda, porfi!",
    # "¡Toma ya!" and "ahora a otra cosa, mariposa" are both idioms
    # strongly identified with Spain and not used in Latin America.
    "LifePath.CITIZEN_GRADUATED:1": "¡Genial, ya tengo el graduado en mis manos! ¡Mi {LINK_1} fue un buen lugar para estudiar, ahora a otra cosa!",
    "LifePath.CITIZEN_MOVED_HOUSE:2": "Abran paso a mi camión de mudanzas, ¡voy a vivir en {LINK_1}!",  # was vosotros "Abrid"
    # Also fixes a grammar slip in the official source: "me hecho" is
    # missing "he" (should be "me he hecho").
    "LifePath.CITIZEN_GOT_INJURED_BY_EVENT:3": "Creo que me he hecho mucho daño. ¡Envíen #ayuda!",  # was vosotros "Enviad"
    "LifePath.CITIZEN_STARTED_WORKING:4": "¡He cumplido mi sueño de trabajar con {LINK_1}! ¡Deséenme #suerte!",  # was vosotros "Deseadme"

    # --- Achievements review ---------------------------------------------
    # "¡Patata!" is the Spain-only equivalent of English "Cheese!" said
    # when taking a photo; the widely recognized Latin American equivalent
    # is "¡Whisky!".
    "Achievements.TITLE[Snapshot]": "¡Whisky!",
    # "Os doy la bienvenida" is vosotros; missed by earlier regex sweeps
    # because it's "os" + verb rather than a verb ending in -áis/-ad.
    "Achievements.TITLE[WelcomeOneandAll]": "¡Les doy la bienvenida a todos!",
    # Official es-ES mistranslation: "Las cosas no se buscan" doesn't mean
    # anything in Spanish and loses the EN pun ("Things Are Not Looking
    # Up" for a rat infestation, i.e. things are getting worse, not
    # better). Replaced with an idiom that actually reads naturally and
    # keeps the "getting worse" sense.
    "Achievements.TITLE[ThingsAreNotLookingUp]": "Las cosas se ponen feas",

    # Official es-ES typo: "tensíon" instead of "tensión".
    "Notifications.TITLE[Powerline Not Connected]": "Cable de alta tensión no conectado",

    # Official es-ES grammar bug: "Los convertidor" is missing the plural.
    "Progression.NODE_DESCRIPTION[WaveEnergyConverterNode]": "Los convertidores de energía de las olas usan el movimiento de las olas para generar electricidad.",

    # Easter egg quoting L'Oréal's "Because you're worth it" slogan. The
    # official es-ES translation uses Spain's ad tagline ("Porque tú lo
    # vales"); the Latin American version of the same campaign is "Porque
    # yo lo valgo" (first person), the phrase actually recognized there.
    "Progression.XP_REASON[Unknown]": "Porque yo lo valgo",

    # Consistency fix: this entry said "Escuela secundaria" while the two
    # sibling keys in the same EducationInfoPanel.* group (Availability,
    # Students) already read "liceo" via the contextual instituto->liceo
    # pass - that pass only catches the word "instituto", and the official
    # es-ES source happened to phrase this one specific entry differently.
    "EducationInfoPanel.EDUCATION_LEVEL[High School]": "Liceo",

    # Official es-ES gaps: left untranslated (identical to en-US).
    "SubServices.NAME[Fences]": "Vallas",
    "Toolbar.BRUSH_TYPE": "Tipo de pincel",

    # Official es-ES duplication bug: "un nuevo nodo nuevo" repeats "nuevo"
    # (EN source: "Insert a new node here", only one "new").
    "Tools.INFO[InsertNode]": "Inserta un nuevo nodo aquí",

    # Official es-ES bugs in the same paragraph: "contaminació" is missing
    # the final "n", and "por viviendo" (a gerund, nonsensical here) should
    # be "por vivienda" ("per household", matching the en-US source).
    "Glossary.SECTION_CONTENT[BuildingLevels]": "Cada edificio zonificado tiene un nivel entre el 1 y el 5.  **El nivel afecta a la funcionalidad y el alquiler del edificio.** El alquiler se utiliza para pagar el mantenimiento del edificio y cualquier dinero restante se utiliza para mejorar el edificio, es decir, para subirlo de nivel.\r\n\r\n**Los edificios con un nivel más alto consumen menos y producen menos residuos.** El consumo del agua y la electricidad por vivienda o por recurso producido o vendido es más bajo. El edificio genera menos basura y contaminación. Los edificios industriales de mayor nivel también tienen una producción más eficiente.\r\n\r\n**Los edificios de más nivel también son diferentes a nivel visual** de sus homólogos de menor nivel.",

    # Official es-ES bug: missing space between "médica**" and "o el".
    "Glossary.SECTION_CONTENT[DiseaseControlandResearch]": "Para disponer de una atención sanitaria más avanzada, puedes desbloquear el **instituto de investigación médica** o el **centro de control de enfermedades** en el **árbol de desarrollo**. Estas instalaciones estudian distintos métodos para mejorar la salud de los ciudadanos. \r\n",

    # Official es-ES bug: duplicated period at the end.
    "Glossary.SECTION_CONTENT[FishingandOpenWaterFishFarming]": "**La industria piscícola en mar abierto engloba dos tipos de zona: zonas de pesca y zonas de piscifactoría de mar abierto.**\r\n\r\nLas zonas de pesca son zonas donde los pescadores pueden atrapar peces. Las piscifactorías de mar abierto son series de jaulas y redes en las que se crían peces.\r\n\r\nPuedes usar una única forma de producción de pescado o combinar ambas como prefieras.",

    # Official es-ES bug: the sentence is genuinely cut off mid-list. EN
    # source lists three types (Inland Fish Farming, Open Water Fish
    # Farming, Open Water Fishing) but the ES translation stops after
    # naming only the first one, dangling on an open "**" and no closing
    # punctuation. Completed using the terminology already used
    # consistently elsewhere in the Glossary for the other two types.
    "Glossary.SECTION_CONTENT[FishFarming]": "La **piscifactoría** es un tipo de especialización industrial. Puede atender a tres tipos: la **piscifactoría terrestre**, la **piscifactoría de mar abierto** o la **pesca de mar abierto**.",

    # Official es-ES bug: says "tranvías" (trams) throughout, but this entry
    # is about subway tracks - EN source says "trains" both times.
    "Glossary.SECTION_CONTENT[SubwayTracks]": "**Las vías de metro pueden ser de sentido único o doble**.\r\n\r\n**La vía de sentido único tiene un solo conjunto de raíles que lleva a los trenes en una dirección.** Es útil en las zonas estrechas.\r\n\r\n**La vía doble tiene dos conjuntos de raíles por las que circulan trenes en direcciones opuestas.** Es una forma cómoda de construir una red de metro bidireccional de una vez.\r\n\r\nLas vías de metro pueden colocarse en distintos niveles de elevación, por lo que puedes construir distintas líneas que se crucen bajo tierra. También puedes construir vías en la superficie para dar acceso a carreteras y edificios. ",

    # Official es-ES bug: missing space between "peces.**" and "Cuando".
    "Glossary.SECTION_CONTENT[OpenWaterFishFarmingArea]": "**Una piscifactoría de mar abierto es una serie de jaulas y redes en las que se crían peces.** Cuando una empresa se ha instalado en el edificio central, los barcos pesqueros acudirán a recoger el pescado producido.\r\n\r\nPuedes construir la zona de cría en cualquier zona de agua. La zona de cría no requiere una concentración de peces en el agua.\r\n\r\nUn círculo grande representa la distancia del edificio central a la que puedes construir la piscifactoría. Un círculo pequeño en torno a la zona inicial representa el tamaño de la zona que puedes definir para las jaulas y redes de cría.\r\n\r\n**A un lado de la zona inicial hay un punto de conexión para una vía acuática. La forma de caja es la zona de cría, que puedes extender y definir con cualquier forma.** No puedes construir tu zona de cría por encima del punto de conexión y las vías acuáticas no pueden atravesar la zona de cría, así que asegúrate de dejar sitio para conectar la vía acuática.\r\n\r\n**Construye tu piscifactoría donde quieras en el agua y define la zona de cría.** La zona de cría se define colocando nodos en cualquier forma que quieres y después finaliza la zona seleccionando el extremo opuesto de la zona.\r\n\r\n<image:Media/Game/Glossary/FishingArea.png>",

    # Official es-ES bug: duplicated period after the closing "**".
    "Glossary.SECTION_CONTENT[Police]": "Los delitos son una de las desafortunadas consecuencias de formar una comunidad. \r\n\r\n**El fin de las fuerzas de la ley es evitar los delitos y arrestar a criminales.**",

    # Official es-ES bug: missing leading "P" ("lataforma" instead of
    # "Plataforma").
    "Glossary.SECTION_TITLE[CompliantTowerOilPlatform]": "Plataforma petrolera de torre flexible",

    # Cosmetic: stray leading space (also present in en-US, but harmless to
    # clean up here).
    "Glossary.SECTION_TITLE[HistoricalBuildings]": "Edificios históricos",

    # Official es-ES bug: this section's title says "Coches patrulla"
    # (Patrol Cars), but its content (SECTION_CONTENT[PoliceStations]) is
    # entirely about police stations/headquarters, matching the EN title
    # "Police Stations". The title doesn't match its own content.
    "Glossary.SECTION_TITLE[PoliceStations]": "Comisarías de policía",

    # Official es-ES grammar bug: "de las datos" should be "de los datos"
    # ("datos" is masculine).
    "Glossary.SECTION_TITLE[ProductionDataSourceandProduct]": "Fuentes y productos de los datos de producción",

    # Official es-ES gap: left completely untranslated (identical to en-US).
    "Glossary.SECTION_TITLE[SimulationPauseandSpeed]": "Pausa y velocidad de simulación\r\n",

    # Consistency fix: every other Glossary tab uses "y" for "and"
    # ("Atención sanitaria y funeraria", "Parques y entretenimiento"...);
    # this one alone used "&".
    "Glossary.TAB[UtilitiesTab]": "Electricidad y agua",

    # Official es-ES bug: stray trailing period on a short property label
    # (EN: "Brightness", no punctuation; every sibling label here is
    # similarly punctuation-free).
    "PhotoMode.PROPERTY_TITLE[ShadowsMidtonesHighlights]": "Brillo",

    # Official es-ES bug: ends with a comma instead of a period.
    "EditorTutorials.DESCRIPTION[Categories]": "Todos los objetos disponibles se encuentran también divididos en categorías en el menú.",

    # Official es-ES bug: a stray period mid-list breaks the sentence into
    # a fragment ("...carreteras. semáforos y paradas..." - lowercase after
    # a period). EN source is one flowing sentence; fixed by using a comma
    # to continue the list, matching the EN structure.
    "EditorTutorials.DESCRIPTION[Theme]": "**Seleccionar una temática para tu mapa determinará el estilo por defecto de los objetos del juego.**\r\n\r\nEl estilo de los objetos como carreteras y sus adhesivos, farolas y árboles junto a las carreteras, semáforos y paradas de autobús. Temática por defecto para las zonas y los edificios emblemáticos.",

    # --- Copy-paste bugs found via a full-file duplicate-value sweep -----
    # (group identical ES values, flag groups whose EN sources differ).
    #
    # "FireStation01 Garage Extension" reused the text for FireHouse01
    # (translated "Estación de bomberos") instead of matching its own base
    # building FireStation01 (translated "Parque de bomberos" throughout
    # the rest of the file).
    "Assets.NAME[FireStation01 Garage Extension]": "Ampliación de garaje de parque de bomberos",

    # "College01 Extension Wing" reused the text for University01
    # ("Universidad") instead of matching its own base building College01
    # (translated "Escuela superior" throughout the rest of the file).
    "Assets.NAME[College01 Extension Wing]": "Ala complementaria de escuela superior",

    # --- More copy-paste/inconsistency bugs, confirmed against the
    # entries' own established sibling translations (and cross-checked
    # against pt-BR/fr-FR/it-IT/de-DE where useful) ------------------
    #
    # The "quote" key (') wrongly reused the "backquote" key's (`)
    # translation. Every other locale (pt-BR "Aspas", fr-FR "Guillemet",
    # it-IT "Virgolette", de-DE "Anfuhrungszeichen") gives the quote key
    # its own distinct word instead of reusing the grave-accent term.
    "Options.INPUT_CONTROL[Keyboard.quote]": "Comilla",

    # "Steel Trade" wrongly reused "Metals Trade"'s text. "Steel" is
    # translated "Acero" consistently everywhere else in the file
    # (including StatisticsPanel.STAT_TITLE[TradeSteel], the OTHER
    # label for this very same statistic).
    "Statistics.STATISTIC[TradeSteel]": "Comercio de acero",

    # "Ore Trade" wrongly reused "Mineral Trade"'s text (plural
    # "minerales"). "Ore" is translated as singular "Mineral"
    # consistently everywhere else in the file (including
    # StatisticsPanel.STAT_TITLE[TradeOre], the OTHER label for this
    # very same statistic).
    "Statistics.STATISTIC[TradeOre]": "Comercio de mineral",

    # --- Untranslated-content sweep (ES==EN byte-for-byte), cross-
    # checked against pt-BR/fr-FR/it-IT to separate genuine gaps from
    # words that are legitimately identical in Spanish (Taxi, Radio,
    # Color, Textiles, General, country names that coincide with their
    # English spelling, etc. - all left untouched) --------------------
    #
    # The official es-ES source left the Bermuda entry as the bare
    # English singular. Every other similar collective-name territory
    # in this SAME file already gets the standard Spanish "-s" exonym
    # (ISO.COUNTRY[PH] "Philippines"->"Filipinas", ISO.COUNTRY[MV]
    # "Maldives"->"Maldivas"), so "Bermuda" is an isolated miss of that
    # established in-file convention, not a deliberate choice.
    "ISO.COUNTRY[BM]": "Bermudas",
}

# Shop/brand-name entries the official es-ES source left completely
# untranslated (byte-identical to en-US) - confirmed as genuine gaps (not
# intentionally-kept invented brand names) by cross-checking against
# pt-PT, which actively translates every one of these while leaving the
# ones that really are meant to stay untranslated (Aivatsu, BevPop,
# signature building names, etc.) untouched, exactly like es-ES already
# does for those. Loaded from a side file for readability given the size.
import json as _json
import os as _os
_SHOP_NAMES_PATH = _os.path.join(
    _os.path.dirname(_os.path.abspath(__file__)), "shop_name_translations.json"
)
with open(_SHOP_NAMES_PATH, encoding="utf-8") as _f:
    EXACT_OVERRIDES.update(_json.load(_f))

# Sort keys longest-first so e.g. "aparcamientos" is tried before "aparcamiento"
ordered_keys = sorted(WORD_MAP.keys(), key=len, reverse=True)
pattern = re.compile(
    r"\b(" + "|".join(re.escape(k) for k in ordered_keys) + r")\b",
    re.IGNORECASE,
)


def match_case(replacement: str, original: str) -> str:
    if original.isupper():
        return replacement.upper()
    if original[0].isupper():
        return replacement[0].upper() + replacement[1:]
    return replacement


def repl(m: re.Match) -> str:
    original = m.group(0)
    key = original.lower()
    replacement = WORD_MAP.get(key)
    if replacement is None:
        # shouldn't happen, but fall back safely
        return original
    return match_case(replacement, original)


def transform(value: str) -> str:
    return pattern.sub(repl, value)


def instituto_repl(m: re.Match) -> str:
    original = m.group(0)
    replacement = "liceos" if original.lower() == "institutos" else "liceo"
    return match_case(replacement, original)


def solar_repl(m: re.Match) -> str:
    original = m.group(0)
    replacement = "lotes" if original.lower() == "solares" else "lote"
    return match_case(replacement, original)


with open(SRC, encoding="utf-8") as f:
    data = json.load(f)

changed = 0
instituto_changed = 0
out = {}
for k, v in data.items():
    if isinstance(v, str):
        nv = transform(v)
        if HIGH_SCHOOL_KEY_PATTERN.search(k):
            nv2 = INSTITUTO_PATTERN.sub(instituto_repl, nv)
            if nv2 != nv:
                instituto_changed += 1
            nv = nv2
        if k in SOLAR_LOT_KEYS:
            nv = SOLAR_PATTERN.sub(solar_repl, nv)
        if k == "Infoviews.INFOMODE_TOOLTIP[Citizen Age]":
            # Orphan "*educación**" (single opening, double closing) ->
            # "**educación**", matching the EN source's consistent bolding
            # of health/education/work.
            nv = nv.replace("*educación**", "**educación**")
        if k == "Tutorials.DESCRIPTION[CargoTrainTutorialMakeRoute]":
            nv = nv.replace(
                "forma un bucle.\r\n\r\n**Completa",
                "forma un bucle.**\r\n\r\n**Completa",
            )
        if k == "Tutorials.DESCRIPTION[CargoAirlineTutorialConnectingRoute]":
            # Stray "**" after "panel de mejoras." - EN doesn't bold that
            # sentence at all.
            nv = nv.replace(
                "panel de mejoras.**\r\n\r\n**A continuación",
                "panel de mejoras.\r\n\r\n**A continuación",
            )
        if k == "EditorTutorials.DESCRIPTION[EditorPhotoModeTutorialHideUI]":
            # Full rewrite: bold markers were scattered wrong across 3
            # spots at once (missing close, extra open+close on a
            # sentence EN doesn't bold, marker landing after the tag
            # instead of before it).
            nv = (
                "**Presiona el botón Ocultar interfaz, y se ocultarán "
                "todos los iconos, paneles y notificaciones, incluido el "
                "panel del modo foto.**\r\n\r\nEsta herramienta te "
                "permite pulir la composición de tu foto sin estorbos a "
                "la vista.\r\n\r\n**Con la interfaz oculta, puedes hacer "
                "una foto presionando** "
                "<inputAction:Photo mode/Take Photo>.\r\n\r\n**Vuelve a "
                "la vista normal con** <inputAction:Tool/Cancel[1]>."
            )
        if k == "EconomyPanel.LOAN_PAGE_DESCRIPTION":
            # ayuntamiento (masc.) -> municipalidad (fem.): fix the
            # article the word-map swap left mismatched.
            nv = nv.replace("un **municipalidad**", "una **municipalidad**")
        if k == "EconomyPanel.SERVICE_BUDGET_SLIDER_DESCRIPTION[Police & Administration]":
            nv = nv.replace("el municipalidad", "la municipalidad")
        if k == "Progression.NODE_DESCRIPTION[CityHallNode]":
            nv = nv.replace("El municipalidad", "La municipalidad")
        if k in (
            "SelectedInfoPanel.TOOLTIP[ProfitabilitySectionCompany]",
            "SelectedInfoPanel.TOOLTIP[ProfitabilitySectionDistrict]",
        ):
            # Orphan closing "**" with no matching opener - a markdown
            # bug in the official source (also present in pt-PT, so
            # likely inherited from a shared translation pass). The EN
            # source doesn't bold this phrase at all, so the cleanest
            # fix is dropping the stray marker rather than guessing
            # where an opening ** was meant to go.
            nv = nv.replace("ingresos** y su riqueza", "ingresos y su riqueza")
        if k in EXACT_OVERRIDES:
            nv = EXACT_OVERRIDES[k]
        # Safety net: the official es-ES source has several entries with a
        # stray trailing space (e.g. "Tilo ", "Interruptrón "). A handful were
        # caught and fixed individually above via EXACT_OVERRIDES, but a
        # global strip here catches any not yet spotted during line-by-line
        # review, with no risk since a trailing space is never meaningful in
        # an asset display name.
        if nv.endswith(" "):
            nv = nv.rstrip(" ")
        if nv != v:
            changed += 1
        out[k] = nv
    else:
        out[k] = v

with open(DST, "w", encoding="utf-8") as f:
    json.dump(out, f, ensure_ascii=False, indent=2, sort_keys=False)

print(f"Total entries: {len(out)}")
print(f"Entries changed by regional substitution: {changed}")
print(f"Entries changed by contextual 'instituto'->'liceo' pass: {instituto_changed}")
