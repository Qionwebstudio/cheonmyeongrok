Add-Type -AssemblyName System.Drawing
$dir=(Resolve-Path 'ArtConcepts/2026-12-17_오행평지음양성체5종').Path
$animals='rat','tiger','dragon','horse','monkey','dog','ox','rabbit','snake','goat','rooster','pig'
$xs=145,350,555,190,400,610,145,350,555,190,400,610
$ys=345,345,345,465,465,465,650,650,650,785,785,785
$sprites=foreach($animal in $animals){
$b=[Drawing.Bitmap]::FromFile((Resolve-Path "CheonmyeongrokUnity/Assets/Resources/Art/adults/$animal.png").Path)
$b.RotateFlip([Drawing.RotateFlipType]::RotateNoneFlipX)
$b
}
$names='목','화','토','금','수'
for($row=0;$row -lt 5;$row++){
$number=$row+1
$bg=[Drawing.Image]::FromFile("$dir/배경-$number-$($names[$row]).png")
$canvas=New-Object Drawing.Bitmap 1600,900
$g=[Drawing.Graphics]::FromImage($canvas)
$g.InterpolationMode='HighQualityBicubic'
$g.SmoothingMode='AntiAlias'
$g.DrawImage($bg,0,0,1600,900)
$bg.Dispose()
$shadow=New-Object Drawing.SolidBrush ([Drawing.Color]::FromArgb(55,22,20,30))
for($i=0;$i -lt 12;$i++){
$cx=$xs[$i]
$cy=$ys[$i]
$g.FillEllipse($shadow,($cx-49),($cy-8),98,18)
$g.DrawImage($sprites[$i],($cx-115),($cy-219),230,230)
}
$g.Dispose()
$canvas.Save("$dir/시안-$number-$($names[$row])-평지와성체12마리.png",[Drawing.Imaging.ImageFormat]::Png)
$canvas.Save("$dir/미리보기-$number-$($names[$row]).jpg",[Drawing.Imaging.ImageFormat]::Jpeg)
$canvas.Dispose()
}
foreach($s in $sprites){$s.Dispose()}

