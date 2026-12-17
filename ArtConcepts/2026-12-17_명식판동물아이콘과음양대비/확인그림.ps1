$ErrorActionPreference='Stop'
$work=Join-Path (Get-Location) 'ArtConcepts/2026-12-17_명식판동물아이콘과음양대비'
$art=Join-Path (Get-Location) 'CheonmyeongrokUnity/Assets/Resources/Art/ui/myeongsik'
Add-Type -Path (Join-Path $work '그림정리.cs') -ReferencedAssemblies System.Drawing
$animals=Get-Content -Encoding UTF8 (Join-Path $work '생성목록.json') -Raw | ConvertFrom-Json
$layout=Get-Content -Encoding UTF8 (Join-Path $work '이전게임용/layout.json') -Raw | ConvertFrom-Json
$map=[ordered]@{}
foreach($a in $animals){$map[$a.id]=$a.file}
$layout.version=2
$layout | Add-Member animals $map
$layout | Add-Member animalImage ([ordered]@{w=412;h=412;direction='left';contentMaxSide=400;padding=6;sizing='알파 가중 실제 면적 통일, 동물 간 면적 차이 1% 미만';baseline=405;drawMode='종횡비 유지, 가로 가운데·발끝 아래 맞춤';slot='pillars[].animal'})
$layout | Add-Member polarityStyle ([ordered]@{yang='밝은 오행색';yin='깊고 어두운 오행색';yangText='#382515';yinText='#fff2d6';note='양 칸의 글자는 어둡게, 음 칸은 밝게 표시. 알약 글자에도 같은 기준 적용.'})
[IO.File]::WriteAllText((Join-Path $art 'layout.json'),($layout | ConvertTo-Json -Depth 15),[Text.UTF8Encoding]::new($false))
$font=[Drawing.Font]::new('Malgun Gothic',18,[Drawing.FontStyle]::Bold)
$small=[Drawing.Font]::new('Malgun Gothic',12)
$large=[Drawing.Font]::new('Malgun Gothic',54,[Drawing.FontStyle]::Bold)
$dark=[Drawing.SolidBrush]::new([Drawing.Color]::FromArgb(56,37,21))
$light=[Drawing.SolidBrush]::new([Drawing.Color]::FromArgb(255,242,214))
function Save-Picture($b,$g,$name){$g.Dispose();$b.Save((Join-Path $work $name),[Drawing.Imaging.ImageFormat]::Png);$b.Dispose()}
function Draw-Asset($g,$file,$x,$y,$w,$h){$im=[Drawing.Bitmap]::FromFile((Join-Path $art $file));$g.DrawImage($im,[Drawing.Rectangle]::new($x,$y,$w,$h));$im.Dispose()}
function Fit-Asset($g,$file,$x,$y,$w,$h){$im=[Drawing.Bitmap]::FromFile((Join-Path $art $file));$s=[Math]::Min($w/$im.Width,$h/$im.Height);$dw=[int]($im.Width*$s);$dh=[int]($im.Height*$s);$g.DrawImage($im,[Drawing.Rectangle]::new(($x+[int](($w-$dw)/2)),($y+$h-$dh),$dw,$dh));$im.Dispose()}
function Board-Part($g,$file,$rect){Draw-Asset $g $file ($rect[0]+37) ($rect[1]+7) $rect[2] $rect[3]}

# 밝고 어두운 배경 위에서 12마리의 알파·발끝·방향을 함께 확인한다.
$b=[Drawing.Bitmap]::new(1200,900);$g=[Drawing.Graphics]::FromImage($b);$g.Clear([Drawing.Color]::FromArgb(248,240,222))
for($i=0;$i -lt 12;$i++){
    $x=($i%4)*300;$y=[int][Math]::Floor($i/4)*300
    if($i%2 -eq 1){$brush=[Drawing.SolidBrush]::new([Drawing.Color]::FromArgb(48,58,68));$g.FillRectangle($brush,$x,$y,300,300);$brush.Dispose()}
    Fit-Asset $g $animals[$i].file ($x+30) ($y+10) 240 240
    $g.DrawString($animals[$i].name,$font,$(if($i%2 -eq 1){$light}else{$dark}),$x+115,$y+263)
}
Save-Picture $b $g '확인-동물12종-전체아이콘.png'

# 이전과 변경본을 같은 크기로 비교한다.
$elements=@('wood','fire','earth','metal','water');$names=@('목','화','토','금','수')
$b=[Drawing.Bitmap]::new(1600,820);$g=[Drawing.Graphics]::FromImage($b);$g.Clear([Drawing.Color]::FromArgb(247,240,226))
for($col=0;$col -lt 5;$col++){$g.DrawString($names[$col],$font,$dark,(235+$col*290),10)}
for($row=0;$row -lt 4;$row++){
    $polarity=if($row%2 -eq 0){'yang'}else{'yin'};$y=55+$row*185
    $g.DrawString(@('이전 양','이전 음','변경 양','변경 음')[$row],$font,$dark,8,($y+55))
    for($col=0;$col -lt 5;$col++){
        $file="tile-$($elements[$col])-$polarity.png";$dir=if($row -lt 2){Join-Path $work '이전게임용'}else{$art}
        $im=[Drawing.Bitmap]::FromFile((Join-Path $dir $file));$g.DrawImageUnscaled($im,(140+$col*290),$y);$im.Dispose()
    }
}
Save-Picture $b $g '비교-오행10칸-음양변경전후.png'
$b=[Drawing.Bitmap]::FromFile((Join-Path $work '비교-오행10칸-음양변경전후.png'))
for($y=0;$y -lt $b.Height;$y++){for($x=0;$x -lt $b.Width;$x++){$c=$b.GetPixel($x,$y);$v=[int]($c.R*.2126+$c.G*.7152+$c.B*.0722);$b.SetPixel($x,$y,[Drawing.Color]::FromArgb($c.A,$v,$v,$v))}}
$b.Save((Join-Path $work '비교-오행10칸-흑백밝기.png'),[Drawing.Imaging.ImageFormat]::Png);$b.Dispose()

