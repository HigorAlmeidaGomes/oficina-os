// Espelho de backend/Oficina.Application/Dtos e Oficina.Domain/Enums. JSON em camelCase, enums como string.

/**
 * Status possíveis de uma OS, na ordem do fluxo. Espelha o enum da API.
 */
export const STATUS_OS = [
  'Aberta',
  'EmDiagnostico',
  'AguardandoAprovacao',
  'EmExecucao',
  'Concluida',
  'Entregue',
  'Cancelada',
] as const;
/**
 * Status de uma OS, em formato de texto (enum da API).
 */
export type StatusOS = (typeof STATUS_OS)[number];

/**
 * Tipo de item lançado na OS: peça ou mão de obra.
 */
export type TipoItem = 'Peca' | 'MaoDeObra';
/**
 * Resultado de um item do checklist: OK, Atenção, Crítico ou Não se aplica (NA).
 */
export type StatusChecklist = 'OK' | 'Atencao' | 'Critico' | 'NA';
/**
 * Etapa da OS em que a foto foi tirada.
 */
export type EtapaFoto = 'Entrada' | 'Diagnostico' | 'Saida';
/**
 * Perfil de acesso do usuário.
 */
export type PerfilUsuario = 'Tecnico' | 'Atendente';

/**
 * Página de resultados devolvida pela API.
 */
export interface Pagina<T> {
  itens: T[];
  /**
   * Número da página atual.
   */
  pagina: number;
  tamanhoPagina: number;
  /**
   * Quantidade total de registros em todas as páginas.
   */
  total: number;
}

/**
 * Corpo do pedido de login.
 */
export interface LoginRequest {
  login: string;
  senha: string;
}

/**
 * Corpo do pedido de renovação de sessão.
 */
export interface RefreshRequest {
  refreshToken: string;
}

/**
 * Usuário autenticado.
 */
export interface Usuario {
  id: string;
  nome: string;
  login: string;
  perfil: PerfilUsuario;
}

/**
 * Resposta de login e de renovação: par de tokens e dados do usuário.
 */
export interface AutenticacaoResponse {
  accessToken: string;
  /**
   * Validade do access token, em ISO 8601.
   */
  accessTokenExpiraEm: string;
  refreshToken: string;
  /**
   * Validade do refresh token, em ISO 8601.
   */
  refreshTokenExpiraEm: string;
  usuario: Usuario;
}

/**
 * Dados para cadastrar um cliente.
 */
export interface ClienteRequest {
  nome: string;
  telefone: string;
  documento: string;
}

/**
 * Cliente cadastrado, com identificador e data de criação.
 */
export interface Cliente extends ClienteRequest {
  id: string;
  criadoEm: string;
}

/**
 * Dados para cadastrar um veículo.
 */
export interface VeiculoRequest {
  clienteId: string;
  modelo: string;
  marca: string;
  /**
   * Placa ou número de série do veículo.
   */
  placaOuSerie: string;
  /**
   * Ano de fabricação. Opcional: null quando não informado.
   */
  ano: number | null;
  /**
   * Quilometragem atual. Opcional: null quando não informada.
   */
  quilometragem: number | null;
}

/**
 * Veículo cadastrado, com identificador.
 */
export interface Veiculo extends VeiculoRequest {
  id: string;
}

/**
 * Dados para abrir uma OS.
 */
export interface AbrirOrdemRequest {
  clienteId: string;
  veiculoId: string;
  relatoCliente: string;
  /**
   * Data prevista de entrega, em ISO 8601. Null quando não definida.
   */
  previsaoEntrega: string | null;
}

/**
 * PUT é substituição completa: campo omitido é apagado. Por isso todos são obrigatórios aqui.
 */
export interface AtualizarOrdemRequest {
  relatoCliente: string;
  diagnosticoTecnico: string | null;
  previsaoEntrega: string | null;
}

/**
 * Dados para lançar um item na OS.
 */
export interface AdicionarItemRequest {
  tipo: TipoItem;
  descricao: string;
  quantidade: number;
  valorUnitario: number;
}

/**
 * Corpo do pedido de alteração de status.
 */
export interface AlterarStatusRequest {
  status: StatusOS;
}

/**
 * Item lançado na OS, peça ou mão de obra.
 */
export interface Item extends AdicionarItemRequest {
  id: string;
  /**
   * Valor do item: quantidade multiplicada pelo valor unitário.
   */
  subtotal: number;
}

/**
 * Resposta ao adicionar um item: o item criado e o valor total atualizado da OS.
 */
export interface ItemAdicionadoResponse {
  item: Item;
  valorTotal: number;
}

/**
 * Item do checklist de entrada do veículo.
 */
export interface ChecklistItem {
  id: string;
  categoria: string;
  descricao: string;
  status: StatusChecklist;
  /**
   * Observação livre sobre o item. Null quando não há observação.
   */
  observacao: string | null;
}

/**
 * Foto anexada à OS.
 */
export interface Foto {
  id: string;
  /**
   * Endereço do arquivo da foto no armazenamento.
   */
  urlArquivo: string;
  etapa: EtapaFoto;
  legenda: string | null;
}

/**
 * Resumo de uma OS, usado nas listagens.
 */
export interface OrdemResumo {
  id: string;
  /**
   * Número sequencial da OS, exibido ao usuário.
   */
  numeroSequencial: number;
  status: StatusOS;
  relatoCliente: string;
  clienteId: string;
  clienteNome: string;
  veiculoId: string;
  marca: string;
  modelo: string;
  placaOuSerie: string;
  valorTotal: number;
  previsaoEntrega: string | null;
  criadoEm: string;
}

/**
 * Detalhe completo de uma OS, com itens, checklist e fotos.
 */
export interface OrdemDetalhe {
  id: string;
  numeroSequencial: number;
  status: StatusOS;
  /**
   * Status para os quais a OS pode ir agora. Define quais botões de ação aparecem; a decisão é da API.
   */
  proximosStatus: StatusOS[];
  relatoCliente: string;
  diagnosticoTecnico: string | null;
  previsaoEntrega: string | null;
  criadoEm: string;
  atualizadoEm: string;
  valorTotal: number;
  cliente: Cliente;
  veiculo: Veiculo;
  itens: Item[];
  checklist: ChecklistItem[];
  fotos: Foto[];
}
