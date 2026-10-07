# BattleImpactLab

장단 커맨드·리듬 노트·서진 스톱모션 포즈·공격 이동·피격 반응·먹·카메라/번쩍임을 **Assets/BattleImpactLab**에 모았습니다. asmdef/asmref, Assets/Scripts 수정, ProjectBS의 GameSession·스킬 SO가 필요하지 않습니다.

## 다른 프로젝트에서 사용

1. **Assets/BattleImpactLab 폴더와 Assets/BattleImpactLab.meta를 함께 복사**합니다. 내부 .meta를 유지하세요. Unity **Assets > Export Package**로 이 폴더를 내보내 .unitypackage로 Import할 수도 있습니다.
2. 검증 기준은 **Unity 6000.3.10f1**입니다. 기본 내장 Animation, IMGUI, Physics 2D 모듈이 필요하고 검증 사본은 Image Conversion도 켭니다. 외부 패키지는 필수가 아닙니다. 설치/활성화된 새 Input System, Legacy, Both를 조건부 지원합니다.
3. **Scenes/BattleOption2.unity**를 열고 Play합니다. **Space** 시동, **J K K L I I I I** 커맨드, **F/왼쪽 마우스** 일반공격, **WASD/방향키** 이동, **왼쪽 Ctrl** 회피, **C** 취소입니다.
4. **BattleImpactLab - settings and coordination**에서 게임 설정/어댑터/연출을 조절합니다. **Command board - adjust Anchor and PixelOffset**에서 노트 위치/크기를 조절합니다. 한글 폰트도 포함했습니다.

BattleOption1은 순서 입력, BattleOption3은 긴 게이지 비교, BattleImpactLab은 선택한 접근형 노트 시연의 별칭입니다. 네 씬은 **실제 챕터1 배경·서진·적 스프라이트를 쓰는 독립 샘플**로 재구성했습니다. 샘플 전투 어댑터로 공격/피해를 처리하며 ProjectBS 전체 챕터·GameSession·적 AI 플로우는 포함하지 않습니다. 이전 전용 씬/코드/훅은 Archives/ProjectBS에 비실행 텍스트로 보관합니다.

## 기능별 폴더

| 위치 | 담당 |
| --- | --- |
| Scripts/CommandCombo | 프로필·4단계 판정·8음절·시동 조건/입력 |
| Scripts/CommandUI | 키 입력 의도와 커맨드/노트/게이지 표시 |
| Scripts/AttackPresentation | 포즈 임대·스텝별 이동/반응/파티클 |
| Scripts/ActorMotion | 이동/깊이 조준 정책·선택형 이동 컨트롤러 |
| Scripts/HitFeedback | 커밋된 음절 HUD·실제 피격의 붓선/먹방울 |
| Scripts/ScreenEffects | 줌·쉐이킹·번쩍임·효과 옵션 |
| Scripts/Coordination | 공통 시간·판정 연결·공격 대기열·취소·이벤트 |
| Scripts/Adapters | 외부 캐릭터/전투 연결 규약 |
| Scripts/Samples | 교체 가능한 스프라이트 캐릭터/샘플 전투 |
| Scenes / Art / Data / Prefabs | 독립 시연·이미지/폰트·설정/출처/검증·UI |
| Editor / Tests | 제작 메뉴와 검증 |
| Archives/ProjectBS | 과거 전용 구현의 비실행 기록 |

Core 폴더와 별도 어셈블리는 없습니다. 일반 Assembly-CSharp를 사용합니다. Inspector/GUID 연속성을 위해 일부 Native* 클래스/필드 이름을 유지하지만 ProjectBS 타입은 참조하지 않습니다. 현재 구분은 FeatureCatalog.json에 있습니다. 과거 Data 기록은 당시 구현/검증 결과이며 현재 검증과 구분합니다.

## 기능 연결과 외부 전투 적용

입력 UI → **ComboCoordinator** → CommandCombo 판정 → **BattleCombatBridge** 실제 공격 → 커밋/피해 보고 → 포즈·피격·화면 연출입니다. UI는 판정/피해를 결정하지 않고 연출은 공격을 생성하지 않습니다.

다른 게임은 자기 기능 폴더에 **BattleActorBridge와 BattleCombatBridge를 상속한 컴포넌트**를 만들고 ComboCoordinator.Combat에 할당합니다. CommandView에는 ICommandView 구현을 할당합니다. 글로벌 훅이나 기존 캐릭터 코드 수정은 필요 없습니다.

