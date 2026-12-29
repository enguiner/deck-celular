import { ICONES, PROGRAMAS } from './dados-do-painel.js?v=3';

const TEMPO_PARA_SEGURAR = 450; // ms
const GRAUS_POR_PASSO = 15;
const QUADROS_POR_SEGUNDO = 30;
const VALOR_INICIAL = { tempo: 368, porcentagem: 60, passos: 0 };

const estado = { programa: 0, pagina: 0, funcao: PROGRAMAS.map(() => 0), valores: {}, ligadas: new Set() };
const el = id => document.getElementById(id);
const programaAtual = () => PROGRAMAS[estado.programa];

function criarIcone(nome) {
  return `<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.7" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="${ICONES[nome]}"/></svg>`;
}

function criarBotao(classe, html, aoClicar) {
  const botao = document.createElement('button');
  botao.type = 'button';
  botao.className = classe;
  botao.innerHTML = html;
  if (aoClicar) botao.addEventListener('click', aoClicar);
  return botao;
}

function avisar(texto) { el('aviso').textContent = texto; }
function vibrar(ms) { navigator.vibrate?.(ms); }

/* ---------- Teclas ---------- */

function executar(tecla, acao) {
  if (tecla.ligaDesliga) {
    const chave = programaAtual().nome + tecla.nome;
    if (!estado.ligadas.delete(chave)) estado.ligadas.add(chave);
  }
  avisar(`${acao.nome}: ${acao.acao}`);
}

function estaLigada(tecla) { return estado.ligadas.has(programaAtual().nome + tecla.nome); }

function ligarGestos(botao, tecla) {
  const rotulo = botao.querySelector('span');
  let relogio = null, segurou = false;
  const soltar = () => {
    clearTimeout(relogio);
    botao.classList.remove('segurada');
    rotulo.textContent = tecla.nome;
  };
  botao.addEventListener('pointerdown', () => {
    segurou = false;
    if (!tecla.segurar) return;
    relogio = setTimeout(() => {
      segurou = true;
      vibrar(30);
      botao.classList.add('segurada');
      rotulo.textContent = tecla.segurar.nome;
      executar({}, tecla.segurar);
    }, TEMPO_PARA_SEGURAR);
  });
  for (const evento of ['pointerup', 'pointerleave', 'pointercancel']) botao.addEventListener(evento, soltar);
  botao.addEventListener('contextmenu', e => e.preventDefault());
  botao.addEventListener('click', () => {
    if (segurou) { segurou = false; return; }
    vibrar(12);
    executar(tecla, tecla);
    botao.classList.toggle('ligada', estaLigada(tecla));
  });
}

function criarTecla(tecla) {
  const botao = criarBotao('tecla', `${criarIcone(tecla.icone)}<span>${tecla.nome}</span>`);
  if (tecla.segurar) {
    botao.classList.add('tem-segurar');
    botao.setAttribute('aria-description', `Segure para: ${tecla.segurar.nome}`);
  }
  botao.classList.toggle('ligada', estaLigada(tecla));
  botao.classList.toggle('grava', tecla.nome === 'Gravar' || tecla.nome === 'Entrar ao vivo');
  ligarGestos(botao, tecla);
  return botao;
}

function mostrarTeclas() {
  el('teclas').replaceChildren(...programaAtual().paginas[estado.pagina].map(criarTecla));
}

/* ---------- Programas e páginas ---------- */

function mostrarProgramas() {
  el('programas').replaceChildren(...PROGRAMAS.map((programa, i) => {
    const botao = criarBotao('programa', `<i>${criarIcone(programa.icone)}</i><span>${programa.nome}</span>`, () => escolherPrograma(i));
    botao.setAttribute('aria-pressed', i === estado.programa);
    return botao;
  }));
}

function escolherPrograma(indice) {
  estado.programa = indice;
  estado.pagina = 0;
  [...el('programas').children].forEach((b, i) => b.setAttribute('aria-pressed', i === indice));
  mostrarTudo();
  avisar(`Botões do ${programaAtual().nome}`);
}

