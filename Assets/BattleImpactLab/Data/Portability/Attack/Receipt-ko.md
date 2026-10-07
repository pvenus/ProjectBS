# 공격 연출 이식 작업 전달

날짜: 2026-10-07 (Asia/Seoul)

포즈·추가 이동·확정 피격 반응·이미지 효과에서 ProjectBS의 캐릭터·스킬·파티·스탯·세션 의존성을 제거했습니다. 외부 게임과의 연결은 `BattleActorBridge`를 사용합니다.

## 파일 및 에셋 식별자

- `Scripts/AttackPresentation/NativeComboAttackPresentation.cs`: 기존 `Scripts/Integration/AttackPresentation`에서 이동. GUID `44448a987c0047c999acd8fc3fa1375e` 유지.
- `Scripts/HitFeedback/SharpContactFeedback.cs`: 기존 `Scripts/Integration/Option2`에서 이동. GUID `d82891e5e72c4ae3b44e92a5e38060ea` 유지.
- 기존 클래스 이름·인스펙터 필드·6개 포즈 슬롯·연출 이벤트 이름 유지. asmdef 추가 없음.

## 연결 경계

연결 관리자가 기존 연출 이벤트를 발행합니다. `VisualRoot`에서 공격 포즈를 표시하고, 일반 애니메이션은 원래 게임이 소유합니다. 포즈 대체 실패 시 렌더링 임대를 해제하여 원래 모습을 복구합니다. 피격 대상 렌더러를 숨기지 않으며 콤보 완료 시 추가 공격을 만들지 않습니다.

`SweepMove`는 충돌·경계 처리를 마친 실제 이동량을 반환합니다. 실제 전진한 만큼만 남은 거리를 차감하고, 막히거나 유효하지 않은 이동은 종료합니다. 추가 이동은 외부 이동 소유권·최대 거리·시간 한도·만료를 준수합니다. 공격자의 행동/이동 제한에는 `CanAct`/`CanMove`, 피격 대상 생존 판정에는 `IsAlive`를 사용합니다. 따라서 경직 직후 예약된 넉백/모으기가 삭제되지 않습니다. `Stagger`는 기존 경직을 단축하지 않도록 외부 게임에서 처리해야 합니다. 보스 상한 및 콤보별 경직 횟수 제한은 유지됩니다.

공격자와 대상의 식별자는 부모의 브리지로 통일합니다. 붓선 피격 효과는 서진 ID 대신 `IsPlayer`를 확인합니다. 패키지 내부 `SideDepthPolicy`를 사용하여 기존 가로 방향 타격 표현을 유지합니다.

## 확인 범위

`RunPortableAttackChecks.ps1`에서 실제 포즈 선택·이동 정책의 실행 검사 24개 및 의존성·이동/피격 연결·중복 영수증·대상 가시성·포즈 복구 소스 검사를 통과했습니다. 증거 경로: `C:\Users\machal89\AppData\Local\Temp\PortableAttackChecks-6e30f76024d1424c9c12d44f0c7c318b`.

패키지 전체의 실제 Unity API 컴파일은 총괄에서 진행합니다. 이 전달 단계의 결과는 Unity Import·충돌 이동·포즈 가시성/정렬·Play Mode 증거가 아닙니다. 기존 `Editor/AttackPresentation/RunAttackPresentationRegression.ps1`은 ProjectBS 전용이며 이전 폴더 경로를 참조하므로 이식 패키지 검증용으로 안내하지 않고 보관해야 합니다.
