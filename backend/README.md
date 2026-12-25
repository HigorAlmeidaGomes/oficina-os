# Oficina OS - Backend (Sprint 1)

API REST em .NET 8 (arquitetura hexagonal) com PostgreSQL.

## Estrutura

| Projeto | Papel |
|---|---|
| `Oficina.Domain` | Entidades, value objects, regras de status e portas. Sem dependências. |
| `Oficina.Application` | Casos de uso e DTOs. Depende só do Domain. |
| `Oficina.Adapters.Data` | EF Core, PostgreSQL, repositórios e migrations. |
| `Oficina.Adapters.Storage` | Armazenamento local de fotos (ainda sem endpoint). |
| `Oficina.Adapters.Web` | API, JWT, Swagger e composição. |
| `tests/` | Testes de domínio e de integração. |

Convenções: um tipo por arquivo, com o nome do tipo. Código comum vai para a pasta `Helpers` do projeto, em classes estáticas `XxxHelper`, um assunto por arquivo.

## Pré-requisitos

- SDK .NET 9 (compila para `net8.0`) e runtime ASP.NET Core 8
- Docker

## Rodar

Na pasta `backend`:

```powershell
powershell -NoProfile -File scripts/setup-dev.ps1   # segredos locais e banco na porta 5433
dotnet run --project Oficina.Adapters.Web
powershell -NoProfile -File scripts/carga-inicial.ps1   # opcional: dados de teste, em outro terminal, com a API no ar
```

- API: `http://localhost:5080` (escuta em `0.0.0.0`; no celular use `http://<IP-da-máquina>:5080` e libere a porta no firewall)
- Swagger (só em Development): `http://localhost:5080/swagger`
- Saúde: `http://localhost:5080/health`

O script mostra o login inicial. Para consultá-lo depois: `dotnet user-secrets list --project Oficina.Adapters.Web`.

Banco: `docker stop oficina-os-db` para parar e `docker start oficina-os-db` para religar. Os dados ficam no volume `oficina-os_oficina-os-db-data`.

## Configuração

Segredos vêm de user-secrets (desenvolvimento) ou variáveis de ambiente; nunca de arquivos do repositório. Exceção: a senha do banco local (`oficina`), fixa no `docker-compose.yml` só para testes. A API não sobe sem os dois primeiros.

| Chave | Variável de ambiente | Observação |
|---|---|---|
| `ConnectionStrings:Oficina` | `ConnectionStrings__Oficina` | obrigatória |
| `Jwt:Chave` | `Jwt__Chave` | obrigatória, mínimo de 32 bytes |
| `UsuarioInicial:Login`, `:Senha`, `:Nome`, `:Perfil` | `UsuarioInicial__*` | opcional; cria o usuário se ainda não existir. `Perfil`: `Tecnico` ou `Atendente` |

Fora de desenvolvimento, publique atrás de HTTPS.

## Limites e segurança

- Login: 5 tentativas por minuto por IP (`RateLimit:LoginPorMinuto`). Refresh: 30 por minuto por IP (`RateLimit:RefreshPorMinuto`).
- Corpo da requisição: 4096 bytes em `/api/auth/*` e 256 KB nas demais rotas (`413` acima disso).
- O refresh token é de uso único. Reapresentar um token já usado revoga a sessão inteira.
- Documento do cliente: CPF, CNPJ numérico ou CNPJ alfanumérico, gravado sem máscara e em maiúsculas.

## Testar

```powershell
dotnet test
```

Os testes de integração criam um PostgreSQL temporário com Testcontainers (exige Docker) e não usam o banco da porta 5433. Os testes de limite de corpo sobem a API em um processo separado, em porta livre.

## Migrations

Em `Development`, a API aplica as migrations ao iniciar. Nos demais ambientes, aplique por comando.

```powershell
dotnet tool restore
dotnet ef migrations add NomeDaMigration --project Oficina.Adapters.Data --startup-project Oficina.Adapters.Web
dotnet ef database update --project Oficina.Adapters.Data --startup-project Oficina.Adapters.Web
```

## Status da OS

`Aberta → EmDiagnostico → AguardandoAprovacao → EmExecucao → Concluida → Entregue`, uma etapa por vez e sem retrocesso. `Cancelada` é possível até `EmExecucao`. `EmExecucao` exige ao menos um item. O detalhe da OS traz `proximosStatus`.
