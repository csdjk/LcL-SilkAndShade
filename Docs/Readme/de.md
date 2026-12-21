# Silk & Shade

[English](../../README.md) · [简体中文](zh-Hans.md) · [繁體中文](zh-Hant.md) · [日本語](ja.md) · [한국어](ko.md) · [Français](fr.md) · **Deutsch** · [Español](es.md) · [Português](pt.md) · [Русский](ru.md)

Diese Unity-URP-Demo zeigt stilisierte Figuren und interaktiven Stoff in Echtzeit. Zieh den Strumpfrand nach unten und beobachte, wie sich das Muster mit dem Stoff in Falten legt.

**[WebGL-Demo starten](https://csdjk.github.io/LcLGenshinImpact/viewer/)** · [Windows-Hintergrund (x64)](https://github.com/csdjk/LcL-SilkAndShade/releases/latest) · [Video herunterladen (MP4, 25.8 s)](https://raw.githubusercontent.com/csdjk/LcL-SilkAndShade/main/Docs/Demo/demo.mp4)

<p>
  <img width="49%" src="../../Docs/Demo/overview.jpg" alt="Figur in voller Größe mit Garderobe">
  <img width="49%" src="../../Docs/Demo/presets.jpg" alt="Netzstrümpfe in der Garderobe">
</p>

## Im Browser ausprobieren

Über die Porträts am oberen Rand wechselst du zwischen Keqing, Yae Miko, Shougun Raiden, Furina, Acheron und Jingliu. Unter **文A** wählst du die Sprache. Dein Browser merkt sich die Auswahl.

- **[Mit Furina starten](https://csdjk.github.io/LcLGenshinImpact/viewer/#Furina)** Zum weißen Outfit trägt Furina langes Haar, zum blauen kurzes. Danach kannst du die Frisur separat wechseln. Zieh am Hintergrund, um die Haare von hinten in Bewegung zu sehen.
- **Regen** Schalte den Regen ein und klicke neben dem Schalter auf **Regen**. Du kannst Dichte, Größe und Geschwindigkeit der Tropfen, die Spurlänge, die Nässe und den Glanz einstellen.
- **Stoff und Bewegung** Zugkraft und Zugrichtung bestimmen die Form des Risses. Zieh an Yae Mikos Haarspitzen, Ärmeln oder Ohrringen und lass los, um zu sehen, wie sie zurückschwingen.

<details>
<summary>Video und Nahaufnahmen des Stoffs ansehen</summary>

https://github.com/user-attachments/assets/b28c2343-26a4-40f8-928a-6ecaea6086d0

<p>
  <img width="49%" src="../../Docs/Demo/stretch.jpg" alt="Riss im gedehnten Stoff">
  <img width="49%" src="../../Docs/Demo/fold.jpg" alt="Falten unter dem doppelt gestreiften Strumpfrand">
</p>

</details>

## Interaktiver Hintergrund für Windows

Auf freien Desktopflächen folgt der Blick der Figur dem Mauszeiger. Halte `Ctrl` gedrückt und zieh mit der Maus, um die Figur zu drehen, oder zoome mit dem Mausrad. Ein Doppelklick auf das Symbol im Infobereich oder `Ctrl + Alt + W` öffnet die Steuerung. Beim Beenden wird der ursprüngliche Hintergrund wiederhergestellt.

[Installation und Bedienung (Chinesisch)](../../Tools/Wallpaper/README.md)

## Stoffvorschau in Unity

Das Repository enthält ein eigenständiges Werkzeug für die Stoffvorschau. Die Figurenmodelle und die vollständige Demoszene sind nicht enthalten.

1. Öffne das Stammverzeichnis des Repositorys in **Unity 2021.3.0f1** und wähle **Tools → Silk and Shade → Fabric Preview**.
2. Stelle die Zugkraft mit **Strength** und den Winkel mit **Pull angle (degrees)** ein. Klicke auf **Next**, um bei gleichen Einstellungen verschiedene Risse zu vergleichen.

[Integrationsanleitung (Chinesisch)](../../Docs/Integration.md) · [Shader](../../Assets/Shaders) · [Stoff- und Bandsimulation](../../Assets/Scripts/Stockings) · [Editor-Werkzeuge](../../Assets/Editor)

## Lizenz

Für den eigenen Code und die Dokumentation gilt die [MIT-Lizenz](../../LICENSE). Die Rechte an Figuren, Grafiken und Tonmaterial liegen bei den jeweiligen Rechteinhabern. Weitere Angaben findest du in den [Hinweisen zu Inhalten Dritter](../../THIRD_PARTY_NOTICES.md).

## GitHub-Sterne im Zeitverlauf

<a href="https://www.star-history.com/#csdjk/LcL-SilkAndShade&amp;Date">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="https://api.star-history.com/svg?repos=csdjk/LcL-SilkAndShade&amp;type=Date&amp;theme=dark">
    <img alt="Entwicklung der Sterne für LcL-SilkAndShade auf GitHub" src="https://api.star-history.com/svg?repos=csdjk/LcL-SilkAndShade&amp;type=Date">
  </picture>
</a>
