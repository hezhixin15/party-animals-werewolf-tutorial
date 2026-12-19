# Demonstração do Tutorial de Lobisomem de Party Animals (Projeto de Fã Não Oficial)

<p align="center">
  <a href="README.md">English</a> &nbsp;|&nbsp;
  <a href="README.zh-CN.md">简体中文</a> &nbsp;|&nbsp;
  <strong>Português (Brasil)</strong> &nbsp;|&nbsp;
  <a href="README.ja.md">日本語</a> &nbsp;|&nbsp;
  <a href="README.th.md">ไทย</a> &nbsp;|&nbsp;
  <a href="README.zh-TW.md">繁體中文（台灣）</a> &nbsp;|&nbsp;
  <a href="README.es-ES.md">Español (España)</a> &nbsp;|&nbsp;
  <a href="README.ko.md">한국어</a> &nbsp;|&nbsp;
  <a href="README.fr.md">Français</a> &nbsp;|&nbsp;
  <a href="README.de.md">Deutsch</a>
</p>

> **Declaração não oficial**: Este projeto é um trabalho não oficial de ensino de fãs feito por jogadores. Não tem nenhuma conexão com oParty Animals oficial e seus desenvolvedores e editores, e não foi oficialmente autorizado ou reconhecido. Os direitos autorais e marcas registradas do nome deParty Animals, nomes de personagens e configurações relacionadas pertencem aos seus detentores de direitos.
>
> **Totalmente gratuito**: Este projeto não possui compras no aplicativo, publicidade ou conteúdo pago, **não aceita qualquer forma de doação ou patrocínio** e não possui canais de pagamento; se alguém cobrar ou solicitar doações em nome deste projeto, será tudo uma representação.
>
> Apenas para fins de aprendizagem e comunicação. Caso o detentor dos direitos acredite que o conteúdo é impróprio, entre em contato conosco através do Issue e tratarei do assunto imediatamente ou o retirarei das prateleiras.

Usando corredores 3D + personagens controláveis, as regras do modo de matar lobisomemParty Animals e a jogabilidade de 24 identidades são transformadas em um ensino interativo que pode ser operado por você mesmo. Cada personagem tem um nível independente: cartão de função → cartão de explicação → passo a passo da missão → votação na reunião → 3 questionários.

Atualmente suporta apenas controle de teclado e mouse

## download

