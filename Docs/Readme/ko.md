# Silk & Shade

[English](../../README.md) · [简体中文](zh-Hans.md) · [繁體中文](zh-Hant.md) · [日本語](ja.md) · **한국어** · [Français](fr.md) · [Deutsch](de.md) · [Español](es.md) · [Português](pt.md) · [Русский](ru.md)

Unity URP로 구현한 카툰 렌더링과 실시간 천 시뮬레이션을 체험할 수 있습니다. 스타킹 윗단을 아래로 당기면 주름을 따라 무늬가 접히는 모습을 볼 수 있습니다.

**[웹에서 체험하기](https://csdjk.github.io/LcLGenshinImpact/viewer/)** · [Windows 라이브 배경 화면(x64)](https://github.com/csdjk/LcL-SilkAndShade/releases/latest)

**라이덴 쇼군** · 0:33

https://github.com/user-attachments/assets/1ebe75af-dc74-4901-ae2e-7ad2a309cf39

**야에 미코** · 0:05

https://github.com/user-attachments/assets/a7537c81-d9e7-43bf-84f6-8a7476256769

**각청** · 0:26 · [시연 영상 다운로드 (MP4)](https://raw.githubusercontent.com/csdjk/LcL-SilkAndShade/main/Docs/Demo/demo.mp4)

https://github.com/user-attachments/assets/b28c2343-26a4-40f8-928a-6ecaea6086d0

## 웹에서 체험하기

화면 상단의 초상화를 눌러 각청, 야에 미코, 라이덴 쇼군, 푸리나, 아케론, 경류 중 한 명을 선택하세요. ‘文A’에서 바꾼 언어는 같은 브라우저에서 다음에도 유지됩니다.

- **[푸리나로 시작하기](https://csdjk.github.io/LcLGenshinImpact/viewer/#Furina)** 흰옷을 고르면 장발로, 파란 옷을 고르면 단발로 바뀝니다. 옷을 그대로 두고 머리 모양만 바꿀 수도 있습니다. 배경을 드래그해 뒤에서 머리카락이 움직이는 모습을 살펴보세요.
- **빗방울** 스위치를 켜고 옆의 ‘빗방울’을 누르면 빗방울 밀도, 크기, 흐르는 속도, 물자국 길이, 젖은 정도, 하이라이트를 조절할 수 있습니다.
- **천과 장식의 움직임** 당기는 힘과 방향에 따라 천이 찢어지는 모양이 달라집니다. 야에 미코의 머리끝이나 소매, 귀걸이를 당겼다가 놓으면 흔들리며 제자리로 돌아옵니다.

<details>
<summary>스크린샷과 원단 확대 이미지 보기</summary>

<p>
  <img width="49%" src="../../Docs/Demo/overview.jpg" alt="캐릭터 전신과 옷장 화면">
  <img width="49%" src="../../Docs/Demo/presets.jpg" alt="옷장에서 그물 무늬를 선택한 모습">
</p>

<p>
  <img width="49%" src="../../Docs/Demo/stretch.jpg" alt="천을 당겼을 때 생기는 찢어진 부분">
  <img width="49%" src="../../Docs/Demo/fold.jpg" alt="두 줄 무늬 윗단 아래에 생긴 주름">
</p>

</details>

## Windows 라이브 배경 화면

바탕 화면의 빈 곳에서 마우스를 움직이면 캐릭터가 포인터를 바라봅니다. `Ctrl`을 누른 채 드래그하면 회전하고 휠을 돌리면 확대하거나 축소합니다. 작업 표시줄의 알림 영역 아이콘을 두 번 클릭하거나 `Ctrl + Alt + W`를 눌러 조작 패널을 엽니다. 프로그램을 종료하면 원래 배경 화면으로 돌아갑니다.

[설치 및 사용 방법(중국어)](../../Tools/Wallpaper/README.md)

## Unity에서 원단 미리 보기

저장소에는 원단만 따로 볼 수 있는 미리 보기 도구가 있습니다. 캐릭터 모델과 데모 전체 씬은 포함되어 있지 않습니다.

1. **Unity 2021.3.0f1**에서 저장소의 루트 폴더를 열고 **Tools → Silk and Shade → Fabric Preview** 메뉴를 선택합니다.
2. **Strength** 항목에서 힘을, **Pull angle (degrees)** 항목에서 당기는 각도를 조절합니다. **Next** 버튼을 누르면 같은 조건에서 서로 다른 찢김 모양을 비교할 수 있습니다.

[연동 가이드(중국어)](../../Docs/Integration.md) · [셰이더](../../Assets/Shaders) · [천과 리본 시뮬레이션](../../Assets/Scripts/Stockings) · [에디터 도구](../../Assets/Editor)

## 라이선스

이 프로젝트에서 직접 작성한 코드와 문서에는 [MIT 라이선스](../../LICENSE)가 적용됩니다. 캐릭터, 그림, 오디오의 권리는 각 권리자에게 있습니다. 자세한 내용은 [출처 및 라이선스](../../THIRD_PARTY_NOTICES.md)를 확인하세요.

## 스타 수 추이

<a href="https://www.star-history.com/#csdjk/LcL-SilkAndShade&amp;Date">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="https://api.star-history.com/svg?repos=csdjk/LcL-SilkAndShade&amp;type=Date&amp;theme=dark">
    <img alt="GitHub의 LcL-SilkAndShade 누적 스타 수" src="https://api.star-history.com/svg?repos=csdjk/LcL-SilkAndShade&amp;type=Date">
  </picture>
</a>
