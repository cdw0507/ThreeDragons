# ThreeDragons

Three dragons Game

Unity로 개발하는 삼국지 배경 게임 프로젝트입니다. 스팀과 안드로이드 출시를 목표로 하며, 코드는 오픈소스로 공개합니다.

## 시작하기

1. Unity Hub에서 이 폴더를 프로젝트로 추가합니다. (Unity 2022.3 LTS 이상 권장)
2. 새 씬을 만들고, 빈 오브젝트(GameObject)에 `GameBootstrap` 스크립트(`Assets/Scripts/Core/GameBootstrap.cs`)를 붙입니다.
3. Play를 누르면 장수 1,000명과 도시 120개 데이터가 로드되고, 장수 목록 화면이 뜹니다. 씬에 UI를 따로 만들 필요는 없습니다(전부 코드로 생성).

## 화면

상단 버튼으로 두 화면을 전환합니다.

- **장수**: 세력 필터(전체/위/촉/오/기타), 이름 검색(한글/영문/한자), 능력치 정렬(통솔/무력/지력/정치/매력/이름). 장수를 클릭하면 오른쪽에 상세 정보와 능력치 바가 표시됩니다.
- **지도**: 도시 120개를 위도/경도 좌표로 배치하고 연결선을 그립니다. 드래그로 이동, 마우스 휠로 줌, 도시를 클릭하면 오른쪽에 도시 정보와 연결된 도시 목록이 표시됩니다. 연결선 색은 도하/산길 등 경로 종류를 나타냅니다.

## 데이터 파일 위치와 로딩 방식

- 원본 데이터는 `Assets/Data/officers.json`(장수 1,000명), `Assets/Data/cities.json`(13주·도시 120개)에 있습니다. 출처와 책정 규칙은 `docs/DATA_SOURCES.md` 참고.
- 에디터에서 Play하면 `Assets/Data`를 직접 읽습니다.
- 빌드할 때는 `Assets/Editor/DataBuildPreprocessor.cs`가 빌드 직전에 두 파일을 `Assets/StreamingAssets/Data/`로 자동 복사하고, 빌드된 게임은 그쪽을 읽습니다(Android 포함). StreamingAssets 복사본은 `.gitignore`로 제외되어 저장소에는 원본만 남습니다.

## 한글 폰트

TextMeshPro 기본 폰트에는 한글이 없어서, 현재 UI는 legacy UI Text와 Unity 기본 폰트를 씁니다. 기본 폰트는 실행 환경의 폰트로 대체되어 한글·한자가 표시됩니다.

전용 한글 폰트(예: 나눔고딕, 본고딕 등 라이선스 확인 필요)로 바꾸려면:

1. 폰트 파일(.ttf/.otf)을 `Assets/Fonts/` 등에 넣습니다.
2. `Assets/Scripts/UI/UiFactory.cs`의 `Font` 프로퍼티가 그 폰트를 반환하도록 바꿉니다. 예: 인스펙터에서 지정하거나 `Resources.Load<Font>("Fonts/폰트이름")` 사용.

## 구조

- `Assets/Scripts/Core` — 게임 시작점(`GameBootstrap`)
- `Assets/Scripts/Data` — 데이터 모델과 로더
- `Assets/Scripts/UI` — 장수 목록, 지도, 메인 화면 (코드 생성 UI)
- `Assets/Data` — 장수·도시 데이터 JSON
- `Assets/Editor` — 빌드 전 데이터 복사 스크립트
- `docs/GAME_DESIGN.md` — 게임 기획 문서
- `docs/DATA_SOURCES.md` — 데이터 출처와 책정 규칙
- `Packages/manifest.json` — Unity 패키지 목록

## 라이선스

Apache License 2.0. 그림·음악 등 상용 에셋은 저장소에 포함되지 않을 수 있습니다.
