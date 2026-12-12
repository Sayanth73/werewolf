> **Mise à jour prioritaire du 28 septembre 2026 :** ce document ne prescrit plus aucun skill de design. Les maquettes validées remplacent les anciens choix esthétiques de l’agent. Les références à des paragraphes de l’ancien skill sont caduques ; voir `.planning/DECISION-REFERENCE-VISUELLE-2026-09-28.md`.

# Phase 4 — Carte des patrons du code

**Mappé :** 2026-09-26  
**Base immuable :** `4970b5d` (code de `21d89a9`, après 03-04). Les numéros de ligne des sections initiales désignent ces blobs Git ; l'addendum chat cite ses propres commits figés.
**Portée :** préparation de la phase 4, sans implémentation. `04-CONTEXT.md`, `04-PERMISSION-MATRIX.md` et `04-UI-SPEC.md` fixent le comportement ; ce fichier identifie seulement les points de raccord réels. Pas de `04-RESEARCH.md` dans cette base. Le chat 03-05 attend un addendum sur son commit final.

## Classification des fichiers

Les noms « nouveau » ci-dessous désignent des responsabilités possibles, **pas des classes ni des signatures existantes**. Les fichiers existants constituent les points d'extension.

| Nouveau ou modifié | Rôle ; flux | Analogue figé | Qualité |
|---|---|---|---|
| `GameComposition.cs` éventuel | modèle/service ; validation, transformation | `GameRules.cs` 35–71, 369–386 ; `GameState.cs` 44–89 | même flux, rôle partiel |
| `GamePowers.cs` éventuel | service ; commandes/événements | `GameRules.cs` 74–127, 128–202, 238–284 ; `GameVoting.cs` 23–51 | même autorité, pouvoir inédit |
| `GameState.cs` | modèle ; état/événements | lui-même 6–18, 44–89, 105–157 | exact |
| `GameRules.cs` | service ; commandes, échéances | lui-même 35–71, 74–202, 238–386 | exact |
| `GameProjection.cs` | service ; projection par destinataire | lui-même 9–70, 73–109 | exact |
| `GameWire.cs` | codec ; sérialisation | lui-même 38–81, 103–208 | exact |
| `LobbyProtocol.cs`, `TlsTransport.cs` | protocole/transport ; requête-réponse | `LobbyProtocol.cs` 145–146 ; `TlsTransport.cs` 14, 32–86 | exact |
| `LobbySession.cs` | service réseau ; événements/TLS | lui-même 80–189, 285–378, 469–603 | exact |
| `LobbyMenu.cs` | composant UGUI ; événements | lui-même 180–278, 428–531, 637–809, 856–884 | exact |
| `GamePresenter.cs` | composant UGUI passif ; projection | lui-même 69–108 | exact |
| `LobbyScenePresenter.cs` | composant scène ; regards/avatars | lui-même 30–69, 72–100 | exact |
| `GameStartTests.cs`, `GameEndTests.cs`, `GameProjectionTests.cs` | tests EditMode ; validation/temps/confidentialité | eux-mêmes | exact |
| `GameNightNetworkTests.cs`, `GameEndNetworkTests.cs` | tests PlayMode ; TLS/événements | eux-mêmes | exact |
| Texte Petite Fille / « Murmures » | projection et transport ; événements | **03-05 non livré dans la base** | aucun analogue fiable à ce commit |

Les `.meta` Unity accompagnent chaque nouveau `.cs` éventuel. Ne pas prévoir un second moteur ni un second transport.

## Affectations et extraits à reprendre

### Composition, attribution et démarrage — `GameComposition.cs` éventuel, `GameRules.cs`, `LobbySession.cs`, `LobbyMenu.cs`

`GameRules.cs:35–71` est l'unique chemin de démarrage. L'autorité vérifie l'acteur hôte, `SessionId`, `GameId`, `TurnId`, le roster et le `CommandId`, puis mélange **séparément** rôles et sièges (`:45–67`, `:379–386`). `GameStartTests.cs:24–38,40–47,67–79,105–119` est l'analogue de tests 6–12, refus et déduplication. Le choix actuel est codé en dur :

```csharp
// GameRules.cs:50–56 — existant, à étendre pour la composition choisie
var roles = new GameRole[count];
var wolfCount = count <= 8 ? 2 : 3;
for (var i = 0; i < count; i++) roles[i] = i < wolfCount ? GameRole.Wolf : GameRole.Villager;
Shuffle(roles);
var seats = Enumerable.Range(0, count).ToArray();
Shuffle(seats);
```

