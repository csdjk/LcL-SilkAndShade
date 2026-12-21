# Silk & Shade

[English](../../README.md) · [简体中文](zh-Hans.md) · [繁體中文](zh-Hant.md) · [日本語](ja.md) · [한국어](ko.md) · [Français](fr.md) · [Deutsch](de.md) · [Español](es.md) · **Português** · [Русский](ru.md)

Esta demonstração em Unity URP combina personagens estilizados e simulação de tecido em tempo real. Arraste a borda da meia para baixo e veja como a estampa acompanha as dobras do tecido.

**[Testar no navegador](https://csdjk.github.io/LcLGenshinImpact/viewer/)** · [Papel de parede para Windows (x64)](https://github.com/csdjk/LcL-SilkAndShade/releases/latest)

**Shogun Raiden** · 0:33

https://github.com/user-attachments/assets/1ebe75af-dc74-4901-ae2e-7ad2a309cf39

**Yae Miko** · 0:05

https://github.com/user-attachments/assets/a7537c81-d9e7-43bf-84f6-8a7476256769

**Keqing** · 0:26 · [Baixar vídeo (MP4)](https://raw.githubusercontent.com/csdjk/LcL-SilkAndShade/main/Docs/Demo/demo.mp4)

https://github.com/user-attachments/assets/b28c2343-26a4-40f8-928a-6ecaea6086d0

## O que experimentar no navegador

Use os retratos no topo da tela para escolher entre Keqing, Yae Miko, Shogun Raiden, Furina, Acheron e Jingliu. Altere o idioma em **文A**. O navegador guarda sua escolha.

- **[Começar com a Furina](https://csdjk.github.io/LcLGenshinImpact/viewer/#Furina)** A roupa branca vem com cabelo longo e a azul com cabelo curto. Depois você pode trocar só o penteado. Arraste o fundo para ver o movimento do cabelo por trás.
- **Chuva** Ative a chuva e clique em **Chuva** ao lado do botão. Ajuste a densidade, o tamanho e a velocidade das gotas, o comprimento dos rastros, a umidade e o brilho.
- **Tecido e movimento** A força e a direção do puxão mudam o formato do rasgo. Puxe as pontas do cabelo, as mangas ou os brincos da Yae Miko e solte para ver como voltam à posição inicial.

<details>
<summary>Ver capturas de tela e detalhes do tecido</summary>

<p>
  <img width="49%" src="../../Docs/Demo/overview.jpg" alt="Personagem de corpo inteiro e guarda-roupa">
  <img width="49%" src="../../Docs/Demo/presets.jpg" alt="Meia arrastão selecionada no guarda-roupa">
</p>

<p>
  <img width="49%" src="../../Docs/Demo/stretch.jpg" alt="Rasgo no tecido esticado">
  <img width="49%" src="../../Docs/Demo/fold.jpg" alt="Dobras abaixo da borda com duas listras">
</p>

</details>

## Papel de parede interativo para Windows

A personagem acompanha o ponteiro com o olhar nas áreas livres da área de trabalho. Segure `Ctrl` e arraste para girar a personagem ou use a roda do mouse para ajustar o zoom. Clique duas vezes no ícone da bandeja do sistema ou pressione `Ctrl + Alt + W` para abrir os controles. Ao fechar o aplicativo, o papel de parede anterior é restaurado.

[Instalação e controles (em chinês)](../../Tools/Wallpaper/README.md)

## Prévia do tecido no Unity

O repositório inclui uma ferramenta independente para visualizar o tecido. Os modelos das personagens e a cena completa da demonstração não estão incluídos.

1. Abra a pasta raiz do repositório no **Unity 2021.3.0f1** e selecione **Tools → Silk and Shade → Fabric Preview**.
2. Ajuste a força em **Strength** e o ângulo em **Pull angle (degrees)**. Clique em **Next** para comparar rasgos diferentes com os mesmos ajustes.

[Guia de integração (em chinês)](../../Docs/Integration.md) · [Shaders](../../Assets/Shaders) · [Simulação de tecido e fitas](../../Assets/Scripts/Stockings) · [Ferramentas do editor](../../Assets/Editor)

## Licença

O código e a documentação originais estão sob a [licença MIT](../../LICENSE). Os direitos sobre personagens, ilustrações e áudio pertencem aos respectivos titulares. Consulte os [avisos sobre conteúdo de terceiros](../../THIRD_PARTY_NOTICES.md).

## Histórico de estrelas no GitHub

<a href="https://www.star-history.com/#csdjk/LcL-SilkAndShade&amp;Date">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="https://api.star-history.com/svg?repos=csdjk/LcL-SilkAndShade&amp;type=Date&amp;theme=dark">
    <img alt="Total de estrelas de LcL-SilkAndShade ao longo do tempo" src="https://api.star-history.com/svg?repos=csdjk/LcL-SilkAndShade&amp;type=Date">
  </picture>
</a>
