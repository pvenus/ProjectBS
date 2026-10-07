# 시안1 — 네이티브 화면 연출 작업 기록

영문 기준: [Receipt.md](Receipt.md). 2026-10-01 총괄 통합/리뷰용 전달. 화면 작업 채팅 `01a0f69b-91ae-7023-8469-a259bcd56afb`, 총괄 `01a0f5c1-93b1-7193-bc00-8d3dd6c426b4`.

## 범위와 입력

NativeIntegrationReceipt, Variant1ExecutionHandoff, MainRoleDelegationAndTaskLifecycleGuide, StageSceneFastDevelopmentMode-ko를 읽고, 총괄 소유 NativePresentationEvents를 읽기만 했다. 최신 총괄 계약은 8키/8공격, 음절당 1subhit, 새 기회에만 ComboStarted다. 과거 handoff의 24subhit 설명보다 이 계약이 우선한다.

허용된 Scripts/Effects, 새 Scripts/ScreenPresentation, Data/screen과 meta만 변경했다. 기존 GUID는 유지했다. 씬/버스/공격 연출/UI/원본 카메라/생성 SO/원본 자산 변경, stage/reset은 없다. NativeParticleEffect는 그대로이며 실제 공격 접촉 파티클은 공격 작업자 소유다. 추가 에이전트나 관계없는 채팅 메시지는 없다.

## 파일 / 공개 API / GUID

| 시제품 루트 기준 파일 | API / 역할 | GUID |
| --- | --- | --- |
| Scripts/ScreenPresentation/NativeScreenPresentation.cs | Events, CameraEffect, FlashEffect, LegacyOptions, Inspector 설정, Clear(); 버스 소비 | f03934a7a61c496fb0d5261b09d87689 |
| Scripts/ScreenPresentation/NativeScreenFlashEffect.cs | Flash(double,Color,float opacity,float seconds), Tick(double), Clear(), GuiDepth | 135f7de4748b45b78933e18d9f56f171 |
| Scripts/Effects/NativeCameraEffect.cs | 기존 Target/Shake/Zoom/Tick/Clear/CancelZoom/CancelShake 유지; BeginComboZoom, EndComboZoom, Func&lt;Camera,Vector3,Vector3&gt; ClampPosition 추가 | ea845e0985824fd39b44128415e06130 유지 |
| Scripts/Effects/NativeCameraBaselineReset.cs | 카메라 Awake에서 자동 추가; 이른 Update/FixedUpdate 복구 | d1536602a89c40a3a400ead3093f9272 |
| Scripts/Effects/NativeEffectOptions.cs | ScreenPresentation, EmitParticleAttack 추가; EmitAttack는 파티클만 호출 | 89e195cf76fd4dd08fa49ffaac1d119e 유지 |
| Data/screen/RunStaticTests.ps1 | 독립 생명주기/수학 하네스 실행 | 78440984620c4f7587e49dc1d507fe96 |
| Data/screen/ScreenStaticHarness.cs.txt | 하네스/stub. Unity 런타임 코드가 아니다 | 027c18ad0c054b1db320278758c62f69 |
| Data/screen/RunUnityCompile.ps1 | 실제 Unity API 및 전체 런타임 소스 컴파일 | 8a868a3c1dd94004acba042b2e839e06 |
| Data/screen/Receipt.md | 영문 배선/검증 기록 | 7d11e116de134178a9445096cea69830 |
| Data/screen/Receipt-ko.md | 한국어 미러 | 5c6ab67b81164087a8274d1419477ecf |

NativeFlashSettings에는 Enabled/Color/Alpha/Duration이 노출된다. NativeCommandFlashFrequency는 EverySubHit 또는 FirstSubHitPerStep이다. 현재 음절당 1subhit 패턴에서는 둘 다 실제 음절 발동마다 1회 플래시다.

## 총괄 배선 계약

