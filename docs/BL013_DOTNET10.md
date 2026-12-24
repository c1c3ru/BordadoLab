# BL-013 · Migração para .NET 10 LTS

Core e Tests usam `net10.0`. Desktop usa `net10.0-windows` e WinForms. O [global.json](../global.json) aceita versões estáveis do SDK 10.0 a partir de 10.0.100. O CI solicita 10.0.x. As nove propriedades de estado das prévias são preenchidas em tempo de execução. O atributo DesignerSerializationVisibility.Hidden exclui apenas essas propriedades da serialização do designer (WFO1000). Os avisos de compilação continuam tratados como erros.

## Regressão de arquivos

A [execução de referência em Windows](https://github.com/c1c3ru/BordadoLab/actions/runs/51686512605) mediu os bytes no .NET 8.0.34 antes de alterar os projetos. O teste [RuntimeParityTests](../Tests/RuntimeParityTests.cs) usa uma única arte PLT sintética de 7 × 3 mm em duas configurações. As saídas de linha tiveram 623 bytes em DST e 892 em CSV. As mistas tiveram 662 e 967 bytes. O teste compara SHA-256 dos bytes DST e do texto CSV em UTF-8 com quebra LF explícita para reproduzir o mesmo conteúdo entre plataformas. Os arquivos de usuário continuam com o comportamento anterior.

Qualquer divergência exige investigar pontos, modos, trajetos, precisão e formatação antes de aceitar outra referência. Os dois arquivos de controle do leitor independente continuam separados desse teste.

## Windows e teste local

O alvo de QA é Windows x64. Na [execução 51686918009](https://github.com/c1c3ru/BordadoLab/actions/runs/51686918009), o Windows Server 2025 x64 (build 26100) compilou com o SDK 10.0.405. O executável abriu e fechou com a CLR local, com os dois runtimes na versão 10.0.16. Os quatro hashes coincidiram com as referências do .NET 8. O CI usa um agente Windows com SDK instalado e registra a versão observada. A compilação não certifica todas as edições do Windows. Windows de estação de trabalho em instalação limpa, sem SDK e desconectado da rede, requer evidência própria.

1. Em uma máquina de desenvolvimento, siga as instruções de [publicação em pasta nova](../README.md#ci-e-entrega-para-windows). Verifique a versão selecionada com `dotnet --version`. Mantenha toda a pasta do candidato.
2. Para validar offline, copie a pasta e o script `tools/verify_windows.ps1` do mesmo commit para uma estação x64 limpa e desconectada, sem SDK nem runtime compartilhado. Use PowerShell de 64 bits e execute `.\verify_windows.ps1 -PackagePath .\app` onde `app` contém o executável. O script não instala nada, não chama o SDK e encerra somente a instância que abriu.
3. Registre Windows, arquitetura, identificação do pacote, runtimes incluídos e resultado da abertura e fechamento da janela. Verifique o exemplo sintético também manualmente. Registre os resultados em #26 e #6 sem anexar artes privadas.

O script verifica os dois runtimes incluídos, o exemplo, a janela principal e o caminho da CLR carregada. O processo filho recebe PATH sem SDK e uma raiz .NET sem runtime global. Esse isolamento não desconecta a rede nem remove SDKs da máquina anfitriã.

## Atualização e reversão

Para atualizar o runtime autocontido, instalar o SDK 10.0 estável atualizado na máquina de compilação, restaurar, repetir testes e publicar integralmente em diretório novo. Verificar as versões efetivas no arquivo runtimeconfig e no registro do teste. Atualizar apenas o SDK do operador não substitui o runtime incluído no pacote. Seguir o [ciclo de suporte oficial](https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core).

Se houver regressão, suspender a distribuição do candidato, conservar os registros, voltar ao último pacote de QA verificado em pasta separada e reverter a migração via PR. A base anterior com .NET 8 serve para comparação controlada e não está qualificada para produção. Revalidar as saídas e o CI. Sem criação de tags, versionamento por feature ou publicação de release.
