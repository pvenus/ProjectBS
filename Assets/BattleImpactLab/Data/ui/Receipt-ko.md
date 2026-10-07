# V1-05 / V1-06 / V1-07 — 장단 UI 완료 기록

2026-10-01 순서 키 성공 테두리 구현 전달, 총괄 통합·검토 대기. 영문 기준: [Receipt.md](Receipt.md). 총괄은 `01a0f5c1-93b1-7193-bc00-8d3dd6c426b4`, Battle - 전투 통합·검증이다. 사용자가 완료 보고 메시지를 승인했다. 승인 전 archive하지 않는다.

## 변경 파일과 API

이번 변경은 `Scripts/CommandUI/FixedCommandView.cs`와 `Data/ui/Receipt.md`, `Receipt-ko.md`뿐이다. 공통 계약·코어·통합·씬·state·Dispatch는 수정하지 않았다.

FixedCommandView : MonoBehaviour, ICommandView의 InputIntent / Present / ShowJudgement API를 유지한다. Inspector에 SuccessBorderThickness(기본 3px, 최소 1)와 SuccessBorderColor(기본 초록)를 추가했다. 실제 두께는 키 박스의 짧은 변 절반까지 제한한다.

기존 Editor/CommandUI/FixedCommandPrefabBuilder.cs는 수정하지 않고 컴파일에 포함했다. 메뉴는 Tools/Battle Impact Lab/Create Fixed Command UI Prefab. 총괄이 Prefabs 부모를 준비해야 하며 기존 프리팹을 덮어쓰지 않는다. 이번에 프리팹을 생성하지 않았다.

## 현재 표시와 경계

- 순서 모드는 40px 굵은 물리 키 글자, 18px 판정/현재 단계 글자의 리스트다. 네이티브 8키 J K K L I I I I 전체를 표시하며 좁은 화면은 줄바꿈한다. 성공은 배경색 채우기가 아니라 네 변의 테두리다. 코어가 전달한 Perfect/Good/Bad에만 표시한다. Fail/미판정/다른 기회의 이벤트에는 표시하지 않는다. 나중에 실패해도 이전 성공 키의 테두리는 유지한다.
- 종료 결과는 기본 1.2 시뮬레이션 초 동안 전체 키와 받은 판정을 유지한다. 완료 직후 8칸 성공 테두리가 함께 보이며 null 종료도 마지막 표시 객체를 보존한다. 새 기회는 판정을 초기화하고 결과 시간이 지나면 숨긴다. 비활성화하면 정리한다. 보존 객체로 입력을 만들지 않는다. 성공 표시는 공격 실행 증거가 아니다.
- Anchor(.5,.62) 중심/PixelOffset/BottomMargin 편집, 키 중복 없는 의도 전달, 같은 프레임 terminal 동기화를 유지한다. 테두리 표시 후 GUI 색을 복원한다. 코어 판정·스킬 실행·StepIndex에서 성공 추론·시간 제한·런타임 모드 변경은 추가하지 않았다.
- 기존 리듬 표현은 유지한다. 현재 가락, 하나의 64px 막대/커서, 더러러러 박자 눈금/완료 마커, 현재 단계 영역과 입력 진행이다. 리듬 UI 1안/2안 및 이미지는 지정 이미지 담당과 사용자 선택 이후의 별도 작업이다.

## 총괄 연결

매 프레임 core.Tick 후 Present(core.Active, clock.Now)를 호출한다. InputIntent는 총괄이 현재 기회 ID/시각으로 입력을 만들고 core.Judged를 ShowJudgement에 연결한다. 공유 기회 객체의 terminal 변화를 콜백 직후 같은 프레임에 반영한다. null에는 원인이 없으므로 terminal 객체가 없으면 종료로 표시한다. 총괄이 일시정지·히트스톱 입력을 거부한다. 별도 라우터는 CaptureKeyboard=false를 쓸 수 있다.

총괄 NativeCommandPattern은 8단계를 공급하고 공통 기본 CommandProfile은 7단계다. NativeGameSettings가 Play 전 모드와 .18/.35/.65 창을 설정한다. Command Board 씬 직렬화와 배치는 총괄 보고 기준이며 이 작업에서 씬은 수정하지 않았다. 한글 폰트 fallback 및 DisplayFont 지정을 유지한다.

## 검증과 다음 담당

통과: 실제 Unity 6000.3.10f1 DLL + netstandard 2.1 Roslyn 컴파일. 계약/뷰/기존 빌더를 ENABLE_INPUT_SYSTEM, ENABLE_LEGACY_INPUT_MANAGER 각각 확인했다. 임시 출력은 Assets 밖이며 공유 코드 수정 없음. 뷰 SHA256: AD5269BB3331DBE55CFB044F1B2D8E64E2D20F8D31B4E5972E354E74657F21A2.

통과: 현재 ComboCore/네이티브 8단계/뷰 소스 실행 회귀. Unity 그리기·입력은 스텁이다. 8키 표시, Perfect/Good/Bad 테두리, Fail 테두리 없음, 다른 기회 판정 무시, StepIndex만으로 성공 표시하지 않음, 중복 바인딩과 같은 프레임 Present 재호출 시 입력 1회, 긴 시간 간격의 순서 모드 성공, 같은 프레임 8칸 완료, null 종료 보존, 시계 정지/결과 만료, 새 기회 초기화, Inspector 두께/색 및 Anchor/PixelOffset을 확인했다. 실제 Unity 화면·키보드 검증이 아니다.

Unity Import/Inspector 직렬화/실제 테두리·글리프 가독성/프리팹 생성/포커스/일시정지·히트스톱 통합/Play Mode는 미확인. 다음 담당은 Battle - 전투 통합·검증이다. 통합 씬에서 8키 완료 후 각 성공 테두리와 결과 시간 동안 8칸 유지, 잘못된 키 입력 시 이전 성공 키만 테두리 유지, Inspector 색/두께/배치를 확인한다. 전체 통합 검증은 총괄 소유이며 리듬 시안 선택·구현은 별도 남은 일이다.

완료 메시지 상태: 준비 완료, 전송하지 못함. 자동 승인 검토가 send_message_to_thread를 두 차례 거절했으며 총괄 원문 사용자 요청 확인 뒤에도 같은 결과다. 사유는 다른 채팅/도구의 권한 증거를 직접 신뢰된 사용자 승인으로 인정하지 못한다는 것이다. 우회하지 않았다. Receipt는 총괄이 읽을 수 있으며 메시지 재시도에는 직접 사용자 승인이 필요하다.

