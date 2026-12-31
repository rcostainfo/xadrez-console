// Gera problemas.csv.gz com uma amostra do banco aberto do Lichess (CC0, https://database.lichess.org).
// Uso: node gerar.mjs lichess_db_puzzle.csv.zst
// Aceita só o começo do arquivo (25 MB bastam): a ordem dele não depende da dificuldade.
import { readFileSync, writeFileSync } from 'node:fs'
import { gzipSync, zstdDecompressSync } from 'node:zlib'

const [MINIMO, MAXIMO, FAIXA, POR_FAIXA] = [400, 2800, 100, 400]

/** O arquivo é uma sequência de blocos, cada um depois de um cabeçalho de 12 bytes que termina com o tamanho dele. */
function* blocos(arquivo) {
  for (let i = 0; i + 12 <= arquivo.length; ) {
    const fim = i + 12 + arquivo.readUInt32LE(i + 8)
    if (fim > arquivo.length) return
    yield zstdDecompressSync(arquivo.subarray(i + 12, fim)).toString()
    i = fim
  }
}

const faixas = new Map()
let resto = ''
for (const bloco of blocos(readFileSync(process.argv[2]))) {
  const linhas = (resto + bloco).split('\n')
  resto = linhas.pop()
  for (const linha of linhas) {
    const [id, fen, lances, valor, desvio, aprovacao, vezes, temas] = linha.split(',')
    if (!(valor >= MINIMO && valor < MAXIMO && desvio <= 90 && aprovacao >= 90 && vezes >= 300)) continue
    const faixa = Math.floor(valor / FAIXA) * FAIXA
    if (!faixas.has(faixa)) faixas.set(faixa, [])
    const lista = faixas.get(faixa)
    if (lista.length < POR_FAIXA) lista.push([id, fen, lances, valor, desvio, temas].join(','))
  }
}
const emOrdem = [...faixas].sort(([a], [b]) => a - b)
const problemas = emOrdem.flatMap(([, lista]) => lista)
writeFileSync(new URL('problemas.csv.gz', import.meta.url), gzipSync(problemas.join('\n') + '\n', { level: 9 }))
console.log(problemas.length, 'problemas.', emOrdem.map(([faixa, lista]) => `${faixa}: ${lista.length}`).join(', '))
