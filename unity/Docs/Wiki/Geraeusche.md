# Geräusche

Alle Geräusche des Spiels auf einen Blick: ✅ ist eingebaut, ❌ fehlt noch. Stand 13.12.2026: **54 Geräusche vorhanden** (96 Dateien, 8,2 MB), **31 fehlen**. Die Vorgaben sind englische Beschreibungen für die ElevenLabs-Geräuscherzeugung (Modell `eleven_text_to_sound_v3`, Flow „Stämme – Geräusche“); „Loop“ heißt nahtlos wiederholbar.

## So klingt das Spiel

`Geraeusche.cs` hängt am Sammeltest (gebaut von `GeraeuscheBauer`) und spielt alles als 2D-Klang, ohne Raumposition:

- **Umgebung:** je Jahreszeit eine Tag- und eine Nachtschleife. Hörbar ist nur die laufende Jahreszeit; Tag und Nacht blenden mit dem Tageslicht ineinander, Regen dämpft die Umgebung um bis zu 60 %.
- **Wetter:** Wind, Sturm, Regen, Starkregen und Schneetreiben folgen `Wetter.Windstaerke`, `Niederschlag`, Zustand und Jahreszeit (Regenquelle im Winter stumm, dafür Schneetreiben; Starkregen nur im Gewitter, Sturm löst den Wind ab).
- **Donner:** `Gewitter` spielt die Aufnahmen `Donner_nah` (unter 90 m) und `Donner_fern`, um die Schalllaufzeit verzögert und leiser mit der Entfernung. Fehlen die Clips, erzeugt es den Donner wie früher aus Rauschen.
- **Auswahl:** wechselt das erste gewählte Ziel, spielt ein kurzer Laut: Mann, Frau oder Kind (bis 11 Jahre), die Tierart oder das Ding. Die Fassungen wechseln sich ab.
- **Tierrufe** (seit 13.12.2026, `Tierrufe.cs`): wilde Tiere rufen tags und nachts – Wolf heult, Rudel, Höhlenbär brüllt, Mammut trompetet, Hirsch röhrt, Gänse ziehen. Jeder Ruf hat ein Gewicht nach Tageszeit und Jahreszeit (Tabelle unten) und einen mittleren Abstand; der Zeitpunkt wird zufällig gezogen (exponentiell, Spielzeit), mindestens 6 s zwischen zwei Rufen. Der Ruf kommt **3D aus einem Tier seiner Art** (6 Quellen, die dem Tier folgen, logarithmisch leiser bis 260 m); gibt es keins und ist der Ruf ein Fernruf, klingt er leise (35 %) von weit her. Jungtiere rufen nicht. Beginnt ein Raubtier zu jagen, ruft es sofort (Wolf heult, sonst Bär), 0,7 s später bellt der Hund.
- **Lautstärke einstellen:** der Steinknopf oben rechts öffnet das [[Oberflaeche|Einstellungsfenster]] mit Reglern für Gesamt, Umgebung, Wetter, Tierrufe, Donner und Auswahllaute; die Werte bleiben gespeichert.
- **Überblendung:** 0,5 Lautstärke je Sekunde; stumme Schleifen pausieren. Schleifen beginnen an zufälliger Stelle.

| Lautstärke (`Gestaltung`) | Wert |
|---|---|
| Gesamt | 1,0 |
| Umgebung | 0,55 |
| Wetter | 0,7 |
| Auswahl | 0,8 |
| Donner (`Gewitter.Lautstaerke`) | 0,9 |
| Tierrufe (`Tierrufe.Lautstaerke`) | 0,8 |

Alle Werte sind Vorgaben; im Spiel stellt sie das Einstellungsfenster ein (PlayerPrefs `Staemme.Ton.Gesamt`, `…Umgebung`, `…Wetter`, `…Tiere`, `…Donner`, `…Auswahl`). Gesamt wirkt auf alles, auch auf Donner und Tierrufe.

