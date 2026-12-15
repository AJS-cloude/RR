param(
    [string]$ProjectPath = (Join-Path $PSScriptRoot '..\UnityProject')
)
$ErrorActionPreference = 'Stop'
$source = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\PrototypeSource\Assets\Subcom'))
$project = [System.IO.Path]::GetFullPath($ProjectPath)
foreach ($required in @('Assets', 'Packages', 'ProjectSettings')) {
    if (-not (Test-Path -LiteralPath (Join-Path $project $required) -PathType Container)) {
        throw "Unity project folder missing: $required. Create a 2D project in Unity Hub first."
    }
}
$destination = Join-Path $project 'Assets\Subcom'
if ((Test-Path -LiteralPath $destination) -or (Test-Path -LiteralPath ($destination + '.meta'))) {
    throw "Import cancelled: Assets/Subcom or its .meta already exists. No files were overwritten."
}
if (-not (Test-Path -LiteralPath $source -PathType Container)) { throw 'Prototype source not found.' }
# Do not use -Force. Subsequent development belongs in the imported project.
Copy-Item -LiteralPath $source -Destination $destination -Recurse -ErrorAction Stop
Write-Output "Imported prototype into $destination"
Write-Output 'Open Unity, wait for compilation, then use Subcom > Create Prototype Scene.'
