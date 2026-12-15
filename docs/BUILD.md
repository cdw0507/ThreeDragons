# 빌드·출시 준비

이 저장소에는 `ProjectSettings/`가 없습니다. Unity Hub에서 폴더를 처음 열면
Unity가 기본 설정으로 생성합니다. 아래 체크리스트대로 설정한 뒤,
생성된 `ProjectSettings/`를 저장소에 커밋할지 정하세요
(커밋하면 팀원/CI 빌드가 같은 설정을 씁니다).

## 공통 체크리스트 (처음 열 때)

- [ ] Unity 버전: 에디터 작업은 2022.3 LTS 이상. 단, Android 출시 빌드는
      아래 Target API 요구 때문에 최신 LTS(Unity 6 계열 권장)로 여는 것을 검토
- [ ] 씬 1개 생성, 빈 오브젝트에 `GameBootstrap` 부착, Build Settings에 씬 등록
- [ ] Player Settings > Company Name / Product Name(ThreeDragons) / Version(0.1.0)
- [ ] Default Icon 지정 (아래 아이콘 규격)
- [ ] 해상도/표시: 1280x720 기준 UI(CanvasScaler Scale With Screen Size).
      PC는 설정 화면에서 해상도/전체화면 변경 가능
- [ ] 한글 폰트 교체 여부 결정 (README "한글 폰트" 참고).
      기본 폰트는 기기 폰트로 대체되므로, 출시 빌드는 전용 폰트 권장
- [ ] 상용 에셋(초상화/지도/BGM/효과음)을 넣었다면 빌드에 포함되는지,
      저장소에는 안 올라가는지(`.gitignore`) 확인

## Android (Google Play)

### Player Settings

- [ ] Package Name 제안: `com.cdw0507.threedragons`
      (한 번 출시하면 변경 불가. 도메인이 있으면 `com.도메인.threedragons` 형식 권장)
- [ ] Minimum API Level: 26 (Android 8.0) 제안 — 구형 기기 커버와
      최신 Unity 지원 범위의 절충. 더 낮추려면 Unity 버전 지원 범위 확인
- [ ] Target API Level: **36 (Android 16) 이상 필수**
      (2026-08-31부터 Google Play 신규 앱/업데이트 요구.
      출시 시점에 Play Console 정책 페이지에서 다시 확인)
- [ ] 16KB 메모리 페이지 크기 지원: Target API 35+ 앱 요구 사항.
      최신 Unity LTS + ARM64 빌드로 대응되는지 빌드 후 확인
- [ ] Unity 메뉴 `ThreeDragons > Build Android APK`로 빌드하면 IL2CPP와
      ARM64/ARMv7을 설정합니다. Android 16 등 64비트 전용 기기 호환을 위해
      결과 APK의 `lib/arm64-v8a/` 포함 여부를 확인
- [ ] 화면 방향: Landscape 고정 (지도 UI가 가로 기준).
      Resolution and Presentation > Default Orientation = Landscape Left/Right,
      Auto Rotation 사용 시 가로만 허용
- [ ] 빌드 형식: Android App Bundle(.aab), Play App Signing 사용
- [ ] 키스토어 생성 후 안전하게 백업 (잃으면 업데이트 불가)

### 터치 입력 확인 포인트

- [ ] 지도: 한 손가락 드래그 팬, 두 손가락 핀치 줌, 도시 탭 선택
- [ ] 버튼 최소 터치 영역: 상단 메뉴/턴 종료/도시 연결 버튼이
      작은 화면에서도 눌리는지 (기준 해상도 1280x720에서 40px 이상)
- [ ] 스크롤 목록(장수/등용/외교/기록)이 터치 스크롤 되는지,
      행 버튼 오작동 없는지
- [ ] 뒤로가기 버튼: 패널 닫기 → 타이틀 복귀 순서로 동작하는지
- [ ] 노치/펀치홀 기기에서 상단 UI가 가려지지 않는지 (Safe Area 미적용 상태)

### Play Console 준비물

- [ ] 개발자 계정 등록비 25 USD (1회)
- [ ] 앱 아이콘 512x512 PNG, 피처 그래픽 1024x500
- [ ] 휴대전화 스크린샷 최소 2장 (16:9 또는 9:16, 가로 게임이라 16:9 권장),
      태블릿 스크린샷(선택)
- [ ] 짧은 설명(80자)/자세한 설명(4000자) 한국어·영어
- [ ] 개인정보처리방침 URL (데이터 수집이 없어도 요구될 수 있음)
- [ ] 데이터 보안 섹션, 콘텐츠 등급 설문, 타깃 연령
- [ ] 유료 앱 가격 설정, 출시 국가

## Steam / Windows

### 빌드 절차

1. Build Settings > Platform: PC, Mac & Linux Standalone > Windows x86_64
2. Player Settings: 해상도 기본 1280x720, 창 모드 기본값 결정
   (설정 화면에서 해상도/전체화면 변경 가능, PlayerPrefs 저장)
3. 빌드 후 실행 파일과 `_Data` 폴더 전체를 SteamPipe depot에 업로드
4. Steamworks에서 앱 생성(등록비 100 USD, 매출 조건 충족 시 환급),
   depot/브랜치 설정, 실행 파일 경로 지정

### 확인 포인트

- [ ] ESC: 패널 닫기 → 타이틀 복귀. 종료 버튼이 없으므로
      창 닫기/Alt+F4 외 종료 수단 추가 검토
- [ ] 해상도 변경/전체화면 토글 후 UI 깨짐 없는지
- [ ] 키보드/마우스만으로 전 화면 조작 가능한지 (현재 마우스 중심)

### 스토어 이미지 규격 (2026-12 확인, 출시 전 Steamworks 문서 재확인)

| 이미지 | 규격(px) | 비고 |
|---|---|---|
| Header Capsule | 920x430 | 스토어 상단 |
| Small Capsule | 462x174 | 검색/목록 |
| Main Capsule | 1232x706 | 홈 캐러셀 |
| Vertical Capsule | 748x896 | 세일 페이지 |
| Library Capsule | 600x900 | 라이브러리 그리드 |
| Library Header | 920x430 | 라이브러리 |
| Library Hero | 3840x1240 PNG | 글자 없이 그림만, 중앙 860x380 안전 영역 |
| Library Logo | 가로 1280 / 세로 720 이내 PNG | 투명 배경 |
| 스크린샷 | 1920x1080 이상 최소 5장 | 실제 게임 화면 |

캡슐에는 게임 제목 외 텍스트(할인 문구, 수상 로고 등)를 넣지 않는 것이
Steam 규칙입니다.

## 아이콘

- Android: 적응형 아이콘 전경/배경 1024x1024 소스에서 생성,
  Play Console용 512x512 PNG 별도
- Windows/Steam: 256x256 이상 .ico 소스, Steam 클라이언트 아이콘은
  Steamworks에서 별도 업로드
- 게임 내 기본 아이콘(Player Settings)은 1024x1024 PNG 하나면
  Unity가 플랫폼별 크기로 변환

## 출시 전 공통 점검

- [ ] 새 게임 → 승리/패배까지 한 판 완주 테스트
- [ ] 저장/불러오기 슬롯 3개, 앱 재시작 후 유지 확인
- [ ] 설정(볼륨/음소거/언어/해상도) 재시작 후 유지 확인
- [ ] 한국어/English 전환 후 주요 화면 문자열 확인
- [ ] 오프라인 동작 (네트워크 권한 불필요한지)
- [ ] 라이선스: 코드 Apache-2.0 공개와 유료 판매 병행 방침 재확인,
      폰트/그림/음원 라이선스 증빙 보관
