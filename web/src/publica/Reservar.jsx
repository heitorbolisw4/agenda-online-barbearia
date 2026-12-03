import { useEffect, useState } from 'react'
import { filtrarNome, mascaraTelefone, validarDados, NOME_MAX } from './validacao.js'
import { api, hojeEmSaoPaulo, somarDias, hora, dataPorExtenso, linkDaReserva } from '../api.js'

// Reserva em etapas: uma pergunta por tela. Escolheu, avança.
const ETAPAS = ['servico', 'barbeiro', 'dia', 'horario', 'dados']
const TITULOS = {
  servico: 'Qual serviço?',
  barbeiro: 'Com qual barbeiro?',
  dia: 'Que dia?',
  horario: 'Que horário?',
  dados: 'Seus dados',
}
const DIAS_VISIVEIS = 14
const PERIODOS = [
  { nome: 'Manhã', de: 0, ate: 12 },
  { nome: 'Tarde', de: 12, ate: 18 },
  { nome: 'Noite', de: 18, ate: 24 },
]

// Quebra "2026-11-19" em 3 pedaços para o cartão do dia: QUI / 19 / nov.
// Hoje e amanhã ganham nome próprio, para o cliente não fazer conta.
function partesDoDia(data, hoje) {
  const d = new Date(data + 'T12:00:00Z')
  const formatar = (opcoes) => new Intl.DateTimeFormat('pt-BR', { timeZone: 'UTC', ...opcoes })
    .format(d).replace('.', '')
  let semana = formatar({ weekday: 'short' }).toUpperCase()
  if (data === hoje) semana = 'HOJE'
  else if (data === somarDias(hoje, 1)) semana = 'AMANHÃ'
  return { semana, numero: formatar({ day: '2-digit' }), mes: formatar({ month: 'short' }) }
}

// O link é a única chave da reserva: quem tem o link vê e cancela. Por isso o aviso.
function LinkPrivado({ link, copiado, aoCopiar }) {
  async function copiar() {
    try { await navigator.clipboard.writeText(link); aoCopiar(true) } catch { aoCopiar(false) }
  }
  return (
    <div className="link-privado">
      <p><b>Guarde este link.</b> Com ele você vê e cancela sua reserva, sem senha.</p>
      <input readOnly value={link} aria-label="Link da sua reserva" onFocus={(e) => e.target.select()} />
      <div className="opcoes">
        <button className="principal" onClick={copiar}>{copiado ? 'Link copiado ✔' : 'Copiar link'}</button>
        <a href={link}>Abrir minha reserva</a>
      </div>
      <p className="mudo">Não compartilhe: quem tiver o link consegue cancelar.</p>
    </div>
  )
}

