---
phase: 03-terminer-une-premi-re-partie-villageois-et-loups-garous
plan: "05"
subsystem: multiplayer
tags: [unity, tcp-tls, chat, privacy, ugui, tdd]
requires:
  - phase: 03-04
    provides: cycle, mort, résultat, retour salon, epoch de permissions et garde writer TLS
provides:
  - canaux Commun, Morts et Loups filtrés par identité TLS et droits courants
  - intentions et pages de chat bornées, historique par vue et brouillons locaux accessibles
  - tests sur six sessions TLS, confidentialité, révocations et saturation du writer
affects: [03-06, phase-04, phase-05]
tech-stack:
  added: []
  patterns: [projection par canal autorisé, pages coalescées par destinataire, contexte de chat lié au salon et à la partie]
key-files:
  created: [Unity/Assets/Scripts/Game/GameChat.cs, Unity/Assets/Scripts/Multiplayer/GameChatWire.cs, Unity/Assets/Scripts/Multiplayer/GameChatPanel.cs, Unity/Assets/Tests/EditMode/GameChatTests.cs, Unity/Assets/Tests/PlayMode/GameChatNetworkTests.cs]
  modified: [Unity/Assets/Scripts/Multiplayer/LobbySession.cs, Unity/Assets/Scripts/Multiplayer/TlsTransport.cs, Unity/Assets/Scripts/Multiplayer/LobbyProtocol.cs, Unity/Assets/Scripts/Multiplayer/LobbyMenu.cs]
key-decisions:
  - "Le protocole passe à 6 et ajoute ChatCommand, ChatAccess, ChatPage et ChatAck sans changer la structure WW2 de l'invitation."
  - "Le résultat ouvre seulement Commun à tous les connectés ; Morts et Loups sont révoqués."
  - "L'ordre de fusion des 100 messages visibles est propre au destinataire ; les identifiants restent propres au canal."
patterns-established:
  - "Une page privée est filtrée avant sérialisation, revalidée sous le writer et ignorée à la réception après révocation."
  - "Un slot par pair et canal remplace les pages périmées sans remplir la file TLS ; le brouillon reste local jusqu'à l'accusé."
requirements-completed: [ROLE-01, ROLE-02, TEXT-01, SECRET-01, SECRET-03]
duration: 27min
completed: 2026-09-26
---

# Phase 3 Plan 05 : Canaux textuels autoritaires et privés

**Les trois canaux fonctionnent dans le salon et la partie sur TLS, avec droits recalculés par connexion, pages privées bornées et brouillons conservés après refus.**

## Performance

- **Début :** 2026-09-26T08:21:50Z ; **fin :** 2026-09-26T08:47:56Z ; **durée :** environ 27 minutes.
- **Tâches :** 3/3 ; tests RED, moteur et protocole, interface et régressions de revue.
- **Fichiers source/test créés ou modifiés :** 9, plus cinq métadonnées Unity pour les nouveaux fichiers.

## Comportement et interfaces livrés

`GameChat.TrySend(actor, displayName, sessionId, state, connected, command, now)` tire l'auteur de `Member.Id`. Une commande porte SessionId, GameId, TurnId, CommandId, Sequence, canal et texte, jamais un AuthorId client. La déduplication par acteur a lieu avant permission, débit et effet ; l'ancien accusé est stable pour une retransmission identique. `ChatPermissions.For` distingue lecture et écriture : Commun lisible par tous, écriture aux vivants le jour ; Morts aux morts connectés, nuit comprise ; Loups aux loups vivants pendant Wolves ; Commun ouvert au salon et au résultat. Au résultat, les deux canaux secrets ferment. Une permission périmée, un ancien tour, une ancienne partie ou une commande après échéance sont refusés.

Le texte est normalisé NFC avant envoi, limité à 240 éléments `StringInfo` et 4096 octets UTF-8 ; contrôles, caractères de format invisibles et balises markup sont refusés. Le quota est de cinq messages acceptés par fenêtre monotone de cinq secondes et par acteur. Le serveur garde 100 messages par canal et projette au plus 100 messages cumulés par vue. Les IDs sont propres au canal ; l'ordre 1…100 de la vue ne compte que les éléments autorisés, sans trou provoqué par un canal caché. Les pages contiennent au plus six entrées et restent sous `MaxFrame=32768` ; le décodeur vérifie longueur, enum, texte canonique, suffixe et troncature.

