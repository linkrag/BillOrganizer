# Status

> Só o que está **aberto**. Confirmou no jogo: mova a entrada para o fim de `Docs/archive/STATUS_2026.md` (regra "Docs enxutos" do `CLAUDE.md` do workspace). Limite: 10 KB.

Versão atual: **1.4.5** (28/dez/2026), instalada em 1.6 e 1.7. A 1.6 não é testada em jogo há várias rodadas (só compila).

## Pendente de teste no jogo
0. **Roupas por camada** (1.4.5): (a) alfaiataria e fabricação, Torso divide em Pele/Meio/Exterior, colete à prova de balas em Meio e armadura de fuzileiro em Exterior; (b) jeans em Pernas com a camada na linha e no detalhe (sem subgrupo se a bancada só tem uma camada); (c) chip Meio mostra também a armadura de fuzileiro, clicar de novo ou trocar de grupo limpa, a contagem bate com a lista; (d) em Favoritos com chip ativo, desmarcar a última peça da camada não prende a lista; (e) linha "Camada" no Comparar; (f) filtro de munição igual a antes.
1. **Total de itens ao lado das Cópias** (1.4.5): iodeto x4, Padrão, 7 cópias mostra "= 28 itens"; "Fazer X vezes" 50 com 1 cópia, "= 200 itens"; "Até X" e "Sempre" sem o texto; tooltip legível.
2. **Compat [LFS] UI Rethemed** (1.4.3, `LfsCompat.cs`): coluna "Bebês" à direita de "Going" no abate automático, com o toggle mudando Total/Young/Going; botão "Força-tarefa" na barra de título da aba Trabalho, com status e Encerrar; com as janelas tematizadas desligadas, volta a coluna/botão vanilla. Se a coluna cobrir "Going", o transpiler não pegou (o log diria "expected 1 NameWidth call").
3. **Entrada da lista de recursos** (1.4.4/1.4.5, `ReadoutInput`; abas da inspeção e Architect do LFS já confirmados): rolar e clicar sob a aba Gear não mexe na lista; clique, Ctrl/Shift+clique, clique direito e rolagem normais fora disso; o mesmo com o readout vanilla e com o painel de fixados; a busca perde o foco ao clicar numa janela.
4. **Clique no recurso foca a pilha** (`ResourceJump`, 13/nov): maior pilha primeiro, novo clique vai à próxima, Shift = todas; o mesmo no painel de fixados; recurso ausente mostra a mensagem.
5. **"Copiar fila"** (10/nov, menu Ações): colar em bancada do mesmo tipo e de outro tipo (aviso de puladas); depois copiar um cartão e colar traz só aquela tarefa.
6. **Opções do mod** (10/nov, `maxOneColumn`): marcar e desmarcar "lista de recursos" e "aba compacta" várias vezes sem as opções sumirem.
7. **Link de bancadas**, correção de 3/nov (`ReservedByPeers`): com "fazer 1x" em duas bancadas vinculadas, só uma pessoa começa o item. O resto do link já foi testado.
8. **Sem confirmação explícita, em uso desde nov/2026** (só investigar se aparecer defeito; passos no arquivo): nomes curtos dos subgrupos, Rituais/Arremesso/"(mod)" em nomes repetidos, 4ª rodada do `FitName`, "Dá para fazer N", painel de fixados e aparência da lista de recursos.

## Pendente com o usuário
- "Atualizar na Oficina" e colar a `Docs/WORKSHOP_DESCRIPTION.txt` (a Steam recusou a versão anterior em 28/dez; já encurtada).
- `git push`: commits locais à frente do `origin/main`.

## Riscos conhecidos
- "Dá para fazer" usa o `ResourceCounter`: não vê itens fora de estoque; ingrediente que não é recurso contado fica "desconhecido".
- Link de bancadas: tarefas com peça inacabada são recriadas quando a forma da fila muda e podem perder o vínculo com a peça.
- CE: a coluna de penetração mistura mm (CE) e fração (vanilla) por um critério global (`CeCompat.Active`).
