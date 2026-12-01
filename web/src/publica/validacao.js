// Mesmas regras do back (Agendamento.NormalizarNome / NormalizarTelefone).
// O front só ajuda o cliente a digitar certo. Quem garante a regra é a API.

export const NOME_MAX = 50

// Deixa passar só letra (com acento), espaço, apóstrofo e hífen.
export function filtrarNome(valor) {
  return valor.replace(/[^\p{L} '’-]/gu, '').slice(0, NOME_MAX)
}

// Guarda só os dígitos (no máximo 11) e mostra como (34) 99999-9999.
export function mascaraTelefone(valor) {
  let d = valor.replace(/\D/g, '')
  // Colou ou o navegador preencheu com +55: tira o código do país.
  if (d.length > 11 && d.startsWith('55')) d = d.slice(2)
  d = d.slice(0, 11)
  if (d.length <= 2) return d.length ? `(${d}` : ''
  if (d.length <= 6) return `(${d.slice(0, 2)}) ${d.slice(2)}`
  // Fixo tem 10 dígitos (4 + 4), celular tem 11 (5 + 4).
  const meio = d.length === 11 ? 7 : 6
  return `(${d.slice(0, 2)}) ${d.slice(2, meio)}-${d.slice(meio)}`
}

// Devolve a mensagem de erro, ou '' se estiver tudo certo.
export function validarDados(nome, telefone) {
  if (nome.trim().replace(/\s+/g, ' ').length < 2) return 'Digite seu nome.'
  const digitos = telefone.replace(/\D/g, '').length
  if (digitos < 10) return 'Digite o celular com DDD. Exemplo: (34) 99999-9999.'
  return ''
}