export default function Reservar() {
  const [etapa, setEtapa] = useState('servico')
  const [servicos, setServicos] = useState([])
  const [profissionais, setProfissionais] = useState([])
  const [servico, setServico] = useState(null)
  const [profissional, setProfissional] = useState(null)
  const [data, setData] = useState(null)
  const [horarios, setHorarios] = useState(null)
  const [horario, setHorario] = useState(null)
  const [nome, setNome] = useState('')
  const [telefone, setTelefone] = useState('')
  const [enviando, setEnviando] = useState(false)
  const [erro, setErro] = useState('')
  const [comprovante, setComprovante] = useState(null)
  const [copiado, setCopiado] = useState(false)

  useEffect(() => {
    Promise.all([api.servicos(), api.profissionais()])
      .then(([s, p]) => { setServicos(s); setProfissionais(p) })
      .catch(() => setErro('Não foi possível falar com a API. Ela está rodando?'))
  }, [])

  // Ao chegar na etapa de horário, busca os horários livres daquele dia.
  useEffect(() => {
    if (etapa !== 'horario') return
    let ignorar = false
    setHorarios(null)
    api.horariosLivres(profissional.id, servico.id, data)
      .then((h) => { if (!ignorar) setHorarios(h) })
      .catch((e) => setErro(e.message))
    return () => { ignorar = true }
  }, [etapa, servico, profissional, data])

  const indice = ETAPAS.indexOf(etapa)
  const avancar = () => { setErro(''); setEtapa(ETAPAS[indice + 1]) }
  const voltar = () => { setErro(''); setEtapa(ETAPAS[indice - 1]) }

  async function confirmar(e) {
    e.preventDefault()
    // Confere antes de enviar, para o cliente não esperar a API dizer que está errado.
    const problema = validarDados(nome, telefone)
    if (problema) { setErro(problema); return }
    setErro('')
    setEnviando(true)
    try {
      const reserva = await api.reservar({
        profissionalId: profissional.id,
        servicoId: servico.id,
        inicio: horario.inicio,
        clienteNome: nome,
        clienteTelefone: telefone,
      })
      setComprovante(reserva)
    } catch (e) {
      if (e.status === 409) {
        // Alguém pegou o horário antes: volta para a escolha de horário.
        setHorario(null)
        setEtapa('horario')
        setErro('Alguém acabou de pegar esse horário. Escolha outro.')
      } else {
        setErro(e.message)
      }
    } finally {
      setEnviando(false)
    }
  }

  function recomecar() {
    setComprovante(null); setCopiado(false); setServico(null); setProfissional(null); setData(null); setHorario(null)
    setNome(''); setTelefone(''); setErro(''); setEtapa('servico')
  }

  if (comprovante) {
    return (
      <section className="cartao comprovante">
        <h2>Reserva confirmada ✔</h2>
        <p><b>{comprovante.servicoNome}</b> com <b>{profissional.nome}</b></p>
        <p>{dataPorExtenso(data)}, das {hora(comprovante.inicio)} às {hora(comprovante.fim)}</p>
        <p>Cliente: {comprovante.clienteNome}</p>
        <LinkPrivado link={linkDaReserva(comprovante.token)} copiado={copiado} aoCopiar={setCopiado} />
        <button onClick={recomecar}>Fazer outra reserva</button>
      </section>
    )
  }

  const hoje = hojeEmSaoPaulo()
  // A barbearia não abre no domingo: nem mostra.
  const dias = Array.from({ length: DIAS_VISIVEIS }, (_, i) => somarDias(hoje, i))
    .filter((d) => new Date(d + 'T12:00:00Z').getUTCDay() !== 0)

  return (
    <div className="fluxo">
      <div className="progresso" aria-label={`Etapa ${indice + 1} de ${ETAPAS.length}`}>
        <span className="mudo">Etapa {indice + 1} de {ETAPAS.length}</span>
        <div className="barra"><div style={{ width: `${((indice + 1) / ETAPAS.length) * 100}%` }} /></div>
      </div>

      {/* O que já foi escolhido, para o cliente não se perder. */}
      {indice > 0 && (
        <p className="escolhas">
          {servico && <span>{servico.nome}</span>}
          {indice > 1 && profissional && <span>{profissional.nome}</span>}
          {indice > 2 && data && <span>{dataPorExtenso(data)}</span>}
          {indice > 3 && horario && <span>{hora(horario.inicio)}</span>}
        </p>
      )}

      {erro && <p className="erro">{erro}</p>}

      <section className="cartao etapa" key={etapa}>
        <h2>{TITULOS[etapa]}</h2>

        {etapa === 'servico' && (
          <div className="lista">
            {servicos.map((s) => (
              <button key={s.id} onClick={() => { setServico(s); avancar() }}>
                {s.nome} <span className="mudo">{s.duracaoMin} min</span>
              </button>
            ))}
          </div>
        )}

        {etapa === 'barbeiro' && (
          <div className="lista">
            {profissionais.map((p) => (
              <button key={p.id} onClick={() => { setProfissional(p); avancar() }}>{p.nome}</button>
            ))}
          </div>
        )}

        {etapa === 'dia' && (
          <div className="grade-dias">
            {dias.map((d) => {
              const { semana, numero, mes } = partesDoDia(d, hoje)
              return (
                <button key={d} className={data === d ? 'escolhido' : ''} aria-label={dataPorExtenso(d)}
                  onClick={() => { setData(d); avancar() }}>
                  <span className="semana">{semana}</span>
                  <span className="numero">{numero}</span>
                  <span className="mes">{mes}</span>
                </button>
              )
            })}
          </div>
        )}

        {etapa === 'horario' && (
          <>
            {horarios === null && <p className="mudo">Carregando…</p>}
            {horarios?.length === 0 && <p className="mudo">Sem horários livres neste dia. Volte e escolha outro dia.</p>}
            {PERIODOS.map(({ nome, de, ate }) => {
              // A API já devolve só horários livres; aqui só separamos por período do dia.
              const doPeriodo = (horarios ?? []).filter((h) => {
                const hh = Number(hora(h.inicio).slice(0, 2))
                return hh >= de && hh < ate
              })
              if (doPeriodo.length === 0) return null
              return (
                <div key={nome} className="periodo">
                  <h3>{nome}</h3>
                  <div className="grade-horarios">
                    {doPeriodo.map((h) => (
                      <button key={h.inicio} className={horario?.inicio === h.inicio ? 'escolhido' : ''}
                        onClick={() => { setHorario(h); avancar() }}>
                        {hora(h.inicio)}
                      </button>
                    ))}
                  </div>
                </div>
              )
            })}
          </>
        )}

        {etapa === 'dados' && (
          <form onSubmit={confirmar} className="formulario">
            <label>Nome<input value={nome} onChange={(e) => { setErro(''); setNome(filtrarNome(e.target.value)) }}
              maxLength={NOME_MAX} autoComplete="name" required autoFocus /></label>
            <label>Celular (WhatsApp)<input value={telefone} onChange={(e) => { setErro(''); setTelefone(mascaraTelefone(e.target.value)) }}
              inputMode="numeric" autoComplete="tel-national" placeholder="(34) 99999-9999" required /></label>
            <p className="resumo">
              {servico.nome} com {profissional.nome}, {dataPorExtenso(data)} às {hora(horario.inicio)}
            </p>
            <button type="submit" className="principal" disabled={enviando}>
              {enviando ? 'Confirmando…' : 'Confirmar reserva'}
            </button>
          </form>
        )}
      </section>

      {indice > 0 && <button className="link" onClick={voltar}>← Voltar</button>}
    </div>
  )
}
