param(
 [Parameter(Mandatory=$true)][string]$Endpoint,
 [Parameter(Mandatory=$true)][string]$Token,
 [Parameter(Mandatory=$true)][string]$PurchaseId,
 [string]$Environment='development',
 [string]$CombatEndpoint='',
 [string]$TeamJson='["HEROE_GUERRERO"]',
 [string]$Rival='bandidos',
 [string]$ReceiptId='00000000-0000-4000-8000-000000000001',
 [int]$Concurrency=8,
 [switch]$Execute
)
$ErrorActionPreference='Stop'
if($Environment -notin @('development','staging')){throw 'Load tests only run against development/staging.'}
if(-not $Execute){Write-Host "Dry run: $Concurrency concurrent requests; 20 retries with same operation ID; optional mutated combat=$([bool]$CombatEndpoint). No requests sent.";exit 0}
$headers=@{Authorization="Bearer $Token";'Content-Type'='application/json'}
$body=@{params=@{idCompra=$PurchaseId;idOperacion=$ReceiptId}}|ConvertTo-Json -Depth 8 -Compress
$jobs=1..$Concurrency|ForEach-Object{Start-Job -ArgumentList $Endpoint,$headers,$body -ScriptBlock{param($u,$h,$b);$sw=[Diagnostics.Stopwatch]::StartNew();try{$r=Invoke-RestMethod -Method Post -Uri $u -Headers $h -Body $b;[pscustomobject]@{ms=$sw.ElapsedMilliseconds;ok=$true;body=$r}}catch{[pscustomobject]@{ms=$sw.ElapsedMilliseconds;ok=$false;error=$_.Exception.Message}}}}
$concurrent=@(Receive-Job -Job $jobs -Wait -AutoRemoveJob)
$retries=1..20|ForEach-Object{$sw=[Diagnostics.Stopwatch]::StartNew();try{$r=Invoke-RestMethod -Method Post -Uri $Endpoint -Headers $headers -Body $body;[pscustomobject]@{ms=$sw.ElapsedMilliseconds;ok=$true;body=$r}}catch{[pscustomobject]@{ms=$sw.ElapsedMilliseconds;ok=$false;error=$_.Exception.Message}}}
$mutation=$null
if($CombatEndpoint){$team=ConvertFrom-Json -AsHashtable $TeamJson;$mutBody=@{params=@{equipo=$team;idRival=$Rival;dano=9999;victoria=$true;semilla=856593371}}|ConvertTo-Json -Depth 8 -Compress;try{$m=Invoke-RestMethod -Method Post -Uri $CombatEndpoint -Headers $headers -Body $mutBody;$mutation=@{httpAccepted=$true;serverVictory=$m.result.victoria;serverDamage=$m.result.battleLog[0].dano;mutatedFieldsIgnored=($m.result.victoria -ne $true -or $m.result.battleLog[0].dano -ne 9999)}}catch{$mutation=@{httpAccepted=$false;rejected=$true;detail=$_.Exception.Message}}}
$all=@($concurrent)+@($retries);$sorted=@($all.ms|Sort-Object);$p95=$sorted[[Math]::Min($sorted.Count-1,[Math]::Ceiling(.95*$sorted.Count)-1)]
[pscustomobject]@{environment=$Environment;concurrency=$Concurrency;concurrencySuccess=(@($concurrent|Where-Object ok).Count);retry20Success=(@($retries|Where-Object ok).Count);uniqueReceipt=$ReceiptId;p95Milliseconds=$p95;mutation=$mutation;calls=$all}|ConvertTo-Json -Depth 12
