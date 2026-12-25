# Oficina OS

Sistema para oficinas gerenciarem ordens de serviço (OS), da abertura à entrega do veículo. Reúne uma API REST em .NET e um aplicativo mobile em React Native.

> Em desenvolvimento. O [andamento](#andamento) mostra o que já funciona.

## Funcionalidades

- Cadastro de clientes, com validação de CPF e CNPJ (inclusive o alfanumérico)
- Cadastro de veículos e equipamentos, por placa ou número de série
- Abertura e acompanhamento de OS, com relato do cliente, diagnóstico e previsão de entrega
- Peças e serviços na OS, com o total calculado na API
- Fluxo de status controlado, sem pular etapas
- Login com JWT e renovação de sessão

## Tecnologias

| Parte | Principais ferramentas |
|---|---|
| API | .NET 8, ASP.NET Core, Entity Framework Core, PostgreSQL 16, Swagger |
| Mobile | React Native, Expo SDK 58, TypeScript, Expo Router, TanStack Query, Axios |
| Testes | xUnit, Testcontainers, Jest, Testing Library |
| Ambiente | Docker Compose |

## Arquitetura

A API segue a arquitetura hexagonal: as regras de negócio ficam no domínio, sem depender de banco ou framework.

```mermaid
flowchart LR
    App[App mobile] -->|HTTP e JWT| Web[Adapters.Web]
    Web --> Application
    Web --> Data[Adapters.Data]
    Web --> Storage[Adapters.Storage]
    Application --> Domain
    Data --> Domain
    Storage --> Domain
    Data --> Banco[(PostgreSQL)]
```

```
oficina-os/
├── backend/   API, domínio, persistência e testes
└── mobile/    aplicativo Expo
```

### Fluxo da OS

```mermaid
stateDiagram-v2
    [*] --> Aberta
    Aberta --> EmDiagnostico
    EmDiagnostico --> AguardandoAprovacao
    AguardandoAprovacao --> EmExecucao
    EmExecucao --> Concluida
    Concluida --> Entregue
    Entregue --> [*]
    Aberta --> Cancelada
    EmDiagnostico --> Cancelada
    AguardandoAprovacao --> Cancelada
    EmExecucao --> Cancelada
    Cancelada --> [*]
```

A OS só entra em execução com ao menos um item. Depois de concluída, entregue ou cancelada, seus dados e itens não mudam mais.

### Decisões técnicas

- **Regras em um só lugar:** a API informa os próximos status possíveis, e o app não replica a regra.
- **Refresh token de uso único:** reapresentar um token já usado revoga a sessão inteira.
- **Proteção da API:** limite de tentativas de login, limite de tamanho das requisições e erros no formato ProblemDetails.
- **Testes com banco real:** a integração cria um PostgreSQL temporário em contêiner.

## Como rodar

Requisitos: SDK do .NET 9, runtime do ASP.NET Core 8, Docker e Node.js. Os scripts são para PowerShell.

### API

```powershell
cd backend
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/setup-dev.ps1
dotnet run --project Oficina.Adapters.Web
```

O primeiro script gera os segredos locais, sobe o banco e mostra o login inicial. A documentação da API fica em `http://localhost:5080/swagger`.

Para cadastrar dados de exemplo, com a API no ar, rode em outro terminal, dentro de `backend`:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/carga-inicial.ps1
```

### App

```powershell
cd mobile
npm install
Copy-Item .env.example .env.local
npx expo start
```

Ajuste `EXPO_PUBLIC_API_URL` no `.env.local` conforme o aparelho ou emulador.

Mais detalhes no [README da API](backend/README.md) e no [README do app](mobile/README.md).

## Testes

```powershell
# em backend (a integração exige o Docker aberto)
dotnet test

# em mobile
npm run typecheck
npm run lint
npm test
```

## Andamento

- [x] API: autenticação, clientes, veículos e ordens de serviço
- [x] Base do app: login, fila de OS, abertura e detalhe da OS, clientes e veículos
- [ ] Validação do app em aparelho ou emulador
- [ ] Checklist e fotos do veículo
- [ ] Uso offline com sincronização
- [ ] Orçamento em PDF e envio por WhatsApp

A senha do banco no `docker-compose.yml` serve apenas para o ambiente local.

## Autor

Higor Almeida Gomes · [GitHub](https://github.com/HigorAlmeidaGomes)
