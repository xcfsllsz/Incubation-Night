param([ValidateSet("main","alternate")][string]$Route="main",
      [ValidateSet("d3d11","d3d12")][string]$Graphics="d3d11",
      [switch]$FromExport,
      [switch]$ParallelPlayer,
      [switch]$TeacherCheck,
      [switch]$HomeCheck,
      [switch]$WardCheck,
      [switch]$SoundCheck)
$ErrorActionPreference="Stop"
if (@($TeacherCheck,$HomeCheck,$WardCheck,$SoundCheck | Where-Object { $_ }).Count -gt 1) {
    throw "Choose one rehearsal mode."
}
$root=(Resolve-Path (Join-Path $PSScriptRoot "..")).Path
$evidence=if($ParallelPlayer){"Proof/Night-3.1"}else{"Proof"}
$source=if($FromExport){"$evidence/Export"}elseif($ParallelPlayer){"Build/Night-3.1"}else{"Build"}
$exe=(Resolve-Path (Join-Path $root "$source/Incubation/Incubation.exe")).Path
$run=if($SoundCheck){"mix-$Route"}elseif($TeacherCheck){"teacher-$Route"}elseif($HomeCheck){"home-$Route"}elseif($WardCheck){"ward-$Route"}else{$Route}
$folder=(New-Item -ItemType Directory -Path (Join-Path $root "$evidence/$run") -Force).FullName
$log=Join-Path $folder "Player.log"
$playerOptions=@('-batchmode','-rehearse','-screen-fullscreen','0','-screen-width','1280','-screen-height','720',"-force-$Graphics",'-logFile',('"' + $log + '"'))
if ($Route -eq "alternate"){$playerOptions+="-alternate"}
if ($TeacherCheck){$playerOptions+="-teachercheck"}
if ($HomeCheck){$playerOptions+="-homecheck"}
if ($WardCheck){$playerOptions+="-wardcheck"}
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
if($TeacherCheck){$tests+="--teacher"}
if($HomeCheck){$tests+="--home"}
if($WardCheck){$tests+="--ward"}
python @tests
exit $LASTEXITCODE

