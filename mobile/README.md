# Oficina OS - App (base da Sprint 2)

React Native, Expo SDK 58, TypeScript e Expo Router.

## Rodar

Na pasta `mobile`, com a API no ar (veja `../backend/README.md`):

```powershell
npm install
Copy-Item .env.example .env.local   # ajuste EXPO_PUBLIC_API_URL
npx expo start
```

| Onde o app roda | `EXPO_PUBLIC_API_URL` |
|---|---|
| Simulador iOS na mesma máquina | `http://localhost:5080` |
| Emulador Android | `http://10.0.2.2:5080` |
| Aparelho físico | `http://<IP-da-máquina>:5080` (libere a porta no firewall) |

- O Expo Go das lojas pode ainda não suportar o SDK 58. Nesse caso, use um development build (`npx expo run:android`).
- HTTP sem TLS é só para desenvolvimento. Em build de release o app exige HTTPS.
- A versão web serve apenas para conferir o bundle: a API não libera CORS e a sessão fica só em memória.

## Estrutura

| Pasta | Conteúdo |
|---|---|
| `src/app` | Rotas: login, abas (fila, nova OS, clientes), detalhe da OS e do cliente |
| `src/components` | Componentes de tela e formulários |
| `src/services` | Axios, sessão (refresh) e chamadas da API |
| `src/storage` | Sessão no SecureStore |
| `src/types` | Espelho dos DTOs da API |

## Sessão

O refresh token é de uso único. O app faz uma renovação por vez, grava o novo par antes de repetir a chamada e só
encerra a sessão quando a renovação responde 401. Falha de rede, 429 ou erro do servidor mantêm a sessão.

## Verificar

```powershell
npm run typecheck
npm run lint
npm test
npx expo-doctor
```

## Fora desta etapa

Edição do checklist, câmera e upload de fotos (Sprint 3) e fila offline (Sprint 4).
