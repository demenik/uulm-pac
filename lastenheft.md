### Softwareprojekt 25/26 - Gruppe

> Institut für Softwaretechnik und Programmiersprachen & SGI
Sabrina Böhm, Valentin Kolb, Robert Heinrich

# Lastenheft Pomomon Arena Champions

> Version 2025-11-27

# Abstract

Dieses Dokument beschreibt die Anforderungen an das Spiel **Pomomon Arena Champions**, welches
im Softwareprojekt entwickelt werden soll. Dieses Dokument wird wahrscheinlich zu späteren Zeiten
überarbeitet oder erweitert werden, um geänderte oder präzisierte Anforderungen widerzuspiegeln,
die sich im Laufe des Projekts ergeben können.

- Kapitel 1 gibt eine Übersicht zur Architektur und den Komponenten des zu entwickelnden Produkts,
und legt einige technische Randbedingungen fest.
- Kapitel 2 beschreibt die Spielregeln des eigentlichen SpielsPomomon Arena Champions.
- Kapitel 3 behandelt zusätzliche Ergänzungen, die sich auf das Ökosystem und wichtige Prozesse
beziehen, jedoch nicht unmittelbar mit den Spielregeln zusammenhängen.
- Kapitel 4 listet verbindliche und optionale Anforderungen an die einzelnen Komponenten des
verteilten Systems auf.
- Kapitel 5 macht Vorgaben zum Ablauf des Projekts und beschreibt den einzuhaltenden Entwick-
lungsprozess. Außerdem werden am Ende dieses Kapitels die Abnahmekriterien für das Produkt
festgelegt.

## Inhaltsverzeichnis

- 1 Produkt und Einsatzszenarien
   - 1.1 Komponenten und Architektur
   - 1.2 Anwendungssprache, Implementierungssprache und Dokumentationssprache
   - 1.3 Programmiersprachen und Technologien
   - 1.4 Plattformen
   - 1.5 Netzwerkkommunikation
   - 1.6 Format für Board- und Partie-Konfigurationsdateien
- 2 Spielregeln von Pomomon Arena Champions
   - 2.1 Spielende und Spielziel
   - 2.2 Siegesbedingungen
   - 2.3 Trainer*innen
   - 2.4 Poms
   - 2.5 Landkarte und Gebiete
   - 2.6 Runden und Spielphasen
      - 2.6.1 Versorgungsphase
      - 2.6.2 Aufstellungsphase
      - 2.6.3 Bewegungsphase
      - 2.6.4 Kampfphase
      - 2.6.5 Berechnung eines Kampfes zwischen zwei Teams:
      - 2.6.6 Abschlussphase
- 3 Zusätzliche Inhalte von Pomomon Arena Champions
   - 3.1 Lobby & Ablauf
   - 3.2 Chat
- 4 Funktionalität von Komponenten
   - 4.1 Server
   - 4.2 User-Client
   - 4.3 KI-Client
   - 4.4 Editor
      - 4.4.1 Partie-Konfiguration
      - 4.4.2 Board-Konfiguration
- 5 Vorgaben zum Entwicklungsprozess
   - 5.1 Begleitveranstaltung
   - 5.2 Moodle
   - 5.3 Git und Gitlab
   - 5.4 Qualitätssicherung und Code-Analyse
   - 5.5 Docker
   - 5.6 Tutorien und die Rolle der Tutorierenden
   - 5.7 Agiler Entwicklungsprozess
   - 5.8 Dokumentation
   - 5.9 Standardkomitee
   - 5.10 Messe
   - 5.11 Turnier
   - 5.12 Highscore und Preise
   - 5.13 Kriterien für die Abnahme

## 1 Produkt und Einsatzszenarien

Im Softwareprojekt soll dasrundenbasierte **Multiplayer-Strategiespiel _Pomomon Arena
Champions_** entwickelt werden. Dieses Kapitel beschreibt die Architektur des verteilten Systems
und listet seine Komponenten auf. Danach werden technische Vorgaben gemacht.

### 1.1 Komponenten und Architektur

Das zu entwickelnde Produkt ist eine verteilte Anwendung mit **Client-Server-Architektur**. Die
Clients kommunizieren dabei nur mit dem Server, aber nicht untereinander. Das System besteht aus
folgenden Komponenten:

- Ein **Server**, der eine Partie **Pomomon Arena Champions** verwalten und abwickeln kann. An
    einer Partie nehmen zwischen zwei und sechs spielende Clients teil. Eine Partie kann von beliebig
    vielen anderen Clients passiv zugeschaut werden. Der Server beinhaltet die Anwendungslogik
    zur Verwaltung von Clients und Partien sowie die Umsetzung der Spielregeln von Pomomon
Arena Champions. Einstellungen für eine konkrete Partie werden über einePartie-Konfiguration
vorgegeben. Die Partie-Konfiguration bestimmt u.a., wie viel Zeit den Clients für bestimmte
Phasen des Spiels gewährt wird, und enthält sonstige Parameter für die Spielregeln. Der Server
bekommt auch eineBoard-Konfigurationübergeben, die das Spielbrett enthält, auf dem gespielt
werden soll.
- Ein **User-Client** mit graphischer Oberfläche, der es einer einzelnen menschlichen Person
    ermöglicht, entweder aktiv als spielende Person an einer Partie teilzunehmen, oder passiv als
    zuschauende Person im Zuschauendenmodus eine Partie zwischen anderen Clients zu verfolgen.
    Es steht frei welche Darstellungsart genutzt wird (2D, 3D, isometrisch, etc.).
- Ein **KI-Client** um auch einzelnen Personen ein spannendes Multiplayer-Erlebnis bieten zu
    können. KI-Clients werden von einer “Künstlichen Intelligenz” gesteuert und können bei einer
    Partie mitspielen.
- Ein **Editor**, mit dem Inhalte und Konfigurationen für das Spiel erstellt werden können, wie
    Board- und Partie-Konfigurationen. Auch hier steht es frei welche Darstellungsart genutzt wird
(2D, 3D, isometrisch, etc.).

Jedes Team muss am Ende der Projektlaufzeit ein funktionierendes Spiel mit allen vier Komponenten
abliefern. Sie müssen dabei die Komponenten **User-Client** und **KI-Client** selbst entwickeln. Von
den beiden Komponenten **Server** und **Editor** müssen Sie nach eigener Wahl nur eine implementieren
und bekommen die jeweils andere von einem anderen Team auf einer Messe zur Verfügung gestellt
(s. Abschnitt 5.10). Die Idee ist hierbei, die verteilte Anwendung so zu implementieren, dass man
die Komponenten über Teamgrenzen hinweg beliebig kombinieren kann, also bspw. ein Spielbrett
(Board-Konfiguration) mit Editor von Team A bauen, die Partie-Konfiguration mit dem Editor von
Team B erstellen, damit dann den Server von Team C starten, auf dem ein User-Client von Team
D gegen den KI-Client von Team E spielt, während User-Clients von nochmal fünf anderen Teams
zuschauen.

### 1.2 Anwendungssprache, Implementierungssprache und Dokumentationssprache

Das **User-Interface** der Anwendung (d.h. aller Komponenten) kann auf Deutsch oder Englisch
gestaltet werden. Die **Implementierungssprache** (Bezeichner im Source Code und Kommentare) ist
Englisch. Sonstige **Dokumente** wie Entwicklerhandbuch, Benutzerhandbuch, Testdokumentationen,
usw. können auf Englisch oder Deutsch verfasst werden. Sowohl das Entwickler- als auch das
Benutzerhandbuch sind im Wiki der dazugehörigen Komponente zu versionieren. Der Aufbau und
der Stil sollen über die Komponenten hinweg möglichst einheitlich sein.

### 1.3 Programmiersprachen und Technologien

Die Implementierung kann, in Absprache mit euren Tutorierenden, in faktisch jeder Sprache/Tech-
nologie umgesetzt werden. Im Folgenden werden einige Frameworks und Sprachen genannt, die
entweder breite Verwendung oder Nutzen im weiteren Studium besitzen.

Für das Backend, also im Kontext eines Client-Server Systems der Server, empfehlen wir deshalb bei
den euch bekannten Sprachen zu bleiben. Die hauptsächliche Lehrsprache in Grundlagenveranstal-
tungen ist Java. Jeder im Team sollte also zumindest Grundkenntnisse in Java haben.

Wenn ihr bereits fortgeschrittene Java Kenntnisse besitzt, könnt ihr innerhalb des Java Ökosystems
über eine Implementierung basierend auf dem Spring-Boot Framework nachdenken.

Im Folgenden findet ihr eine kurze Übersicht weiterer Technologien, die sich für ein Backend System
eignen:
- Java, Plain Java oder Spring Boot
- C#, besonders sinnvoll in Verbindung zu Unity oder Godot, hohe Industrierelevanz
- Typescript/NodeJs, weit verbreiteter Technologiestack besonders im Bereich von Webanwen-
    dungen
- Python

Für die Implementierung des Frontends empfehlen wir, basierend auf Sprachen die im Studium
gelehrt wurden oder noch werden, folgende Technologien:
- Java, Swing oder LibGDX
- C#, Unity oder Godot
- Python, Pygame
- Typescript/HTML/CSS, React, Vue, Angular

Teams dürfen auch andere Sprachen verwenden (z.B. ihre KI in Haskell schreiben oder ihren Client mit
Rust und Bevy bauen), aber kein Teammitglied soll von der Arbeit an Komponenten ausgeschlossen
werden, weil es mit einer Sprache nicht vertraut ist. Verschiedene Komponenten können auch in
unterschiedlichen Sprachen entwickelt werden. Jedes Team kann selbst entscheiden, welche Sprachen,
Bibliotheken, Frameworks und Technologien es verwendet. Dies setzt allerdings voraus, dass innerhalb
des Teams ein Konsens über diese Auswahl besteht, und die zuständigen Tutorierenden zustimmen,
da diese die auftraggebende Person vertreten. Da alle Teammitglieder an der Implementierung
mitwirken sollen, sollten Sprachen gewählt werden, mit denen alle hinreichend vertraut sind oder
gewillt sind, sich entsprechend einzuarbeiten.

### 1.4 Plattformen


Die Komponenten User-Client und Editor müssen jeweils auf mindestens einer der folgenden Platt-
formen laufen:

- eine der verbreiteten, aktuellen Linux-Distributionen
- eine aktuelle Version von Microsoft Windows
- eine aktuelle Version von MacOS
- basierend auf Webtechnologien, in einem aktuellen, standardkonformen Browser

Spätestens am Beginn der Implementierungsphase müssen die gewählten Plattformen mit euren
Tutorierenden abgestimmt werden.

Die Komponenten KI-Client und Server müssen inklusive aller Abhängigkeiten als Docker-Container
lauffähig sein (s. Abschnitt 5.5). Nach Pullen des jeweiligen Docker-Images können diese Komponenten
deshalb ohne komplizierte lokale Build-Prozesse direkt gestartet werden.

### 1.5 Netzwerkkommunikation

Als Netzwerkprotokoll für die Kommunikation der Komponenten untereinander ist das **WebSocket-
Protokoll** vorgegeben. Über die WebSocket-Verbindung werden **Textstrings im UTF-8 Encoding**
ausgetauscht, die im Format **JSON** repräsentierte Nachrichten des anwendungsspezifischen Spielprotokolls
enthalten. Das Spielprotokoll wird vom Standardkomitee definiert (s. Abschnitt 5.9).

### 1.6 Format für Board- und Partie-Konfigurationsdateien

Board- und Partie-Konfigurationen sollen im Format JSON repräsentiert werden. Die genauen
Schemata definiert das Standardkomitee.

## 2 Spielregeln von Pomomon Arena Champions

Dieses Kapitel beschreibt die Spielregeln und den Ablauf einer Partie vonPomomon Arena Champions.
Das Spiel könnte thematisch an die Welt von Pokémon (kurz für “Pocket Monsters”) erinnern, ein
japanisches Medienfranchise, das 1996 mit Videospielen für den Game Boy begann und sich zu
einer globalen Marke mit Spielen, Zeichentrickserien, Filmen, Sammelkarten und vielem mehr
entwickelt hat. Aus diversen Gründen distanzieren wir uns von Bezeichnungen und Darstellungen
von Objekten oder Charakteren der Originalserie, sodass wir uns unsere eigene Welt mit unseren
eigenen Monstern erstellen, die nichts mehr direkt mit Pokémon zu tun hat. Referenzen oder ähnliche
Konzepte sind jedoch vorhanden, um trotzdem auch geringfügig an diese andere Welt zu erinnern
und vielleicht so etwas mehr durch ein Gefühl von Nostalgie und Vertrautheit zusätzliche Motivation
bei der Umsetzung zu fördern. Die Spiellogik ist hauptsächlich an Brettspiel-Klassikern wieRisiko
oderDiplomacy angelehnt, verwendet aber auch noch weitere Mechaniken aus anderen Spielen.
Der Rundenablauf ist bewusst relativ einfach gehalten, um das Kommunikationsprotokoll und die
KI-Logik nicht zu komplex werden zu lassen.

### 2.1 Spielende und Spielziel

An einer **Partie** nehmen **mindestens zwei Spielende** und **maximal sechs Spielende** teil. Das
können spielende Personen oder KIs sein. Spielende schlüpfen in die Rolle von Trainer*innen und
versuchen, zu einem Zeitpunkt alle Arenen gleichzeitig einzunehmen, um den Titel “Pomomon-
Champion” zu erringen.

Dabei bekommen alle Spielenden das Aussehen von Trainer\*innen zugeordnet, zusammen mit einer
dominanten Farbe zur Auszeichnung von eigenen Poms und eingenommenen Gebieten und Arenen.

### 2.2 Siegesbedingungen

Jede Partie endet mit einem/einereindeutig siegenden Trainer/Trainerin. Im Folgenden werden
einzelne Trainer*innen auch als Partei bezeichnet. Es gewinnt die Partei, welche am Ende einer
Runde eine der folgenden Bedingungen erfüllt (in Reihenfolge der Priorität):

