param([switch]$DryRun = $true, [string]$Environment = "development", [string]$ProjectId = "")
$ErrorActionPreference = 'Stop'
$cli = Get-Command ugs -ErrorAction SilentlyContinue
if (-not $cli) { throw 'Instala Unity Gaming Services CLI (ugs) y autentícate antes de continuar.' }
$version = (& ugs --version 2>&1 | Out-String).Trim()
if ($LASTEXITCODE -ne 0) { throw "No se pudo leer versión UGS CLI: $version" }
Write-Host "UGS CLI $version | entorno=$Environment | proyecto=$ProjectId"
$module = Resolve-Path (Join-Path $PSScriptRoot '../../Assets/CloudCode/Tienda.ccmr')
$plan = @("Deploy module manifest: $module", "Target environment: $Environment", "Project: $ProjectId")
$plan | ForEach-Object { Write-Host "PLAN: $_" }
if ($DryRun) { Write-Host 'Dry-run: no se modificó ningún servicio remoto.'; exit 0 }
if ([string]::IsNullOrWhiteSpace($ProjectId)) { throw 'Para desplegar indica -ProjectId explícito.' }
& ugs deploy $module --project-id $ProjectId --environment-name $Environment
if ($LASTEXITCODE -ne 0) { throw 'Falló el despliegue UGS.' }