`LobbySession.cs:99–117` recalcule le roster effectif juste avant le clic de lancement ; raccorder ici la composition hôte autoritaire, figée au démarrage. `LobbyMenu.cs:637–654` affiche aujourd'hui les deux compteurs dérivés du nombre de connectés et désactive le CTA hors 6–12. Pour preset qui suit arrivée/départ et personnalisation conservée invalide, la source de vérité publique devra être portée par un état/snapshot réseau ; `LobbySnapshot` ne contient aujourd'hui que `Revision`, `HostPlayerId`, `Players` (`LobbyProtocol.cs:27–33`). **Aucun DTO de composition ni commande d'édition n'existe.** Préserver la validation au lancement même si le CTA est désactivé.

### Pouvoirs, échéances et suite unique — `GameState.cs`, `GameRules.cs`, `GamePowers.cs` éventuel

`GameState.cs:6–18` ne connaît que Villageois/Loup et les commandes actuelles. `:44–89` contient `NightNumber`, `Deadline`, `PendingDeaths`, `WolfResult` et l'unique `PendingContinuation`. Ajouter les effets de pouvoir à l'état d'autorité, jamais à la présentation. Le `TurnId` change lors d'un scrutin, d'une nuit et d'une succession (`GameRules.cs:208–236,260–283`) ; il n'est **pas** une identité de nuit ni une clé de recharge.

```csharp
// GameRules.cs:74–86 — identité, idempotence et limite de temps actuelles
if (history.Results.TryGetValue(command.CommandId, out var old))
    return Same(old.command, command) ? old.result : Reject(actorFromConnection, command);
if (command.CommandId == Guid.Empty || command.Sequence <= history.HighWater)
    return Reject(actorFromConnection, command);
history.HighWater = command.Sequence;
var result = Reject(actorFromConnection, command);
if (State != null && command.SessionId == sessionId && command.GameId == State.GameId &&
    command.TurnId == State.TurnId && clock.NowSeconds < State.Deadline && ...)
```

Toute nouvelle commande Voyante/Sorcière doit conserver cette entrée commune, être liée à l'acteur de connexion (`LobbySession.cs:529–537`) et valider cible, vie, phase, échéance **avant mutation**. Le résultat d'un `CommandId` identique revient de `History`; une nouvelle intention utilise un autre ID. `GameVoting.cs:26–51` montre la mutation contrôlée et le retrait d'un joueur, mais les pouvoirs ne sont pas des bulletins.

`GameRules.cs:128–202` porte la seule machine temporelle. Le tour actuel `RoleTransition → Wolves → NightEndTransition → Dawn` est en `:139–165`. Ajouter Voyante 15 s et Sorcière 30 s dans cette machine, avec transition de 3 s avant chaque tour présent ; fermer immédiatement après consultation, potion ou « Passer » accepté. Un refus n'avance pas la phase. Le tour Sorcière existe même si ses deux potions sont épuisées. L'expiration est absolue : la garde `clock.NowSeconds < State.Deadline` (`:85–86`) refuse l'action arrivée avant `Tick` mais après la limite. Ne pas laisser le fondu UI rallonger un tour.

La suite actuelle distingue `ClosedTurn` et `InterruptedTurn`, avec `ScenePeriod` (`GameState.cs:15–17,67–77`). `OpenSuccession` capture un seul contexte ; `CompleteSuccession` restaure `InterruptedPhase`, `OriginalDeadline` et bulletins (`GameRules.cs:260–283`). Les pouvoirs étendent **cette** continuation. Garder action validée, ressources consommées, morts en attente et dernier résultat privé dans l'état de la même nuit malgré le nouveau `TurnId`. Si le tour interrompu est expiré ou son acteur n'est plus vivant/connecté, le résoudre une fois à la reprise ; démarrer le tour suivant *à cet instant* avec sa durée complète, comme l'analogue de scrutin expiré `GameEndTests.cs:79–95`. Éviter de rouvrir un tour fermé et de dater le tour suivant à l'ancienne échéance.

### Morts en attente, Voyante et Sorcière — `GameState.cs`, `GameRules.cs`, `GameProjection.cs`