1. Die Partei kontrolliert zu einem beliebigen Zeitpunkt alle Arenen gleichzeitig.
2. Die Partei besitzt als einzige noch Poms und Gebiete.

Wenn die maximale Rundenanzahl erreicht ist gelten folgende Siegesbedingungen:

1. Die Partei siegt, die die meisten Arenen zum aktuellen Zeitpunkt kontrolliert.


2. Bei Arenen-Gleichstand gewinnt die Partei, die davon insgesamt mehr Gebiete kontrolliert.
3. Bei Gebiete-Gleichstand gewinnt die Partei, die davon mehr Poms besitzt.
4. Bei Poms-Gleichstand gewinnt die Partei, die davon mehr Beeren besitzt.
5. Bei Beeren-Gleichstand entscheidet ein beliebiger Algorithmus daraus die davon siegende
    Partei.

Da jede Partie immer nur einen “Pomomon-Champion”-Titel zu vergeben hat, muss der Server
sicherstellen, dass durch die Siegesbedingungen immer nur genau ein Trainer oder eine Trainerin
gewinnt.

### 2.3 Trainer*innen

Um Spielende während des Spiels voneinander zu unterscheiden sollen sie jeweils einen Trainer oder
eine Trainerin wählen, der oder die sie auszeichnet. Alle Trainer\*innen können jeweils nur einmal
gleichzeitig ausgewählt werden. Hierbei soll aus folgenden Trainer\*innen mit ihren charakterisierenden
Farben gewählt werden können:

- Elektrotechniker Lukas (grellgelb)
- Astronom Raphael (schwarz)
- Runenmagierin Jana (silberfarben)
- Puppenspielerin Lara (rosa)
- Schattenwächter Moritz (dunkelblau)
- Dampfmechaniker Simon (kupferfarben)
- Kristallphilosophin Ines (türkis)
- Drachenhüterin Sabrina (dunkelgrün)
- Feuerakrobat Mika (dunkelrot)
- Vulkanologe Valentin (orange)

Zusätzlich können spielende Personen, Zuschauende und KIs einen Namen eingeben, der sie reprä-
sentiert.

Die Farbe der gewählten Trainer*innen wird zusätzlich für die Färbung von eigenen Poms sowie
eingenommenen Gebieten und Arenen verwendet. Poms können hierbei beispielsweise auch nur
deutlich farblich umrandet werden, während die edomigentliche Farbe dann frei wählbar bleibt
(beispielsweise Rot für Feuer Poms). Dies erleichtert die Identifizierung der Spielenden sowie die
Zuordnung zwischen Spielelementen und Spielenden im Spiel. Außerdem haben alle Spielenden
während des Spiels jeweils eine Anzeige mit ihren Statistiken (z.B.: eroberte Gebiete und Arenen,
Beeren in Besitz), ihrer Farbe sowie ihrem Namen.


### 2.4 Poms

Es gibt drei **Pom-Typen**, die sich im Element des Poms unterscheiden.

- Wasser Pom
- Pflanzen Pom
- Feuer Pom

Jedes Pom (eine Figur) ist von einem dieser drei Typen. Alle Poms werden durch deutlich unter-
scheidbareFigurendargestellt, die in Gebieten stehen und in der Farbe der jeweilig besitzenden
Spielenden hervorgehoben werden. Die drei verschiedenen Pom-Typen sollen auch voneinander
optisch auseinandergehalten werden können, etwa durch unterschiedliche Färbungen (gegebenenfalls
zusätzlich zu einer Farbumrandung für die Trainer*innen Farben), oder auch durch unterschiedliche
Formen oder anderen kreativen Darstellungsmöglichkeiten. Dabei sind die Wasser Poms vorwiegend
bläuliche Kreaturen, Pflanzen Poms sind hingegen eher grün und Feuer Poms eher rot. Wie genau
sie darüberhinaus aussehen ist offen gestellt. Es ist denkbar dass beispielsweise Wasser Poms eher
Tieren wie Fröschen und Fischen ähneln und Feuer Poms eher Drachen und sonstigen mythischen
Wesen.

All diese Poms haben verschiedene **Terrainmodifikatoren**, die später noch genauer erklärt werden.

Jedes Pom kostet einen bestimmten ganzzahligen Betrag an Beeren für die **Aufstellung** und muss
danach jede Runde mit weiteren Beeren in Höhe des **Beerenbedarfs** gefüttert werden. Nicht
gefütterte Poms werden zu einer bestimmten Chance frei gelassen, d.h. aus dem Spiel entfernt.
Zusätzlich hat jedes Pom eine bestimmte **Kampfstärke**. Die Tabelle 1 zeigt hierfür beispielhafte
Werte. Diese Werte können in der Partie-Konfiguration eingestellt werden.

Tabelle 1: Beispielhafte Werte für die Kampfstärke, die Energiepunkte, den Beerenbedarf sowie für
die Kosten für die Aufstellung für alle Pom-Typen

| Aufstellungskosten | Beerenbedarf | Energiepunkte | Kampfstärke
| --- | --- | --- | --- |
| Wasser Poms | 2 | 1 | 4 | 5 |
| Pflanzen Poms | 3 | 2 | 5 | 6 |
| Feuer Poms | 4 | 3 | 6 | 7 |

Zusätzlich erhalten Poms Vor- oder Nachteile, wenn sie gegen andere Poms von unterschiedlichen
Typen kämpfen. Die Tabelle 2 definiert die hierfür festgelegten Verhältnisse. In der Tabelle wird
zwischen Angreifer und Ziele unterschieden. Diese Verhältnisse sind später für den Kampfalgorithmus
relevant (siehe Unterunterabschnitt 2.6.5). Pluszeichen drücken einen Vorteil und Minuszeichen
einen Nachteil aus. Beispielsweise haben Wasser Poms einen Vorteil gegenüber Feuer Poms, wobei
umgekehrt ein Nachteil für Feuer Poms gegen Wasser Poms besteht. Angriffe gegen Poms des gleichen
Typs werden immer als neutral gewertet.

Die Verhältnisse, also welche Typen gegenüber welchen anderen Typen einen Vor- oder Nachteil
haben, sind mit dieser Tabelle festgelegt und unveränderbar. Lediglich die Werte, wie stark ein Vor-
oder Nachteil den Angriffswert beeinflusst, wird in der Partie-Konfiguration festgelegt. Hierbei muss
jedoch gelten, dassPom-Vorteil>=Pom-Neutral>=Pom-Nachteilist. Der WertPom-Neutralist
konstant 1. 0.


Tabelle 2: Typ-Vorteilsmatrix (Angreifer↓/ Ziel→)
| Ziel \ Angreifer | Feuer | Wasser | Pflanze |
| --- | --- | --- | --- |
| Feuer | 0 | - | + |
| Wasser | + | 0 | - |
| Pflanze | - | + | 0 |


### 2.5 Landkarte und Gebiete

Das Spiel findet auf einer Landkarte statt, die in aneinandergrenzende **Gebiete** unterteilt ist. Die
Karte stellt eine von Wasser umgebene, teilweise zusammenhängende, Landmasse dar, wobei nur das
Land in Gebiete unterteilt ist. Die Karte ist grundsätzlich unbegrenzt groß und jedes Feld, das kein
Gebiet ist, wird als Wasserfeld gewertet. Die Karte wird in hexagonale Felder unterteilt, dies betrifft
sowohl Gebiete als auch Wasser. Aneinandergrenzende Gebiete werden als Nachbarn bezeichnet.
Zusätzlich ist es möglich, zwei Gebiete mit einer gemeinsamen **Wasserroute** zu verbinden. Diese so
verbundenen Gebiete werden somit ebenfalls als Nachbarn bezeichnet. Eine Wasserroute ist durch
exakt zwei Gebiete und eine zusammenhängende Reihenfolge von Wasserfeldern definiert. Die zwei
Gebiete befinden sich jeweils an den Enden der Reihenfolge der Wasserfelder. Jedes Wasserfeld kann
maximal zu nur einer Wasserroute gehören. Jedes Gebiet hat somit bis zu sechs Nachbarn. Jedes
Gebiet muss außerdem mindestens einen Nachbarn haben. Letztendlich muss jedes Gebiet von jedem
anderen Gebiet aus über eine Folge von jeweils benachbarten Gebieten erreichbar sein.

Es gelten zusätzlich folgende Bedingungen, die eine valide Landkarte erfüllen muss:

- Jede Wasserroute muss abhängig von der zugrundeliegenden Topologie so kurz wie möglich
    sein, also so wenig Wasserfelder wie möglich beinhalten. Falls dies durch eine erzwungene Über-
    schneidung von Wasserrouten nicht möglich ist, so ist die zugrundeliegende Kartendefinition
    invalide.
- Jedes Gebiet darf maximal zweimal den eigenen Terraintyp als Nachbarn haben. Dies gilt
    für sowohl direkt angrenzende Hexagone, als auch für Gebiete, die durch eine Wasserroute
    benachbart sind.


- Es muss mindestens eine Arena vorhanden sein.
- Es müssen mindestens zwei und maximal sechs Startgebiete festgelegt werden. Diese bestimmen
    die maximale Anzahl an Spielenden für die Landkarte. Ein Startgebiet kann keine Beerenfarm
    oder Arena besitzen.

In Abbildung 2 ist ein Beispiel für eine valide Landkarte zu sehen. Zusätzliche Eigenschaften, die
im Beispiel zu sehen sind, werden noch genauer in einem späteren Teil dieses Abschnitts erläutert.
Die Farben der Gebiete stellen hierbei die verschiedenen Terrains dar. Die Häuschen repräsentieren
Arenen und Beerenfarmen, die Fahnen mögliche Startgebiete und die gestrichelten Linien verbindende
Wasserrouten. Grundsätzlich gibt es unbegrenzt viele Wasserfelder, hier werden jedoch nur die für
die Berechnung der Pfadlängen relevanten Wasserfelder sowie einige wenige zusätzliche Wasserfelder
zur gleichmäßigen, rechteckigen Darstellung angezeigt.

Es sind einige Beispiele gegeben, die die Restriktionen zu Wasserrouten und die damit verbundene
Validität von Landkarten etwas anschaulicher ausführen. In Abbildung 3 sind die möglichen und
validen kürzesten Pfade einer Wasserroute zwischen zwei Gebieten dargestellt. Hierbei wird in der
Darstellung im Spiel nur einer dieser möglichen Pfade (gegebenenfalls zufällig) ausgewählt und
tatsächlich angezeigt, um den Spielenden klar zu vermitteln, welche Gebiete durch Wasserrouten
miteinander verbunden sind. Diese Auswahl ändert sich im Spielverlauf nicht.

In Abbildung 4a wird eine zusätzliche Wasserroute zwischen einem neu deklarierten Gebiet C
und dem bereits mit A verbundenen Gebiet B gesetzt. Dies reduziert die möglichen Pfade für die
Wasserroute zwischen A und B, da andernfalls die Route zwischen C und B unmöglich wäre. Hier ist
außerdem zu beachten, dass die möglichen Pfade nicht beliebig zueinander gewählt werden können,
da sich Pfad 2 und 5 überschneiden, bzw. ein gemeinsames Wasserfeld beinhalten, und somit nie
gemeinsam so angezeigt werden dürfen. Die validen Kombinationen reduzieren sich also auf (2,4),
(3,5) oder (3,4). Hierbei kann also eine dieser Konfigurationen frei ausgewählt und als solche im
Spiel angezeigt werden.

Abbildung 4b verdeutlicht den Zusammenhang durch das Hinzufügen des Gebiets X. Dadurch, dass
für die Verbindung (A,B) nun definitiv Pfad 2 zur Anzeige gewählt werden muss, da auch der
ursprüngliche Pfad 1 immer noch durch die Verbindung (C,B) blockiert wird und X nun über Pfad 3
liegt, schließt dies alle vorherigen Konfigurationen ohne 2 aus, sodass nur noch die Kombination
(2,4) valide ist.

Weiterführend wird in Abbildung 5a hervorgehoben, dass auch das Hinzufügen von Gebieten auch
bestehende Landkarten invalide werden lassen kann. In diesem Beispiel würde das Hinzufügen eines
Gebietes an einer der hervorgehobenen Stellen die angegebenen Wasserrouten invalide werden lassen,
da sich dann die Wasserrouten auf den kürzesten Pfaden immer überschneiden würden. Fügt man
stattdessen, wie in Abbildung 5b gezeigt, die zwei Gebiete Y und Z hinzu, führt das weiterhin zu
validen Wasserrouten, da die kürzesten Pfade so umgeleitet werden können, dass sie sich nicht mehr
in jeder Konfiguration überschneiden. Hierbei gibt es für (C,B) nur einen möglichen, kürzesten Pfad,
der auch einen hier nicht angezeigten Pfad für (A,B) blockiert, während (A,B) noch drei mögliche
Pfade hält, aus welchen zur Anzeige im Spiel wieder einer dieser ausgewählt wird.

Abbildung 2: Eine beispielhafte Landkarte
> Fehlt

Abbildung 3: Verschiedene kürzeste Wasserrouten zwischen zwei Gebieten A und B
> Fehlt

#### Eigenschaften von Gebieten

Jedes Gebiet hat eines von sechs verschiedenen **Terrains** (Geländetypen), welche durch unterschied-
liche farbliche Charakterisierungen unterscheidbar dargestellt werden:

- Wald (hellgrün)
- Gletscher (weiß)
- Savanne (sandfarben)
- Canyon (orangebraun)
- Vulkanerden (dunkelgrau)
- Sumpf (violett)

Die verschiedenen Terrains beeinflussen den **Terrainmodifikator** von Poms für einen Kampf
zwischen zwei Parteien. Beispielsweise können sichPflanzen Pomsin Wald-Gebieten besonders gut
zurechtfinden und ihre Kraft gedeiht in dieser Umgebung zusätzlich. Ebenso gilt dies fürWasser
Pomsin Gletscher-Gebieten und fürFeuer Pomsin Savannen-Gebieten.

