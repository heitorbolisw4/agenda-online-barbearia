import { useEffect, useState } from 'react'
import NovaReserva from './NovaReserva.jsx'
import { api, sessao, hojeEmSaoPaulo, somarDias, hora, dataPorExtenso } from '../api.js'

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
    <div className="fluxo">
      {erro && <p className="erro">{erro}</p>}

      <section className="cartao">
        <div className="quem-logou">
          <span>Olá, <b>{sessao.nome()}</b></span>
          <span className="opcoes">
            {/* Atalho só para o dono. A API barra o resto com 403 de qualquer jeito. */}
            {sessao.papel() === 'Proprietario' && <a className="botao" href="#/gestao">Gestão</a>}
            <button onClick={() => sessao.sair()}>Sair</button>
          </span>
        </div>
        {/* Uma linha só: setas do dia, "Hoje" e "+ Reserva". No celular quebra em duas. */}
        <div className="barra-dia">
          <div className="dia">
            <button aria-label="Dia anterior" onClick={() => setData(somarDias(data, -1))}>◀</button>
            <span>{dataPorExtenso(data)}</span>
            <button aria-label="Próximo dia" onClick={() => setData(somarDias(data, 1))}>▶</button>
          </div>
          <div className="opcoes">
            {/* Já está em hoje: botão apagado, para o barbeiro saber onde está. */}
            <button onClick={() => setData(hojeEmSaoPaulo())} disabled={data === hojeEmSaoPaulo()}>Hoje</button>
            <button className="principal" onClick={() => setNovaAberta(true)}>+ Reserva</button>
          </div>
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
              <span className="horario">{hora(a.inicio)}–{hora(a.fim)}</span>
              <span className="quem">
                <b>{a.clienteNome}</b> · {a.servicoNome}
                <a className="mudo" href={`https://wa.me/55${a.clienteTelefone.replace(/\D/g, '')}`} target="_blank" rel="noreferrer">
                  {a.clienteTelefone}
                </a>
                {a.motivoCancelamento && <span className="motivo"><span>Motivo: {a.motivoCancelamento}</span></span>}
              </span>
              <span className="status">{a.status}</span>
              {/* Um span só: a linha da agenda tem 4 colunas e os botões dividem a última. */}
              <span className="acoes">
                {podeConcluir(a) && <button onClick={() => concluir(a)}>Concluir</button>}
                {a.status === 'Confirmado' && <button onClick={() => cancelar(a)}>Cancelar</button>}
              </span>
            </li>
          ))}
        </ul>
      </section>
    </div>
  )
}
