$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing

$root = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
$art = Join-Path $root 'CheonmyeongrokUnity/Assets/Resources/Art'
$ui = Join-Path $art 'ui/myeongsik'
$layout = Get-Content (Join-Path $ui 'layout.json') -Raw -Encoding utf8 | ConvertFrom-Json
$generated = Join-Path $PSScriptRoot '바탕원본'
$width = 1422; $height = 800
$boardX = ($width - 500) / 2; $boardY = $height - 8 - 500 * 508 / 1130
$sx = 500 / 1584; $sy = (500 * 508 / 1130) / 801

function C($hex) { [Drawing.ColorTranslator]::FromHtml($hex) }
function RectF($x,$y,$w,$h) { New-Object Drawing.RectangleF([float]$x,[float]$y,[float]$w,[float]$h) }
function Slot($a) { RectF ($boardX+$a[0]*$sx) ($boardY+$a[1]*$sy) ($a[2]*$sx) ($a[3]*$sy) }
function Img($g,$path,$rect) {
    $im=[Drawing.Image]::FromFile($path)
    try { $g.DrawImage($im,$rect) } finally { $im.Dispose() }
}
function RoundPath($rect,$rad) {
    $p=New-Object Drawing.Drawing2D.GraphicsPath
    $d=[float]($rad*2)
    $p.AddArc($rect.X,$rect.Y,$d,$d,180,90)
    $p.AddArc($rect.Right-$d,$rect.Y,$d,$d,270,90)
    $p.AddArc($rect.Right-$d,$rect.Bottom-$d,$d,$d,0,90)
    $p.AddArc($rect.X,$rect.Bottom-$d,$d,$d,90,90)
    $p.CloseFigure(); return $p
}
function RoundFill($g,$rect,$rad,$fill,$edge,$thick) {
    $p=RoundPath $rect $rad
    $b=New-Object Drawing.SolidBrush($fill); $g.FillPath($b,$p); $b.Dispose()
    if ($thick -gt 0) { $pen=New-Object Drawing.Pen($edge,[float]$thick); $g.DrawPath($pen,$p); $pen.Dispose() }
    $p.Dispose()
}
function Txt($g,$s,$rect,$size,$fill,$edge,$bold=$true) {
    $style=if($bold){[Drawing.FontStyle]::Bold}else{[Drawing.FontStyle]::Regular}
    $f=New-Object Drawing.Font('Malgun Gothic',[float]$size,$style,[Drawing.GraphicsUnit]::Pixel)
    $fmt=New-Object Drawing.StringFormat
    $fmt.Alignment=[Drawing.StringAlignment]::Center; $fmt.LineAlignment=[Drawing.StringAlignment]::Center
    if ($edge) {
        $br=New-Object Drawing.SolidBrush($edge)
        foreach($o in @(@(-1,0),@(1,0),@(0,-1),@(0,1))) { $q=RectF ($rect.X+$o[0]) ($rect.Y+$o[1]) $rect.Width $rect.Height; $g.DrawString($s,$f,$br,$q,$fmt) }
        $br.Dispose()
    }
    $br=New-Object Drawing.SolidBrush($fill); $g.DrawString($s,$f,$br,$rect,$fmt)
    $br.Dispose();$fmt.Dispose();$f.Dispose()
}
function Fit($g,$path,$rect) {
    $im=[Drawing.Image]::FromFile($path)
    try { $s=[Math]::Min($rect.Width/$im.Width,$rect.Height/$im.Height); $w=$im.Width*$s;$h=$im.Height*$s; $r=RectF ($rect.X+($rect.Width-$w)/2) ($rect.Bottom-$h) $w $h; $g.DrawImage($im,$r) } finally {$im.Dispose()}
}