Canyons, Vulkanerden und Sümpfe bieten unterschiedliche Vorteile für die verschiedenen Pom-
Typen.

In Tabelle 3 ist die Verteilung der Terrainmodifikatoren zu den Pom-Typen aufgelistet. Es gibt einzig-
artige (++), geteilte (+) und neutrale (0) Modifikatoren, wobei der neutrale Modifikator als konstant
1. 0 definiert ist. Hierbei gilt auch wie bei den Pom-Vorteilen, dass die Verhältnisse so wie in der
Tabelle ausgezeichnet, festgelegt sind, alsoEinzigartiger-Modifikator>=Geteilter-Modifikator >=
Neutral-Modifikator (= 1.0), und nur die einzusetzenden Werte im Rahmen dieser Bedingung für
einzigartige oder geteilte Modifikatoren in der Partie-Konfiguration festzulegen sind. Wie diese
Werte in die Kämpfe genau mit einfließen ist im Kampfalgorithmus (siehe Unterunterabschnitt 2.6.5)
detailliert ausgeführt.

Tabelle 3: Die Abbildung zeigt die Verteilung der Terrainmodifikatoren zu den Pom-Typen. (++)-
Felder sind einzigartige Modifikatoren, während (+)-Felder geteilte Modifikatoren sind.
(0)-Felder zeichnen den neutralen Modifikator aus.

| Terrain | Feuer Poms | Wasser Poms | Pflanzen Poms |
|---|---|---|---|
| Savanne | ++ | 0 | 0 |
| Gletscher | 0 | ++ | 0 |
| Wald | 0 | 0 | ++ |
| Canyon | + | + | 0 |
| Vulkanerden | + | 0 | + |
| Sumpf | 0 | + | + |

Gebiete sind entweder leer oder Startfelder, oder sie besitzen eine **Beerenfarm** oder eine **Pom-
Arena**. Beerenfarmen bieten den kontrollierenden Trainer*innen zusätzliche Beeren, während Arenen
den Beerenbedarf von Poms auf ihnen erhöht. Arenen werden zusätzlich benötigt, um das Spiel auf
reguläre Weise zu gewinnen (siehe Unterabschnitt 2.2).

Ein Gebiet kann entweder **neutral** sein, das heißt es gehört niemandem, oder es wird von genau einem
oder einer der Trainer\*innen **kontrolliert**. Ein Gebiet, unabhängig von der Terrainart, wird erst
kontrolliert, wenn eine bestimmte Anzahl an Poms einer Trainerin oder eines Trainers dort angesiedelt
sind. Dieser Prozess, wenn neue Trainer*innen beginnen ein Gebiet zu kontrollieren, unabhängig
davon ob das Gebiet zuvor neutral oder anderweitig kontrolliert war, wird als **Einnahme** bezeichnet.

Trainer\*innen können dementsprechend Gebiete **einnehmen**, um sie dann zu kontrollieren.

Gebiete mit Beerenfarmen oder Arenen erfordern mehr Poms zur Einnahme. Wenn mehrere Trai-
ner\*innen Poms in einem Gebiet haben, gehört das Gebiet dem oder der Trainer\*in mit den meisten
Poms in diesem Gebiet. Die Zugehörigkeit von einem Gebiet wird durch eine Flagge in der Farbe des
oder der kontrollierenden Trainer\*in repräsentiert. Kontrollierten Arenen und Beerenfarmen werden
zusätzlich mit dieser Farbe eingefärbt. Neutrale Gebiete besitzen keine Flaggen und neutrale Arenen
und Beerenfarmen bleiben hellgrau eingefärbt. Ein Gebiet kann nicht wieder neutral werden, wenn
es kontrolliert wird. Die kontrollierenden Trainer*innen können jedoch wechseln.

Wenn ein Gebiet von einem oder einer Trainer*in kontrolliert wird, erhält diese/-r jede Runde für
dieses Gebiet eine bestimmte Summe an Beeren. Diese Summe ist für alle Terrainarten gleich, wird
jedoch durch das Vorhandensein von Beerenfarmen im Gebiet erhöht.

### 2.6 Runden und Spielphasen

Das Spiel läuft in **Runden** ab, die in aufeinanderfolgende **Spielphasen** unterteilt sind. Der Run-
denzähler beginnt mit der Zahl eins für die erste Runde. Die Spielphasen einer Runde sind, in
Reihenfolge, folgende:

1. Versorgungsphase
2. Aufstellungsphase
3. Bewegungsphase
4. Kampfphase
5. Abschlussphase

In den Runden treffen die Spielenden **parallel und verdeckt Entscheidungen** und legen ihre
Aktionen für diese Phase fest. Anschließend werden die Spielphasen vom Server abgewickelt, indem
die Aktionen der Spielenden als ihre Trainer\*innen umgesetzt werden.

Zu Beginn einer Partie haben alle Trainer\*innen immer genau ein Startgebiet, das vom Server
zugewiesen wird. Zusätzlich erhalten alle Trainer\*innen jeweils eine festgelegte, für alle gleich hohe,
Anzahl an Poms in diesem Startgebiet und Beeren in ihrem Vorrat. Die Werte, welche Poms von
welchen Typen und wie viele Beeren zu Beginn erhalten werden, sind in der Partie-Konfiguration
festgelegt. Wenn es weniger Spielende als Startfelder gibt, bleiben die übrigen Startfelder reguläre
Gebiete, die zu Beginn ebenfalls neutral sind. Die Startfelder werden den Spielenden per Zufall
zugeteilt.


#### 2.6.1 Versorgungsphase

In der Partie-Konfiguration wird festgelegt, wie viele Beeren die Trainer\*innen pro kontrolliertem
Gebiet in der Versorgungsphase erhalten. Diese Menge ist für alle Gebiete grundsätzlich gleich hoch,
jedoch gewähren Gebiete mit Beerenfarmen darauf einen zusätzlichen Bonus. Für jede kontrollierte
Beerenfarm wird dieser entsprechende Bonus zusätzlich addiert. Die Gesamtsumme wird zumVorrat
der Trainer\*innen hinzugefügt. Die Menge an Beeren im Vorrat der Trainer\*innen wird jeweils durch
eine positive, ganze Zahl definiert.

Dann werden mit den Beeren der Trainer\*innen ihre eigenen Poms nach und nach gefüttert. Um dies
möglichst gleichmäßig verteilt über die Landkarte zu machen, wird für alle Trainer\*innen jeweils
über eine zufällig angeordnete Liste der Gebiete in der sie Poms besitzen iteriert und pro Iteration
in jedem Gebiet immer ein zufälliges ihrer, noch nicht in dieser Runde gefütterten, Poms, gefüttert.
Dabei wird bei jeder Fütterung der Beerenbedarf für dieses Pom aus dem Vorrat abgezogen. Dies
wird pro Trainer*in individuell solange gemacht, bis entweder alle eigenen Poms gefüttert sind, oder
die übrigen Beeren im Vorrat nicht mehr reichen um das nächste Pom zu füttern. Die in dieser
Runde nicht-gefütterten Poms werden in der Abschlussphase dieser Runde zu je einer individuell
ausgewerteten Chance pro Pom freigelassen und somit aus dem Spiel entfernt. Werden sie dabei
nicht entfernt, bleiben sie, wie auch die gefütterten Poms, zunächst weiter im Spiel. Die Chance
hierfür wird in der Partie-Konfiguration festgelegt.

Der aktuelle Vorrat an Beeren eines jeden Spielenden kann von allen anderen Spielenden dauerhaft
eingesehen werden. Da alle Entscheidungen zunächst verdeckt getroffen werden, bezieht sich die
Information zu den Beeren im Vorrat während der Aufstellungs- und Bewegungsphase immer
auf den Zustand unmittelbar nach der vorhergehenden Phase. Werden in der Aufstellungs- oder
Bewegungsphase Beeren verbraucht, können andere Mitspielende diese Änderung erst sehen, wenn
die Phase abgeschlossen ist.

#### 2.6.2 Aufstellungsphase

In der Aufstellungsphase können die Spielenden **neue Poms** in von ihnen kontrollierten Gebieten
aufstellen. Dazu müssen sie einen genügend großen Vorrat an Beeren haben, um die **Aufstellungskosten**
der gewählten Poms bezahlen zu können. Zusätzlich gibt es für alle Trainer*innen separat
eine maximale Anzahl von Poms, die pro Gebiet platziert sein dürfen. Diese ist für alle gleich hoch.
In Gebieten mit Beerenfarmen und Arenen ist diese Anzahl zusätzlich erhöht. Die konkreten Werte
werden in der Partie-Konfiguration definiert.

#### 2.6.3 Bewegungsphase

In der Bewegungsphase einer Runde entscheiden die Spielenden für jedes ihrer Poms individuell,
ob es sichbewegensoll oder in seinem gegenwärtigen Gebiet **stehen bleibt**. Die gewünschten
Bewegungen werden pro Trainer*in verdeckt gewählt. Poms können sich jeweils nur in **benachbarte
Gebiete** bewegen. Dies inkludiert auch eine Nachbarschaftsbeziehung durch Wasserrouten. Bei der
Abwicklung der Bewegungsphase werden die Poms entsprechend versetzt.

Es können nur so viele Poms in ein Ziel-Gebiet bewegt werden, soweit die Maximalanzahl der eigenen
Poms darin dadurch nicht überschritten werden würde.

Wenn sich Poms über Wasserrouten bewegen sollen, müssen die großen **Meeres-Poms**, die sie
transportieren, im Vorhinein mit Beeren gefüttert werden. Diese Menge an Beeren wird auch als
**Wasserroutenzoll** bezeichnet. Hierbei können beliebige Poms unabhängig ihres Typen transportiert
werden. Hat ein oder eine Trainer\*in nicht genug Beeren dafür, darf die Bewegung über die Wasser-
route nicht angefragt werden. Hierbei muss separat für alle Trainer*innen, jede Wasserroute und auch
in beide Richtungen unabhängig zueinander pro Bewegungsphase immer neu der Wasserroutenzoll
bezahlt werden. Durch eine Bezahlung können in dieser Runde beliebig viele Poms in die gewählte
Richtung bewegt werden. Der Preis unterscheidet sich hierbei nicht anhand der zu transportierenden
Anzahl an Poms und wird im Spielverlauf auch nicht verändert. Der Preis ist eine ganze Zahln≥ 0
und wird in der Partie-Konfiguration festgelegt.

#### 2.6.4 Kampfphase

In der Kampfphase können die Spielenden für jedes Gebiet entscheiden, ob sie **mit der Gesamtheit
der eigenen Poms dort die gesamten Poms eines anderen Trainers oder einer anderen
Trainerin angreifen** wollen. Eine Gesamtheit der Poms von einzelnen Trainer*innen innerhalb eines
Gebietes wird im folgenden Verlauf alsTeamdieser Trainer\*innen beschrieben. Trainer\*innen können
nicht mehrere andere Trainer\*innen gleichzeitig in einem Gebiet angreifen, aber dafür unterschiedliche
Trainer\*innen über mehrere Gebiete verteilt. Die Kampfphase läuft in allen Gebieten parallel und
unabhängig voneinander ab.

In einem Gebiet können Poms von beliebig vielen Trainer*innen platziert sein. Ein Team greift immer
nur genau ein anderes Team an und die Angriffe erfolgen immer in einer bestimmten Reihenfolge.
Ein Team kann jedoch beliebig oft angegriffen werden. Der Pseudocode 1 beschreibt die Abwicklung
der Kampfphase für ein Gebiet durch den Server. Der Ablauf eines einzelnen Kampfes wird genauer
in Unterunterabschnitt 2.6.5 definiert.

Pseudocode 1: Ablauf der Kampfphase innerhalb eines Gebietes
```py
let teamAngreiferListe = Alle Teams die einen Angriff innerhalb des aktuell behandelten Gebiets
durchführen wollen, aufsteigend sortiert nach der Anzahl der Poms

while teamAngreiferListe.isNotEmpty():
    # Setze das Team mit den wenigsten Poms aus der teamAngreiferListe als Angreifer
    # (Zufall bei Gleichstand) und entferne es aus der Liste
    let angreifer = teamAngreiferListe.pop()
    # Setze das Team, das in diesem Gebiet von "angreifer" angegriffen wird, als "verteidiger"
    let verteidiger = getTarget(angreifer)

    # Berechne den Kampf zwischen aktuellem Angreifer und Verteidiger im Schema von
    # Unterunterabschnitt 2.6.5
    fight(angreifer, verteidiger)

    # Entferne andere Angreifer aus der Liste, wenn eigenes oder Verteidiger-Team
    # keine Poms mehr hat
    teamAngreiferListe.prune()

    # Berechne neu wer das Gebiet aktuell kontrolliert und aktualisiere den Status des Gebiets.
    # Diese Informationen werden erst in der Abschlussphase veröffentlicht und können auch erst dann
    # berechnet werden.
    gebiet.update()
```

Eine Kampfphase für ein Gebiet besteht immer aus mehreren Kämpfen, wobei die Kämpfe nachein-
ander stattfinden. Jedes Team das einen Angriff starten will, wird für einen Kampf als Angreifer
berücksichtigt. Um den jeweils nächsten Angreifer zu ermitteln, wird unter allen Angreifern immer
dieser mit den wenigsten Poms im Gebiet bevorzugt. Bei Gleichstand wird er zufällig aus den
Kandidaten mit den wenigsten Poms gewählt. Der Angreifer kämpft nun gegen das Team, das er
angreifen wollte. Das angegriffene Team wird hierbei als Verteidiger betitelt.

In Unterunterabschnitt 2.6.5 wird der Ablauf des Kampfes und wie die Ergebnisse zu verwerten sind
detailliert definiert und beschrieben.

Nach einem Kampf wird überprüft, ob Teams vollständig aus dem Gebiet entfernt wurden. Sind sie
in der aktuellen Kampfphase außerdem als zukünftiger Angreifer oder Verteidiger geplant, werden
die entsprechenden Kämpfe aus der Liste der aktuell noch in diesem Gebiet ausstehenden Kämpfe
entfernt.