### Tierrufe: wann wer ruft

Gewicht = (Tag × Tageslicht + Nacht × (1 − Tageslicht)) × Jahreszeit; Jahreszeiten Frühling, Sommer, Herbst, Winter. „Fern“: auch ohne Tier in der Nähe leise hörbar.

| Ruf | Tiere | Tag | Nacht | Jahreszeit | Abstand (s) | Fern |
|---|---|---|---|---|---|---|
| Wolf_heult | Wolf | 0,15 | 1 | 1 / 1 / 1 / 1,3 | 70 | ja |
| Wolfsrudel | Wolf | 0,05 | 0,6 | 0,8 / 0,6 / 1 / 1,5 | 150 | ja |
| Baer | Höhlenbär | 0,6 | 0,5 | Winterruhe 0,1 | 120 | ja |
| Mammut | Mammut | 1 | 0,4 | – | 110 | ja |
| Hirsch | Hirsch, Riesenhirsch | 0,5 | 1 | 0,2 / 0,3 / **1,5** (Brunft) / 0,2 | 100 | ja |
| Rentier | Rentier | 1 | 0,3 | – | 90 | nein |
| Pferd | Wildpferd | 1 | 0,3 | – | 90 | nein |
| Wildschwein | Wildschwein | 0,5 | 1 | – | 80 | nein |
| Hund | Hund | 0,6 | 0,4 | – | 120 | nein |
| Adler | Steinadler | 1 | 0 | Winter 0,6 | 90 | ja |
| Gaense | Gans | 1 | 0,3 | 1,5 / 0,3 / 1,5 / 0 (Zug) | 120 | ja |
| Enten | Ente | 1 | 0,3 | Winter 0,3 | 80 | nein |
| Biber | Biber | 0,4 | 1 | Winter 0,2 | 120 | nein |
| Otter | Otter | 0,8 | 0,6 | Winter 0,5 | 120 | nein |

**Aufbereitung** (`unity/Tools/geraeusche.py`, siehe [[Werkzeuge]]): Die ElevenLabs-Fassungen liegen unter `unity/Tools/Geraeusche/elevenlabs/`. Für Schleifen wählt das Skript die Fassung mit dem gleichmäßigsten Pegel (Streuung in 0,5-s-Blöcken, Strafe für Stille), Einzelklänge behalten alle Fassungen, Stille vorn und hinten wird abgeschnitten. Zielpegel: Umgebung −28, Wetter −24, Auswahl −20, Tiere −18, Donner −16 dBFS (RMS der lauten Blöcke), Spitzen höchstens −1 dBFS. Ausgabe Ogg Vorbis nach `Assets/Landschaft/Audio/<Gruppe>/`, Bericht `auswahl.json`. In Unity werden Schleifen gestreamt, kurze Laute beim Laden entpackt.

**Kosten:** 40 Geräusche mit 2–4 Fassungen kosteten rund 1 600 ElevenLabs-Credits, die 14 Tierrufe (je 2 Fassungen, 28 Aufnahmen) 172 Credits. `python3 unity/Tools/geraeusche.py Ruf_` bereitet nur die Tierrufe neu auf.

## Vorhanden

