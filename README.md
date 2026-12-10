<p align="center">
  <img src="docs/logo.png" width="128" alt="Odyssey LED Control">
</p>

<h1 align="center">Odyssey LED Control</h1>

<p align="center">
  Controle o <b>LED do logo da tampa</b> e a <b>retroiluminação do teclado</b> dos notebooks
  <b>Samsung Odyssey NP800G5M</b> — direto no Windows, sem os aplicativos da Samsung.
</p>

<p align="center">
  <img src="https://img.shields.io/badge/Windows-10%20%7C%2011-0078D6?logo=windows&logoColor=white" alt="Windows">
  <img src="https://img.shields.io/badge/.NET%20Framework-4.x-512BD4?logo=dotnet&logoColor=white" alt=".NET Framework">
  <img src="https://img.shields.io/badge/license-MIT-2ea44f" alt="MIT">
  <img src="https://img.shields.io/badge/vers%C3%A3o-1.1.0-e82e26" alt="Versão 1.1.0">
</p>

<p align="center">
  <img src="docs/screenshot-on.png" width="46%" alt="LED da tampa ligado e teclado no nível 3">
  <img src="docs/screenshot-off.png" width="46%" alt="LED da tampa desligado e teclado desligado">
</p>

---

## O problema

O **Samsung Odyssey NP800G5M** (2017) tem dois recursos de iluminação controlados
pelo firmware:

- o **LED vermelho do logo** na tampa;
- a **retroiluminação branca do teclado**, com quatro níveis (desligado, baixo,
  médio e máximo).

Os aplicativos recentes da Samsung — **Odyssey Control**, **Samsung Settings** e
o serviço do **Samsung System Event Controller** — deixaram de oferecer suporte
a essa linha. Em muitas instalações o controle simplesmente não aparece mais, e
o usuário fica sem como ligar/desligar o LED do logo ou ajustar o teclado.

Este projeto conversa **diretamente com o driver** `ACPI\SAM0426` usando o
protocolo **SABI** (o mesmo usado pelo serviço oficial), sem depender de nenhum
aplicativo, conta Samsung, serviço em segundo plano ou conexão com a internet.

## Recursos

- Liga/desliga o LED do logo com um clique (ou `Espaço` / `Enter`).
- Seletor rápido de teclado com os níveis **0 Off**, **1 Baixo**, **2 Médio** e
  **3 Máximo** (também pelas teclas `0`–`3`).
- Botão **Desligar todos os LEDs** (ou `Delete` / `Backspace`).
- Lê o nível real do teclado pelo firmware ao abrir.
- Salva as últimas preferências em JSON e reaplica no login com `--startup`.
- **CLI completa** para Agendador de Tarefas e scripts:
  `on`, `off`, `toggle`, `--kbd 0..3`, `--all off`, `--status`, `--version`.
- Instalador **por usuário**, sem administrador e sem UAC.
- Sem telemetria, sem rede, sem serviços e sem processos residentes.

> Desenvolvido e testado em um **Samsung Odyssey NP800G5M** (800G5M/800G5W),
> Windows 11, com o driver Samsung System Event Controller instalado.

## Requisitos

| Item | Requisito |
|---|---|
| Sistema | Windows 10 ou 11 (x64) |
| Runtime | .NET Framework 4.x (nativo do Windows) |
| Driver | **Samsung System Event Controller** — `ACPI\SAM0426` |
| Hardware | Notebook Samsung Odyssey NP800G5M (teclado retroiluminado) |

O driver já vem no notebook. Se a interface não for encontrada, verifique em
**Gerenciador de Dispositivos → Controladores de sistema** ou instale os drivers
da Samsung para o modelo. O aplicativo **não** usa os dispositivos `SAM0427`
nem outros barramentos: o `SAM0426` concentra os comandos SABI necessários.

## Download e instalação

Baixe o instalador **`OdysseyLidLedSetup.exe`** na aba
[**Releases**](../../releases).