L'attaque loup est stockée en `PendingDeaths` à la fin du tour (`GameRules.cs:148–155`), appliquée seulement à l'aube (`:238–256`). `EffectiveDeath` est idempotente (`:249–256`) ; `CheckTerminal` calcule le verdict après les morts (`:285–295`). Conserver cette résolution atomique pour sauver uniquement une vraie attaque loup, puis ajouter une mort de Sorcière sans tuer deux fois la même cible. Une Sorcière ciblée par les loups reste vivante avant l'aube et peut agir. Refuser une cible déjà condamnée sans dépense. Garder les deux ressources et la limite d'une potion par `NightNumber`, y compris lors d'une succession.

`GameProjection.cs:9–70` est le seul pont d'état d'autorité vers `GameView`. Son modèle est de calculer le public, puis les champs personnels sous condition de destinataire :

```csharp
// GameProjection.cs:18–23,58–65 — audience avant construction du DTO
var partners = self.Role == GameRole.Wolf
    ? Array.AsReadOnly(state.Participants.Where(p => p.Role == GameRole.Wolf && p.Id != recipient)
        .OrderBy(p => p.SeatIndex).Select(p => new GameSeat(p.Id, p.Name, p.SeatIndex, p.Alive, p.Connected)).ToArray())
    : Array.AsReadOnly(Array.Empty<GameSeat>());
var wolfTurn = state.Phase == GamePhase.Wolves && self.Alive && self.Connected && self.Role == GameRole.Wolf;
...
wolfResultAudience ? state.WolfResult : (Guid?)null
```

Ajouter des champs distincts pour consultation Voyante et informations Sorcière : dernier résultat Voyante **avec `NightNumber`**, réservé à sa propriétaire, conservé après fermeture du tour et après sa mort, remplacé à la consultation suivante, purgé au retour salon (`GameRules.cs:339–348`). Une nuit expirée sans consultation ne doit ni effacer l'ancien résultat ni le présenter comme récent. La Sorcière reçoit seule victime loup en attente et ressources, même après épuisement de la vie. Pendant succession nocturne, aucun pouvoir n'est autorisé. `GameProjection.SemanticallyEqual` (`:73–109`) doit inclure chaque nouveau champ personnel pour que mutation privée n'incrémente aucune séquence ni octet chez un tiers ; les vues sont mémorisées par destinataire dans `GameRules.cs:350–361`.

### Codecs, protocole, TLS — `GameWire.cs`, `LobbyProtocol.cs`, `TlsTransport.cs`, `LobbySession.cs`

`GameWire.WriteCommand/ReadCommand` (`:38–65`) encode actuellement un seul `TargetId` optionnel et une longueur stricte 66/82 octets. `WriteView/ReadView` (`:103–208`) encode explicitement les champs projetés, avec listes bornées et rejet des octets surnuméraires. Étendre symétriquement écriture, lecture, bornes et validation des cinq rôles, y compris `GameSeat.RevealedRole` (`:83–101`) et le camp (`:179–184`). Une nouvelle forme de commande ou de trame change `LobbyProtocol.Version` (`:145`) et la borne de `FrameType` dans `TlsTransport.cs:14,70–86`. L'invitation a une version de format séparée (`LobbyProtocol.cs:45–53`) : ne pas changer son préfixe par accident.

L'hôte projette individuellement avant `GameWire.WriteView` (`LobbySession.cs:158–189`). Le writer gardé revalide `gameLifecycle`, `gazeEpoch` et la dernière séquence juste avant écriture (`:184–189`, `:469–472`) ; le client écarte les vues obsolètes (`:568–598`). Appliquer la même discipline à tout nouvel événement privé et à la révocation lors de `LobbyReset` (`:133–142`). `ApplyMemberCommand` prend l'identité du membre TLS, jamais une identité fournie par le client (`:529–537`). Tester aussi les octets des événements, pas seulement les DTO de snapshot.

### Avatars, regards, scène — `GameProjection.cs`, `LobbySession.cs`, `LobbyScenePresenter.cs`, `GamePresenter.cs`

