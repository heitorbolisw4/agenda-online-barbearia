import { useEffect, useState } from 'react'
import { api, hora, dataPorExtenso, diaEmSaoPaulo } from '../api.js'

const SITUACAO = {
  Confirmado: 'Confirmada',
  EmAtendimento: 'Em atendimento',
  Concluido: 'Atendimento concluído',
  Cancelado: 'Cancelada',
}

// Tela do link privado (/#/reserva/<token>). Sem login: o token na URL é a chave.
// Quem decide se pode cancelar é a API (podeCancelar); a tela só segue.
export default function MinhaReserva({ token }) {
  const [reserva, setReserva] = useState(null)
  const [barbeiro, setBarbeiro] = useState('')
  const [erro, setErro] = useState('')
  const [naoAchou, setNaoAchou] = useState(false)
  const [confirmando, setConfirmando] = useState(false)
  const [enviando, setEnviando] = useState(false)

  useEffect(() => {
    let ignorar = false
    api.reservaPorLink(token)
      .then((r) => { if (!ignorar) setReserva(r) })
      .catch((e) => { if (ignorar) return; if (e.status === 404) setNaoAchou(true); else setErro(e.message) })
    return () => { ignorar = true }
  }, [token])

  // Nome do barbeiro: a lista pública já existe; se ele saiu da lista, a tela só omite o nome.
  const profissionalId = reserva?.profissionalId
  useEffect(() => {
    if (!profissionalId) return
    let ignorar = false
    api.profissionais()
      .then((lista) => { if (!ignorar) setBarbeiro(lista.find((p) => p.id === profissionalId)?.nome ?? '') })
      .catch(() => {})
    return () => { ignorar = true }
  }, [profissionalId])

  async function cancelar() {
    setErro('')
    setEnviando(true)
    try {
      setReserva(await api.cancelarPorLink(token))
      setConfirmando(false)
    } catch (e) {
      setErro(e.message)
    } finally {
      setEnviando(false)
    }
  }

  if (naoAchou) {
    return (
      <section className="cartao minha-reserva">
        <h2>Reserva não encontrada</h2>
        <p className="mudo">Confira se o link está completo. Se o problema continuar, fale com a barbearia.</p>
        <a href="#/">Fazer uma reserva</a>
      </section>
    )
  }

  if (!reserva) {
    return (
      <section className="cartao minha-reserva">
        {erro ? <p className="erro">{erro}</p> : <p className="mudo">Carregando…</p>}
      </section>
    )
  }

  const cancelada = reserva.status === 'Cancelado'

  return (
    <section className="cartao minha-reserva comprovante">
      <h2>Sua reserva</h2>
      <p className={`situacao ${cancelada ? 'cancelado' : ''}`}>{SITUACAO[reserva.status] ?? reserva.status}</p>
      <p><b>{reserva.servicoNome}</b>{barbeiro && <> com <b>{barbeiro}</b></>}</p>
      <p>{dataPorExtenso(diaEmSaoPaulo(reserva.inicio))}, das {hora(reserva.inicio)} às {hora(reserva.fim)}</p>
      <p>Cliente: {reserva.clienteNome}</p>
      {cancelada && reserva.motivoCancelamento && <p className="mudo">Motivo: {reserva.motivoCancelamento}</p>}

      {erro && <p className="erro">{erro}</p>}

      {reserva.podeCancelar && !confirmando && (
        <button onClick={() => setConfirmando(true)}>Cancelar reserva</button>
      )}
      {/* Confirmação em dois toques, sem janela do navegador: cancelar não tem volta. */}
      {reserva.podeCancelar && confirmando && <p><b>Cancelar mesmo?</b> Não dá para desfazer.</p>}
      {reserva.podeCancelar && confirmando && (
        <div className="opcoes">
          <button className="principal" onClick={cancelar} disabled={enviando}>
            {enviando ? 'Cancelando…' : 'Sim, cancelar'}
          </button>
          <button className="link" onClick={() => setConfirmando(false)} disabled={enviando}>Manter reserva</button>
        </div>
      )}
      {reserva.status === 'Confirmado' && !reserva.podeCancelar && (
        <p className="mudo">O horário já passou. Para mudar algo, fale com a barbearia.</p>
      )}

      <a href="#/">Fazer outra reserva</a>
    </section>
  )
}