#### 2.6.5 Berechnung eines Kampfes zwischen zwei Teams

Innerhalb des Kampfes werden zunächst die Angriffskräfte der beiden Teams bestimmt. Dies geschieht
abhängig vom Terrainmodifikator sowie von den Pom-Typen der eigenen und der Gegenseite. Der
Verteidiger bekommt hierbei einen Bonus, der als **Verteidigungsfaktor** bezeichnet wird.

Durch das Vergleichen der Angriffskräfte der Teams wird der Gewinner des Kampfes bestimmt,
ausgezeichnet durch die vergleichsweise höhere Angriffskraft. Um besonders viel stärkere Gewinner
zu begünstigen, wird noch eine sogenannte “Überhandreduktion” eingeführt, die den Effekt der
Angriffskraft des Verlierers umso mehr abschwächt, desto ungleicher das Verhältnis der Angriffskräfte
war.

Schließlich werden die EP-Verluste berechnet. Sie bestimmen, wie viele Poms aus beiden Teams
aus dem umkämpften Gebiet entfernt werden. Hierbei dient die gegnerische Angriffskraft als Basis
(ggf. beeinflusst durch die Überhandreduktion) und wird mit weiteren Faktoren wie der Kamp-
fintensität sowie dem Gewinner-/ und Verliererfaktor multipliziert. Diese Faktoren sind in der
Partie-Konfiguration definiert und ermöglichen die Steuerung der Intensität der Kämpfe (also wie vie-
le Poms vergleichsweise dabei verloren gehen) sowie eine mögliche Begünstigung oder Benachteiligung
von Gewinnern oder Verlierern des Kräftemessens.

Es folgt eine formelle Definition der relevanten Schritte.

**Notation.** Pom Typen $t \in \{F, W, P\}$ (Feuer, Wasser, Pflanze) von Team $X \in \{A, D\}$ (Angreifer
bzw. Verteidiger):

**Konstanten:**
- $m_{i \rightarrow j}$: Effektivitätsfaktor bei Angriff von Typ $i$ auf Ziel $j$ (z.B. Vorteil $1.25$, Neutral $1.0$ Nachteil $0.85$)
- $T_t$: Terrainmodifikator für Typ $t$ auf dem Terrain des Kampfes (z.B. Feuer auf Vulkanerden: $1.15$)
- $D_{bonus}$: Verteidigerbonus (z.B. $1.15$)
- $d_f$: Dominanzfaktor (z.B. $0.7$)
- $F_{winner}$: Gewinnerfaktor (z.B. $0.6$)
- $F_{loser}$: Verliererfaktor (z.B. $0.8$)
- $K$: Kampfintensität (z.B. $0.9$)

**Zwischenwerte:**
- $Poms_{X,t}$: Anzahl der Poms vom Typ $t$ in Team $X$ im umkämpften Gebiet
- $q_{X,t}$: Pom-Typenanteil von Typ $t$ eines Teams $X$
- $M_{X,t}$ Typenvorteil für Poms aus Team $X$ von Typ $t$ gegenüber gegnerischer Pomverteilung
- $KS_{X,t}$: Summe der Kampfstärken (KS) aller Poms vom Typtaus Team $X$
- $P_X^{roh}$: Rohe Angriffskraft (ohne möglichen Verteidigerbonus) eines Teams $X$
- $P_X$: Angriffskraft eines Teams $X$ mit gegebenenfalls berücksichtigtem Verteidigerbonus
- $dr$: Dominanzverhältnis (Berechnet sich aus Kräfteunterschieden der kämpfenden Teams)
- $p^{red}$: Überhandreduktion (Berechnet sich aus $dr$ und $df$)
- $EPV_X$: Energiepunktverluste eines Teams $X$ durch das Kampfgeschehen

**1) Pom Anteile der Teams, bzw. der jeweiligen Gegenseite Y**

Zunächst müssen die genauen Anteile der Pom-Typen aus beiden Teams errechnet werden. Dieser
Wert wird pro Team und Typ in $q$ festgehalten und errechnet sich durch den Quotienten aus der
Pom-Anzahl eines bestimmten Typen $t$, geteilt durch die Gesamtanzahl der Poms im Team.

Für jeden Typ $t$; für $X=A := D$ und umgekehrt für $X=D$ gilt $Y := A$:
$$
\begin{align}
q_{Y,t} = \frac{Poms_{Y,t}}{\sum_{j \in \{F,W,P\}} Poms_{Y,j}}
\end{align}
$$

**2) Typenvorteil gegen gegnerische Verteilung**

Anschließend wird für alle Typen der Vorteil gegen die gegnerische Typenverteilung bestimmt und in
$M$ festgehalten. Multipliziere hierzu für einen Typen $t$ den Effektivitätsfaktor gegen alle möglichen
Typen mit der gegnerischen Typenverteilung $q$.

Für jedes Team $X$ und jeden Typ $t$:
$$
\begin{align}
M_{X,t} = \sum_{j \in \{F,W,P\}} m_{t \rightarrow j} \cdot q_{Y,j}
\end{align}
$$

**3) Terrainmodifikatoren anwenden**

Um den Terrainmodifikator für den Kampf anzuwenden, wird dieser für jeden Typ passend mit
der Summe der Kampfstärken von Poms eines Typs $t$ pro Team multipliziert. Das Ergebnis ist die
modifizierte Kampfstärke für den Typ $t$ eines Teams $X$.

Für jedes Team $X$ und jeden Typ $t$:
$$
\begin{align}
KS'_{X,t} = KS_{X,t} \cdot T_{t}
\end{align}
$$

**4) Angriffskräfte berechnen**

Unter Zusammenführung der bereits berechneten Zwischenergebnisse ergibt sich die rohe Angriffskraft
der Teams (ohne Verteidigerbonus) als Summe über alle Pom-Typen, der Produkte der modifizierten
Kampfstärke und den Typenvorteilen.

Für jedes Team $X$:
$$
\begin{align}
P_{X}^{roh} = \sum_{j \in \{ F,W,P \}} KS'_{X,j} \cdot M_{X,j}
\end{align}
$$

Verteidigerbonus $D_{bonus}$ anwenden für das entsprechende verteidigende Team:
$$
\begin{align}
P_D = D_{bonus} \cdot P_D^{roh}, \quad P_A = P_A^{roh}
\end{align}
$$

**5) EP-Verluste beider Teams**

Finde Gewinner 'winner' des Kräftemessens (Verlierer sei 'loser'):
$$
(winner, loser) = \begin{cases}
(A,D), & P_A > P_D, \\
(D,A), & P_A \le P_D
\end{cases}$$

Wie auch hier zu sehen ist, wenn $P_A$ gleich $P_D$, dann entsprechen $winner:=D$ und $loser:=A$
($\Rightarrow$ Verteidiger begünstigt)

Um besonders viel stärkere Teams zusätzlich zu belohnen, wird die Überhandreduktion berechnet,
welche später die EP-Verluste des Gewinners reduzieren soll. Dafür wird zunächst das Dominanz-
verhältnis $dr$ als Verhältnis der beiden Angriffskräfte bestimmt, welches anschließend zusammen
mit dem Dominanzfaktor $df$ in eine Formel zur Berechnung der Überhandreduktionpredeingesetzt
wird.

Berechne $p^{red}$ somit wie folgt:
$$
\begin{align}
dr = \frac{P_{winner}}{P_{loser}} \\
p^{red} = \frac{1}{1+(dr-1) \cdot df}
\end{align}
$$

Letztlich werden die EP-Verluste (EPV) für jedes Team $X$ durch die gegnerische Angriffskraft
und zusätzliche Faktoren wie Gewinner-/Verliererfaktor, Überhandreduktion und Kampfintensität
bestimmt:

$$
\begin{align}
EPV_{winner} = (P_{loser} \cdot p^{red}) \cdot K \cdot F_{winner} \\
EPV_{loser} = (P_{winner}) \cdot K \cdot F_{loser}
\end{align}
$$

**6) Anwendung der EP-Verluste auf die Poms der Teams**

Dies geschieht im Round Robin Prinzip. Zuerst wird jeweils für beide Teams eine zufällige Reihenfolge
der drei Pom-Typen generiert (z.B. Wasser, Feuer, Pflanze). Dann wird in dieser Reihenfolge nach
und nach immer ein Pom des Typs an der Reihe entfernt und die Energiepunkte des Pom-Typen
vom verbleibenden Verlust entfernt. Dies geschieht so lange, bis entweder keine Poms mehr im Team
vorhanden sind oder der verbleibende Verlust aufgebraucht wurde. Wenn der verbleibende Verlust
kleiner ist als die Energiepunkte des aktuellen Pom-Typen, dann wird dieses Pom trotzdem noch
entfernt und der verbleibende Verlust auf 0 gesetzt. Wenn ein Team den Pom-Typen der an der Reihe
ist nicht oder nicht mehr im Gebiet besitzt, dann wird der Typ übersprungen und beim nächsten
fortgefahren. Dieser ganze Prozess geschieht für beide Teams unabhängig voneinander. Ein Beispiel
hierfür ist im folgenden Gesamtbeispiel gegeben.

**7) Kampfergebnis (übrige Poms)**

Nach den durch die EP-Verluste abgezogenen Poms, haben nun entweder beide Teams, eines von
beiden, oder keines von beiden noch Poms im behandelten Gebiet.

**Beispiel**

Es folgt ein Beispiel für einen Kampf zwischen zwei Trainer*innen. Die zur Berechnung relevanten
Werte in der Partie-Konfiguration seien:

- Pom-Vorteil = $1.25$
- Pom-Neutral = $1.0$
- Pom-Nachteil = $0.85$
- Terrainmodifikator-Einzigartig = $1.3$
- Terrainmodifikator-Geteilt = $1.15$
- Terrainmodifikator-Neutral = $1.0$
- Verteidigerbonus = $1.1$
- Kampfintensität = $0.9$
- Dominanzfaktor = $0.7$
- Gewinnerfaktor = $0.6$
- Verliererfaktor = $0.75$
- Feuer Poms: Kampfstärke(KS) = $7$, Energiepunkte(EP) = $6$
- Wasser Poms: KS = $5$, EP = $4$
- Pflanzen Poms: KS = $6$, EP = $5$

Damit berechnet sich das Kampfgeschehen wie folgt (Zahlen sind ggf. gerundet dargestellt, die
Ergebnisse beziehen sich jeweils auf Eingabewerte mit höherer Präzision):

Team A: Angreifer
6 Feuer Poms, 2 Wasser Poms und 0 Pflanzen Poms

Team B: Verteidiger
1 Feuer Poms, 1 Wasser Poms und 5 Pflanzen Poms

Terrain: Canyon

**\# Berechne Pom Anteile der Teams**

Team A: $q_A = \{ 'feuer': 0.75, 'wasser': 0.25, 'pflanze': 0.0 \}$

Team B: $q_B = \{ 'feuer': 0.143, 'wasser': 0.143, 'pflanze': 0.715 \}$

**\# Berechne Typenvorteile gegenüber der gegnerischen Verteilung**

Team A:
$$
\begin{gather*}
M_{A,F} = 1.0 \cdot 0.143 + 0.85 \cdot 0.143 + 1.25 \cdot 0.715 \approx 1.157 \\
M_{A,W} = 1.25 \cdot 0.143 + 1.0 \cdot 0.143 + 0.85 \cdot 0.715 \approx 0.929 \\
M_{A,P} = 0.85 \cdot 0.143 + 1.25 \cdot 0.143 + 1.0 \cdot 0.715 \approx 1.014 \\
\end{gather*}
$$

Team B:
$$
\begin{gather*}
M_{B,F} = 1.0 \cdot 0.75 + 0.85 \cdot 0.25 + 1.25 \cdot 0 \approx 0.963 \\
M_{B,W} = 1.25 \cdot 0.75 + 1.0 \cdot 0.25 + 0.85 \cdot 0 \approx 1.186 \\
M_{B,P} = 0.85 \cdot 0.75 + 1.25 \cdot 0.25 + 1.0 \cdot 0 \approx 0.95 \\
\end{gather*}
$$

**\# Berechne Kampfstärke Typ-Anteilig, abhängig von Terrainmodifikatoren**

Kampfstärke eines Typs = Anzahl Poms * KS des Typs * Terrainmodifikator für den Typ

Terrainmodifikator Canyon: $TM_C = \{'feuer': 1.15, 'wasser': 1.15, 'pflanze': 1.0 \}$

Team A: $KS′_A = \{'feuer': 6 \cdot 7 \cdot 1.15, 'wasser': 2 \cdot 5 \cdot 1.15, 'pflanze': 0 \cdot 6 \cdot 1.0 \}$
$= \{'feuer': 48.3, 'wasser': 11.5, 'pflanze': 0\}$

Team B: $KS′_B = \{'feuer': 1 \cdot 7 \cdot 1.15, 'wasser': 1 \cdot 5 \cdot 1.15, 'pflanze': 5 \cdot 6 \cdot 1.0 \}$
$= \{'feuer': 8.05, 'wasser': 5.75, 'pflanze': 30\}$

**\# Berechne Angriffskräfte der Teams gegeneinander**

Team A:
$P_A= KS′_A \cdot M_A = 48.3 \cdot 1.157 + 11.5 \cdot 0.929 + 0 \cdot 1.014 \approx 66.569$

Team B:
$P_B^{roh} = KS′_B \cdot M_B = 8.05 \cdot 0.963 + 5.75 \cdot 1.186 + 30 \cdot 0.95 \approx 43.076$

Team B ist Verteidiger, beziehe Verteidigerbonus mit ein:
$P_B = P_B^{roh} \cdot 1.1 \approx 47.384$

**\# Berechne EP-Verluste**

Gewinner (höhere Angriffskraft):
- $66.57$ ist größer als $47.388$ $\rightarrow$ Team A ist Gewinner

Überhandreduktion ($df$=Dominanzfaktor):
- $dr = 66.569 / 47. 388$
- $P^{red} = 1/(1 + (dr − 1) \cdot df) = 0.779$

