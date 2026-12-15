# ThreeDragons

Three dragons Game

Unity로 개발하는 삼국지 배경 게임 프로젝트입니다. 스팀과 안드로이드 출시를 목표로 하며, 코드는 오픈소스로 공개합니다.

## 시작하기

1. Unity Hub에서 이 폴더를 프로젝트로 추가합니다. (Unity 2022.3 LTS 권장, `ProjectSettings/ProjectVersion.txt` 참고)
2. 프로젝트가 열리면 `Assets/Scenes/Main.unity` 씬을 엽니다. (Main Camera와 `GameBootstrap` 오브젝트가 들어 있습니다)
3. Play를 누르면 장수 1,094명과 도시 120개 데이터가 로드되고, 타이틀 화면이 뜹니다. 씬에 UI를 따로 만들 필요는 없습니다(전부 코드로 생성).

씬이 열리지 않으면 대안으로, 새 씬을 만들고 빈 오브젝트(GameObject)에
`GameBootstrap` 스크립트(`Assets/Scripts/Core/GameBootstrap.cs`)를 붙인 뒤
Play를 눌러도 똑같이 동작합니다.

> .meta 파일 GUID는 `md5("ThreeDragons:" + 프로젝트 상대 경로)` 규칙으로
> 생성했습니다. 파일을 옮기거나 이름을 바꾸면 GUID가 경로와 어긋나므로,
> 그때는 Unity 에디터 안에서 이동하거나 .meta를 함께 옮기세요.

## 화면

Play하면 타이틀 화면(새 게임/불러오기/장수 도감/지도 보기/설정/도움말)이 뜨고,
게임 중에는 상단 버튼으로 장수/지도 화면을 전환합니다.
설정에서 BGM/효과음 볼륨, 음소거, 언어(한국어/English), 해상도/전체화면(PC)을
바꿀 수 있고 PlayerPrefs에 저장됩니다. ESC/안드로이드 뒤로가기는 패널 닫기 →
타이틀 복귀 순서로 동작합니다. 지도는 드래그/휠/핀치 줌을 지원합니다.

게임 화면과 주요 UI 미리보기입니다. 전투 그림은 3D 전투 기능을 설명하는
정적 개념도이며 실제 Unity 게임 화면 캡처는 아닙니다.

| 타이틀과 게임 시작 | 전국 지도와 세력 판도 |
|---|---|
| ![타이틀 화면 미리보기](docs/screenshots/title.png) | ![지도 화면 미리보기](docs/screenshots/map.png) |
| 장수 선택과 새 게임 시작 메뉴 | 도시 120개와 세력별 도시 색상, 이동 경로 |

| 장수 도감 | 와룡전식 전투 |
|---|---|
| ![장수 도감 미리보기](docs/screenshots/officers.png) | ![3D 전투 기능 개념도](docs/screenshots/battle-3d.png) |
| 세력·능력치 필터와 장수 상세 | 병종 공통 신체 비율, 안장에 접힌 기병 다리, 개별 공격과 낙마 판정 (개념도) |

### 전투 모델링 비교

전투 병사의 흉갑을 큐브 판에서 모서리가 깎이고 가운데가 볼록한 라멜라 판으로 교체했습니다. 기마병은 말 위의 승마 자세와 낙마 후 보병 다리 자세를 별도 상태로 구성합니다.

| 병사 본체 모델 전후 | 승마·낙마 모델 전후 |
|---|---|
| ![병사 본체 모델 전후](docs/screenshots/battle-soldier-model-preview.png) | ![승마와 낙마 모델 전후](docs/screenshots/battle-cavalry-mount-preview.png) |
| 직사각형 갑옷 판에서 둥근 라멜라 판과 세부 갑옷 구조로 개선 | 말 위 승마 자세와 낙마 후 보병 자세·쓰러진 말 상태를 분리 |

![라멜라 갑옷 판 전후 비교](docs/screenshots/lamellar-plate-render-preview.png)

- **병사 본체**: 좌측은 큐브형 흉갑과 단순 다리 구성, 우측은 라멜라 판과 개선된 갑옷 배치를 사용합니다.
- **승마 상태**: 기사는 말 옆면이 보이는 측면 카메라 기준으로 안장 위 높이와 접힌 다리 자세로 구성됩니다.
- **낙마 상태**: 기사는 보병 다리로 전환되고, 말은 옆으로 쓰러진 자세로 전환됩니다.
- 아래 이미지는 실제 Unity 에디터의 셰이더와 조명은 반영되지 않은 오프라인 모델링 비교입니다.

- **장수**: 세력 필터(전체/위/촉/오/기타), 이름 검색(한글/영문/한자), 능력치 정렬(통솔/무력/지력/정치/매력/이름). 행과 상세에 초상화(세력 색 + 이름 첫 글자 + 등급)가 표시됩니다.
- **지도**: 지형 배경(바다/육지/강/산맥을 코드로 그림) 위에 도시 120개를 위도/경도 좌표로 배치하고 연결선을 그립니다. 수도는 ★, 도시 색은 소유 세력 색, 왼쪽 아래에 세력 범례가 있습니다. 드래그로 이동, 마우스 휠로 줌, 도시를 클릭하면 오른쪽에 도시 정보와 연결된 도시 목록이 표시됩니다. 공격하면 전투 결과 패널이 뜹니다.
- **전투**: 보병·궁병·연노병·기마병·중장기마병은 매끈한 고밀도 절차적 메시로, 투석거와 충차는 별도 3D 오브젝트로 표현합니다. 병종이 달라도 병사의 전체 신체 비율과 크기는 같게 유지하며, 기병은 같은 길이의 다리를 무릎에서 접어 허벅지가 말 옆을 감싸고 발이 등자에 놓이도록 구성합니다. 말은 몸통·목·머리·관절이 이어지는 형태이며 중장기병은 말 갑옷도 착용합니다. 검병은 상체를 틀어 베고 창병·기병은 몸을 실어 찌르며, 궁수는 활시위를 당겨 포물선으로 화살을 쏩니다. 말에는 별도 피격 판정이 있어 화살을 맞으면 쓰러지고 기수는 낙마한 뒤 보병으로 계속 싸웁니다. 부대 이동과 진형 유지/돌격 명령도 지원합니다.

