import * as SecureStore from 'expo-secure-store';
import { Platform } from 'react-native';

import type { AutenticacaoResponse } from '@/types/api';

/**
 * Contrato de armazenamento seguro do par de tokens. No aparelho usa o SecureStore; na web, a memória.
 */
export interface ArmazenamentoSessao {
  /**
   * Lê a sessão salva.
   *
   * @returns Promise com a sessão salva, ou null se não houver.
   */
  ler(): Promise<AutenticacaoResponse | null>;
  /**
   * Grava a sessão, substituindo a anterior.
   *
   * @param sessao - par de tokens a gravar.
   */
  gravar(sessao: AutenticacaoResponse): Promise<void>;
  /**
   * Apaga a sessão salva.
   */
  apagar(): Promise<void>;
}

/**
 * Chave única sob a qual a sessão é guardada.
 */
const CHAVE = 'oficina.sessao';

// O SecureStore não existe na web. Ali a sessão fica só em memória, para não gravar tokens no navegador.
let memoria: string | null = null;
const web = Platform.OS === 'web';

/**
 * Armazenamento de sessão usado pelo app.
 */
export const sessaoStorage: ArmazenamentoSessao = {
  /**
   * Lê a sessão salva. Na web, devolve a cópia em memória.
   *
   * @returns Promise com a sessão salva, ou null se não houver.
   */
  async ler() {
    const texto = web ? memoria : await SecureStore.getItemAsync(CHAVE);
    return texto ? (JSON.parse(texto) as AutenticacaoResponse) : null;
  },
  /**
   * Grava a sessão em um único registro: o par access/refresh nunca fica pela metade.
   *
   * @param sessao - par de tokens a gravar.
   */
  async gravar(sessao) {
    const texto = JSON.stringify(sessao);
    if (web) memoria = texto;
    else await SecureStore.setItemAsync(CHAVE, texto);
  },
  /**
   * Apaga a sessão salva.
   */
  async apagar() {
    if (web) memoria = null;
    else await SecureStore.deleteItemAsync(CHAVE);
  },
};