EP-Verluste ($K$ = Kampfintensität):
- $EPV_A = P_B \cdot P^{red} \cdot K \cdot Gewinnerfaktor \approx 19.937$
- $EPV_B = P_A \cdot K \cdot Verliererfaktor \approx 44.934$

**\# Wende EP-Verluste auf Teams an**

Team A:
Zufällige Typ-Reihenfolge für Round Robin: Wasser, Feuer, Pflanze

— Runde 1 —
- Wasser: -1 Pom (4 EP), verbleibend: 1, Rest-Verlust: 15.937
- Feuer: -1 Pom (6 EP), verbleibend: 5, Rest-Verlust: 9.937
- Pflanze: keine Poms mehr - übersprungen

— Runde 2 —
- Wasser: -1 Pom (4 EP), verbleibend: 0, Rest-Verlust: 5.937
- Feuer: -1 Pom (6 EP, Rest-Verlust wird ganz verbraucht), verbleibend: 4, Rest-Verlust -> 0.00

Team B:
Zufällige Typ-Reihenfolge für Round Robin: Wasser, Pflanze, Feuer

— Runde 1 —
- Wasser: -1 Pom (4 EP), verbleibend: 0, Rest-Verlust: 40.934
- Pflanze: -1 Pom (5 EP), verbleibend: 4, Rest-Verlust: 35.934
- Feuer: -1 Pom (6 EP), verbleibend: 0, Rest-Verlust: 29.934

— Runde 2 —
- Wasser: keine Poms mehr - übersprungen
- Pflanze: -1 Pom (5 EP), verbleibend: 3, Rest-Verlust: 24.934
- Feuer: keine Poms mehr - übersprungen

— Runde 3 —
- Wasser: keine Poms mehr - übersprungen
- Pflanze: -1 Pom (5 EP), verbleibend: 2, Rest-Verlust: 19.934
- Feuer: keine Poms mehr - übersprungen

— Runde 4 —
- Wasser: keine Poms mehr - übersprungen
- Pflanze: -1 Pom (5 EP), verbleibend: 1, Rest-Verlust: 14.934
- Feuer: keine Poms mehr - übersprungen

— Runde 5 —
- Wasser: keine Poms mehr - übersprungen
- Pflanze: -1 Pom (5 EP), verbleibend: 0, Rest-Verlust: 9.934
- Feuer: keine Poms mehr - übersprungen -> keine Poms mehr übrig

**\# Kampfergebnis (übrige Poms)**

Team A:
- 4 Feuer Poms, 0 Wasser Poms und 0 Pflanzen Poms

Team B:
- 0 Feuer Poms, 0 Wasser Poms und 0 Pflanzen Poms

#### 2.6.6 Abschlussphase

In der Abschlussphase wickelt der Server einige **Regeln** ab, und prüft danach eine Reihe von
**Bedingungen** auf Erfüllung:

1. Poms werden zu einer bestimmten Chance freigelassen, wenn sie in der vorangehenden Versor-
    gungsphase nicht gefüttert werden konnten
2. Einnahmen bzw. Verluste von Gebieten
3. Ausscheiden von Trainer*innen
4. Eintritt von Siegesbedingungen

Das Freilassen von Poms erfolgt, falls der Beerenbedarf von Poms nicht voll erfüllt werden konnte.
Dabei werden die Poms, die in der vorangehenden Versorgungsphase nicht gefüttert wurden, zu einer
bestimmten Chance freigelassen, also aus Gebieten entfernt. Poms, die in der selben Runde erst
aufgestellt wurden, sind hierbei ausgenommen und werden für diese Runde als gefüttert betrachten.

Ein Gebiet ist entweder neutral oder wird von einer Trainerin oder einem Trainer kontrolliert. Für
das **Einnehmen und Kontrollieren von Gebieten** gelten außerdem folgende Regeln:

- Ein Gebiet wird eingenommen wenn die in der Partie-Konfiguration festgelegte Mindestanzahl
    von Poms, die nötig ist um das Gebiet einzunehmen, erreicht ist.
- Ein Gebiet kann eine Beerenfarm oder Arena besitzen, wodurch Trainer*innen eine höhere
    Anzahl an Poms benötigen, um dieses einzunehmen.
- Wenn in einem Gebiet mehrere Trainer\*innen Poms stationiert haben, dann wird letztendlich
    das Gebiet von dem oder derjenigen Trainer*in eingenommen bzw. kontrolliert, die oder der
    die meisten Poms darauf besitzt (wenn dies auch die Mindestanzahl an Poms erfüllt). Bei
    Gleichstand bleibt das Gebiet zunächst im vorherigen Zustand (neutral oder von der bisherigen
    Instanz kontrolliert), bis sich eine Mehrheit in einer folgenden Abschlussphase bildet. Sobald
    sich die Verhältnisse der Poms ändern, wird die Gebietskontrolle zur nächsten Abschlussphase
    ggfs. neu bestimmt, wobei vom einnehmenden Team ebenfalls die Mindestanzahl an Poms
    erfüllt sein muss.
- Sollten beispielsweise in einem Gebiet, das A gehört, ausschließlich Poms eines oder einer
    anderen Trainer*in B stehen, so geht das Gebiet an B über. Hierbei muss die in der Partie-
    Konfiguration festgelegte Mindestanzahl von Poms, um das Gebiet einzunehmen, wieder
    beachtet werden.
- Gebiete werden nach vorhergehender Einnahme nicht wieder neutral, und wird weiterhin von
    dem oder der Trainer\*in kontrolliert, der oder die es zuletzt eingenommen hat, bis es von einem
    oder einer anderen Trainer*in eingenommen wird. Ein Beispiel: Sei die Mindestanzahl für ein
    reguläres Gebiet 4 und das Gebiet wird aktuell von Trainerin A kontrolliert, welches jedoch
    kein Pom mehr dort platziert hat. Trainer B besitzt in dem selben Gebiet 3 Poms und Trainerin
    C hingegen 2 Poms. Das Gebiet wird zur Abschlussphase immer noch von A kontrolliert, auch
    wenn es keine Poms mehr darin besitzt, da weder B noch C die Mindestanzahl zur Einnahme
    erfüllen. A kann somit auch in der nächsten Aufstellungsphase weiterhin in diesem Gebiet
    Poms aufstellen.

Falls eine Spielerin oder ein Spieler durch eigenen Wunsch oder durch Disqualifikation aus dem Spiel
ausgeschieden ist, so bleiben alle zugehörigen Poms auf der Karte bestehen und die Spielerin/ der
Spieler wird fortlaufend behandelt wie wenn keine Aktionen mehr durchgeführt werden. Hierbei soll
nicht auf entfernte Spieler*innen “gewartet” werden, wenn gewisse Entscheidungszeiträume gegeben
sind.

Wenn Trainer\*innen keine Gebiete und auch keine Poms mehr besitzen, werden sie auch aus dem
weiteren Spielverlauf ausgeschlossen und können keine spielbezogenen Aktionen mehr ausführen,
jedoch noch bis zum Ende des Spiels zuschauen. Somit wird auch nicht mehr bei Spielzügen auf sie
gewartet. Haben Trainer*innen nur keine Poms mehr aber kontrollieren noch Gebiete, dann wird bei
Entscheidungen, die sich auf Poms Aktionen beziehen (Bewegungs- und Kampfphase) nicht mehr
gewartet. Umgekehrt gilt das für die Aufstellungsphase, wenn nur noch Poms gehalten werden, aber
aktuell keine Gebiete mehr kontrolliert sind.

Reduziert sich die Anzahl der aktiven Trainer\*innen, die noch Spielentscheidungen treffen können,
auf einen oder eine Trainer\*in, gewinnt diese*r.

Am Ende der Abschlussphase einer Runde wird ausgewertet, ob jemand eine **Siegesbedingung**
erfüllt, oder ob die maximale Rundenzahl erreicht ist. In diesem Fall endet die Partie. Andernfalls
beginnt die nächste Runde.


## 3 Zusätzliche Inhalte von Pomomon Arena Champions

### 3.1 Lobby & Ablauf

Nach dem Start des Spiels sollen die Spielenden in einem Startscreen eine Serververbindung zu einer
Partie aufbauen können und zur Auswahl haben, ob sie dem Spiel als zuschauender oder spielender
Client beitreten möchten. Hier sollen sie ihren Namen eingeben können, der während der Partie
angezeigt wird. Zudem soll es eine Hilfeseite geben, die die Spielregeln beinhaltet. Außerdem soll das
Spiel beendet werden können.

Anschließend gelangt der Spielende in eine Lobby, in welcher alle Spielenden mit jeweiligen Rollen
angezeigt werden. In dieser Lobby können die Spielenden ihre Trainerin bzw. ihren Trainer wählen,
was wiederum für alle sichtbar sein soll. Die Trainer\*innen können jeweils nur einmal ausgewählt
werden. Nach der Auswahl der Trainer*innen können sich die Spielenden als startbereit melden.
Wenn alle Clients bereit sind beginnt die Partie. Außerdem läuft in der Lobby ein Timer, wenn
mindestens zwei Spielende beigetreten sind. Treten weitere Clients der Lobby bei oder verlassen
andere diese, wird der Timer jedes Mal zurückgesetzt. Läuft der Timer aus, werden Clients, die sich
nicht selbst auf bereit gesetzt haben, automatisch auf bereit gesetzt und das Spiel startet direkt
im Anschluss, wenn dabei mindestens zwei Clients bereit waren. Die Länge des Timers ist in der
Partie-Konfiguration festgelegt.

Nachdem die Partie endet, sollen in einem Endscreen alle wichtigen Informationen, wie z.B. der oder
die siegende Trainer*in, angezeigt werden.

### 3.2 Chat

Nach dem Auswählen einer Game-Lobby sollen alle Clients die Möglichkeit haben mit den ande-
ren mitspielenden Trainer*innen zu kommunizieren. Dies geschieht über einen zentralen, von uns
bereitgestellten Chat-Server, der über WebSockets die Nachrichtenvermittlung übernimmt. Die
Kommunikation soll sowohl während der Partie als auch schon in der Game-Lobby möglich sein.

Der Chat-Server verwaltet verschiedene Channels, in denen alle auf dem Chat-Server registrierten
Nutzer*innen miteinander chatten können. Für die Nutzung des Chat-Servers müssen sich die
Clients zunächst mit Anmeldename und Passwort authentifizieren. Alles Weitere, sowie die genauen
API-Spezifikationen des Chat-Servers werden vom Standardkomitee festgelegt.

Der Client muss folgende Einstellungsmöglichkeiten für den Chat bereitstellen:
- Aktivierung/Deaktivierung der Chat-Funktion
- Konfiguration der Chat-Server-URL (für eigene Chat-Server-Instanzen)
- Auswahl zwischen temporärem Channel pro Spiel oder festem Channel

Die Zugangsdaten für den Chat-Server sollen vom Client persistent gespeichert werden können,
sodass beim Starten des Clients automatisch eine neue Session beim Chat-Server erstellt werden
kann. Sessions sind zeitlich begrenzt und müssen nach Ablauf erneuert werden.

Nach dem Senden einer Nachricht an den Chat-Server wird diese über WebSockets an alle anderen
Clients im selben Channel weitergeleitet. Die empfangenden Clients müssen diese Nachrichten
dann in einer geeigneten Form als Chatverlauf darstellen. Dabei müssen Clients die empfangenen
Textnachrichten darstellen und neue senden können. Die Kommunikation zum Chat-Server läuft
ausschließlich über die Clients (nicht über die Server-Komponente).

## 4 Funktionalität von Komponenten

Die einzelnen Komponenten des Multiplayer-SpielsPomomon Arena Championsmüssen bestimmte
Funktionalitäten zur Verfügung stellen und Anforderungen erfüllen. Dabei wird **zwischenverbindlichen Anforderungen**
und **optionalen Anforderungen** unterschieden. Optionale Anforderungen
und selbst erdachte Features können nach Absprache mit den Tutorierenden freiwillig implementiert
werden, dürfen aber nicht zu Inkompatibilitäten mit Komponenten führen, die diese nicht beinhalten.
Andere Komponenten sollten ggf. so gestaltet werden, dass sie optionale Features anderer Kom-
ponenten ignorieren, sofern Daten zu diesen in Nachrichten enthalten sind. Die Details regelt das
Standardkomitee.

### 4.1 Server

**Verbindlich:** Ein Server muss nicht-interaktiv über die Kommandozeile in Form eines Docker-
Containers gestartet werden können. Dabei können in einer vom Standardkomitee definierten Form
die nötigen Argumente (etwa Server Konfigurationsargumente oder Dateien mit Spielkonfigurationen)
übergeben werden.

**Verbindlich:** Der Server lädt beim Start eine Board- und eine Partie-Konfiguration. Falls optional
mehrere Partien bereitgestellt werden, können dies auch mehrere sein.

**Verbindlich:** Der Server erlaubt Clients, sich über das Netzwerk bei ihm für eine Partie als spielende
oder zuschauende Person oder KI zu registrieren. Die Information dieser Rolle wird anderen Clients
in einer gemeinsamen Lobby mitgeteilt.

**Verbindlich:** Der Server erlaubt bis zu sechs Clients (User- oder KI-Clients), sich über das Netzwerk
bei ihm für eine Partie als Mitspielende anzumelden, je nach der, durch die gesetzten Startfelder
festgelegten, maximalen Spielendenanzahl in der Board-Konfiguration.

**Verbindlich:** Wenn sich gemäß der Partie-Konfiguration ausreichend Clients beim Server registriert
haben, startet der Server eine Partie und wickelt sie gemäß der Spielregeln ab.

**Verbindlich:** Der Server erlaubt Clients sich als zuschauende Person auch für eine bereits laufende
Partie zu registrieren. Sie bekommen dann den aktuellen Spielzustand und zukünftige Updates
geschickt.

**Verbindlich:** Falls ein User-Client eine Pausierung der Partie wünscht, unterbricht der Server diese,
bis irgendeiner der User-Clients anzeigt, dass er weiterspielen möchte. KI-Clients dürfen keine Pausen
verlangen, und auch keine Pausen beenden.

