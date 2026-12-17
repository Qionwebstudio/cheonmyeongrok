$files=@((Resolve-Path 'ArtConcepts/2026-12-17_오행성체화풍비교/배경-1-좌진하게.png').Path,(Resolve-Path 'ArtConcepts/2026-12-17_오행성체화풍비교/배경-1-우부드럽게.png').Path,(Resolve-Path 'ArtConcepts/2026-12-17_오행성체화풍비교/배경-2-좌진하게.png').Path,(Resolve-Path 'ArtConcepts/2026-12-17_오행성체화풍비교/배경-2-우부드럽게.png').Path,(Resolve-Path 'ArtConcepts/2026-12-17_오행성체화풍비교/배경-3-좌진하게.png').Path,(Resolve-Path 'ArtConcepts/2026-12-17_오행성체화풍비교/배경-3-우부드럽게.png').Path,(Resolve-Path 'ArtConcepts/2026-12-17_오행성체화풍비교/배경-4-좌진하게.png').Path,(Resolve-Path 'ArtConcepts/2026-12-17_오행성체화풍비교/배경-4-우부드럽게.png').Path,(Resolve-Path 'ArtConcepts/2026-12-17_오행성체화풍비교/배경-5-좌진하게.png').Path,(Resolve-Path 'ArtConcepts/2026-12-17_오행성체화풍비교/배경-5-우부드럽게.png').Path)
Add-Type -AssemblyName System.Drawing
$dir=(Resolve-Path 'ArtConcepts/2026-12-17_오행성체화풍비교').Path
$canvas=New-Object Drawing.Bitmap 3248,4696
$g=[Drawing.Graphics]::FromImage($canvas)
$g.Clear([Drawing.Color]::FromArgb(29,31,41))
$g.InterpolationMode='HighQualityBicubic'
$g.SmoothingMode='AntiAlias'
$font=New-Object Drawing.Font 'Malgun Gothic',42,([Drawing.FontStyle]::Bold),([Drawing.GraphicsUnit]::Pixel)
$format=New-Object Drawing.StringFormat
$format.Alignment='Center'
$g.DrawString('굵은 선  ·  선명한 색면',$font,[Drawing.Brushes]::Wheat,816,22,$format)
$g.DrawString('가는 선  ·  부드러운 명암',$font,[Drawing.Brushes]::Wheat,2432,22,$format)
$animals='rat','tiger','dragon','horse','monkey','dog','ox','rabbit','snake','goat','rooster','pig'
$xs=135,383,628,873,1120,1360,182,415,673,905,1154,1380
$ys=433,356,452,367,453,350,663,748,634,724,615,752
$sprites=foreach($animal in $animals){
$b=[Drawing.Bitmap]::FromFile((Resolve-Path "CheonmyeongrokUnity/Assets/Resources/Art/adults/$animal.png").Path)
$b.RotateFlip([Drawing.RotateFlipType]::RotateNoneFlipX)
$b
}
$shadow=New-Object Drawing.SolidBrush ([Drawing.Color]::FromArgb(59,30,15,22))
for($row=0;$row -lt 5;$row++){
for($col=0;$col -lt 2;$col++){
$x=16+1616*$col
$y=108+916*$row
$bg=[Drawing.Image]::FromFile($files[2*$row+$col])
"$row $col $($bg.Width)x$($bg.Height)"
$g.DrawImage($bg,$x,$y,1600,900)
$bg.Dispose()
for($i=0;$i -lt 12;$i++){
$cx=$x+$xs[$i]
$cy=$y+$ys[$i]
$g.FillEllipse($shadow,($cx-59),($cy-11),118,24)
$g.DrawImage($sprites[$i],($cx-135),($cy-256),270,270)
}
}
}
$g.Dispose()
$canvas.Save("$dir/비교-오행별성체12마리-좌진하게-우부드럽게.png",[Drawing.Imaging.ImageFormat]::Png)
$canvas.Dispose()