Les avatars visibles sont une liste de `VisiblePlayerIds`, pas une variation de luminosité (`GameProjection.cs:30–41`; `LobbyScenePresenter.cs:45–54`). Les angles ne sont relayés que si émetteur et destinataire ont le droit courant : `LobbySession.cs:349–369`. `PermissionChanging` vide droits et regard en attente avant transition (`:80–85`), `FlushGaze` revalide epoch/lifecycle (`:318–338`), réception vérifie epoch, liste visible et ordre de séquence (`:552–565`). La scène réinitialise un avatar redevenu visible à des angles neutres (`LobbyScenePresenter.cs:49–53`) et ne rejoue pas l'orientation de sélection. Pour Voyante, Loups, Sorcière, ajouter seulement les fenêtres de visibilité autorisées ; Petite Fille et morts restent endormis. Pendant `CaptainSuccession`, utiliser `ScenePeriod`, non le seul nom de phase (`GameProjection.cs:30–37`). `GamePresenter.cs:69–108` porte le voile et la barre passive ; appliquer la permission au changement de vue, avant tout fondu. `ExternalGaze.cs:17–24` ne reçoit que des angles bornés et ne contrôle jamais la caméra locale.

### Interface UGUI — `LobbyMenu.cs`, `GamePresenter.cs`

`LobbyMenu` reste propriétaire unique de Tab/Maj+Tab, Entrée/Espace et Échap (`:180–238`), conserve nom/position de focus lors de la reconstruction (`:428–531`), crée ses boutons avec état `interactable` et ordre de focus (`:856–884`). `BuildGameMenu` (`:669–761`) affiche uniquement les cibles fournies par `GameView.EligibleTargets` et attend l'accusé pour confirmer ; `BuildCard` et `RoleName` (`:657–667,793–794`) doivent couvrir les trois nouveaux rôles. Réutiliser le même propriétaire clavier pour Vie/Mort puis premier clic direct sur avatar admissible ; aucune confirmation de potion. Retour/Échap avant clic sans commande ni dépense. Le clic sur le bouton de potion ne doit pas traverser vers la scène. Afficher succès Voyante depuis la projection, conserver son panneau personnel après transition. `GamePresenter` reste passif et utilise `ScenePeriod` pour le voile (`:76–106`). Toute conception, modification et revue UI doit lire et appliquer `.planning/DECISION-REFERENCE-VISUELLE-2026-09-28.md` selon `AGENTS.md` : hiérarchie, réponse immédiate, focus cohérent, transition interruptible, contraste, mouvement réduit et tailles 100/125/150 %, adaptés à UGUI Mac/Windows.

## Motifs communs et risques prioritaires

1. **Secret avant sérialisation.** `GameProjection.ForRecipient` sélectionne les champs ; `GameWire` n'accepte que `GameView`, pas `GameState` (`GameWire.cs:9–10`). Tester rôle tiers, Voyante, victime/potions, bulletins, texte et angles pour chaque destinataire, avant/après transition et décès. `GameProjectionTests.cs:13–43` compare DTO, séquence et **octets inchangés** d'un dormeur lors d'une mutation privée.
2. **Une machine, une continuation.** `GameRules.cs:128–202,260–283` et `GameState.cs:67–77` sont les analogues ; la succession suspend un pouvoir sans nouvelle nuit ni recharge. Le test de reprise de jour/nuit est dans `GameEndTests.cs:59–118`.
3. **Dédoublonnage et effets atomiques.** `GameRules.cs:74–127` rend un résultat antérieur au même `CommandId`; `PendingDeaths` et `EffectiveDeath` isolent l'aube. Vérifier échéance exacte, refus sans coût, double envoi et nouvelle commande après consommation.
4. **Révocation TLS réelle.** `LobbySession.cs:80–85,318–369,469–472` bloque les regards et writers retenus. `GameNightNetworkTests.cs:95–181` inspecte six pairs et un regard retenu ; `GameEndNetworkTests.cs:178–263` retient un writer au reset. Étendre ces tests aux nouveaux droits et aux événements privés.
5. **Contrat du salon.** `LobbySnapshot` n'a pas de composition, et `TryStartGame` ne transmet pas de choix à l'autorité. Exiger propagation publique, hôte seul, gel au lancement, personnalisation intacte lors des variations du roster ; tester preset 6…12 et configurations invalides avec `GameStartTests.cs:19–119`.

## Aucun analogue fiable / addendum 03-05 réservé

La base `4970b5d` ne contient pas de chat. **Ne pas reprendre les signatures projetées dans l'ancienne histoire de `03-PATTERNS.md`.** L'addendum suivant cartographie le **commit de cœur chat `6363e5b`**, livré après la base ; il ne couvre pas encore l'UI ni les tests réseau finaux de 03-05.

### Addendum chat 03-05 — cœur initial `6363e5b`, delta final de code `663e61c`