**Verbindlich:** In Situationen, in denen der Server eine Nachricht vom Client nicht rechtzeitig
bekommt (definiert durch die Timeouts in der Partie-Konfiguration), sollte der Server tolerant
sein und die betroffenen Clients nicht direkt ausschließen. Der Server führt für diesen Client dann
einfach keine Aktion aus und entfernt ihn nicht sofort vom Spiel. Damit kann eine Partie manchmal
fortgesetzt werden, wenn ein Client kurzzeitig die Verbindung verliert, oder für eine Nachricht
zu lange braucht. Es kann im Standard festgelegt werden dieses Verhalten anzupassen (z.B. nach
dreimaligem Timeout den Client von der Partie auszuschließen).

**Verbindlich:** Falls ein Client seine Verbindung zum Server gänzlich verliert, so bleibt seine Session
zunächst bestehen. Ein Client kann sich erneut mit dem Server verbinden, und seine Session fortsetzen.
Falls der Client wegen einer Protokollverletzung ausgeschlossen wurde sollte das Wiederverbinden
nicht möglich sein.

**Verbindlich:** Falls ein Client sich nicht an das Kommunikationsprotokoll hält, oder eine nach den
Spielregeln unzulässige Aktion durchführen will, sendet der Server dem Client eine Nachricht mit
einer aussagekräftigen Fehlermeldung, beendet die Verbindung zu ihm und schließt ihn damit vom
weiteren Verlauf der Partie aus. Bei fehlerhaften Anfragen jeglicher Art, antwortet der Server mit
aussagekräftigen Antwort inklusive eines klaren Fehlercodes. Diese Fehlercodes werden durch das
Standardkomitee definiert.

**Verbindlich:** Der Server informiert alle Clients über die Aktionen der Spielenden und die Ereignisse,
die sich daraus ergeben haben, und den daraus resultierenden Spielzustand.

**Verbindlich:** Nach dem Beenden einer Partie beendet der Server die Verbindung zu allen Clients
und eröffnet eine neue Lobby.

**Verbindlich:** Der Server ist für die Durchsetzung und Einhaltung der Spielregeln verantwortlich, er
kümmert sich um einen ordentlichen Spielfluss und agiert für die Clients als einziger Kommunikati-
onspartner.

**Verbindlich:** Der Server sammelt über den Spielverlauf hinweg zusätzliche Statistiken über den
Spielverlauf und beteiligte Trainer\*innen, um diese am Ende zu präsentieren. Diese Informationen
werden gesendet sobald jemand gewonnen hat. Zu sammelnde Informationen beinhalten je für
alle Trainer\*innen: die eingesetzten/verlorenen Poms, Anzahl der eroberten/verlorenen Gebiete,
eingenommene/ausgegebene Beeren. Weiter sollen nötige Informationen gesammelt und weitergegeben
werden, die auch die Anzahl von Gebieten, Poms und Beeren über die einzelnen Runden hinweg
pro Trainer\*in betreffen, sodass diese für alle Trainer*innen im Client dargestellt werden können.
Weitere Statistiken sind zusätzlich denkbar.

**Optional:** Der Server schreibt alle Informationen in eine Logdatei, die zum Nachvollziehen des
Partieverlaufs nötig sind.

**Optional:** Sobald eine Partie gestartet wurde, öffnet der Server eine neue Lobby und ermöglicht
dadurch mehrere parallele Spiele über den selben Server.

**Optional:** Der Server bietet ein Webinterface, das es ermöglicht, aktuelle Spiele zu verfolgen oder
sich Informationen wie zum Beispiel die Zuschaueranzahl anzeigen zu lassen.

### 4.2 User-Client

**Verbindlich:** Der User-Client kann sich über das Netzwerk bei einem Server für eine dort angebotene
Partie registrieren.

**Verbindlich:** Der Client verfügt über einen Zuschauenden-Modus, mit dem es möglich ist, passiv
einem (gegebenenfalls auch bereits laufenden) Spiel zuzuschauen.

**Verbindlich:** Der User-Client teilt dem Server mit, dass er ein von einem Menschen gesteuerter Client
ist. Dabei müssen Spielende einen Namen angeben, um den Client entsprechend klar identifizieren
zu können.

**Verbindlich:** Der Client visualisiert das Spielgeschehen mittels einer graphischen Oberfläche. Dabei
sollten die Gebiete, Charaktere sowie Poms auf der Karte unterscheidbar dargestellt werden (etwa
durch unterschiedliche Materialien, Formen und Färbungen, eingeblendete Namen oder andere
Darstellungsmöglichkeiten), damit man als zuschauende Person erkennen kann, welche Teile des
Spielfeldes zu welchem oder welcher Trainer*in gehören.

Dabei sollen auf den Gebieten auch visuell die platzierten Poms und Pom-Typen der zumindest
zwei größten Teams pro Gebiet als tatsächliche Kreaturen dargestellt sein. Dies soll dabei sinnvoll
reduziert sein, sodass nur die Verhältnismäßigkeit hervorgeht und eine Übersicht bestehen bleibt.
Wenn das kontrollierende Team signifikant viel mehr Poms auf dem Gebiet haben sollte, genügt es
auch nur diese in dieser Form anzuzeigen. Dies ist bewusst eher offen formuliert, um auch kreativen
Ideen Raum zu lassen. Das Ziel ist es grundsätzlich, dass über die Landkarte verteilt in übersichtlicher
und bedeutender Form Poms durch die Gegend spazieren und gleichzeitig die Zugehörigkeits- und
Befestigungsverhältnisse von Gebieten so zum Vorschein kommen. Darüberhinaus muss es möglich
sein, die detaillierten Informationen von Gebieten einzusehen. Hierfür bietet sich beispielsweise
auch eine 2-Stufige Darstellung an, indem erstens vielleicht dauerhaft etwas wie kleine farbige
Punkte in Gebieten darstellen, welche Trainer\*innen sonst noch Poms in dem Gebiet platziert haben.
Wobei zweitens vielleicht ein Auswählen des Gebiets ein Menü ausfährt, in dem tatsächlich alle
Informationen zum Gebiet mit genauen Pom-Typzahlen pro Trainer\*in stehen. Es muss auf jeden Fall
auf eine sinnvolle Art und Weise möglich sein, alle Informationen zu Poms in jedem Gebiet einsehen
zu können. Diskussionen zur sinnvollen Umsetzung mit dem eigenen Team und den Tutor*innen ist
ausdrücklich erwünscht.

**Verbindlich:** Ereignisse im Spiel sollen dynamisch und mit Animationen angezeigt werden. Bei
Kämpfen soll auf den betroffenen Gebieten etwas visuell passieren, bei Bewegungen von Poms soll
sich tatsächlich etwas zwischen den Betroffenen Gebieten bzw. über die Wasserrouten bewegen, beim
Aufstellen und Freilassen von Poms soll etwas in den Gebieten visuell von statten gehen und bei
der Einnahme von Gebieten sollen ebenfalls Effekte auftreten. Eine zusätzliche Untermalung durch
Sounds ist darüberhinaus gerne gesehen. Bei solchen Animationen muss außerdem darauf geachtet
werden, dass ihre Dauer an die in der Partie-Konfiguration definierte Zeit für die jeweilige Phase
angepasst ist.

**Verbindlich:** Der Client zeigt während des Spiels neben der Landkarte und den damit verbundenen
Inhalten die nötigen Informationen an, um das Spiel vollumfänglich verfolgen zu können. Dazu
gehören unter anderem Informationen zu allen Mitspielenden (Gesamtanzahl der Poms, Gebiete,
Arenen und Beeren im Besitz), Informationen zur aktuellen Spielphase und zu laufenden Timern
sowie der Chat und weitere relevante Elemente.

**Verbindlich:** Über die grafische Oberfläche kann die spielende Person in den jeweiligen Phasen einer
Partie die möglichen Aktionen vornehmen. Der Client sollte dabei sicherstellen, dass nur gemäß der
Spielregeln zulässige Eingaben gemacht werden können. Darüberhinaus muss es auch die Möglichkeit
für sonstige Aktionen geben, wie beispielsweise das Eingeben und Absenden von Chatnachrichten
oder das Anfordern und Beenden von Pausen.

**Verbindlich:** Die Interaktion mit dem Client und die Durchführung von Spielaktionen soll möglichst
sinnvoll und intuitiv umgesetzt werden. Beispielsweise sollen bei den Bewegungen von Poms direkt
Poms in Gruppen von Typen in ein Nachbargebiet verschoben werden können, ohne dass für jedes
einzelne Pom das Ziel Gebiet angeklickt werden muss. Mit einer Anfrage sollen z.B. also direkt 4
Feuer Pom, 2 Wasser Pom und 0 Pflanzen Pom von Gebiet A nach B bewegt werden können. So
etwas könnte mit Slidern oder Knöpfen zum inkrementieren und dekrementieren gut umgesetzt
werden. Natürlich sind auch noch schönere Möglichkeiten denkbar. Ähnlich sorgfältig soll auch mit
anderen Interaktionen im Spiel umgegangen werden. Bei Fragen und für den Diskurs sind sowohl
das eigene Team als auch die Tutorierenden die richtigen Ansprechpartner.

**Verbindlich:** Der Client ermöglicht Spielenden einen Wunsch auf Pausierung der Partie anzugeben.
Wenn eine Partie pausiert ist, können alle Spielenden angeben, wenn sie eine Wiederaufnahme des
Spiels wünschen. Nur User-Clients dürfen eine Pausierung beantragen.

**Verbindlich:** Sollte die TCP-Connection, die der Websocket-Connection zugrunde liegt, abbrechen,
kann der Client sich durch einen Reconnect erneut zum Server verbinden. Nachdem Reconnect kann
der Client wie zuvor ganz normal an der Partie teilnehmen. Dies soll ebenfalls nach dem Schließen
des Clients noch möglich sein, sofern die Partie nach dem Neustart des Clients noch verfügbar ist.

**Verbindlich:** Am Ende einer Partie wird der oder die siegende Trainer*in angezeigt.

**Verbindlich:** Am Ende einer Partie werden Statistiken über den Partieverlauf angezeigt, darunter
vorhanden sind Informationen für alle Trainer\*innen: die eingesetzten/verlorenen Poms, Anzahl
der eroberten/verlorenen Gebiete, eingenommene/ausgegebene Beeren. Es sollen auch die Anzahl
von Gebieten, Poms und Beeren pro Trainer*in über die einzelnen Runden hinweg in Form eines
überlagerten Graphen dargestellt werden (ggf. ein Graph pro Informationstyp). Die Informationen
zu den Statistiken werden vom Server geliefert und sind davon abhängig. Weitere Statistiken sind
zusätzlich denkbar.

**Optional:** Der Client kann den Spielenden Funktionen anbieten, die ihn beim Wählen und Durch-
führen von Aktionen unterstützen. Bspw. kann die Künstliche Intelligenz eingebunden werden, um
Vorschläge für gute Aktionen zu liefern.

**Optional:** Der Client kann zusätzliche Komfort-Funktionen anbieten, um eine besonders komfortable
Bedienung bei der Eingabe von Aktionen zu ermöglichen. Bspw. könnte es einen Modus geben, in
dem man in der Kampfphase Gebiete nur anklicken muss, wodurch dort direkt das nächst stärkste
Team immer angegriffen wird.

**Optional:** Für den Chat kann der Client auch bereits im Startbildschirm die Möglichkeit bieten, in
einem allgemeinen Channel zu kommunizieren.

**Optional:** Für den Chat können die Anmeldedaten abgespeichert werden und vom Nutzenden
explizit aktiviert werden. Bei aktivierter Speicherung soll der Client beim Programmstart automatisch
versuchen, mit den gespeicherten Daten eine neue Session beim Chat-Server zu erstellen.

**Zusätzliche Hinweise:** Der Client muss die Landkarte nicht unbedingt durch zusammenhängende,
hexagonale Felder darstellen. Die hexagonale Struktur ist primär für gewisse logische Eigenschaften
wie beispielsweise die Berechnung von Wasserrouten wichtig, welche im Client aber anders dargestellt
werden könnten. Stattdessen könnte man beispielsweise nah am Originalspiel auch die Gebiete
dynamisch generieren und diese sich so aneinander angepasst nebeneinander platzieren. Eine generell
übersichtliche und nachvollziehbare Darstellung ist jedoch in jedem Fall erforderlich und mit den
Tutorierenden abzusprechen.

Darüberhinaus ist es denkbar, dass einzelne Gebiete nicht nur durch einfarbige Felder dargestellt
werden. Diese dürfen gerne durch charakteristische Elemente wie beispielsweise trockene Gräser in
Savannen, Bäume in Wäldern oder einfache kleine rote Pünktchen in den Vulkanerden bereichert
werden. Die vorgegebenen Farben bieten bei Gebieten, Poms und Trainer\*innen nur einen groben
Rahmen und sollen lediglich eine ähnliche farbliche Charakterisierung festlegen. Dadurch wird eine
einheitliche Erkennung von Elementen über verschiedene Darstellungsformen und Teams hinweg
gefördert. Die Elemente müssen somit also nicht einfarbig sein und können verhältnismäßig frei
gestaltet werden. Beispielsweise könnten alle Trainer*innen (sofern sie detaillierter dargestellt werden)
jeweils ein passendes Accessoire in ihrer Farbe mit sich tragen oder die Poms könnten mit mehreren,
aber wenigen Farben konzipiert sein, wobei die charakterisierende Farbe einen großen Teil einnimmt
und Farben anderer Poms gemieden werden. Kreative Ansätze zur unterschiedlichen Darstellung
können die Barrierefreiheit bezüglich möglicher Beeinträchtigungen der Farbwahrnehmung zusätzlich
zu einer Farbwahl mit sinnvollen Kontrasten unterstützen.

### 4.3 KI-Client

