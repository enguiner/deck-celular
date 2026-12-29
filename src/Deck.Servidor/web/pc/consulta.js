/** Pergunta ao programa do deck uma vez por segundo. Se ele fechar, espera ele voltar. */
export function acompanhar(caminho, mostrar) {
  const perguntar = async () => {
    try {
      mostrar(await (await fetch(caminho)).json());
    } catch {
      mostrar(null);
    }
    setTimeout(perguntar, 1000);
  };
  perguntar();
}
