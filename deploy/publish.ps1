# DriveX — build a Linux deploy bundle on this Windows machine (plan-q2-q5 B.1 / B.2).
# Output: deploy\out\drivex-bundle.tar.gz  (copy to the host with scp, unpack into /opt/drivex)
# Never includes carrental.db, appsettings.Development.json, the V7 car-id map or secrets:
# the host builds its own database from the seeders on first start.
$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$out = Join-Path $PSScriptRoot "out"
$stage = Join-Path $out "drivex"
if (Test-Path $stage) { Remove-Item -Recurse -Force $stage }
New-Item -ItemType Directory -Force $stage | Out-Null

dotnet publish "$root\Backend" -c Release -o "$stage\backend" --nologo
if ($LASTEXITCODE -ne 0) { throw "Backend publish failed" }
dotnet publish "$root\PortalWeb" -c Release -o "$stage\portal" --nologo
if ($LASTEXITCODE -ne 0) { throw "PortalWeb publish failed" }

# Host-specific files must not travel: the host database starts empty and seeds itself.
foreach ($f in @("carrental.db", "carrental.db-shm", "carrental.db-wal", "carrental.demo.db",
                 "appsettings.Development.json", "Data\v7-carid-vehicle-map.json")) {
    $p = Join-Path "$stage\backend" $f
    if (Test-Path $p) { Remove-Item -Force $p }
}
foreach ($f in @("appsettings.Development.json")) {
    $p = Join-Path "$stage\portal" $f
    if (Test-Path $p) { Remove-Item -Force $p }
}
# Photos admins uploaded locally stay local; the host keeps its own uploads folder.
$uploads = Join-Path "$stage\portal" "wwwroot\images\vehicles\uploads"
if (Test-Path $uploads) { Remove-Item -Recurse -Force $uploads }

foreach ($svc in @("RecommendationService", "Recommender")) {
    New-Item -ItemType Directory -Force "$stage\$svc" | Out-Null
    Get-ChildItem "$root\$svc" -File -Filter *.py | Copy-Item -Destination "$stage\$svc"
    Copy-Item "$root\$svc\requirements.txt" "$stage\$svc"
}
Copy-Item -Recurse "$PSScriptRoot\systemd" "$stage\systemd"
Copy-Item "$PSScriptRoot\Caddyfile", "$PSScriptRoot\backend.env.example", "$PSScriptRoot\portal.env.example",
          "$PSScriptRoot\requirements-python.lock.txt" $stage

$tar = Join-Path $out "drivex-bundle.tar.gz"
if (Test-Path $tar) { Remove-Item -Force $tar }
tar -czf $tar -C $out drivex
if ($LASTEXITCODE -ne 0) { throw "tar failed" }
"Bundle: $tar ({0:N1} MB)" -f ((Get-Item $tar).Length / 1MB)
