param(
    [string]$Container = 'main-current-db-1'
)

$ErrorActionPreference = 'Stop'
$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$apiDll = Join-Path $repoRoot 'src/backend/HTTTHD.Api/bin/Release/net10.0/HTTTHD.Api.dll'
if (-not (Test-Path -LiteralPath $apiDll)) {
    throw 'Build the API in Release before running this smoke check.'
}

function New-RandomText {
    $bytes = New-Object byte[] 12
    [System.Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($bytes)
    return [Convert]::ToBase64String($bytes).TrimEnd('=').Replace('+', 'A').Replace('/', 'b')
}

function Call-Api {
    param(
        [string]$Method,
        [string]$Path,
        [Microsoft.PowerShell.Commands.WebRequestSession]$Session,
        [object]$Body,
        [int]$Expected,
        [string]$Label
    )
    $request = @{
        Uri = "$script:baseUrl$Path"
        Method = $Method
        WebSession = $Session
        UseBasicParsing = $true
        Headers = @{ Origin = $script:baseUrl }
    }
    if ($null -ne $Body) {
        $request.ContentType = 'application/json'
        $request.Body = ConvertTo-Json -InputObject $Body -Depth 10 -Compress
    }
    $status = 0
    $content = ''
    try {
        $response = Invoke-WebRequest @request
        $status = [int]$response.StatusCode
        $content = $response.Content
    }
    catch [System.Net.WebException] {
        if ($null -eq $_.Exception.Response) { throw }
        $status = [int]$_.Exception.Response.StatusCode
        $reader = New-Object System.IO.StreamReader($_.Exception.Response.GetResponseStream())
        try { $content = $reader.ReadToEnd() } finally { $reader.Dispose() }
    }
    if ($status -ne $Expected) {
        throw "$Label`: expected HTTP $Expected, got $status"
    }
    $data = if ($content) { $content | ConvertFrom-Json } else { $null }
    Write-Host "$Label`: HTTP $status"
    return [pscustomobject]@{ Status = $status; Data = $data }
}

function Assert-Equal {
    param($Actual, $Expected, [string]$Label)
    if ($Actual -ne $Expected) { throw "$Label`: expected $Expected, got $Actual" }
    Write-Host "$Label`: passed"
}

$suffix = (Get-Date -Format 'yyyyMMddHHmmss') + (Get-Random -Minimum 100 -Maximum 999)
$dbName = "qa_us20_$suffix"
$adminName = "qa.admin.$suffix"
$adminPassword = 'Qa' + (New-RandomText) + '9'
$adminChanged = 'Qb' + (New-RandomText) + '8'
$userPassword = 'Uc' + (New-RandomText) + '7'
$userChanged = 'Ud' + (New-RandomText) + '6'
$port = Get-Random -Minimum 51000 -Maximum 55000
$baseUrl = "http://127.0.0.1:$port"
$logDir = Join-Path $repoRoot '.superpowers/sdd/us20-closeout-implementation-plan-2026-11-24'
New-Item -ItemType Directory -Force -Path $logDir | Out-Null
$apiOut = Join-Path $logDir 'api-smoke-stdout.log'
$apiErr = Join-Path $logDir 'api-smoke-stderr.log'
$apiProcess = $null

try {
    & docker exec $Container psql -U httthd -d postgres -v ON_ERROR_STOP=1 -c "CREATE DATABASE $dbName;" | Out-Null
    if ($LASTEXITCODE -ne 0) { throw 'Could not create isolated QA database.' }

    $env:ConnectionStrings__Postgres = "Host=127.0.0.1;Port=5433;Database=$dbName;Username=httthd;Password=httthd_dev"
    $env:Identity__BootstrapAdmin__UserName = $adminName
    $env:Identity__BootstrapAdmin__Email = "$adminName@example.test"
    $env:Identity__BootstrapAdmin__FullName = 'QA Admin'
    $env:Identity__BootstrapAdmin__CitizenId = '900000000001'
    $env:Identity__BootstrapAdmin__PhoneNumber = '0900000001'
    $env:Identity__BootstrapAdmin__Password = $adminPassword
    $env:Identity__DemoAccounts__Enabled = 'false'
    # Local HTTP is allowed only in Development; disable demo seeding explicitly above.
    $env:ASPNETCORE_ENVIRONMENT = 'Development'
    $env:ASPNETCORE_URLS = $baseUrl
    $apiProcess = Start-Process -FilePath 'dotnet' -ArgumentList @($apiDll) -WorkingDirectory $repoRoot -WindowStyle Hidden -PassThru -RedirectStandardOutput $apiOut -RedirectStandardError $apiErr

    $ready = $false
    for ($attempt = 0; $attempt -lt 90; $attempt++) {
        Start-Sleep -Seconds 1
        if ($apiProcess.HasExited) { throw 'API exited during startup; inspect ignored api-smoke logs.' }
        try {
            $health = Invoke-WebRequest -Uri "$baseUrl/health" -UseBasicParsing -TimeoutSec 2
            if ($health.StatusCode -eq 200) { $ready = $true; break }
        }
        catch { }
    }
    if (-not $ready) { throw 'API did not become healthy within 90 seconds.' }

    $admin = New-Object Microsoft.PowerShell.Commands.WebRequestSession
    $user = New-Object Microsoft.PowerShell.Commands.WebRequestSession
    $userName = "qa.user.$suffix"
    $roleCode = "QA_VIEW_$suffix"
    $roleEmptyCode = "QA_EMPTY_$suffix"

    $login = Call-Api POST '/api/auth/login' $admin @{ identifier = $adminName; password = $adminPassword; rememberSession = $false } 200 'admin first login'
    Assert-Equal $login.Data.kind 'restricted' 'bootstrap restricted'
    Call-Api POST '/api/auth/change-password' $admin @{ currentPassword = $adminPassword; newPassword = $adminChanged } 204 'bootstrap password change' | Out-Null
    $login = Call-Api POST '/api/auth/login' $admin @{ identifier = $adminName; password = $adminChanged; rememberSession = $false } 200 'admin normal login'
    Assert-Equal $login.Data.kind 'normal' 'admin normal session'

    $created = Call-Api POST '/api/users' $admin @{
        userName = $userName; email = "$userName@example.test"; fullName = 'QA User';
        citizenId = '900000000002'; phoneNumber = '0900000002'; password = $userPassword
    } 201 'create ordinary user'
    $userId = $created.Data.id
    if (-not $userId) { throw 'Create user response lacks id.' }
    $login = Call-Api POST '/api/auth/login' $user @{ identifier = $userName; password = $userPassword; rememberSession = $false } 200 'user first login'
    Assert-Equal $login.Data.kind 'restricted' 'ordinary user restricted'
    Call-Api POST '/api/auth/change-password' $user @{ currentPassword = $userPassword; newPassword = $userChanged } 204 'user password change' | Out-Null
    Call-Api POST '/api/auth/login' $user @{ identifier = $userName; password = $userChanged; rememberSession = $false } 200 'user normal login' | Out-Null
    Call-Api GET '/api/roles' $user $null 403 'role list before grant' | Out-Null

    $role = Call-Api POST '/api/roles' $admin @{ code = $roleCode; name = 'QA view'; description = 'isolated smoke' } 201 'create view role'
    $viewRoleId = $role.Data.id
    $role = Call-Api POST '/api/roles' $admin @{ code = $roleEmptyCode; name = 'QA empty'; description = 'isolated smoke' } 201 'create empty role'
    Call-Api PUT "/api/roles/$viewRoleId/permissions" $admin @{ permissions = @('ROLE_VIEW', 'USER_LOCK') } 204 'grant view and lock' | Out-Null
    Call-Api PUT "/api/users/$userId/roles" $admin @{ roles = @($roleCode, $roleEmptyCode) } 204 'assign two roles' | Out-Null
    Call-Api GET '/api/roles' $user $null 200 'same cookie after grant' | Out-Null
    Call-Api POST "/api/users/$userId/lock" $user @{ reason = 'self-target attempt' } 403 'self lock forbidden' | Out-Null
    $adminPage = Call-Api GET "/api/users?search=$adminName" $admin $null 200 'admin target lookup'
    $adminId = @($adminPage.Data.items)[0].id
    Call-Api POST "/api/users/$adminId/lock" $admin @{ reason = 'admin-target attempt' } 403 'admin lock forbidden' | Out-Null
    $roleAuditBefore = (Call-Api GET '/api/audit?action=ROLE_ASSIGN' $admin $null 200 'role audit baseline').Data.totalCount
    $permissionAuditBefore = (Call-Api GET '/api/audit?action=PERM_ASSIGN' $admin $null 200 'permission audit baseline').Data.totalCount

    foreach ($body in @(@{}, @{ roles = $null }, @{ roles = @($null) })) {
        Call-Api PUT "/api/users/$userId/roles" $admin $body 400 'invalid roles collection' | Out-Null
        Call-Api GET '/api/roles' $user $null 200 'roles unchanged after invalid body' | Out-Null
    }
    foreach ($body in @(@{}, @{ permissions = $null }, @{ permissions = @($null) })) {
        Call-Api PUT "/api/roles/$viewRoleId/permissions" $admin $body 400 'invalid permissions collection' | Out-Null
        Call-Api GET '/api/roles' $user $null 200 'permissions unchanged after invalid body' | Out-Null
    }
    $userPage = Call-Api GET "/api/users?search=$userName" $admin $null 200 'roles after invalid bodies'
    Assert-Equal @(@($userPage.Data.items)[0].roles).Count 2 'role data unchanged'
    $roleDetail = Call-Api GET "/api/roles/$viewRoleId" $admin $null 200 'permissions after invalid bodies'
    Assert-Equal @($roleDetail.Data.permissions).Count 2 'permission data unchanged'
    Assert-Equal (Call-Api GET '/api/audit?action=ROLE_ASSIGN' $admin $null 200 'role audit after invalid bodies').Data.totalCount $roleAuditBefore 'role audit unchanged'
    Assert-Equal (Call-Api GET '/api/audit?action=PERM_ASSIGN' $admin $null 200 'permission audit after invalid bodies').Data.totalCount $permissionAuditBefore 'permission audit unchanged'
    Call-Api PUT "/api/roles/$viewRoleId/permissions" $admin @{ permissions = @() } 204 'empty permissions revoke all' | Out-Null
    Call-Api GET '/api/roles' $user $null 403 'same cookie after permission revoke' | Out-Null
    Call-Api PUT "/api/roles/$viewRoleId/permissions" $admin @{ permissions = @('ROLE_VIEW', 'USER_LOCK') } 204 'restore role view' | Out-Null
    Call-Api GET '/api/roles' $user $null 200 'same cookie after permission restore' | Out-Null
    Call-Api PUT "/api/users/$userId/roles" $admin @{ roles = @() } 204 'empty roles revoke all' | Out-Null
    Call-Api GET '/api/roles' $user $null 403 'same cookie after role revoke' | Out-Null

    Call-Api POST "/api/users/$userId/lock" $admin @{ reason = '' } 400 'lock without reason' | Out-Null
    Call-Api POST "/api/users/$userId/lock" $admin @{ reason = 'QA smoke' } 204 'lock user' | Out-Null
    Call-Api GET '/api/auth/session' $user $null 401 'old cookie after lock' | Out-Null
    Call-Api POST "/api/users/$userId/unlock" $admin @{} 204 'unlock without reason' | Out-Null
    Call-Api GET '/api/auth/session' $user $null 401 'old cookie after unlock' | Out-Null
    Call-Api POST '/api/auth/login' $user @{ identifier = $userName; password = $userChanged; rememberSession = $false } 200 'new login after unlock' | Out-Null

    $audits = Call-Api GET '/api/audit?pageSize=100' $admin $null 200 'audit query'
    $auditText = ConvertTo-Json -InputObject $audits.Data -Depth 15 -Compress
    foreach ($secret in @($adminPassword, $adminChanged, $userPassword, $userChanged)) {
        if ($auditText.Contains($secret)) { throw 'Audit response contains a QA password.' }
    }
    if (-not ($audits.Data.items | Where-Object { $_.action -eq 'USER_LOCK' })) { throw 'Audit lacks USER_LOCK.' }
    if (-not ($audits.Data.items | Where-Object { $_.action -eq 'USER_UNLOCK' })) { throw 'Audit lacks USER_UNLOCK.' }
    Write-Output 'audit expected actions and secret exclusion: passed'

    $roles = Call-Api GET '/api/roles' $admin $null 200 'seeded role query'
    $permissions = Call-Api GET '/api/permissions' $admin $null 200 'seeded permission query'
    $oldFixture = Call-Api GET '/api/users?search=qa.live13' $admin $null 200 'old fixture query'
    Assert-Equal @($roles.Data).Count 8 'six seed roles plus two QA roles'
    Assert-Equal @($permissions.Data).Count 35 'seed permission count'
    Assert-Equal $oldFixture.Data.totalCount 0 'no old demo fixture'
    Write-Output "QA database: $dbName"
    Write-Output 'US-20 direct API smoke: passed'
}
finally {
    if ($null -ne $apiProcess -and -not $apiProcess.HasExited) {
        Stop-Process -Id $apiProcess.Id -Force -ErrorAction SilentlyContinue
    }
    Remove-Item Env:Identity__BootstrapAdmin__Password -ErrorAction SilentlyContinue
    Remove-Item Env:ConnectionStrings__Postgres -ErrorAction SilentlyContinue
}
