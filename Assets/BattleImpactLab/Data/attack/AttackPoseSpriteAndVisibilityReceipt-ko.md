# 공격 포즈 Sprite와 적 피격 가시성 후속 전달

영문 정본: [AttackPoseSpriteAndVisibilityReceipt.md](AttackPoseSpriteAndVisibilityReceipt.md). 2026-10-01. 담당 채팅 Battle - 캐릭터 공격 연출 (`01a0f69b-7dd5-71b0-935f-b74001bc552a`), 비나리 - Battle 소속 확인. 총괄 `01a0f5c1-93b1-7193-bc00-8d3dd6c426b4`.

## 피격 가시성 결함과 수정

이전 Damaged는 clip 없는 적 Pose를 만들고 현재 Sprite/활성/셰이더 상태를 복제한 뒤 대체 화면의 가시성 확인 없이 원본 renderer.enabled를 모두 false로 바꿨다. 챕터1 `NpcVisualScalePresentationMono` (`Assets/Scripts/Actor/Character/presentation/NpcCastGroundConeTelegraphMono.cs`)는 원본 source=false / `__NpcVisualScaleProxy`=true를 유지한다. 다른 소유자가 둘 다 false로 바꾸면 native ApplyPresentation은 proxy가 꺼졌다고 판단하고 sourceEnabledBeforeProxy=false를 저장한다. lab snapshot을 복구해도 이 native baseline이 오염된 채 남아 다음 native 갱신에서 proxy가 다시 false가 된다. 실제 native 메서드 본문을 renderer carrier로 실행하여 지속 숨김 상태를 재현했다. 사용자가 본 특정 화면의 Unity 재현은 미확인이다.

CharacterManager는 black-cloth/chain-dragger 적에 native scale을 적용한다. AnimationMono.UpdateAttackDisabledCcPresentation은 native 경직 clip을 선택하고 종료 시 idle로 복귀한다. 확인한 chain-dragger stun.v2.anim은4개의 유효 Sprite와 flipX 곡선이며 enabled/alpha 곡선이 없다. ShaderControllerMono의 HitFlash/StunBlink는 rim/pulse를 조정하고 renderer를 직접 끄지 않는다. 원본은 수정하지 않았다.

적에게는 실제 native 경직/이동/정확한 피해 토큰의 impact만 남겼으며 적 Pose/clone 생성을 완전히 제거했다. 공격 lease도 원본 renderer.enabled를 쓰지 않고 유효한 대체 화면을 확인한 후 forceRenderingOff만 임대하여 native baseline을 보존한다. null clip/빈 Sprite/비활성 source를 거절하고 대체 화면 생성 실패 시 원본을 가리지 않고 native body playback으로 복귀한다. 자체 proxy.enabled만 조절할 수 있으며 원본 shader/CC 소유자는 계속 갱신한다.

## 승인된6종 Sprite 슬롯

PoseMode는 NativeAttackPoseMode.Default(현재 clip 끝 자세) / AttackPoseSprites. AttackPoseSpritesApproved 기본값 false. 공격 포즈의 파일 자동 탐색·자동 연결·이미지 로드를 추가하지 않았다. 이미지 채팅 `01a0f6db-978a-77e2-b660-e6baebad0270`에서 생성/사용자 직접 승인하고 총괄이 승인 에셋을 연결한다.

공개 슬롯 DungPose/GiPose/DeokPose/KungPose/DeoPose/ReoPose는 NativeAttackPoseSpriteSlot이며 Sprite, Offset(원래 visual 중심 기준 world XY), WorldHeight(기본1.8), Mirror(Off/AttackDirection/NativeFacing), Hold(기본.12초)를 노출한다. WorldHeight로 서로 다른 캔버스/PPU 크기를 정규화한다. Sprite mode는 새 SpriteRenderer를 사용하고 native 피격/소멸 shader 상태를 복사하지 않는다. PoseSlot(int stepIndex)이 슬롯을 선택한다. 승인/유효 Sprite/양수 크기/유지시간이 없으면 원본 animation을 사용한다. 전체 ComicPose 및 단계 HoldComicPose도 유지한다.

