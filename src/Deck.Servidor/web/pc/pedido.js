/** Fala com o programa do deck. Sempre devolve { certo, mensagem?, ... }, mesmo com o Deck fechado. */
export async function pedir(caminho, dados) {
  const envio = dados && {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(dados),
  };
  try {
    const resposta = await fetch(`/pc/api/${caminho}`, envio);
    return { mensagem: 'Não deu certo. Tente de novo.', ...await resposta.json(), certo: resposta.ok };
  } catch {
    return { certo: false, mensagem: 'O Deck está fechado. Abra-o de novo.' };
  }
}