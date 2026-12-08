param(
    [switch]$ResetDatabase,
    [switch]$SetupAdmin
)

$ErrorActionPreference = 'Stop'
$originalLocation = Get-Location
$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$project = Join-Path $repoRoot 'TodoApi\TodoApi.csproj'
$database = Join-Path $repoRoot 'TodoApi\todos.db'
$secretProject = $project

function Write-Step([string]$Message) {
    Write-Host "`n==> $Message" -ForegroundColor Cyan
}

function Write-Ok([string]$Message) {
    Write-Host "    [OK] $Message" -ForegroundColor Green
}

function Invoke-DotNet([string[]]$Arguments) {
    & dotnet @Arguments
    if ($LASTEXITCODE -ne 0) {
        throw "dotnet $($Arguments -join ' ') failed with exit code $LASTEXITCODE."
    }
}

function Set-UserSecret([string]$Name, [string]$Value) {
    Invoke-DotNet @('user-secrets', 'set', $Name, $Value, '--project', $secretProject)
}

function Remove-UserSecretIfPresent([string]$Name, [hashtable]$KnownSecrets) {
    if ($KnownSecrets.ContainsKey($Name)) {
        try {
            $null = & dotnet user-secrets remove $Name --project $secretProject 2>&1
            if ($LASTEXITCODE -ne 0) {
                Write-Host "    [INFO] Nie usunieto starego wpisu '$Name' z User Secrets." -ForegroundColor Yellow
            }
        } catch {
            Write-Host "    [INFO] Nie usunieto starego wpisu '$Name' z User Secrets." -ForegroundColor Yellow
        }
    }
}

