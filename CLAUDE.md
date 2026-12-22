# Dock

Abre, atualiza, envia e gera os programas de engenharia da pasta `Scripts`, para toda a equipe. Substitui o `Painel.exe` de cada projeto. Interface, código, commits e respostas em português do Brasil.

## Antes de escrever código

Parte nova grande (outra tela principal, outro tipo de operação, troca de biblioteca):

1. Leia `../manual/escolha-da-tecnologia.md`.
2. Faça ao usuário as perguntas que o pedido não responde. Não presuma.
3. Proponha e espere o de acordo; a decisão vai para "Por que esta tecnologia" no README.

`design/` e `prototipo/` são desenho da tela: referência, não código.

## Tecnologia

C# 5 + WinForms, compilado com o `csc.exe` do .NET Framework 4 que vem no Windows. Motivo: ver "Por que esta tecnologia" no README.

- C# 5: sem interpolação `$"..."`, sem `?.`, sem `nameof`, sem membros com `=>`.
- Sem pacotes NuGet. JSON com `System.Web.Extensions` (`JavaScriptSerializer`).

## Comandos

- Compilar (primeira vez): `powershell -ExecutionPolicy Bypass -File ferramentas\compilar.ps1`
- Compilar (depois): pelo próprio Dock, menu ⋯ do cartão Dock ▸ Gerar.
- Rodar: `Dock.exe`. Uma instância só (mutex `Local\SubstationDock`).
- Testes: não há testes automáticos. Conferir rodando, nas duas vistas.

## Mapa do código

| Arquivo | O que tem | Regra |
|---|---|---|
| `src/Catalogo.cs` | `programas.json`, descoberta das pastas, `Cfg` (config de cada pessoa), JSON | Sem tela. |
| `src/Nucleo.cs` | lista de programas, registro, `Rodar` em segundo plano, ganchos para perguntas | Sem tela: pergunta pelos ganchos (`Perguntar`, `Avisar`, `PedirEnvio`). |
| `src/Operacoes.cs` | git, Atualizar, Enviar, Gerar, Abrir, venv | Roda fora da thread da tela. Todo comando vai para o Registro. |
| `src/Tema.cs`, `src/Icones.cs` | cores, fontes e medidas do Grafite (`Tema.E`), ícones | Nada de cor ou tamanho escrito direto num controle. |
| `src/Controles.cs` | `Desenho` (controle desenhado com zonas), `Botao`, `Campo`, desenhos comuns | |
| `src/Grade.cs`, `src/JanelaPrincipal.cs` | vista expandida | |
| `src/JanelaCompacta.cs` | vista compacta (telinha de 380 px) | |
| `src/Menus.cs`, `src/Dialogos.cs` | menu ⋯, diálogos, toast | |
| `src/Telas.cs`, `src/Inicio.cs` | troca de vista, relógio de redesenho, instância única, saída | |
| `src/AbrirComWindows.cs` | abrir com o Windows (chave Run da pessoa) | O estado é o do registro, não vai para o `Cfg`. |
| `src/IconeArquivo.cs` | `.ico` gerado do logo do catálogo | |

## Interface

Leia `../manual/interface.md` antes de mexer em qualquer coisa que apareça na tela. Medidas e peças em `../manual/design-system/` (Grafite).

- Filosofia, não molde: a planta do Dock (cartões + telinha) foi proposta para ele; não copiar de outro programa, nem copiar o Dock em outro.
- Sem frase de instrução na tela. Uma ação sugerida por programa (a que resolve a situação); o resto no menu ⋯.
- Estado sempre com ícone e palavra. Vermelho só para erro ou falta.
- Tamanhos de fonte 11, 12, 13, 15 e 20. Alturas 22, 26, 30 e 34. Raios 2, 4 e 6. Tudo por `Tema.E(px)` (escala de DPI).

## Operações

- Atualizar nunca perde nada: commits fora do GitHub vão para `backup/<data-hora>`, alterações para o stash.
- O próprio Dock: o `Dock.exe` vai no git. Atualizar renomeia o exe em uso para `Dock.old.exe` antes de trocar; `Inicio.ApagarVelho` apaga na abertura seguinte.
- Caminhos com espaço e acento (a pasta é do OneDrive): sempre entre aspas.
- Comandos externos com `GIT_TERMINAL_PROMPT=0` e tempo-limite: nada pode ficar esperando digitação.

## Git

- Commit e push só quando o usuário pedir. Mensagem em português: o que mudou para quem usa, na primeira linha.
- Direto na `main`. O `Dock.exe` vai junto quando o código mudou.
- Terminou uma mudança que vai para o GitHub: acrescente em `.git/dock-mensagem.txt` (crie se não existir; nunca apague o que já está lá) uma linha dizendo o que mudou para quem usa, como a primeira linha de um commit. O Dock preenche "O que mudou" do Enviar com ela e apaga o arquivo depois do commit. Não vale para quem commita direto: aí a mensagem vai no commit.
- Nunca vão para o git: dado de cliente, PDF, DWG, DOCX, MSG, arquivos de projeto reais.

## Antes de commitar

1. Compila sem erro.
2. Dock rodando, a tela mudada vista nas duas vistas (expandida e compacta).
3. Mudou o comportamento: o README diz o mesmo.
4. Aprendeu algo que vale para os outros programas? Proponha acrescentar ao `../manual/`.
