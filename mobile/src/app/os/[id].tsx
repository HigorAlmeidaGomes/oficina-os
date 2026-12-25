import { useQuery } from '@tanstack/react-query';
import { Stack, useLocalSearchParams } from 'expo-router';
import { useState } from 'react';
import { View } from 'react-native';

import { Chips } from '@/components/Chips';
import { Aviso, Carregando, FalhaCarregamento } from '@/components/Estados';
import { Formulario } from '@/components/Formulario';
import { ChecklistTab } from '@/components/os/ChecklistTab';
import { FotosTab } from '@/components/os/FotosTab';
import { ItensTab } from '@/components/os/ItensTab';
import { ResumoTab } from '@/components/os/ResumoTab';
import { StatusBadge } from '@/components/StatusBadge';
import { chaves } from '@/services/chaves';
import { obterOrdem } from '@/services/osService';
import { useCores } from '@/theme';
import { interpretarErro } from '@/utils/problemDetails';

/**
 * Abas da tela de OS.
 */
type Aba = 'resumo' | 'checklist' | 'itens' | 'fotos';

/**
 * Abas exibidas na tela da OS, com o rótulo de cada uma.
 */
const ABAS: { valor: Aba; rotulo: string }[] = [
  { valor: 'resumo', rotulo: 'Resumo' },
  { valor: 'checklist', rotulo: 'Checklist' },
  { valor: 'itens', rotulo: 'Peças/Serviços' },
  { valor: 'fotos', rotulo: 'Fotos' },
];

/**
 * Tela de detalhe da OS: status e a aba escolhida (resumo, checklist, itens ou fotos).
 *
 * @returns View com os chips de abas e o conteúdo da aba.
 */
export default function DetalheOS() {
  const { id } = useLocalSearchParams<{ id: string }>();
  const cores = useCores();
  const [aba, setAba] = useState<Aba>('resumo');
  const [rascunho, setRascunho] = useState<string | null>(null);
  const consulta = useQuery({ queryKey: chaves.os.detalhe(id), queryFn: () => obterOrdem(id) });

  if (consulta.isPending) return <Carregando />;
  if (!consulta.data) return <FalhaCarregamento erro={consulta.error} onTentar={() => void consulta.refetch()} />;
  const ordem = consulta.data;

  return (
    <View style={{ flex: 1, backgroundColor: cores.fundo }}>
      <Stack.Screen options={{ title: `OS ${ordem.numeroSequencial}` }} />
      <Chips papel="tab" opcoes={ABAS} selecionado={aba} onSelecionar={setAba} />
      <Formulario>
        {consulta.error ? <Aviso erro mensagem={interpretarErro(consulta.error).mensagem} /> : null}
        <StatusBadge status={ordem.status} />
        {aba === 'resumo' ? <ResumoTab ordem={ordem} rascunho={rascunho} onRascunho={setRascunho} /> : null}
        {aba === 'checklist' ? <ChecklistTab itens={ordem.checklist} /> : null}
        {aba === 'itens' ? <ItensTab ordem={ordem} /> : null}
        {aba === 'fotos' ? <FotosTab fotos={ordem.fotos} /> : null}
      </Formulario>
    </View>
  );
}