| API ou état réel | Source (`6363e5b`) | Point d'intégration phase 4 |
|---|---|---|
| `ChatChannel` bitmask `None/Common/Dead/Wolves` ; `ChatPermissions.Read/Write`, `CanRead/CanWrite`, `For(GameState, Guid, bool)` | `GameChat.cs:9,34–61` | Ajouter droit **lecture seule** Petite Fille pendant `Wolves` vivante/connectée ; retirer sur succession/mort/transition. `Wolves` reste écriture Loups vivants. Un canal `Murmures` distinct peut représenter sa vue, mais n'existe pas encore. |
| `ChatCommand(SessionId, GameId, TurnId, CommandId, Sequence, Channel, Text)` ; `GameChat.TrySend(actor, displayName, sessionId, state, connected, command, now)` | `GameChat.cs:12–25,126–163` | Conserver identité de l'acteur TLS et garde de tour/échéance. Aucun envoi Petite Fille ; rejeter un `ChatCommand` sur `Murmures`. Déduplication et rate limit existants restent communs. |
| `ChatEntry(MessageId, AuthorId, DisplayName, Channel, Text)` ; `GameChat.GetView/GetChannel` | `GameChat.cs:64–76,166–176` | Le stockage hôte garde la vraie identité. **Ne jamais envoyer ces entrées brutes à Petite Fille** : `AuthorId`, `DisplayName` et `MessageId` de meute peuvent révéler identité/corrélation. Construire sur l'hôte une entrée/DTO spécifique avec texte, pseudo opaque indépendant du siège/ordre d'arrivée et ordre de présentation seulement. Pas de rattrapage brut des `Wolves`. |
| `ChatAccess { SessionId, GameId, Context, TurnId, PermissionEpoch, Permissions }` ; `ChatPage { GameId, Context, TurnId, PermissionEpoch, Channel, Index, Total, Entries }` | `GameChatWire.cs:9–22` | Porter les droits révoqués et pages de Murmures dans le même contexte/epoch. Vérifier que le DTO anonyme ne réutilise pas le `ChatEntry` sérialisé tel quel. |
| `GameChatWire.Write/ReadCommand`, `Write/ReadAck`, `Write/ReadAccess`, `Write/ReadPage` | `GameChatWire.cs:33–136` | Ajouter le canal et son codec strict. Aujourd'hui `WritePage` écrit explicitement `MessageId`, **`AuthorId`**, `DisplayName`, `Text` (`:84–105`) et `ReadPage` exige `author != Guid.Empty` (`:108–134`) : ce format est incompatible avec l'anonymat Petite Fille sans adaptation spécifique. Pages actuelles : 6 entrées max et 17 pages max. |
| `LobbySession.TrySendChat`, `AcceptChat`, `BroadcastChatViews`, `BroadcastChatChannel`, `SendChatPages` | `LobbySession.cs:94–125,147–226` | Réutiliser la même autorité et le routage par destinataire. Brancher la projection anonyme **avant** `GameChatWire.WritePage`; recalculer les droits à chaque envoi/transition. Les canaux présents sont énumérés en dur dans `BroadcastChatViews` (`:185`) : extension obligatoire. |
| `RevokeChatBeforeTransition`, `chatContext`, `chatSendVersion`, `chatReadPermissions`, `chatChannelVersions` ; `ApplyChatAccess/Page` | `LobbySession.cs:48–55,127–140,228–257` | L'invalidation précède la transition, le writer vérifie version/lifecycle/droit (`:179–212`) ; le client vérifie contexte, `GameId`, `TurnId`, epoch et canal (`:228–251`). Révoquer Murmures sans nouveau message ni badge ; conserver uniquement un historique déjà autorisé si le contrat UI le demande, sans nouveau flux ou replay brut. |
| `FrameType.ChatCommand/ChatAccess/ChatPage/ChatAck`, protocole v6 | `TlsTransport.cs:14,70–86` ; `LobbyProtocol.cs:143–146` | Si nouvelle trame, étendre borne stricte `FrameType.ChatAck` et version. Si seule extension du codec, version aussi ; garder le format d'invitation séparé. |