Acesse a página **Lançamentos(https://github.com/hezhixin15/party-animals-werewolf-tutorial/releases/latest)** para fazer o download (escolha um):

| Arquivo | Tamanho | Descrição |
| --- | --- | --- |
| `PartyAnimals_WerewolfTutorial_Setup.exe` | 168,5MB | **Recomendado**. Clique duas vezes para instalar no diretório do usuário atual (não são necessários direitos de administrador) e crie automaticamente um atalho na área de trabalho/menu iniciar; o diretório de instalação vem com o` 卸载程序.exe`, que também pode ser desinstalado em “Configurações → Aplicativos” ou “Programas e Recursos” no painel de controle |
| `PartyAnimals_WerewolfTutorial_Portable.exe` | 58,5 MB | Arquivo único sem instalação, clique duas vezes para reproduzir. A primeira inicialização será descompactada automaticamente para`%LOCALAPPDATA%\MengshouParty\Corridor3D`e, em seguida, iniciada diretamente |
| `Corridor3D_Win64.zip` | 46,9MB | Pacote compactado sem instalação, clique duas vezes em`Corridor3D.exe`após a descompactação (todos os arquivos devem ser colocados no mesmo diretório) |

- Requisitos do sistema:Windows10/11 64 bits; não são necessárias bibliotecas de tempo de execução adicionais ou .NET.
- Após a conclusão da instalação, clique duas vezes no atalho "Party Animals ·Werewolf Killing Tutorial Demonstration" na área de trabalho para iniciar.
- O programa não é assinado digitalmente. Se aparecer “Windowsprotegeu seu computador”, basta clicar em “Mais informações → Executar mesmo assim”.
- Consulte`SHA256SUMS.txt`na versão para obter o valor de verificação SHA-256 de cada anexo.



## Conteúdo e recursos

- **24 personagens todos treináveis**: Assassino que muda de rosto, Homem Amendoim + 22 testes de personagem (11 bons cidadãos, 7 assassinos, 4 neutros).
- **Cena do Corredor 3D**: Corredor em forma de U (seção de retorno de 14 metros), 6 NPCs numerados de 1 a 6, "Botão de Reunião de Emergência" vermelho, discurso/votação/votação de reunião.
- **Ciclo fechado de ensino completo**: Elenco → Cartão de explicação (função/acampamento/habilidade/objetivo/simplificação de ensino) → tarefas de 2 a 3 etapas → cartão de liquidação → 3 questionários (você pode pular uma única pergunta ou pular todas).
- **Você pode aprender mesmo se morrer em batalha**: Após serem atacados, Anchorman e Screamer colidiram, caíram no chão e se transformaram em cinza. Então eles entraram automaticamente na reunião. O botão de votação dos jogadores mortos não era selecionável e eles só podiam assistir à votação.
- **Suporta 1K / 2K / 4K**: amostragem de 96px de fonte dinâmicaTMP, conjunto de imagens únicas de 4096; a interface é dimensionada de acordo com 1920×1080.
- **10 idiomas de interface**: Chinês Simplificado, Português (Brasil), Japonês, ไทย, Chinês Tradicional (Taiwan), Español (Espanha), 한국어, Français, Deutsch, Inglês. Pressione o idioma do sistema pela primeira vez para selecionar automaticamente (os idiomas do sistema não suportados voltam para o inglês); pressioneESCno jogo e clique em "语言管理" abaixo do ícone do globo no canto superior direito para mudar a qualquer momento e lembrar da seleção; o instalador e o desinstalador também suportam esses 10 idiomas.
- **Fonte de código aberto**: A interface usaNoto Sans SC/Noto Sans KR/Noto Sans Thai(todosSIL OFL 1.1), que podem ser distribuídos gratuitamente com o projeto.

## operar

| Botão | Função |
| --- | --- |
| --- | --- |
| Deslize o mouse | Girar a perspectiva (Q/E pode ser girado com o teclado) |
| --- | --- |
| F | Interação: diálogo, puxar o botão de conferência de emergência (dentro de 2 metros); Homem Engenheiro/Assassino Comum pressione e segure próximo à tampa do bueiro por cerca de 1 segundo para perfurar |
| --- | --- |
| C | Cópias/transformações matadoras que mudam de rosto; no teste, utiliza habilidades como invisibilidade/rolamento/mudo |
| --- | --- |
| --- | --- |
| --- | --- |
| R | Reinicie este nível |
| --- | --- |


## Fontes e licenciamento

- **Este projeto adota uma licença personalizada "Somente para uso comercial"**: ConsulteLICENSE(LICENSE). Você pode estudar, pesquisar, modificar, criar trabalhos secundários e compartilhar publicamente livremente. **Exceto que não pode ser usado para fins comerciais** (produtos pagos, monetização de publicidade, compras no aplicativo, crowdfunding, uso comercial corporativo, personalização paga, etc. são todos para fins comerciais).
- Fonte da interface: **Noto Sans SC/ KR / Thai **, SIL Open Font License 1.1, consulteOFL.txt(小游戏/Corridor3D/Assets/Fonts/OFL.txt) para o texto completo da licença. As fontes são distribuídas sob sua licença original e não estão sujeitas à cláusula de não uso comercial acima.
- Os recursos próprios doUnity/ Unity Engine (fonteLiberationSansdoTMP, atlasEmojiOne, etc.) também são distribuídos de acordo com sua licença original, e as instruções de atribuição permanecem dentro do`Assets/TextMesh Pro/`.
- Os direitos autorais do nome, nome do personagem e configurações relacionadas deParty Animals pertencem ao detentor dos direitos e **não estão dentro do escopo da licença acima**. Este projeto não tem ligação com o detentor dos direitos.

## Use IA para ajudá-lo a memorizar apresentações de personagens (opcional)

O` 狼人杀/狼人杀人物介绍.xlsx`no armazém é a tabela de introdução de personagens. Você pode enviá-lo para a IA com este prompt:

```text
你现在扮演面试官，只根据我提供的文档内容向我提问。
每次只问一道题；我答错或说不知道时，请直接告诉我正确答案并解释，然后记下这道题。
等我说“可以了”再问下一题。全部考完后，根据我的答题情况打一个 0~100 分的评分，并指出薄弱点；
然后重新开始一轮，专门考上一轮答错或不会的题。现在开始第一题。
```


## Feedback e Contribuições

Problemas, comentários sobre bugs ou sugestões são bem-vindos. Os PRs também podem corrigir a cópia e complementar o ensino da função. Use seu próprio texto/materiais originais ou materiais licenciados de código aberto ao enviar conteúdo. Não carregue arte oficial, áudio, logotipos ou materiais não autorizados. Este projeto não recebe doações ou patrocínios.

Parte do código e traduções deste projeto foram gerados por IA
