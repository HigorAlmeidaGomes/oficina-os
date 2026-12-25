<#
.SYNOPSIS
  Prepara o ambiente local: segredos em user-secrets e banco PostgreSQL (porta 5433).
  Pode ser executado novamente; segredos existentes sao mantidos.
.PARAMETER OcultarSenha
  Nao imprime a senha do usuario inicial (util em logs).
#>
param([switch]$OcultarSenha)

$ErrorActionPreference = 'Stop'
$raiz = Split-Path -Parent $PSScriptRoot
$projeto = Join-Path $raiz 'Oficina.Adapters.Web'

function New-Segredo([int]$bytes) {
    $buffer = New-Object byte[] $bytes
    $rng = [System.Security.Cryptography.RandomNumberGenerator]::Create()
    try { $rng.GetBytes($buffer) } finally { $rng.Dispose() }
    return [Convert]::ToBase64String($buffer).TrimEnd('=').Replace('+', '-').Replace('/', '_')
}

$segredos = @{}
$linhas = dotnet user-secrets list --project $projeto
if ($LASTEXITCODE -ne 0) { throw 'Falha ao ler os user-secrets.' }
foreach ($linha in $linhas) {
    if ($linha -match '^(\S+) = (.*)$') { $segredos[$Matches[1]] = $Matches[2] }
}

# Senha fixa do banco local, igual a do docker-compose.yml. So para desenvolvimento.
$senhaBanco = 'oficina'

$novos = @{}
if (-not $segredos['ConnectionStrings:Oficina']) {
    $novos['ConnectionStrings:Oficina'] = "Host=localhost;Port=5433;Database=oficina;Username=oficina;Password=$senhaBanco"
}
if (-not $segredos['Jwt:Chave']) { $novos['Jwt:Chave'] = New-Segredo 48 }
if (-not $segredos['UsuarioInicial:Senha']) {
    $novos['UsuarioInicial:Nome'] = 'Administrador'
    $novos['UsuarioInicial:Login'] = 'admin'
    $novos['UsuarioInicial:Senha'] = New-Segredo 12
    $novos['UsuarioInicial:Perfil'] = 'Atendente'
}

if ($novos.Count -gt 0) {
    # Via entrada padrao para os valores nao aparecerem na linha de comando nem na saida.
    $novos | ConvertTo-Json | dotnet user-secrets set --project $projeto | Out-Null
    if ($LASTEXITCODE -ne 0) { throw 'Falha ao gravar os user-secrets.' }
    foreach ($chave in $novos.Keys) { $segredos[$chave] = $novos[$chave] }
}

docker compose -f (Join-Path $raiz 'docker-compose.yml') up -d --wait
if ($LASTEXITCODE -ne 0) { throw 'Falha ao subir o banco.' }

Write-Host ''
Write-Host 'Ambiente pronto. Banco: localhost:5433 (conteiner oficina-os-db).'
Write-Host "Login inicial: $($segredos['UsuarioInicial:Login'])"
if ($OcultarSenha) {
    Write-Host 'Senha inicial: oculta (consulte com: dotnet user-secrets list --project Oficina.Adapters.Web)'
}
else {
    Write-Host "Senha inicial: $($segredos['UsuarioInicial:Senha'])"
}
Write-Host 'Para iniciar a API: dotnet run --project Oficina.Adapters.Web'
Write-Host 'Dados de teste (com a API no ar): powershell -NoProfile -File scripts/carga-inicial.ps1'
