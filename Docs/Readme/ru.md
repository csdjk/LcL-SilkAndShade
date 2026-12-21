# Silk & Shade

[English](../../README.md) · [简体中文](zh-Hans.md) · [繁體中文](zh-Hant.md) · [日本語](ja.md) · [한국어](ko.md) · [Français](fr.md) · [Deutsch](de.md) · [Español](es.md) · [Português](pt.md) · **Русский**

Демо на Unity URP показывает стилизованный рендеринг персонажей и симуляцию ткани в реальном времени. Потяните край чулка вниз и посмотрите, как узор повторяет складки ткани.

**[Запустить демо WebGL](https://csdjk.github.io/LcLGenshinImpact/viewer/)** · [Обои для Windows (x64)](https://github.com/csdjk/LcL-SilkAndShade/releases/latest)

**Сёгун Райдэн** · 0:33

https://github.com/user-attachments/assets/1ebe75af-dc74-4901-ae2e-7ad2a309cf39

**Яэ Мико** · 0:05

https://github.com/user-attachments/assets/a7537c81-d9e7-43bf-84f6-8a7476256769

**Кэ Цин** · 0:26 · [Скачать видео (MP4)](https://raw.githubusercontent.com/csdjk/LcL-SilkAndShade/main/Docs/Demo/demo.mp4)

https://github.com/user-attachments/assets/b28c2343-26a4-40f8-928a-6ecaea6086d0

## Что попробовать в браузере

Нажмите на портрет вверху экрана, чтобы выбрать Кэ Цин, Яэ Мико, Сёгуна Райдэн, Фурину, Ахерон или Цзинлю. В меню **文A** можно сменить язык. Браузер запомнит ваш выбор.

- **[Открыть демо с Фуриной](https://csdjk.github.io/LcLGenshinImpact/viewer/#Furina)** К белому наряду по умолчанию подобраны длинные волосы, к синему — короткие. Затем причёску можно сменить отдельно. Проведите мышью по фону с зажатой левой кнопкой, чтобы увидеть движение волос со спины.
- **Дождь** Включите дождь и нажмите «Дождь» рядом с переключателем. Можно настроить плотность, размер и скорость капель, длину следов, влажность ткани и яркость бликов.
- **Ткань и движение** Форма разрыва зависит от силы и направления натяжения. Потяните за прядь волос, рукав или серьгу Яэ Мико и отпустите, чтобы увидеть, как они возвращаются на место.

<details>
<summary>Скриншоты и крупные планы ткани</summary>

<p>
  <img width="49%" src="../../Docs/Demo/overview.jpg" alt="Персонаж в полный рост и меню гардероба">
  <img width="49%" src="../../Docs/Demo/presets.jpg" alt="Сетчатый узор в гардеробе">
</p>

<p>
  <img width="49%" src="../../Docs/Demo/stretch.jpg" alt="Разрыв при растяжении ткани">
  <img width="49%" src="../../Docs/Demo/fold.jpg" alt="Складки под краем чулка с двумя полосками">
</p>

</details>

## Интерактивные обои для Windows

Персонаж следит взглядом за указателем на свободном участке рабочего стола. Удерживая `Ctrl`, ведите мышь с зажатой левой кнопкой для поворота персонажа или крутите колёсико для изменения масштаба. Чтобы открыть панель управления, дважды щёлкните по значку в области уведомлений или нажмите `Ctrl + Alt + W`. При выходе из программы прежние обои восстановятся.

[Установка и управление (на китайском)](../../Tools/Wallpaper/README.md)

## Предпросмотр ткани в Unity

В репозитории есть отдельный инструмент для просмотра ткани. Модели персонажей и полная сцена демо в него не входят.

1. Откройте корневую папку репозитория в **Unity 2021.3.0f1** и выберите **Tools → Silk and Shade → Fabric Preview**.
2. Задайте силу натяжения ползунком **Strength** и угол ползунком **Pull angle (degrees)**. Нажмите **Next**, чтобы сравнить разные разрывы при тех же настройках.

[Руководство по интеграции (на китайском)](../../Docs/Integration.md) · [Шейдеры](../../Assets/Shaders) · [Симуляция ткани и лент](../../Assets/Scripts/Stockings) · [Инструменты редактора](../../Assets/Editor)

## Лицензия

Оригинальный код и документация распространяются по [лицензии MIT](../../LICENSE). Права на персонажей, графику и звук принадлежат их владельцам. См. [сведения о сторонних материалах](../../THIRD_PARTY_NOTICES.md).

## История звёзд на GitHub

<a href="https://www.star-history.com/#csdjk/LcL-SilkAndShade&amp;Date">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="https://api.star-history.com/svg?repos=csdjk/LcL-SilkAndShade&amp;type=Date&amp;theme=dark">
    <img alt="Число звёзд LcL-SilkAndShade на GitHub с течением времени" src="https://api.star-history.com/svg?repos=csdjk/LcL-SilkAndShade&amp;type=Date">
  </picture>
</a>
