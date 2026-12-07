param(
 [Parameter(Mandatory=$true)][string]$Endpoint,
 [Parameter(Mandatory=$true)][string]$Token,
 [Parameter(Mandatory=$true)][string]$PlayerId,
 [Parameter(Mandatory=$true)][string]$PurchaseId,
 [int]$Concurrency=8,
 [switch]$Execute
)
$ErrorActionPreference='Stop'
if (-not $Execute) { Write-Host "Dry run: $Concurrency concurrent requests + 20 retries; endpoint=$Endpoint; no requests sent."; exit 0 }
if ($Endpoint -notmatch 'development|staging') { throw 'Load test only accepts a development/staging endpoint.' }
$headers=@{ Authorization="Bearer $Token"; 'Content-Type'='application/json' }
$body=@{ idCompra=$PurchaseId; idOperacion='00000000-0000-4000-8000-000000000001' } | ConvertTo-Json -Compress
$jobs=1..$Concurrency | ForEach-Object { Start-Job -ArgumentList $Endpoint,$headers,$body -ScriptBlock { param($u,$h,$b); $sw=[Diagnostics.Stopwatch]::StartNew(); try { $r=Invoke-RestMethod -Method Post -Uri $u -Headers $h -Body $b; [pscustomobject]@{ms=$sw.ElapsedMilliseconds;ok=$true;body=$r} } catch { [pscustomobject]@{ms=$sw.ElapsedMilliseconds;ok=$false;error=$_.Exception.Message} } } }
$results=@(Receive-Job -Job $jobs -Wait -AutoRemoveJob)
$retries=1..20 | ForEach-Object { $sw=[Diagnostics.Stopwatch]::StartNew(); try { $r=Invoke-RestMethod -Method Post -Uri $Endpoint -Headers $headers -Body $body; [pscustomobject]@{ms=$sw.ElapsedMilliseconds;ok=$true;body=$r} } catch { [pscustomobject]@{ms=$sw.ElapsedMilliseconds;ok=$false;error=$_.Exception.Message} } }
$all=@($results)+@($retries); $sorted=@($all.ms | Sort-Object); $p95=$sorted[[Math]::Min($sorted.Count-1,[Math]::Ceiling(.95*$sorted.Count)-1)]
[pscustomobject]@{concurrency=$Concurrency; concurrencySuccess=(@($results|Where-Object ok).Count); retries20Success=(@($retries|Where-Object ok).Count); p95Milliseconds=$p95; mutatedPayload='add victory=true,dano=9999 and verify server rejects/ignores'; results=$all} | ConvertTo-Json -Depth 8