$specs=@(
    @{id='01-한지'; bg='exec-dc16a143-5a44-408c-be35-2a3a2f9a940b.png'; panel='#F5E8CB'; edge='#765135'; text='#2B261F'; outline='#FFF5E0'; hues=@('#488D54','#C94B3E','#B17842','#DFB943','#426EB6')},
    @{id='02-옻칠'; bg='exec-720c8511-e350-4331-a1b7-aaee5c467616.png'; panel='#3C2728'; edge='#D4A761'; text='#FFF3DB'; outline='#211719'; hues=@('#3BA765','#E14D43','#A87543','#E7B935','#347DC4')},
    @{id='03-청자'; bg='exec-d40c49e9-4aff-4110-ac75-ab0c4e9d0159.png'; panel='#DDECE3'; edge='#7A9C89'; text='#162D2A'; outline='#F5FFF7'; hues=@('#378F69','#CC5D52','#AB7848','#C7A437','#447DB8')},
    @{id='04-성좌'; bg='exec-797d9b63-8d44-408f-a3f5-8eeb4b32a026.png'; panel='#182943'; edge='#9BC7DC'; text='#F3F8F6'; outline='#15233B'; hues=@('#3AAF73','#E3535E','#B98755','#E6C65A','#478DDE')},
    @{id='05-석판'; bg='exec-6f87dc8b-011f-4164-99c4-395e5e70442c.png'; panel='#424B50'; edge='#D1B58A'; text='#FFF7E7'; outline='#283138'; hues=@('#36A765','#DB5143','#AC7850','#E5C242','#3B83CF')},
    @{id='06-비단'; bg='exec-7f2432e9-664a-49fe-8f74-95848a2cc40b.png'; panel='#452B46'; edge='#DAB37D'; text='#FFF1D9'; outline='#2A172B'; hues=@('#47AB68','#E15E55','#BA7C55','#E9BD4C','#4B86C5')}
)

$stems=@('甲','丁','戊','癸'); $stemNames=@('갑','정','무','계')
$branches=@('寅','巳','申','亥'); $branchNames=@('인','사','신','해')
$animals=@('tiger','snake','monkey','pig')
$elements=@(0,0,1,1,2,3,4,4)
$marks=@('木','木','火','火','土','金','水','水')

