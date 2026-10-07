# 시안1 — 타격 이미지 작업 결과

상태: 2026-10-01 독립 래스터 이미지 4개를 생성하여 총괄 / 공격 worker 통합용으로 전달했습니다. Unity Import와 Play Mode는 미검증입니다. 영문 기준 문서: [Receipt.md](Receipt.md).

## 결과물

built-in `image_gen`을 개별 4회 호출하여 서로 다른 PNG 4개를 만들었습니다. 시트 잘라내기, HTML/SVG 게임 이미지 대체, CLI/API fallback, Python 이미지 편집·리사이즈·변환은 하지 않았습니다. built-in generated_images 원본을 보존하고 프로젝트에 바이트 그대로 복사했습니다.

모두 1254 × 1254 RGBA PNG입니다. 정확한 프롬프트 / 원본 경로: [PromptSet.json](PromptSet.json). 소비 경로 / GUID / 의도된 Sprite main fileID: [SpriteManifest.json](SpriteManifest.json). 읽기 전용 Pillow 검사와 정적 metadata 증거: [Verification.json](Verification.json).

아래 PNG 경로 기준은 `Assets/Prototypes/BattleImpactLab/Art/ImpactSets/`입니다.

| 이미지 | 상대 PNG 경로 | GUID |
| --- | --- | --- |
| ink-slash | `Ink/ink-slash-v1.png` | `d368d1823cf447d2bf310af55036f25f` |
| ink-impact | `Ink/ink-impact-v1.png` | `46a3d25a2f8a48f9b26a446f35bb2c20` |
| comic-slash | `ComicSfx/comic-slash-v1.png` | `64594b923901412e8f033c608b2e99e0` |
| comic-impact | `ComicSfx/comic-impact-v1.png` | `857266035fd24ca3b087e52aeef23c14` |

Sprite 참조는 각 GUID와 `fileID: 21300000`, `type: 3`을 사용하도록 작성했습니다. 이 Single Sprite ID가 실제 Unity AssetDatabase에서 해석되는지는 아직 검증하지 않았습니다.

## Sprite import 설정

기존 프로토타입 Sprite `Assets/Prototypes/StageStoryDemo/Art/Board/Chapter1MapUnderlay.png.meta`를 참고했습니다. 시작 당시 BattleImpactLab에는 PNG Sprite meta가 없었습니다. Single Sprite (`spriteMode: 1`), 빈 slicing table, 의도된 `internalID: 21300000`, 물리 모양 생성 비활성, 얇은 먹선 보존을 위한 기본 무압축 설정으로 조정했습니다.

`textureType: 8`, 원본 alpha / `alphaIsTransparency: 1`, sRGB, mipmap 비활성, bilinear, clamp, NPOT 크기 변환 비활성, 최대 2048, 중앙 pivot (0.5, 0.5), PPU 100, Full Rect입니다. 원본 Sprite 크기는 PPU 100에서 12.54 × 12.54 world unit이므로 공격 presenter가 크기·색·노출 시간·sorting·애니메이션을 책임집니다. 각 컨셉의 slash / impact를 짝으로 사용합니다. 이미지는 단일 정지 프레임이며 재생 연출은 소비자가 담당합니다.

## 정적 / 시각 검증

PASS: 서로 다른 SHA-256 4개, 원본 / 프로젝트 복사본 해시 일치, PNG 무결성, 실제 alpha 0–255를 가진 RGBA, 완전 투명 / 반투명 픽셀 존재, 필수 Single Sprite meta 설정.

완전 투명 영역 비율은 ink-slash 80.30%, ink-impact 65.91%, comic-slash 82.24%, comic-impact 70.32%입니다. 그림 영역에는 alpha ≥ 240 픽셀이 충분히 있으며 반투명에는 붓결 / antialiasing이 포함됩니다.

엄격한 외곽 전체 alpha 0 검사에서는 ink-impact 왼쪽 / 아래 경계에 alpha 1/255 픽셀 9 / 11개, comic-impact 아래 경계에 30개가 검출됐습니다. 다른 외곽은 완전히 투명합니다. 원본을 후처리하지 않았으며 완벽히 빈 경계라고 보고하지 않습니다.

실제 저장 PNG 4개를 흰색 / 어두운 배경에서 큰 크기와 96 px 크기로 프리뷰 검토했습니다. 브라우저의 16개 표시 모두 원본 1254 × 1254로 로드됐습니다. slash / 방사형 hit 실루엣이 구분되고 문자·캐릭터·무기·프레임·워터마크·배경 그림이 보이지 않습니다. Ink는 검정 마른붓 / 아이보리 edge, ComicSfx는 크림 / 연금색 면과 검정 획으로 통일했습니다. 어두운 배경의 Ink는 좁은 아이보리 획에 가독성을 의존하며 작은 ink-impact의 검정 중심과 먹방울은 대비가 낮습니다. 실제 게임 대비 / 속도는 통합 검토가 필요합니다.

[Preview.html](Preview.html)은 실제 PNG를 프리뷰 전용 흰색 / 어두운 CSS 배경 위에 표시합니다. [Preview-render.png](Preview-render.png)은 저장된 브라우저 전체 페이지 캡처로 게임 Sprite가 아닌 검증 자료입니다.

## 인계와 한계

수정 소유 범위는 Art/ImpactSets, Data/impact-images 및 해당 metadata뿐입니다. Scenes / Scripts / Editor / 운영 자산 / 공유 계약을 수정하지 않았고 commit / staging하지 않았습니다.

총괄 / 공격 worker가 Unity Import 후 각 GUID의 Sprite / main fileID 21300000 해석, Inspector alpha / 얇은 edge 품질을 확인하고 독립 테스트 씬에서 두 컨셉을 소비하여 sorting·크기·수명·밝고 어두운 배경의 가독성을 검증해야 합니다. 정적 검사와 브라우저 합성은 Unity Import 또는 Play Mode 성공 증거가 아닙니다.