| | Name | Gruppe | Auslöser (Code) | Loop | s | Datei | ElevenLabs-Vorgabe |
|---|---|---|---|---|---|---|---|
| ✅ | Fruehling_Tag | Umgebung | Frühling, Tag: Lautstärke × Tageslicht; Regen dämpft um bis zu 60 % | ja | 20 | `Audio/Umgebung/Fruehling_Tag.ogg` (aus 3. Fassung) | Spring meadow ambience, lively songbirds, distant cuckoo, soft buzzing bees, gentle breeze, no music |
| ✅ | Sommer_Tag | Umgebung | Sommer, Tag: Lautstärke × Tageslicht; Regen dämpft um bis zu 60 % | ja | 20 | `Audio/Umgebung/Sommer_Tag.ogg` (aus 4. Fassung) | Hot summer meadow ambience, chirping grasshoppers and cicadas, few distant birds, still warm air, no music |
| ✅ | Herbst_Tag | Umgebung | Herbst, Tag: Lautstärke × Tageslicht; Regen dämpft um bis zu 60 % | ja | 20 | `Audio/Umgebung/Herbst_Tag.ogg` (aus 1. Fassung) | Autumn forest edge ambience, dry leaves rustling in gusts, crows cawing in the distance, no music |
| ✅ | Winter_Tag | Umgebung | Winter, Tag: Lautstärke × Tageslicht; Regen dämpft um bis zu 60 % | ja | 20 | `Audio/Umgebung/Winter_Tag.ogg` (aus 1. Fassung) | Quiet snowy landscape ambience, thin cold wind, muffled stillness, a single distant crow, no music |
| ✅ | Fruehling_Nacht | Umgebung | Frühling, Nacht: Lautstärke × (1 − Tageslicht); Regen dämpft um bis zu 60 % | ja | 20 | `Audio/Umgebung/Fruehling_Nacht.ogg` (aus 1. Fassung) | Spring night ambience by a pond, croaking frogs, a few crickets, calm, no music |
| ✅ | Sommer_Nacht | Umgebung | Sommer, Nacht: Lautstärke × (1 − Tageslicht); Regen dämpft um bis zu 60 % | ja | 20 | `Audio/Umgebung/Sommer_Nacht.ogg` (aus 4. Fassung) | Warm summer night ambience, dense crickets, occasional distant owl hoot, no music |
| ✅ | Herbst_Nacht | Umgebung | Herbst, Nacht: Lautstärke × (1 − Tageslicht); Regen dämpft um bis zu 60 % | ja | 20 | `Audio/Umgebung/Herbst_Nacht.ogg` (aus 4. Fassung) | Cool autumn night ambience, wind through bare branches, tawny owl calling far away, no music |
| ✅ | Winter_Nacht | Umgebung | Winter, Nacht: Lautstärke × (1 − Tageslicht); Regen dämpft um bis zu 60 % | ja | 20 | `Audio/Umgebung/Winter_Nacht.ogg` (aus 4. Fassung) | Frozen winter night ambience, near silence, faint icy wind, very distant wolf howl, no music |
| ✅ | Wind | Wetter | `Wetter.Windstaerke` 0,15–0,65, weicht dem Sturm | ja | 15 | `Audio/Wetter/Wind.ogg` (aus 3. Fassung) | Steady wind blowing over open grassland and trees, rustling leaves |
| ✅ | Sturm | Wetter | Windstärke über 0,7 | ja | 15 | `Audio/Wetter/Sturm.ogg` (aus 3. Fassung) | Strong gusty storm wind, howling gusts, creaking trees, roaring air |
| ✅ | Regen | Wetter | `Wetter.Niederschlag`, nicht im Winter (im Gewitter leiser unter dem Starkregen) | ja | 15 | `Audio/Wetter/Regen.ogg` (aus 1. Fassung) | Steady rain falling on grass and leather tents, soft even patter |
| ✅ | Starkregen | Wetter | Niederschlag bei `Wetter.Art.Gewitter` | ja | 15 | `Audio/Wetter/Starkregen.ogg` (aus 2. Fassung) | Heavy downpour on grass and hide tents, intense dense rain, splashing |
| ✅ | Schneetreiben | Wetter | Niederschlag im Winter (`Wetter.Schnee`) | ja | 15 | `Audio/Wetter/Schneetreiben.ogg` (aus 1. Fassung) | Blowing snow in cold wind, fine hissing snow, whistling gusts over a snowy plain |
| ✅ | Donner_nah | Donner | `Gewitter`: Einschlag unter 90 m, nach der Schalllaufzeit | nein | 6 | `Audio/Donner/Donner_nah_1…2.ogg` | Close lightning strike, sharp loud crack followed by deep rolling thunder |
| ✅ | Donner_fern | Donner | `Gewitter`: ab 90 m und Wetterleuchten | nein | 7 | `Audio/Donner/Donner_fern_1…3.ogg` | Distant rolling thunder, low long rumble slowly fading |
| ✅ | Mann | Auswahl | Mann ab 12 Jahren gewählt | nein | 1,2 | `Audio/Auswahl/Mann_1…2.ogg` | Short deep male grunt of acknowledgement, 'hm?', close-mic, no words |
| ✅ | Frau | Auswahl | Frau ab 12 Jahren gewählt | nein | 1,2 | `Audio/Auswahl/Frau_1…2.ogg` | Short soft female hum of acknowledgement, 'mm?', close-mic, no words |
| ✅ | Kind | Auswahl | Kind bis 11 Jahre gewählt | nein | 1,2 | `Audio/Auswahl/Kind_1…2.ogg` | Short happy child giggle, close-mic, no words |
| ✅ | Hund | Auswahl | Hund gewählt | nein | 1,2 | `Audio/Auswahl/Hund_1…2.ogg` | Single short friendly dog bark followed by a soft whine |
| ✅ | Wolf | Auswahl | Wolf gewählt | nein | 1,5 | `Audio/Auswahl/Wolf_1…2.ogg` | Low menacing wolf growl, close |
| ✅ | Hirsch | Auswahl | Hirsch gewählt (auch Reh, Elch, Ren, Wisent, Auerochse) | nein | 1,5 | `Audio/Auswahl/Hirsch_1…2.ogg` | Red deer snort and short huff, close |
| ✅ | Wildschwein | Auswahl | Wildschwein gewählt | nein | 1,5 | `Audio/Auswahl/Wildschwein_1…2.ogg` | Wild boar grunting and snuffling, short |
| ✅ | Wildpferd | Auswahl | Wildpferd gewählt | nein | 1,5 | `Audio/Auswahl/Wildpferd_1…2.ogg` | Wild horse short snort and nicker |
| ✅ | Hoehlenbaer | Auswahl | Höhlenbär gewählt (auch Höhlenlöwe, Säbelzahnkatze, Luchs) | nein | 1,8 | `Audio/Auswahl/Hoehlenbaer_1…2.ogg` | Deep powerful bear growl, short and heavy |
| ✅ | Mammut | Auswahl | Mammut gewählt | nein | 2,0 | `Audio/Auswahl/Mammut_1…2.ogg` | Elephant-like mammoth trumpet call, deep and short |
| ✅ | Hase | Auswahl | Hase gewählt | nein | 1,0 | `Audio/Auswahl/Hase_1…2.ogg` | Small hare hopping quickly through dry grass, soft rustle |
| ✅ | Biber | Auswahl | Biber gewählt (auch Otter) | nein | 1,2 | `Audio/Auswahl/Biber_1…2.ogg` | Beaver tail slap on water, splash |
| ✅ | Ente | Auswahl | Ente gewählt | nein | 1,0 | `Audio/Auswahl/Ente_1…2.ogg` | Duck quacking twice on a lake |
| ✅ | Fische | Auswahl | Fische gewählt | nein | 1,0 | `Audio/Auswahl/Fische_1…2.ogg` | Fish jumping out of a river, small splash |
| ✅ | Feuer | Auswahl | Lagerfeuer oder Fackel gewählt | nein | 1,5 | `Audio/Auswahl/Feuer_1…2.ogg` | Short burst of crackling campfire, popping wood |
| ✅ | Zelt | Auswahl | Zelt gewählt | nein | 1,0 | `Audio/Auswahl/Zelt_1…2.ogg` | Leather tent flap pushed aside, soft hide rustle |
| ✅ | Laubbaum | Auswahl | Laubbaum gewählt | nein | 1,5 | `Audio/Auswahl/Laubbaum_1…2.ogg` | Leafy tree branches rustling in a short gust |
| ✅ | Nadelbaum | Auswahl | Nadel-, Mammut- oder Totbaum gewählt | nein | 1,5 | `Audio/Auswahl/Nadelbaum_1…2.ogg` | Tall pine tree trunk creaking softly, needles swishing |
| ✅ | Strauch | Auswahl | Beerenstrauch, Kraut, Farn, Pilze, Schilf, Seerosen gewählt | nein | 1,0 | `Audio/Auswahl/Strauch_1…2.ogg` | Hand brushing through a leafy bush, short rustle |
| ✅ | Fels | Auswahl | Fels, Stein, Feuerstein, Kiesel gewählt | nein | 1,0 | `Audio/Auswahl/Fels_1…2.ogg` | Two stones knocked together, sharp dry clack |
| ✅ | Wasser | Auswahl | Wasserstelle, Fischplatz, Einbaum gewählt | nein | 1,2 | `Audio/Auswahl/Wasser_1…2.ogg` | Hand dipping into a stream, short water splash and trickle |
| ✅ | Holz | Auswahl | Holzstapel, Totholz, Baumstumpf, Trockengestell gewählt | nein | 1,0 | `Audio/Auswahl/Holz_1…2.ogg` | Knock on a stack of dry logs, hollow wooden thunk |
| ✅ | Vorratsgrube | Auswahl | Vorratsgrube gewählt | nein | 1,2 | `Audio/Auswahl/Vorratsgrube_1…2.ogg` | Woven basket lid lifted, dry earth and wicker rustle |
| ✅ | Heilig | Auswahl | Totem, Steinkreis, Opferstein, Monolith, Höhlenmalerei gewählt | nein | 2,0 | `Audio/Auswahl/Heilig_1…2.ogg` | Single deep frame drum hit with long soft resonance |
| ✅ | Sonst | Auswahl | alles andere gewählt | nein | 0,5 | `Audio/Auswahl/Sonst_1…2.ogg` | Short soft wooden click, two sticks tapped |
| ✅ | Ruf_Wolf_heult | Tiere | `Tierrufe`: Wolf, vor allem nachts; Raubtier beginnt zu jagen | nein | 5 | `Audio/Tiere/Ruf_Wolf_heult_1…2.ogg` | Lone wolf howling far away in open wilderness, long mournful howl with natural echo, outdoor, no music, no other animals |
| ✅ | Ruf_Wolfsrudel | Tiere | `Tierrufe`: Wolf, nachts, im Winter öfter | nein | 6 | `Audio/Tiere/Ruf_Wolfsrudel_1…2.ogg` | Wolf pack howling together far away in the wilderness, several overlapping howls, natural echo, outdoor, no music |
| ✅ | Ruf_Baer | Tiere | `Tierrufe`: Höhlenbär; jagender Bär | nein | 4 | `Audio/Tiere/Ruf_Baer_1…2.ogg` | Cave bear roaring in the distance, deep powerful growling roar echoing through a valley, outdoor, no music |
| ✅ | Ruf_Mammut | Tiere | `Tierrufe`: Mammut, tags | nein | 4 | `Audio/Tiere/Ruf_Mammut_1…2.ogg` | Woolly mammoth trumpeting loudly in the distance, elephant-like trumpet call echoing across open steppe, outdoor, no music |
| ✅ | Ruf_Hirsch | Tiere | `Tierrufe`: Hirsch, nachts, Brunft im Herbst | nein | 4 | `Audio/Tiere/Ruf_Hirsch_1…2.ogg` | Red deer stag roaring during the rut in a distant forest, deep bellowing roar, outdoor, no music |
| ✅ | Ruf_Rentier | Tiere | `Tierrufe`: Rentierherde, tags | nein | 4 | `Audio/Tiere/Ruf_Rentier_1…2.ogg` | Reindeer herd grunting softly with clicking hooves moving across open tundra, outdoor, no music |
| ✅ | Ruf_Pferd | Tiere | `Tierrufe`: Wildpferd, tags | nein | 3 | `Audio/Tiere/Ruf_Pferd_1…2.ogg` | Wild horse whinnying and snorting in the distance on an open plain, outdoor, no music |
| ✅ | Ruf_Wildschwein | Tiere | `Tierrufe`: Wildschwein, eher nachts | nein | 3 | `Audio/Tiere/Ruf_Wildschwein_1…2.ogg` | Wild boar grunting and squealing in forest undergrowth, leaves rustling, outdoor, no music |
| ✅ | Ruf_Hund | Tiere | `Tierrufe`: Hund; 0,7 s nach einem Raubtierruf (Alarm) | nein | 3 | `Audio/Tiere/Ruf_Hund_1…2.ogg` | Dog barking from a distant camp, a few alert barks, outdoor, no music |
| ✅ | Ruf_Adler | Tiere | `Tierrufe`: Steinadler, nur tags | nein | 3 | `Audio/Tiere/Ruf_Adler_1…2.ogg` | Golden eagle screeching high in the sky, sharp distant cries, open mountain air, no music |
| ✅ | Ruf_Gaense | Tiere | `Tierrufe`: Gänse, Frühling und Herbst, nie im Winter | nein | 5 | `Audio/Tiere/Ruf_Gaense_1…2.ogg` | Flock of wild geese honking while flying overhead and passing by, outdoor, no music |
| ✅ | Ruf_Enten | Tiere | `Tierrufe`: Enten am Wasser | nein | 3 | `Audio/Tiere/Ruf_Enten_1…2.ogg` | Ducks quacking on a lake, a few calls and soft splashing, outdoor, no music |
| ✅ | Ruf_Biber | Tiere | `Tierrufe`: Biber, nachts | nein | 2 | `Audio/Tiere/Ruf_Biber_1…2.ogg` | Beaver slapping its tail on the water surface, loud warning splash on a quiet pond, no music |
| ✅ | Ruf_Otter | Tiere | `Tierrufe`: Otter am Fluss | nein | 3 | `Audio/Tiere/Ruf_Otter_1…2.ogg` | River otter chirping and whistling near a stream, playful calls, water babbling softly, no music |