foreach($sp in $specs) {
    $bmp=New-Object Drawing.Bitmap(($width*2),($height*2))
    $g=[Drawing.Graphics]::FromImage($bmp)
    $g.ScaleTransform(2,2);$g.SmoothingMode='AntiAlias';$g.InterpolationMode='HighQualityBicubic';$g.TextRenderingHint='AntiAliasGridFit'
    Img $g (Join-Path $art 'backgrounds/field-wood.png') (RectF 0 0 $width $height)
    RoundFill $g (RectF 10 9 1402 67) 16 (C '#3B2B25') (C '#B89262') 2
    Txt $g '8자 디펜스' (RectF 22 15 162 52) 24 (C '#FFF1CB') $null
    foreach($item in @(@('12  라운드',200,145),@('금전  350',365,150),@('정수  ◆ 8',536,150),@('성문  ♥ 10',1050,170),@('업적  3',1235,145))) {
        RoundFill $g (RectF $item[1] 19 $item[2] 46) 12 (C '#60432E') (C '#C59A5D') 1.5
        Txt $g $item[0] (RectF $item[1] 19 $item[2] 46) 20 (C '#FFF5DE') $null
    }
    # 전장 소환수·적은 모든 시안에 동일하게 둔다.
    foreach($item in @(@('cubs/rat.png',260,320,100),@('adults/dragon.png',460,270,155),@('cubs/rooster.png',660,350,96),@('enemies/boar.png',1030,290,148),@('enemies/dog-03.png',1200,370,110))) {
        $p=Join-Path $art $item[0]; if(Test-Path $p){Fit $g $p (RectF $item[1] $item[2] $item[3] $item[3])}
    }
    # 명식판은 실제 게임과 같은 500×225 좌표다.
    $boardRect=RectF $boardX $boardY 500 (500*508/1130)
    $boardPath=RoundPath $boardRect 12
    $g.SetClip($boardPath)
    Img $g (Join-Path $generated $sp.bg) $boardRect
    $g.ResetClip();$boardPath.Dispose()
    for($i=0;$i -lt 4;$i++) {
        $p=$layout.pillars[$i]
        $pill=Slot $p.pill; $pw=$pill.Width*.85; $pill=RectF ($pill.X+($pill.Width-$pw)/2) ($boardY+92*$sy) $pw $pill.Height
        $yang=($i -eq 0 -or $i -eq 2)
        Img $g (Join-Path $ui $(if($yang){'pill-yang.png'}else{'pill-yin.png'})) $pill
        $pillFill=if($yang){C '#68502C'}else{C '#222E3E'}
        RoundFill $g (RectF ($pill.X+2) ($pill.Y+1.5) ($pill.Width-4) ($pill.Height-3)) ($pill.Height/2) $pillFill (C '#BCA477') 1
        Txt $g $(if($yang){'양'}else{'음'}) (RectF ($pill.X+$(if($yang){3}else{$pill.Width*.51})) $pill.Y ($pill.Width*.45) $pill.Height) 13 (C '#FFF2D6') (C '#30261D')
        $tae=RectF ($pill.X+$(if($yang){$pill.Width*.63}else{$pill.Width*.14})) ($pill.Y+$pill.Height*.1) ($pill.Height*.8) ($pill.Height*.8)
        Img $g (Join-Path $ui 'icon-taegeuk.png') $tae
        $top=Slot $p.top; $start=$boardY+(92+55+11)*$sy
        $total=(735-63-6-158-10)*$sy; $th=[Math]::Round($total*145/300)
        $tr=RectF ($top.X+12*$sx) $start ($top.Width-24*$sx) $th
        $br=RectF $tr.X ($tr.Bottom+10*$sy) $tr.Width ($total-$th)
        foreach($row in 0,1) {
            $r=if($row -eq 0){$tr}else{$br}; $el=$elements[$i*2+$row]
            $base=C $sp.hues[$el]
            $factor=if($yang){1.13}else{.72}
            $cr=[Math]::Min(255,[int]($base.R*$factor));$cg=[Math]::Min(255,[int]($base.G*$factor));$cb=[Math]::Min(255,[int]($base.B*$factor))
            $card=[Drawing.Color]::FromArgb($cr,$cg,$cb)
            RoundFill $g $r 7 $card (C $sp.edge) 2
            $inner=RectF ($r.X+3) ($r.Y+3) ($r.Width-6) ($r.Height-6)
            $pen=New-Object Drawing.Pen((C $sp.panel),.8);$path=RoundPath $inner 5;$g.DrawPath($pen,$path);$path.Dispose();$pen.Dispose()
            Txt $g $marks[$i*2+$row] (RectF ($r.Right-22) ($r.Y+4) 18 15) 10 (C '#FFF2D6') (C '#2A2220')
            if($row -eq 0) {
                Txt $g $stems[$i] (RectF $r.X ($r.Y+7) $r.Width ($r.Height*.60)) 33 (C '#FFF2D6') (C '#2A2220')
                Txt $g $stemNames[$i] (RectF $r.X ($r.Y+$r.Height*.68) $r.Width ($r.Height*.23)) 14 (C '#FFF2D6') (C '#2A2220')
            } else {
                Txt $g $branches[$i] (RectF ($r.X+6) ($r.Y+6) ($r.Width*.54) ($r.Height*.63)) 33 (C '#FFF2D6') (C '#2A2220')
                Txt $g $branchNames[$i] (RectF ($r.X+6) ($r.Y+$r.Height*.66) ($r.Width*.54) ($r.Height*.25)) 14 (C '#FFF2D6') (C '#2A2220')
                $left=$r.Width*.54; $slot=RectF ($r.X+$left+2) ($r.Y+$r.Height*.26) ($r.Width-$left-7) ($r.Height*.64)
                Fit $g (Join-Path $ui ('animal-'+$animals[$i]+'.png')) $slot
            }
        }
        if($i -ne 2) {
            $tag=Slot $p.resonance;$tag=RectF ($br.X+($br.Width-$tag.Width)/2) ($tr.Bottom+($br.Y-$tr.Bottom-$tag.Height)/2) $tag.Width $tag.Height
            Img $g (Join-Path $ui 'badge-resonance.png') $tag
            Txt $g '공명' $tag 10 (C '#FFF0D0') (C '#281B19')
        }
        $button=Slot $p.button;$button=RectF ($br.X+($br.Width-$button.Width)/2) ($br.Bottom+6*$sy) $button.Width $button.Height
        Img $g (Join-Path $ui 'button-wood.png') $button
        Fit $g (Join-Path $ui 'icon-column.png') (RectF ($button.X+$button.Width*.25) ($button.Y+1) ($button.Width*.5) ($button.Height-2))
    }
    # 우측 버튼: 현재 코드처럼 전체는 음양 행, 천간·지지는 각 행의 세로 중앙.
    $all=Slot $layout.right.all; $all=RectF $all.X ($boardY+92*$sy) $all.Width $all.Height
    $first=$layout.pillars[0]; $top=Slot $first.top; $firstTopY=$boardY+158*$sy; $firstTopH=$th
    $botY=$firstTopY+$th+10*$sy; $botH=$total-$th
    $buttonSlots=@($all,(RectF $all.X ($firstTopY+($firstTopH-$all.Height)/2) $all.Width $all.Height),(RectF $all.X ($botY+($botH-$all.Height)/2) $all.Width $all.Height))
    $icons=@('icon-reroll.png','icon-swap.png','icon-swap.png')
    for($k=0;$k -lt 3;$k++){Img $g (Join-Path $ui 'button-wood-square.png') $buttonSlots[$k]; Fit $g (Join-Path $ui $icons[$k]) (RectF ($buttonSlots[$k].X+7) ($buttonSlots[$k].Y+4) ($buttonSlots[$k].Width-14) ($buttonSlots[$k].Height-8))}
    $summon=Slot $layout.summon.button; $sz=[Math]::Min($summon.Width,$summon.Height);$summon=RectF ($summon.X+($summon.Width-$sz)/2) ($summon.Y+($summon.Height-$sz)/2) $sz $sz
    Img $g (Join-Path $ui 'summon.png') $summon
    Txt $g '소환' (RectF $summon.X ($summon.Y+$summon.Height*.3) $summon.Width ($summon.Height*.37)) 22 (C '#FFF0CA') (C '#3A2016')
    $out=Join-Path $PSScriptRoot ($sp.id+'-전장명식판.png')
    $bmp.Save($out,[Drawing.Imaging.ImageFormat]::Png)
    $g.Dispose();$bmp.Dispose()
    Write-Output $out
}

