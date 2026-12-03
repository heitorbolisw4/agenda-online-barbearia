import { useEffect, useRef, useState } from 'react'
import { api, sessao, hora, dataPorExtenso } from '../api.js'
import { filtrarNome, mascaraTelefone, validarDados, NOME_MAX } from '../publica/validacao.js'

// Reserva feita pelo barbeiro no painel (cliente ligou ou chegou na barbearia).
// Usa o dia que está aberto na agenda. A API grava com origem "Interno".
// Abre como pop-up: <dialog> nativo do navegador com showModal().
export default function NovaReserva({ data, aoCriar, aoFechar }) {
  const janela = useRef(null)
  const [servicos, setServicos] = useState([])
  const [servicoId, setServicoId] = useState('')
  const [horarios, setHorarios] = useState(null)
  const [inicio, setInicio] = useState(null)
  const [nome, setNome] = useState('')
  const [telefone, setTelefone] = useState('')
  const [enviando, setEnviando] = useState(false)
  const [erro, setErro] = useState('')
  const [versao, setVersao] = useState(0)

  // showModal() escurece o fundo, prende o foco dentro do pop-up e fecha com Esc.
  useEffect(() => {
    const dialogo = janela.current
    dialogo.showModal()
    return () => dialogo.close()
  }, [])

  useEffect(() => {
    api.servicos().then(setServicos).catch((e) => setErro(e.message))
  }, [])

  // Trocou serviço ou dia: busca de novo os horários livres do próprio barbeiro.
  useEffect(() => {
    setInicio(null)
    if (!servicoId) { setHorarios(null); return }
    let ignorar = false
    setHorarios(null)
    api.horariosLivres(sessao.id(), servicoId, data)
      .then((h) => { if (!ignorar) setHorarios(h) })
      .catch((e) => setErro(e.message))
    return () => { ignorar = true }
  }, [servicoId, data, versao])

  async function salvar(e) {
    e.preventDefault()
    if (!servicoId) { setErro('Escolha o serviço.'); return }
    if (!inicio) { setErro('Escolha o horário.'); return }
    const problema = validarDados(nome, telefone)
    if (problema) { setErro(problema); return }
    setErro('')
    setEnviando(true)
    try {
      await api.reservaInterna({ servicoId, inicio, clienteNome: nome.trim(), clienteTelefone: telefone })
      aoCriar()
    } catch (e) {
      // 409: alguém pegou o horário entre a busca e o envio. Recarrega a grade.
      setErro(e.status === 409 ? 'Esse horário acabou de ser ocupado. Escolha outro.' : e.message)
      if (e.status === 409) setVersao((v) => v + 1)
    } finally {
      setEnviando(false)
    }
  }

  return (
    // onCancel: o Esc do navegador. Avisa o pai, que desmonta o componente.
    <dialog ref={janela} className="cartao janela" onCancel={(e) => { e.preventDefault(); aoFechar() }}>
      <h2>Nova reserva <span className="mudo">· {dataPorExtenso(data)}</span></h2>
      {erro && <p className="erro">{erro}</p>}
      <form className="formulario" onSubmit={salvar}>
        <label>
          Serviço
          <select value={servicoId} onChange={(e) => setServicoId(e.target.value)}>
            <option value="">Escolha…</option>
            {servicos.map((s) => <option key={s.id} value={s.id}>{s.nome} ({s.duracaoMin} min)</option>)}
          </select>
        </label>

        {servicoId && horarios === null && <p className="mudo">Buscando horários…</p>}
        {horarios?.length === 0 && <p className="mudo">Nenhum horário livre neste dia.</p>}
        {horarios?.length > 0 && (
          <div className="grade-horarios">
            {horarios.map((h) => (
              <button type="button" key={h.inicio}
                className={inicio === h.inicio ? 'escolhido' : ''}
                onClick={() => setInicio(h.inicio)}>
                {hora(h.inicio)}
              </button>
            ))}
          </div>
        )}

        <label>
          Nome do cliente
          <input value={nome} maxLength={NOME_MAX} onChange={(e) => setNome(filtrarNome(e.target.value))} />
        </label>
        <label>
          Celular
          <input value={telefone} inputMode="tel" placeholder="(34) 99999-9999"
            onChange={(e) => setTelefone(mascaraTelefone(e.target.value))} />
        </label>

        <div className="opcoes rodape">
          <button type="button" onClick={aoFechar}>Fechar</button>
          <button type="submit" className="principal" disabled={enviando}>{enviando ? 'Salvando…' : 'Salvar reserva'}</button>
        </div>
      </form>
    </dialog>
  )
}