씬/adapter는 총괄 소유다. NativeScreenPresentation과 별도 GO의 NativeScreenFlashEffect를 추가하고 다음과 같이 연결한다.

```csharp
screen.Events = events;
screen.CameraEffect = options.CameraEffect;
screen.FlashEffect = flash;
screen.LegacyOptions = options;
options.ScreenPresentation = screen;
screen.CameraEffect.ClampPosition = (camera, p) => {
    var xy = Battle.BattleMapBoundsContext.ClampCameraCenter((Vector2)p, camera);
    return new Vector3(xy.x, xy.y, p.z);
};
```

Clamp는 네이티브 맵/zone 권한을 그대로 사용한다. 미배선이면 쉐이크 위치 이동을 억제한다. 별도 맵 경계/캐릭터 이동cap/보스 제어cap은 만들지 않는다. MorpgEnvironmentRuntime의 캐릭터 이동 경계도 camera 크기를 읽으므로, 렌더 후와 이른 FixedUpdate에서 시각 줌을 복구한다.

adapter의 Effects.Hit/ComboSuccess 직접 호출을 제거하고 화면은 버스 경로로 통합한다. Effects.EmitParticleAttack는 기존 cast-only 이미지 fallback만 남기며 접촉 파티클이나 줌을 생성하지 않는다. Effects.Tick는 fallback 파티클 수명용으로 유지 가능하다. options.ScreenPresentation을 반드시 연결해야 기존 ZoomMode.Off tick가 유지 줌을 취소하지 않는다. 이 참조가 있으면 legacy Hit/ComboSuccess는 no-op이다. legacy tuning은 화면 설정을 바꾸지 않으므로 NativeScreenPresentation을 Inspector에서 조정한다. 화면 소비자는 bus Tick를 발행하거나 중복 호출하지 않는다.

ComboStarted/BasicCommitted/CommandCommitted/DamageApplied/ComboCompleted/Cancelled/Ticked를 구독한다. CommandStarting은 실제 발동 전이므로 사용하지 않는다. 총괄은 버스에 실제 서진 outgoing과 incoming damage를 모두 전달한다고 확인했다. 화면은 방향 필터 없이 실제 양수 피해를 소비하며 Inspector 헤더도 이를 명시한다. global native damage의 빈 CommandReceipt는 쉐이크/플래시를 막지 않으며, 이를 특정 command 접촉 증거로 해석하지 않는다. 총괄은 완료를 실제 마지막 공격큐 발동 뒤 발행하고 사망/CC/Fail/C/off에 취소를 발행하며 씬 참조/clamp 배선도 완료했다고 전달했다. 이는 Unity 실행 증거가 아니다.

## 기본값 / 생명주기

- 새 ComboStarted: 줌 기본 활성, .88배/.16초 진입 후 콤보 동안 유지. 같은 ID의 활성 시작 중복은 재시작하지 않는다. 추가 기본공격은 줌을 바꾸지 않는다.
- BasicCommitted: 선택 기본공격 flash, 기본 off. 덩/장단 텍스트는 생성하지 않는다.
- DamageApplied: 양수이고 NaN이 아닌 실제 피해만 기본 .06/.12초 쉐이크. 선택 hit flash는 기본 off.
- CommandCommitted: 기본 흰색 comic impact flash, alpha .16/duration .08초, FirstSubHitPerStep. 실제 cast/발동 피드백이며 접촉 판정을 주장하지 않는다.
- ComboCompleted: .18초 복구, 선택 outward pulse는 기본 off(1.06배/.22초), 완료 shake는 기본 on(.12/.2초). 실제 공격/추가 stun은 만들지 않는다.
- Cancelled: flash/shake/zoom 즉시 정리. 연출은 피해/판정/기회/공격을 생성하지 않는다.
- CameraEnabled/FlashEnabled와 각 컴포넌트/GO off는 독립적이다. OnDisable/OnDestroy에서 즉시 복구한다. options 컴포넌트 off도 screen.Clear를 호출하고, 루트 GO off는 자식 cleanup을 실행한다. 재활성은 새 receipt만 받으며 과거 콤보/효과를 복원하지 않는다.
- 효과 진행은 전달받은 bus 시간만 쓴다. Update/FixedUpdate/LateUpdate/render callback은 baseline 복구/적용만 하고 시간을 진행시키지 않는다. clock 정지는 envelope 정지다. 원본 follow와 원본 skill-focus 시계는 기존 권한 그대로다.
- -30000 reset이 네이티브 Update/FixedUpdate 전에 복구하고, Late20000이 Follow9000/Focus10000 후 연출을 적용한다. built-in onPostRender와 SRP endCameraRendering이 자신이 더한 실제 delta/크기만 복구한다. baseline을 매 프레임 읽어 초기 pose를 영구 저장하지 않는다. target camera off는 다음 effect update에서 상태를 정리한다.
- flash는 desktop IMGUI repaint의 단색 전체 화면 tint다. 입력을 받지 않고 GUI.color/depth를 복구한다. alpha/duration/color는 Inspector에 있다. 새 texture 자산이나 UI 패키지는 없다.

