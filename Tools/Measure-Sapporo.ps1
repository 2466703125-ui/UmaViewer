param(
    [Parameter(Mandatory)][string]$Player,
    [Parameter(Mandatory)][string]$OutputDir,
    [ValidateSet('jp','tw')][string]$Server='jp',
    [ValidateSet('baseline','low','medium','high','ultra')][string]$Quality='high',
    [ValidateRange(5,120)][int]$Seconds=12,
    [ValidateRange(0,3)][int]$Reconstruction=0,
    [string]$PresentMon,
    [switch]$Tour,
    [switch]$Walk,
    [switch]$Rain
)
# The Unity counter is self-contained. An optional PresentMon executable can
# record DXGI submissions for the same process when ETW access is available.
$ErrorActionPreference = 'Stop'
$Player = (Resolve-Path -LiteralPath $Player).Path
if ($PresentMon) { $PresentMon = (Resolve-Path -LiteralPath $PresentMon).Path }
if (($Tour -or $Rain -or $Walk) -and $Quality -eq 'baseline') { throw 'The old player has no automatic tour, walk or rain benchmark' }
if ($Tour -and $Walk) { throw 'Select a single camera for the benchmark' }
$dir = (New-Item -ItemType Directory -Path $OutputDir -Force).FullName
$log = Join-Path $dir 'player.log'
$csv = Join-Path $dir 'frames.csv'
if ((Test-Path $csv) -or (Test-Path $log)) { throw 'Use an empty output directory' }
if (-not ('SapporoWindow' -as [type])) {
    Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
public static class SapporoWindow {
    [DllImport("user32.dll")] static extern IntPtr SetThreadDpiAwarenessContext(IntPtr context);
    [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr handle, out Rect rect);
    [StructLayout(LayoutKind.Sequential)] struct Rect { public int left,top,right,bottom; }
    public static string Size(IntPtr window) {
        IntPtr prev=SetThreadDpiAwarenessContext(new IntPtr(-4));
        try { Rect rect; return GetClientRect(window,out rect) ? rect.right+"x"+rect.bottom : ""; }
        finally { SetThreadDpiAwarenessContext(prev); }
    }
}
'@
}
$flags = "-popupwindow -screen-fullscreen 0 -screen-width 2560 -screen-height 1440 -force-d3d12 -resource-server $Server -sapporo-natural -course-test -logFile `"$log`""
if ($Quality -ne 'baseline') { $flags += " -sapporo-quality $Quality -measure-quality $Seconds -sapporo-aa $Reconstruction" }
if ($Tour) { $flags += ' -quality-tour' }
if ($Walk) { $flags += ' -measure-walk' }
if ($Rain) { $flags += ' -measure-rain' }
$playerProcess=Start-Process -FilePath "$Player\UmaViewer.exe" -WorkingDirectory $Player -ArgumentList $flags -PassThru -WindowStyle Normal
try {
    $timer=[Diagnostics.Stopwatch]::StartNew()
    do {
        Start-Sleep -Milliseconds 250
        $playerProcess.Refresh()
        if ($playerProcess.HasExited -or $timer.Elapsed.TotalSeconds -gt 35) { throw "Startup failed. See $log" }
    } until ((Test-Path $log) -and (Select-String -Path $log -Pattern '\[City\] buildings=' -Quiet))
    if ($Walk) {
        do {
            Start-Sleep -Milliseconds 150
            $playerProcess.Refresh()
            if ($playerProcess.HasExited -or $timer.Elapsed.TotalSeconds -gt 55) { throw "Exploration warm-up failed. See $log" }
        } until (Select-String -LiteralPath $log -Pattern '\[Measure\] start ' -Quiet)
    } else { Start-Sleep -Seconds 3 }
    $playerProcess.Refresh()
    if ($playerProcess.HasExited) { throw "Player exited before window measurement. See $log" }
    $size = [SapporoWindow]::Size($playerProcess.MainWindowHandle)
    "$Server $Quality $size pid=$($playerProcess.Id)" | Tee-Object -FilePath "$dir\window.txt"
    if ($size -ne '2560x1440') { throw 'Unexpected client area' }
    if ($PresentMon) {
        $options="--process_id $($playerProcess.Id) --session_name Sapporo_$($playerProcess.Id) --output_file frames.csv --no_console_stats --no_track_input --timed $Seconds --terminate_after_timed --terminate_on_proc_exit --v1_metrics"
        $pm=Start-Process -FilePath $PresentMon -ArgumentList $options -WorkingDirectory $dir -WindowStyle Hidden -PassThru -RedirectStandardOutput "$dir\monitor.log" -RedirectStandardError "$dir\monitor.err"
    }
    $smi=Get-Command nvidia-smi.exe -ErrorAction SilentlyContinue
    $timer.Restart()
    do {
        if ($smi) {
            & $smi.Source --query-gpu=timestamp,name,utilization.gpu,memory.used,memory.total,power.draw --format=csv,noheader,nounits | Add-Content "$dir\gpu.csv"
        }
        Start-Sleep -Milliseconds 800
    } while (!$playerProcess.HasExited -and $timer.Elapsed.TotalSeconds -lt ($Seconds+1.5))
    if ($PresentMon -and (!$pm.WaitForExit(5000) -or !(Test-Path $csv))) {
        Write-Warning "No PresentMon data. See $dir\monitor.err"
    }
} finally {
    if (!$playerProcess.HasExited) {
        [void]$playerProcess.CloseMainWindow()
        if (!$playerProcess.WaitForExit(5000)) { $playerProcess.Kill() }
    }
}
$measure=Select-String -Path $log -Pattern '\[Measure\]' | Select-Object -ExpandProperty Line
$measure
if ($Quality -ne 'baseline' -and !($measure -match 'frames=')) { throw "Incomplete Unity measurement. See $log" }
if (!(Test-Path $csv)) { return }
$rows=Import-Csv $csv | Where-Object { $_.ProcessID -eq $playerProcess.Id } | Group-Object SwapChainAddress | Sort-Object Count -Descending | Select-Object -First 1 -ExpandProperty Group
if ($rows.Count -lt 10) { throw "No measurable frames. See $dir\monitor.err" }
function Measure-FrameIntervals($values) {
    $times = @($values | Where-Object { $_ -and $_ -ne 'NA' } | ForEach-Object { [double]::Parse($_,[Globalization.CultureInfo]::InvariantCulture) } | Where-Object { $_ -gt 0 } | Sort-Object)
    if (!$times.Count) { return }
    $sum=($times | Measure-Object -Sum).Sum
    [pscustomobject]@{ frames=$times.Count; seconds=[math]::Round($sum/1000,2); fps=[math]::Round(1000*$times.Count/$sum,2); p95_ms=$times[[math]::Ceiling($times.Count*.95)-1]; p99_ms=$times[[math]::Ceiling($times.Count*.99)-1] }
}
[pscustomobject]@{
    server=$Server; quality=$Quality; window=$size; tour=$Tour.IsPresent; rain=$Rain.IsPresent; walk=$Walk.IsPresent
    presents=Measure-FrameIntervals $rows.MsBetweenPresents
    displayed=Measure-FrameIntervals ($rows | Where-Object { $_.Dropped -eq '0' } | ForEach-Object { $_.MsBetweenDisplayChange })
} | ConvertTo-Json | Tee-Object -FilePath "$dir\result.json"