| 입력 단계 | 음절 | 슬롯 |
| --- | --- | --- |
| 0 | 덩 | DungPose |
| 1 | 기 | GiPose |
| 2 | 덕 | DeokPose |
| 3 | 쿵 | KungPose |
| 4 | 더 | DeoPose |
| 5,6,7 | 러 | ReoPose 재사용 |

새 adapter 계약 UsesPoseReplacement(NativeAttackCue cue)는 활성/단계 설정, 실제 combo cue, actor/visual 준비, 실제 clip 또는 승인 slot을 검사한다. 총괄은 Starting에서 이 결과로 native full body animation 생략 여부를 판단하고 발동 직전 다시 검사하여 준비 중 승인/슬롯이 바뀌면 native playback을 복구한다. 실제 CommandCommitted에서 즉시 대체 포즈를 표시하며 입력만으로 가짜 포즈/피해를 만들지 않는다. miss도 실제 발동 포즈는 가능하지만 적 반응/피격 파티클은 정확한 토큰과 실제 양수 피해만 소비한다.

만료/다음실제공격/평타/취소/비활성/사망/CC/전환/완료 시 정리한다. source visual root 또는 ancestor만 꺼져도 parent 없는 Sprite proxy를 지우고 TickVisuals가 과거 hold를 재생하지 않는다. mode 변경/승인 해제 시 기존 이미지 hold도 지운다. forceRenderingOff 임대값만 복구하고 원본 enabled는 건드리지 않는다.

## 파일과 검사

수정: 담당 폴더의 NativeAttackPresentationSettings.cs, NativeComboAttackPresentation.cs, NativeSpritePoseLease.cs, NativeComboAttackPresentationEditor.cs, EN/KO 전달 기록. 추가: Scripts/AttackPresentation/NativeAttackPoseSelection.cs, Editor/AttackPresentation/RunAttackPresentationRegression.ps1, AttackPresentationRegressionHarness.cs.txt, 이 EN/KO 기록 및 모든 meta. 컴포넌트 GUID `44448a987c0047c999acd8fc3fa1375e` 유지. 신규 selector `d034ae8d3866433782790fc39a156383`, regression runner `465b3eff0837492d8a608b31f68aa00c`, text harness `ab16ee3446f7439186aebaecf48b83e7`.

RunAttackPresentationRegression.ps1:23개 검사 PASS. 실제 현 native ApplyPresentation/RestoreAndHide 본문을 추출해 renderer carrier로 실행하여 기존 lease baseline 오염, 피해lease 제거 안정성, render-only 억제와 정상 native 복구를 확인한다. 실제 production pose selection 코드로8단계/범위오류/승인없음/슬롯없음/Default clip fallback/비활성/visual없음을 검사한다. source guard는 victim pose 생성, 원본 enabled 쓰기, 검증 전 숨김, visual root off ghost 유지, TickVisuals 재생 경로를 거부한다. GPU가 아닌 독립 로직/소스 검증이다. 증거 `C:/Users/machal89/AppData/Local/Temp/AttackPresentationRegression-d84908c943434f229ac653a50a4db052/`.

RunAttackPresentationStaticValidation.ps1: Unity6000.3.10f1 참조로 전체 native runtime + 담당 Inspector 컴파일 최종 PASS. 증거 `C:/Users/machal89/AppData/Local/Temp/AttackPresentationValidation-8c03567c9f774a79816923c22813d836/`. shared 통합검사/씬 직렬화는 총괄 소유. 이 담당자는 씬/adapter/shared event/native 원본/art를 수정하지 않았다.

다음 Unity 확인: 복사 BattleImpactLab 씬을 재시작하고 black-cloth/chain-dragger를 반복 피격시켜 native 경직 중/후 적이 계속 보이는지 확인한다. 피격 중 취소/연출 비활성도 확인한다. Default의8포즈, 승인false/빈slot의 정상 native body fallback을 확인한다.6이미지를 사용자 승인한 뒤 총괄이 슬롯/모드/승인을 연결하고 음절별 자세·러3회 재사용·크기/반전/offset·pause/비활성/사망·visual root만 off→on·과거포즈 무재생을 확인한다. 이미지 승인/적용 및 Unity 화면 수락은 대기 상태다.
