$ErrorActionPreference = 'Stop'

$projectRoot = Split-Path -Parent $PSScriptRoot
$certificateDirectory = Join-Path $projectRoot '.certs'
$certificatePath = Join-Path $certificateDirectory 'localhost.pem'
$keyPath = Join-Path $certificateDirectory 'localhost.key'

# This command only reads trust; it never installs or trusts a certificate.
$certificateStatus = & dotnet dev-certs https --check-trust-machine-readable
if ($LASTEXITCODE -ne 0) {
    throw 'A valid trusted ASP.NET Core development certificate is required. No trust settings were changed.'
}

$trusted = @(($certificateStatus -join [Environment]::NewLine) | ConvertFrom-Json) | Where-Object { $_.TrustLevel -eq 'Full' }
if (-not $trusted) {
    throw 'The ASP.NET Core development certificate is not fully trusted. No trust settings were changed.'
}

New-Item -ItemType Directory -Path $certificateDirectory -Force | Out-Null

# Restrict the exported development key to the current Windows user and SYSTEM.
$identity = [Security.Principal.WindowsIdentity]::GetCurrent()
$acl = [Security.AccessControl.DirectorySecurity]::new()
$acl.SetOwner($identity.User)
$acl.SetAccessRuleProtection($true, $false)
foreach ($sid in @($identity.User, [Security.Principal.SecurityIdentifier]::new('S-1-5-18'))) {
    $rule = [Security.AccessControl.FileSystemAccessRule]::new(
        $sid, 'FullControl', 'ContainerInherit, ObjectInherit', 'None', 'Allow'
    )
    $acl.AddAccessRule($rule)
}
[IO.Directory]::SetAccessControl($certificateDirectory, $acl)

# Reuses the existing certificate, without creating trust or disabling TLS checks.
& dotnet dev-certs https --export-path $certificatePath --format PEM --no-password --quiet
if ($LASTEXITCODE -ne 0 -or -not (Test-Path -LiteralPath $keyPath)) {
    throw 'Development certificate export failed.'
}

Write-Output 'HTTPS certificate prepared in .certs for https://localhost:3001.'
Write-Output 'The private key is local-only, access-restricted, ignored by Git and blocked by Vite.'