1. Execute `OdysseyLidLedSetup.exe`.
2. Escolha criar atalho na área de trabalho, iniciar com o Windows e/ou abrir o
   aplicativo ao concluir.
3. Clique em **Instalar**.

O aplicativo é instalado em:

```text
%LOCALAPPDATA%\Programs\OdysseyLidLed
```

<p align="center">
  <img src="docs/setup.png" width="420" alt="Instalador do Odyssey LED Control">
</p>

Também é possível usar o **`OdysseyLidLed.exe`** de forma portátil, sem instalar.
Nesse caso, os atalhos e a inicialização automática não são criados.

> O executável não é assinado digitalmente. Se o SmartScreen aparecer, clique em
> **Mais informações → Executar assim mesmo**. O código-fonte completo está neste
> repositório e pode ser compilado localmente.

### Desinstalação

Use **Configurações → Aplicativos → Odyssey LED Control** ou o atalho do Menu
Iniciar. Também é possível executar:

```bat
Uninstall.exe /uninstall
```

As preferências em `%LOCALAPPDATA%\OdysseyLidLed\settings.json` são mantidas
para uma eventual reinstalação.

## Como usar

### Interface gráfica

| Ação | Como fazer |
|---|---|
| Ligar/desligar o LED da tampa | Clique no logo hexagonal, ou `Espaço` / `Enter` |
| Nível do teclado | Clique em **0**, **1**, **2** ou **3**, ou use as teclas `0`–`3` |
| Desligar tudo | Botão **Desligar todos os LEDs**, ou `Delete` / `Backspace` |
| Iniciar com o Windows | Chave **Iniciar com o Windows** |
| Fechar | `X` no canto superior direito, ou `Esc` |
| Mover a janela | Arraste qualquer área vazia |

O nível exibido para o teclado é lido do firmware ao abrir o aplicativo. O estado
do LED da tampa não é legível neste modelo; o app mantém o último estado aplicado
no arquivo de preferências (veja abaixo).

### Linha de comando (CLI)

O mesmo executável aceita argumentos e **não abre janela**:

```bat
OdysseyLidLed.exe on                 :: liga o LED da tampa
OdysseyLidLed.exe off                :: desliga o LED da tampa
OdysseyLidLed.exe toggle             :: alterna o LED da tampa

OdysseyLidLed.exe --kbd 0            :: teclado desligado
OdysseyLidLed.exe --kbd 1            :: teclado baixo
OdysseyLidLed.exe --kbd 2            :: teclado médio
OdysseyLidLed.exe --kbd 3            :: teclado máximo
OdysseyLidLed.exe --kbd              :: consulta o nível atual
OdysseyLidLed.exe --kbd=2            :: forma alternativa

OdysseyLidLed.exe --all off          :: desliga o LED da tampa e o teclado
OdysseyLidLed.exe --startup          :: aplica as preferências salvas (login)
OdysseyLidLed.exe --status           :: mostra o estado conhecido
OdysseyLidLed.exe --version          :: mostra a versão
```

Também são aceitos `off`, `low`, `medium`/`medio`, `high`/`max` no lugar de
`0`–`3` (por exemplo, `--kbd max`).

#### Códigos de saída

| Código | Significado |
|---|---|
| `0` | sucesso |
| `1` | argumento ou nível inválido |
| `2` | interface do driver não encontrada |
| `3` | não foi possível abrir o dispositivo |
| `4` | o firmware recusou o comando / erro inesperado |

#### Agendador de Tarefas

Exemplo para desligar tudo ao entrar no Windows:

```bat
schtasks /Create /TN "Odyssey LEDs off" /SC ONLOGON /TR "\"%LOCALAPPDATA%\Programs\OdysseyLidLed\OdysseyLidLed.exe\" --all off"
```

Ou crie a tarefa pelo Assistente do Windows apontando para o executável com o
argumento `--all off` (o assistente também permite gatilhos de bloqueio da
estação).

