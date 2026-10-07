# 시안1 네이티브 공격 연출 전달 기록

영문 정본: [AttackPresentationReceipt.md](AttackPresentationReceipt.md). 갱신 2026-10-01.

최신 후속 기록: [AttackPoseSpriteAndVisibilityReceipt-ko.md](AttackPoseSpriteAndVisibilityReceipt-ko.md). 피격 가시성 수정·renderer 소유권 보강·승인 제한 6포즈 시스템은 이 후속 기록을 따른다. 첫 작업의 적 화면 freeze와 기존 adapter helper는 후속 수정으로 대체했다.

담당 작업 채팅 `01a0f69b-7dd5-71b0-935f-b74001bc552a`, 총괄 `01a0f5c1-93b1-7193-bc00-8d3dd6c426b4`. 이 담당자는 `Scripts/AttackPresentation`, `Editor/AttackPresentation`, `Data/attack`과 해당 meta만 작성했다. 씬·Integration·Effects·ScreenPresentation·CommandUI·원본 스크립트·생성 SO·아트 importer는 이 담당자가 수정하지 않았다. 기존 dirty 작업을 보존했으며 stage/reset하지 않았다.

## 공개 API와 총괄 연결

컴포넌트는 `BattleImpactLab.NativeComboAttackPresentation`. 공개 필드 `Events`, 독립 스위치 `Movement/Reactions/ComicPose/Particles`, `Steps[8]`, `SpriteSet`, `InkImpactSprites/ComicImpactSprites/CustomImpactSprites`, `MaxParticles`, `ReceiptLifetime`, `MaxStaggerApplicationsPerCombo`를 제공한다. 공개 메서드는 `UsesComicPose(int stepIndex)`, `Clear()`, 읽기 전용 값은 `ActiveParticleCount`이다.

단계별 Inspector 값은 이동거리/속도, 실제 경직 시간, 넉백/모으기 거리·반응속도·모으기 정지반경, 보스 거리/경직 상한, 만화 자세 사용/샘플위치/유지시간, 파티클 크기/수명/색/Sprite override이다. `NativeHitSpriteSet`은 Ink/ComicSfx/Custom. 단계 Sprite override가 선택한 셋보다 우선하고 Sprite가 없으면 대체 피격 이미지를 만들지 않는다. Inspector 버튼은 생성 Sprite 참조만 연결하며 importer를 변경하지 않는다.

최신 계약은 J K K L I I I I → 덩 기 덕 쿵 더 러 러 러, 총8공격/각1타격이다. 모든 단계 기본값은 실제 발동 순간 끝 자세 샘플 `.98`, 유지 `.12초`, 단계별 off 가능이다. `.98`은 loop clip의 정확한 끝 시각에서 첫 프레임이 재샘플되는 것을 피하기 위한 초기값이며, 실제 clip 화면 적합성은 검증 전이다.

총괄은 복사씬 options group에 컴포넌트를 추가하고 Events 및 adapter.AttackPresentation을 연결한다. 실제 clip/승인 Sprite의 준비 여부는 `UsesPoseReplacement(cue)`로 확인한다. `UsesComicPose(step)`는 Default모드 기존 helper만 제공한다. Starting은 이동/receipt만 준비하고 Committed가 HUD/flash와 같은 타임스탬프에 즉시 자세를 보여준다. 다음 Starting은 직전 자세를 지우지 않는다. 자세는 hold 만료 또는 다음 실제 commit 때 교체된다. 빠른 I 단계에서는 실제 commit 사이 `.12초` 최소 간격을 권장한다. 큐 간격/씬 직렬화는 총괄 소유이다.

## 실제 피해 출처와 반응

조사로 기존 `SkillUseContext.ComboToken → ProjectileRuntimeData.comboToken` 경로와 resolver/factory 복사를 확인했다. 이 담당자가 최소 원본 확장안을 제안했고 총괄이 적용했다: `CharacterDamageRequest.sourceExecutionToken`, `ProjectileHitHandler.BuildDamageRequest`에서 `runtimeData.comboToken` 복사, 버스 `NativeDamageCue.CommandReceipt`에 그대로 전달. Starting/Committed receipt는 실제 native UseSkill의 `token + ":sub:0"`와 동일하다.

양수 피해, 정확한 미만료 receipt, caster/attacker 일치, target CharacterManager root를 요구한다. receipt+target root로 중복 제거한다. 출처 없는 피해를 최신 단계로 추측하지 않는다. miss/거절/0피해에는 반응과 피격 파티클이 없다. 성공한 치명타 피해는 피격 Sprite를 만들 수 있지만 사망 대상에 추가 반응은 적용하지 않는다.

실제 경직은 네이티브 `Mouse3CrowdControlPolicy.ResolveDuration` 후 `SetStat(StunDuration, max(existing, resolved))`를 사용한다. 보스는 `BossStaggerCap`, 대상/콤보별 추가 경직은 `MaxStaggerApplicationsPerCombo` 기본3회로 제한한다. SequenceOnly에서 같은 기회를 오래 기다려도 활성 기회의 적용횟수를 유지한다. 기존 스킬의 네이티브 CC는 별도 소유이며 더 긴 경직을 줄 수 있다. Reactions를 끄면 이후 적용과 이 담당자의 이동 큐를 중단한다. 후속 수정으로 적 화면 snapshot을 제거하여 native CC animation/hitflash/stunblink가 적 renderer를 계속 소유한다. 이미 성공한 네이티브 경직은 원래 상태 갱신으로 자연 만료하고 다른 원인의 stat를 삭제/롤백하지 않는다.

