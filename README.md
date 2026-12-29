# Chat P2P

Aplicativo de chat para Windows feito em C# com WPF. A comunicação entre duas instâncias usa TCP e cada participante pode iniciar uma escuta ou conectar-se ao endereço e à porta de outro participante.

## Requisitos

- Windows com suporte ao WPF.
- .NET SDK compatível com `net6.0-windows` instalado.

O projeto atualmente tem como alvo o .NET 6. Essa versão está fora de suporte; para uso continuado, considere migrar para uma versão do .NET ainda suportada.

## Compilar e executar

No PowerShell ou Prompt de Comando, navegue até a pasta do projeto e execute:

```powershell
dotnet restore
dotnet build
dotnet run
```

Também é possível usar `build.bat`, que restaura e compila o projeto e oferece a opção de executá-lo, ou `run.bat` para iniciar com `dotnet run`.

## Teste local

1. Inicie duas instâncias do aplicativo.
2. Na primeira, informe seu nome, mantenha a porta local `5000` e clique em **Iniciar Escuta**.
3. Na segunda, informe seu nome, mantenha o IP de destino `127.0.0.1` e a porta de destino `5000`, depois clique em **Conectar**.
4. Envie mensagens usando o botão **Enviar** ou a tecla Enter. Use **Desconectar** para encerrar a sessão.

Para conversar entre computadores, a máquina que está escutando precisa estar acessível pelo IP e pela porta escolhidos. O firewall pode precisar permitir conexões TCP nessa porta. Conexões pela internet também podem exigir configuração de roteador ou NAT; o aplicativo não faz travessia automática dessas redes.

## Estrutura

| Arquivo | Finalidade |
|---|---|
| `App.xaml` e `App.xaml.cs` | Inicialização do aplicativo WPF |
| `MainWindow.xaml` | Interface do chat |
| `MainWindow.xaml.cs` | Escuta, conexão, envio e recebimento TCP |
| `ChatP2P.csproj` | Configuração do projeto e framework de destino |
| `build.bat` | Restaura, compila e opcionalmente executa |
| `run.bat` | Executa com `dotnet run` |

## Limitações e segurança

- A comunicação é texto simples, sem criptografia nem autenticação. Use somente em redes confiáveis; não envie informações sensíveis.
- O aplicativo aceita uma conexão por vez e não implementa descoberta automática de participantes.
- A conexão depende de os dois computadores conseguirem alcançar o endereço e a porta TCP configurados.
