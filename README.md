# Taming the Cat's Path (고양이 길 들이기)

A top-down puzzle game made in Unity 6. Move the furniture so the robot vacuum charges before the cat reaches the cake.

가구를 옮겨, 고양이보다 로봇청소기가 먼저 충전하게 만드는 탑뷰 퍼즐 게임입니다.

- **Playtime video:** https://youtu.be/Q1kQNka7KCI
- **Project report:** `Taming_the_Cats_Path_Final_Report.pptx`
- **Developer:** Oh Hyeonbin (solo project) · 3D Game Basics final project

## How to run · 실행 방법

1. Download this repository (Code → Download ZIP) and unzip it.
2. Open the `WindowsBuild` folder and run the `.exe` file.
3. Keep the `_Data` folder next to the `.exe`.

압축을 푼 뒤 `WindowsBuild` 폴더의 `.exe`를 실행하세요. `_Data` 폴더는 `.exe`와 같은 곳에 있어야 합니다.

## How to play · 조작 방법

| Key | Action | 동작 |
|---|---|---|
| W A S D | Move the ghost | 유령 이동 |
| Shift | Run | 달리기 |
| E | Pick up / place furniture, enter a door | 가구 집기·놓기, 문 들어가기 |
| Q / R | Rotate held furniture 90° | 가구 회전 |
| Space | Start the run · retry after a result | 출발 · 다시 하기 |
| Backspace | Reset the room layout | 처음 배치로 |
| Esc | Back to the hallway | 복도로 |
| F9 (hallway) | Reset saved stars | 별 기록 초기화 |

## Rules · 규칙

- **Cat:** sees far (5 m), naps in dark spots (open boxes) and rests on high spots. Furniture blocks its view.
- **Robot vacuum:** short sensor (2.5 m), cleans dust it detects, cannot climb steps without a ramp.
- **Win:** the robot reaches its charger first. **Lose:** the cat reaches the cake first.
- Predicted paths and arrival times update every time you place furniture, and the run follows that prediction exactly.

## Open the project · 프로젝트 열기

- Unity **6000.6.10f1** (Unity 6), URP
- Packages: AI Navigation, TextMeshPro, Input System
- Unity Hub → Add → Add project from disk → select this folder → open `Assets/Scenes/Hub`

## Credits

- Furniture and food models: [Kenney](https://kenney.nl) Furniture Kit & Food Kit (CC0)
- Korean font: Pretendard (SIL Open Font License)
