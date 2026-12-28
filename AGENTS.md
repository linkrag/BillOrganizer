# AGENTS.md — Bill Organizer (guia para agentes de código)

Leia este arquivo inteiro antes de mexer em qualquer coisa. Visão geral para humanos: `README.md`. Estado e testes pendentes: `Docs/STATUS.md`. Decisões: `Docs/DECISIONS.md`. Linha do tempo: `Docs/HISTORY.md`.

## O que é
Mod de RimWorld **1.6 e 1.7** (`packageId: linkrag.billorganizer`, autor Felipe). Nome de exibição "Colony Organizer" (packageId e pasta continuam Bill Organizer). Troca o menu "Adicionar tarefa" das bancadas por uma janela de três painéis (árvore de grupos, lista com colunas de stats, detalhe/comparar) e põe um botão **Receitas** em toda bancada do jogador. Requer Harmony. Combat Extended (CE) é opcional e lido por reflexão (sem referência à DLL).

## Quem é o usuário e como trabalhar com ele
- Felipe, brasileiro. **Responda em português (BR)**, conciso e direto. Engenheiro Java/Spring/Kafka, modder de RimWorld com vários mods; testa no jogo e envia screenshots (o log você lê).
- Ele verifica e corrige as suas respostas. **Separe o que foi verificado (código, IL descompilado, log) do que é hipótese**; diga "não testei" quando for o caso. Você **não consegue rodar o jogo nem ver a janela**: entregue pronto para teste e peça screenshot.
- Ele joga com ~190 mods (VWE, VAE, CE, VCE, Rimatomics...), 1.7. Gosta do visual do Nice Bill Tab e do Dubs Mint Menus, mas **não copiamos código nem arte deles** (ver `Docs/DECISIONS.md`).
- **Docs e versão:** siga a tabela e a regra "Docs enxutos" do `CLAUDE.md` do workspace.

