# 그림 분리·측정 도구

AGENTS.md "그림 분리·연결 기준"을 지키려고 쓰는 도구다. Windows PowerShell에서 System.Drawing으로 실행한다(C# 5 문법만, `=>` 멤버 금지).

```powershell
Add-Type -Path tools/art/Splitter.cs -ReferencedAssemblies System.Drawing
Add-Type -Path tools/art/Sheet.cs -ReferencedAssemblies System.Drawing
```

- `Splitter.Report(path, alphaMin, dilate, minArea)`: 투명 합본에서 붙은 덩어리(캐릭터) 수와 넓이를 센다. 마리 수와 다르면 alphaMin·dilate를 바꿔 다시 잰다.
- `Splitter.Split(path, outDir, prefix, alphaMin, dilate, minArea, rows, maxSide)`: 덩어리를 행 우선(왼쪽 위부터)으로 잘라, 합본마다 같은 캔버스·가로 가운데·발끝 아래 맞춤·여백 6px로 저장한다.
- `Sheet.Bands(path)`: 시트 전체의 가로줄 투영으로 내용 있는 띠(실제 줄 위치)를 찾는다. 줄 간격이 칸 높이와 다른지 확인한다.
- `Sheet.Columns(path, y0, y1)`: 한 줄 안의 실제 칸 가로 위치를 찾는다.
- `Repack.Run(src, dst, bottoms, cols, cellW, cellH, above, below, baseY, shiftX, frames)`: 줄마다 실제 바닥선(bottoms)을 기준으로 잘라 정확한 칸에 바닥 y=baseY, 가로 shiftX로 다시 놓는다.

장면별 위아래 범위 측정은 AGENTS.md 기준 5의 숫자 비교에 쓴다(원본 시트와 ±2px).
