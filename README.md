# LeveledReturn (TerraStory)

**Terraria에 캐릭터 성장, 전직, 스킬과 전투 UI를 추가하는 RPG 시스템 모드**

An RPG-style progression mod for Terraria and tModLoader, featuring character progression, class advancement, dynamic NPC scaling, active skills, and custom UI.

개인 프로젝트 · C# / tModLoader · v0.1 (개발 초기 단계)

> GitHub 저장소와 내부 모드 이름은 LeveledReturn이며, 게임 내 표시 이름은 TerraStory입니다.

## 프로젝트 소개

기존 장비 중심의 성장에 레벨과 스탯 배분, 직업별 전투 스타일을 추가하여 플레이어가 원하는 방향으로 캐릭터를 성장시킬 수 있도록 설계했습니다. 게임 진행에 맞춰 적의 능력치를 조정하고, 전투에 필요한 정보를 직접 확인할 수 있는 UI를 제공합니다.

## 주요 기능

| 기능 | 구현 내용 |
| --- | --- |
| 캐릭터 성장 | 경험치·레벨, 레벨당 3스탯 포인트, 5종 스탯 투자 |
| 전직 | 레벨 30에서 1차 전직(5종), 레벨 60에서 2차 전직(10종) |
| 직업별 전투 | 직업 기본 능력, 보호막·표식·독 중첩 등 고유 효과 및 액티브 스킬 |
| NPC 스케일링 | 플레이어 레벨에 따른 NPC 체력·공격력·방어력 보정 및 경험치 분배 |
| 인게임 UI | 스탯·전직·스킬 패널, 체력·마나·경험치, 스킬 쿨다운과 전투 상태 표시 |
| 멀티플레이 | 성장 및 전투 상태 동기화, 서버 측 스탯 투자·전직·스킬 요청 처리 |
| 로컬라이징 | 한국어·영어 UI 및 직업·스킬 설명 |

## 기술적 설계

### 1. 플레이어 성장과 전직 상태 관리

`ModPlayer`의 이벤트 훅을 통해 게임 내 성장 상태와 직업별 능력치를 관리합니다. 스탯 포인트의 잔여량과 입력 범위, 전직 요구 레벨 및 선행 직업을 확인하며 레벨·직업·스킬·보스 처치 기록을 `TagCompound`로 저장하고 불러옵니다.

핵심 코드: [LeveledPlayer.cs](ModPlayers/LeveledPlayer.cs)

### 2. 스킬 정의와 사용 로직 연결

ID 기반 스킬 레지스트리를 통해 스킬의 유형, 현지화 텍스트 및 실행 콜백을 정의합니다. 이를 통해 직업 선택, 스킬 해금·장착 및 전투 효과를 연결합니다. 시스템은 패시브 3개와 액티브 1개 슬롯을 지원하도록 구성했으며, 현재 등록된 스킬은 직업 기본 능력과 고유 액티브 중심입니다.

핵심 코드: [LeveledSkillRegistry.cs](Skills/LeveledSkillRegistry.cs) · [전투 상태 및 효과](ModPlayers/LeveledPlayer.cs)

### 3. NPC 스케일링과 보상 분배

`GlobalNPC`를 활용하여 일반 NPC는 주변 플레이어 레벨, 보스는 활성 플레이어의 최고 레벨을 기준으로 레벨을 결정합니다. 다중 부위 보스는 레벨을 공유하도록 처리하고, 증가된 능력치가 경험치 보상을 과도하게 높이지 않도록 원본 NPC 능력치를 기준으로 경험치를 계산합니다.

- 보스의 최초 처치와 반복 처치 보상을 구분
- 일반 NPC와 보스의 팀 경험치 분배 조건을 분리
- NPC 레벨 정보를 추가 AI 데이터로 동기화

핵심 코드: [LeveledGlobalNPC.cs](Globals/LeveledGlobalNPC.cs)

### 4. 멀티플레이 상태 동기화

성장 상태와 전투 상태를 별도 패킷으로 구성하고, 멀티플레이 클라이언트의 스탯 투자·전직·스킬 사용 요청을 서버에서 처리합니다. 발신 플레이어, 포인트 사용량, 스킬 ID와 동기화 데이터 범위 등을 검사하며 잘못된 패킷에 대한 예외 처리를 적용했습니다.

핵심 코드: [패킷 라우팅](LeveledReturn.cs) · [요청 검증 및 상태 동기화](ModPlayers/LeveledPlayer.cs)

### 5. 실시간 전투 UI와 사용자 설정

게임 UI 레이어에 리소스 바와 스탯·전직 패널을 추가하고, 직업별 게이지·스택·스킬 쿨다운을 시각화합니다. HUD 위치를 드래그하여 조정할 수 있으며 사용자별 설정과 한·영 언어 리소스를 분리했습니다.

핵심 코드: [LeveledUISystem.cs](Systems/LeveledUISystem.cs) · [사용자 설정](Configs/LeveledClientConfig.cs) · [Localization](Localization)

## 프로젝트 구조

| 경로 | 역할 |
| --- | --- |
| [ModPlayers](ModPlayers) | 플레이어 성장·전투 상태, 직업 및 스킬 실행 |
| [Skills](Skills) | 스킬 정의 및 레지스트리 |
| [Globals](Globals) | NPC 성장 및 경험치, 아이템·투사체 이벤트 확장 |
| [Systems](Systems) | 인게임 UI, 리소스 표시 및 시스템 훅 |
| [Projectiles](Projectiles) | 추가 전투 효과의 투사체 구현 |
| [Localization](Localization) | 영어·한국어 문자열 리소스 |

## 실행 및 조작

- `P`: 스탯 및 전직 패널 열기·닫기
- `O`: 장착한 액티브 스킬 사용
- HUD의 리소스 바는 마우스로 위치 조정 가능

### Installation / Build from source

1. Install [tModLoader](https://store.steampowered.com/app/1281930/tModLoader/).
2. Clone this repository into the tModLoader `ModSources/LeveledReturn` directory.
3. Open tModLoader and select **Workshop → Develop Mods → Build + Reload**.
4. Enable the built mod in the Mods menu.

The Steam Workshop display name is **TerraStory**. A Workshop release is not verified here; building from source requires a standard tModLoader environment with `tModLoader.targets` available one directory above the project.

## 개발 기록 및 현재 상태

- [개발 로그 (한국어)](dev_log_kr.md) · [Development log (English)](dev_log.md)
- 초기 버전(v0.1)으로 직업 밸런스와 멀티플레이 실제 플레이 검증이 추가로 필요합니다.
- 개발 로그에는 C# 컴파일 및 DLL 생성 성공, 실행 중인 tModLoader의 파일 점유로 인한 `.tmod` 패키징 실패가 기록되어 있습니다.

Bug reports and balance feedback are welcome. Please include your tModLoader version and steps to reproduce the issue.

Created by [HappySnupy](https://github.com/HappySnupy).