## 검증과 한계

PASS RunStaticTests.ps1: 실제 화면 코드와 legacy options를 최소 Unity stub으로 컴파일했다. baseline을 바꾸는 200프레임에서 position/size 누적 없음, built-in/SRP 렌더 후 복구, native clamp, clamp 미배선 이동억제, shared clock 정지, 양수damage gate, 플래시 빈도, legacy bus독점, 취소, 독립 off/on 및 과거효과 재생 없음이 통과했다. 하네스 `C:/Users/machal89/AppData/Local/Temp/BattleImpactScreen-5d1a15a3bb1742ecb38bff8cc920c8e5`. stub은 생명주기를 모사하며 실제 Unity callback 순서/렌더 증거는 아니다.

PASS RunUnityCompile.ps1: Unity 6000.3.10f1/netstandard2.1 실제 API로 화면 코드/기존 파티클/버스 컴파일, 현재 시제품을 포함한 실제 Assembly-CSharp 전체 소스/reference 컴파일 통과. 출력 `C:/Users/machal89/AppData/Local/Temp/BattleImpactScreenCompile-858a6b0382604fc290c4d7b3b63f8d8e`.

PASS 최신 Editor/Integration/RunStaticValidation.ps1: isolated modules/Editor APIs, 전체 런타임 컴파일, core 테스트와 8공격 native pattern 검사를 통과했다. 총괄이 native AttackPresentation을 isolated 목록에서 제외하도록 수정했다. 출력 C:/Users/machal89/AppData/Local/Temp/BattleImpactLabValidation-ed4e4b5b83f9490bbbcae58c7a32ae38. 최종 씬 검증은 총괄 소유다.

Unity Import/Inspector/Test Runner/실제 render pipeline/flash 외관/맵 경계·focus·전환/일시정지·hitstop/Play Mode는 **미검증**이다. 씬 통합이나 런타임 사용자 승인을 주장하지 않는다. viewport가 맵보다 큰 경우는 네이티브 정책이며 별도 크기cap을 만들지 않는다. 독립 씬 배선과 전체 화면 IMGUI 가독성은 Unity에서 확인해야 한다.

다음 담당은 총괄이다. 배선 후 복사 씬 Assets/Prototypes/BattleImpactLab/Scenes/BattleImpactLab.unity에서 빗나간 기본공격도 포함하여 콤보를 열고, 유지 줌/8음절 플래시/완료·취소 복구/Camera Effects와 Flash 각각 off·on/flash·shake 중 정지/기존 focus·맵 끝·캐릭터 이동이 안정적인지 확인한다. 전달 완료지만 총괄 리뷰·씬 통합·사용자 시각 승인이 남아 자동 archive 조건은 아직 충족되지 않았다.