`LobbySession.TrySendChat`, `LocalChatPermissions`, `LocalChatEntries`, `ChatChanged` et `ChatAcknowledged` sont les API client/UI. `GameChatWire` transporte intention, droits, pages et accusé sur le protocole 6. Le serveur n'émet des pages que vers les lecteurs du canal ; une mutation privée n'émet ni page ni marqueur à un tiers. Les écritures retenues revérifient contexte, lifecycle et permission sous le writer TLS. Les pages sont coalescées par pair/canal, pour qu'un historique plein et cinq messages légitimes ne saturent pas la file. Le client purge les canaux révoqués et ignore les pages d'ancien jeu/tour/epoch ; retour au salon et revanche remettent à zéro contenus, curseurs, slots et accusés. Un nouvel hôte est identifié par son SessionId et son contexte autoritaire est adopté même si le même objet client a connu plusieurs salons.

`GameChatPanel` garde les brouillons séparés par canal ; le message apparaît seulement après projection de l'hôte. L'envoi montre un état d'attente, puis l'accusé vide le texte envoyé seulement si le joueur ne l'a pas modifié depuis. Débit, longueur et droits refusés conservent le brouillon ; aucun retry automatique. `LobbyMenu` reste seul propriétaire du clavier, du focus, du défilement et de la caméra. Les onglets n'existent que pour les canaux lisibles, « Lecture seule » remplace la saisie interdite, `richText` est désactivé et les contrôles s'agrandissent à 150 % avec les préférences existantes. `GamePresenter` reste une barre passive.

## Commits des tâches et corrections

| Objet | Commit | Preuve ou changement |
|---|---|---|
| Précontrôle structurel | `e784f12` | Deux tests de présence, insuffisants seuls pour le RED comportemental |
| RED réseau | `eb47962` + contrat/stub `6c130fc` | Six sessions TLS : envoi Commun refusé par le stub, assertion `Expected True / But False` |
| Cœur GREEN | `6363e5b` | Modèle, wire v6, permissions et transport |
| Revue cœur | `2c0ae66` | Cinq corrections de confidentialité, ordre, NFC, contexte et saturation |
| Interface | `663e61c` | Panneau et menu chat, tests sockets/UI élargis |
| Revue interface | `a3e427e` | Préservation de la nouvelle saisie pendant un accusé en attente ; tests revocation/reset/métadonnées |

## Preuves de tests

Le RED réseau a produit un XML neuf avec un test exécuté et un échec d'assertion métier, sans erreur C# ni timeout : `artifacts/tests/20260926T082358Z-82e3c4fd/results.xml` (SHA-256 `9b22691e78972c7af37a0cdfe62988f6f8124caa797c930de11b87a753b0b1a1`). Le précontrôle `e784f12` ne démontre que l'absence initiale des types/API ; il n'est pas compté comme preuve RED comportementale. Une seconde régression RED a montré que l'accusé A effaçait le brouillon B saisi pendant son attente : `artifacts/tests/20260926T084453Z-7d6e3b69/results.xml` (SHA-256 `0c544688afc0f4445c5fae595d6ac8139378ce7cbd39196dc9b9060128927303`), puis GREEN ciblé `20260926T084519Z-1e655c91/results.xml`.

| Gate finale | Résultat | XML neuf | SHA-256 |
|---|---:|---|---|
| `GameChatTests` EditMode | 5/5 | `artifacts/tests/20260926T084633Z-c19a75a7/results.xml` | `bcb5dc3a688dcd830cfd34725989464dd1cdc18a4693fb644c83b13d26a5fbb1` |
| `GameChatNetworkTests` PlayMode | 9/9 | `artifacts/tests/20260926T084645Z-16971e67/results.xml` | `619bd8266d45e73760dc3ec9f98134e0f4b7367347239e6365cc234f199c36cb` |
| `GameDayNetworkTests` PlayMode | 2/2 | `artifacts/tests/20260926T084717Z-e009827c/results.xml` | `2ca93a236cb2af5df929be633dea2973d41af09fcf68fd6da54ccbb2280ba966` |

