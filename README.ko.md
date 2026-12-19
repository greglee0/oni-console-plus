# ONI Console+

[English](README.md) · [简体中文](README.zh-CN.md) · [繁體中文](README.zh-TW.md) · [Deutsch](README.de.md) · [Русский](README.ru.md) · **한국어**

*Oxygen Not Included*용 콜로니 콘솔입니다. 콜로니에서 **O** 키를 누르거나 화면 오른쪽의 산소 아이콘을 클릭하면 열립니다.

[Steam 창작마당](https://steamcommunity.com/sharedfiles/filedetails/?id=3859177580) · [다운로드](https://github.com/greglee0/oni-console-plus/releases/latest) · [변경 내역(영어)](CHANGELOG.md) · [소스에서 빌드(영어)](docs/build.md) · [출처(영어)](NOTICE.md)

![콘솔: 왼쪽은 지도 도구와 콜로니 스위치, 오른쪽은 생성기(스크린샷은 영어 화면)](docs/screenshots/console-generator.jpg)

## 무엇이든 배치

재료, 아이템, 생물, 식물, 건물을 검색한 뒤 지도를 클릭해 배치합니다. 오른쪽 창에는 선택한 대상에 맞는 항목만 나옵니다. 질량과 온도, 식물의 성장과 돌연변이, 생물의 나이와 길들임, 알의 부화 진행, 음식의 신선도, 건물 각 부분의 재료를 정할 수 있습니다. 항목을 우클릭하면 대량 생성, 복제체에게 전달, 즐겨찾기를 쓸 수 있습니다.

| 식물: 성장 단계와 돌연변이 | 건물: 원하는 재료로 |
| --- | --- |
| ![식물: 성장 단계와 돌연변이](docs/screenshots/placing-plants.jpg) | ![건물: 원하는 재료로](docs/screenshots/building-materials.jpg) |

## 지도 도구

채우기, 채취, 온도 변경, 잔해 정리, 종류별 파괴, 지도 드러내기. 한 번 클릭하면 도구가 켜지고 작은 창에서 바로 바꿀 수 있습니다. 영향을 받는 칸이 표시되며, 누른 채 끌어 칠하고 마지막 작업을 되돌릴 수 있습니다.

![파괴 도구는 영향을 받는 칸을 표시합니다](docs/screenshots/map-tool.jpg)

## 복제체 편집기

상태 수치 변경과 고정, 기술 해제, 특성 추가와 제거, 이름 변경, 순간이동.

![복제체 목록, 수치와 특성](docs/screenshots/duplicant-editor.jpg)

## 시작 복제체 직접 선택

기본은 꺼짐이며 **옵션 → 시작 및 프린팅 포드**에서 켭니다. 카드마다 **선택…** 버튼이 생겨 인물, 이름, 관심사 최대 3개, 특성, 스트레스와 기쁨 반응을 고를 수 있습니다.

| 카드마다 생기는 버튼 | 외모, 관심사, 특성 |
| --- | --- |
| ![카드마다 생기는 버튼](docs/screenshots/choose-starting-duplicants.jpg) | ![외모, 관심사, 특성](docs/screenshots/duplicant-designer.jpg) |

## 프린팅 포드: 새로 뽑기와 선택

기본은 꺼짐이며 같은 페이지에서 켭니다. **새로 뽑기**는 카드 한 장, **모두 새로 뽑기**는 포드 전체를 다시 뽑고, **선택…** 버튼으로 복제체나 지원품의 내용과 수량을 정합니다.

| 모든 카드에서 새로 뽑기와 선택 | 모든 지원품과 수량 |
| --- | --- |
| ![모든 카드에서 새로 뽑기와 선택](docs/screenshots/printing-pod.jpg) | ![모든 지원품과 수량](docs/screenshots/care-packages.jpg) |

## 콜로니 스위치

현재 콜로니에만 적용되며 다시 불러오면 모두 꺼집니다.

| 스위치 | 효과 |
| --- | --- |
| 무료 건설 | 연구와 재료 없이 게임의 건설 메뉴로 건설 |
| 빠른 건설 | 건설에 1 게임 초만 걸림. 시간 변경 가능 |
| 즉시 연구 | 선택한 연구가 즉시 완료됨 |
| 아이템 무제한 | 사용해도 재고가 줄지 않음 |
| 복제체 무적 | 피해, 질식, 배고픔, 스트레스 없음 |
| 전력 소모 없음 | 전력과 전선 없이 기계 작동 |
| 모든 연구 완료 | 켜져 있는 동안 모든 연구가 완료된 것으로 처리 |

## 설정

단축키, 언어, 일괄 수량, 건설 시간, 청사진 인쇄 속도, 난이도, 새 콜로니 기본 설정이 페이지별로 나뉩니다. 모드 메뉴의 **옵션**에서도 같은 설정이 열립니다.

게임 내 지원 언어: 简体中文, 繁體中文, English, Deutsch, Русский, 한국어.

![페이지별로 나뉜 설정](docs/screenshots/settings.jpg)

## 조작

| 입력 | 효과 |
| --- | --- |
| **O**(변경 가능) | 콘솔 열기 또는 닫기 |
| 좌클릭 또는 누른 채 끌기 | 도구 사용. 온도와 파괴는 칠하듯 사용할 수 있음 |
| 우클릭 | 도구를 넣고 지도로 돌아가기. 누르고 있으면 화면 이동 |
| Esc | 콘솔로 돌아가고, 다시 누르면 닫기 |

## 사용하기 전에

- 크게 바꾸기 전에 저장 파일을 백업하세요. 되돌리기는 지형과 온도만 복구하며 파괴된 건물, 식물, 생물, 아이템은 복구하지 못합니다.
- BCONI와 함께 켜지 마세요. 두 모드는 게임의 같은 메서드를 변경합니다.
- 저장 파일에서 샌드박스 모드를 켜면 업적을 영구히 얻을 수 없습니다. 콘솔이 먼저 물어봅니다.

## 설치

- **Steam 창작마당**(권장): [구독](https://steamcommunity.com/sharedfiles/filedetails/?id=3859177580)한 뒤 모드 메뉴에서 **ONI Console+** 모드를 켜세요. 업데이트는 자동입니다.
- **수동 설치**: [최신 릴리스](https://github.com/greglee0/oni-console-plus/releases/latest)의 `ONI-Console-Plus` 폴더를 `Documents/Klei/OxygenNotIncluded/mods/Local/`에 넣으세요. 두 방법 중 하나만 사용하세요.

## 라이선스

[MIT](LICENSE). 기능은 Menma의 BCONI를 참고했고 코드는 Claude와 GPT로 작성했습니다. [출처](NOTICE.md)를 참고하세요. Klei Entertainment와 관련이 없습니다.
