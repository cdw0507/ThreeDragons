# ThreeDragons

Three dragons Game

Unity로 개발하는 삼국지 배경 게임 프로젝트입니다. 스팀과 안드로이드 출시를 목표로 하며, 코드는 오픈소스로 공개합니다.

## 도시 거리 배경 콘셉트

보행자와 건물의 크기 비례, 한나라 말기 목조 상점과 기와지붕을 살펴보기 위한 생성 콘셉트입니다. 게임에 적용된 화면은 아닙니다.

![한나라 말기 분위기의 중국 도시 시장 거리. 사람 크기의 상점과 성문, 기와지붕 건물이 거리 양옆에 이어집니다.](docs/city-street-concept.png)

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

- **장수**: 세력 필터(전체/위/촉/오/기타), 이름 검색(한글/영문/한자), 능력치 정렬(통솔/무력/지력/정치/매력/이름). 행과 상세에 초상화(세력 색 + 이름 첫 글자 + 등급)가 표시됩니다.
- **지도**: 지형 배경(바다/육지/강/산맥을 코드로 그림) 위에 도시 120개를 위도/경도 좌표로 배치하고 연결선을 그립니다. 수도는 ★, 도시 색은 소유 세력 색, 왼쪽 아래에 세력 범례가 있습니다. 드래그로 이동, 마우스 휠로 줌, 도시를 클릭하면 오른쪽에 도시 정보와 연결된 도시 목록이 표시됩니다. 공격하면 전투 결과 패널이 뜹니다.

### 도시 전경 (쿼터뷰) 미리보기

아래 이미지는 Unity 실행 캡처가 아니라, `CityQuarterView`의 슬롯 배치·건물 크기
공식·색상·도로·성벽·세부 개수를 그대로 재현한 오프라인 레이아웃 렌더링입니다
(`tools/render_city_quarter_previews.py`). 모든 사람은 초상화 칩이 아니라
걷는 전신 스프라이트(4프레임, 이동 거리로 프레임 전환·깜빡임 없음)로
표시됩니다: 장수는 갑옷·투구·망토·검, 순찰병은 투구·창·방패,
상인 남녀는 봇짐·주판/바구니(상 배지), 시민 남녀는 상투/치마(민 배지)로
구별됩니다. 장수 초상화는 대사 말풍선이 뜰 때만 그 안에 들어갑니다.
건물은 후한 실사풍(기와 팔작지붕·처마·기둥·창살·석축 기단·현판)으로
그려지며, 발전도가 높을수록 건물 규모와 곁채·2층·점포 유닛,
농지 구획, 성벽과 순찰이 늘어납니다. 민가는 소·중·대 주택이 섞인
동네로 그려지고, 장수는 직급에 맞는 크기(하위 소·중위 중·상위 대)의
민가 현관을 목적지로 삼습니다. 사람 키는 민가 한 채보다 작게 맞춰
건물 비율이 맞습니다. 장수와 시민은 건물에 도착하면 약 5초간 건물
안에 들어간 것으로 보이지 않다가 그 건물 현관에서 다시 나와 다음
목적지로 이동합니다. 플레이어가 사는 도시는 자택이 금테와 ★내 자택
표지로 보이고, 자택 크기는 직급 크기입니다(하위직급은 민가와 같은
크기, 직급이 오를수록 커지되 관청/궁전보다는 항상 작음). 정실·측실·
하녀는 자택 안에서만 움직입니다.
낮 화면에서도 순찰 범위를 부채꼴로 표시합니다.
첩보 잠입도 낮밤 구분 없이 계속 낮으로 표시합니다.

#### 대도시 · 낙양 (수도, 발전도 95)

![대도시 낙양 도시 전경](docs/images/city-quarter-large.png)

#### 중도시 · 하내 (발전도 55)

![중도시 하내 도시 전경](docs/images/city-quarter-medium.png)

#### 소도시 · 삭방 (변경, 발전도 22)

![소도시 삭방 도시 전경](docs/images/city-quarter-small.png)

#### 계략·첩보 잠입 (낮)

![첩보 잠입 낮 도시 전경](docs/images/city-quarter-spy-day.png)

#### 계절 변화 (같은 중도시 하내)

게임 월에 따라 3~5월 봄(꽃잎·연둣빛 농지), 6~8월 여름(짙은 녹음),
9~11월 가을(황금 농지·단풍·낙엽), 12~2월 겨울(눈 덮인 지붕·농지)로
도시 전경 색과 입자가 바뀝니다. 첩보 잠입도 계절은 반영하되 낮으로 표시합니다.

![하내 봄](docs/images/city-quarter-spring.png)

![하내 여름](docs/images/city-quarter-summer.png)

![하내 가을](docs/images/city-quarter-autumn.png)

![하내 겨울](docs/images/city-quarter-winter.png)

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
