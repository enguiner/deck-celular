/** Vibração curta, onde o aparelho permitir. O iPhone não permite pelo navegador. */
export function vibrar(milissegundos) {
  try { navigator.vibrate?.(milissegundos); } catch { /* Sem vibração, o deck funciona igual. */ }
}