**Composition partagée :** le chat montre un patron d'`Access`/pages propres au destinataire (`LobbySession.cs:159–189`), mais ne transporte aucune composition. La composition est publique, visible des invités et modifiable par l'hôte seulement : étendre le `LobbySnapshot`/codec de salon et le chemin d'édition/démarrage déjà identifiés dans « Composition », sans détour par les canaux chat ni second moteur. La mise à jour doit conserver la personnalisation visible invalide quand le roster change.

### Delta de code à `663e61c` (inclut les correctifs `2c0ae66`)

Les signatures du tableau précédent restent celles du cœur initial ; les changements ci-dessous sont les références actuelles pour la planification de phase 4.

| Point réel actuel | Source figée `663e61c` | Conséquence pour « Murmures » |
|---|---|---|
| `ChatEntry` accepte publiquement un `order` ; `GameChat.GetView` trie le flux autorisé puis réattribue `Order = index + 1` aux 100 entrées retenues | `GameChat.cs:64–76,166–174` | `MessageId` reste compteur **du canal source**, `Order` devient rang de présentation de la vue courante. Une projection Petite Fille doit fabriquer son **propre** compteur/ordre opaque ; ne pas exposer l'ID du message loup ni son rang dans un ensemble contenant des canaux non autorisés. Le mapping `AuthorId → pseudonyme` reste privé à l'hôte et indépendant du siège/ordre d'arrivée. |
| `GameChatWire.WritePage/ReadPage` sérialise maintenant `MessageId`, `Order`, `AuthorId`, `DisplayName`, `Text` et vérifie `Order` entre 1 et 100 | `GameChatWire.cs:84–105,108–135` | Étendre le codec pour les pages anonymes avant envoi. **Aucun `AuthorId`, vrai nom, siège ou identifiant de source ne doit figurer dans la trame Murmures**. Un simple `DisplayName = Murmure n` sur le `ChatEntry` actuel laisserait encore `AuthorId` et `MessageId` sérialisés. |
| `TrySendChat` normalise le texte avant commande ; `GameChatPanel` possède brouillons, sélection, attente et accusé, sans écouteur clavier/caméra | `LobbySession.cs:105–122` ; `GameChatPanel.cs:8–85` | Réutiliser `CanWrite` et `Readable` : Petite Fille sélectionne Murmures avec `CanWrite == false`, sans brouillon ni `Send`. Le panneau n'affiche que les `LocalChatEntries` du canal sélectionné. |
| `LobbyMenu.BuildChat` crée les onglets lisibles et le champ d'envoi seulement si `chatPanel.CanWrite` ; il est appelé au salon, en partie et au résultat | `LobbyMenu.cs:591–635,801–802,834–836` | Ajouter « Murmures · Lecture seule » aux onglets autorisés ; aucun `Input` ni activation Entrée pour ce canal. Conserver l'unique propriétaire clavier/focus de `LobbyMenu` et la référence visuelle validée. |
| `BroadcastChatViews` distribue `ChatAccess` puis pages ; `BroadcastChatChannel` refait désormais les pages de **tous** les canaux lisibles ; `chatRecipientVersions` distingue les invalidations par destinataire | `LobbySession.cs:161–236` | Ajouter Murmures aux listes explicites `:202` et `:232` seulement après une projection hôte distincte. Une mutation privée loup ne doit pas créer de vue/compteur observable chez un tiers non autorisé. Réévaluer les droits à chaque envoi et transition. |
| `ChatSendSlot` coalesce les pages par `(destinataire, canal)` ; `FlushChatPages` vérifie la version du slot à chaque écriture ; `ApplyChatAccess/Page` utilise `receivedChatContext` séparé du contexte local ; `PublishClientChat` trie par `Order` | `LobbySession.cs:54–65,238–313` | Utiliser le même writer et les mêmes gardes `Context/GameId/TurnId/PermissionEpoch`, sans second transport. Le lot Murmures doit remplacer un lot retenu lors de révocation ; aucune page brute des Loups ne doit être recyclée en rattrapage. `Order` côté client doit rester propre aux messages déjà autorisés. |

**Relecture encore nécessaire :** les tests finaux et le SUMMARY 03-05 ne sont pas dans le périmètre de cette carte de code. Vérifier leurs chemins/preuves après leur commit, puis confronter l'addendum à toute correction ultérieure avant les plans. Cette cartographie n'est pas une revue de bugs ni une validation des tests.

**Autres nouveautés sans analogue exact :** composition éditable, consultation Voyante persistante, ressources Sorcière. Leurs analogues de flux et points d'extension sont ci-dessus ; leurs nouveaux types et signatures restent à définir par la planification.

