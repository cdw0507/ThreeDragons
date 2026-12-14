# 코드 감사 보고서

감사 일자: 2026-12-14
대상: `Assets/Scripts` 전체 C# 22개 파일 + `Assets/Editor` 1개 (총 23개),
데이터 파일 5종(officers/cities/scenarios/skills/events.json)
기준: Unity 2022.3 LTS, C# 9

## 검사 방법

1. 전체 파일 정독 (API 존재 여부, using, 타입, 접근 제한자, 이벤트 시그니처,
   JsonUtility 직렬화 제약, Resources/StreamingAssets 경로, legacy UI Text 사용법)
2. **실제 C# 컴파일러 타입 검사**: 이 환경에는 Unity가 없어서, UnityEngine /
   UnityEngine.UI / EventSystems / Networking / UnityEditor의 사용 중인 API를
   실제 시그니처대로 재현한 스텁(stub)을 만들고 .NET 8 SDK(Roslyn)로 전체
   스크립트를 컴파일했습니다.
   - 에디터 정의(`UNITY_EDITOR;UNITY_2020_1_OR_NEWER;UNITY_STANDALONE`): 오류 0
   - 플레이어 정의(`UNITY_2020_1_OR_NEWER;UNITY_ANDROID`, Editor 폴더 제외): 오류 0
   - 스텁은 감사 도구일 뿐 저장소에 포함되지 않습니다. Unity 실제 API와
     시그니처가 다르게 재현된 부분이 있으면 그 부분은 검사로 못 잡습니다.
3. tree-sitter C# 문법 검사: 23개 파일 전부 오류 없음
4. 데이터-모델 대조 스크립트: JSON 키와 모델 클래스 필드, 참조 무결성
   (도시/장수/세력 id), 중복 id, 색상 형식, 좌표 범위 검사
5. `tools/simulate.py` 실행 확인 (4개 시나리오 시뮬레이션 정상 종료)

## 발견·수정한 문제

### 컴파일 에러 (실제로 빌드가 깨지는 문제) — 1건

1. **MapView.cs `ShowCity` 미할당 변수 사용 (CS0165)**
   `bool show = c != null && _cityPos.TryGetValue(c.id, out pos);` 뒤에
   `if (show) _highlight.anchoredPosition = pos;` 로 쓰면, 단락 평가 때문에
   컴파일러가 `pos` 할당을 보장할 수 없어 컴파일 에러가 됩니다.
   → `Vector2 pos = Vector2.zero;` 로 초기화해 수정. 이게 이번 감사에서
   찾은 유일한 실제 컴파일 에러입니다.

### 런타임 오류 위험 — 수정 완료

2. **GameDataLoader 에디터 경로**: `file://` + `Application.dataPath` 방식은
   프로젝트 경로에 공백·한글·`#` 등이 있으면 로드가 실패할 수 있습니다.
   → 에디터에서는 `File.ReadAllText`로 직접 읽도록 변경. 빌드(Android 등)는
   기존 StreamingAssets + UnityWebRequest 유지.
3. **데이터 로드 검증**: officers/cities/scenarios 중 하나라도 비어 있으면
   조용히 빈 게임이 뜨는 대신 오류 메시지를 표시하도록 했습니다.
   특기 배정(assignments)의 null 항목도 건너뜁니다.
4. **Dictionary null 키 예외**: `TryGetValue(null, ...)`는
   ArgumentNullException을 던집니다. 세력/장수/도시 id가 null일 수 있는
   조회 지점(GameState 전반, SaveGame 복원, MapView, OfficerListView 등)에
   null/빈 문자열 가드를 넣었습니다.
5. **TryRecruit 자금 선지출 버그**: 도시가 없는 세력이 등용에 성공하면
   자금을 쓰고 나서 `OfficerCity[officerId]`에서 KeyNotFoundException이
   날 수 있었습니다. → 도시 보유 검사를 지출 전으로 옮기고 배치 결과를
   확인하도록 수정.
6. **MainScreen 등용 패널**: 등용 실패 안내 행을, 새 패널을 만든 뒤 파괴된
   옛 패널(content)에 붙이고 있었습니다. → 새 패널의 content를 반환받아
   거기에 붙이도록 수정.
7. **MapView 범례**: 살아 있는 세력이 하나도 없으면 행 수가 0이 되어
   0으로 나누는 오류가 날 수 있었습니다. → 빈 범례 처리 추가.
8. **MapView 도시 정보**: `_state.Cities[c.id]` 직접 인덱싱을 TryGetValue로
   바꾸고, importance가 범위 밖이어도 별(★) 문자열 생성이 깨지지 않게
   0~5로 제한했습니다. 도시 목록이 비어 있어도 지도 경계 계산이
   깨지지 않습니다.
9. **SaveGame 복원**: 구버전/손상 저장 파일에서 리스트 필드가 null이거나
   id가 null인 항목이 있어도 죽지 않게 가드를 넣었습니다. 플레이어 세력이
   시나리오에 없는 저장, 소유 세력이 유효하지 않은 도시는 각각
   불러오기 실패/중립으로 처리하고, 월(month)은 1~12로 제한합니다.
10. **rng null**: OrderMove, TryRecruit, ProposeAlliance, DecidePrisoner,
    ExecuteCityCommand, ProcessDeaths 등 Random을 받는 공개 메서드에
    null이면 새로 만드는 가드를 넣었습니다.
11. **기타 null 가드**: GameState.Create(data/scenario null), EventEngine
    (state/이벤트/효과 null), TurnEngine/FactionAi(state·faction null,
    순회 중 컬렉션 변경 방지용 스냅샷), OfficerListView(stats null 상세),
    BattleResultView(report null), UiFactory(RectTransform null, 텍스트 null),
    OfficerPortrait(빌드 전 SetOfficer/SetSprite), MapBackground(project null),
    SoundManager(이름 null), Localization(없는 키/형식 오류 시 원문 반환),
    MainScreen(PlayerFaction null, 언어 변경 재구성 시 플래그 초기화),
    GameData.BuildIndexes(null 항목/빈 id 건너뜀).