function Read-AdminPassword {
    while ($true) {
        $first = Read-Host 'Haslo administratora (15-128 znakow)' -AsSecureString
        $second = Read-Host 'Powtorz haslo' -AsSecureString
        $firstPtr = [IntPtr]::Zero
        $secondPtr = [IntPtr]::Zero
        try {
            $firstPtr = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($first)
            $secondPtr = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($second)
            $firstText = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($firstPtr)
            $secondText = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($secondPtr)
            if ($firstText.Length -lt 15 -or $firstText.Length -gt 128) {
                Write-Host 'Haslo musi miec od 15 do 128 znakow.' -ForegroundColor Yellow
                continue
            }
            if ($firstText -cne $secondText) {
                Write-Host 'Hasla sa rozne. Sprobuj ponownie.' -ForegroundColor Yellow
                continue
            }
            return $firstText
        }
        finally {
            if ($firstPtr -ne [IntPtr]::Zero) {
                [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($firstPtr)
            }
            if ($secondPtr -ne [IntPtr]::Zero) {
                [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($secondPtr)
            }
            $firstText = $null
            $secondText = $null
        }
    }
}

Set-Location $repoRoot
$environmentNames = @(
    'ASPNETCORE_ENVIRONMENT',
    'DOTNET_CLI_TELEMETRY_OPTOUT',
    'DOTNET_CLI_DO_NOT_USE_MSBUILD_SERVER',
    'Jwt__Key',
    'Security__PasswordPepper',
    'BootstrapAdmin__Username',
    'BootstrapAdmin__Email',
    'BootstrapAdmin__Password'
)
$originalEnvironment = @{}
foreach ($name in $environmentNames) {
    $originalEnvironment[$name] = [Environment]::GetEnvironmentVariable($name, 'Process')
}

try {
$env:ASPNETCORE_ENVIRONMENT = 'Development'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:DOTNET_CLI_DO_NOT_USE_MSBUILD_SERVER = '1'

Write-Host 'TodoApi - uruchomienie lokalne' -ForegroundColor White
Write-Host "Repozytorium: $repoRoot" -ForegroundColor DarkGray

if ($ResetDatabase) {
    Write-Host "UWAGA: zostanie usunieta lokalna baza: $database" -ForegroundColor Yellow
    if ((Read-Host 'Wpisz RESET, aby potwierdzic') -cne 'RESET') {
        throw 'Reset bazy anulowany.'
    }

    foreach ($path in @($database, "$database-wal", "$database-shm")) {
        if (Test-Path -LiteralPath $path) {
            Remove-Item -LiteralPath $path -Force
        }
    }
    Write-Ok 'Stara baza i pliki pomocnicze usuniete.'
}

$needAdminSetup = $ResetDatabase -or $SetupAdmin -or -not (Test-Path -LiteralPath $database)

Write-Step 'Sprawdzam wymagane sekrety developerskie'
$secretOutput = & dotnet user-secrets list --project $secretProject 2>&1
if ($LASTEXITCODE -ne 0) {
    throw "Nie mozna odczytac .NET User Secrets: $secretOutput"
}
$secrets = @{}
foreach ($line in $secretOutput) {
    if ([string]$line -match '^\s*(?<name>[^=]+?)\s*=\s*(?<value>.*)$') {
        $secrets[$Matches.name.Trim()] = $Matches.value
    }
}

$utf8 = [System.Text.Encoding]::UTF8
$jwtKey = $secrets['Jwt:Key']
if ([string]::IsNullOrWhiteSpace($jwtKey) -or $utf8.GetByteCount($jwtKey) -lt 32) {
    $bytes = New-Object byte[] 48
    $rng = [Security.Cryptography.RandomNumberGenerator]::Create()
    try { $rng.GetBytes($bytes) } finally { $rng.Dispose() }
    $jwtKey = [Convert]::ToBase64String($bytes)
    Set-UserSecret 'Jwt:Key' $jwtKey
    Write-Ok 'Wygenerowano i zapisano klucz JWT w User Secrets.'
} else {
    Write-Ok 'Klucz JWT jest skonfigurowany.'
}

$pepper = $secrets['Security:PasswordPepper']
if ([string]::IsNullOrWhiteSpace($pepper) -or $utf8.GetByteCount($pepper) -lt 32) {
    $bytes = New-Object byte[] 48
    $rng = [Security.Cryptography.RandomNumberGenerator]::Create()
    try { $rng.GetBytes($bytes) } finally { $rng.Dispose() }
    $pepper = [Convert]::ToBase64String($bytes)
    Set-UserSecret 'Security:PasswordPepper' $pepper
    Write-Ok 'Wygenerowano i zapisano pepper hasel w User Secrets.'
} else {
    Write-Ok 'Pepper hasel jest skonfigurowany.'
}

# Keep environment overrides valid and aligned with this project's local secrets.
$env:Jwt__Key = $jwtKey
$env:Security__PasswordPepper = $pepper

if ($needAdminSetup) {
    Write-Step 'Pierwsze uruchomienie: konfiguracja administratora'
    Write-Host 'Haslo bedzie przekazane tylko temu procesowi; w bazie zapisze sie wylacznie jego hash.' -ForegroundColor DarkGray

    $username = (Read-Host 'Nazwa administratora [admin]').Trim()
    if ([string]::IsNullOrWhiteSpace($username)) { $username = 'admin' }
    if ($username.Length -gt 50) { throw 'Nazwa administratora moze miec najwyzej 50 znakow.' }

    while ($true) {
        $email = (Read-Host 'E-mail administratora').Trim().ToLowerInvariant()
        $validEmail = $false
        try {
            $parsedEmail = [System.Net.Mail.MailAddress]::new($email)
            $validEmail = $parsedEmail.Address -ieq $email -and
                $email.Length -le 254 -and $parsedEmail.Host.Contains('.')
        } catch { }
        if ($validEmail) {
            break
        }
        Write-Host 'Podaj poprawny adres e-mail.' -ForegroundColor Yellow
    }

    $adminPassword = Read-AdminPassword
    $env:BootstrapAdmin__Username = $username
    $env:BootstrapAdmin__Email = $email
    $env:BootstrapAdmin__Password = $adminPassword
    Write-Ok 'Dane administratora przygotowane tylko dla procesu aplikacji.'
} else {
    Write-Step 'Baza juz istnieje'
    Write-Host 'Pominieto konfiguracje pierwszego administratora. Uzyj -SetupAdmin po przerwanym, pustym setupie.' -ForegroundColor DarkGray
}

Write-Step 'Stosuje migracje bazy danych'
Invoke-DotNet @('build', $project, '--disable-build-servers', '--verbosity', 'quiet')
Invoke-DotNet @('ef', 'database', 'update', '--no-build', '--project', $project)
Write-Ok 'Schemat bazy danych jest aktualny.'

# Bootstrap credentials from older setup instructions are not needed by this script.
Remove-UserSecretIfPresent 'BootstrapAdmin:Username' $secrets
Remove-UserSecretIfPresent 'BootstrapAdmin:Email' $secrets
Remove-UserSecretIfPresent 'BootstrapAdmin:Password' $secrets

Write-Step 'Uruchamiam TodoApi'
Write-Host 'Zatrzymaj serwer kombinacja Ctrl+C.' -ForegroundColor DarkGray
try {
    & dotnet run --no-build --project $project
    if ($LASTEXITCODE -ne 0) {
        throw "TodoApi zakonczyl dzialanie z kodem $LASTEXITCODE."
    }
}
finally {
    Remove-Item Env:BootstrapAdmin__Username -ErrorAction SilentlyContinue
    Remove-Item Env:BootstrapAdmin__Email -ErrorAction SilentlyContinue
    Remove-Item Env:BootstrapAdmin__Password -ErrorAction SilentlyContinue
}
}
finally {
    foreach ($name in $environmentNames) {
        if ($null -eq $originalEnvironment[$name]) {
            Remove-Item -Path "Env:$name" -ErrorAction SilentlyContinue
        } else {
            [Environment]::SetEnvironmentVariable($name, $originalEnvironment[$name], 'Process')
        }
    }
    Set-Location -LiteralPath $originalLocation.Path
}
