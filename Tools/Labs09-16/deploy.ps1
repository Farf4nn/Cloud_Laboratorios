param([switch]$DryRun = $true, [string]$Environment = "development", [string]$ProjectId = "")
$ErrorActionPreference='Stop'
$cli=Get-Command ugs -ErrorAction SilentlyContinue
$version='not-installed'
if($cli){$version=(& ugs --version 2>&1|Out-String).Trim();if($LASTEXITCODE -ne 0){throw "No se pudo leer versión UGS CLI: $version"}}
elseif(-not $DryRun){throw 'Instala Unity Gaming Services CLI (ugs) y autentícate.'}
$manifest=Resolve-Path (Join-Path $PSScriptRoot '../../Assets/CloudCode/Tienda.ccmr')
$remoteConfig=Resolve-Path (Join-Path $PSScriptRoot '../../Assets/CloudCode/RemoteConfig-Labs09-16.rc')
$paths=@($manifest.Path,$remoteConfig.Path)
Write-Host "UGS CLI $version | environment=$Environment | project=$ProjectId"
$paths|ForEach-Object{Write-Host "PLAN: deploy $_"}
if($DryRun){Write-Host 'Dry-run local: no se ejecuta ninguna escritura remota.';exit 0}
if([string]::IsNullOrWhiteSpace($ProjectId)){throw 'Indica -ProjectId explícito para deploy.'}
if($Environment -eq 'production'){throw 'Este script protege production. Despliega primero al entorno development.'}
& ugs deploy $paths --project-id $ProjectId --environment-name $Environment
if($LASTEXITCODE -ne 0){throw 'Falló el despliegue UGS.'}
