# Silk & Shade

[English](../../README.md) · [简体中文](zh-Hans.md) · [繁體中文](zh-Hant.md) · [日本語](ja.md) · [한국어](ko.md) · **Français** · [Deutsch](de.md) · [Español](es.md) · [Português](pt.md) · [Русский](ru.md)

Cette démo Unity URP associe rendu stylisé des personnages et simulation textile en temps réel. Faites glisser la bordure du bas vers la cheville et observez le motif suivre les plis du tissu.

**[Lancer la démo WebGL](https://csdjk.github.io/LcLGenshinImpact/viewer/)** · [Fond d’écran Windows (x64)](https://github.com/csdjk/LcL-SilkAndShade/releases/latest)

**Shogun Raiden** · 0:33

https://github.com/user-attachments/assets/1ebe75af-dc74-4901-ae2e-7ad2a309cf39

**Yae Miko** · 0:05

https://github.com/user-attachments/assets/a7537c81-d9e7-43bf-84f6-8a7476256769

**Keqing** · 0:26 · [Télécharger la vidéo (MP4)](https://raw.githubusercontent.com/csdjk/LcL-SilkAndShade/main/Docs/Demo/demo.mp4)

https://github.com/user-attachments/assets/b28c2343-26a4-40f8-928a-6ecaea6086d0

## Dans le navigateur

Les portraits en haut de l’écran permettent de choisir entre Keqing, Yae Miko, la Shogun Raiden, Furina, Achéron et Jingliu. Le menu **文A** permet de changer de langue. Le navigateur mémorise votre choix.

- **[Essayer avec Furina](https://csdjk.github.io/LcLGenshinImpact/viewer/#Furina)** La tenue blanche s’accompagne de cheveux longs et la bleue de cheveux courts. Vous pouvez ensuite changer la coiffure seule. Faites glisser le fond pour observer le mouvement des mèches de dos.
- **Pluie** Activez la pluie, puis cliquez sur **Pluie** à côté de l’interrupteur. Réglez la densité, la taille et la vitesse des gouttes, la longueur des traînées, l’humidité du tissu et les reflets.
- **Tissu et accessoires** La force et la direction de la traction modifient la forme de la déchirure. Tirez sur une mèche, une manche ou une boucle d’oreille de Yae Miko, puis relâchez pour voir le mouvement de retour.

<details>
<summary>Voir les captures d’écran et les gros plans du tissu</summary>

<p>
  <img width="49%" src="../../Docs/Demo/overview.jpg" alt="Personnage en pied et garde-robe">
  <img width="49%" src="../../Docs/Demo/presets.jpg" alt="Maille résille sélectionnée dans la garde-robe">
</p>

<p>
  <img width="49%" src="../../Docs/Demo/stretch.jpg" alt="Déchirure du tissu sous tension">
  <img width="49%" src="../../Docs/Demo/fold.jpg" alt="Plis sous la bordure à deux bandes">
</p>

</details>

## Fond d’écran interactif pour Windows

Le personnage suit le pointeur du regard sur les zones libres du bureau. Maintenez `Ctrl` et faites glisser la souris pour faire pivoter le personnage ou utilisez la molette pour zoomer. Double-cliquez sur l’icône de la zone de notification ou appuyez sur `Ctrl + Alt + W` pour ouvrir les commandes. Quittez l’application pour retrouver votre fond d’écran.

[Installation et commandes (en chinois)](../../Tools/Wallpaper/README.md)

## Aperçu du tissu dans Unity

Le dépôt contient un outil autonome de prévisualisation du tissu. Les modèles de personnages et la scène complète de la démo ne sont pas inclus.

1. Ouvrez le dossier racine du dépôt dans **Unity 2021.3.0f1**, puis choisissez **Tools → Silk and Shade → Fabric Preview**.
2. Réglez la force avec **Strength** et l’angle avec **Pull angle (degrees)**. Cliquez sur **Next** pour comparer plusieurs déchirures avec les mêmes réglages.

[Guide d’intégration (en chinois)](../../Docs/Integration.md) · [Shaders](../../Assets/Shaders) · [Simulation du tissu et des rubans](../../Assets/Scripts/Stockings) · [Outils de l’éditeur](../../Assets/Editor)

## Licence

Le code et la documentation d’origine sont sous [licence MIT](../../LICENSE). Les personnages, illustrations et sons appartiennent à leurs ayants droit respectifs. Voir les [mentions relatives aux contenus tiers](../../THIRD_PARTY_NOTICES.md).

## Évolution des étoiles sur GitHub

<a href="https://www.star-history.com/#csdjk/LcL-SilkAndShade&amp;Date">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="https://api.star-history.com/svg?repos=csdjk/LcL-SilkAndShade&amp;type=Date&amp;theme=dark">
    <img alt="Nombre cumulé d’étoiles de LcL-SilkAndShade sur GitHub" src="https://api.star-history.com/svg?repos=csdjk/LcL-SilkAndShade&amp;type=Date">
  </picture>
</a>