**Verbindlich:** Ein KI-Client muss nicht-interaktiv über die Kommandozeile in Form eines Docker-
Containers gestartet werden können. Dabei können in einer vom Standardkomitee definierten Form
die nötigen Argumente (IP und Port des Servers, Name des Clients, Schwierigkeitslevel, ...) übergeben
werden, damit der KI-Client sich mit einem bestimmten Server verbinden und einer Partie beitreten
kann. Nach dem Start findet keine Kommunikation zwischen der KI und dem Benutzenden mehr
statt. Die KI spielt völlig autonom.

**Verbindlich:** Die KI teilt dem Server mit, dass sie eine KI ist, und gibt dabei einen eigenen Namen
an. So können die Mitspieler sie klar von anderen verbundenen Clients unterscheiden.

**Verbindlich:** KI-Clients dürfen selbst keinen Wunsch auf die Pausierung einer Partie stellen, müssen
aber mit Pausierungen umgehen können. KI-Clients erlauben ihrem menschlichen Gegner eine
beliebig lange Pausierung, d.h. sie sprechen nie einen Wunsch nach Wiederaufnahme der Partie
aus.

**Verbindlich:** Die KI bestimmt in allen Phasen möglichst sinnvolle Aktionen innerhalb der in der
Partie-Konfiguration vorgegebenen Zeit, und teilt sie dem Server gemäß dem Nachrichtenprotokoll
mit.

**Verbindlich:** Die KI besitzt mindestens zwei verschiedene Schwierigkeitsstufen, von denen eine
beim Starten der KI ausgewählt werden kann. Über Kommandozeilenargumente können verschiedene
Intelligenzstufen oder Strategien für die KI eingestellt werden. Die genauen Bezeichnungen der
Parameter werden im Standard festgelegt. Bei beiden Schwierigkeitsstufen muss mindestens eine
Stufe eine fundierte Entscheidungslogik für jede Phase des Spiels einsetzen. Was genau als “fundierte”
Entscheidungslogik zu bewerten ist, ist mit den Tutorierenden während der Planung der Strategien
abzusprechen. Hierbei ist erwartet, dass die KI für ihre Entscheidungen pro Spielphase nicht mehr
als eine Sekunde benötigt. Unter der Voraussetzung, dass die Dauer des Denkvorgangs durch eine
bestimmte Parameterwahl (sofern so implementiert) auf weniger als eine Sekunde einstellbar ist und
die KI sonst auch noch länger nachdenken könnte, mit anderen Einstellungen, ist dies erlaubt. Die
Zeitbemessung bezieht sich hierbei auf eine Referenzhardware, die genauer spezifiziert wird, sobald
die Grenze tatsächlich von Bedeutung sein sollte. Grundsätzlich kann sich hierbei aber an einer
einfachen "bwcloud"$^1$ Instanz der Größenordnung "m1.medium" orientiert werden.

Die andere Schwierigkeitsstufe kann hingegen freier gewählt werden, sofern in jeder Spielphase über
mögliche Spielzüge entschieden wird. Zufällige Züge für jede Phase wären hierbei erlaubt, aber auch
das Mindestmaß. Bei genaueren Nachfragen zu den Anforderungen sind die Tutorierenden die ersten
Ansprechpartner*innen.

$^1$ https://wiki.bwcloud-os.de/; Accessed on 19.11.2025

**Optional:** Der KI-Client kann eine Schnittstelle anbieten, um in den User-Client eingebunden zu
werden. Die KI-Logik kann dann benutzt werden, um einer spielenden Person Aktionen vorzuschla-
gen.

**Optional:** Zur Festlegung von Default-Werten für die konfigurierbaren Parameter des KI-Clients
kann zusätzlich eine Konfigurationsdatei erstellt werden, die beim Start des KI-Clients eingelesen
wird. Diese Konfigurationsdatei muss mindestens die selben Parameter enthalten, die über die
Kommandozeile übergeben werden können. Zu beachten ist hier, dass die Kommandozeilenparameter
immer die oberste Priorität haben müssen. Sobald ein Parameter über die Kommandozeile festgelegt
wird, muss dieser verwendet werden anstatt dem Wert in der Konfigurationsdatei.

### 4.4 Editor

**Verbindlich:** Das Standardkomitee definiert JSON-Schemata für Partie- und Board-Konfigurationen.
Die mit dem Editor erstellten Ressourcen werden in diesem Format in Dateien gespeichert und
können zur weiteren Bearbeitung aus Dateien geladen werden.

**Verbindlich:** Board- bzw. Partie-Konfigurationen für das Spiel können über eine graphische Ober-
fläche erzeugt und bearbeitet werden.

**Verbindlich:** Beim Erzeugen einer neuen Konfigurationsdatei werden die Felder mit sinnvollen und
validen Standardwerten gefüllt, die dann editiert werden sollen. Für die Board-Konfigurationen wird
auch eine simple Landkarte erzeugt, die ebenfalls valide ist.

**Verbindlich:** Der Editor kann geladene oder erstellte Board- und Partie-Konfigurationen vali-
dieren. Offensichtlich unzulässige oder unsinnige Werte werden hervorgehoben. Dies gilt auch für
die Landkarte, besonders auch bezüglich verletzter Nachbarschaftsbedingungen oder ungültiger
Wasserrouten-Beziehungen. In jedem Fall muss vor der Speicherung klar ersichtlich sein, ob die
Konfiguration invalide oder valide ist. Wenn invalide Konfigurationen gespeichert werden können,
müssen auch solche mit dem gleichen Fehlertyp wieder geladen werden können.

Ob Nutzer*innen erlaubt wird, invalide Teilzustände zu erzeugen, ist größtenteils offen gestellt.
Generell soll aber auch auf die _Benutzerfreundlichkeit_ und “Intuitivität” bei der Durchsetzung von
Richtlinien zu invaliden Teilzuständen geachtet werden. Hierbei ist es zumindest gefordert, invalide
Wasserrouten-Konfigurationen während des Bearbeitungsprozesses der Landkarte zu erlauben, um
beim Setzen oder Manipulieren von Gebieten nicht regelmäßig mit Blockaden kämpfen zu müssen.

Ähnliche Ansätze könnten auch bei anderen Aspekten des Editors sinnvoll sein. Hier ist eine
Diskussion mit dem eigenen Team sowie den Tutorierenden erwünscht.

**Verbindlich:** Nach Angabe einer gewünschten Spielenden-Anzahl, Anzahl an Gebieten und Anzahl
an Inseln (Gruppe von Gebieten die zueinander über direkte Nachbarschaftsbeziehungen ohne
Wasserrouten erreichbar sind) präsentiert der Editor eine zufällig generierte Landkarte mit diesen
Eigenschaften. Wenn die Anzahl an Spielenden, Gebieten und Inseln nicht miteinander vereinbar
ist, soll beim Versuch, die Landkarte zu erzeugen, eine klare Fehlermeldung erscheinen, die den
Missstand erläutert. Es sind weitere Features denkbar, wie etwa die Option, eine entsprechend faire
Landkarte zu erzeugen, dass beispielsweise Arenen, Beerenfarmen und Startpositionen gleichmäßig
verteilt sind.

**Verbindlich:** Die Interaktion mit dem Editor und die Durchführung von nötigen Aktionen zur Bear-
beitung von Konfigurationswerten oder der Landkarte soll möglichst sinnvoll und intuitiv umgesetzt
werden. Beispielsweise soll das Verbinden von Gebieten durch Wasserrouten automatisch geschehen,
sodass nur die zwei zu verbindenden Gebiete jeweils ausgewählt werden müssen, um immer möglichst
valide Wasserrouten zu erzeugen. Das Platzieren oder Entfernen von Gebieten oder Wasserrouten
soll die visuelle Repräsentation von bestehenden Wasserrouten auch automatisch anpassen, sodass
sie valide bleiben, wenn möglich. Ähnlich sorgfältig soll auch mit anderen Interaktionen im Editor
umgegangen werden. Bei Fragen und für den Diskurs sind sowohl das eigene Team als auch die
Tutorierenden die richtigen Ansprechpartner.

**Optional:** Ein “Auto-Fix” Button erlaubt es direkt invalide Teilzustände innerhalb einer Konfigura-
tion mit möglichst kleinen Änderungen aufzulösen und zu korrigieren.

#### 4.4.1 Partie-Konfiguration

**Verbindlich:** Alle Einstellungen für ein Partie werden in einer Partie-Konfiguration gespeichert. Diese
wird vom Server aus einer Datei geladen. Enthaltene Konfigurationen sind bspw. erlaubte Zeitspannen
für Aktionen oder Animationen in den Rundenphasen, Rundenanzahl und Beerenmenge pro Gebiet,
etc. Außerdem spezifiziert sie die Faktoren bei Kämpfen zwischen Poms in Gebieten, die Poms
zu Beginn im Startgebiet, die Anzahl der Beeren zu Beginn sowie die sonstigen Eigenschaftswerte
von Poms. Natürlich zählen hierzu auch alle genannten Werte aus vorherigen Kapiteln. Zusätzliche
Konfigurationsaspekte, die noch nicht als solche genannt wurden, können durch das Standardkomitee
ergänzt werden, sofern sie sinnvoll einzubringen sind.

#### 4.4.2 Board-Konfiguration

**Verbindlich:** Die Board-Konfiguration enthält alle Informationen über die Landkarte. Diese Kon-
figuration wird vom Server aus einer Datei geladen. Die maximale Anzahl der Spielenden wird
hierbei inhärent durch die Anzahl der Startgebiete festgelegt. Für die Wasserrouten genügt es
grundsätzlich die verbunden Gebiete als Paare zu speichern, wobei zusätzliche Hilfsinformationen
durch das Standardkomitee eingeführt werden können.

## 5 Vorgaben zum Entwicklungsprozess

In diesem Kapitel wird beschrieben, wie das Entwicklungsprojekt ablaufen soll, und welche Regeln
dabei eingehalten werden sollen. Zusätzlich sind natürlich auch die Aufgabenstellungen und
Anforderungen in den Team-Meilensteinen zu beachten.

### 5.1 Begleitveranstaltung

In der Begleitveranstaltung zum Softwareprojekt und den Tutorien werden regelmäßig neue **Meilensteine**
und **Aufgaben** vorgestellt und besprochen. Neben diesem Lastenheft stellen auch diese
Aufgabenblätter Anforderungen des Auftraggebers an die Projektteams dar.

### 5.2 Moodle

Alle für das Softwareprojekt wichtigen Informationen und Dokumente werden über **Moodle** bereitgestellt.

Die **Mailing-Funktion von Moodle** ist der hauptsächliche Kommunikationskanal in Richtung
Projektteilnehmer, also sollten alle Teilnehmer sicherstellen, dass sie Moodle-Nachrichten zeitnah
empfangen und lesen. Dazu kann ggf. eine Weiterleitung per E-Mail eingerichtet werden.

Im Moodle-Kurs gibt es auch ein Forum, das alle Teams benutzen können, um Themen von
gemeinsamen Interesse zu diskutieren, Termine abzustimmen, etc. Projektteilnehmende können sich
auch jederzeit mit Fragen oder Vorschlägen an uns (den Auftraggebenden) wenden.

### 5.3 Git und Gitlab

Jedes Team muss alle Artefakte in seinem **Git Repository** auf **gitlab.uni-ulm.de** archivieren. Das
gilt insbesondere für Source Code und jegliche Dokumentation. Die Abgabe von Team-Meilensteinen
erfolgt über Commits mit entsprechenden Tags.

Die Issue-Tracker Funktion von **Gitlab** dient in der Implementierungsphase als Scrum Board.

### 5.4 Qualitätssicherung und Code-Analyse

Wir wollen im Verlauf des Entwicklungsprozesses die Qualität des Source Codes aufrechterhalten.
Jedes Teammitglied sollte den von ihm neu geschriebenen Code vor dem Push ins Repository
analysieren. Mit Continuous Integration können automatisch Tests ausgeführt und Applikationen
gebaut werden. Das Nutzen des Tools SonarQube ist auch empfohlen. Teams sollten auch regelmäßig,
etwa im Sprint Review, die Qualität der kompletten Codebase des Projekts begutachten, und die
Behebung erkannter Probleme als Tasks für den nächsten Sprint einplanen. Erfahrungsgemäß lohnt
es sich, in der Programmierphase Zeit in das Schreiben (und auch Aktualisieren) von Tests sowie
in automatische Codeanalysen und manuelle Reviews zu investieren, da ansonsten am Ende sehr
viel mehr Zeit aufgewendet werden muss, um eine Vielzahl spät erkannter Bugs im Quellcode mit
schlechter Qualität zu finden und zu beheben.

### 5.5 Docker

Um das Spiel vollständig verwenden zu können, muss man meist Komponenten von verschiedenen
Teams auf mehreren verschiedenen Plattformen zum Laufen bringen. Wir brauchen einen Editor
für Konfigurationsdateien, einen Server, der bis zu sechs spielende (KI-)Clients und auch potentiell
mehrere Clients als Zuschauende haben kann. Diese Komponenten sind oft in unterschiedlichen
Sprachen und unter verschiedenen Betriebssystemen entwickelt worden. Damit sie zuverlässig und
ohne aufwendige Build-Prozesse auf ggf. anderen Plattformen ausgeführt werden können, benötigen
wir eine robuste und flexible Lösung zum Paketieren dieser Komponenten. Dazu verwenden wir das
Containerization-Framework Docker.

Die Komponenten, die “headless” (also ohne graphische Oberfläche) betrieben werden (Server und
KI-Clients) sollen mit allen Abhängigkeiten als Docker-Images paketiert werden. Die gebauten Images
sollen in der jeweiligen Gitlab-Registry verfügbar sein. Dadurch können wir diese Komponenten bei
teamübergreifenden Integrationstests und Turnieren flexibel auf beliebigen Rechnern starten.

### 5.6 Tutorien und die Rolle der Tutorierenden

