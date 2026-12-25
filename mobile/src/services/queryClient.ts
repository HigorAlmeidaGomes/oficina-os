import { focusManager, QueryClient } from '@tanstack/react-query';
import { isAxiosError } from 'axios';
import { AppState } from 'react-native';

import { sessao } from './api';

/**
 * Cliente do TanStack Query compartilhado pelo app. Cache de 30 s e retry apenas para falhas passageiras.
 */
export const queryClient = new QueryClient({
  defaultOptions: {
    queries: {
      staleTime: 30_000,
      /**
       * Repete só falhas passageiras: rede ou erro do servidor, no máximo duas vezes.
       *
       * @param falhas - número de falhas até agora.
       * @param erro - erro lançado pela requisição.
       * @returns true se a consulta deve ser repetida.
       */
      retry: (falhas, erro) =>
        falhas < 2 && isAxiosError(erro) && (!erro.response || erro.response.status >= 500),
    },
  },
});

// Logout ou sessão expirada: nenhum dado fica para o próximo usuário.
sessao.assinar(() => {
  if (!sessao.obterEstado().sessao) queryClient.clear();
});

AppState.addEventListener('change', (estado) => focusManager.setFocused(estado === 'active'));
