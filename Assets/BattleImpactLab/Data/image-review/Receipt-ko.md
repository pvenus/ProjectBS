# 전투 공통 이미지 검토 결과

영문 원본: Receipt.md. Task: 전투 공통 이미지. 갱신일 2026-10-01. 사용자 승인 대기. 이 이미지 담당은 씬/기존 Sprite/런타임 코드/생성 SO를 변경하거나 연결하지 않았다.

## 최종 검토 대상

리듬 UI 컨셉 2장은 실제 1536×1024 RGB다. 투명 포즈 6장은 모두 실제 1254×1254 RGBA, alpha 0–255다. 도구가 요청한 1536 정사각 대신 반환한 원본 크기와 바이트를 그대로 보존했다. 포즈 v1 6장도 출처 기록용으로 남기고 SpriteManifest.json에서 선택된 8장을 구분했다. 작업 폴더 PNG 14장은 모두 내장 image_gen 생성/수정 결과이며 CLI/코드로 만든 그림/Python 이미지 편집/리사이즈/alpha 조작은 없다.

다음 경로는 Assets/Prototypes/BattleImpactLab/Art/ReviewRequests/ 기준이다.

| 대상 | 선택 파일 | PNG meta GUID |
| --- | --- | --- |
| 리듬 1안 | RhythmUI/rhythm-option-1-v1.png | eeba9e5ff63947569940028a2dc8b361 |
| 리듬 2안 | RhythmUI/rhythm-option-2-v1.png | ba228f7989554021af84c9fa24e15d05 |
| 덩 | SeojinPoses/A/seojin-dung-v2.png | 3259afbd791f4cf8b5446cb3a7e4c123 |
| 기 | SeojinPoses/A/seojin-gi-v2.png | 5de4457df118453e9c049f6fad12cff1 |
| 덕 | SeojinPoses/A/seojin-deok-v2.png | 8664ca6f6dab4dba8e6186c8b3df9db0 |
| 쿵 | SeojinPoses/B/seojin-kung-v2.png | b3392025d6104ff1a290223c1bddb47f |
| 더 | SeojinPoses/B/seojin-deo-v2.png | 12bc9d0592c745b1b5fa6e07bbfb26e0 |
| 러 | SeojinPoses/B/seojin-reo-v2.png | 19b387888a5f40f8b4481d7fdc88d0bd |

Single Sprite 의도: fileID 21300000/type3, PPU100, 중앙 pivot(0.5,0.5), Full Rect, sRGB, mipmap 없음, clamp, 원본 alpha, NPOT 크기 유지, 기본 비압축. Unity AssetDatabase에서 실제 Sprite로 해석됐는지는 아직 검증하지 않았다.

## 컨셉 해석

두 그림 모두 J K K L I I I I / 덩 기 덕 쿵 더 러 러 러의 정확한 대응을 표시한다. 1안은 고정 키와 왼쪽→오른쪽 진행바이며 Perfect/Good/Bad 모두 공격 발동을 설명한다. 2안은 이동 노트와 오른쪽 고정 원형 판정박스, 성공 키입력에 의한 다음 게이지 교체, 현재 키 하나, 더러러러 I4음의 한 가락/공유게이지를 설명한다.

2안 상단 전체 순서표는 설명용이며 실제 현재 HUD가 아니다. 1안의 4.1초는 컨셉 예시다. 기존 native 시각을 비례 배치에 참고했지만 새 리듬 모드의 전체시간/판정창은 확정되지 않았다. 정확도에 따른 좋은 결과라는 문구도 피해 보너스를 뜻하지 않으며 현재 판정 표시는 시각 피드백이다. 총괄도 두 컨셉 실물을 별도로 검토해 핵심 동작 설명에 동의했다.

## 정체성과 검사 근거

서진 SO에서 오른쪽 idle PNG를 추적하고 기존 portrait 및 실제 jangdan active5/6/7/8 PNG를 확인해 참고했다. canonical JSON도 서진/Player/SoldierBase/scale .3을 확인했다. IdentitySpec.md에 복장/비율/무기/시점을 기록했다. 각 포즈의 검격은 native 의미에 맞춘 아트 제안이며 원본 애니메이션의 타이밍 증명이 아니다. 같은 정체성/수채·먹선/오른쪽 시점/캔버스 크기/pivot을 유지하지만 몸 크기와 발 위치의 픽셀 단위 완전 일치는 보장하지 않는다. 기의 올린 검과 러의 넓은 자세는 캔버스를 더 사용하며 덕의 칼은 원근 때문에 짧게 보인다. 런타임 WorldHeight/Offset 조정은 후속 검토 사항이다.

선택 8장 모두 생성 원본과 작업 폴더 복사본 SHA-256이 일치했다. VerifyImages.py는 PNG 무결성/실제 크기/alpha/두꺼운 그림 영역/가장자리/meta를 읽기 검사했고 Verification.json에 기록했다. 포즈의 완전 투명 비율은 70.11–78.06%이며 alpha≥240의 그림 픽셀이 충분히 있다. 모든 가장자리가 alpha0인 것은 아니다. 기 아래 가장자리에 미세 픽셀7개, 더 왼쪽에1개가 남으며 나머지 선택 포즈 경계는 전부 투명이다. 기록된 선명 RGB 검사 기준에서 색 테두리 잔여는 실제 alpha≤4/255이며 alpha≥32 픽셀은 없다. 원본 미리보기에서는 일반 alpha 합성보다 강하게 보일 수 있다. 코드로 지우지 않고 원본을 보존했다.

루트는 실제 UI2장과 선택 포즈6장을 모두 열어 몸/무기 미잘림, 캐릭터 글씨/HUD/배경 없음 등을 확인했다. 여백은 보완했지만 모든 극점에서 동일한 숫자 여백을 보장하지 않는다. UI1/2 선택과 포즈별 승인/수정은 사용자가 실물을 보고 결정한다.

## 전달과 검증 경계

승인된 전달 대상: 총괄 01a0f5c1-93b1-7193-bc00-8d3dd6c426b4, 장단 UI 01a0f5c3-a6d2-7440-932f-728c7b18b156, 공격 연출 01a0f69b-7dd5-71b0-935f-b74001bc552a. 외부전달 배치 호출은 사용자 중단으로 결과가 반환되지 않아 실제 전달 성공 여부는 미확인이다. 이후 총괄이 이미지8장과 문서를 직접 읽고 인수했다고 확인하고 추가 호출 중단을 지시했다. HandoffRecord.json에 이 사실을 기록했다. 새 사용자 채팅은 만들지 않고 내부 서브에이전트3개가 병렬 작업했다.

공격 슬롯 Dung/Gi/Deok/Kung/Deo/Reo를 덩/기/덕/쿵/더/러/러/러 8회 발동에 대응한다. 명시적인 승인 전에는 공격 포즈 승인값을 false로 유지하고 이 전달만으로 이미지 자동탐색/적용하지 않는다. UI도 사용자의 안 선택을 기다린다. Unity Import/Inspector/최종 Sprite 크기·정렬/실전 배경 alpha 합성/Play Mode는 미검증이다. 파일 검사는 런타임 승인을 대신하지 않는다.
