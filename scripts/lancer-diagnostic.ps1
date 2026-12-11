<#
.SYNOPSIS
Lance mla-tools en mode diagnostic OCR, détaché du terminal appelant.
#>
$ErrorActionPreference = 'Stop'

$racine = Split-Path -Parent $PSScriptRoot
$executable = Join-Path $racine 'src\mla-tools\bin\publication\mla-tools.exe'
$dossier = Join-Path $racine 'diagnostic'

if (-not (Test-Path $executable)) {
    throw "Exécutable introuvable : $executable (publiez d'abord l'application)."
}
if (Get-Process -Name 'mla-tools' -ErrorAction SilentlyContinue) {
    throw "mla-tools tourne déjà : fermez-le d'abord."
}
New-Item -ItemType Directory -Force -Path $dossier | Out-Null

$libre = (New-Object System.IO.DriveInfo ([System.IO.Path]::GetPathRoot($dossier))).AvailableFreeSpace
Write-Host ('Place libre pour le diagnostic : {0:N1} Go (environ 9 Mo par héros avec les compétences).' -f ($libre / 1GB))

# Un processus enfant du terminal de Claude est fermé avec lui lors d'une mise à jour : WMI le crée en dehors.
# WMI ne transmet pas l'environnement de l'appelant, il faut le lui fournir en entier.
$environnement = @(Get-ChildItem Env: | Where-Object Name -ne 'MLA_OCR_DIAGNOSTIC' | ForEach-Object { "$($_.Name)=$($_.Value)" })
$environnement += "MLA_OCR_DIAGNOSTIC=$dossier"
$demarrage = New-CimInstance -ClassName Win32_ProcessStartup -ClientOnly -Property @{ EnvironmentVariables = [string[]]$environnement }

$resultat = Invoke-CimMethod -ClassName Win32_Process -MethodName Create -Arguments @{
    CommandLine               = "`"$executable`""
    CurrentDirectory          = Split-Path -Parent $executable
    ProcessStartupInformation = $demarrage
}
if ($resultat.ReturnValue -ne 0) {
    throw "Lancement refusé par WMI (code $($resultat.ReturnValue))."
}
Write-Host "mla-tools lancé (processus $($resultat.ProcessId)), images de diagnostic dans $dossier"
