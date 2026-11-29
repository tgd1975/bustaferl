# YT-Fenster

Minimaler YouTube-Wrapper für Windows 11 (C#/.NET 8, WinForms, WebView2).
YouTube ist in Edge per Family-Safety-Whitelist gesperrt und läuft nur in
dieser App. Der exe `YTFenster.exe` gibt man in Family Safety ein Zeitlimit.

**Stand: Phase 1 (Machbarkeitstest).** Die App lädt die Google-Anmeldung,
leitet danach zu YouTube weiter und protokolliert, was passiert. Sie hat
**keine Sperren und keine Härtung**. Über Links ist jede Website erreichbar,
und der Family-Safety-Webfilter greift darin vermutlich nicht. Die
Phase-1-exe nicht unbeaufsichtigt auf dem Notebook lassen.

## Inhalt

```text
yt-fenster/
  global.json          SDK auf .NET 8 festlegen
  src/YTFenster.csproj Projekt, Publish-Einstellungen, WebView2-SDK-Version
  src/Program.cs       Einstieg, Benutzerdatenordner, Log-Start
  src/MainForm.cs      Fenster mit WebView2, Startadresse, Protokollierung
  src/HostPolicy.cs    vorgesehene Host-Liste für Phase 2 (in Phase 1 nur Markierung)
  src/AppLog.cs        Logfile, URL-Bereinigung
.github/workflows/yt-fenster.yml   Windows-Build in GitHub Actions
```

## Build über GitHub Actions

Ein lokaler Windows-Build ist nicht nötig. Der Workflow
[`.github/workflows/yt-fenster.yml`](../.github/workflows/yt-fenster.yml)
läuft auf `windows-latest` bei jedem Push, der `yt-fenster/` oder den Workflow
selbst ändert. Liegt der Workflow auf dem Standard-Branch, lässt er sich
zusätzlich im Actions-Tab von Hand starten („Run workflow").

1. GitHub → Repository → **Actions** → Workflow **YT-Fenster** → letzten
   erfolgreichen Lauf öffnen.
2. Unten unter **Artifacts** `YTFenster-win-x64` herunterladen (ZIP,
   GitHub-Anmeldung nötig, Aufbewahrung 90 Tage).
3. Das ZIP enthält `YTFenster.exe` (self-contained, enthält .NET 8) und
   `WebView2Loader.dll`. Beide Dateien gehören zusammen in denselben Ordner.

Der Workflow prüft, dass beide Dateien entstanden sind und dass die exe die
Dateibeschreibung „YT-Fenster" trägt. Unter diesem Namen zeigt Windows die
App an. Anschließend startet er genau diese zwei Dateien aus einem leeren
Ordner auf dem Runner. Der Test gilt erst als bestanden, wenn das Log eine
abgeschlossene Navigation zur Google-Anmeldeseite zeigt. Der Publish legt
noch weitere Dateien ab (WPF-DLLs, XML-Doku). Die App braucht sie nicht,
deshalb kommen sie nicht ins Artefakt.

Kompilierprüfung ohne Windows (optional) mit dem .NET 8 SDK von Microsoft:

```bash
dotnet build yt-fenster/src/YTFenster.csproj
```

Die `dotnet-sdk-8.0`-Pakete von Ubuntu reichen dafür nicht, weil ihnen das
WindowsDesktop-SDK fehlt (Fehler MSB4019). Eine unter Linux gebaute exe hat
keine Versionsinfo. Zum Verwenden immer das Actions-Artefakt nehmen.

## Installation (im Admin-Konto)

Die exe gehört nach `C:\Program Files\YTFenster`. Dort darf ein
Standardbenutzer lesen und ausführen, aber nichts ändern oder ersetzen. Die
Rechte dieses Ordners nicht ändern.

1. Im Admin-Konto das ZIP entpacken.
2. PowerShell **als Administrator** im entpackten Ordner:

   ```powershell
   New-Item -ItemType Directory -Force "C:\Program Files\YTFenster"
   Copy-Item .\YTFenster.exe, .\WebView2Loader.dll "C:\Program Files\YTFenster\"
   Unblock-File "C:\Program Files\YTFenster\*"
   ```

   `Unblock-File` entfernt die Internet-Markierung des Downloads. Ohne diesen
   Schritt warnt SmartScreen beim ersten Start.

3. Startmenü-Eintrag für alle Benutzer anlegen (gleiche PowerShell):

   ```powershell
   $lnk = (New-Object -ComObject WScript.Shell).CreateShortcut(
     "C:\ProgramData\Microsoft\Windows\Start Menu\Programs\YT-Fenster.lnk")
   $lnk.TargetPath = "C:\Program Files\YTFenster\YTFenster.exe"
   $lnk.Save()
   ```

Die exe ist nicht signiert. Ist **Smart App Control** aktiv (Windows-Sicherheit
→ App- und Browsersteuerung), blockiert es unsignierte Programme
möglicherweise ganz. Das zeigt sich beim ersten Start im Test.

Update: neue Dateien genauso als Admin über die alten kopieren. Es gibt kein
Auto-Update und keinen Installer. Deinstallation: Ordner und Verknüpfung
löschen, im Kinderkonto zusätzlich `%LOCALAPPDATA%\YTFenster`.

## Zeitlimit in Family Safety

Die Bezeichnungen in Family Safety ändern sich gelegentlich. Sinngemäß:

1. Die App **einmal im Kinderkonto starten**. Erst danach taucht sie in der
   App-Liste von Family Safety auf, oft mit einiger Verzögerung.
2. [family.microsoft.com](https://family.microsoft.com) (oder die Family-Safety-App)
   → Kind auswählen → **Bildschirmzeit** → **Apps und Spiele** →
   App-Limits einschalten.
3. **YT-Fenster** (ggf. als `YTFenster` gelistet) auswählen → Limit festlegen:
   erlaubte Zeit pro Tag und erlaubter Zeitraum.
4. **Nicht** „Microsoft Edge WebView2" (`msedgewebview2.exe`) limitieren oder
   blockieren. Das ist die Browser-Engine, die auch Windows-Bestandteile und
   andere Programme nutzen.
5. youtube.com in der Edge-Whitelist weiterhin **nicht** freigeben.

## Phase 1: was testen, was zurückmelden

Alle Tests im **Windows-Konto des Kindes**, in dem Family Safety greift. Die
Google-Sitzung landet im Profil dieses Kontos und bleibt dort.

| Nr. | Test | Zurückmelden |
| --- | --- | --- |
| T1 | YT-Fenster über das Startmenü starten. | Startet die App? Meldung von SmartScreen, Smart App Control oder Family Safety? |
| T2 | Auf der Google-Anmeldeseite mit dem Kinderkonto anmelden. Fordert Google die Zustimmung eines Elternteils an, diese erteilen. | (a) klappt, YouTube erscheint, Profilbild oben rechts; (b) Ablehnung wie „Dieser Browser oder diese App ist möglicherweise nicht sicher": genauer Wortlaut, Screenshot; (c) Elternzustimmung: wie lief sie ab, ging ein neues Fenster auf? (d) anderes |
| T3 | Ein Video abspielen. | Läuft es? Ist die betreute Nutzung erkennbar (eingeschränkte Inhalte, Hinweis)? Blockiert Family Safety youtube.com **in der App** (Sperrseite)? |
| T4 | App schließen und neu starten, danach auch Windows neu starten. | Noch angemeldet? Kam die Google-Seite kurz oder gar nicht? |
| T5 | In Family Safety ein kurzes Limit für YT-Fenster setzen. | Erscheint YT-Fenster in der App-Liste, unter welchem Namen? Wird das Limit durchgesetzt (was passiert bei Ablauf)? Zählt Zeit weiter, wenn das Fenster minimiert ist und nur Ton läuft? |
| T6 | Im Kinderkonto `YTFenster.exe` **und** `WebView2Loader.dll` auf den Desktop kopieren, die exe in `Test.exe` umbenennen, starten. | Greift das Limit aus T5 auch für die Kopie? |
| T7 | In YouTube über das Profilbild abmelden. | Wo landet die App? |
| T8 | Nur falls T2 scheitert: im **Admin-Konto** in Edge mit dem Kinderkonto bei youtube.com anmelden, danach wieder abmelden. | Klappt es dort? Damit lässt sich trennen, ob WebView2 abgelehnt wird oder ob Google betreute Konten generell außerhalb von Chrome ablehnt. |

Vollbild bei Videos füllt in Phase 1 nur das Fenster. Echtes Vollbild kommt in
Phase 2.

Außerdem zurückschicken:

- `YTFenster.log` (und, falls vorhanden, `YTFenster.old.log`) aus dem
  Kinderkonto. Win+R → `%LOCALAPPDATA%\YTFenster` → Enter.
- Screenshots von Fehlerseiten.

Das Log enthält Zeitstempel, besuchte Adressen als Host und Pfad, nur die
**Namen** von URL-Parametern, Titel von Nicht-YouTube-Seiten, die **Namen**
der Google- und YouTube-Cookies (keine Werte), die WebView2-Version und den
User-Agent. Es enthält keine Passwörter, Cookie-Werte, Suchbegriffe oder
Video-IDs aus `?v=`. Pfade können Kanalnamen (`/@kanal`), Shorts-IDs oder
Video-IDs aus youtu.be-Links enthalten. Vor dem Versenden einmal durchsehen.

Bedeutung der Log-Kategorien:

| Kategorie | Bedeutung |
| --- | --- |
| `NAV` | Top-Level-Navigation beginnt (mit Kennzeichnung Weiterleitung / vom Nutzer) |
| `NAV-OK` / `NAV-FEHLER` | Navigation beendet, mit HTTP-Status bzw. Fehlerstatus |
| `SPA` | YouTube-interner Seitenwechsel ohne neue Navigation (History-API) |
| `POPUP` | Seite will ein neues Fenster öffnen |
| `COOKIES` | Cookie-Namen für `accounts.google.com` und `www.youtube.com`, nur bei Änderung |
| `PHASE 2 WÜRDE BLOCKIEREN` | Markierung: diese Navigation träfe die geplante Sperre. Phase 1 blockiert nichts. |

## Abweichungen von der Vorgabe

- **Artefakt ist exe + `WebView2Loader.dll`, nicht nur die exe.** Es ist ein
  Single-File-Publish, aber die native Loader-DLL ist nicht in die exe
  gepackt. Eingepackte native DLLs entpackt .NET beim Start nach
  `%TEMP%\.net\YTFenster\…` und lädt sie von dort. Dieser Ordner ist für das
  Kind beschreibbar. So liegt alles, was die App lädt, im geschützten
  Program-Files-Ordner. Zurück zur reinen exe:
  `IncludeNativeLibrariesForSelfExtract=true` in der `.csproj`.
- **„Blockierte Navigationen" im Phase-1-Log** sind (a) fehlgeschlagene
  Navigationen (`NAV-FEHLER`, z. B. wenn Google oder Family Safety etwas
  sperrt) und (b) Navigationen, die die Phase-2-Sperre blockieren würde
  (Markierung). Echtes Blockieren in Phase 1 würde den Machbarkeitstest
  verfälschen, falls Anmeldung oder Elternzustimmung einen Host brauchen,
  der nicht auf der Liste steht.

## Bekannte Lücken

Gilt für das Gesamtkonzept, also auch für die geplante Phase 2.

1. **Alles läuft im Kinderkonto.** Die Sperren der App wirken gegen
   Bedienung, nicht gegen Programmierung. Wer im eigenen Konto Programme oder
   Skripte startet, kann den Prozess manipulieren: Debugger, DLL-Injektion,
   Benutzer-Umgebungsvariablen wie `WEBVIEW2_ADDITIONAL_BROWSER_ARGUMENTS`
   (z. B. Remote-Debugging) oder `DOTNET_STARTUP_HOOKS`. Phase 2 kann die
   bekannten Variablen und Startup-Hooks abschalten. Gegen Debugger und
   Injektion hilft nur Anwendungssteuerung auf Windows-Ebene (App Control for
   Business, Smart App Control), und das ist nicht Teil dieses Projekts.
2. **Wie Family Safety eine App erkennt, ist nicht dokumentiert.** Läuft eine
   umbenannte Kopie ohne Limit (T6), ist das Zeitlimit umgehbar. Mögliche
   Gegenmaßnahme für Phase 2: Die App startet nur aus
   `C:\Program Files\YTFenster\`.
3. **Die Login-Prüfung erkennt „ein Google-Konto", nicht „das Kinderkonto".**
   Cookies verraten nicht, welches Konto angemeldet ist. Ein zweites, nicht
   betreutes Konto besteht die Prüfung ebenso. Das Kind könnte es sogar in der
   App über „Konto erstellen" auf accounts.google.com anlegen. Die Vorgabe
   „Nutzung immer im betreuten Kinderkonto" ist mit einer CookieManager-Prüfung
   allein **nicht erfüllbar**. Phase 2 kann die Registrierungsseiten sperren.
   Das konkrete Konto zu prüfen ginge nur über undokumentierte
   Google-Schnittstellen und wäre fragil.
4. **Cookie vorhanden heißt nicht Sitzung gültig.** Eine serverseitig beendete
   Sitzung (Passwortänderung, Gerät entfernt) bleibt lokal sichtbar, bis Google
   die Cookies beim nächsten Aufruf löscht. Dazwischen kann YouTube kurz
   abgemeldet erscheinen.
5. **YouTube wechselt Seiten intern ohne Top-Level-Navigation** (History-API,
   im Log als `SPA`). Eine Prüfung „nach jeder Top-Level-Navigation" sieht
   diese Wechsel nicht. Phase 2 muss zusätzlich bei `SourceChanged` prüfen.
6. **„youtube.com inkl. Subdomains" umfasst auch studio.youtube.com,
   music.youtube.com usw.** Wenn das nicht gewollt ist, muss die Liste enger
   werden.
7. **Unterframes sind nicht eingeschränkt** (wie vorgegeben). Eingebettete
   Fremdinhalte, etwa Werbung, laden. Klicks darauf, die eine Top-Level-Navigation
   oder ein Popup auslösen, sperrt Phase 2.
8. **Feste Host-Liste, kein Auto-Update.** Verlegt Google Anmeldung oder
   Zustimmung auf andere Hosts, schlägt die Anmeldung fehl, bis eine neue exe
   installiert ist. Ebenso kann Google die Anmeldung in eingebetteten Browsern
   jederzeit ablehnen. Phase 1 zeigt nur den heutigen Stand.
9. **Andere Programme mit eingebettetem Browser** (WebView2-, Electron- oder
   CEF-basierte Apps, z. B. Spiele-Launcher) unterlaufen den Edge-Webfilter auf
   dieselbe Weise. Das ist keine Lücke dieser App, aber eine des
   Gesamtkonzepts.
10. **Benutzerdaten und Log liegen im Profil des Kindes** und sind dort
    veränderbar. Löschen meldet ab (unkritisch). Das Log ist nicht
    manipulationssicher.
11. **Unsignierte exe:** SmartScreen warnt, Smart App Control blockiert
    möglicherweise.

## Phase 2 (offen, erst nach OK zu Phase 1)

Login-Pflicht über den CookieManager (Kriterium wird anhand der
`COOKIES`-Zeilen aus dem Phase-1-Log gewählt), Navigationssperre mit der Liste
aus `HostPolicy.cs` (ergänzt um das, was das Log zeigt), Härtung (DevTools,
Kontextmenü, Browser-Tastenkürzel, Downloads, Drag-and-drop), echtes Vollbild
für Videos.
