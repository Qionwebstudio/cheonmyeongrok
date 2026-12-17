$workPath = Join-Path (Get-Location) 'ArtConcepts/2026-12-17_명식판분리'
$ErrorActionPreference = 'Stop'
Add-Type -Path (Join-Path $workPath '분리도구.cs') -ReferencedAssemblies System.Drawing
$repo = Split-Path (Split-Path $workPath)
$art = Join-Path $repo 'CheonmyeongrokUnity/Assets/Resources/Art/ui/myeongsik'
function Rect($x,$y,$w,$h) { return @(($x-37),($y-7),$w,$h) }
$layout = [ordered]@{
    version=1
    coordinateSystem='왼쪽 위 원점, 오른쪽 +x, 아래 +y, 픽셀 단위'
    source=[ordered]@{ file='시안-명식판조립-요소간격정리.png'; w=1920; h=819; boardOrigin=@(37,7) }
    board=[ordered]@{ w=1584; h=801; file='board.png' }
    pillars=@()
    right=[ordered]@{ label=(Rect 1326 125 135 61); all=(Rect 1351 209 109 74); stems=(Rect 1351 309 109 74); branches=(Rect 1351 459 109 74) }
    summon=[ordered]@{ free=(Rect 1624 189 273 93); button=(Rect 1605 291 292 292) }
    glowPad=2
    files=[ordered]@{ label='pillar-label.png'; pillYang='pill-yang.png'; pillYin='pill-yin.png'; resonance='badge-resonance.png'; tier='badge-tier.png'; button='button-wood.png'; rightLabel='label-myeongsik.png'; rightButton='button-wood-square.png'; free='tag-free.png'; summon='summon.png'; summonOff='summon-off.png'; glow='tile-glow.png' }
    notes=@('천간·지지 공용 칸 281×151. 원본 칸의 미세한 크기 차이는 공용 PNG로 정규화.', '오행 글자는 별도 바탕 없이 칸 위에 직접 표시하므로 element-badge.png 생략.', '공명·등급 배지 자리는 네 기둥 모두 제공. 표시 여부는 게임 상태에 따름.', '아이콘은 128×128 원본. iconSlots는 실제 표시 사각형이며 여기만 크기를 줄여 그림.', '공명 테두리는 칸 사각형을 상하좌우 2px씩 늘린 자리에 그림.')
    preview=[ordered]@{ top=@('earth-yang','earth-yin','fire-yin','earth-yang'); bottom=@('earth-yang','metal-yin','water-yin','earth-yang'); resonance=@(0,3); tier=@(0,3) }
    iconSlots=[ordered]@{ reroll=(Rect 1375 214 62 62); swapTop=(Rect 1374 314 64 64); swapBottom=(Rect 1374 464 64 64); star=(Rect 1711 342 84 84); freeReroll=(Rect 1664 210 48 48) }
}
$tiles=@(224,505,783,1060);$labels=@(264,541,818,1097);$pills=@(286,563,840,1119);$buttons=@(286,563,840,1117);$resonance=@(292,570,847,1128);$tiers=@(282,559,836,1115)
for($i=0;$i -lt 4;$i++) {
    $mid=$tiles[$i]+140
    $layout.pillars += [ordered]@{
        label=(Rect $labels[$i] 94 212 69)
        pill=(Rect $pills[$i] 167 $(if($i -in @(1,2)){167}else{166}) 55)
        polarity=$(if($i -in @(1,2)){'yin'}else{'yang'})
        top=(Rect $tiles[$i] 233 281 151)
        bottom=(Rect $tiles[$i] 449 281 151)
        resonance=(Rect $resonance[$i] 394 152 46)
        tier=(Rect $tiers[$i] 611 175 49)
        button=(Rect $buttons[$i] 673 170 63)
        stemText=(Rect ($tiles[$i]+36) 250 120 82)
        stemNameText=(Rect ($tiles[$i]+46) 333 110 36)
        branchText=(Rect ($tiles[$i]+31) 465 121 78)
        nameText=(Rect ($tiles[$i]+38) 545 114 39)
        animal=(Rect ($tiles[$i]+160) 500 103 87)
        elementTopText=(Rect ($tiles[$i]+225) 250 35 36)
        elementBottomText=(Rect ($tiles[$i]+225) 465 35 36)
        columnIcon=(Rect ($buttons[$i]+40) 678 80 50)
        taegeukIcon=(Rect $(if($i -in @(1,2)){$pills[$i]+41}else{$pills[$i]+86}) 172 44 44)
    }
}
[IO.File]::WriteAllText((Join-Path $art 'layout.json'),($layout | ConvertTo-Json -Depth 12),[Text.UTF8Encoding]::new($false))
$files=[System.Collections.Generic.List[string]]::new();$coords=[System.Collections.Generic.List[int]]::new()
function Part($name,$rect) {
    $file=Join-Path $art $name
    $b=[System.Drawing.Bitmap]::FromFile($file)
    if($b.Width -ne $rect[2] -or $b.Height -ne $rect[3]){throw "PNG와 위치표 크기 불일치: $name"}
    $b.Dispose();$files.Add($file);$coords.Add($rect[0]+37);$coords.Add($rect[1]+7)
}
Part 'board.png' @(0,0,1584,801)
for($i=0;$i -lt 4;$i++) {
    $p=$layout.pillars[$i]
    Part 'pillar-label.png' $p.label
    Part "pill-$($p.polarity).png" $p.pill
    Part "tile-$($layout.preview.top[$i]).png" $p.top
    Part "tile-$($layout.preview.bottom[$i]).png" $p.bottom
    Part 'button-wood.png' $p.button
    if($i -in $layout.preview.resonance){
        Part 'badge-resonance.png' $p.resonance
        foreach($tile in @($p.top,$p.bottom)){Part 'tile-glow.png' @(($tile[0]-2),($tile[1]-2),285,155)}
    }
    if($i -in $layout.preview.tier){Part 'badge-tier.png' $p.tier}
}
Part 'label-myeongsik.png' $layout.right.label
foreach($k in @('all','stems','branches')){Part 'button-wood-square.png' $layout.right[$k]}
Part 'tag-free.png' $layout.summon.free
Part 'summon.png' $layout.summon.button
$empty=[System.Drawing.Bitmap]::new(1920,819)
$emptyPath=Join-Path $workPath '중간-조립용-투명캔버스.png'
$empty.Save($emptyPath,[System.Drawing.Imaging.ImageFormat]::Png);$empty.Dispose()
$assembled=Join-Path $workPath '확인-명식판-조각재조립.png'
[MyeongsikParts]::Compose($assembled,$emptyPath,$files.ToArray(),$coords.ToArray())
[MyeongsikParts]::Overlay((Join-Path $workPath '확인-명식판-원본겹침.png'),$assembled,(Join-Path $workPath '원본-명식판-요소간격정리.png'))
# 전체 조각을 체크무늬 배경에 펼쳐 투명도와 글자 잔여물을 확인한다.
$assets=Get-ChildItem $art -Filter '*.png' | Sort-Object Name
$sheet=[System.Drawing.Bitmap]::new(1200,([int][Math]::Ceiling($assets.Count/4)*220))
$g=[System.Drawing.Graphics]::FromImage($sheet)
$white=[System.Drawing.SolidBrush]::new([System.Drawing.Color]::FromArgb(235,235,235));$gray=[System.Drawing.SolidBrush]::new([System.Drawing.Color]::FromArgb(205,205,205))
for($y=0;$y -lt $sheet.Height;$y+=16){for($x=0;$x -lt $sheet.Width;$x+=16){$g.FillRectangle($(if((($x/16)+($y/16))%2 -eq 0){$white}else{$gray}),$x,$y,16,16)}}
$font=[System.Drawing.Font]::new('Arial',11)
$report=@()
for($i=0;$i -lt $assets.Count;$i++){
    $b=[System.Drawing.Bitmap]::FromFile($assets[$i].FullName);$x=($i%4)*300;$y=[int][Math]::Floor($i/4)*220
    $scale=[Math]::Min(280.0/$b.Width,180.0/$b.Height);$w=[int]($b.Width*$scale);$h=[int]($b.Height*$scale)
    $g.DrawImage($b,[System.Drawing.Rectangle]::new(($x+[int]((300-$w)/2)),($y+[int]((185-$h)/2)),$w,$h))
    $g.DrawString($assets[$i].Name,$font,[System.Drawing.Brushes]::Black,$x+10,$y+190)
    if($b.PixelFormat -ne [System.Drawing.Imaging.PixelFormat]::Format32bppArgb){throw "RGBA 아님: $($assets[$i].Name)"}
    $report+="$($assets[$i].Name): $($b.Width)×$($b.Height), RGBA"
    $b.Dispose()
}
$sheet.Save((Join-Path $workPath '확인-명식판-전체조각.png'),[System.Drawing.Imaging.ImageFormat]::Png)
$g.Dispose();$sheet.Dispose();$font.Dispose();$white.Dispose();$gray.Dispose()
$report | Set-Content -Encoding UTF8 (Join-Path $workPath '검사-파일크기와투명형식.txt')
Write-Output "$($assets.Count)개 PNG: RGBA, 조립에 쓴 PNG와 위치표 크기 일치"

