# Silk & Shade

[English](../../README.md) · [简体中文](zh-Hans.md) · [繁體中文](zh-Hant.md) · [日本語](ja.md) · [한국어](ko.md) · [Français](fr.md) · [Deutsch](de.md) · **Español** · [Português](pt.md) · [Русский](ru.md)

Esta demo de Unity URP combina personajes de estilo animado con una simulación de tela en tiempo real. Arrastra hacia abajo el borde de una media y fíjate en cómo se pliega el estampado con la tela.

**[Probar la demo WebGL](https://csdjk.github.io/LcLGenshinImpact/viewer/)** · [Fondo de Windows (x64)](https://github.com/csdjk/LcL-SilkAndShade/releases/latest)

**Shogun Raiden** · 0:33

https://github.com/user-attachments/assets/1ebe75af-dc74-4901-ae2e-7ad2a309cf39

**Yae Miko** · 0:05

https://github.com/user-attachments/assets/a7537c81-d9e7-43bf-84f6-8a7476256769

**Keching** · 0:26 · [Descargar el vídeo (MP4)](https://raw.githubusercontent.com/csdjk/LcL-SilkAndShade/main/Docs/Demo/demo.mp4)

https://github.com/user-attachments/assets/b28c2343-26a4-40f8-928a-6ecaea6086d0

## Prueba la demo en el navegador

Usa los retratos de la parte superior para elegir entre Keching, Yae Miko, Shogun Raiden, Furina, Acheron y Jingliu. Cambia el idioma en **文A**. El navegador recordará tu elección.

- **[Empezar con Furina](https://csdjk.github.io/LcLGenshinImpact/viewer/#Furina)** El traje blanco viene con el pelo largo y el azul con el pelo corto. Después puedes cambiar solo el peinado. Arrastra el fondo para ver cómo se mueve el pelo desde atrás.
- **Lluvia** Activa el interruptor y pulsa **Lluvia** a su lado. Puedes ajustar la densidad, el tamaño y la velocidad de las gotas, la longitud de las estelas, la humedad y el brillo.
- **Tela y movimiento** La fuerza y la dirección del tirón cambian la forma del desgarro. Tira de las puntas del pelo, las mangas o los pendientes de Yae Miko y suéltalos para ver cómo vuelven a su sitio.

<details>
<summary>Ver capturas de pantalla y primeros planos de la tela</summary>

<p>
  <img width="49%" src="../../Docs/Demo/overview.jpg" alt="Personaje de cuerpo entero y vestuario">
  <img width="49%" src="../../Docs/Demo/presets.jpg" alt="Medias de rejilla seleccionadas en el vestuario">
</p>

<p>
  <img width="49%" src="../../Docs/Demo/stretch.jpg" alt="Desgarro al estirar la tela">
  <img width="49%" src="../../Docs/Demo/fold.jpg" alt="Pliegues bajo el borde de doble raya">
</p>

</details>

## Fondo interactivo para Windows

El personaje sigue con la mirada el puntero cuando lo mueves por una zona libre del escritorio. Mantén pulsada la tecla `Ctrl` y arrastra para girar el personaje o usa la rueda para acercar y alejar la cámara. Haz doble clic en el icono del área de notificación o pulsa `Ctrl + Alt + W` para abrir los controles. Al salir se restaura el fondo anterior.

[Instalación y controles (en chino)](../../Tools/Wallpaper/README.md)

## Vista previa de la tela en Unity

El repositorio incluye una herramienta independiente para previsualizar la tela. Los modelos de los personajes y la escena completa de la demo no están incluidos.

1. Abre la carpeta raíz del repositorio en **Unity 2021.3.0f1** y selecciona **Tools → Silk and Shade → Fabric Preview**.
2. Ajusta la fuerza con **Strength** y el ángulo con **Pull angle (degrees)**. Pulsa **Next** para comparar distintos desgarros con los mismos ajustes.

[Guía de integración (en chino)](../../Docs/Integration.md) · [Shaders](../../Assets/Shaders) · [Simulación de tela y cintas](../../Assets/Scripts/Stockings) · [Herramientas del editor](../../Assets/Editor)

## Licencia

El código y la documentación originales se distribuyen bajo la [licencia MIT](../../LICENSE). Los personajes, las ilustraciones y el audio pertenecen a sus respectivos titulares. Consulta los [avisos sobre contenido de terceros](../../THIRD_PARTY_NOTICES.md).

## Evolución de las estrellas en GitHub

<a href="https://www.star-history.com/#csdjk/LcL-SilkAndShade&amp;Date">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="https://api.star-history.com/svg?repos=csdjk/LcL-SilkAndShade&amp;type=Date&amp;theme=dark">
    <img alt="Total de estrellas de LcL-SilkAndShade a lo largo del tiempo" src="https://api.star-history.com/svg?repos=csdjk/LcL-SilkAndShade&amp;type=Date">
  </picture>
</a>
