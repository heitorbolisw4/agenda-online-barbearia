import { useEffect, useState } from 'react'
import NovaReserva from './NovaReserva.jsx'
import { api, sessao, hojeEmSaoPaulo, somarDias, hora, dataPorExtenso } from '../api.js'
import { mascaraTelefone } from '../publica/validacao.js'

// Balão de conversa no estilo do WhatsApp, em SVG para não depender de biblioteca de ícones.
function IconeWhatsApp() {
  return (
    <svg viewBox="0 0 24 24" width="18" height="18" aria-hidden="true" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
      <path d="M3.5 20.5l1.3-4A8.5 8.5 0 1 1 8 19.6z" />
      <path d="M9 8.5c0 3.5 2.5 6.5 6.5 6.5l1-1.5-2-1-1 1c-1.3-.5-2.5-1.7-3-3l1-1-1-2z" fill="currentColor" stroke="none" />
    </svg>
  )
}

// A API manda o nome interno do enum (StatusAgendamento). Aqui vira texto com acento.
const STATUS = {
  Confirmado: 'Confirmado',
  EmAtendimento: 'Em atendimento',
  Concluido: 'Concluído',
  Cancelado: 'Cancelado',
  NaoCompareceu: 'Não compareceu',
}

// Painel do barbeiro: agenda de um dia, com opção de concluir ou cancelar.
// Só aparece depois do login. A API descobre o barbeiro pelo token, não pela tela.
export default function AgendaDoDia() {
  const [data, setData] = useState(hojeEmSaoPaulo())
  const [agenda, setAgenda] = useState(null)
  const [erro, setErro] = useState('')
  const [novaAberta, setNovaAberta] = useState(false)

  const [versao, setVersao] = useState(0)
  const carregar = () => setVersao((v) => v + 1)

  useEffect(() => {
    // Se o usuário trocar de dia rápido, ignora a resposta da busca antiga.
    let ignorar = false
    setAgenda(null)
    api.minhaAgenda(data)
      .then((a) => { if (!ignorar) setAgenda(a) })
      .catch((e) => setErro(e.message))
    return () => { ignorar = true }
  }, [data, versao])

  async function cancelar(item) {
    // Motivo obrigatório (RF-20). null = barbeiro desistiu de cancelar.
    const motivo = window.prompt(`Motivo do cancelamento de ${item.servicoNome} de ${item.clienteNome} às ${hora(item.inicio)}:`)
    if (motivo === null) return
    if (!motivo.trim()) {
      setErro('Informe o motivo do cancelamento.')
      return
    }
    setErro('')
    try {
      await api.cancelar(item.id, motivo.trim())
      carregar()
    } catch (e) {
      setErro(e.message)
    }
  }

  async function concluir(item) {
    if (!window.confirm(`Concluir ${item.servicoNome} de ${item.clienteNome} às ${hora(item.inicio)}?`)) return
    setErro('')
    try {
      await api.concluir(item.id)
      carregar()
    } catch (e) {
      setErro(e.message)
    }
  }

  // Mesma regra do Domain: só conclui o que está Confirmado ou EmAtendimento.
  const podeConcluir = (a) => a.status === 'Confirmado' || a.status === 'EmAtendimento'

  const ativos = agenda?.filter((a) => a.status !== 'Cancelado').length ?? 0

  return (
    <div className="fluxo painel">
      {erro && <p className="erro">{erro}</p>}

      <section className="cartao">
        {/* Linha de cima: saudação à esquerda, todos os botões juntos à direita. No celular quebra. */}
        <div className="quem-logou">
          <span>Olá, <b>{sessao.nome()}</b></span>
          <span className="opcoes">
            {/* Já está em hoje: botão apagado, para o barbeiro saber onde está. */}
            <button onClick={() => setData(hojeEmSaoPaulo())} disabled={data === hojeEmSaoPaulo()}>Hoje</button>
            <button className="principal" onClick={() => setNovaAberta(true)}>+ Reserva</button>
            {/* Atalho só para o dono. A API barra o resto com 403 de qualquer jeito. */}
            {sessao.papel() === 'Proprietario' && <a className="botao" href="#/gestao">Gestão</a>}
            <button onClick={() => sessao.sair()}>Sair</button>
          </span>
        </div>
        <div className="dia">
          <button aria-label="Dia anterior" onClick={() => setData(somarDias(data, -1))}>◀</button>
          <span>{dataPorExtenso(data)}</span>
          <button aria-label="Próximo dia" onClick={() => setData(somarDias(data, 1))}>▶</button>
        </div>
      </section>

      {/* Pop-up por cima da agenda. Fechar (ou Esc) desmonta o formulário e limpa os campos. */}
      {novaAberta && (
        <NovaReserva
          data={data}
          aoCriar={() => { setNovaAberta(false); carregar() }}
          aoFechar={() => setNovaAberta(false)}
        />
      )}

      <section className="cartao">
        <h2>Agenda {agenda && <span className="mudo">· {ativos} atendimento(s)</span>}</h2>
        {agenda === null && <p className="mudo">Carregando…</p>}
        {agenda?.length === 0 && <p className="mudo">Nenhuma reserva neste dia.</p>}
        <ul className="agenda">
          {agenda?.map((a) => (
            <li key={a.id} className={a.status === 'Cancelado' ? 'cancelado' : ''}>
              {/* Coluna 1: horário (com status), nome · serviço, telefone. */}
              <div className="info">
                <span className="horario">{hora(a.inicio)}–{hora(a.fim)} <span className="status">{STATUS[a.status] ?? a.status}</span></span>
                <span className="quem"><b>{a.clienteNome}</b> <span className="servico">{a.servicoNome}</span></span>
                <span className="mudo">{mascaraTelefone(a.clienteTelefone)}</span>
                {a.motivoCancelamento && <span className="motivo"><span>Motivo: {a.motivoCancelamento}</span></span>}
              </div>
              {/* Coluna 2: ações. Desktop em linha; celular empilhado, só ícone (o nome vai no aria-label). */}
              <div className="acoes">
                {podeConcluir(a) && (
                  <button onClick={() => concluir(a)} aria-label="Concluir" title="Concluir">
                    <span className="icone" aria-hidden="true">✓</span><span className="rotulo">Concluir</span>
                  </button>
                )}
                {a.status === 'Confirmado' && (
                  <button onClick={() => cancelar(a)} aria-label="Cancelar" title="Cancelar">
                    <span className="icone" aria-hidden="true">✕</span><span className="rotulo">Cancelar</span>
                  </button>
                )}
                <a className="botao whatsapp" href={`https://wa.me/55${a.clienteTelefone.replace(/\D/g, '')}`}
                  target="_blank" rel="noreferrer" aria-label={`WhatsApp de ${a.clienteNome}`} title="WhatsApp">
                  <IconeWhatsApp />
                </a>
              </div>
            </li>
          ))}
        </ul>
      </section>
    </div>
  )
}