# 모든 동물을 실제 칸 크기에 넣어 축소 가독성을 확인한다. 글자는 미리보기에만 들어간다.
$elem=@('water','earth','wood','wood','earth','fire','fire','earth','metal','metal','earth','water')
$branches=@('子','丑','寅','卯','辰','巳','午','未','申','酉','戌','亥')
$b=[Drawing.Bitmap]::new(1200,570);$g=[Drawing.Graphics]::FromImage($b);$g.Clear([Drawing.Color]::FromArgb(237,225,202))
for($i=0;$i -lt 12;$i++){
    $x=10+($i%4)*300;$y=10+[int][Math]::Floor($i/4)*190;$polarity=if($i%2 -eq 0){'yang'}else{'yin'};$textBrush=if($i%2 -eq 0){$dark}else{$light}
    Draw-Asset $g "tile-$($elem[$i])-$polarity.png" $x $y 281 151
    Fit-Asset $g $animals[$i].file ($x+160) ($y+51) 103 87
    $g.DrawString($branches[$i],$large,$textBrush,($x+35),($y+1));$g.DrawString($animals[$i].name,$font,$textBrush,($x+42),($y+103))
    $g.DrawString($(if($polarity -eq 'yang'){'양'}else{'음'}),$small,$dark,($x+125),($y+156))
}
Save-Picture $b $g '미리보기-동물12종-명식칸실제크기.png'

# 기존 위치표 그대로 재조립한다.
$b=[Drawing.Bitmap]::new(1920,819);$g=[Drawing.Graphics]::FromImage($b)
Draw-Asset $g 'board.png' 37 7 1584 801
for($i=0;$i -lt 4;$i++){
    $p=$layout.pillars[$i]
    Board-Part $g 'pillar-label.png' $p.label;Board-Part $g "pill-$($p.polarity).png" $p.pill
    Board-Part $g "tile-$($layout.preview.top[$i]).png" $p.top;Board-Part $g "tile-$($layout.preview.bottom[$i]).png" $p.bottom
    Board-Part $g 'button-wood.png' $p.button
    if($i -in @(0,3)){Board-Part $g 'badge-resonance.png' $p.resonance;Board-Part $g 'badge-tier.png' $p.tier;foreach($r in @($p.top,$p.bottom)){Board-Part $g 'tile-glow.png' @(($r[0]-2),($r[1]-2),285,155)}}
}
Board-Part $g 'label-myeongsik.png' $layout.right.label
foreach($key in @('all','stems','branches')){Board-Part $g 'button-wood-square.png' $layout.right.$key}
Board-Part $g 'tag-free.png' $layout.summon.free;Board-Part $g 'summon.png' $layout.summon.button
$g.Dispose();$b.Save((Join-Path $work '확인-명식판-음양대비재조립.png'),[Drawing.Imaging.ImageFormat]::Png)
$g=[Drawing.Graphics]::FromImage($b)
for($i=0;$i -lt 4;$i++){
    $p=$layout.pillars[$i];$r=$p.animal
    Fit-Asset $g @('animal-dragon.png','animal-rooster.png','animal-pig.png','animal-dragon.png')[$i] ($r[0]+37) ($r[1]+7) $r[2] $r[3]
    $g.DrawString(@('연주','월주','일주','시주')[$i],$font,$dark,($p.label[0]+95),($p.label[1]+18))
    $g.DrawString($(if($p.polarity -eq 'yang'){'양'}else{'음'}),$font,$(if($p.polarity -eq 'yang'){$dark}else{$light}),($p.pill[0]+95),($p.pill[1]+15))
}
Save-Picture $b $g '미리보기-명식판-동물과음양적용.png'

$report=@()
foreach($f in @(Get-ChildItem $art -Filter 'tile-*.png' | Where-Object Name -NE 'tile-glow.png')+@(Get-ChildItem $art -Filter 'pill-*.png')){$report+=[AnimalUiAssets]::Compare((Join-Path $work "이전게임용/$($f.Name)"),$f.FullName)}
foreach($element in $elements){
    $oldYang=[AnimalUiAssets]::Luminance((Join-Path $work "이전게임용/tile-$element-yang.png"));$oldYin=[AnimalUiAssets]::Luminance((Join-Path $work "이전게임용/tile-$element-yin.png"))
    $yang=[AnimalUiAssets]::Luminance((Join-Path $art "tile-$element-yang.png"));$yin=[AnimalUiAssets]::Luminance((Join-Path $art "tile-$element-yin.png"))
    $contrast=($yang+.05)/($yin+.05);if($contrast -lt 4){throw "명도 대비 부족: $element $contrast"}
    $report+="$element 중앙 색면 대비: 이전 $([Math]::Round(($oldYang+.05)/($oldYin+.05),2)):1 → 변경 $([Math]::Round($contrast,2)):1"
}
$report | Set-Content -Encoding UTF8 (Join-Path $work '검사-음양명도와외곽.txt')
$report
$font.Dispose();$small.Dispose();$large.Dispose();$dark.Dispose();$light.Dispose()