## Estrutura
```
About/About.xml, LoadFolders.xml   v1.6: /, 1.6, Bin/1.6 ; v1.7: /, 1.6, Bin/1.7 (conteúdo comum em 1.6/, DLL por versão)
1.6/Languages/{English,PortugueseBrazilian}/Keyed/BillOrganizer.xml   TODO texto de jogador (chaves BO_*), EN e PT-BR
1.6/Textures/BillOrganizer/        Catalog.png (ícone do botão e da barra: prancheta com checklist) e UI/*.png (glifos brancos tingidos em jogo)
Source/                            C# (BillOrganizer.csproj)
  BillOrganizerMod.cs   Mod + ModSettings (integração, botão, favoritos, recentes, memória por bancada) + tela de opções
  Hook.cs               Harmony transpiler em BillStack.DoListing: troca `new FloatMenu(list)` por OpenPicker (nossa janela ou o FloatMenu original)
  Patch_Gizmo.cs        postfix em Building.GetGizmos: botão "Receitas" nas Building_WorkTable do jogador
  NiceCompat.cs         lê por reflexão NiceBillTab.Settings.EnabledMod (a troca da aba do Nice está ligada?)
  LfsCompat.cs          [LFS] UI Rethemed por reflexão: LfsCompat (widgets/cores do Core, ModCode.Enter/Exit, Failsafe.Later, WorkThemed, WorkTimedOn), LfsSlaughter + Patch_LfsSlaughter* (coluna Bebês na AutoSlaughterWindow: transpiler troca NameWidth em Head/Row, postfixes Head/Row/Recount/InitialSize) e Patch_LfsWorkTaskForce (botão na barra do WorkTable, postfix em GroupsButton). Todo patch tem Prepare() = tipo existe
  RecipeEntry.cs        dados de cada receita: classificação, stats, ingredientes, armadura por material, AddBill
  Grouping.cs           árvore de grupos (fixos para armas/roupas; dinâmicos pelas ThingCategoryDef para munição e "Outros"; Processamento/Mecanoides; IsWeaponProduct/IsGrenade por categoria; DumpGroups = botão "Dev"; RangedSub/HeadSub/LayerSub/FamilyKey + AddThirdLevel para o 3º nível; LayersOf = camadas da roupa, usadas nos chips, na linha e no detalhe)
  Availability.cs       estoque via ResourceCounter (~1x/s) + "dá para fazer N" (EvaluateBatches, pool compartilhado, MakeTip)
  ResourceList.cs       lista de recursos à esquerda (prefix em ResourceReadoutOnGUI): busca, ordem, categorias recolhíveis, seção Fixados; Failed = volta ao vanilla
  ReadoutConflict.cs    outro mod já troca a lista de recursos? (prefix/transpiler de outro dono Harmony em ResourceReadoutOnGUI, sob demanda; Owner = nome do mod). Usado por ResourceList.Active (resListMode 0 auto / 1 sempre / 2 desligada), PanelPostfix e opções
  ResourcePanel.cs      recursos fixados: patches manuais no readout (Ctrl+clique), painel ao lado da lista, PinRecipes (receitas que usam o recurso), ResourceJump (clique numa linha de recurso: seleciona/foca a pilha, cicla; Shift = todas), ReadoutInput (mouse sobre janela ou abas da inspeção: lista, painel e readout vanilla não pegam MouseDown/ScrollWheel nem mostram hover)
  Stats.cs              colunas/barras (StatInfo) por tipo de item; Trabalho/Habilidade/Valor valem para todos os grupos; colunas de bônus dinâmicas (labelOverride)
  Bonus.cs              bônus e efeitos por produto (cache): equippedStatOffsets, comps (habilidade, escudo, SpecialDisplayStats), hediff ao vestir, implante (spawnThingOnRemoved), mecanoide, ingeríveis; alimenta detalhe, Comparar, busca +, marca da lista e colunas
  (busca: RecipeEntry.MatchesSearch, prefixos @ % # +)
  CeCompat.cs           Combat Extended por reflexão (ammoSet, penetração, classe da munição, armas que a usam)
  Patch_BillTab.cs      aba de tarefas compacta (postfix de ITab_Bills.FillTab: fila vanilla + lista de receitas à esquerda, RecipeDetail à direita com cabeçalho e X próprio; desliga com a aba do Nice). Esconde o colar vanilla (clipboard vazio durante o FillTab, `Clipboard` = o efetivo, `Finalizer` devolve) e o X vanilla (`Patch_TabCloseButton`)
  QueuePanel.cs         fila de um BillStack em cartões (arrastar (ReorderableWidget) + botões subir/descer, modo, +/-, pausar, copiar, "...", colar, templates); usada na janela, em "Tarefas" e na aba compacta (compact = true, no lugar da fila vanilla via Patch_DoListing.Prefix)
  BillCard.cs           helpers do cartão: ícone do produto, chip de material (MatInfo), OpenPicker abre o Window_MaterialPicker da tarefa da fila (clique = um item, clique direito = vários; materiais ou ingredientes), Dialog_BillConfig, ciclo de modo
  MaterialPicker.cs     materiais/ingredientes da tarefa: Mats (Label, Normalize: null = qualquer; RightClicked: clique direito ANTES do botão do chip) e Window_MaterialPicker (modo um item = clique esquerdo, "Qualquer" + lista com estoque; modo vários = clique direito, checkboxes pintáveis (`Widgets.ToggleInvisibleDraggable` com paintable, linhas e cabeçalhos) + Todos/Nenhum/Padrão; busca e grupos por categoria acima de 12 itens, recolhíveis pela seta (estático `collapsed`, lembrado na sessão); aplica a cada clique, camada Super, fecha ao clicar fora). As escolhas vêm de RecipeEntry.Choices (materiais do produto ou ingredientes das linhas não fixas) e MatInfo.choices no cartão
  Templates.cs          BillTemplate + arquivo Config/BillOrganizer_Templates.xml (lido sob demanda), Dialog_NameTemplate, Window_Templates
  MainTabWindow_BenchBills.cs   janela "Tarefas" da barra inferior (1.6/Defs/MainButtons.xml, escondida por padrão) + GlobalButton
  BenchLink.cs          link de bancadas: BillLinkManager (GameComponent, salvo no save), polling por assinatura, botão Linkar/Desfazer, Patch_IterationCompleted
  BenchPriority.cs      prioridade por bancada (GameComponent salvo) + postfix em WorkGiver_Scanner.GetPriority; UI +/- em MainTabWindow_BenchBills
  BenchOrder.cs         reordena os WorkGiver_DoBill do colono por prioridade de bancada, dentro da mesma habilidade (postfix em Pawn_WorkSettings.WorkGiversInOrder*)
  AutoSlaughterBabies.cs   coluna "Bebês" na janela vanilla de abate automático: IsBaby, MapComponent_SlaughterBabies (salvo no mapa), transpiler no getter AutoSlaughterManager.AnimalsToSlaughter (troca CanAutoSlaughterNow), postfixes no Dialog_AutoSlaughter
  SurgeryFix.cs         remove ao carregar as tarefas de cirurgia quebradas (Bill_Production em colono) criadas pela janela até a 1.3.0; o picker nunca abre para Pawn (Hook.OpenPicker) e o Build pula IsSurgery
  TargetStepFix.cs      passo de "Até X" = contagem do produto em toda receita (reescreve targetCountAdjustment em Game.FinalizeInit e ao salvar as opções; opção stepByBatch restaura) + metas em lotes inteiros: NormalizeBills (ao carregar) e postfix em BillUtility.MakeNewBill
  TaskForce.cs          força-tarefa (prioridade de trabalho temporária): TaskForceManager (GameComponent salvo; Start/End/EndMember, restaura só se o colono ainda tem o valor posto), TaskForce/TaskForceMember, Patch_WorkTab (postfix em MainTabWindow_Work.DoWindowContents: botão + status + "Encerrar")
  Dialog_TaskForce.cs   diálogo da força-tarefa: trabalhos, prioridade, duração, colonos (capazes marcados), ativas com "Encerrar agora" e chip por colono
  Ui.cs                 paleta, helpers de desenho e texturas (Tex: estrela, setas, mais, check, pin, duplicate, link, unlink) + texto adaptável: FitName/NameFit (nome sem verbo, corte no meio com o lote), Compact (1.2k), Thousands
  Window_RecipePicker.cs   a janela (árvore/lista)
  RecipeDetail.cs       painel de detalhe + comparar + opções da tarefa; usado pela janela e pela aba compacta (o host passa add/select/markDirty)
build.ps1, Directory.Build.props   build das duas versões (SDK .NET 10; mesmo esquema do ../MountedArms, ver ../MountedArms/Docs/TOOLING.md)
tools/gen_icon.py, gen_ui_tex.py   geram as texturas (PIL)
Docs/                              STATUS, DECISIONS, HISTORY, CHANGELOG (versões para jogador, inglês; ver regra de versão no CLAUDE.md do workspace), WORKSHOP_DESCRIPTION
tools/deploy.ps1         publica a cópia limpa em RimWorld/Mods/<mod> (build.ps1 chama)
tools/gen_preview.py     gera About/Preview.png (thumb da Oficina e do menu de mods)
Docs/WORKSHOP_DESCRIPTION.txt   descrição da Oficina (BBCode, inglês)
```
**Fonte x publicado:** esta pasta (`RimWorld/_dev/src/BillOrganizer`) é o fonte. `RimWorld/Mods/BillOrganizer` é só a cópia que o jogo carrega e a Oficina recebe (About, LoadFolders.xml, 1.6, Bin), gerada por `tools/deploy.ps1` (o `build.ps1` chama no fim). Nunca edite em `Mods/`. Mudou só XML/textura/Keyed: rode `powershell -File tools/deploy.ps1`. Oficina: `Docs/WORKSHOP_DESCRIPTION.txt` (colar à mão na página) e `tools/gen_preview.py` (thumb). Ver `../MountedArms/Docs/TOOLING.md`.