### 데이터-모델 대조 결과

- officers.json: 장수 1,015명, id 중복 없음. birth null 409명, death null
  85명, 자(字) null 425명은 JsonUtility가 숫자 0 / 문자열 null로 읽고,
  코드가 0=미상으로 취급하므로 문제 없습니다.
- cities.json: 도시 120개, 주 13개, 연결 대상·소속 주 참조 전부 유효.
  `wikidata`, `coord_source` 키는 모델에 없지만 JsonUtility가 무시합니다.
- scenarios.json: 4개 시나리오 모두 도시 120개 전부 소유 배정, 군주/수도/
  override 참조 유효, 세력 색상 `#rrggbb` 형식 전부 정상.
- skills.json: 특기 59개, 배정 53개 참조 유효. effects에서 빠진 항목은
  0으로 읽힙니다(의도된 기본값). `generic_rule.by_stat`은 모델에 없어
  무시되고, 일반 특기 매핑은 코드에 고정돼 있습니다.
- events.json: 이벤트 30개, 효과/선택지 참조 유효. `required_officer_ids`,
  `choices`가 없는 이벤트는 null로 읽히고 코드가 null을 검사합니다.
- JsonUtility 제약(Dictionary 직렬화 불가, 최상위 배열 불가)은 이미
  리스트 기반 DTO로 피해 가고 있어 문제 없습니다.

## 남은 위험 (Unity 실기에서만 확인 가능)

1. **실제 Unity 컴파일**: 스텁 타입 검사를 통과했지만, Unity 2022.3의 실제
   API 시그니처와 스텁이 다르면 그 부분은 못 잡습니다. 특히
   `Graphic.OnPopulateMesh(VertexHelper)`, `VertexHelper.AddVert/AddTriangle`,
   `Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf")`,
   `Object.FindObjectOfType<EventSystem>()`(2022.3에서는 정상, Unity 6에서
   obsolete 경고), `Input.touchCount/GetTouch`를 확인하세요.
2. **한글 폰트**: legacy UI Text + 기본 폰트(LegacyRuntime.ttf)는 OS 폰트로
   대체되어 한글이 보일 것으로 예상하지만, 기기/플랫폼에 따라 한자·특수문자
   (★, ✓, ←)가 네모로 나올 수 있습니다. 출시 전 전용 폰트 권장(README 참고).
3. **ProjectSettings 없음**: 저장소에 `ProjectSettings/`와 `.meta` 파일이
   없습니다. Unity Hub에서 폴더를 처음 열면 Unity가 생성합니다. Hub가
   폴더를 프로젝트로 인식하지 못하면, 새 프로젝트를 만들고 `Assets`와
   `Packages`를 복사하는 방법이 확실합니다.
4. **패키지**: `Packages/manifest.json`에 TextMeshPro 3.0.6이 있지만 코드에서
   쓰지 않습니다(legacy Text 사용). 첫 실행 시 패키지 다운로드가 필요하니
   인터넷 연결이 필요합니다. 불필요하면 manifest에서 제거해도 됩니다.
5. **UI 레이아웃**: 코드 생성 UI라 해상도/종횡비가 1280x720과 크게 다르면
   겹침이 생길 수 있습니다. 특히 지도 상세 패널(연결 도시 버튼이 많을 때
   아래로 넘침), 장수 목록 1,015행 풀링 성능을 실기에서 확인하세요.
6. **MapView 이중 인스턴스**: `Build`가 뷰포트에 붙은 핸들러 인스턴스를
   반환하는 구조입니다. MainScreen은 반환값을 쓰므로 정상 동작하지만,
   원래 컴포넌트도 Update(핀치 줌)를 돌립니다(_mapRoot가 null이라 무해).
   나중에 구조를 정리할 때 하나로 합치는 것을 권장합니다.
7. **저장 파일 호환**: SaveData version 2 기준. 필드를 추가할 때는
   구버전 저장에서 null이 되는 리스트를 복원 코드에서 검사해야 합니다
   (이번 감사에서 기존 필드는 전부 검사하도록 했습니다).

## Unity에서 처음 열 때 확인할 순서

1. Unity Hub에서 폴더 추가 (Unity 2022.3 LTS 이상). 패키지 임포트가
   끝날 때까지 기다립니다. Console에 빨간 에러가 있는지 먼저 확인하세요.
   - 에러가 있으면 에러 메시지의 파일명·줄 번호를 그대로 알려주세요.
2. 새 씬 생성 → 빈 GameObject 생성 → `GameBootstrap` 스크립트 부착.
3. Play. Console에 `[ThreeDragons] 데이터 로드 완료: 장수 1015명, 도시
   120개...` 로그가 뜨고 타이틀 화면이 보이면 정상입니다.
   - 데이터 로드 실패 메시지가 뜨면 `Assets/Data/*.json` 5개 파일이
     있는지, Console의 경로가 맞는지 확인하세요.
4. 새 게임 → 시나리오 → 세력 선택 → 지도에서 도시 클릭, 턴 종료,
   저장/불러오기까지 한 번씩 눌러보세요.
5. 장수 도감에서 검색/정렬, 설정에서 언어 전환(한국어/English)을
   확인하세요.

에러가 나면: Console 창에서 첫 번째 빨간 에러를 클릭해 파일·줄 번호와
메시지 전체를 복사해 보내주세요. 경고(노란색)는 대부분 무시해도 됩니다.
