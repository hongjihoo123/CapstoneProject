# 불 원소 테스트

씬: `Test/Scenes/Fire_Test.unity` (Map_Training 복사본). 씬 이름이 `Fire_Test`이면 플레이 시작 때 `FireElementRig`가 스스로 붙습니다. 씬 파일은 고치지 않았습니다.

메뉴: `HJH/TEST/불 원소 테스트 (픽창부터)` (캐릭터 선택 → 아웃 업그레이드 `불` 탭에서 노드를 찍고 시작하면 Fire_Test로 넘어가 찍은 노드가 켜짐), `HJH/TEST/불 노드를 스킬 트리에 넣기`, `HJH/TEST/불 원소 테스트 씬 열기`, `HJH/TEST/불 원소 테스트 바로 플레이`, `HJH/TEST/불 이펙트 프리팹 만들기`

## 조작
| 키 | 동작 |
|---|---|
| Q / E | 화염구 / 화염방사 (시작 때 자동 장착) |
| F1 / F2 | 1단계 깊은 화상 / 불꽃 환류 |
| F3 / F4 | 2단계 번지는 불 / 불티 |
| F5 / F6 | 3단계 불바다 / 연쇄 폭발 |
| F7 | 허수아비 다시 세우기 |
| F8 | 화상 걸린 가장 가까운 적 처치 |

단계마다 하나만 켜집니다. 처음에는 깊은 화상, 불티, 불바다가 켜져 있습니다.

## 기본 효과
불 스킬이 맞으면 화상 스택 +1(최대 5). 5스택이 되면 폭발하고 주변 적에게 스택 2개를 줍니다.

## 이펙트 프리팹 (`Prefabs/`)
Shape of Dreams처럼 툰 셰이딩된 불 덩어리(노랑 빛면, 주황 몸통, 검붉은 테두리)가 사라질 때 가장자리부터 갉아먹히는 방식입니다(셰이더 `HJH/Test/FireToon`, 텍스처 `T_ToonPuff`). 프리팹을 직접 열어 고쳐도 됩니다.

| 프리팹 | 쓰이는 곳 |
|---|---|
| `FX_FireExplosion` | 5스택 폭발 (반지름 1 기준, 크기로 키움) |
| `FX_FireBlastMini` | 연쇄 폭발, 불티 착탄 |
| `FX_FireAura` | 적에 붙는 화상 불꽃 (스택 수만큼 커짐) |
| `FX_FireStackPop` | 스택이 쌓일 때 |
| `FX_FireCrack` | 깊은 화상(1단계) 균열 번쩍임 |
| `FX_FireReflux` | 불꽃 환류(1단계) 발동 |
| `FX_FireSparkBody` | 날아가는 불티 / 번지는 불 구슬 |
| `FX_FireZone` | 불바다(3단계) 장판 (반지름 1 기준, 모양만 키움) |

`HJH/TEST/불 이펙트 프리팹 만들기`는 프리팹과 머티리얼을 처음부터 다시 만듭니다. 프리팹을 손으로 고쳤다면 누르지 마세요.

## 파일
- `Scripts/FireElementRig.cs` 입력, 허수아비, 폭발, 노드 효과, 공통 피격 연출 끄기
- `Scripts/FireStackTarget.cs` 적 한 명의 스택과 오라
- `Scripts/FireSpark.cs` 불티와 번지는 불이 날아가는 구슬
- `Scripts/FireZone.cs` 불바다 장판
- `Scripts/FireFx.cs` 프리팹을 꺼내 쓰는 도우미
- `Scripts/FireLightFade.cs` 폭발 조명이 꺼지는 효과
- `Scripts/FireTestDemo.cs` 캡처용 자동 진행 (`Captures/_fire_demo.txt`가 있을 때만)
- `Scripts/FireTestPreview.cs` 이펙트를 하나씩 따로 찍기 (`Captures/_fire_preview.txt`가 있을 때만)
- `Editor/FireFxBuilder.cs` 프리팹 빌더
- `Textures/` 실사풍 플립북 텍스처(T_FireFlipA/B 불꽃, T_FireBall 불덩이, 연기, 불씨, 링). 원본 생성 스크립트는 `Assets/ArtSource/FireTest/build_fire_textures.py`
- `Docs/` 기획 HTML

## 공통 피격 연출 (이 씬에서만 끔)
불 이펙트를 가리던 흰 링, 흰 번쩍임, 푸른 번쩍임은 게임 공통 연출입니다. `FireElementRig.QuietCommonHit` / `MuteImpactPresentation`이 이 씬에서만 끄고, 씬을 나갈 때 되돌립니다.

| 증상 | 출처 | 끄는 방법 |
|---|---|---|
| 흰 링 + 흰 번쩍임 | `PlayerSkillContext.OverlapSphere`가 `SkillImpacts`를 올리고 `SkillPresentation.OnImpact`가 스킬 없음이면 흰색 `FX_Shockwave`, `LightFlash`, `ScreenPulse`를 띄움 | `OnImpact` 구독을 이 씬에서만 뺌 |
| 흰 링 (피격) | `CombatFeedback`의 `FX_Hit`(Sparks/Flare/Flash)와 `FX_HitFlare` | `_hitParticles` 끄고 `FX_HitFlare` 로드를 막음 |
| 푸른 번쩍임 | 적 몸 번쩍임(`HitFlash`)과 `FX_Hit` 색이 캐릭터 `HitColor`(푸른 계열)를 따름 | `_hitColor`를 주황으로 |
| 처치 때 화면 번쩍임, 회색 연기 | `strongKill` 임팩트 프레임, `_killBurst` | 둘 다 끔 |

## 기존 코드에 건드린 곳
`ElementSkillCast`에 `TargetHit` 이벤트 하나를 추가했습니다. 불 스킬이 적에게 맞을 때만 알립니다. 공통 연출은 반사로 이 씬에서만 끄므로 게임 코드는 그대로입니다.

## 한계
수치는 임시값입니다. 소리는 넣지 않았습니다. 에디터 전용입니다(에셋을 AssetDatabase로 읽음).
