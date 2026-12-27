param([ValidateSet("main","alternate")][string]$Route="main",
      [ValidateSet("d3d11","d3d12")][string]$Graphics="d3d11",
      [switch]$FromExport,
      [switch]$ParallelPlayer,
      [switch]$SoundCheck)
$ErrorActionPreference="Stop"
$root=(Resolve-Path (Join-Path $PSScriptRoot "..")).Path
$evidence=if($ParallelPlayer){"Proof/Night-3.0"}else{"Proof"}
$source=if($FromExport){"$evidence/Export"}elseif($ParallelPlayer){"Build/Night-3.0"}else{"Build"}
$exe=(Resolve-Path (Join-Path $root "$source/Incubation/Incubation.exe")).Path
$run=if($SoundCheck){"mix-$Route"}else{$Route}
$folder=(New-Item -ItemType Directory -Path (Join-Path $root "$evidence/$run") -Force).FullName
$log=Join-Path $folder "Player.log"
$playerOptions=@('-batchmode','-rehearse','-screen-fullscreen','0','-screen-width','1280','-screen-height','720',"-force-$Graphics",'-logFile',('"' + $log + '"'))
if ($Route -eq "alternate"){$playerOptions+="-alternate"}
if ($SoundCheck) {
    $playerOptions=@($playerOptions | Where-Object {$_ -ne "-batchmode"})
    $playerOptions+="-soundcheck"
}
$started=Get-Date
$proc=Start-Process -FilePath $exe -WorkingDirectory $folder -ArgumentList $playerOptions -WindowStyle Hidden -PassThru -Wait
$adjacent=Join-Path (Split-Path $exe) "Proof"
if(Test-Path -LiteralPath $adjacent){
    $trace=Get-Item -LiteralPath (Join-Path $adjacent "Rehearsal.log") -ErrorAction SilentlyContinue
    if($trace -and $trace.LastWriteTime -gt $started) {
        $dst=New-Item -ItemType Directory -Force -Path (Join-Path $folder "Proof")
        Get-ChildItem -LiteralPath $adjacent -File | Where-Object LastWriteTime -gt $started | Copy-Item -Destination $dst.FullName -Force
    }
}
Write-Output "Exit $($proc.ExitCode)"
if ($proc.ExitCode -ne 0) { exit $proc.ExitCode }
$tests=@((Join-Path $root 'Workshop/verify_run.py'),(Join-Path $folder 'Proof'))
if($SoundCheck){$tests+="--mix"}
python @tests
exit $LASTEXITCODE