# 원본의 어두운 외곽선 범위와 조각의 알파 범위를 같은 좌표계에서 비교한다.
$geometry=[System.Collections.Generic.List[object]]::new()
$original=Join-Path $workPath '원본-명식판-요소간격정리.png'
function CompareBounds($name,$rect,$threshold,$location) {
    $x=$rect[0]+37;$y=$rect[1]+7
    $a=[MyeongsikParts]::Bounds($original,$x,$y,$rect[2],$rect[3],$threshold)
    $b=[MyeongsikParts]::Bounds((Join-Path $art "$name.png"),0,0,$rect[2],$rect[3],0)
    $actual=@(($b[0]+$x),($b[1]+$y),($b[2]+$x),($b[3]+$y))
    $delta=@();for($k=0;$k -lt 4;$k++){$delta += $actual[$k]-$a[$k]}
    $max=($delta | ForEach-Object {[Math]::Abs($_)} | Measure-Object -Maximum).Maximum
    $geometry.Add([ordered]@{ location=$location; file="$name.png"; sourceBounds=$a; actualBounds=$actual; deltaLTRB=$delta; maxPixels=$max; threshold=$threshold })
    if($max -gt 3){throw "외곽 범위 오차 초과: $location $name $delta"}
}
for($i=0;$i -lt 4;$i++){
    $p=$layout.pillars[$i]
    CompareBounds 'pillar-label' $p.label 350 "기둥 $i 이름"
    CompareBounds "pill-$($p.polarity)" $p.pill 320 "기둥 $i 음양"
    CompareBounds 'button-wood' $p.button 330 "기둥 $i 버튼"
    CompareBounds "tile-$($layout.preview.top[$i])" $p.top 350 "기둥 $i 천간"
    CompareBounds "tile-$($layout.preview.bottom[$i])" $p.bottom 350 "기둥 $i 지지"
    if($i -in @(0,3)){
        CompareBounds 'badge-resonance' $p.resonance 350 "기둥 $i 공명"
        CompareBounds 'badge-tier' $p.tier 500 "기둥 $i 등급"
        foreach($key in @('top','bottom')){
            $r=$p[$key];CompareBounds 'tile-glow' @(($r[0]-2),($r[1]-2),285,155) 350 "기둥 $i $key 공명 테두리"
        }
    }
}
CompareBounds 'label-myeongsik' $layout.right.label 350 '명식 이름'
foreach($key in @('all','stems','branches')){CompareBounds 'button-wood-square' $layout.right[$key] 330 "오른쪽 $key"}
CompareBounds 'tag-free' $layout.summon.free 0 '무료 횟수'
CompareBounds 'summon' $layout.summon.button 0 '소환'
[ordered]@{
    method='원본의 해당 사각형 안 RGB 합 임계값으로 어두운 외곽선을 검출. 밝은 녹색 등급 테두리는 임계값 500. 분리 PNG의 알파 >16 범위와 좌·상·우·하를 비교. 글자 삭제·색 변경으로 내부 픽셀은 비교 대상 아님. 곡선 전체의 픽셀별 동일성을 뜻하지 않음.'
    coordinateSystem='원본 1920×819 좌표, 우·하 끝 포함'
    tolerancePixels=3
    measurements=$geometry.ToArray()
} | ConvertTo-Json -Depth 10 | Set-Content -Encoding UTF8 (Join-Path $workPath '검사-원본대비-외곽좌표.json')
Write-Output "$($geometry.Count)개 배치의 좌·상·우·하 외곽 범위 차이: 모두 3px 이내"
