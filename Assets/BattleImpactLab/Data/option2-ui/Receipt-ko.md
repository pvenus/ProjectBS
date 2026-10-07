# 시안 2 접근형 노트 개발 결과

날짜: 2026-10-04 (Asia/Seoul)
담당: 장단 UI. 씬과 어댑터 연결은 총괄 담당입니다.

## 적용 내용

`Scripts/Option2/ApproachingNotesView.cs`에 오른쪽 원형 판정 목표, 왼쪽에서 도착하는 노트, 코어가 가진 Perfect/Good/Bad 허용 구간의 거리 표시, 도달 시간 안내, 도착 예고 링, 실제 받은 판정 색상 pulse, 8입력 기록을 추가했습니다. `Anchor`와 `PixelOffset`으로 보드 중앙 위치를 바꾸고, 레일 폭/높이·노트 크기·원 크기·글꼴 크기·`DisplayFont`를 인스펙터에서 조정합니다. 원은 코드로 만든 UI이며 승인 대기 이미지는 사용하지 않습니다.

기본 `Exposure = CurrentPhrase`는 같은 구음과 키의 연속 입력을 하나의 가락으로 취급합니다. 네이티브 8단계 프로필 기준 덩/J 1회, 기덕/K 2회, 쿵/L 1회, 더러러러/I 4회입니다. 가락 내부 입력은 기존 레일과 시계를 유지하며 코어 승인 후 남은 노트만 표시합니다. `AllUpcoming`은 같은 레일에 다음 가락 노트도 보여줍니다.

판정과 단계 진행의 권위는 `ComboCore`에 있습니다. 기존 `NotePosition` 정적 API와 계산 의미를 유지했습니다. J/K/L/I는 프로필에 있는 실제 키를 프레임마다 한 번만 샘플링하며 입력 허용/컴포넌트 활성 게이트를 유지합니다. UI가 임의로 공격을 실행하거나 노트 좌표로 판정을 결정하지 않습니다.

성공 테두리는 실제 Perfect/Good/Bad 기록에만 적용합니다. Fail은 붉은 표식을 보이고 성공 테두리는 만들지 않습니다. StepIndex로 성공을 추정하지 않습니다. 성공·실패·취소·만료 및 이후 null 종료에서도 마지막 8번째 성공을 포함한 기록이 `ResultSeconds` 동안 남습니다. 새 콤보나 컴포넌트 비활성 시 결과·판정·pulse·기록을 초기화합니다. 시간은 총괄이 제공하는 시계를 사용합니다.

보드 전체가 화면 안에 들어오도록 비정상 anchor/offset/크기를 보정하고 레일을 GUI 그룹으로 클리핑합니다. GUI 색과 그룹을 복원합니다. 아주 작은 화면에서도 음수 사각형을 만들지 않지만 극단적으로 작은 창에서 글자가 읽힌다고 주장하지 않습니다.

## 인스펙터 권장 시작값

- Anchor `(0.5, 0.72)`, PixelOffset `(0, 0)`
- RailWidth `920`, RailHeight `94`, NoteSize `52`, TargetCircleDiameter `72`
- NoteFontSize `30`, LabelFontSize `20`; DisplayFont에 프로젝트 글꼴 지정
- Exposure `CurrentPhrase`, ApproachSeconds `2.2`
- GradePulseSeconds `0.3`, AnticipationSeconds `0.35`, ResultSeconds `1.2`

씬에 저장된 기존 Anchor `(0.5, 0.8)`은 총괄이 수정하기 전까지 유지됩니다. 이 담당은 씬·컨트롤러·코어·시동 로직·어댑터·공통 이벤트 파일을 수정하지 않았습니다.

## 검증과 남은 확인

Unity 6000.3.10f1 실제 API와 netstandard 2.1에 대해 view와 contracts 컴파일을 통과했습니다. legacy만 켠 경로와 두 입력 define을 켰을 때 선택되는 InputSystem 경로를 각각 컴파일했습니다.

`RunNotesPresentationChecks.ps1`은 실제 view·contracts·ComboCore 소스를 API/렌더러 캐리어와 함께 실행하여 **232개 assertion**을 통과했습니다. 기존 노트 좌표 5개, 화면 크기 7개, 범위 밖/비정상 인스펙터 값, 노출 방식 2개, 가락 1/2/1/4 구분, 오래된 판정 무시, StepIndex 성공 추정 금지, 4등급 기록과 pulse, 신규/비활성 초기화, 프레임 중복 키 처리 방지, 실제 코어 8입력 완료, null 종료 후 8번째 기록, 만료·실패·취소, GUI 그룹과 색 복원, 빈 프로필을 확인했습니다. 설치 없이 기존 .NET을 사용하며 실행 파일은 OS 임시 폴더에 생성합니다.

출력:

- 실제 Unity API 컴파일: `%TEMP%/ApproachingNotesValidation-8b9e6d9543804e1790a7aee7ce0e04bc`
- 소스 harness: `%TEMP%/ApproachingNotesChecks-d099ab3efb7546f3aff9c42cd2f5c9df`

검증은 정적 API 및 CPU 상태 흐름입니다. 실제 Unity GUI 화면·임포트된 글꼴·OS 키보드·Play Mode는 확인하지 않았습니다. Unity에서 1280×720/640×360 화면, K 2개와 I 4개 공유 레일, 실제 성공 테두리/pulse, 완료 후 마지막 8번째 기록, 취소, 두 번째 기회에서 초기화된 기록을 확인해야 합니다. 기존 판정 허용폭과 공격 타이밍은 바꾸지 않았습니다.

