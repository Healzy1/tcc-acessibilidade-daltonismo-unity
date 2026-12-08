# Protótipo Experimental de Acessibilidade para Daltonismo (Unity · URP · C# · HLSL)

Protótipo interativo 3D desenvolvido em **Unity (URP + C# + HLSL)** como parte do meu **TCC**, projetado para comparar quatro abordagens de acessibilidade visual para pessoas com deficiência na visão de cores (CVD — Protanopia, Deuteranopia e Tritanopia) sob o mesmo layout e mesmas regras de tarefa.

> **Meu Papel e Escopo Visual:** Este protótipo foi desenvolvido **100% por mim** (arquitetura C#, 17 scripts em `Assets/AccessibilityPrototype/Scripts`, shader HLSL na URP, painel de acessibilidade em uGUI/TextMeshPro e montagem da cena experimental). Por se tratar de um **protótipo científico (TCC)**, o ambiente foi intencionalmente construído em **graybox com formas geométricas simples** para isolar variáveis de acessibilidade visual (cor, forma, contraste e filtro) sem ruído artístico.  
> **Nota sobre o repositório:** Projeto Unity `2022.3.62f3` **standalone e executável**, isolado do projeto acadêmico original contendo meu módulo `Assets/AccessibilityPrototype/` e apenas as dependências mínimas de execução da cena em `Assets/Dependencies/` (URP, TextMesh Pro, controlador de movimento/KCC, avatar ativo e skybox gratuito), sem incluir fases, rascunhos ou sistemas do restante da equipe.

---

## Capturas de Gameplay e Interface

| Trial A — Redundância Visual (formas ● ▲ ■) | Trial B — Botões e Ativação de Plataformas |
| :---: | :---: |
| ![Trial A - Redundância](screenshots/trial_a.png) | ![Trial B - Modo Base](screenshots/trial_b.png) |

| Painel de Acessibilidade em Tempo Real (`ESC` — uGUI + TextMeshPro) |
| :---: |
| ![Painel de Acessibilidade](screenshots/accessibility_menu.png) |

---

## Fluxo de Gameplay e Controles

O protótipo coloca o usuário em uma sequência controlada de duas tarefas interativas 3D idênticas sob qualquer uma das 4 condições de acessibilidade:

1. **Trial A (Portas)**: o jogador lê a instrução no ambiente (ex.: *"Abra a porta vermelha"* ou *"Abra a porta ● vermelha"* na condição Redundância) e interage com a porta correspondente. Portas incorretas permanecem fechadas e disparam feedback visual imediato.
2. **Trial B (Botões e Plataformas)**: o jogador pressiona o botão da cor/símbolo indicado para ativar o colisor e o caminho seguro da plataforma correspondente; em caso de queda durante a travessia, o sistema realiza respawn automático no checkpoint preservando a condição de acessibilidade ativa.
3. **Painel de Acessibilidade em Runtime**: a qualquer momento o usuário pode pausar e alternar a condição (`Base`, `Redundância`, `HUD Customizado`, `Filtro de Daltonismo`), tipo/intensidade do filtro e cores/escala/opacidade do HUD.

| Ação | Controle | Script Responsável |
| :--- | :--- | :--- |
| Movimentação e câmera 3D | `W` `A` `S` `D` + `Mouse` + `Espaço` | Controlador do Player |
| Interagir com portas (Trial A) e botões (Trial B) | `E` | `TrialADoor.cs` / `TrialBButton.cs` |
| Abrir/fechar Painel de Acessibilidade e Pausa | `ESC` | `PauseMenuController.cs` |
| Capturar bateria automatizada de screenshots | `P` | `ScreenshotCaptureManager.cs` |

---

## Principais Funcionalidades Implementadas

### 1. Orquestração de Condições em Runtime (`ConditionManager` + `ConditionVisibility`)
- Alternância imediata entre 4 condições experimentais (`Base`, `Redundancy`, `Custom`, `Filter`) sem recarregar cena.
- Atualização sincronizada de objetos redundantes na cena, instruções dos trials, customização de HUD e pós-processamento URP.

### 2. Shader HLSL de Pós-Processamento URP para Daltonismo (`FilterAssist.shader` + `FilterManager` + `FullScreenPassController`)
- Implementação autoral em **HLSL** para **Universal Render Pipeline (URP Full-Screen Pass)** baseada na formulação científica de **Melillo et al. (2017)** (*"Wearable Improved Vision System for Color Vision Deficiency Correction"*, DOI: `10.1109/JTEHM.2017.2679746`).
- Pipeline em espaço linear: conversão `RGB → LMS` → simulação de dicromacia (`Protanopia`, `Deuteranopia`, `Tritanopia`) → cálculo de erro e deslocamento (`ComputeShift`) → daltonização com mistura contínua por `_Intensity` (`0.0` a `1.0`).
- Instanciação segura de material em runtime (`EnsureRuntimeMaterialInstance` + limpeza em `OnDestroy`) para evitar mutação de assets do projeto e vazamentos de memória.

### 3. Customização Dinâmica de HUD (`CustomHUDManager` + `PauseMenuController`)
- Painel interativo de pausa e acessibilidade com troca de condição, tipo e intensidade de filtro, escala do HUD, cor do texto de instrução, cor de feedback, cor e opacidade do fundo.
- Captura e restauração automática dos estados padrão (`CaptureDefaultsIfNeeded` / `RestoreDefaults`) ao sair da condição customizada.

### 4. Mecânicas Interativas, Checkpoints e Feedback (`TrialA`, `TrialB`, `PlayerRespawn`)
- **Trial A (`TrialAManager`, `TrialADoor`)**: validação de porta correta/incorreta, animação de abertura, instrução dinâmica com ou sem símbolo redundante e feedback visual imediato (`SimpleTrialFeedback`, `WorldInstructionFader`).
- **Trial B (`TrialBManager`, `TrialBButton`)**: botões interativos com cooldown e animação, ativação seletiva de colisores e visuais das plataformas, sistema de queda com respawn automático por checkpoint (`CheckpointTrigger`, `PlayerRespawn`) e reaplicação automática da condição ativa após reset.

### 5. Pipeline Automatizado de Evidências Visuais (`ScreenshotCaptureManager`)
- Ferramenta auxiliar em C# integrada ao URP para capturar sistematicamente os comparativos de todas as condições e filtros nos Trials A e B.

---

## Arquitetura do Código (`Assets/AccessibilityPrototype/`)

| Arquivo | Responsabilidade |
| :--- | :--- |
| `Assets/AccessibilityPrototype/Scripts/ConditionManager.cs` | Orquestrador central das 4 condições experimentais (`Base`, `Redundancy`, `Custom`, `Filter`). |
| `Assets/AccessibilityPrototype/Scripts/ConditionVisibility.cs` | Controla visibilidade de marcadores/símbolos não cromáticos conforme a condição ativa. |
| `Assets/AccessibilityPrototype/Scripts/FilterManager.cs` | Gerencia modo de daltonismo, intensidade, material instanciado em runtime e ativação do pass URP. |
| `Assets/AccessibilityPrototype/Scripts/FullScreenPassController.cs` | Integra o material de filtro ao `FullScreenPassRendererFeature` da URP. |
| `Assets/AccessibilityPrototype/Shaders/Filter/FilterAssist.shader` | Shader HLSL full-screen (RGB ↔ LMS, simulação CVD e daltonização para Protan/Deutan/Tritan). |
| `Assets/AccessibilityPrototype/Scripts/CustomHUDManager.cs` | Customização em tempo real de escala, cores e opacidade de instruções, fundos e feedback. |
| `Assets/AccessibilityPrototype/Scripts/PauseMenuController.cs` | Interface de pausa e controles completos do painel de acessibilidade (uGUI / TextMeshPro). |
| `Assets/AccessibilityPrototype/Scripts/TrialAManager.cs` / `TrialADoor.cs` | Lógica de interação, validação de cor/símbolo e abertura das portas no Trial A. |
| `Assets/AccessibilityPrototype/Scripts/TrialBManager.cs` / `TrialBButton.cs` | Botões animados, ativação condicional de plataformas e reset do Trial B. |
| `Assets/AccessibilityPrototype/Scripts/PlayerRespawn.cs` / `CheckpointTrigger.cs` | Detecção de queda, checkpoints, eventos (`RespawnPointChanged`) e restauração de estado. |
| `Assets/AccessibilityPrototype/Scripts/SimpleTrialFeedback.cs` / `WorldInstructionFader.cs` | Feedback visual de erro/acerto e fade suave de instruções no mundo 3D. |
| `Assets/AccessibilityPrototype/Scripts/ScreenshotCaptureManager.cs` | Captura padronizada de evidências visuais em alta resolução. |

---

## Como Abrir e Rodar na Unity

1. Clone o repositório:
   ```bash
   git clone https://github.com/Healzy1/tcc-acessibilidade-daltonismo-unity.git
   ```
2. Abra a pasta no **Unity Hub** usando **Unity `2022.3.62f3`** (LTS · URP).
3. Abra a cena `Assets/AccessibilityPrototype/Scenes/TCC_Prototype.unity`.
4. Clique em **Play** e pressione `ESC` para testar todas as condições de acessibilidade em tempo real.

---

## Stack Técnica & Compatibilidade
- **Engine:** Unity `2022.3.62f3` LTS
- **Render Pipeline:** Universal Render Pipeline (URP) — Linear Color Space
- **Linguagens:** C# (Unity API, uGUI, TextMeshPro, URP) e HLSL

---

## Referência Científica
- Melillo, P. et al. (2017). *"Wearable Improved Vision System for Color Vision Deficiency Correction"*. IEEE Journal of Translational Engineering in Health and Medicine. DOI: `10.1109/JTEHM.2017.2679746`.

---

## Autor
**Healzy1** — Desenvolvedor Unity (C# e Aplicações Interativas)  
Portfólio: [healzy1.github.io/portfolio-unity](https://healzy1.github.io/portfolio-unity/) · GitHub: [github.com/Healzy1](https://github.com/Healzy1)