Jedes Team hat ein zugeordnetes **wöchentliches Tutorium** und **einen Tutor oder eine Tutorin**.
Die Tutorierenden sind gegenüber dem Team eine **vertretende Person der Auftraggebenden**.In
den Tutorien werden die von den Tutorierenden korrigierten Abgaben von den Team-Meilensteinen
besprochen. Die Tutorien sind auch dazu da, Verständnisprobleme zu beheben, als Einzelperson oder
als Team Feedback zu allen Aspekten des Projekts zu bekommen, oder jegliche Herausforderungen
und Schwierigkeiten zu besprechen. **Für die Tutorien besteht Anwesenheitspflicht.**

In der Implementierungsphase, während der ein an Scrum orientierter Entwicklungsprozess durchge-
führt werden soll, übernehmen die Tutorierenden gegenüber dem Team auch die Rolle des **Product
Owners**. Die Tutorien erfüllen dann auch die Rolle von Sprint Meetings. Auch dafür besteht
Anwesenheitspflicht.

### 5.7 Agiler Entwicklungsprozess

Im Softwareprojekt wird während der Implementierungsphase ein an Scrum orientierter agiler Prozess
durchgeführt.

Die Tutorierenden übernehmen jeweils die Rolle des Product Owners. Es finden Sprints mit Dauer
von einer Woche statt (evtl. manchmal auch 2 Wochen in beispielsweise der vorlesungsfreien Zeit
oder wenn es sich besonders anbietet→abzusprechen mit den Tutorierenden und Teammitgliedern).
Entsprechend gibt es Sprint Planning, Sprint Review und Sprint Retrospective Meetings.

Typischerweise findet an einem Tutoriumstermin zuerst Review und Retrospective für den vergan-
genen Sprint statt, und dann Planning für den kommenden. Dennoch sollte man diese Arten von
Meetings mit ihrem jeweils eigenen Inhalt und Ziel nicht vermischen, sondern gedanklich klar trennen,
und sauber der Reihe nach durchführen. Wir legen dabei Wert auf eine ordentliche Einhaltung des
Scrum-Prozesses. Dazu gehört auch ein sinnvoller Umgang mit zentralen Artefakten wie z.B. dem
Scrum-Board. “Agil” heißt nicht, dass man unstrukturiert vor sich hinprogrammiert und einfach
irgendwas macht. Bei diesem Projekt soll am Ende nicht nur ein irgendwie vage zusammengehaltenes
und vielleicht sogar einigermaßen funktionierendes Produkt herauskommen. Es soll stattdessen im
Rahmen eines geregelten Entwicklungsprozesses mit funktionierendem Projektmanagement eine
zuverlässig funktionierende und die Anforderungen erfüllende Anwendung mit hoher Qualität erstellt
werden.

### 5.8 Dokumentation

Die Teams verfassen zu jeder Komponente ein **Entwicklerhandbuch**, das im **Wiki** über mehrere
Seiten strukturiert bereitgestellt wird. Dieses Handbuch beschreibt die Architektur sowie die imple-
mentierten Funktionalitäten der jeweiligen Komponente. Es umfasst unter anderem UML-Diagramme,
Architekturentscheidungen, eingesetzte Design Patterns und, sofern relevant, Log-Konzepte und
API-Beschreibungen. Es ergänzt die “README”-Datei um detaillierte Informationen, die eine mögli-
che Weiterentwicklung oder Verwendung im Entwicklungsbereich einfacher zugänglich machen und
effizient und nahtlos gestalten soll. Bezüglich der UML-Diagramme ist mindestens ein übersichtliches
Klassendiagramm gefordert, das alle, für das Systemverständnis relevanten Elemente in Form eines
Domänenmodells zueinander in Beziehung stellt. Hierbei müssen nicht alle Assoziationen und Eigen-
schaften vollumfänglich dargestellt werden, dies wäre auch kaum möglich oder praktikabel in einer
übersichtlichen Art und Weise. Es soll jedoch die wesentlichen Interaktionen und Verantwortlichkeiten
der verschiedenen (Sub-)Komponenten abbilden und so gestaltet sein, dass Entwickler*innen mit
wenigen Blicken nachvollziehen können, wie das System aufgebaut ist und welche Aufgaben die einzel-
nen Komponenten übernehmen. Es ist sinnvoll, das Klassendiagramm bereits in der Planungsphase
zu entwerfen und dieses dann mit der Zeit während des Entwicklungsprozesses mit weiterzuentwickeln
und zu aktualisieren. Weitere Diagramme können das Verständnis darüberhinaus natürlich noch
weiter fördern und sind besonders bei der Messe von erhöhter Relevanz.

Die "**README**"-Datei selbst listet grundlegende Informationen zum Produkt auf und dient als effizi-
enter erster Einstiegspunkt. Sie enthält eine präzise Beschreibung des Produktes, eine Aufstellung der
verwendeten Technologien sowie die technischen Anforderungen für Nutzung und Weiterentwicklung.
Darüberhinaus umfasst sie eine Installationsanleitung für den Einsatz des Produktes und für die
Einrichtung der Entwicklungsumgebung (z.B., Linting, Tests, Kompilierung, Informationen zu den
verwendeten Lizenzen oder einen Verweis auf deren vollständige Auflistung sowie einen kompakten
Überblick über die Projektstruktur.

Besonders für die auf der Messe gehandelten Komponenten ist ein ordentliche dokumentiertes Projekt
mit einer übersichtlicher "README"-Datei und einem ausführlichem Entwicklerhandbuch ein gutes
Verkaufsargument, bzw. umgekehrt etwas, auf das man als Käufer achten sollte.

Selbstverständlich muss auch der geschriebene Source Code ausführlich kommentiert werden. Maß-
nahmen zur Qualitätssicherung wie Code-Analyse, Reviews oder Tests müssen auch nachvollziehbar
dokumentiert werden.

Für die Komponenten des Spiels mit denen normalerweise primär die Endbenutzer direkt interagieren
(Editor und Client), soll jeweils ein **Benutzerhandbuch** erstellt werden, das ihre Funktionalität
und Verwendung erklärt. Hierbei ist ein besonderes Augenmerk auf die verschiedenen Dialoge
und Interaktionsmöglichkeiten der Software zu legen. Nach dem Lesen des Benutzerhandbuchs
sollen Endbenutzer die Komponente im vollen Umfang bedienen können, um beliebige Aktionen
durchzuführen.

All dies ist besonders für die auf der Messe verkaufte Komponente wichtig, um den Käufer-Teams
eine leichte Einarbeitung und Weiterentwicklung zu ermöglichen. Die beiden Handbücher sollen in
sinnvoller Seiten-Struktur im Wiki der jeweiligen Komponenten organisiert und abgelegt werden.
Die “README”-Datei befinden sich im Wurzelverzeichnis der dazugehörigen Repositories der
Komponenten.

### 5.9 Standardkomitee

_Pomomon Arena Champions_ ist ein verteiltes System, welches Anforderungen an Interoperabilität
für die verschiedenen Komponenten, wie User-Clients, KI-Clients, Server und Editoren stellt. Jeder
korrekte/valide Client muss mit jedem korrekten/validen Server über das Netzwerk kommunizieren
können. Alle Clients und Server müssen die von den Editoren erstellten Konfigurationen verarbeiten
können.

Das bedeutet, umPomomon Arena Championsbetreiben zu können, müssen ein gemeinsames **Kommunikationsprotokoll**
und gemeinsame **Formate für Board- und Partie-Konfigurationen**
definiert werden, die von allen Teams in ihren Komponenten implementiert werden. Um das zu
erreichen, wird ein teamübergreifendes **Standardkomitee** gegründet.

Jedes Team bestimmt unter seinen Mitgliedern eine Person, die immer in das Standardkomitee ent-
sandt wird. Eine zusätzliche Person wird wöchentlich bestimmt, die ebenfalls beim Standardkomitee
mitwirkt. Das bedeutet, dass pro Team mindestens zwei Personen im Standardmeeting anwesend sein
müssen. Bis der Standard im Standardkomitee komplett festgelegt wurde, muss jedes Teammitglied
das Standardkomitee mindestens einmal besucht haben. Für die Sitzungen des Komitees besteht
Anwesenheitspflicht (für jeweils zwei Personen pro Team). Falls eine Person verhindert ist am
Standard teilzunehmen, müssen sich die Teams eigenständig um Ersatz kümmern.

Im Standardkomitee wird über verschiedene Entwürfe diskutiert. Diese Entwürfe beschreiben die
zur Implementierung benötigten Protokolle und Formate. Die vom Standardkomitee definierten
Kommunikationsprotokolle und Dateiformate werden im Standard-Repository versioniert, was den
Teams zur Verfügung gestellt wird. Falls es durch geänderte Anforderungen oder durch Erkenntnisse
bei der Implementierung nötig wird, die Standards anzupassen, zu erweitern, oder Fehler und
Widersprüchlichkeiten zu beheben, soll das Komitee diese Dokumente zeitnah überarbeiten. Die Idee
das Standards ist, dass die Studierenden selbst mitbestimmen wie das Kommunikationsprotokoll und
die Konfigurationsdateien aussehen sollen. Hierfür werden auch "Hausaufgaben" vergeben, in denen
Teams Vorschläge erarbeiten müssen. Dies alles geschieht unter der Leitung einiger Tutorierender,
die das letzte Wort über Inhalte und Ergebnisse des Standards haben.

### 5.10 Messe

Jedes Team implementiert einen **User-Client** und einen **KI-Client**. Von den übrigen beiden
Komponenten, **Server** und **Editor**, wählt jedes Team eine aus, die es implementiert. Die andere,
fehlende Komponente, die noch benötigt wird, um das komplette Multiplayerspiel zu haben, _kaufen_
die Teams dann auf einer Messe von einem anderen Team ein.

Die **Messe** wird ungefähr zur Halbzeit des Projekts stattfinden. Jedes Team muss bis dahin seinen
Server bzw. seinen Editor als fertiges, lauffähiges Package haben. Dazu gehören auch eine umfassende
Dokumentation (Benutzer-/Entwicklerhandbücher, Entwurfsdiagramme, etc.) sowie Tests. Auf der
Messe präsentiert dann jedes Team an seinem Stand seine Komponente den anderen Teams, denen
diese Komponente noch fehlt. Für jede verkaufte Lizenz bekommt das Team entsprechend Punkte
für den Highscore gutgeschrieben.

Umgekehrt muss sich jedes Team die ihm noch fehlende Komponente unter den von anderen
Teams angebotenen aussuchen. Nach dem Verkauf geht die Komponente mit Source Code und aller
Dokumentation, Tests, usw. in den Besitz des Käufers über, der ab da ganz allein für die Wartung
und ggf. Weiterentwicklung verantwortlich ist. Da die Teams also mit gekauften Komponenten selbst
weiterarbeiten müssen, sollte beim Kauf entsprechend Augenmerk darauf gelegt werden, eine gut
designte, wart- und erweiterbare Komponente mit hoher Testabdeckung und guter Dokumentation
zu erwerben. Die Programmiersprache sollte natürlich auch eine sein, mit der das erwerbende Team
vertraut ist.

Bei der Messe besteht Anwesenheitspflicht.

### 5.11 Turnier

Am Ende des Projektzeitraums wird ein Turnier stattfinden, in dem die **KI-Clients** der Teams
gegeneinander antreten. Die Partien werden vom Publikum über User-Clients im Zuschauenden-
Modus verfolgt. Dafür werden die schönsten User-Clients von den Tutoren ausgewählt. Das Turnier
ist eine Gelegenheit für die Teams, ihr Produkt vor einem größeren Publikum zu präsentieren, und
in einem spannenden Wettbewerb ihre geistigen Kräfte und Coding Skills aneinander zu messen.

### 5.12 Highscore und Preise

Während des Softwareprojekts wird ein **Highscore** geführt. Jedes Team bekommt Highscore-Punkte.
Es gibt beispielsweise Punkte für einen guten Entwicklungsprozess und verkaufte Komponenten auf
der Messe. Darüberhinaus behalten wir uns vor, bei herausragenden Leistungen oder besonderem
Engagement im Projekt Achievements zu vergeben, die mit zusätzlichen Punkten in den Highscore
eingehen.

### 5.13 Kriterien für die Abnahme

Um als Team eine erfolgreiche Projektabnahme zu erreichen und für das individuelle Bestehen des
Softwareprojekts müssen folgende Bedingungen erfüllt sein:

- Fristgerechte und korrekte Abgabe aller Team-Meilensteine mit ausreichender Bewertung.
- Regelmäßige Anwesenheit und Mitarbeit im Tutorium.
- Aktive Mitarbeit im Team. Dies wird durch die Tutorierenden dokumentiert.
- Gutes Arbeiten im Team (Kommunikation, Diskutieren bei Fragen und Problemen, unterein-
    ander Helfen bei Problemen, Organisation und Struktur im Team).
- Eigene Programmiertätigkeit in ausreichendem Umfang.
- Fristgerechte erfolgreiche Abnahmesitzung zum Ende des Projekts. Dazu gehört:
    - Vorlage einer lauffähigen Version der Software.
    - Umsetzung der Kernfunktionalität, d.h. aller verbindlichen Anforderungen.
    - Gute Qualität der entwickelten Software, mit sinnvoller Testabdeckung und nachgewiesen
    durch umfangreiche und dokumentierte Maßnahmen zur Qualitätssicherung.
    - Einhaltung des Scrum-Entwicklungsprozesses und sinnvolle Verwendung von Team-
    Repository und Gitlab.
    - Ordentliche Dokumentation der Software und des Projektverlaufs.
    - Das Verbinden zu dem von uns gestellten Turnier-Servers.
- Anwesenheit am Abschlussturnier ist empfehlenswert.

## Abnahmesitzung

Am Ende des Sommersemesters 2026 findet für jedes Team eine Abnahmesitzung statt, bei dem die
entwickelte Anwendung den Auftraggebern präsentiert und ihre Features demonstriert werden. Dabei
soll jedes Teammitglied seinen persönlichen Anteil am Ergebnis präsentieren. Weitere Informationen
werden in einem Abnahmesitzungsblatt zu gegebener Zeit bekanntgegeben.

> Have fun! Gotta Unit-Test ’Em All!