$sheet=New-Object Drawing.Bitmap 1800,1080
$sg=[Drawing.Graphics]::FromImage($sheet)
$sg.SmoothingMode='AntiAlias';$sg.TextRenderingHint='AntiAliasGridFit'
$sg.Clear((C '#211D22'))
$names=@('목','화','토','금','수')
Txt $sg '명식칸 오행·음양 색상 비교' (RectF 0 8 1800 62) 30 (C '#FFF2D6') $null
for($i=0;$i -lt 6;$i++) {
    $sp=$specs[$i];$y=90+$i*160
    Txt $sg $sp.id (RectF 12 $y 140 125) 25 (C '#FFF2D6') $null
    for($e=0;$e -lt 5;$e++) {
        for($v=0;$v -lt 2;$v++) {
            $x=160+($e*2+$v)*160
            $base=C $sp.hues[$e];$factor=if($v -eq 0){1.13}else{.72}
            $card=[Drawing.Color]::FromArgb([Math]::Min(255,[int]($base.R*$factor)),[Math]::Min(255,[int]($base.G*$factor)),[Math]::Min(255,[int]($base.B*$factor)))
            RoundFill $sg (RectF $x $y 145 125) 13 $card (C $sp.edge) 3
            Txt $sg ($names[$e]+$(if($v -eq 0){' 양'}else{' 음'})) (RectF $x ($y+9) 145 105) 32 (C '#FFF2D6') (C '#2A2220')
        }
    }
}
$sheet.Save((Join-Path $PSScriptRoot '비교-명식칸10색.png'),[Drawing.Imaging.ImageFormat]::Png)
$sg.Dispose();$sheet.Dispose()

$contact=New-Object Drawing.Bitmap 1422,1200
$cg=[Drawing.Graphics]::FromImage($contact)
for($i=0;$i -lt 6;$i++) {
    $im=[Drawing.Image]::FromFile((Join-Path $PSScriptRoot ($specs[$i].id+'-전장명식판.png')))
    $cg.DrawImage($im,($i%2)*711,[int][Math]::Floor($i/2)*400,711,400)
    $im.Dispose()
}
$contact.Save((Join-Path $PSScriptRoot '비교-6시안.png'),[Drawing.Imaging.ImageFormat]::Png)
$cg.Dispose();$contact.Dispose()
