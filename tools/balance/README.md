# 밸런스 시뮬레이터 (Sim.cs)

실제 `DefenseRun.cs` 규칙으로 판을 돌려 현상금 보스 처치율을 잰다(Unity 없이, Unity에 딸린 .NET 8로 실행).

- 플레이어: `avg` = 라운드당 최대 2번 소환(무료 리롤·음양 전환), 같은 종 합치기, 왕 만들기, 정수 업그레이드, 잡힐 때 현상금 도전.
  `weak` = 라운드당 1번 소환, 업그레이드 안 함(최소 컷 확인용). `nobounty` = 현상금 도전 안 함. `hunt` = 가장 가까운 업적 하나를 노려 그 동물을 아끼고 부적도 업적 동물에 씀. 결과 끝에 `ACH 이름 달성률 평균라운드 R20까지` 줄로 업적·명성 달성률을 찍는다(40라운드까지).
- 라운드마다 상태를 복사해 열린 보스 k에 따로 도전해 보고(그 라운드 적·정규 보스와 함께) 처치율을 낸다. 사냥 맵(적 오행 없음) 기준.
- 마지막 인자로 값을 덮어쓸 수 있다: `"hp=..;atk=..;rounds=.."`(쉼표로 6개).

## 빌드·실행 (Git Bash)
```
U="C:/Program Files/Unity/Hub/Editor/<버전>/Editor/Data/DotNetSdk"
REF=$(ls -d "$U"/packs/Microsoft.NETCore.App.Ref/*/ref/net8.0 | head -1)
CSC=$(ls -d "$U"/sdk/*/Roslyn/bincore/csc.dll | head -1)
{ echo "-nologo -out:Sim.dll -target:exe"; for f in "$REF"/*.dll; do echo "-r:\"$f\""; done
  echo '"<저장소>/CheonmyeongrokUnity/Assets/Scripts/DefenseRun.cs"'; echo Sim.cs; } > sim.rsp
"$U/dotnet.exe" "$CSC" @sim.rsp
printf '{"runtimeOptions":{"tfm":"net8.0","framework":{"name":"Microsoft.NETCore.App","version":"8.0.0"}}}' > Sim.runtimeconfig.json
"$U/dotnet.exe" Sim.dll "<저장소>/CheonmyeongrokUnity/Assets/Resources/DefenseData.json" 200 avg
```
빌드 결과물(Sim.dll 등)은 커밋하지 않는다.
