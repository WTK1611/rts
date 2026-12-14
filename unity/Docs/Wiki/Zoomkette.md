# Zoomkette

Vom Erdball bis ins Lager des Stamms und zurück, wie ein durchgehender Zoom. Seit 14.12.2026 (`Scripts/Zoomkette.cs`). Das Lager bleibt dabei erhalten und wartet pausiert, bis man zurückkommt.

| Stufe | Szene | Maßstab | Zoom (Mausrad) |
|---|---|---|---|
| **Erdball** | `Erdball_Eiszeit.unity` | 1 Einheit = 100 km | über Frankreich bis 2,2 Einheiten (220 km) über den Boden |
| **Wanderkarte** | `Wanderkarte_Frankreich.unity` | 1 Einheit = 500 m (bis 14.12.2026: 2,5 km) | Abstand 6 … 1 300 (3 … 650 km) |
| **Lager** | `Sammeltest_Gross.unity` | wie im Spiel (siehe [[Welt]]) | Abstand 6,5 … 90 |

## So geht es
- **Hinein:** Ist der nächste Abstand erreicht, steht unten in der Mitte „Weiter hineinscrollen: …“. Eine weitere Raste des Mausrads lässt die Kamera weiter hinunterfliegen. Das Bild blendet ab, die nächste Szene lädt und beginnt **an derselben Stelle**.
  - **Erdball → Wanderkarte:** Das geht nur über Frankreich (Flicken der Wanderkarte). Die Kamera landet dort, wo sie auf dem Erdball hinsah, und zwar im selben Maßstab: Die Höhe in km wird in Felder umgerechnet. Danach gleitet sie noch ein Stück tiefer.
  - **Wanderkarte → Lager:** Die Kamera gleitet erst **zum Stamm** und dann hinunter. Das Lager ist das Lager dieses Stamms. Es beginnt von oben (Abstand 112) und sinkt auf 72.
- **Hinaus:** Am größten Abstand steht „Weiter herausscrollen: …“. Eine weitere Raste führt eine Stufe zurück.
  - **Lager → Wanderkarte:** Die Kamera beginnt ganz nah beim Stamm und folgt ihm wieder.
  - **Wanderkarte → Erdball:** Der Blick bleibt auf der Stelle, auf die die Kamera zuletzt sah, im selben Maßstab.
- Über den Erdball hinaus und unter das Lager hinab geht es nicht weiter.

## Der Stamm
Alle drei Stufen zeigen **denselben Stamm im Vézère-Tal bei Les Eyzies** (44,94° N, 1,01° O, `Zoomkette.StammOrt`):
- Auf dem Erdball steht er mit Feuer und den Ringen für einen Tag zu Fuß (25 km) und eine Jahresrunde (150 km). Vorher stand er an der Somme.
- Auf der Wanderkarte zieht er als Gruppe los (Startpunkt der Karte).
- Im Lager lebt er.

## Technik
- **Laden:** Erdball und Wanderkarte werden jedes Mal neu geladen (im Editor mit `EditorSceneManager.LoadSceneAsyncInPlayMode`).
- **Das Lager bleibt erhalten** (seit 14.12.2026):
  - **Parken:** Beim Herauszoomen wird es geparkt (`Zoomkette.ParkeLager`). Die Szene bleibt geladen, alle ihre Wurzelobjekte werden ausgeschaltet: Menschen, Tiere, Tageszeit, Wetter, Licht, Kamera und Oberfläche. Solange man auf Karte oder Erdball ist, **steht die Zeit im Lager still**.
  - **Nachladen:** Karte und Erdball werden dann dazugeladen (`Additive`), die vorige Szene wird entladen, das Lager nie.
  - **Wecken:** Zurück im Lager wird die Karte entladen und das Lager geweckt (`WeckeLager`). Es läuft genau dort weiter, wo es stand: gleicher Tag, gleiche Uhrzeit, gleiche Vorräte, alle Menschen an ihrem Platz, die Kamera über derselben Stelle. Sein Zeitraffer kommt zurück.
  - **Pausen überstehen:** Animationen laufen mit dem letzten Clip weiter (`ClipSpieler`). Ein Begräbnis, das beim Parken noch ausstand, wird nachgeholt (`Koerper`).
  - **Neustart:** Wer das Spiel auf dem Erdball startet, lädt das Lager beim ersten Hineinzoomen frisch, ab dann bleibt es.
