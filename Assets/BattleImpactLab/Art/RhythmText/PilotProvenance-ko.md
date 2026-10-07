# RhythmText 임시 시각 요소 v1

2026-10-01 독립 시제품용으로 작성한 절차 생성 시각 요소다. 원본 전투 에셋이나 외부 이미지·사운드를 복사하지 않았다. 승인된 생산용 아트가 아니다.

`HitFeedbackPresenter`는 흰 단위 스프라이트로 얇은 참격을, 16×16 원형 스프라이트로 작은 먹점을 만든다. 중심 덩/기덕/쿵/더러러러는 TextMesh에 지정 폰트를 쓰며, 비어 있으면 맑은 고딕 우선 OS 폰트를 사용한다. 한국어 글리프 출력은 Unity에서 아직 확인하지 않았다. 임시 텍스처·스프라이트는 출력기 파괴 시 해제한다. 이미지 생성 서비스는 사용하지 않았다.

`HitFeedbackProfile.Symbols`의 명칭별 이미지, `SlashSprite`, `InkSprite`, `Font`를 교체한다. 중심 정렬·투명 배경·일관된 pixels-per-unit을 권장한다. 명칭 이미지는 월드 크기 0.8 배율이다. 참격은 흰 가로 단위 모양, 먹점은 흰 중심 단위 모양을 사용한다. 색·수명·크기·위치·개수·풀 상한도 프로필에서 수정한다. 인스턴스의 `FontOverride`/`SlashOverride`/`InkOverride`로 간단히 A/B 교체할 수 있다. 명칭 이미지가 없으면 한국어 텍스트를 표시한다.

Unity 메뉴 `Tools/Battle Impact Lab/Create Missing Hit Feedback Assets`는 기존 파일을 덮어쓰지 않고 `Data/visual/RhythmTextPilot.asset`, `Prefabs/HitFeedback/RhythmTextPilot.prefab`을 만든다. 아직 실행하지 않은 빌더이므로 프로필/프리팹 생성 완료로 보고하지 않는다.

총괄 연결: 출력기를 추가하고 실제 접촉만 `Contact(HitContact)`에 전달하며 매 틱 `Tick(clock.Now)`를 호출한다. 월드 XY 좌표를 사용한다. `Update`/`Time.time` 없이 공유 시계로 수명을 계산한다. 빗나감은 연출하지 않는다. 실행/대상 ID 누락 또는 유한하지 않은 시각은 거부한다. 실행/하위히트/대상 키 기본 256개를 FIFO로 기억하며 그 범위에서만 중복을 막는다. 오래되어 제거된 키는 다시 수락될 수 있다. 기본 풀 16개·최대 64개이며 가득 차면 가장 오래된 연출을 재사용한다. 출력기 비활성화 시 연출과 중복 기록을 비운다.

정적 검토 범위는 API·담당 경계·풀/기록 상한·공유 시계 수명이다. Unity Import, 프리팹 생성, 글리프, 정렬, Play Mode 외관은 미검증이다. 독립 씬에서 더미 접촉 하나와 같은 키 접촉을 다시 전달한 뒤 시계를 일시정지하여 수락 1회·페이드 정지를 확인한다.

정적 컴파일: .NET SDK 8.0.300 Roslyn csc로 LabContracts v1·두 런타임 스크립트·UNITY_EDITOR 빌더를 설치된 Unity 6000.3.10f1 NetStandard 및 엔진/에디터 모듈 참조로 컴파일했다. 종료 0·진단 없음. Unity Import나 Play Mode 증거는 아니다.

실제 전투 구음 보정: CommandRhythmTextPresenter는 접촉 IHitFeedback와 분리한 시제품 발동 표시 API다. 총괄 어댑터가 실제 투사체 발동 성공 뒤 subhit 0에서만 ShowCommitted(executionReceipt, symbol, casterWorldPoint, clock.Now)를 호출해 커맨드당 구음 하나를 표시한다. Tick(clock.Now)로 페이드한다. 카메라 좌표를 화면에 투영한 IMGUI 오버레이에 기본 48픽셀 한국어·어두운 외곽선을 표시하며 Inspector에 폰트·카메라·색·수명·화면 오프셋을 노출한다. 컴포넌트 또는 GameObject를 비활성화하면 즉시 표시/기록을 비우고 재활성화 시 재생하지 않는다. 피해/제어 권위나 접촉 구독은 없다. 신규 스크립트 포함 Unity 6000.3.10f1 참조 정적 컴파일 종료 0. 렌더링/Play Mode는 미확인.
