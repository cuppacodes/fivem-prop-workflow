# Dump vanilla .ycd clip dictionaries to CodeWalker XML, to read how Rockstar builds a clip (bones, tracks, tags).
#   powershell -NoProfile -File ycd_dump.ps1 -Match <substring of the .ycd name> -Out <dir> -Gta <Legacy GTA V folder> [-CodeWalker <folder>]
# Windows PowerShell 5.1 (CodeWalker.Core is .NET Framework). -Gta is the LEGACY install; -CodeWalker a folder with
# CodeWalker.Core.dll (a release download; default: the first one found under Downloads). Every update / dlcpacks copy of a match is written, so the newest of two
# same-named files may overwrite an older: read the printed path. Keep the dumps out of repos: they are Rockstar's data.
param(
    [string]$Match = 'cellphone',
    [string]$Out = "$env:TEMP\ycd_dump",
    [Parameter(Mandatory = $true)]
    [ValidateNotNullOrEmpty()]
    [string]$Gta,
    [string]$CodeWalker = (Get-ChildItem "$env:USERPROFILE\Downloads" -Recurse -Depth 3 -Filter CodeWalker.Core.dll -ErrorAction SilentlyContinue | Select-Object -First 1).DirectoryName
)
$ErrorActionPreference = 'Stop'
if (-not $CodeWalker) { throw 'CodeWalker.Core.dll not found: pass -CodeWalker <folder>' }
New-Item -ItemType Directory -Force $Out | Out-Null
Set-Location $CodeWalker
$asm = [Reflection.Assembly]::UnsafeLoadFrom((Join-Path $CodeWalker 'CodeWalker.Core.dll'))
$keys = $asm.GetType('CodeWalker.GameFiles.GTA5Keys')
$keys.GetMethod('LoadFromPath', [type[]]@([string], [string])).Invoke($null, @($Gta, $null)) | Out-Null
$mgrT = $asm.GetType('CodeWalker.GameFiles.RpfManager')
$mgr = [Activator]::CreateInstance($mgrT)
$log = [Action[string]]{ param($s) }
$init = $mgrT.GetMethod('Init', [type[]]@([string], [Action[string]], [Action[string]], [bool], [bool]))
$init.Invoke($mgr, @($Gta, $log, $log, $false, $true)) | Out-Null
$all = $mgrT.GetProperty('AllRpfs').GetValue($mgr)
$ycdT = $asm.GetType('CodeWalker.GameFiles.YcdFile')
$xmlT = $asm.GetType('CodeWalker.GameFiles.YcdXml')
$getXml = $xmlT.GetMethod('GetXml', [type[]]@($ycdT))
$getFile = $mgrT.GetMethods() | Where-Object { $_.Name -eq 'GetFile' -and $_.GetParameters()[0].ParameterType.Name -eq 'RpfEntry' } | Select-Object -First 1
$gf = $getFile.MakeGenericMethod($ycdT)
$n = 0
foreach ($rpf in $all) {
    foreach ($e in $rpf.AllEntries) {
        if ($e.Name -like '*.ycd' -and $e.Name -like "*$Match*") {
            $f = $gf.Invoke($mgr, @($e))
            if ($f -eq $null) { Write-Output "skip $($e.Path)"; continue }
            $xml = $getXml.Invoke($null, @($f))
            $dest = Join-Path $Out ($e.Name + '.xml')
            [IO.File]::WriteAllText($dest, $xml)
            Write-Output ("{0}  {1} chars  <- {2}" -f $e.Name, $xml.Length, $e.Path)
            $n++
        }
    }
}
Write-Output "dumped $n"
