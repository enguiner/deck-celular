const INTERVALO = 100;

const mostrar = (id, texto) => { document.getElementById(id).textContent = texto; };

function comecar() {
  const agulha = new Agulha(require('premierepro'));
  let contado; // Último tempo que o Deck recebeu. Indefinido: ele ainda não recebeu nenhum.

  const ligacao = new Ligacao({
    aoLigar: () => { contado = undefined; mostrar('situacao', 'Ligado ao Deck'); },
    aoCair: (motivo) => mostrar('situacao', `Procurando o Deck... ${motivo}`.trim()),
    aoMover: (quadros) => agulha.mover(quadros).catch(anotar),
  });

  function anotar(erro) { mostrar('tempo', `Erro: ${erro.message || erro}`); }

  async function acompanhar() {
    try {
      const tempo = await agulha.ler();
      if (tempo !== contado && ligacao.contar(tempo)) contado = tempo;
      mostrar('tempo', tempo || 'Abra uma sequência');
    } catch (erro) {
      if (contado !== null && ligacao.contar(null)) contado = null; // Um tempo velho pareceria verdadeiro.
      anotar(erro);
    }
    setTimeout(acompanhar, INTERVALO);
  }

  ligacao.procurar();
  acompanhar();
}

if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', comecar);
else comecar();
