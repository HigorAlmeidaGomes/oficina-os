<#
.SYNOPSIS
  Carga inicial de dados de teste pela API: cliente, veículo, OS, item e status EmDiagnostico.
  Pode ser repetida: o que já existe é reaproveitado.
.PARAMETER Api
  Endereço da API. Por segurança, só aceita a máquina local.
.OUTPUTS
  Resumo da OS carregada, no console.
#>
param([ValidatePattern('^http://(localhost|127\.0\.0\.1):\d+$')][string]$Api = 'http://localhost:5080')

$ErrorActionPreference = 'Stop'
$projeto = Join-Path (Split-Path -Parent $PSScriptRoot) 'Oficina.Adapters.Web'

<#
.SYNOPSIS
  Chama a API com JSON em UTF-8 e o token da sessão.
.PARAMETER Metodo
  Verbo HTTP.
.PARAMETER Rota
  Caminho a partir de /api/.
.PARAMETER Corpo
  Dados da requisição. Opcional.
.OUTPUTS
  Resposta da API convertida em objeto.
#>
function Invoke-Api([string]$Metodo, [string]$Rota, $Corpo) {
    $parametros = @{ Method = $Metodo; Uri = "$Api/api/$Rota"; Headers = $script:cabecalhos }
    if ($Corpo) {
        $parametros.ContentType = 'application/json; charset=utf-8'
        $parametros.Body = [Text.Encoding]::UTF8.GetBytes(($Corpo | ConvertTo-Json))
    }
    Invoke-RestMethod @parametros
}

$segredos = @{}
$linhas = dotnet user-secrets list --project $projeto
if ($LASTEXITCODE -ne 0) { throw 'Falha ao ler os user-secrets.' }
foreach ($linha in $linhas) {
    if ($linha -match '^(\S+) = (.*)$') { $segredos[$Matches[1]] = $Matches[2] }
}

$cabecalhos = @{}
$sessao = Invoke-Api POST 'auth/login' @{
    login = $segredos['UsuarioInicial:Login']; senha = $segredos['UsuarioInicial:Senha']
}
$cabecalhos = @{ Authorization = "Bearer $($sessao.accessToken)" }

# O veículo é procurado primeiro: se já existe, o dono dele é o cliente da carga.
$placa = 'XYZ2E45'
$veiculo = (Invoke-Api GET "veiculos?busca=$placa").itens | Where-Object placaOuSerie -eq $placa
if (-not $veiculo) {
    $documento = '52998224725'
    $cliente = (Invoke-Api GET "clientes?busca=$documento").itens | Where-Object documento -eq $documento
    if (-not $cliente) {
        $cliente = Invoke-Api POST 'clientes' @{
            nome = 'João da Silva'; telefone = '(62) 99999-0000'; documento = $documento
        }
    }
    $veiculo = Invoke-Api POST 'veiculos' @{
        clienteId = $cliente.id; marca = 'Fiat'; modelo = 'Uno'; placaOuSerie = $placa; ano = 2020; quilometragem = 45000
    }
}

$resumo = (Invoke-Api GET "os?busca=$placa").itens | Select-Object -First 1
if ($resumo) { $os = Invoke-Api GET "os/$($resumo.id)" }
else {
    $os = Invoke-Api POST 'os' @{
        clienteId = $veiculo.clienteId; veiculoId = $veiculo.id; relatoCliente = 'Barulho ao frear'
    }
}

# Completa uma carga interrompida; uma OS que já avançou não é alterada.
if ($os.status -eq 'Aberta') {
    if (-not $os.itens) {
        $null = Invoke-Api POST "os/$($os.id)/itens" @{
            tipo = 'Peca'; descricao = 'Pastilha de freio'; quantidade = 2; valorUnitario = 90.5
        }
    }
    $null = Invoke-Api PATCH "os/$($os.id)/status" @{ status = 'EmDiagnostico' }
    $os = Invoke-Api GET "os/$($os.id)"
}

Write-Host "Carga pronta: OS $($os.numeroSequencial), $($os.cliente.nome), $placa, $($os.status), total $($os.valorTotal)"