function mostrarPaginas() {
  const { paginas } = programaAtual();
  el('paginas').replaceChildren(...(paginas.length < 2 ? [] : paginas.map((_, i) => {
    const botao = criarBotao('pagina', '', () => { estado.pagina = i; mostrarTeclas(); mostrarPaginas(); });
    botao.setAttribute('aria-label', `Página ${i + 1}`);
    botao.setAttribute('aria-pressed', i === estado.pagina);
    return botao;
  })));
}

/* ---------- Botão giratório ---------- */

function funcaoAtual() {
  const indice = estado.funcao[estado.programa];
  const funcao = programaAtual().giratorio[indice];
  const chave = `${estado.programa}-${indice}`;
  return { ...funcao, chave, valor: estado.valores[chave] ?? VALOR_INICIAL[funcao.medida] };
}

function formatar({ medida, valor }) {
  const dois = n => String(n).padStart(2, '0');
  if (medida === 'tempo') return `${dois(Math.floor(valor / QUADROS_POR_SEGUNDO))}:${dois(valor % QUADROS_POR_SEGUNDO)}`;
  if (medida === 'porcentagem') return `${valor}%`;
  return valor > 0 ? `+${valor}` : String(valor).replace('-', '−');
}

function limitar(medida, valor) {
  if (medida === 'porcentagem') return Math.min(100, Math.max(0, valor));
  return medida === 'tempo' ? Math.max(0, valor) : valor;
}

function girar(passos) {
  const funcao = funcaoAtual();
  const tamanho = funcao.medida === 'porcentagem' ? 5 : 1;
  estado.valores[funcao.chave] = limitar(funcao.medida, funcao.valor + passos * tamanho);
  vibrar(8);
  mostrarGiratorio();
}

function mostrarGiratorio() {
  const funcao = funcaoAtual(), porcentagem = funcao.medida === 'porcentagem';
  const arco = porcentagem ? funcao.valor * 3 : ((funcao.valor * 12.5) % 300 + 300) % 300;
  const disco = el('disco');
  disco.style.setProperty('--arco', `${arco}deg`);
  disco.style.setProperty('--giro', `${porcentagem ? arco - 150 : funcao.valor * GRAUS_POR_PASSO}deg`);
  disco.setAttribute('aria-label', `Botão giratório: ${funcao.nome}`);
  disco.setAttribute('aria-valuenow', funcao.valor);
  disco.setAttribute('aria-valuetext', formatar(funcao));
  el('funcao').textContent = funcao.nome;
  el('leitura').textContent = formatar(funcao);
}

function mostrarFuncoes() {
  el('funcoes').replaceChildren(...programaAtual().giratorio.map((funcao, i) => {
    const botao = criarBotao('', funcao.nome, () => { estado.funcao[estado.programa] = i; mostrarFuncoes(); mostrarGiratorio(); });
    botao.setAttribute('aria-pressed', i === estado.funcao[estado.programa]);
    return botao;
  }));
}

function ligarDisco() {
  const disco = el('disco');
  let anterior = null, acumulado = 0;
  const angulo = e => {
    const r = disco.getBoundingClientRect();
    return Math.atan2(e.clientY - r.top - r.height / 2, e.clientX - r.left - r.width / 2) * 180 / Math.PI;
  };
  disco.addEventListener('pointerdown', e => { disco.setPointerCapture(e.pointerId); anterior = angulo(e); acumulado = 0; });
  disco.addEventListener('pointermove', e => {
    if (anterior === null) return;
    const atual = angulo(e);
    acumulado += ((atual - anterior + 540) % 360) - 180;
    anterior = atual;
    const passos = Math.trunc(acumulado / GRAUS_POR_PASSO);
    if (passos) { acumulado -= passos * GRAUS_POR_PASSO; girar(passos); }
  });
  for (const evento of ['pointerup', 'pointercancel']) disco.addEventListener(evento, () => { anterior = null; });
  disco.addEventListener('keydown', e => {
    const passo = { ArrowRight: 1, ArrowUp: 1, ArrowLeft: -1, ArrowDown: -1 }[e.key];
    if (passo) { e.preventDefault(); girar(passo); }
  });
  el('menos').addEventListener('click', () => girar(-1));
  el('mais').addEventListener('click', () => girar(1));
}

function mostrarTudo() {
  mostrarTeclas();
  mostrarPaginas();
  mostrarFuncoes();
  mostrarGiratorio();
}

mostrarProgramas();
mostrarTudo();
ligarDisco();