- **Zeitraffer:** Der Zeitraffer des Erdballs (`Time.timeScale`) wird beim Wechsel auf 1 zurückgesetzt.
- **Build-Liste:** Die drei Szenen stehen in der Build-Liste. Die Szenenbauer tragen sie ein (`ZoomketteEditor.InBuildListe`, auch im Menü *Landschaft → Zoomkette*).
- **Kamera:**
  - Die `Spielkamera` hat dafür das Feld `Zoomstufe` (Wanderkarte oder Lager) und die Abfrage `AmRand` (+1 ganz nah, −1 ganz weit).
  - Die `ErdballKamera` hat `AmFlickenRand`.
  - Beide haben `Setze(…)` für die Ankunft. Während eines Wechsels (`Zoomkette.Laeuft`) nehmen sie keine Eingaben an.
- **Abblenden und Aufblenden:**
  - Ein schwarzes Bild über allem (`OnGUI`), 0,45 s ab und 0,5 s auf.
  - Auf dem Weg ins Lager dauert das Abblenden 0,8 s, weil die Kamera erst zum Stamm gleitet.
  - Während das Bild schwarz ist, steht dort der Name der nächsten Stufe.
- **Nebel im Lager:** Er rückt mit der Kamerahöhe hinaus (`Tagesverlauf`: Beginn + 0,8 × Höhe, Ende + 1,4 × Kamerahöhe über 12). Sonst sähe man bei Regenwetter von oben nur Grau, denn bei Bewölkung endet die Sicht schon nach 60 Einheiten.

## Bilder
Der Weg hinein und wieder hinaus, im Play-Modus aufgenommen:

![1. Erdball ganz nah über dem Vézère-Tal: Stamm mit dem Ring für einen Tag zu Fuß](../Erde/Zoomkette_1_erdball.jpg)
Die Bilder 2, 3, 5 und 6 zeigen noch die Wanderkarte mit 2,5 km je Feld. Seit dem 14.12.2026 hat sie 500 m je Feld, die Kamera reicht von Abstand 6 (3 km) bis 1 300 (650 km). Die Ankunft vom Erdball sieht jetzt so aus:

![Ankunft vom Erdball auf der Wanderkarte mit 500 m je Feld: Vézère und Dordogne aus 85 km](../Erde/Wanderkarte500_Ankunft.jpg)

![2. Weiter hinein: die Wanderkarte im selben Maßstab, der Stamm am Lagerfeuer zwischen Vézère und Dordogne](../Erde/Zoomkette_2_wanderkarte.jpg)
![3. Wanderkarte ganz nah (Abstand 6, 15 km)](../Erde/Zoomkette_3_wanderkarte_nah.jpg)
![4. Weiter hinein: das Lager von oben, bei Regenwetter](../Erde/Zoomkette_4_lager.jpg)
![5. Aus dem Lager heraus: zurück beim Stamm auf der Wanderkarte](../Erde/Zoomkette_5_zurueck_stamm.jpg)
![6. Wanderkarte ganz weit (Abstand 260, 650 km)](../Erde/Zoomkette_6_wanderkarte_weit.jpg)
![7. Weiter hinaus: zurück auf dem Erdball, über derselben Stelle](../Erde/Zoomkette_7_zurueck_erdball.jpg)
![Das Lager vor dem Ausflug zum Erdball (links) und danach (rechts): derselbe Stand, es läuft weiter](../Erde/Zoomkette_8_lager_erhalten.jpg)

## Tests
- `ZoomketteTests`:
  - Reihenfolge der Stufen.
  - Die Szenen sind vorhanden und in der Build-Liste.
  - `Spielkamera.AmRand` bei nah, weit und dazwischen.
  - `Lager_ParkenUndWecken`: Geparkt ist alles aus. Geweckt ist wieder an, was vorher an war, das Lager ist die aktive Szene, und sein Zeitraffer ist zurück.
- `ErdballFlickenTests.Zoomkette_ErdballUndWanderkarte`:
  - `AmFlickenRand` nah über dem Stamm, nicht hoch oben und nicht über der Sahara.
  - Der Stamm des Erdballs steht am Startpunkt der Wanderkarte.
  - Hin und zurück (Länge/Breite ↔ Karte) ändert nichts.