## Fehlt noch

Tierrufe gibt es seit 13.12.2026 (oben); es fehlt noch das Knurren eines jagenden Wolfs.

| | Name | Gruppe | Auslöser (Code) | Loop | s | Datei | ElevenLabs-Vorgabe |
|---|---|---|---|---|---|---|---|
| ❌ | Fluss | Umgebung | Kamera nahe am Fluss | ja | 15 | – | small river flowing over stones, gentle babbling water, seamless loop |
| ❌ | Seeufer | Umgebung | Kamera nahe am See oder Meer | ja | 15 | – | gentle lake waves lapping on a sandy shore, seamless loop |
| ❌ | Lagerfeuer | Feuer | `Feuer.Brennt` (Lagerfeuer) | ja | 15 | – | crackling campfire, popping wood, warm close sound, seamless loop |
| ❌ | Fackel | Feuer | Fackeln brennen (abends bis morgens) | ja | 10 | – | small torch flame flickering and hissing softly, seamless loop |
| ❌ | Feuer_erlischt | Feuer | Holz 0, Glut sinkt unter 0,3 | nein | 3 | – | campfire dying out, embers hissing, last crackles |
| ❌ | Holz_nachlegen | Feuer | Holzlage des Feuers wächst | nein | 2 | – | logs dropped onto a campfire, thud and burst of crackling |
| ❌ | Beeren_pfluecken | Arbeit | Sammler „Beeren sammeln“ am Strauch | nein | 2 | – | picking berries from a bush, leaves rustling, soft plucks |
| ❌ | Pilze_Kraeuter | Arbeit | „Pilze sammeln“, „Kräuter sammeln“ | nein | 2 | – | pulling small plants from soft earth, gentle rustle |
| ❌ | Nuesse | Arbeit | „Nüsse sammeln“ | nein | 2 | – | gathering hazelnuts from dry leaves, nuts clicking together |
| ❌ | Aeste_sammeln | Arbeit | „Holz sammeln“ | nein | 2 | – | snapping dry sticks and gathering branches |
| ❌ | Hacken | Arbeit | `Faellung` (Baum fällen mit Faustkeil) | nein | 2 | – | stone hand axe chopping into a tree trunk, two dull wooden thunks |
| ❌ | Baum_faellt | Arbeit | Baum verschwindet, Stumpf erscheint | nein | 4 | – | tree cracking and falling, branches crashing onto grass |
| ❌ | Feuerstein_schlagen | Arbeit | Handwerker stellt Klingen her, „Feuerstein suchen“ | nein | 2 | – | knapping flint, sharp stone on stone clicks |
| ❌ | Wasser_schoepfen | Arbeit | „Wasser holen“ am Fluss | nein | 2 | – | scooping water from a river with a leather bag, splash and gurgle |
| ❌ | Harpune | Arbeit | „Fische fangen“ | nein | 2 | – | wooden harpoon thrust into shallow water, splash |
| ❌ | Abliefern | Arbeit | `Sammler.Abliefern` am Lager | nein | 1 | – | woven basket set down on the ground, soft thump and rustle |
| ❌ | Speerwurf | Jagd | `Sammler.Werfen` | nein | 1 | – | spear thrown, short whoosh through the air |
| ❌ | Treffer | Jagd | Wurf trifft, Tier erlegt | nein | 1 | – | spear hitting an animal, dull thud |
| ❌ | Fehlwurf | Jagd | Wurf verfehlt | nein | 1 | – | spear landing in grass and earth, thud and rustle |
| ❌ | Flucht | Jagd | Beute flieht (`Streuner`) | nein | 3 | – | deer galloping away through grass, hooves fading |
| ❌ | Wolf_knurrt | Tiere | Wolf jagt, Hund „Stellt Wolf“ | nein | 2 | – | wolf growling low and aggressive |
| ❌ | Schritte_Gras | Menschen | gewählte Figur läuft, Kamera nah | ja | 4 | – | footsteps walking barefoot on grass, steady pace, seamless loop |
| ❌ | Kinder_spielen | Menschen | `Begleiter.Spielen` im Lager | nein | 3 | – | small children laughing and playing, no words |
| ❌ | Zelt | Menschen | `Person.InsZelt` | nein | 2 | – | pushing through a leather tent flap, hide rustling |
| ❌ | Aufschrei | Menschen | Raubtier greift einen Menschen an | nein | 1 | – | short startled human cry, no words |
| ❌ | Klick_Auswahl | Oberfläche | Linksklick wählt (`Auswahl`) | nein | 0,3 | – | short wooden click, two sticks tapped |
| ❌ | Befehl | Oberfläche | Rechtsklick-Befehl (`Befehle`) | nein | 0,5 | – | short low hand drum hit |
| ❌ | Strategie | Oberfläche | Taste H, V, G, J, R, Z, T (`StrategieLeiste.Druecke`) | nein | 1 | – | short bone horn call, tribal, one note |
| ❌ | Meldung | Oberfläche | `Meldungen.Melde` | nein | 0,4 | – | soft pebble click, gentle notification |
| ❌ | Tagesbeginn | Oberfläche | `Meldungen.Tagesbeginn` | nein | 2 | – | morning bird song swell with soft drum beat |
| ❌ | Warnung | Oberfläche | Hunger, Durst, Raubtier nahe am Lager | nein | 1,5 | – | fast urgent hand drum roll, short |