## Regras de ouro
1. **O picker nunca pode quebrar o menu vanilla** e **nunca abre para colono/animal/mecanoide** (`BillStack.DoListing` também é a aba Operações; cirurgia precisa de `Bill_Medical` com parte, que `MakeNewBill` não cria). Qualquer exceção em `OpenPicker` cai no `FloatMenu` original; o transpiler só troca a chamada se achar exatamente 1 construtor `FloatMenu(List)`, senão loga aviso e deixa o jogo como está.
2. **Nada de Unicode decorativo em texto** (estrela, setas, ≥, —): a fonte do jogo não garante. Use as texturas `Tex.*` ou ASCII ("-").
3. **Textos de jogador sempre em Keyed EN e PT-BR** (`BO_*`). O script que gerou os dois arquivos é o jeito mais seguro de editá-los em massa; valide o XML depois (`lxml`).
4. **CE só por reflexão** (`CeCompat`), tudo null-safe: campo ausente vira "-", nunca exceção. Não adicione referência à DLL do CE.
5. **Receitas vêm de `bench.def.AllRecipes` em runtime** (cobre `recipeMaker` e a munição que o CE cria no código); nunca de XML.
6. **Código compila em `net472` (1.6) e `net10.0` (1.7).** Não use API que só exista numa delas; rode `powershell -File build.ps1` (jogo fechado; `-Out <pasta>` só valida a compilação) antes de entregar.
7. **ResourceCounter.GetCount** loga erro para def não contada: só chame para `def.CountAsResource` (já feito em `Availability`).
8. IMGUI: botões invisíveis que se sobrepõem — desenhe os de cima (estrela, "+") **antes** do clique da linha; escala/larguras não foram vistas em jogo.
9. Não mexa nos internos do Nice Bill Tab ou do Dubs (DLLs fechadas, outros autores). Compat com o Nice = botão na bancada.
10. **Texto que pode cortar nunca tem largura fixa**: meça com `Text.CalcSize`, dê o espaço que sobra, use formas candidatas do maior para o menor e só então corte (`Ui.NameFit/TextFit`, chip de modo do `QueuePanel`), sempre com o texto inteiro na tooltip. Estado e cor andam juntos (cor + palavra/tooltip). Um ícone, um significado. Dicas de uso ficam em tooltip, não em frase cortada.