## Métadonnées

**Dossiers inspectés :** `Unity/Assets/Scripts/Game`, `Multiplayer`, `Camera`, `Unity/Assets/Tests/EditMode`, `PlayMode` ; documents phase 4 et SUMMARY 03-01…04. **Date :** 2026-09-26. **État :** carte de base complète, addendum chat explicitement en attente de son commit final. Aucune source ni preuve de test n'a été modifiée ou exécutée.

## Addendum de livraison 03-06 — source `824c1dd`

Cet addendum actualise la disponibilité des outils ; les tableaux précédents restent les relevés historiques de leurs commits. Les correctifs finaux de chat `a3e427e` préservent le brouillon si un accusé ancien arrive après une nouvelle saisie. Les retouches `824c1dd` distinguent texte trop long et texte invalide dans `GameChatPanel`. Les signatures de transport et la version 6 restent celles de l’addendum précédent.

| API effectivement livrée | Intégration phase 4 |
|---|---|
| `GameEvidence.Install`, conditionné par `--qa-game` ; `RunHost` / `RunGuest` ; arguments locaux `--qa-report`, `--qa-invitation-file`, `--qa-capture-dir`, `--qa-scenario`, `--qa-process` | Étendre ce composant, sans deuxième pilote ni commande réseau d’administration. `LobbySession.GameClockFactory` et `GameRandomFactory` sont injectées seulement dans l’hôte QA. |
| `GameEvidence.FixedRandom` dépend actuellement du nombre de participants et du preset Villageois/Loups | L’adapter explicitement aux compositions à cinq rôles ; ne pas supposer que son algorithme actuel garantit les acteurs de la future recette. Ne pas réaffecter directement les rôles après lancement. |
| `tools/unity/game_probe.py --self-test` et `--build-dir <dossier-macos>` ; scénarios `six`, `twelve`, `permissions`, `ui`, `host-loss`, `all` | Étendre les scénarios existants ou leurs paramètres après les pouvoirs. `--scenario all` reste la campagne complète ; l’allowlist `FIELDS`, les contrôles de `validate_report` et leurs auto-tests doivent évoluer ensemble. |
| `verify_manifest` avant lancement vérifie l’archive et les fichiers manifestés, dont le véritable exécutable | Conserver le lien des preuves au Player exécuté ; ne pas recopier seulement une empreinte déclarée. L’app s’appelle encore `WerewolfPhase01.app`, même dans les paquets de phase 3. |
| `GameEvidence.Capture(menu, name, privateCard)` active l’expurgation et masque toute la colonne de carte avant `ScreenCapture` | Étendre le masquage aux résultats Voyante, victime/potions et Murmures avant toute capture de phase 4. Le masque de carte existant ne prouve pas l’expurgation de ces nouvelles surfaces. Un scan lexical de PNG ne valide pas ses pixels. |
| Observateurs `TlsPeer.ReceivedPayload`, buffers privés `qaRaw`, canaris et vérification jusqu’à la clôture | Conserver l’inspection de tous types de trames et la vérification finale, pas une absence figée au premier accusé. Étendre aux six audiences et ne jamais écrire les payloads privés sur disque. |
| `GameFullNetworkTests.SixPeersFinishThroughTlsAndKeepPrivateChatPrivate`, `TwelvePeersFinishThroughTlsAndKeepPrivateChatPrivate`, `ProductionClockAndCsprngStartOnSixTlsPeers`, `SixTlsPeersReachWolvesVerdictAfterRepeatedTotalVillageAbstention` | Étendre ces parcours par commandes normales. Les fixtures internes des RED unitaires de phase 4 ne remplacent pas ces admissions réelles. Garder le contrôle séparé avec horloge/CSPRNG de production. |

Preuve livrée à ce stade : build `artifacts/builds/20260926T115144Z-42f8238e`, cinq scénarios locaux réussis dans `artifacts/game/20260926T115228Z-6e7ecb10`, deux vrais Players Mac et quatre ou dix sessions TLS QA. Aucun Windows exécuté ni essai humain n’en découle. `03-EVIDENCE-REVIEW.md` et `03-REVIEW.md` sont propres sur `824c1dd` ; consulter le SUMMARY 03-06 et la vérification finale de phase avant exécution. Refaire uniquement le delta de ce mapping avant 04-07 si les API ont évolué pendant les plans 04-01…06.
