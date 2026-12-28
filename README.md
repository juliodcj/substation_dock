# Dock

Um lugar só para abrir, atualizar e gerar os programas de engenharia da pasta `Scripts`. Substitui o `Painel.exe` de cada projeto: mostra cada programa com a situação no GitHub e a do executável, e faz Atualizar, Enviar, Gerar e Abrir.

Para usar: abra o `Dock.exe`. Só abre uma janela do Dock por vez: abrir o exe de novo traz para a frente a que já está aberta.

| Pasta | O que tem |
|---|---|
| `src/` | O código (C# 5, WinForms). |
| `programas.json` | O catálogo: cada programa, como abre, como gera e como testa. |
| `ferramentas/compilar.ps1` | Compila o `Dock.exe` na primeira vez, sem precisar do Dock. |
| `design/` | Desenho da tela (`dock.src.html` → `dock.html`). Referência, não código. |
| `prototipo/` | Primeiro protótipo, anterior ao manual. Superado pelo `design/`. |

## Como funciona

- Os programas são as pastas vizinhas do Dock dentro de `Scripts`. Cada pessoa da equipe tem a sua cópia da pasta, e o Dock acha o que estiver nela. Dá para adicionar outra pasta à mão.
- **Ocultar** (menu ⋯ do cartão) tira o programa da grade e da telinha, só para quem ocultou; a pasta não é apagada. Os ocultos ficam no menu ☰ ▸ Ocultos, com Mostrar.
- **Duas vistas** (Ctrl M alterna):
  - **Expandida:** uma janela com um cartão por programa, mostrando a situação no GitHub, as alterações locais e o executável. Cada cartão tem o botão da ação que resolve a situação (Atualizar quando o GitHub tem commits que a pasta não tem, Enviar quando a pasta tem commits ou alterações que o GitHub não tem, Gerar exe quando o exe falta ou é mais velho que o código) e o Abrir. Qualquer uma dessas situações conta em "Pedem atenção". As outras ações e os detalhes (branch, commits) ficam no menu "…" do cartão. Embaixo fica o Registro, que abre sozinho durante uma operação.
  - **Compacta:** uma janela pequena (cerca de 380 px) no canto da tela, sempre por cima das outras. Cada programa tem uma linha com o ícone, o nome, a situação em poucas palavras (↓ atrás do GitHub, ↑ à frente, alterados, exe velho) e o botão que resolve (Atualizar, Enviar, Gerar exe). Um clique na linha abre o programa; o clique direito ou o ⋯ abre o mesmo menu do cartão. No cabeçalho: Verificar todos, Expandir (Ctrl M) e Esconder na bandeja. No rodapé, Atualizar tudo. Na bandeja do Windows fica só o ícone do Dock, com o resumo na dica (tudo em dia ou quantos pedem atenção); um clique traz a telinha de volta e o clique direito tem Mostrar, Verificar todos e Fechar. Os avisos viram notificação do Windows, e uma pergunta de uma operação traz a telinha de volta sozinha.
- **Abrir com o Windows** (menu ☰, ligado ou desligado) abre o Dock na vista compacta quando a pessoa entra no Windows, qualquer que seja a vista da última vez. Vem desligado e vale só para quem ligou: é a entrada `Dock` em `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`, que chama `Dock.exe --compacta`. Desligar pelo Gerenciador de Tarefas também vale. Se a pasta mudar de lugar, abrir o Dock uma vez corrige a entrada.
- **Atualizar tudo** (ao lado do título "Programas", no rodapé da telinha, no menu ☰ e na bandeja; em destaque quando algum programa tem o que fazer) passa por todos os programas, um de cada vez e o Dock por último: busca no GitHub e faz o que cada um pede, na ordem Reparar ou Atualizar, Enviar, Gerar exe. As perguntas de cada operação, e o diálogo de envio quando falta a descrição, aparecem como apareceriam sozinhos; o que for cancelado fica pendente e o fim avisa quais ficaram.
- **Atualizar** guarda antes o que só existe na pasta: commits que não estão no GitHub numa branch `backup/<data-hora>`, alterações no `git stash`. Depois põe a pasta na `main` do GitHub e devolve as alterações guardadas. Se a devolução der conflito, a pasta fica igual ao GitHub e as alterações continuam no stash (o Registro avisa). Pasta sem repositório, ou com repositório quebrado, vira **Reparar**.
- **Enviar** recusa quando a pasta está atrás do GitHub ou em outra branch. Roda os testes do programa quando um arquivo mudado é do tipo que eles cobrem (até 10 minutos; se passar disso, avisa que foram interrompidos, não que falharam), gera o exe se ele estiver no git e velho, e faz commit e push na `main`. Quando a descrição já existe (o rascunho em `.git/dock-mensagem.txt`, ou só commits que já estão na pasta), vai direto, com todas as alterações da pasta e sem perguntar; o Registro lista a mensagem e os arquivos. Mesmo assim pergunta se os testes falharem ou forem interrompidos, ou se o programa estiver aberto e precisar fechar para gerar o exe. Sem descrição (ou sem nome e e-mail no git), abre o diálogo que pede nome, e-mail, arquivos e mensagem. Num repositório ainda vazio, o primeiro Enviar cria a `main` no GitHub. O rascunho: quem mexe no código (em geral uma sessão do Claude, pela regra do `CLAUDE.md` de `Scripts`) acrescenta nele uma linha por mudança, e o Dock o apaga depois do commit. Linhas vazias e as que começam com `#` ficam de fora.
- **Gerar** roda os passos do programa (venv, `pyinstaller`, `npm`, `csc`, cópia) e mostra a saída no Registro. Se o programa estiver aberto, pergunta antes de fechá-lo.
- **Abrir** abre o exe sempre que ele existe, na hora, sem conferir se o código é mais novo (o cartão sugere **Gerar exe** quando é). Sem exe, nos programas que o catálogo diz como rodar do código (`rodar`: Artemis, Verificador e Zeus), Abrir roda o código da pasta, pelo `.venv` da pasta (criado e posto em dia na hora). A saída vai para `%TEMP%\dock-saida`; se o programa fecha com erro, o fim dela aparece no registro. Nos outros, Abrir gera o exe antes quando ele falta.

## O próprio Dock

O Dock é um cartão como os outros (`substation_dock`, repo `juliodcj/substation_dock`), com Atualizar, Enviar e Gerar. O `Dock.exe` vai no git, para quem só atualiza não precisar compilar.

- Atualizar com o Dock aberto: o `Dock.exe` em uso é renomeado para `Dock.old.exe` (o Windows deixa renomear um exe aberto, não sobrescrever), o novo entra no lugar e o Dock oferece reabrir. O `Dock.old.exe` é apagado na abertura seguinte.
- Atualizar relê o `programas.json`: um programa novo no catálogo aparece sem reabrir.
- Enviar uma mudança no código do Dock gera o `Dock.exe` antes, para o exe no GitHub não ficar atrás do código.

## Compilar

- Primeira vez, ou sem Dock funcionando: `powershell -ExecutionPolicy Bypass -File ferramentas\compilar.ps1`.
- Depois: menu ⋯ do cartão Dock ▸ Gerar.
- Usa o `csc.exe` do .NET Framework 4 (`%WINDIR%\Microsoft.NET\Framework64\v4.0.30319`). C# 5: sem `$"..."`, sem `?.`, sem membros com `=>`.

## Catálogo (`programas.json`)

Cada programa tem `id`, `nome`, `tec`, `desc`, `repo`, `pastas` (nomes possíveis da pasta), `logo` (caminho SVG em caixa 16), `exe`, `abrir`, `rodar` (abrir pelo código: `venv`, `importa`, `cmd`, `args`), `processo` (para fechar antes de gerar), `fontes` e `ignorarFontes` (para saber se o exe está velho), `testes` (`cmd`, `args`, `quando`) e `gerar` (lista de passos: `venv`, `modulo`, `npm`, `icone`, `cmd`, `copiar`).

Marcadores nos comandos: `{raiz}` pasta do programa, `{tmp}` pasta temporária fora do OneDrive, `{venv}` python do `.venv`, `{python}` python instalado, `{csc}` compilador C#.

Pasta vizinha que não está no catálogo aparece também, com o que dá para descobrir dela. `ignorar` lista as pastas que nunca aparecem.

## Configuração de cada pessoa

`%APPDATA%\Dock\config.json`: pastas acrescentadas, programas ocultos (chave `tirados`), vista, tema e posição das janelas. Erros inesperados vão para `%APPDATA%\Dock\erros.txt`.

## Por que esta tecnologia

**C# WinForms**, compilado com o `csc.exe` do .NET Framework que já vem no Windows (C# 5).

- O Dock roda `git`, `explorer`, `pyinstaller`, `npm` e os executáveis dos programas. Isso pede um programa de desktop.
- O `csc.exe` está em toda máquina da empresa: compilar e rodar não pede instalação nem permissão de administrador.
- O código do `Painel.cs` dos projetos (git, stash, backup, gerar) é aproveitado quase como está.
- O executável fica com algumas centenas de KB e abre na hora. A vista compacta é um `Form` pequeno com `TopMost`, coisa simples no WinForms.

Descartados:

- **Webapp, ou HTML com casca:** o navegador não roda `git` nem grava arquivos (DLP). Precisaria de um servidor local, como o lançador C# do Circuits, com os problemas de porta e de perfil do Edge que ele teve.
- **Python + PySide6:** precisaria de Python e das dependências em cada máquina, ou de um exe de dezenas de MB. Para uma lista com botões, é peso sem ganho.
- **Script `.bat` ou PowerShell:** não mostra a situação de vários programas lado a lado nem dá retorno durante a operação.

## Desenho

- Gerar a página: `python design/montar.py`. Junta `design/temas.css` e o `bundle.css` do Grafite (`../manual/`) ao `dock.src.html`.
- Ver no navegador: a configuração `design` em `.claude/launch.json` serve a pasta `design/` na porta 8766.
- Publicado em https://claude.ai/artifact/VZui2bH5em568f8jbaKz6u.
