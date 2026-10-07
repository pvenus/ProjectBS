# 리듬 커맨드 포즈·이동 추가 시연

날짜: 2026-10-04 (Asia/Seoul). 담당: 공격 연출. 씬 통합 담당: 총괄.

## 작업 결과

실제로 실행된 커맨드마다 기존 공격 클립을 샘플링해 정지 포즈로 표시합니다. `HoldPoseUntilNextCommand`를 켜면 다음 실제 커맨드가 교체할 때까지 유지하며, 최대 유지 구간은 기존 Step/승인된 Sprite 슬롯 유지 시간과 `PoseGapHoldSeconds` 중 큰 값입니다. 일반공격, 취소, 컴포넌트·이벤트 비활성, 캐릭터 상태 무효, 시각 루트 비활성, 모드 변경, 승인 해제 시 원본 표시로 복원됩니다. 공격 시간·피해·피격 판정·애니메이션 데이터의 권한은 기존 시스템에 남습니다.

`MoveOnCommandCommit`을 켜면 준비 단계 대신 실제 공격 커밋에 맞춰 각 Step 이동이 시작됩니다. 같은 실행 receipt가 중복 전달돼도 포즈·이동이 반복되지 않습니다. 이동 거리는 `MaxCommandMoveDistance`, 한 물리 스텝에서 사용하는 시간은 `MaxCommandMotionTickSeconds`로 제한하여 정지 후 한 번에 크게 튀는 이동을 막습니다. `RespectNativeMotion`은 기존 스킬 이동·넉백이 작동하면 양보하며, 해당 이동을 덮어쓰지 않습니다. 추가 이동은 예상 이동 시간 + 0.25초 후 폐기되어 늦게 재생되지 않습니다. 충돌·맵 경계는 기존 `MovementMono.ApplyDisplacement`가 검사합니다. 방향은 adapter가 결정한 값을 그대로 사용해 시안2의 좌우·깊이 정책을 유지합니다. 걷기·회피 입력에 임의 제한을 추가하지 않았습니다.

기존 forceRenderingOff 복원 방식, 표시 가능한 샘플 확인 후 원본을 숨기는 순서, 포즈 6슬롯과 사용자 승인 게이트, 적의 기본 시각 표시 권한, 먹 파티클 유지·페이드 옵션을 보존했습니다. 사용자는 2026-10-04 이전 생성 포즈 6장 사용을 승인했고, 시안2 슬롯 연결은 총괄 담당입니다. 다음 슬롯이 비어 있어도 새 실제 커밋마다 이전 포즈를 해제하므로 기본 애니메이션 대체 재생이 가려지지 않습니다.

## Inspector와 씬 시연 추천값

오브젝트 `Combo Attack Presentation`의 `Native Combo Attack Presentation`에서 설정합니다.

`MoveOnCommandCommit`, `HoldPoseUntilNextCommand`, `RespectNativeMotion`을 켜고 `PoseGapHoldSeconds=0.8`, `MaxCommandMoveDistance=1.5`, `MaxCommandMotionTickSeconds=0.05`를 권장합니다. 명시 승인된 6장에는 `PoseMode=AttackPoseSprites`, `AttackPoseSpritesApproved=true`와 각 구음 슬롯을 사용합니다. 미승인 이미지 세트는 비활성 유지합니다. 누락 슬롯은 기본 애니메이션으로, proxy 생성 실패는 원본 표시 복원 후 기본 애니메이션으로 돌아갑니다. 기존 클립 방식은 각 Step의 `HoldComicPose=true`, `ComicSample=0.98`, `ComicHold=0.14..0.18`에서 조절합니다.

| Step | 구음 | 추천 MoveDistance | MoveSpeed |
|---|---|---:|---:|
| 0 | 덩 | 0.55 | 5 |
| 1 | 기 | 0.25 | 5 |
| 2 | 덕 | 0.25 | 5 |
| 3 | 쿵 | 0.70 | 5 |
| 4 | 더 | 0.12 | 5 |
| 5 | 러 | 0.12 | 5 |
| 6 | 러 | 0.12 | 5 |
| 7 | 러 | 0.12 | 5 |

위 값은 총괄 담당 시안2 씬 통합을 위한 추천이며, 이 담당이 씬에 저장했다는 의미는 아닙니다. 다른 시안 씬의 기존 값은 이 작업에서 수정하지 않았습니다.

## 검증 범위

`RunAttackPresentationRegression.ps1`에서 31개 검사(기존 표시·승인·구음 매핑 23개 + 이동·유지 경계 8개)와 소스 안전 검사 PASS입니다. 근거: `%TEMP%/AttackPresentationRegression-f3c263cef37544bfb7d3b23cf121f2c2`. 실제 native 표시 메서드 본문을 renderer 대체 객체로 실행하고 실제 순수 이동·유지 정책을 검사했습니다. 전체 런타임·에디터 컴파일은 병렬 작업 통합 후 총괄이 실행합니다.

이 담당은 Unity Import, GPU 포즈 표시, 실제 충돌, 화면 품질, Inspector 연결을 검증하지 않았습니다. Play Mode에서는 8구음이 실제 커밋마다 포즈를 교체하고 이전 포즈는 준비 단계 동안 남는지, 제한된 이동을 포즈가 따라가는지 확인해야 합니다. 마지막 러 이후 타임아웃 복원, pause/hitstop 동안 전투 시계 정지, 정지 후 큰 이동 없음, 벽·깊이·회피 공존, 일반공격·취소·비활성·사망·시각 루트 비활성 복원, 기존 먹 유지·페이드도 확인합니다. 입력 성공 판정과 실제 공격 커밋 시점은 구분됩니다.

