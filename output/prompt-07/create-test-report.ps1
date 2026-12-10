Add-Type -AssemblyName System.Drawing
$destination = Join-Path $PSScriptRoot '01-test-results.png'
$logPath = Join-Path $PSScriptRoot '../../Unity_30Upgrade_Tasks/Logs/hit-reaction-checks.log'
$logText = Get-Content -LiteralPath $logPath -Raw
if ($logText -notmatch 'DungeonRush hit reaction checks passed' -or $logText -notmatch 'return code 0') {
    throw 'Successful Unity check evidence is missing.'
}
$bitmap = New-Object System.Drawing.Bitmap 1600,1000
$graphics = [System.Drawing.Graphics]::FromImage($bitmap)
$graphics.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
$graphics.TextRenderingHint = [System.Drawing.Text.TextRenderingHint]::AntiAliasGridFit
$graphics.Clear([System.Drawing.ColorTranslator]::FromHtml('#12251f'))
function Draw-Text([string]$text, [int]$size, [int]$x, [int]$y, [string]$color = '#f2efe3') {
    $font = New-Object System.Drawing.Font 'Malgun Gothic', $size, ([System.Drawing.FontStyle]::Regular), ([System.Drawing.GraphicsUnit]::Pixel)
    $brush = New-Object System.Drawing.SolidBrush ([System.Drawing.ColorTranslator]::FromHtml($color))
    $graphics.DrawString($text,$font,$brush,$x,$y)
    $font.Dispose()
    $brush.Dispose()
}
Draw-Text 'DUNGEON RUSH / PROMPT 07' 25 70 45 '#b3c8bd'
Draw-Text '일반 적 피격 반응 · 자동 검사 결과' 48 70 95
Draw-Text 'PASS' 40 1320 103 '#9be1b0'
Draw-Text 'Unity 6000.6.0f1  |  배치 실행 종료 코드 0' 25 73 170 '#b3c8bd'
$rows = @(
    @('01', '콤보 연결', '첫 두 타 이후 살아남은 적이 다음 공격 범위에 유지'),
    @('02', '경직과 추적 재개', '작은 밀림과 짧은 정지 후 다시 플레이어 추적'),
    @('03', '마지막 내려치기', '앞선 타격보다 큰 밀쳐내기 거리 확인'),
    @('04', '피격 발광', '피격 시 몸의 밝기 변경을 위한 타이머 활성화'),
    @('05', '벽과 장애물', '외곽 4면 경계 및 바위 관통 방지 확인')
)
$panelBrush = New-Object System.Drawing.SolidBrush ([System.Drawing.ColorTranslator]::FromHtml('#20382e'))
for ($i = 0; $i -lt $rows.Count; $i++) {
    $y = 245 + $i * 113
    $graphics.FillRectangle($panelBrush,70,$y,1460,99)
    Draw-Text $rows[$i][0] 30 94 ($y+28) '#9be1b0'
    Draw-Text $rows[$i][1] 30 170 ($y+12)
    Draw-Text $rows[$i][2] 24 170 ($y+54) '#b3c8bd'
    Draw-Text 'PASS' 25 1400 ($y+31) '#9be1b0'
}
Draw-Text '프레임레이트 검사   15 / 30 / 60 / 144 FPS' 30 73 840 '#e6cd83'
Draw-Text '기존 콤보 입력·예약·취소·중복 피해 방지 검사도 통과' 25 73 892 '#b3c8bd'
Draw-Text '실제 자동 검사 로그를 정리한 보고서 이미지 · 게임 화면 캡처 아님' 21 73 945 '#b3c8bd'
$bitmap.Save($destination,[System.Drawing.Imaging.ImageFormat]::Png)
$panelBrush.Dispose()
$graphics.Dispose()
$bitmap.Dispose()
Copy-Item -LiteralPath $logPath -Destination (Join-Path $PSScriptRoot 'test-evidence.log')
Write-Output $destination