Les scénarios couvrent six sessions TLS, trois audiences (loup, villageois, mort), l'absence de trame chez l'exclu mesurée sur `TlsPeer.sendSequence`, et Commun A puis deux messages Morts puis Commun B : le vivant ne reçoit aucun frame Morts et voit les IDs Commun 1,2. Les pages retenues par le writer sont testées lors de l'admission, de la fin du tour Loups, du retrait de Morts et du retour résultat→salon. Sont aussi couverts NFC sur vrai socket sans déconnexion, 240/241 éléments, 5/6 messages, 100/101 vus, malformations/troncatures/suffixes, réemploi de l'objet invité sur trois salons, historique plein plus cinq messages, attente d'accusé et refus de débit, et panneau réel à 150 %. Les décès et fins de tour dans certains tests sont injectés dans l'état autoritaire pour isoler la frontière réseau ; la recette de partie complète est prévue par 03-06.

## Déviations de plan et revues

- **[Rule 1 — bug]** L'intention invitée conservait du texte Unicode décomposé et faisait fermer le pair par le décodeur ; `TrySendChat` sérialise désormais le NFC. Test TLS dédié, commit `2c0ae66`.
- **[Rule 1 — bug]** Une admission révoquait les pages d'un autre membre via une génération globale et un stamp déjà mémorisé ; les versions de projection sont désormais propres au destinataire. Test writer retenu/admission, commit `2c0ae66`.
- **[Rule 1 — bug]** La fusion client par ordre de dictionnaire perdait le dernier message Commun après saturation ; un ordre de vue propre au destinataire est transporté et fusionné avant la limite100. Test de fusion, commit `2c0ae66`.
- **[Rule 1 — bug]** Un objet invité réutilisé comparait son compteur local au nouveau contexte hôte et rejetait tout chat ; contexte reçu séparé et réinitialisé sur nouvelle session. Test de trois salons, commit `2c0ae66`.
- **[Rule 1 — bug]** Des historiques répétés remplissaient 64 écritures avant que les gardes privés puissent abandonner les anciennes ; un slot coalesce la dernière page par pair/canal. Test historique100 et writer retenu, commit `2c0ae66`.
- **[Rule 1 — bug]** Un accusé effaçait les modifications du brouillon pendant l'attente ; comparaison avec le texte effectivement soumis. RED/GREEN ci-dessus, commit `a3e427e`.

**Total : six bugs corrigés** pendant la revue, sans nouvelle dépendance ni changement d'architecture transport. La relecture finale de `03-CHAT-REVIEW.md` (commit `b620529`) clôt les six constats sans finding ouvert. Les régressions de revue hors brouillon sont des tests GREEN de non-régression, pas des RED rétroactifs.

## Limites et suite

Les tests sont Editor locaux avec vrais sockets TLS ; ils ne valent pas essai de six humains, Player Windows/macOS, microphones ou Internet/NAT. Aucun build Player n'a été lancé dans 03-05 ; les suites complètes, paquets et recette de bout en bout relèvent de 03-06. La phase 2 garde ses quatre recettes humaines ouvertes. Aucune phase n'est déclarée terminée humainement et les plans 01-04 à 01-06 restent différés.

**Prêt pour 03-06** : le cycle Villageois/Loups, les trois canaux et le retour salon sont raccordés ; vérifier la partie complète, les builds et les limites externes sans présumer l'avis du créateur.

## Self-Check: PASSED

Les cinq fichiers créés et leurs `.meta` existent ; les sept commits de code/test 03-05 ci-dessus sont présents dans Git ; les trois XML GREEN finaux contiennent respectivement 5, 9 et 2 tests exécutés sans échec. Aucune suppression suivie involontaire ni fichier généré Unity nouveau non suivi n'a été constaté.