넉백/모으기는 네이티브 저항을 반영하고 한 receipt의 두 거리 합에 보스 상한을 적용한다. 모으기 중심은 피해 시점 caster 위치를 고정하고 정지반경을 지킨다. 대상별로 넉백 후 모으기 순서를 유지한다. 같은 Ticked 시계의 delta를 누적한 뒤 실행순서20000의 FixedUpdate에서 `MovementMono.ApplyDisplacement`로 한 번 소비한다. 이 네이티브 API는 collider cast와 MORPG sweep을 사용한다. 기본 평타에 새 이동을 더하지 않으며 collision이 요청 이동거리를 줄일 수 있다. 피해/판정/타격체/콤보기회는 생성하지 않는다.

## 자세와 정리 근거

`NativeSpritePoseLease`는 공격 전용이다. Default모드는 Transform/SpriteRenderer만 복사하며 gameplay script, Animator, Collider, 이벤트를 복제하지 않는다. BodyClip.SampleAnimation은 복사 계층만 샘플하고 root transform은 매 프레임 원래 visual root 위치로 복구해 root motion을 버린다. 유효한 대체 화면을 확인한 후 원래 renderer의 `forceRenderingOff`만 임대한다. 원본 `.enabled`를 쓰지 않으며 proxy sorting은 원래 sorting을 따른다. 네이티브 AnimationMono/control의 활성 상태·Animator 속도·coroutine는 이 담당자가 바꾸지 않는다.

유지 종료·새 실제 commit·기본 평타 commit·취소·버스 비활성/교체·전투완료·대상 사망/전환/CC·담당 컴포넌트/GO 비활성·Destroy에서 정리한다. OnDisable은 임대한 원래 `forceRenderingOff` 값을 동기 복구하고 임시 GO를 즉시 비활성화한 뒤 Destroy한다. visual root/ancestor 비활성 시 hold를 지워 재활성 때 재생하지 않는다. receipt/contact 기록도 지운다. input/movement/facing lock을 취득하지 않는다. ApplyDisplacement가 중단한 네이티브 이동을 오래된 snapshot으로 재시작하지 않으며 다음 이동 지시는 원래 input/AI가 담당한다.

## 추가 파일과 GUID

| 파일 | meta GUID |
| --- | --- |
| Scripts/AttackPresentation/NativeComboAttackPresentation.cs | `44448a987c0047c999acd8fc3fa1375e` |
| Scripts/AttackPresentation/NativeAttackPresentationSettings.cs | `cd83393f611745feb92332c4ae80f284` |
| Scripts/AttackPresentation/NativeSpritePoseLease.cs | `2adc9f8688a04cdd82796a6d94c4a36e` |
| Editor/AttackPresentation/NativeComboAttackPresentationEditor.cs | `a4f6b40c9799448b8572f69a18cf0729` |
| Editor/AttackPresentation/RunAttackPresentationStaticValidation.ps1 | `552c2c96bf654ab689f0d0915a316241` |
| Data/attack/AttackPresentationReceipt.md / -ko.md | 인접 meta 참조 |

Sprite importer/씬 연결은 총괄/이미지 담당 소유다. `Art/ImpactSets/Ink/ink-{impact,slash}-v1.png`, `Art/ImpactSets/ComicSfx/comic-{impact,slash}-v1.png`의4파일을 두 장씩 셋으로 연결한다. 확인된 피해마다 셋에서 순서대로 Sprite를 선택한다. enum/단계 Sprite override로 교체한다. 생성 파일은1254px/PPU100이므로 기본 `ParticleScale=.15`에서 Sprite 전체너비는 약1.88worldunit이다. 실제 화면 조정 전 초기값이다. 로컬 이미지 확인에서 ComicSfx 노랑/흰색 burst가 Ink 어두운 burst보다 밝았으며 실제 챕터1 배경에서 대비는 미확인이다.

## 검증 경계와 다음 확인

`Editor/AttackPresentation/RunAttackPresentationStaticValidation.ps1`은 실제 Assembly-CSharp 소스/참조 전체와 신규 prototype runtime 소스를 컴파일하고, 방금 생성한 assembly와 Unity Editor API로 담당 Inspector를 컴파일한다. Sprite 크기/셋 연결과 renderer layer/property-block 보존 보정 후 2026-10-01 Unity6000.3.10f1 참조/Roslyn .NET8.0.300에서 최종 PASS. 증거 경로 `C:/Users/machal89/AppData/Local/Temp/AttackPresentationValidation-ce66576d028f4f48b9df0dbf4796179e/`. 모든 담당 asset의 meta 존재와 컴포넌트 GUID의 단일 asset meta를 확인했다. 이후 총괄 수정본은 마지막 통합검사를 다시 수행해야 한다.

Unity Import·Inspector 조작·Play Mode·clip 계층 경로 적합성·생성 Sprite 크기/sorting·물리/input 공존·화면 타이밍은 미확인이다. 구현/정적컴파일 완료이며 화면 수락 완료가 아니다. 피격 GO/proxy는 수 제한된 임시 객체이고 production pool은 없다.

총괄의 다음 확인: 복사 BattleImpactLab.unity에 연결하고 생성 Sprite를 import한 뒤 Play. 8개 발동 끝 자세, miss와 양수 피해 차이, 단계 이동/경직/넉백/모으기 수치와 Ink/ComicSfx 교체를 확인한다. 유지 도중·pause 중 컴포넌트/options GO를 끄고 재활성하여 body visibility/control 복구와 과거효과 무재생을 확인한다. 벽/맵 경계, 저항/보스, 반복 target root, 기존 native stun 보존도 확인한다. 통합 및 사용자 수락은 총괄 소유이다.