- 총괄의 TickSimulation(delta)가 공통 시간을 소유하고 Combat.Tick(now) 후 공격을 실행합니다. 호스트가 직접 시간을 공급하면 **DriveAutomatically=false**로 설정하고 프레임당 한 번 공급합니다.
- TryExecuteCommand 반환값은 접수 여부입니다. **실제 발동 순간에만** 콜백을 한 번 호출하고 receipt/parent/step/caster를 유지합니다. 실제 커밋·피해의 At은 최근 공급받은 공통 시간이어야 합니다. 실행 없는 접수는 타임아웃하며 중복/취소 콜백은 연출/피해를 만들지 않습니다.
- 실제 일반공격/양의 피해는 ReportBasic/ReportDamage로 보고합니다. 커맨드 피해는 커밋 콜백 이후 CommandReceipt를 유지합니다. 호스트가 피격/subhit 중복을 방지합니다. 현재 한 성공 입력은 한 공격/subhit입니다.
- 적의 IsAlive와 행동 가능 CanAct를 구분합니다. 경직되어도 강제 넉백/모으기가 가능해야 합니다. CanMove는 캐릭터의 자발적 공격 이동을 제한합니다. SweepMove는 실제 충돌/범위를 반영한 이동량을 반환합니다. 호스트가 경직·보스 제한·기존 이동 소유권을 구현합니다.
- 다음 키를 틀려도 앞서 성공한 공격은 실행합니다. 명시적 취소·전투 종료·비활성·입력 차단은 대기/준비 공격을 취소합니다. Pause는 공통 시간을 멈추고 대기 공격을 취소하며, 대기 공격 없는 입력 기회는 정지 상태로 남습니다. 완료가 추가 공격을 만들지 않습니다.
- ManualAction은 Space입니다. Parry는 실제 패링 판정 주체가 NotifyParry(receipt)를 호출해야 합니다. CriticalHit은 확정된 양의 크리티컬 피해를 사용하고 콤보 자식 공격은 제외합니다. 방식/시동 조건은 Play 전에 고릅니다.

## Inspector 조절 위치

- **NativeGameSettings**: 입력 방식/시동 조건, Perfect/Good/Bad 판정 폭, 공격 간격. Bad도 공격을 발동합니다.
- **ApproachingNotesView**: Anchor/PixelOffset, 레일/노트/원형 목표 크기, ApproachSeconds. CurrentPhrase는 더/러/러/러를 한 가락 게이지에 표시합니다.
- **NativeComboAttackPresentation**: 승인 포즈 6장, Steps[0..7] 거리/속도·경직·모으기·넉백·보스 제한. 크기 ParticleScaleMultiplier, 알파 ParticleOpacity, 전체 알파 유지 **OverrideParticleTiming + ParticleHoldSeconds**, 사라짐 ParticleFadeSeconds입니다.
- **SharpContactFeedback**: 붓선/먹방울은 EffectOpacity, **EffectHoldSeconds**, EffectLifetime, SlashLength/Width, InkDotCount/Radius입니다. 외부 씬은 FontOverride/Profile.Font도 지정합니다.
- **NativeScreenPresentation**: 번쩍임은 CommandFlash.Alpha/Duration, 스텝별 강도는 UseCommandStepEffects + CommandSteps입니다. 일반공격/피격/줌/쉐이킹 토글이 있고 효과 오브젝트/컴포넌트도 끌 수 있습니다.
- **CommandRhythmTextPresenter**: 크기·Lifetime·HoldSeconds·위치·PopScale. 이전 포즈 6장은 승인 상태, 새 구음 이미지는 **승인 대기·미할당**입니다.

## 검증과 Git 범위

Editor/Samples/PortableImportVerification.RunBatch는 독립 검증 사본에서 씬을 재생성하고 의존성, 실제 Play Mode 공격/피해/가시성, 시간 정지, 명시적 물리 스텝 이동, 실제 Collider2D 스윕, 비동기/중복/취소/타임아웃을 검사합니다. **검증 사본에서만** 실행하세요. 샘플을 재생성하고 검증 Editor를 종료합니다. 일반 메뉴 **Tools > Battle Impact Lab > Open Portable Rhythm Sample**은 기존 씬을 엽니다.

Editor/Packaging/VerifyPortableFolder.ps1은 폴더/GUID/참조 폐쇄성과 ProjectBS DLL 없는 Unity API 컴파일을 검사합니다. 현재 결과와 실제 키보드·최종 화면 확인의 검증 범위는 **Data/Portability/Receipt-ko.md**에 기록합니다.

커밋/내보내기 대상은 이 폴더와 루트 .meta입니다. 런타임 샘플에 필요한 폴더 밖 파일은 없습니다. Unity 기본 내장 모듈은 필요하며, 호스트의 전체 전투 플로우에 붙이려면 그 호스트의 브리지 구현이 필요합니다. 저장소의 다른 작업은 포함하지 않습니다.
