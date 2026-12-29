"""Gera docs/dados-do-painel.js a partir de dados/, para o painel de teste do site.

Uso, na pasta do projeto: python ferramentas/gerar-dados-do-site.py
"""
import json
from pathlib import Path

RAIZ = Path(__file__).resolve().parent.parent
ICONE_DO_PROGRAMA = {"premiere": "film", "affinity": "camadas", "illustrator": "bez", "obs": "cast", "windows": "pc"}
ORDEM = ["premiere", "affinity", "illustrator", "obs", "windows"]


def ler(nome):
    return json.loads((RAIZ / "dados" / nome).read_text(encoding="utf-8"))


def resumir_botao(botao):
    toque, segurar = botao["gestos"]["toque"], botao["gestos"]["segurar"]
    resumo = {"nome": botao["nome"], "icone": botao["icone"], "acao": toque["valor"]}
    if segurar:
        resumo["segurar"] = {"nome": segurar["nome"], "acao": segurar["valor"]}
    if botao.get("ligaDesliga"):
        resumo["ligaDesliga"] = True
    return resumo


def montar_programa(id_programa, perfis):
    perfil = perfis[id_programa]
    # A tecla Windows junta os botões gerais (página 1) com os do Windows (página 2).
    paginas = (perfis["geral"]["paginas"] if id_programa == "windows" else []) + perfil["paginas"]
    return {
        "nome": perfil["nome"],
        "icone": ICONE_DO_PROGRAMA[id_programa],
        "giratorio": [{"nome": f["nome"], "medida": f["medida"]} for f in perfil["giratorio"]],
        "paginas": [[resumir_botao(b) for b in pagina] for pagina in paginas],
    }


def main():
    perfis = {p["id"]: p for p in ler("perfis-iniciais.json")["perfis"]}
    programas = [montar_programa(i, perfis) for i in ORDEM]
    usados = {p["icone"] for p in programas} | {b["icone"] for p in programas for pg in p["paginas"] for b in pg}
    icones = {nome: d for nome, d in ler("icones.json").items() if nome in usados}
    conteudo = (
        "// Arquivo gerado por ferramentas/gerar-dados-do-site.py. Não edite à mão.\n"
        f"export const ICONES = {json.dumps(icones, ensure_ascii=False)};\n"
        f"export const PROGRAMAS = {json.dumps(programas, ensure_ascii=False)};\n"
    )
    (RAIZ / "docs" / "dados-do-painel.js").write_text(conteudo, encoding="utf-8")


if __name__ == "__main__":
    main()
