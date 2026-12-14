# Bilder der Spielelemente

74 Low-Poly-Illustrationen, farbenfroh und mit warmem Sonnenlicht; Szenen im Format 1:1 (1024 × 1024 px), die beiden Modellblätter in 16:9.
Sie dienen als Stilvorlage für Modelle, Karten, Ladebildschirme und Menüs von „Jäger und Sammler“.

Die Bilder liegen in nummerierten Kategorie-Ordnern; `katalog.json` enthält dieselben Angaben maschinenlesbar.

## Inhalt

- [Bäume im Wald](#01-baeume) – `01-baeume/`, 4 Bilder
- [Flüsse, Seen und Wasserfälle mit Fischen](#02-wasser) – `02-wasser/`, 4 Bilder
- [Tiere der Steinzeit](#03-tiere) – `03-tiere/`, 8 Bilder
- [Landschaften](#04-landschaften) – `04-landschaften/`, 8 Bilder
- [Gesammelte Nahrung](#05-sammeln) – `05-sammeln/`, 8 Bilder
- [Menschen der Steinzeit bei der Arbeit](#06-menschen) – `06-menschen/`, 10 Bilder
- [Jagd in der Steinzeit](#07-jagd) – `07-jagd/`, 8 Bilder
- [Werkzeuge und Waffen der Steinzeit](#08-werkzeuge) – `08-werkzeuge/`, 8 Bilder
- [Unterkünfte der Steinzeit](#09-unterkuenfte) – `09-unterkuenfte/`, 8 Bilder
- [Heilige Orte der Steinzeit](#10-heilige-orte) – `10-heilige-orte/`, 8 Bilder

<a id="01-baeume"></a>
## Bäume im Wald

Die Bäume sind die häufigsten Objekte der Karte. Die Bilder zeigen die drei Baumarten des Spiels und eine Lichtung als Beispiel für das Biom Wald.

### Waldlichtung

![Waldlichtung](01-baeume/01-waldlichtung.png)

`01-baeume/01-waldlichtung.png`

Eine Waldlichtung als freistehende Insel auf hellem Grund, von schräg oben gesehen. Laub- und Nadelbäume umgeben eine Wiese, durch die ein kleiner Bach mit Kiesufer fließt. Am Rand stehen Beerenbüsche mit roten Früchten, zwischen den Bäumen wachsen Pilze, Blumen und ein paar Felsen liegen im Gras.

**Im Spiel:** Biom `Wald`; zeigt Bäume, Busch, Pilz, Stein und Bach zusammen

### Laubbaum

![Laubbaum](01-baeume/02-laubbaum.png)

`01-baeume/02-laubbaum.png`

Ein einzelner, breit ausladender Laubbaum mit dicker Krone aus hellgrünen Facetten und einem kräftigen Stamm mit sichtbaren Wurzeln. Er steht auf einer Wiese mit Grasbüscheln und Steinen, dahinter der Wald und ein blauer Himmel.

**Im Spiel:** `TreeDeciduous`

### Nadelbäume

![Nadelbäume](01-baeume/03-nadelbaeume.png)

`01-baeume/03-nadelbaeume.png`

Eine Gruppe dunkelgrüner Nadelbäume in gestuften Kegelformen auf einer kleinen Insel. Zwischen den Stämmen wachsen Farne, am Boden liegen bemooste Felsen.

**Im Spiel:** `TreeConifer`

### Mammutbaum

![Mammutbaum](01-baeume/04-mammutbaum.png)

`01-baeume/04-mammutbaum.png`

Ein riesiger Mammutbaum mit rotbraunem Stamm ragt weit über den Nadelwald hinaus. Im Hintergrund Berge, am Himmel kantige Wolken. Die kleinen Bäume am Fuß zeigen den Größenunterschied.

**Im Spiel:** `Sequoia`

<a id="02-wasser"></a>
## Flüsse, Seen und Wasserfälle mit Fischen

Wasser liefert Fisch und Trinkwasser und trennt die Karte in Gebiete. Wasserfälle gibt es im Spiel noch nicht, sie würden zum terrassierten Gelände passen.

### Fluss

![Fluss](02-wasser/01-fluss.png)

`02-wasser/01-fluss.png`

Ein gewundener Fluss in Türkis und Blau fließt durch grüne Wiesen. Die Ufer sind mit Sand und Kieseln gesäumt, Schilf steht am Rand, einzelne Bäume und Felsen stehen am Ufer. Im Wasser schwimmen Fische, einer springt heraus.

**Im Spiel:** Wasserkacheln `river`, Ufer mit Sand und Kies

### Waldsee

![Waldsee](02-wasser/02-see.png)

`02-wasser/02-see.png`

Ein runder Waldsee als freistehende Insel. Nadelbäume und Felsen umrahmen das klare Wasser, auf dem Seerosen schwimmen. Darunter zieht ein Fischschwarm, am Ufer wächst Schilf.

**Im Spiel:** `shallow` und `deep`, Fischen am Ufer

### Wasserfall

![Wasserfall](02-wasser/03-wasserfall.png)

`02-wasser/03-wasserfall.png`

Ein Wasserfall stürzt in mehreren Stufen über bemooste Felsterrassen in ein Becken. Rote Lachse springen die Stufen hinauf, oben stehen Nadelbäume.

**Im Spiel:** neu: wo ein Fluss eine Geländestufe hinabfällt

### Fische

![Fische](02-wasser/04-fische.png)

`02-wasser/04-fische.png`

Blick von oben in klares, flaches Wasser über bunten Kieseln. Zu sehen sind eine gepunktete Forelle, ein roter Lachs, ein langer Hecht und gestreifte Barsche, am Rand Seerosen und Schilf.

**Im Spiel:** `Fish` (4 Varianten), Ressource Fischfleisch

<a id="03-tiere"></a>
## Tiere der Steinzeit

Tiere der letzten Eiszeit in Europa. Die Tiernamen in der Spalte „Im Spiel“ entsprechen `AnimalKind` in `shared/protocol.ts`.

### Wollhaarmammut

![Wollhaarmammut](03-tiere/01-mammut.png)

`03-tiere/01-mammut.png`

Ein Wollhaarmammut mit rotbraunem Zottelfell, geschwungenen Stoßzähnen und hohem Buckel steht in der verschneiten Steppe, neben ihm ein kleines Kalb. Im Hintergrund schneebedeckte Berge und Nadelbäume.

**Im Spiel:** `mammoth`

### Säbelzahnkatze

![Säbelzahnkatze](03-tiere/02-saebelzahnkatze.png)

`03-tiere/02-saebelzahnkatze.png`

Eine sandfarbene Säbelzahnkatze mit langen Eckzähnen steht lauernd auf einem Felsvorsprung und blickt über eine weite Hügellandschaft mit Fluss.

**Im Spiel:** neu (in Europa *Homotherium*)

### Wildschweine

![Wildschweine](03-tiere/03-wildschweine.png)

`03-tiere/03-wildschweine.png`

Eine schwarze Bache mit Hauern und mehrere gestreifte Frischlinge wühlen im Herbstlaub am Waldboden zwischen Felsen, Eicheln und Pilzen.

**Im Spiel:** neu

### Rentierherde

![Rentierherde](03-tiere/04-rentiere.png)

`03-tiere/04-rentiere.png`

Eine Herde Rentiere mit großen Geweihen zieht über schneebedeckte Tundra. Zwischen Schneeflecken wachsen rote und braune Zwergsträucher, dahinter Berge.

**Im Spiel:** `reindeer`

### Steinadler

![Steinadler](03-tiere/05-steinadler.png)

`03-tiere/05-steinadler.png`

Ein Steinadler mit ausgebreiteten goldbraunen Schwingen fliegt vor einem Bergmassiv. Unter ihm Felsen, Nadelwald und ein Flusstal.

**Im Spiel:** neu (erster Vogel)

### Wollnashorn

![Wollnashorn](03-tiere/06-wollnashorn.png)

`03-tiere/06-wollnashorn.png`

Ein Wollnashorn mit dichtem braunem Fell und zwei Hörnern, das vordere lang und nach vorn gebogen, grast in der Steppe vor Schneebergen.

**Im Spiel:** neu

### Höhlenbär

![Höhlenbär](03-tiere/07-hoehlenbaer.png)

`03-tiere/07-hoehlenbaer.png`

Ein massiger brauner Höhlenbär kommt aus dem dunklen Eingang seiner Felshöhle. Um die Höhle wachsen Moos, Gras und Nadelbäume.

**Im Spiel:** `bear`

### Riesenhirsch

![Riesenhirsch](03-tiere/08-riesenhirsch.png)

`03-tiere/08-riesenhirsch.png`

Ein Riesenhirsch mit gewaltigem, schaufelförmigem Geweih steht im Abendlicht auf einer Wiese zwischen Birken, die Sonne geht hinter Hügeln unter.

**Im Spiel:** `megaloceros`

<a id="04-landschaften"></a>
## Landschaften

Biome der Karte. Tundra und Mammutsteppe sind die typischen Eiszeit-Landschaften und wären zwei neue Biome für das Spiel.

### Tundra

![Tundra](04-landschaften/01-tundra.png)

`04-landschaften/01-tundra.png`

Flache Tundra mit Flechten, roten und orangen Zwergsträuchern, Schneeflecken und gefrorenen Tümpeln. Am Horizont die weiße Kante eines Gletschers.

**Im Spiel:** neu (heute Winter-Palette)

### Gebirge

![Gebirge](04-landschaften/02-gebirge.png)

`04-landschaften/02-gebirge.png`

Ein Gebirge mit schneebedeckten, kantigen Gipfeln. Ein Bergbach rauscht über Felsen ins Tal, an den Hängen stehen Nadelbäume, Blumen und Felsblöcke.

**Im Spiel:** `Gebirge`, `Felsen`

### Savanne

![Savanne](04-landschaften/03-savanne.png)

`04-landschaften/03-savanne.png`

Goldene Savanne mit hohem Gras, Schirmakazien, rotbraunen Termitenhügeln und Felsen unter einem warmen Abendhimmel.

**Im Spiel:** `Savanne`

### Wüste

![Wüste](04-landschaften/04-wueste.png)

`04-landschaften/04-wueste.png`

Rote Wüste mit Dünen und Tafelbergen, ein Säulenkaktus und Agaven im Vordergrund, dahinter eine kleine Oase mit Palmen und blauem Wasser.

**Im Spiel:** `Wueste`, `Canyon` (Kakteen gibt es im Spiel schon)

### Küste

![Küste](04-landschaften/05-kueste.png)

`04-landschaften/05-kueste.png`

Felsküste mit Klippen, einem Sandstrand, Gezeitentümpeln und Felsen in der türkisen Brandung. Möwen fliegen über dem Meer.

**Im Spiel:** Ufer und tiefes Wasser

### Mischwald

![Mischwald](04-landschaften/06-mischwald.png)

`04-landschaften/06-mischwald.png`

Dichter Mischwald von oben: grüne und orange Laubbäume, dunkle Nadelbäume, eine Lichtung und ein Bach, über dem Nebel aufsteigt.

**Im Spiel:** `Wald`

### Blumenwiese

![Blumenwiese](04-landschaften/07-blumenwiese.png)

`04-landschaften/07-blumenwiese.png`

Sanfte grüne Hügel mit einer Blumenwiese voller roter, gelber, weißer und blauer Blüten, einzelne Laubbäume und Felsen, dahinter Berge.

**Im Spiel:** `Wiesen`

### Mammutsteppe

![Mammutsteppe](04-landschaften/08-mammutsteppe.png)

`04-landschaften/08-mammutsteppe.png`

Weite, gelbgrüne Steppe mit verzweigten Flussarmen, Zwergsträuchern und Birken. Mammuts grasen in der Ebene, am Horizont ein Eisschild und Berge.

**Im Spiel:** neu

<a id="05-sammeln"></a>
## Gesammelte Nahrung

Was Jäger und Sammler sammelten. Pflanzen lieferten oft mehr als die Hälfte der Nahrung; der Herbst war die wichtigste Sammelzeit.

### Beeren

![Beeren](05-sammeln/01-beeren.png)

`05-sammeln/01-beeren.png`

Beerensträucher am Waldrand mit Himbeeren, Brombeeren, Heidelbeeren und roten Johannisbeeren. Auf einem Moosstein steht ein geflochtener Rindenkorb, halb voll mit Beeren.

**Im Spiel:** `Bush` / Beeren

### Pilze

![Pilze](05-sammeln/02-pilze.png)

`05-sammeln/02-pilze.png`

Speisepilze am Fuß eines alten Baumstumpfs: Steinpilze mit braunem Hut, gelbe Pfifferlinge und hohe Parasolpilze, dazu Moos, Herbstlaub und Tannenzapfen.

**Im Spiel:** `Mushroom` / Pilze

### Nüsse

![Nüsse](05-sammeln/03-nuesse.png)

`05-sammeln/03-nuesse.png`

Herbstliche Nüsse auf goldenem Laub: Haselnüsse am Zweig, Eicheln, eine Walnuss, Esskastanien in stacheligen Hüllen und ein flacher Stein zum Knacken.

**Im Spiel:** neu (Haselnuss war das wichtigste Sammelgut)

### Wildobst

![Wildobst](05-sammeln/04-wildobst.png)

`05-sammeln/04-wildobst.png`

Wildobst an Zweigen und in einer mit Blättern ausgelegten Rindenschale: kleine rote Holzäpfel, grüne Wildbirnen, blaue Schlehen, schwarzer Holunder und rote Vogelkirschen.

**Im Spiel:** neu

### Kräuter und Wurzeln

![Kräuter und Wurzeln](05-sammeln/05-kraeuter-wurzeln.png)

`05-sammeln/05-kraeuter-wurzeln.png`

Wildkräuter und ausgegrabene Wurzeln auf sandigem Boden: Bärlauch mit weißen Blüten, Brennnessel, Löwenzahn, Schafgarbe und Kamille, dazu Knollen mit Erde und ein angespitzter Grabstock.

**Im Spiel:** `Herb` / Kräuter

### Wildhonig

![Wildhonig](05-sammeln/06-wildhonig.png)

`05-sammeln/06-wildhonig.png`

Ein hohler Baumstamm, aus dem goldene Honigwaben quellen. Bienen schwirren darum, am Fuß blühen Wildblumen.

**Im Spiel:** neu

### Vogeleier

![Vogeleier](05-sammeln/07-vogeleier.png)

`05-sammeln/07-vogeleier.png`

Zwei Nester: ein Bodennest mit gesprenkelten Eiern im hohen Gras und ein Entennest mit hellen Eiern am Teich, daneben Federn und Schilf.

**Im Spiel:** neu

### Muscheln

![Muscheln](05-sammeln/08-muscheln.png)

`05-sammeln/08-muscheln.png`

Felsige Küste bei Ebbe mit Miesmuscheln, Austern, Herzmuscheln und Schnecken auf den Steinen, Seetang in Gezeitentümpeln und ein Haufen gesammelter Schalen.

**Im Spiel:** neu

<a id="06-menschen"></a>
## Menschen der Steinzeit bei der Arbeit

Tätigkeiten des Stammes. Für diese Bilder wurde der Stilzusatz um die Figurenbeschreibung ergänzt (siehe unten).

### Feuer machen

![Feuer machen](06-menschen/01-feuer-machen.png)

`06-menschen/01-feuer-machen.png`

Ein Mann kniet und dreht einen Feuerbohrer mit Bogen, eine Frau mit Muschelkette bläst vorsichtig in den glimmenden Zunder in ihren Händen. Daneben liegen Feuersteine und trockenes Holz, im Abendlicht steht ein Zelt.

**Im Spiel:** Lagerfeuer

### Feuerstein schlagen

![Feuerstein schlagen](06-menschen/02-feuerstein-schlagen.png)

`06-menschen/02-feuerstein-schlagen.png`

Ein Werkzeugmacher sitzt im Schneidersitz auf einer Fellunterlage und schlägt mit einem Schlagstein eine Feuersteinspitze zu. Vor ihm liegen fertige Faustkeile, Klingen und Speerspitzen, Abschläge sind verstreut.

**Im Spiel:** Werkzeug (neu)

### Auf der Pirsch

![Auf der Pirsch](06-menschen/03-pirsch.png)

`06-menschen/03-pirsch.png`

Drei Jäger kauern mit Speeren im hohen Gras der Steppe. Einer zeigt auf eine Herde Wildpferde in der Ferne, dahinter Hügel und Berge unter weißen Wolken.

**Im Spiel:** Jagen

### Sammeln

![Sammeln](06-menschen/04-sammeln.png)

`06-menschen/04-sammeln.png`

Zwei Frauen und ein Kind sammeln am Waldrand. Eine pflückt rote Beeren von einem Strauch, die andere kniet mit einem Korb voller Nüsse, das Kind hält einen kleinen Korb.

**Im Spiel:** Sammeln

### Fischen

![Fischen](06-menschen/05-fischen.png)

`06-menschen/05-fischen.png`

Ein Fischer steht mit einer Knochenharpune im flachen Fluss, eine Frau setzt eine geflochtene Reuse. Ein Lachs springt, am Ufer liegt ein Einbaum, dahinter Berge.

**Im Spiel:** Fischen

### Felle bearbeiten

![Felle bearbeiten](06-menschen/06-felle-bearbeiten.png)

`06-menschen/06-felle-bearbeiten.png`

Ein Mann schabt ein auf einen Holzrahmen gespanntes Fell mit einem Steinschaber, eine Frau näht Leder mit einer Knochennadel. An Stangen trocknen Felle, ein Feuer brennt, Hütten stehen im Hintergrund.

**Im Spiel:** Felle (neu)

### Zelt bauen

![Zelt bauen](06-menschen/07-zelt-bauen.png)

`06-menschen/07-zelt-bauen.png`

Eine Familie stellt ein Stangenzelt auf: ein Mann bindet die Stangen zusammen, eine Frau zieht ein Fell über das Gerüst, Kinder sitzen am Feuer. Daneben ein fertiges Fellzelt.

**Im Spiel:** Zelt (neu)

### Höhlenmalerei

![Höhlenmalerei](06-menschen/08-hoehlenmalerei.png)

`06-menschen/08-hoehlenmalerei.png`

In einer Höhle malt ein Mann im Fackellicht ein rotes Mammut und Pferde an die Felswand. Handabdrücke in Rot und Gelb bedecken die Wand, Farbe steht in Muschelschalen bereit, Zuschauer sitzen daneben.

**Im Spiel:** Totem / Kultur (neu)

### Mann von allen Seiten

![Mann von allen Seiten](06-menschen/09-mann-von-allen-seiten.png)

`06-menschen/09-mann-von-allen-seiten.png`

Modellblatt des erwachsenen Mannes, stehend in Ruhepose von vorn, links, hinten und rechts, leere Hände, ohne Gegenstände. Bart, schulterlanges Haar mit Lederstirnband, Felltunika mit Gürtel, Fußwickel.

**Im Spiel:** Vorlage für die 3D-Figur `Mann_01`

### Frau von allen Seiten

![Frau von allen Seiten](06-menschen/10-frau-von-allen-seiten.png)

`06-menschen/10-frau-von-allen-seiten.png`

Modellblatt der erwachsenen Frau (16:9, 1280 × 720 px), stehend in Ruhepose von vorn, links, hinten und rechts, leere Hände, ohne Gegenstände. Langes dunkles Haar mit Lederstirnband und Zopf, ärmelloses knielanges Fellkleid mit hellem Fellkragen und Zackensaum, Gürtel mit Muschel, Halskette aus Muscheln und Zähnen, Armband und Handgelenkwickel, Sandalen.

**Im Spiel:** Vorlage für die 3D-Figur `Frau_01`

<a id="07-jagd"></a>
## Jagd in der Steinzeit

Beutetiere und Jagdmethoden. Mammuts wurden selten gejagt, die wichtigste Beute waren Rentiere, Wildpferde und Wisente.

### Mammutjagd

![Mammutjagd](07-jagd/01-mammutjagd.png)

`07-jagd/01-mammutjagd.png`

Eine Gruppe Jäger mit langen Speeren und Fackeln umstellt ein Mammut, das mit erhobenem Rüssel im sumpfigen Flussufer steht. Die Steppe ist grün, im Hintergrund Berge und Menhire.

**Im Spiel:** `mammoth`; Gruppenjagd

### Rentierjagd an der Furt

![Rentierjagd an der Furt](07-jagd/02-rentierjagd.png)

`07-jagd/02-rentierjagd.png`

Jäger mit Bogen und Speeren lauern hinter Felsen an einem Fluss, durch den eine Rentierherde watet. Ein Hund sitzt neben einem Jäger, die Bäume leuchten herbstlich orange.

**Im Spiel:** `reindeer`

### Wisentjagd

![Wisentjagd](07-jagd/03-wisentjagd.png)

`07-jagd/03-wisentjagd.png`

Jäger kauern in einer Reihe in der Steppe und schleudern mit Speerschleudern Speere auf eine Herde flüchtender Wisente, Staub steigt auf.

**Im Spiel:** `bison`; Speerschleuder

### Hirschjagd mit dem Bogen

![Hirschjagd mit dem Bogen](07-jagd/04-hirschjagd.png)

`07-jagd/04-hirschjagd.png`

Ein Jäger mit Langbogen zielt auf einer sonnigen Waldlichtung auf einen Rothirsch. Ein Köcher mit Pfeilen hängt am Rücken, ein Hund wartet neben ihm, Birken und Laubbäume umgeben die Szene.

**Im Spiel:** neu (Rothirsch); Bogen

### Vogelfang am See

![Vogelfang am See](07-jagd/05-vogelfang.png)

`07-jagd/05-vogelfang.png`

An einem Schilfsee wirft ein Mann ein Netz über auffliegende Enten, eine andere Person holt mit einer Schleuder aus. Gänse und Schwäne fliegen auf, ein Hund und ein Kind schauen zu.

**Im Spiel:** neu

### Robbenjagd

![Robbenjagd](07-jagd/06-robbenjagd.png)

`07-jagd/06-robbenjagd.png`

Jäger in Fellparkas mit Harpunen nähern sich Robben, die auf Felsen an einer kalten Küste ruhen. Ein Fellboot liegt am Ufer, im Hintergrund Eisberge.

**Im Spiel:** neu

### Fischwehr

![Fischwehr](07-jagd/07-fischwehr.png)

`07-jagd/07-fischwehr.png`

Ein Weidenzaun sperrt einen kleinen Fluss. Zwei Menschen heben eine Reuse voller Fische aus dem Wasser, ein dritter spießt einen Hecht mit dem Fischspeer. Am Ufer ein Lager mit Zelt.

**Im Spiel:** Fischen

### Fallenstellen im Winter

![Fallenstellen im Winter](07-jagd/08-fallenstellen.png)

`07-jagd/08-fallenstellen.png`

Ein Jäger kniet im Schnee und prüft eine Schlingenfalle aus Schnur und gebogenem Schössling. Weiße Schneehasen und ein Schneehuhn sitzen daneben, ein Murmeltier am Felsen, eine Frau und ein Kind schauen zu.

**Im Spiel:** `hare`

<a id="08-werkzeuge"></a>
## Werkzeuge und Waffen der Steinzeit

Die Entwicklungsreihe der Waffen: Holzspeer, Steinspitze, Speerschleuder, Pfeil und Bogen. Die Namen in der Spalte „Im Spiel“ entsprechen `HuntWeapon`.

### Faustkeil

![Faustkeil](08-werkzeuge/01-faustkeil.png)

`08-werkzeuge/01-faustkeil.png`

Ein großer tropfenförmiger Faustkeil aus grauem Feuerstein mit sichtbaren Schlagnarben liegt auf einem Felsen. Daneben ein runder Schlagstein, ein Geweihschlägel und scharfe Abschläge.

**Im Spiel:** neu (Werkzeug)

### Speere

![Speere](08-werkzeuge/02-speere.png)

`08-werkzeuge/02-speere.png`

Drei Speere lehnen an einem Felsen: ein langer, im Feuer gehärteter Holzspeer und zwei mit Feuersteinspitzen, die mit Birkenpech und Sehne befestigt sind. Davor eine einzelne Speerspitze groß im Bild.

**Im Spiel:** `spear`

### Speerschleuder

![Speerschleuder](08-werkzeuge/03-speerschleuder.png)

`08-werkzeuge/03-speerschleuder.png`

Eine geschnitzte Speerschleuder aus Geweih mit einer kleinen Pferdefigur liegt auf einem Fell, ein leichter Speer ist in ihren Haken eingelegt.

**Im Spiel:** neu

### Pfeil und Bogen

![Pfeil und Bogen](08-werkzeuge/04-pfeil-und-bogen.png)

`08-werkzeuge/04-pfeil-und-bogen.png`

Ein Langbogen aus Eibenholz mit Sehne liegt auf Moos, daneben ein Lederköcher mit Pfeilen, die Federn und kleine Feuersteinspitzen tragen.

**Im Spiel:** neu

### Fischfanggerät

![Fischfanggerät](08-werkzeuge/05-fischfanggeraet.png)

`08-werkzeuge/05-fischfanggeraet.png`

Auf Flusskieseln liegen Harpunenspitzen mit Widerhaken aus Knochen, ein dreizackiger Fischspeer, geschnitzte Angelhaken an einer Schnur und ein kleines geknüpftes Netz.

**Im Spiel:** Fischen

### Steinbeil und Dechsel

![Steinbeil und Dechsel](08-werkzeuge/06-steinbeil.png)

`08-werkzeuge/06-steinbeil.png`

Ein geschliffenes Steinbeil und ein Dechsel, beide mit Holzstiel und Schnur geschäftet, dazu ein Schleifstein und Holzspäne eines gefällten Baums.

**Im Spiel:** neu (Holz fällen; Jungsteinzeit)

### Keule, Schleuder und Bola

![Keule, Schleuder und Bola](08-werkzeuge/07-keule-schleuder-bola.png)

`08-werkzeuge/07-keule-schleuder-bola.png`

Einfache Waffen auf sandigem Grund: eine schwere Holzkeule mit Schnurwicklung, ein Wurfholz, eine Lederschleuder mit runden Flusssteinen und eine Bola aus drei Steinen an Schnüren.

**Im Spiel:** `club`, `stones`

### Klingen und Nadeln

![Klingen und Nadeln](08-werkzeuge/08-klingen-und-nadeln.png)

`08-werkzeuge/08-klingen-und-nadeln.png`

Kleines Werkzeug auf einer Lederhaut: Feuersteinklingen mit Griffwicklung, ein Schaber, ein Bohrer, Knochennadeln mit Öhr, eine Ahle, eine Rolle Sehnenfaden und ein schwarzer Klumpen Birkenpech.

**Im Spiel:** neu (Felle verarbeiten)

<a id="09-unterkuenfte"></a>
## Unterkünfte der Steinzeit

Vom Höhleneingang bis zum Pfahlbaudorf. Jäger und Sammler lebten meist draußen in Zelten und Hütten und zogen mit den Jahreszeiten.

### Bewohnte Höhle

![Bewohnte Höhle](09-unterkuenfte/01-hoehle.png)

`09-unterkuenfte/01-hoehle.png`

Ein Höhleneingang in einer Felswand über einem Flusstal. Im Eingang brennt ein Feuer, Felle liegen als Schlafplatz, ein Fellvorhang schützt vor Wind, an einem Gestell trocknet Fleisch.

**Im Spiel:** neu (fester Ort auf der Karte)

### Abri (Felsüberhang)

![Abri (Felsüberhang)](09-unterkuenfte/02-abri.png)

`09-unterkuenfte/02-abri.png`

Ein Wohnplatz unter einem weit überhängenden Felsdach mit Blick ins grüne Tal. Am Boden eine Feuerstelle, Felle, Steinwerkzeuge, Körbe und ein Holzzaun als Windschutz.

**Im Spiel:** neu

### Fellzelt

![Fellzelt](09-unterkuenfte/03-fellzelt.png)

`09-unterkuenfte/03-fellzelt.png`

Ein kegelförmiges Zelt aus Holzstangen, bespannt mit zusammengenähten Rentierfellen und unten mit Steinen beschwert. Aus der Spitze steigt Rauch, davor eine Feuerstelle, dahinter Tundra, See und Schneeberge.

**Im Spiel:** Zelt (neu)

### Herdstelle

![Herdstelle](09-unterkuenfte/04-herdstelle.png)

`09-unterkuenfte/04-herdstelle.png`

Eine Feuerstelle mit Steinring: ein Braten dreht sich am Spieß, ein Lederbeutel mit heißen Steinen hängt an einem Dreibein, daneben eine Kochgrube, ein Holzstapel und Baumstämme zum Sitzen.

**Im Spiel:** Lagerfeuer

### Mammutknochenhütte

![Mammutknochenhütte](09-unterkuenfte/05-mammutknochenhuette.png)

`09-unterkuenfte/05-mammutknochenhuette.png`

Eine runde Hütte in verschneiter Steppe, deren Wand aus gestapelten Mammutknochen und Kiefern besteht. Zwei gekreuzte Stoßzähne bilden den Eingangsbogen, das Dach ist mit Fellen und Grassoden gedeckt, innen glüht ein Feuer.

**Im Spiel:** neu

### Grubenhaus

![Grubenhaus](09-unterkuenfte/06-grubenhaus.png)

`09-unterkuenfte/06-grubenhaus.png`

Ein halb in den Boden eingetieftes Haus mit flachem Dach aus Ästen, Schilf und Grassoden, aus dem Rauch aufsteigt. Eine Rampe führt hinein, daneben eine Vorratsgrube mit Deckel, dahinter Herbstwald.

**Im Spiel:** neu

### Sommerlager am See

![Sommerlager am See](09-unterkuenfte/07-sommerlager.png)

`09-unterkuenfte/07-sommerlager.png`

Kuppelhütten aus gebogenen Haselruten, mit Schilf und Rinde gedeckt, stehen am Seeufer. Ein Windschirm aus Ästen, ein Trockengestell mit Fell, eine Feuerstelle und ein Einbaum im Schilf gehören dazu.

**Im Spiel:** neu (leichtes Sommerlager)

### Pfahlbaudorf

![Pfahlbaudorf](09-unterkuenfte/08-pfahlbaudorf.png)

`09-unterkuenfte/08-pfahlbaudorf.png`

Ein Dorf aus Häusern auf Holzpfählen über dem Seeufer, mit Wänden aus Flechtwerk und Lehm und steilen Schilfdächern. Stege verbinden die Häuser, eine Palisade schützt das Dorf, dahinter liegen Felder.

**Im Spiel:** neu (Jungsteinzeit)

<a id="10-heilige-orte"></a>
## Heilige Orte der Steinzeit

Altsteinzeitliche Jäger und Sammler hatten Schamanen, heilige Feuer und Höhlenheiligtümer. Steinkreise, Menhire und Großsteingräber kamen erst mit den Bauern der Jungsteinzeit.

### Großsteingrab

![Großsteingrab](10-heilige-orte/01-grosssteingrab.png)

`10-heilige-orte/01-grosssteingrab.png`

Ein Dolmen auf einer blühenden Heide: gewaltige Decksteine ruhen auf aufrechten Findlingen, ein Gang führt hinein. Ein Rechteck aus Randsteinen und ein flacher Erdhügel umgeben das Grab, Birken stehen dahinter.

**Im Spiel:** Jungsteinzeit, ab ca. 5.500 Jahren

### Opferplatz am Moorsee

![Opferplatz am Moorsee](10-heilige-orte/02-opferplatz.png)

`10-heilige-orte/02-opferplatz.png`

Ein flacher Opferstein im Uferwasser eines Moorsees bei Sonnenaufgang. Darauf liegen Steinbeile, eine Bernsteinkette und ein Tongefäß. Im Wasser stehen hölzerne Pfahlfiguren mit geschnitzten Gesichtern, Nebel liegt über dem See.

**Im Spiel:** Jungsteinzeit

### Steinkreis

![Steinkreis](10-heilige-orte/03-steinkreis.png)

`10-heilige-orte/03-steinkreis.png`

Ein großer Steinkreis aus aufrechten Steinen mit aufliegenden Decksteinen und inneren Toren, umgeben von einem kreisrunden Wall und Graben auf grüner Ebene. Die Sonne geht genau zwischen den Steinen auf.

**Im Spiel:** nach dem Vorbild von Stonehenge, ca. 5.000–4.000 Jahre

### Steinreihen

![Steinreihen](10-heilige-orte/04-steinreihen.png)

`10-heilige-orte/04-steinreihen.png`

Lange parallele Reihen aus Hunderten aufrechter Menhire ziehen sich über ein grünes Feld bis zum Meer. Die Steine werden nach hinten kleiner, am Rand blühen Ginster und stehen Kiefern.

**Im Spiel:** nach dem Vorbild von Carnac, ca. 6.500–5.000 Jahre

### Bergheiligtum

![Bergheiligtum](10-heilige-orte/05-bergheiligtum.png)

`10-heilige-orte/05-bergheiligtum.png`

Runde Steinmauern auf einem Hügel umschließen hohe T-förmige Kalksteinpfeiler, in die Füchse, Wildschweine, Schlangen und Geier als Relief gemeißelt sind. Trockene Hügel liegen unter blauem Himmel.

**Im Spiel:** nach dem Vorbild von Göbekli Tepe, ca. 11.500 Jahre; von Jägern und Sammlern gebaut

### Kreisgrabenanlage

![Kreisgrabenanlage](10-heilige-orte/06-kreisgrabenanlage.png)

`10-heilige-orte/06-kreisgrabenanlage.png`

Von oben: ein runder Graben mit Erdwall und zwei Ringen aus Holzpalisaden mit Toren, durch die ein Weg zur aufgehenden Sonne führt. In der Mitte ein Feuer, außen Felder und Wald.

**Im Spiel:** wie Goseck, ca. 7.000 Jahre; Sonnenkalender

### Schamane am heiligen Feuer

![Schamane am heiligen Feuer](10-heilige-orte/07-schamane.png)

`10-heilige-orte/07-schamane.png`

Nachts unter Sternen steht ein Schamane mit Hirschgeweih-Kopfschmuck und Fellumhang mit Knochenanhängern am Feuer und schlägt eine Rahmentrommel. Der Stamm sitzt im Kreis, Funken steigen auf.

**Im Spiel:** Alt- bis Mittelsteinzeit; Moral oder Heilung (neu)

### Höhlenheiligtum

![Höhlenheiligtum](10-heilige-orte/08-hoehlenheiligtum.png)

`10-heilige-orte/08-hoehlenheiligtum.png`

Eine tiefe Höhlenkammer im Licht von Steinlampen. An der Wand rote Wisente, Pferde und Handabdrücke. Auf einem flachen Altarstein stehen eine kleine Löwenmensch-Figur aus Elfenbein und eine Knochenflöte, auf einem Sims liegt ein Höhlenbärenschädel.

**Im Spiel:** Altsteinzeit, ab ca. 40.000 Jahren; Kultur (neu)

## Erzeugung

Erzeugt mit dem Bildmodell `gpt-image-2` (OpenAI), 1024 × 1024, ein Bild je Motiv.
Jedes Motiv wird auf Englisch beschrieben, dahinter steht immer derselbe Stilzusatz:

> Low poly 3D illustration, faceted flat-shaded polygons, vibrant saturated colours, warm soft sunlight with clear long shadows, gentle ambient occlusion, stylised game art for a stone-age strategy game, clean background, no text, no people, no logos, square composition.

Für Bilder mit Menschen wird „no people“ weggelassen und vor den Stilzusatz gesetzt:

> The people are stylised low poly stone-age humans with simple faceted faces and chunky friendly proportions, wearing fur and leather clothing, natural hair, bone and shell ornaments, family-friendly, no gore.