## Preferências e restauração automática

O aplicativo grava as preferências em:

```text
%LOCALAPPDATA%\OdysseyLidLed\settings.json
```

Exemplo:

```json
{
  "lidOn": true,
  "lidCaptured": true,
  "keyboardLevel": 2,
  "keyboardCaptured": true,
  "startWithWindows": true,
  "savedAt": "2026-12-10T19:30:00"
}
```

- A interface lê o nível real do teclado e sincroniza o JSON.
- `--startup` reaplica o LED da tampa e o nível do teclado salvos.
- A opção **Iniciar com o Windows** cria a entrada em
  `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` com `--startup`.
- O estado do LED da tampa não pode ser lido pelo protocolo; por isso ele é
  mantido localmente. Se outro programa alterar o LED, use `on` ou `off` uma vez
  para ressincronizar.

## Compilação

Não é necessário Visual Studio nem .NET SDK. O projeto usa o compilador C# que
acompanha o .NET Framework:

```bat
build.bat
```

Saídas em `dist\`:

| Arquivo | Descrição |
|---|---|
| `dist\OdysseyLidLed.exe` | aplicativo (GUI + CLI) |
| `dist\OdysseyLidLedSetup.exe` | instalador com o aplicativo embutido |

Para limpar as saídas:

```bat
build.bat clean
```

Requisitos: Windows 10/11 e `csc.exe` em
`%WINDIR%\Microsoft.NET\Framework64\v4.0.30319`. O script compila com
`/optimize+`, sem PDBs, e incorpora ícone e manifesto DPI.

### Empacotando uma release

1. Atualize a versão em `src\App\AppInfo.cs` (`Version`).
2. Gere a build limpa:

   ```bat
   build.bat clean
   build.bat
   ```

3. Compacte `OdysseyLidLed.exe`, `OdysseyLidLedSetup.exe`, `README.md` e
   `LICENSE` em um ZIP e anexe-o à release do GitHub.
4. Publique também os hashes SHA-256 dos executáveis (o release 1.1.0 inclui um
   `SHA256SUMS.txt` no pacote).

O `OdysseyLidLedSetup.exe` já contém o aplicativo embutido como recurso
`Payload.exe`, portanto o usuário final só precisa dele.

### Ferramenta de diagnóstico

`tools\KeyboardProbe.exe` permite testar o protocolo SABI do teclado em outro
modelo antes de adaptar o código:

```bat
%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe /target:exe /out:KeyboardProbe.exe tools\KeyboardProbe.cs
KeyboardProbe.exe get
KeyboardProbe.exe 2
KeyboardProbe.exe cycle
```

## Estrutura do projeto

```text
src/
├── App/
│   ├── AppInfo.cs          nome, versão e identificadores de compatibilidade
│   ├── AssemblyInfo.cs     metadados do executável
│   └── Program.cs          bootstrap da GUI + parser da CLI
├── Core/
│   ├── KeyboardLevels.cs   níveis 0–3, rótulos e nomes para o console
│   ├── Settings.cs         preferências em JSON (settings.json)
│   └── StartupEntry.cs     entrada HKCU\...\Run
├── Hardware/
│   └── SamsungSabi.cs      IOCTL, enumeração do SAM0426 e comandos SABI
├── UI/
│   ├── MainForm.cs         janela, controles e interação
│   └── LogoArt.cs          desenho vetorial do logo hexagonal
└── Setup/
    ├── OdysseyLidLedSetup.cs  instalador/desinstalador
    └── AssemblyInfo.cs
assets/                     ícone e manifesto (DPI/asInvoker)
tools/                      KeyboardProbe (diagnóstico)
docs/                       capturas de tela e logo do README
```

### Separação de camadas

```text
     CLI (Program) ─────┐
                        ├──▶ Core (preferências)
     GUI (MainForm) ────┤
                        └──▶ Hardware (SamsungSabi)
                                  │
                                  └──▶ driver ACPI\SAM0426
