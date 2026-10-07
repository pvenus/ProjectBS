# 단일 폴더 이식 통합 — 2026-10-07

현재 루트는 **Assets/BattleImpactLab**입니다. 이전 Assets/Prototypes/BattleImpactLab을 옮기고 런타임·독립 씬 4개·이미지/폰트·데이터·프리팹·Editor 도구를 이 안에 모았습니다. asmdef/asmref와 포괄적인 Core 폴더는 없습니다.

CommandCombo / CommandUI / AttackPresentation / ActorMotion / HitFeedback / ScreenEffects를 Coordination이 연결합니다. Adapters는 캐릭터/전투 규약, Samples는 교체 가능한 스프라이트 전투입니다. 재사용 기능 이동 시 기존 스크립트 GUID를 유지했습니다. Assets/Scripts에 넣었던 4파일 변경은 해당 diff만 역적용했고 BattleExtensionHooks.cs/meta를 제거했습니다. 원본 코드/diff와 이전 전용 씬/컨트롤러는 Archives/ProjectBS에 비실행 텍스트로 남겼습니다. 다른 작업의 dirty 변경은 되돌리지 않았습니다.

실제 챕터1 첫 전투 배경·서진/적 idle 스프라이트·한글 폰트를 원본과 동일한 바이트로 복사하고 중복되지 않는 새 GUID를 부여했습니다. SourceAssets.json에 출처/해시를 기록했습니다. 승인 포즈 v2 6장과 새 구음 이미지의 미승인·비활성 상태도 유지했습니다. 독립 씬은 브리지 기반 **샘플 전투**입니다. ProjectBS 전체 GameSession/SO/챕터/적 AI 플로우를 런타임 의존으로 포함하지 않습니다.

## 검증

- **빈 프로젝트의 실제 Unity Import·Play Mode 175개 검사 PASS**. Unity 6000.3.10f1, 정상 Play 도메인 재로드, batchmode/nographics입니다. 이 폴더만 복사하고 내장 모듈만 켰습니다. UnityPlayModeEvidence.txt / VerifiedUnityModules.json과 로컬 Artifacts/BattleImpactLabPortability/final/UnityImportPlayMode.log를 보관했습니다.
- 씬 4개의 의존성이 폴더 내부/Unity 기본 에셋으로 해결됩니다. 실제 런타임에서 8리듬 입력→8공격 커밋·양의 피해·커밋당 한 음절·시동 구음 없음·포즈 복원·적 가시성·공통 시간 정지·미사용 이동 예산 정리·명시적 물리 스텝 공격 이동·실제 Collider2D 벽 스윕을 확인했습니다.
- 비동기 중복/오래된/일시정지/입력차단 콜백, 실행 없는 접수 타임아웃, 연결부 교체의 이전 실행자 취소, 경직 입력 제한, 이벤트 내부 취소, 실패 전 성공 입력 보존, 잘못된 일반공격/피해 시각, Always 재시동 순서, 총괄별 커맨드 영수증 구분을 검사했습니다.
- ProjectBS DLL 없이 Unity API만 사용한 Legacy / InputSystem / Both 컴파일 PASS. PortableFolder와 독립 Review 검사는 메타 누락/중복 GUID/직렬화 참조 폐쇄성/전용 타입/Assets/Scripts 훅 없음에서 PASS입니다. 현재 수치는 스크립트가 출력합니다. 검증 문서가 추가되면 메타 수만 늘고 런타임은 바뀌지 않습니다.
- 기존 순수 콤보·8음절 매핑, 노트 232개, 이식 공격 24개, 화면 pulse/수명주기 회귀도 새 경로에서 PASS입니다. 정적/stub 결과와 실제 Unity 결과를 구분합니다.

최소 프로젝트 시작 시 UnityEditor.Search의 내부 인덱싱 예외가 로그에 남았습니다. 검증기는 Editor update와 도메인 재로드 복구를 사용해 제품/런타임 175개 검사를 끝까지 수행했습니다. **물리 키보드/마우스 입력과 최종 GPU 화면 배치/품질은 미검증**입니다. 이동은 Play Mode의 명시적 물리 스텝으로 확인했으며 자연스러운 화면 프레임 시연이나 사용자 시각 승인을 의미하지 않습니다.

이 구현/검증 단계 완료 시점에는 브랜치·스테이징·커밋·푸시를 진행하지 않았습니다. Git 범위는 Assets/BattleImpactLab과 Assets/BattleImpactLab.meta입니다. README에 Import 방법·샘플 조작·외부 브리지 역할·Inspector 조절 위치를 안내했습니다.