## 그림·음원 넣기 (선택)

아래 위치에 파일을 넣으면 자동으로 사용하고, 없으면 절차적 그림/무음으로
동작합니다.

> 현재 타이틀 그림과 유명 장수 초상화 8명(조조·유비·손권·제갈량·관우·
> 장비·여포·주유)은 저장소에 포함되어 있습니다. 유료 판매용 에셋 분리는
> 출시 전에 별도로 다시 할 예정입니다(2026-12-14 결정). 음원 폴더
> (`Assets/Resources/Audio/`)는 계속 `.gitignore`로 제외됩니다.

- 장수 초상화: `Assets/Resources/Commercial/Portraits/{장수 id}.png` (예: `cao_cao.png`).
  현재 포함된 그림은 바이너리 업로드 제한 때문에 `{장수 id}.img.b64.txt`
  (Base64 인코딩 JPEG) 형태로 들어 있고, 실행 시 디코딩해 표시합니다.
  실제 PNG 파일을 같은 위치에 넣으면 그쪽이 우선합니다.
- 타이틀 배경: `Assets/Resources/Commercial/Title/title.png` (현재는 `title.img.b64.txt` 형태)
- 지도 배경: `Assets/Resources/Commercial/Map/map_background.png`
- BGM: `Assets/Resources/Audio/BGM/title.ogg`, `map.ogg`
- 효과음: `Assets/Resources/Audio/SFX/click.wav`, `turn.wav`,
  `battle_win.wav`, `battle_lose.wav`, `recruit.wav` (ogg/mp3도 가능)

## 데이터 파일 위치와 로딩 방식

- 원본 데이터는 `Assets/Data/officers.json`(장수 1,094명), `Assets/Data/skills.json`(장수 특기), `Assets/Data/cities.json`(13주·도시 120개)에 있습니다. 출처와 책정 규칙은 `docs/DATA_SOURCES.md` 참고.
- 에디터에서 Play하면 `Assets/Data`를 직접 읽습니다.
- 빌드할 때는 `Assets/Editor/DataBuildPreprocessor.cs`가 빌드 직전에 두 파일을 `Assets/StreamingAssets/Data/`로 자동 복사하고, 빌드된 게임은 그쪽을 읽습니다(Android 포함). StreamingAssets 복사본은 `.gitignore`로 제외되어 저장소에는 원본만 남습니다.

## 한글 폰트

TextMeshPro 기본 폰트에는 한글이 없어서, 현재 UI는 legacy UI Text를 씁니다. 폰트는 OS에 설치된 한글 폰트(Windows 맑은 고딕, Android/리눅스 Noto Sans CJK KR, macOS Apple SD Gothic Neo 순)를 동적 폰트로 불러 씁니다. 기기마다 폰트가 달라질 수 있고, 한글 폰트가 없는 기기에서는 내장 폰트로 떨어져 한글이 깨질 수 있으니 출시 빌드(Steam/Android)에서는 전용 폰트 동봉을 권장합니다. UI 기준 해상도는 1280x720이고 CanvasScaler의 dynamicPixelsPerUnit=3으로 큰 화면에서도 글자가 선명하게 렌더링됩니다.

전용 한글 폰트(예: 나눔고딕, 본고딕 등 라이선스 확인 필요)로 바꾸려면:

1. 폰트 파일(.ttf/.otf)을 `Assets/Fonts/` 등에 넣습니다.
2. `Assets/Scripts/UI/UiFactory.cs`의 `Font` 프로퍼티가 그 폰트를 반환하도록 바꿉니다. 예: 인스펙터에서 지정하거나 `Resources.Load<Font>("Fonts/폰트이름")` 사용.

## 구조

- `Assets/Scripts/Core` — 게임 시작점(`GameBootstrap`), 게임 규칙, 설정(`GameSettings`), 다국어(`Localization`), 사운드 매니저
- `Assets/Scripts/Data` — 데이터 모델과 로더
- `Assets/Scripts/UI` — 타이틀/메인 화면, 장수 목록, 지도와 지형 배경, 초상화, 전투 결과 패널 (코드 생성 UI)
- `Assets/Data` — 장수·도시 데이터 JSON
- `Assets/Editor` — 빌드 전 데이터 복사 스크립트
- `docs/GAME_DESIGN.md` — 게임 기획 문서
- `docs/DATA_SOURCES.md` — 데이터 출처와 책정 규칙
- `docs/BUILD.md` — Android/Steam 빌드·출시 체크리스트와 스토어 이미지 규격
- `Packages/manifest.json` — Unity 패키지 목록

## 라이선스

Apache License 2.0. 그림·음악 등 상용 에셋은 저장소에 포함되지 않을 수 있습니다.
