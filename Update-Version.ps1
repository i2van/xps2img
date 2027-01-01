<#
.SYNOPSIS

Gets project version from Directory.Build.props and updates it for dependent files. Updates copyright year in license files.

.DESCRIPTION

Gets project version from Directory.Build.props and updates it for application manifests. Updates the end year of the copyright in license files to the current one, e.g., 2010-2020, 2026-2027.
The installer gets the version from the application, the build and the installer get the current year by themselves.

.EXAMPLE
pwsh ./Update-Version.ps1
Updates version in application manifests and copyright year in license files.
#>

[CmdletBinding()]
param()

#requires -Version 7
Set-StrictMode -Version Latest

$ErrorActionPreference = 'Stop'

function Main
{
    $buildPropsFile = Join-Path $PSScriptRoot Directory.Build.props

    $manifestFiles =
        'xps2img\app.manifest',
        'Xps2ImgUI\app.manifest'

    $licenseFiles =
        'LICENSE.md',
        'Setup\Docs\en\license.rtf',
        'Setup\Docs\uk\license.rtf'

    Write-Output "Reading '$buildPropsFile'..."

    $version = ([xml](Get-Content -LiteralPath $buildPropsFile -Raw)).SelectSingleNode('/Project/PropertyGroup/Version')?.InnerText
    $year    = (Get-Date).Year

    # Windows allows up to 65535 for each part.
    if ($version -notmatch '^[0-9]{1,5}(\.[0-9]{1,5}){2}\z' -or ($version -split '\.' | Where-Object { [int]$_ -gt 65535 }))
    {
        throw "Version '$version' in '$buildPropsFile' should be in the 1.2.3 format, each part up to 65535"
    }

    Write-Output "`nVersion : $version`nYear    : $year`n"

    # Manifest version must have four parts.
    $manifestFiles | ForEach-Object { Update-Content $_ '(?<=name="Ivan\.Ivon\.\w+"\s+version=")[^"]+',"$version.0" }
    $licenseFiles  | ForEach-Object { Update-Content $_ '(?<=Copyright .+ \d{4}-\d{4}, \d{4}-)\d{4}',$year }
}

function Update-Content($file, $replace)
{
    $file = Join-Path $PSScriptRoot $file

    Write-Output "Updating '$file'..."

    $content = Get-Content -LiteralPath $file -Raw

    if ($content -cnotmatch $replace[0])
    {
        throw "Nothing to update in '$file'"
    }

    $content -creplace $replace | Set-Content -LiteralPath $file -NoNewline
}

. Main