```

- **Hardware** não conhece Flutter, janelas, JSON nem preferências: só monta o
  buffer SABI e chama `DeviceIoControl`.
- **Core** guarda estado/preferências e inicialização automática.
- **UI** e **CLI** são as duas únicas portas de entrada.
- **Setup** é um executável separado que embute o app como recurso `Payload.exe`.

## Como funciona (protocolo SABI)

O driver expõe a interface de dispositivo:

```text
{53567919-4a93-414f-9772-7171da240ecf}
```

O aplicativo envia `DeviceIoControl` com o código **`0x82774004`** e um buffer de
21 bytes:

| Offset | Tam. | Campo |
|---|---|---|
| 0 | 2 | `SAFN` = `0x5843` (método ACPI `CSFI`) |
| 2 | 1 | `SASB` — subsistema: `0x7A` tampa, `0x78` teclado |
| 3 | 1 | reservado |
| 4 | 1 | `rflg` — resposta (`0xAA` = sucesso) |
| 5 | 1 | `gunm` — método/comando |
| 6 | 15 | `guds` — parâmetros |

### Handshake

Antes de cada operação o app envia `gunm = 0xBB`, `guds[0] = 0xAA` e espera
`gunm = 0xDD`, `guds[0] = 0xCC`.

### LED do logo (`SASB 0x7A`)

| Byte | Valor | Significado |
|---|---|---|
| `gunm` | `0x82` | `GUNM_SET` |
| `guds[0]` | `0xA6` | item do LED do logo |
| `guds[1]` | `0x14` | ação de configuração |
| `guds[2]` | `0x82` / `0x81` | ligado / desligado |

### Retroiluminação do teclado (`SASB 0x78`)

**Definir nível** — `gunm = 0x82` (`GUNM_SET`), `guds[0] = 0..3`:

| `guds[0]` | Nível | Rótulo |
|---|---|---|
| `0x00` | 0 | Off |
| `0x01` | 1 | Baixo |
| `0x02` | 2 | Médio |
| `0x03` | 3 | Máximo |

**Ler nível** — `gunm = 0x81` (`GUNM_GET`); a resposta traz:

| Byte da resposta | Significado |
|---|---|
| `response[5]` (`guds[0]`) | nível atual (0–3) |
| `response[6]` (`guds[1]`) | quantidade de níveis (4 neste modelo) |

> Mapeamento validado no NP800G5M: após `SET 0..3`, o `GET` retorna exatamente
> o nível aplicado, com `guds[1] = 4`. Em modelos sem teclado retroiluminado o
> firmware pode recusar o comando; a CLI retorna o código `4`.

## Compatibilidade

- **Testado:** Samsung Odyssey **NP800G5M** (2017), Windows 11.
- **Requisito:** `ACPI\SAM0426` com o Samsung System Event Controller.
- Outros modelos Odyssey/Samsung podem usar SASB/opcodes diferentes. Use
  `tools\KeyboardProbe.exe` e `--status` para diagnosticar antes de adaptar.
- O LED da tampa **não** informa estado real pelo SABI neste modelo; o app
  mantém o último estado aplicado.

## Solução de problemas

**“Interface do driver Samsung (`ACPI\SAM0426`) não encontrada.”**

O driver Samsung System Event Controller não está instalado ou está desativado.
Verifique em **Gerenciador de Dispositivos → Controladores de sistema**.

**“Não foi possível abrir o dispositivo” (erro 5).**

Feche o Odyssey Control/Samsung Settings e tente novamente. Em alguns modelos
pode ser necessário executar uma vez como administrador; no NP800G5M não foi.

**O teclado não muda de nível.**

Confirme que o modelo tem teclado retroiluminado. Rode
`OdysseyLidLed.exe --kbd` para ver se o firmware responde. Se responder mas a
luz não mudar, outro programa Samsung pode estar sobrescrevendo o estado.

**O LED da tampa não muda.**

Feche o Odyssey Control e outros utilitários Samsung. Use `on`/`off` para
ressincronizar o estado salvo.

**Reinstalar/desinstalar falha.**

Feche o Odyssey LED Control antes. O instalador detecta o processo aberto e pede
para fechá-lo.

**SmartScreen / antivírus.**

O executável não é assinado digitalmente. O código-fonte completo está neste
repositório e pode ser compilado localmente com `build.bat`.

## Segurança e privacidade

- Usa exatamente os comandos SABI do serviço oficial; não envia SMIs
  desconhecidos.
- Não requer administrador neste modelo.
- Não acessa a internet, não tem telemetria e não deixa processos residentes.
- O instalador é por usuário e grava apenas atalhos, a entrada de inicialização
  e a chave de desinstalação em `HKCU`.
- O código é pequeno e auditável: toda a comunicação com o hardware está em
  `src/Hardware/SamsungSabi.cs`.

## Changelog

### 1.1.0

- Suporte à retroiluminação do teclado (níveis 0–3), na GUI e na CLI.
- Leitura do nível real do teclado pelo firmware.
- Novo botão **Desligar todos os LEDs**.
- CLI: `--kbd`, `--kbd=`, `--all off`, `--status`, `--version`.
- Preferências em JSON com restauração no login (`--startup`).
- Código separado em `App`, `Core`, `Hardware`, `UI` e `Setup`.
- Saída de console corrigida para pipes e redirecionamentos.

### 1.0.0

- Controle do LED do logo da tampa.
- Instalador por usuário e CLI `on`/`off`/`toggle`.

## Créditos

- Protocolo SABI documentado pelo driver Linux
  [`samsung-galaxybook`](https://github.com/joshuagrisham/samsung-galaxybook)
  (Joshua Grisham).
- Comandos do LED e do teclado identificados por engenharia reversa do serviço
  oficial do Odyssey Control e validados no hardware.
- Símbolo hexagonal recriado em vetor a partir da identidade visual da linha
  Odyssey.

## Licença

Distribuído sob a licença **MIT**. Veja [LICENSE](LICENSE).

## Aviso legal

Projeto não oficial, sem vínculo com a Samsung. “Samsung”, “Odyssey” e os
símbolos associados pertencem à Samsung Electronics. Use por sua conta e risco.

---

## English overview

**Odyssey LED Control** is a small Windows utility for the **Samsung Odyssey
NP800G5M** that controls:

- the **red lid logo LED** (on/off), and
- the **keyboard backlight** at levels **0–3** (off, low, medium, max).

Recent Samsung apps dropped support for this model. This tool talks directly to
the **Samsung System Event Controller** driver (`ACPI\SAM0426`) through the same
SABI protocol, with no Samsung service, account or network access.

### Usage

GUI: click the hexagon to toggle the lid LED, pick a keyboard level (0–3), or
press **Desligar todos os LEDs**.

CLI:

```bat
OdysseyLidLed.exe on | off | toggle
OdysseyLidLed.exe --kbd 0..3      :: set keyboard level
OdysseyLidLed.exe --kbd           :: read current level
OdysseyLidLed.exe --all off       :: turn both LEDs off
OdysseyLidLed.exe --startup       :: reapply saved settings
OdysseyLidLed.exe --status        :: show known state
```

Settings are stored in `%LOCALAPPDATA%\OdysseyLidLed\settings.json` and can be
reapplied at logon through the optional **Start with Windows** entry.

### Build

Requires Windows 10/11 and the .NET Framework 4.x C# compiler (no SDK or Visual
Studio):

```bat
build.bat
```

Outputs `dist\OdysseyLidLed.exe` (GUI + CLI) and
`dist\OdysseyLidLedSetup.exe` (per-user installer). MIT licensed; not affiliated
with Samsung.
