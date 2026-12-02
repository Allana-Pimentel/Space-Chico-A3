# Space Chico: O Pântano Bioluminescente 🚀🐱

> **Jogo 2D de Plataforma Retrô desenvolvido em Unity 6 (`6000.5.6f1`)**  
> *Projeto Acadêmico de Ciência da Computação / Jogos Digitais*

---

## 🎮 Sobre o Jogo

**Space Chico** conta a história do gatinho astronauta Chico, cuja nave sofre uma pane no propulsor quântico e cai em um misterioso planeta alienígena repleto de pântanos bioluminescentes. Para consertar sua nave e voltar para casa, Chico precisa explorar o pântano, coletar cristais energéticos para abastecer sua pistola laser, escalar vinhas, enfrentar criaturas gosmentas e derrotar o temível **Monstro do Pântano** para recuperar o Propulsor Quântico.

---

## ✨ Mecânicas Principais

- **Movimentação Ágil & Pulo Duplo:** Controle responsivo com amortecimento, inércia suave e pulo duplo acrobático com partículas de energia ciano.
- **Escalada em Vinhas:** Subida e descida suave em cipós bioluminescentes, com centralização automática e salto lateral para fora da vinha.
- **Pistola Laser & Tiro Carregado (Mega Shot):**
  - Chico inicia a campanha com **0 tiros**.
  - Cada **Cristal Quântico Azul** coletado fornece **+1 Tiro de Laser**. A munição é **ilimitada** e **acumulativa entre as fases**.
  - **Tiro Normal (1 Cristal):** Toque rápido no botão para disparar um feixe veloz (1 de dano).
  - **Super Plasma Carregado (3 Cristais):** Segure o botão de tiro (~1.15s) para carregar uma enorme esfera de plasma que causa **3 de dano**, perfura múltiplos inimigos e vaporiza o cuspe ácido do Boss!
  - **Alerta de Sem Cristais:** Ao tentar atirar sem munição, a arma emite clique de esgotada e o HUD sinaliza *"⚠ SEM MUNIÇÃO (STOMP)"*.
- **Painel de HUD Unificado (Traje Espacial):**
  - Caixa de diagnóstico translúcida no topo esquerdo unindo os corações de vida, o contador de munição com ícone de cristal e a **Barra de Carga de Energia** em tempo real.
- **Pulo Esmagador (Stomp):** Pise na cabeça dos inimigos para eliminá-los sem gastar munição e ganhar impulso vertical para alcançar novas plataformas.
- **Boss Fight Estratégica em 2 Fases:**
  - **Fase 1:** O Monstro do Pântano realiza investidas, saltos pesados e dispara gosmas ácidas balísticas pela boca.
  - **Fase 2 (Enfurecido):** Fica avermelhado, acelera sua perseguição e cadência de cusparadas.
  - **Ponto Fraco no Topo:** Acerte 3 pisões precisos na cabeça do Boss (4 de dano cada) ou 12 disparos de laser para derrotá-lo e libertar o Propulsor Quântico!
- **Abertura Cinematográfica Completa:**
  - Letreiro estelar em perspectiva 3D estilo *Star Wars*.
  - A nave corta a tela cruzando o espaço rumo ao planeta desconhecido.
  - Queda da nave com o Chico dentro, ejeção suave no solo e animação de tontura com estrelinhas orbitando seu capacete.
  - **Terminal Holográfico do Computador de Bordo:** Surge logo após Chico sacudir a cabeça e acordar da tontura, passando as diretrizes de munição e combate exatamente no momento em que o controle é entregue ao jogador.
- **Comemoração de Vitória:** Após derrotar o Boss e pegar o Propulsor, Chico comemora com saltos alegres segurando a peça da nave antes de abrir a tela de conclusão.

---

## ⌨️ Controles

| Ação | Teclas |
| :--- | :--- |
| **Mover / Andar** | `Setas Esquerda / Direita` ou `A / D` |
| **Pular / Pulo Duplo** | `Barra de Espaço` / `W` / `Seta Cima` |
| **Atirar (Laser)** | `J` / `F` / `X` / `Z` / `C` / `K` / `E` / `Shift` / `Clique Esquerdo` |
| **Subir / Descer Vinhas** | `W / S` ou `Setas Cima / Baixo` |
| **Pular da Vinha** | `Barra de Espaço` + Direção |
| **Pausar o Jogo** | `Esc` |

---

## 🏛️ Arquitetura do Código

O projeto conta com mais de **2.100 linhas de código C# limpo e modular**, estruturado em scripts divididos por responsabilidade única:

```
Assets/_SpaceChico/Scripts/
├── Combat/          # LaserBolt, BossSpitProjectile, Hazard, IDamageable
├── Core/            # GameManager, AudioManager, CameraFollow, Parallax, VFX e Layers
├── Enemies/         # SlimeCrawler, BossSwamp (2 fases com spit), WeakPoint
├── Items/           # Pickup (Cristais = Munição, Frutas = Vida), ShipPart e Vine
├── Player/          # PlayerController (física, tiro e pulo duplo), PlayerStats e StompFoot
└── UI/              # Menus (Principal com botão Sair, Pausa, Game Over, HUD e IntroCutscene)
```

---

## 🚀 Como Executar o Projeto

### A. Na Unity
1. Clone o repositório:
   ```bash
   git clone https://github.com/Allana-Pimentel/Space-Chico-A3
   ```
2. Abra o **Unity Hub** e adicione o projeto selecionando a pasta `SpaceChico`.
3. Certifique-se de usar o **Unity 6 (`6000.5.6f1`)** ou superior.
4. Abra a cena do menu em `Assets/_SpaceChico/Scenes/00_Intro.unity` ou a fase em `Assets/_SpaceChico/Scenes/01_Pantano.unity`.
5. Pressione **Play (▶)** para jogar!

### B. No PC (.exe)
Você pode gerar o executável autônomo diretamente dentro da Unity através do menu superior criado para o projeto:
`Space Chico ▸ 5. Gerar Jogo para Windows (.exe)` ou baixar da pasta compartilhada:
https://drive.google.com/drive/folders/1u-cDQ-T0Pkefsm1UgSZDhvoGTPy83IW8?usp=drive_link

---

## 📄 Licença

Projeto desenvolvido para fins educacionais e acadêmicos.