## Compatibilidade (verificada descompilando em 1.7)
- **Nice Bill Tab** troca `ITab_Bills.FillTab` (prefix retorna false) enquanto `NiceBillTab.Settings.EnabledMod` é true: `DoListing` não roda, então o botão da bancada é a entrada. Desligando a troca dele, o "Adicionar tarefa" abre a nossa janela.
- **Dubs Mint Menus**: prefix void em `DoListing` (painel lateral); convive.
- **Resource Readout+** (`cruesoe.resourcereadoutplus`): prefix que desenha a lista dele e devolve false em `ResourceReadoutOnGUI`. Detecção genérica (`ReadoutConflict`): no modo Automático a nossa lista e o painel de fixados cedem.
- **[LFS] UI Rethemed** (verificado no descompilado 1.7, 17/dez): Animals abre `AutoSlaughterWindow` (própria, não herda de `Dialog_AutoSlaughter`) pela aba Animais tematizada; Work tem prefix (800, false) em `MainTabWindow_Work.DoWindowContents`. `LfsCompat.cs` injeta lá dentro; o `Patch_WorkTab` vanilla retorna cedo quando `WorkTab.Themed`. **Failsafe deles**: `Log.Error` durante o desenho desliga o tema; o nosso código lá dentro roda entre `ModCode.Enter/Exit` e só usa `Log.Warning`. Na 1.7 (Waylith/CoreCLR) método pequeno pode ser inlinado: por isso o `NameWidth` é trocado por transpiler nos chamadores, não por postfix nele.
- Nice Health/Inventory/Plants/Research/Hediff Tab: não tocam em bills.

## Ferramentas úteis
- **ilspycmd** (decompilar o jogo/mods): `dotnet tool install ilspycmd --tool-path <pasta>` (não está instalado globalmente); rodar com `DOTNET_ROLL_FORWARD=Major`; DLL do jogo 1.7 em `F:\Steam\steamapps\common\RimWorld\Assembly-CSharp.dll`, referência 1.6 no cache do NuGet (`krafs.rimworld.ref`).
- Não faça grep/find recursivo em toda a pasta Steam (timeout); fique em `workshop/content/294100`.
- Validar XML: `python -c "import lxml.etree as e; e.parse('arquivo')"` (sem `-I`).
- **Log do jogo**: `python _tools/log.py BillOrganizer` (ver Regras comuns do workspace).

## Estado atual
Só em `Docs/STATUS.md` (o que está aberto). Histórico: buscar em `Docs/archive/STATUS_2026.md`.
