---
phase: 05-parler-ensemble-selon-son-tat-dans-la-partie
reviewed: 2026-09-26T23:06:30Z
depth: standard
source_commit: 0bdadb9
diff_base: 0b7034e^
scope: production-plans-05-01-through-05-07
files_reviewed: 26
files_reviewed_list:
  - Unity/Assets/Scripts/Game/VoicePermissions.cs
  - Unity/Assets/Scripts/Multiplayer/VoiceCapture.cs
  - Unity/Assets/Scripts/Multiplayer/VoiceCodec.cs
  - Unity/Assets/Scripts/Multiplayer/VoiceController.cs
  - Unity/Assets/Scripts/Multiplayer/VoicePermission.cs
  - Unity/Assets/Scripts/Multiplayer/VoicePlayback.cs
  - Unity/Assets/Scripts/Multiplayer/VoiceWire.cs
  - Unity/Assets/Scripts/Multiplayer/TlsTransport.cs
  - Unity/Assets/Scripts/Multiplayer/LobbyProtocol.cs
  - Unity/Assets/Scripts/Multiplayer/LobbySession.cs
  - Unity/Assets/Scripts/Multiplayer/LobbyMenu.cs
  - Unity/Assets/Scripts/Multiplayer/LobbyUiPreferences.cs
  - Unity/Assets/Scripts/Multiplayer/MultiplayerBootstrap.cs
  - Unity/Assets/Scripts/Multiplayer/UiStyle.cs
  - Unity/Assets/Scripts/Multiplayer/GamePresenter.cs
  - Unity/Assets/Scripts/Multiplayer/SceneVoteInteraction.cs
  - Unity/Assets/Scripts/Runtime/PreviewControls.cs
  - Unity/Assets/Plugins/macOS/VoiceMicrophonePermission.mm
  - Unity/Assets/Plugins/macOS/VoiceMicrophonePermission.mm.meta
  - Unity/Assets/Plugins/macOS/WerewolfVoicePermission.bundle.meta
  - Unity/Assets/Plugins/macOS/WerewolfVoicePermission.bundle/Contents/Info.plist
  - Unity/Assets/Editor/Phase01Build.cs
  - tools/unity/build.py
  - tools/unity/build_voice_permission.py
  - tools/unity/voice_codec_oracle.py
  - Unity/ProjectSettings/ProjectSettings.asset
findings:
  critical: 2
  warning: 0
  info: 0
  total: 2
status: issues_found
follow_up:
  status: resolved
  reviewed_fix_commits: [1e7b7d9, d841ede]
  resolved_findings: [CR-01, CR-02]
  open_findings: []
delta_review:
  reviewed: 2026-09-26T23:22:52Z
  diff_base: 0bdadb9
  source_commit: 9e85c8d
  status: issues_found
  files_reviewed: 9
  files_reviewed_list:
    - Unity/Assets/Scripts/Multiplayer/GameEvidence.cs
    - Unity/Assets/Scripts/Multiplayer/MultiplayerBootstrap.cs
    - Unity/Assets/Scripts/Multiplayer/VoiceEvidence.cs
    - Unity/Assets/Scripts/Multiplayer/VoiceEvidence.cs.meta
    - Unity/Assets/Scripts/Multiplayer/LobbyMenu.cs
    - Unity/Assets/Scripts/Multiplayer/LobbySession.cs
    - Unity/Assets/Tests/PlayMode/VoiceNetworkTests.cs
    - Unity/Assets/Tests/PlayMode/VoiceUiTests.cs
    - tools/unity/game_probe.py
  findings:
    critical: 1
    warning: 0
    info: 0
    total: 1
  open_findings: [CR-03]
  follow_up:
    source_commit: 4c5de91
    reviewed_fix_commits: [db9593e, 267a9f9, 4c5de91]
    status: resolved
    resolved_findings: [CR-03]
    open_findings: []
    player_evidence: artifacts/game/20260926T233855Z-d1d41f13/voice-ui
final_follow_up:
  source_commit: 4c5de91
  status: resolved
  resolved_findings: [CR-01, CR-02, CR-03]
  open_findings: []
  open_findings_count: 0
  last_delta_base: db9593e
  last_delta_files_reviewed:
    - Unity/Assets/Scripts/Multiplayer/GameEvidence.cs
    - tools/unity/game_probe.py
    - tools/unity/build.py
---

> **Décision prioritaire du 28 septembre 2026 :** obligation Apple Design retirée pour tous les agents. Les mentions de ce skill ci-dessous sont historiques et ne doivent plus être exécutées. Les maquettes validées priment sur les anciens choix de style ; voir `.planning/DECISION-REFERENCE-VISUELLE-2026-09-28.md`.


# Phase 05 : revue du code de production des plans 01 à 07

**Snapshot examiné :** `0bdadb9`, changements depuis `0b7034e^`.
**Profondeur :** standard, avec suivi ciblé des appels et des transitions.
**Conclusion :** deux défauts de comportement à corriger. Aucun défaut supplémentaire de confidentialité démontré dans ce périmètre. Ce rapport ne couvre pas le chantier 05-08.

## Narrative Findings (AI reviewer)

### CR-01 — BLOCKER — Le rejeu idempotent du lancement ferme le vocal sans republier ses droits

**Priorité :** P2. **Statut au snapshot :** ouvert.

**Fichier :** `/Users/sayanth/Desktop/werewolf/Unity/Assets/Scripts/Multiplayer/LobbySession.cs:628–631`.
**Appel pertinent :** `/Users/sayanth/Desktop/werewolf/Unity/Assets/Scripts/Game/GameRules.cs:48–49`.

**Problème.** `TryStartGame` conserve la commande précédente lorsque son identifiant est rejoué. `GameRules.TryStart` retourne alors le résultat `Accepted` mémorisé, avant le garde `State != null`. La couche session exécute néanmoins `ResetVoice(false)` et vide `voicePublicStamp`. Comme `LocalGameView` existe déjà, elle saute `BroadcastGameViews`. L'accusé idempotent provoque donc une véritable révocation de tous les droits vocaux, sans publication de la matrice de la partie courante.

**Scénario reproductible.** Ouvrir un salon de six sessions avec le vocal de nuit normal. Garder une horloge de partie fixe. Appeler `host.TryStartGame(id)` puis laisser les invités recevoir leur vue et leur `VoiceAccess`. Appeler à nouveau `host.TryStartGame(id)` avec le même identifiant, sans changer la phase. Les deux appels retournent `true`, mais le second fait passer `LocalVoiceCanSend` à `false` sur l'hôte et, après réception du nouvel accès, chez les invités. Un simple `Pump` sans nouvelle révision ne republie pas les droits. Le défaut n'exige pas un paquet falsifié ; il se situe dans l'API qui garantit explicitement le rejeu de cette commande. Le menu actuel génère un nouvel identifiant par lancement et n'expose pas directement ce rejeu.

**Effet.** Capture arrêtée et conversation interrompue jusqu'à une publication ultérieure de vue provoquée par un événement du jeu. Un doublon accepté doit conserver les droits courants et ne doit pas produire une fausse transition vocale.

**Correctif nécessaire.** Distinguer le lancement effectif du résultat accepté mis en cache : révoquer et publier uniquement lors de la création de la partie. Une alternative est de reconstruire les droits courants dans tous les chemins acceptés, mais éviter une révocation inutile lors d'un simple rejeu préserve aussi la continuité audio. Ajouter un test TLS avec horloge fixe : premier appel puis même identifiant, même jeu, droits/audiences inchangés et voix toujours livrée.

**Référence.** `docs/reference-plugin/04-visibilite-chats-et-interactions.md` §§1–3 et 10 : droits distincts et vocal ajouté par Unity. `05-CONTEXT.md` D-01/D-03 : droits dérivés de l'état public, sans fermeture additionnelle causée par le rejeu d'une commande.

**Preuve de cette revue.** Chemin déterministe établi par lecture du snapshot, sans exécution de test. Constat transmis à l'orchestrateur pour reproduction RED et correction indépendante pendant 05-08.

### CR-02 — BLOCKER — Les réglages audio conservent l'ancienne audience après une mort ou un changement nuit/jour

**Priorité :** P2. **Statut au snapshot :** ouvert.

**Fichier :** `/Users/sayanth/Desktop/werewolf/Unity/Assets/Scripts/Multiplayer/LobbyMenu.cs:943–955`.
**Appels pertinents :** même fichier, `UpdateVoicePresentation` lignes 239–278 et `OnGameView` lignes 519–522.

**Problème.** `BuildVoiceControls` crée le texte décrivant le canal et son audience à partir de la vue au moment de la construction. Ce `Text` n'est conservé dans aucun champ. Les mises à jour continues ne recalculent que le statut du microphone, les locuteurs et le bouton d'activation. Lors d'une nouvelle vue, `OnGameView` rafraîchit Carte, Partie et Discussion, mais exclut Accessibilité, qui contient précisément les réglages audio. Le texte d'audience reste donc celui d'avant la transition alors que les véritables permissions vocales et le statut du micro ont changé.

**Scénario reproductible.** Avec un Villageois vivant, ouvrir Réglages audio pendant une nuit silencieuse et laisser le panneau ouvert jusqu'au jour sans fin de partie. La phrase « Canal des vivants : vocal coupé pendant la nuit » reste affichée alors que le micro peut redevenir actif et que le canal est ouvert. Variante : ouvrir ce panneau en étant vivant, puis mourir à l'aube dans une partie qui continue ; le panneau conserve l'annonce du canal des vivants au lieu d'expliquer le canal des morts. Ces transitions ne passent par aucune des branches forçant l'ouverture d'un autre écran pour un pouvoir personnel ou un résultat final.

**Effet.** Le joueur reçoit une indication erronée sur les personnes qui peuvent l'entendre ou sur la fermeture du canal au moment d'activer/régler son micro. Le routage réseau reste autoritaire : ce constat décrit un défaut de retour d'état, pas une fuite de voix démontrée.

**Correctif nécessaire.** Conserver le libellé d'audience et le recalculer depuis la vue publique courante, en réutilisant `UpdateVoiceLabel` pour ajuster sa hauteur sans reconstruire le curseur ni perdre le focus. À défaut, rafraîchir Accessibilité sur ces changements en restaurant explicitement focus, défilement et édition. Ajouter un test UI synthétique qui garde ce panneau ouvert pendant nuit→jour et vivant→mort, puis contrôle le nouveau texte et la préservation du focus. Vérifier ensuite le rendu réel à 100/150 % dans la campagne 05-08.

**Référence.** `docs/reference-plugin/04-visibilite-chats-et-interactions.md` §§1–3, 6, 10 ; `05-CONTEXT.md` D-01/D-04 et `05-UI-SPEC.md`, Interaction & State Contract : l'audience des morts et l'état nocturne doivent être expliqués à chaque transition. Skill `apple-design` §§1, 3, 15 : retour immédiat, interaction non interrompue et hauteur adaptée au texte réel.

**Preuve de cette revue.** Contrôle statique des branches de rafraîchissement et des références de composants, sans prétendre à une observation visuelle du Player. Constat transmis à l'orchestrateur.

## Couverture et limites

`AGENTS.md`, `docs/REFERENCE-LOUPGAROU.md`, le chapitre 04 §§1–6, 8, 10, `05-CONTEXT.md`, `05-UI-SPEC.md`, `05-TECHNICAL-NOTES.md` et `DECISION-SORCIERE-ACTION-DIRECTE.md` ont été consultés. Le skill Apple Design a été lu personnellement, §15 compris. Aucun répertoire de skills projet `.Codex/skills` ou `.agents/skills` n'était présent. Les exclusions Git ont été respectées ; les artefacts ignorés n'ont pas été inspectés comme sources.

Les nouveaux composants vocaux ont été lus entièrement. Dans les grands fichiers hérités, la revue porte sur les changements du diff et les appels nécessaires. Les vérifications statiques couvrent : capture au geste et arrêt par session ; jetons d'autorisation et callbacks tardifs ; anneau, conversion mono/FIR et abandon après poll différé ; codec 321 échantillons/164 octets et oracle indépendant ; identité TLS et audiences autoritaires ; files bornées et priorité des commandes ; générations de révocation ; callback audio sans attente sur le producteur ; métadonnées séquence/horodatage corrigées dans `be7385d` ; états vivant/mort, succession nocturne, résultat et déconnexion ; libellés et contrôle audio ; garde des gestes de scène ; import macOS, exclusion Windows et chaîne de signature.

Le chapitre 04 §8 impose l'absence d'indice sonore d'action secrète : le stamp vocal lu dépend du jeu, de la phase, du contexte nuit, de l'option et des états publics des participants, pas des cibles ou potions. Les chemins privés utiles de `GameRules` ont été consultés. La décision Sorcière reste premier clic admissible après choix de potion ; aucun changement de ce parcours n'a été identifié dans le diff vocal examiné.

Les sources de tests committées de matrice, permission, capture, cycle, réseau, lecture et UI ont été consultées comme contexte, ainsi que les rapports 05-06/05-07. Leurs succès historiques ne remplacent pas la revue ni une nouvelle exécution. Aucun test, Unity, build, processus long, microphone ou modification de source n'a été lancé par ce relecteur. Aucune validation des pixels, du dialogue OS réel, de l'acoustique, de Windows physique, d'Internet ni approbation esthétique n'est déduite du code.

Seul ce rapport est écrit ; aucun index Git ni commit utilisé. Aucun prépass structural n'a été fourni. Les fichiers `GameEvidence`, `VoiceEvidence` et le chantier `game_probe` de 05-08 sont exclus. Les correctifs ultérieurs demandent une revue de leur commit et une preuve ciblée avant de clôturer ces constats ; ils ne changent pas rétrospectivement le résultat du snapshot `0bdadb9`.

## Suivi séparé des correctifs

### CR-01 — corrigé dans `1e7b7d9`, diff relu

À la demande de l'orchestrateur après clôture de la revue initiale, le diff committé `1e7b7d9` et le test de régression `8692f40` ont été relus. Le bloc `ResetVoice(false)` / invalidation du stamp / publication est désormais entièrement conditionné par l'absence de première vue. Un `Accepted` rejoué conserve donc la génération et les routes déjà en vigueur. Aucun écart supplémentaire identifié dans ce correctif ciblé.

Le test `ReplayedAcceptedStartKeepsFirstNightVoiceAccess` ouvre six sessions TLS, rejoue le même identifiant et contrôle la conservation de l'epoch, du droit d'émission hôte et de l'acceptation d'un bloc. L'exécutant a fourni le RED `artifacts/tests/20260926T230653Z-18096cd1/results.xml` et le GREEN ciblé **1/1** `artifacts/tests/20260926T230734Z-4c45be2e/results.xml`. Ces résultats sont rapportés par l'exécutant ; le relecteur n'a ni exécuté les tests ni inspecté ces artefacts ignorés. Le correctif répond au chemin fautif démontré. CR-01 est clos pour ce commit.

### CR-02 — corrigé dans `d841ede`, diff relu

Le correctif et le test committé `37d14b4`, y compris l'ajustement de fixture dans `d841ede`, ont été relus à la demande de l'orchestrateur. `voiceChannelLabel` conserve désormais le composant et `UpdateVoicePresentation` recalcule chaque frame son texte depuis `Session.LocalGameView` via `VoiceChannelText`. `UpdateVoiceLabel` réajuste la hauteur lorsque le texte change. Cette voie couvre à la fois nuit/jour et vivant/mort, sans reconstruire les contrôles ni changer le routage. Référence préservée : chapitre 04 §§1–3, 6, 10 et adaptation D-01/D-04 ; Apple Design §§1, 3, 15 pour retour immédiat et texte variable. Aucun écart supplémentaire identifié dans le correctif. CR-02 est clos pour ce commit.

L'exécutant fournit un GREEN ciblé **1/1**, `artifacts/tests/20260926T231000Z-a515aa85/results.xml`. Le test final ouvre les réglages après le lancement, avance réellement la phase nuit silencieuse→jour et vérifie que le même libellé décrit désormais les vivants sans fermeture nocturne. Précision de couverture : les assertions sur l'identité du slider et le focus se trouvent **avant** la boucle de transition ; elles ne constituent donc pas une assertion après changement de phase. La préservation des composants est ici établie par le correctif en place et par la référence du libellé utilisée après transition. La variante mort et le rendu 100/150 % ne sont pas exécutés par ce test. Le RED initial utilise la présence du nouveau champ privé comme première assertion, ce qui en limite la valeur de reproduction comportementale ; le défaut initial reste démontré par les branches statiques consignées plus haut. Aucune exécution de test ou inspection de Player par le relecteur.

Les compteurs de frontmatter restent ceux de la revue initiale `0bdadb9` ; `follow_up` décrit séparément les constats restant ouverts après correctif.

## Revue du delta 05-08 — snapshot `9e85c8d`

**Périmètre :** les neuf fichiers du diff committé `0bdadb9..9e85c8d` listés sous `delta_review`. Lecture du code committé uniquement, sans chantier non committé, nouveau test, Unity, microphone, build ou image. CR-01 et CR-02 restent clos. Le test UI au snapshot `9e85c8d` ajoute désormais les assertions slider/focus **après** la transition : la limite de couverture signalée pour `d841ede` est donc levée dans le code de ce test, sans nouvelle exécution par le relecteur.

### CR-03 — BLOCKER — Le rapport vocal certifie une confidentialité non mesurée et assimile des états aux preuves audio de transition

**Priorité :** P1 pour la fiabilité de la porte de validation 05-08. **Statut au snapshot :** ouvert. Il s'agit d'un défaut de preuve automatisée, pas d'une fuite audio de production démontrée.

**Fichiers :** `/Users/sayanth/Desktop/werewolf/Unity/Assets/Scripts/Multiplayer/GameEvidence.cs:199–203`, `248–249`, `478–479`, `543–544`, `650–652`, `675–677`, `687–691` ; `/Users/sayanth/Desktop/werewolf/tools/unity/game_probe.py:80–107`.

**Problème principal.** `voiceNoForbiddenBytes` est mis à `true` sans observation dans `VoiceInitial`, puis remplacé en fin de sonde par `!guestSawCanary`. Or ce drapeau ne surveille que les canaris UTF-8 du chat des loups et son callback n'est installé que pour le scénario littéral `permissions` (`GameEvidence.cs:605–608`). Dans les scénarios `voice-*`, il reste donc faux par construction et `voiceNoForbiddenBytes` devient vrai, même si un `VoiceFrame` interdit a atteint le Player. Le validateur exige ensuite ce booléen et écrit un résultat vocal passé avec ce champ, sans preuve d'audience audio.

**Scénario reproductible par traçage.** Exécuter `voice-ui` avec une régression de routage qui transmet un bloc de l'hôte mort à l'invité vivant. Aucun code du nouveau scénario ne lit les payloads `VoiceFrame` pour comparer auteur/génération/audience. La régression ne modifie pas `guestSawCanary`, donc le rapport conserve `voiceNoForbiddenBytes=true` et le validateur n'a aucune assertion capable de détecter cet envoi. Le témoin positif d'une trame autorisée ne rend pas ce témoin négatif inexistant valide.

**Autres limites de la même preuve.** Les champs de transition demandent la même distinction entre état observé et audio réellement éprouvé :

| Champ | Ce que le snapshot mesure réellement | Ce qu'il ne permet pas d'attester |
|---|---|---|
| `voiceDead` | Mort publique de l'hôte et `LocalVoiceCanSend` ; côté invité, droit du vivant | Livraison vivant→mort, mort→mort et absence mort→vivant sur les octets/callbacks |
| `voiceResult` | Droit d'envoi en Result, plus existence du composant lecteur chez l'hôte | Nouvelle voix effectivement consommée après réunion des audiences, maintien du mute |
| `voiceHostClosed` | Simple copie du diagnostic réseau `HostClosed` | Arrêt du faux périphérique, arrêt du callback/source et purge des buffers après fermeture |
| `voiceDay` | Événement `VoiceReceived` pendant un état de scène diurne | Consommation d'un nouveau bloc de cette génération dans le callback à cette phase |
| `voiceNightSilent` | Aucun démarrage synthétique et capture inactive pendant 300 ms en première nuit silencieuse | Rejet autoritaire d'un émetteur qui tente malgré tout un envoi, ou retour audible au jour |
| `voiceNightResumed` | Jamais assigné, jamais exigé par le validateur | Reprise explicitement vérifiée après silence |
| `voiceReset` | Retour salon côté hôte ; observation d'un GameId différent côté invité | Capture/lecture et files réellement réinitialisées, choix mute préservé |

`voiceUnexercised` n'indique que micro physique, Windows, Internet et écoute humaine. Les absences ci-dessus ne sont pas déclarées comme non exercées dans le rapport vocal. Les compteurs cumulés de callback et d'échantillons non nuls peuvent provenir de la première nuit ; ils ne remplacent pas un témoin après chaque transition. Les tests des plans antérieurs ne constituent pas la preuve Player 05-08 manquante.

**Correctif nécessaire, borné.** Instrumenter les payloads vocaux réellement reçus, avec auteur, génération et audience mémorisée pour cette génération, et compter séparément autorisés/interdits. Inclure un témoin positif et une tentative de livraison interdite pour éviter un succès dû à l'absence totale de trafic. Après mort, résultat ou reprise du jour, prendre un point de départ des métadonnées de lecture et attendre une nouvelle séquence consommée dans la génération concernée. À `HostClosed`, attendre les états de capture et files fermés et observer l'arrêt de l'entrée synthétique, par exemple avec `Running`/`Stops` dans `VoiceEvidence`. Ne pas stocker de PCM ni utiliser des données privées d'action pour ces métriques. Une assertion qui n'est pas exercée doit rester fausse ou porter un statut explicite « non exercée », être déclarée dans les limites, et ne pas être exigée/présentée comme preuve réussie. Ajouter au validateur des mutations de rapport vérifiant qu'une violation audio ou un témoin absent empêche le succès.

**Référence.** Chapitre 04 §§1–3 et 6 : séparation des droits, morts et audiences ; §8 : aucun indice d'action secrète ; §10 : voix ajoutée par Unity. `05-CONTEXT.md` D-01/D-03/D-05 : trames interdites absentes des payloads et files, transitions vérifiées et preuves synthétiques honnêtement bornées. Constat transmis immédiatement à l'orchestrateur et à l'exécutant pour correction avant preuve finale.

### Ce que la lecture du delta établit effectivement

`VoiceEvidence.Input` remplace l'entrée **avant** `VoiceCapture` par un anneau mono 48 kHz mathématique ; il ne génère pas directement les blocs réseau. Le contrôleur, rééchantillonnage, codec, transport, routage, décodeur et `VoicePlayback` restent ceux de production. Aucun appel `Microphone.Start` ni demande native de permission n'est ajouté à ce faux périphérique. L'injection exige simultanément `--qa-game` et un scénario `voice-*` dans `MultiplayerBootstrap`; le composant de sonde exige `--qa-game`. Aucun effet supplémentaire démontré sur un lancement normal.

Pour les nuits ouvertes, les deux Players attendent séparément au moins trois événements de réception de l'autre identité, des échantillons non nuls dans leur propre callback et une séquence effectivement jouée. Cela constitue une vraie instrumentation du chemin audio synthétique dans chaque processus, sans constituer une écoute humaine. Les autres sessions TLS du scénario douze joueurs ne possèdent pas cette source synthétique : ce parcours prouve douze présences et **deux** émetteurs Players, pas douze voix simultanées. Le banc de charge 05-07 est une preuve distincte.

Le schéma Python impose une liste exacte de champs et des types/taille bornés. Les fichiers exécutés et l'archive sont comparés aux empreintes du manifeste avant lancement ; les deux rapports doivent reprendre l'empreinte fournie et converger sur GameId/résultat/projection. Le champ Player `buildArchiveSha256` est l'argument du lanceur, pas une empreinte recalculée par le Player. Aucun paquet ou manifeste ignoré n'a été inspecté pendant cette revue : la correspondance à la révision finale doit encore être établie par le processus de livraison.

Les « pics » de file/source du rapport sont des maxima **échantillonnés dans `Update`**, pas des compteurs de maximum enregistrés à chaque insertion. Ils peuvent manquer un maximum entre deux observations, notamment après un `Pump`; cette limite doit accompagner leur présentation. Aucun test ou simple existence de capture n'est utilisé ici comme validation Apple Design des pixels. Les contrôles Sorcière n'ont pas de nouveau chemin d'activation dans ce delta.

## Suivi CR-03 — correctif `db9593e`

Le diff committé `9e85c8d..db9593e` a été relu dans `GameEvidence.cs`, `VoiceEvidence.cs`, `tools/unity/game_probe.py` et `tools/unity/build.py`, avec l'appel pertinent de `TlsTransport`. À la demande explicite de l'orchestrateur, les rapports statiques `host.json`, `guest.json`, `result.json` de `artifacts/game/20260926T233044Z-ce3baaf4/voice-ui` et les métadonnées du manifeste Mac `artifacts/builds/20260926T233007Z-098250dd/macos` ont été consultés. Aucune sonde ni commande de test exécutée, aucune image ou donnée audio brute inspectée.

### Volets corrigés et corroborés

- `VoiceWireAudit` observe les vrais payloads TLS à la réception, avant leur remise à la session (`TlsTransport.cs:171`). Il mémorise l'audience et la génération du dernier `VoiceAccess`, puis compte chaque `VoiceFrame` autorisé ou interdit (`VoiceEvidence.cs:89–116`). Les canaris de chat ne servent plus de preuve vocale. Les rapports donnent **2 976 trames autorisées / 0 interdite** sur les quatre sessions QA observées par l'hôte, et **135 / 0** chez l'invité. Le total hôte décrit ces réceptions QA, pas le nombre de blocs consommés par le Player hôte.
- Le silence comporte désormais un vrai envoi `VoiceIntent` sur la connexion TLS d'une session dont le droit d'émission est fermé (`GameEvidence.cs:243–255`). Aucun bloc de cette identité ne rejoint les audiences observées après cet envoi ; le rejet local, l'absence de démarrage et la capture inactive sont contrôlés séparément. Le validateur exige ce témoin hostile côté hôte et zéro trame interdite.
- Jour et résultat attendent une nouvelle métadonnée de lecture, datée après l'entrée dans le contrôle, dans le callback de chaque Player (`GameEvidence.cs:660–670`, `706–710`, `789–798`, `869–873`). Les deux processus enregistrent des callbacks et des échantillons non nuls. La reprise après la nuit silencieuse est maintenant renseignée et exigée. Cela prouve une consommation synthétique, pas une écoute humaine.
- Après la mort publique de l'hôte, celui-ci continue d'entendre le Player vivant ; une session morte reçoit de nouveaux blocs de l'hôte mort, tandis que l'invité vivant contrôle l'absence de blocs de cet auteur pendant la même fenêtre synchronisée (`GameEvidence.cs:638–649` et branche invitée correspondante). Rapport : **12** trames mort→mort, **0** mort→vivant. Le total global interdit complète le compteur par auteur, qui compte seulement les trames admises par `VoiceAccess`.
- À la fermeture de l'hôte, l'invité attend capture inactive, entrée synthétique arrêtée, compteur d'arrêts positif, aucune source de lecture et aucune trame en file (`GameEvidence.cs:887–892`). Le rapport invité montre **8 démarrages / 8 arrêts**, avec `voiceHostClosed=true`. Le **8/7** hôte ne prouve pas sa propre clôture audio ; son champ `voiceHostClosed` reste correctement faux et n'est pas exigé pour ce rôle.
- Le schéma strict et son validateur exigent désormais des trames positives, zéro interdite et les témoins propres aux rôles ; les mutations de fixture ajoutées ciblent les compteurs absents ou interdits. Leur code a été relu, sans exécution par ce relecteur.

Ces contrôles répondent au défaut principal de confidentialité non mesurée de CR-03. L'audit générique compare les trames aux droits annoncés par l'hôte ; les scénarios ciblés silence et mort→vivant ajoutent des attentes indépendantes du simple accord avec `VoiceAccess`. Ce n'est pas une exploration exhaustive de toutes les matrices possibles. Le faux périphérique demeure injecté avant capture, sans permission native ni `Microphone.Start`. Les gardes de lancement QA ne sont pas modifiés.

### Reliquat CR-03 au snapshot `db9593e` — résolu dans le suivi final ci-dessous

**BLOCKER, P1 — reliquat du même défaut de preuve.** `voiceReset=true` reste assigné à la seule observation d'un GameId différent (`GameEvidence.cs:229–234`) ou d'un retour salon (`724–726`). Le validateur le présente toujours comme une condition de réussite vocale (`game_probe.py:102–105`). La sonde ne mesure pas la purge capture/lecture/files au reset ni la conservation du choix mute au résultat/reset. De plus, `keyboardAccess=true` est assigné à la seule présence d'un slider (`GameEvidence.cs:326–328`), sans navigation clavier exercée dans cette branche. Ainsi, désactiver la réinitialisation audio tout en conservant les vues, ou casser la navigation vers le slider en conservant le composant, laisserait ces déclarations positives.

**Correctif restant borné :** distinguer les observations d'état GameId/salon des assertions audio, laisser les assertions non exercées fausses ou les déclarer explicitement comme non exercées, et ne pas déduire `keyboardAccess` de l'existence d'un contrôle. Adapter le schéma/validateur et les limites écrites en conséquence ; une nouvelle campagne étendue n'est pas nécessaire si ces limites sont déclarées honnêtement. La liste actuelle `voiceUnexercised` demeure limitée à micro physique, Windows, Internet et écoute humaine (`game_probe.py:89–90`), et ne couvre donc pas ces absences. Le reste de CR-03 est résolu par le correctif ci-dessus.

### Paquet et limites de la lecture statique

Les deux rapports et le résultat reprennent la même empreinte d'archive que le manifeste : `1470f82ea92af79c8aa6164102117ebf8ebcc9bdbe4bc68c20ef2aaa5d6e3e95`. Le manifeste annonce macOS ARM64, Mono, Unity 6000.3.17f1 et 178 fichiers. Les rapports convergent sur le même hash de GameId et de projection finale, résultat Village, tour 7/révision 29. Cette lecture contrôle la cohérence des métadonnées fournies ; elle ne recalcule pas les empreintes des 178 fichiers et ne reconstruit pas le paquet depuis le commit. Le lanceur contient les vérifications de fichiers/archives déjà décrites plus haut. Aucune validation Windows ou humaine n'en découle.

Le delta inclut aussi le self-test packaging **RED** de `dd49896` : il exige le rejet d'un bundle micro Mac dans une arborescence Windows (`build.py:36–52`), mais `verify_package` au snapshot `db9593e` ne vérifie encore que exe/Data/dll (`70–73`). La fixture atteint donc son `AssertionError` par lecture déterministe. Ce point a été signalé à l'orchestrateur pour attendre le correctif GREEN de packaging ; il ne démontre pas que le Player Windows livré contient ce bundle. Aucun nouveau constat de production n'est créé à partir de cette étape de test volontairement incomplète.

Référence maintenue : chapitre 04 §§1–3, 6, 8, 10, adaptation vocale D-01. L'audit visuel Apple Design et la manipulation clavier réelle restent distincts de cette revue. Aucun chemin Sorcière, ciblage ou indice d'action secrète n'est modifié par ce correctif. Les compteurs initiaux et CR-01/CR-02 clos restent inchangés.

## Clôture ciblée — snapshot `4c5de91`

**Périmètre final :** diff `db9593e..4c5de91`, trois fichiers listés dans `final_follow_up`, commits `267a9f9` et `4c5de91`. Référence du plugin relue : chapitre 04 §§1–3, 6, 8, 10 ; aucune modification des droits de jeu ni du premier clic Sorcière. **CR-03 est clos ; CR-01 et CR-02 restent clos. Zéro constat ouvert dans les périmètres relus.** Les compteurs historiques des snapshots initiaux restent conservés séparément.

Le reset n'est plus déduit du seul état de vue. Les deux Players coupent volontairement leur micro, attendent l'arrêt de l'entrée synthétique, puis exigent qu'une métadonnée de lecture de l'autre identité existe **avant** le retour salon. Après celui-ci, la sonde attend une génération avancée, aucune trame en file, aucune source et la disparition de cette métadonnée (`GameEvidence.cs:762–784`, `951–973`). Les cinq nouveaux booléens détaillent génération, files, lecture ancienne, mute et rematch ; le validateur les exige tous. Des fichiers de synchronisation empêchent l'hôte de lancer la revanche avant le contrôle invité. La revanche vérifie GameId distinct et nouvelle génération ; l'invité vérifie aussi que le choix micro reste coupé (`790–800`, `974–984`). Les anciennes assignations positives fondées uniquement sur la vue sont supprimées. Le témoin de lecture antérieure empêche la purge de passer simplement parce qu'aucune lecture n'aurait existé.

`ProbeVoiceKeyboard` injecte désormais de véritables événements synthétiques dans l'Input System du Player (`GameEvidence.cs:369–405`). Depuis le slider sélectionné, Tab doit déplacer le focus, Maj+Tab le ramener, Gauche diminuer le volume, Droite le restaurer, et Échap quitter les réglages. `keyboardAccess` ne dépend plus de la seule présence du slider, et le validateur refuse un résultat faux. Le clavier synthétique est supprimé et le clavier natif réactivé dans `finally`. La preuve couvre ce circuit autour du slider ; elle ne certifie pas chaque parcours clavier du jeu ni le clavier physique/OS.

Les rapports statiques `artifacts/game/20260926T233855Z-d1d41f13/voice-ui/{host,guest,result}.json` corroborent les nouvelles assertions : deux PID distincts **2830/2837**, `keyboardAccess` et les cinq assertions de reset vrais chez chacun, **7 démarrages/7 arrêts** chacun, **86 callbacks** chacun. Les routes donnent **3 829 trames autorisées/0 interdite** sur les sessions QA de l'hôte, **223/0** chez l'invité, **8** nouvelles trames mort→mort et **0** mort→vivant. Les témoins de silence, reprise/jour, mort et résultat sont positifs ; `voiceHostClosed` est vrai uniquement chez l'invité. Les deux rapports partagent GameId/projection finale et l'empreinte d'archive `aa7d193a9367c017c23fb72d47f24bbcf0e7669f2ff0f54fdea2c393b674ee2c`. Ces rapports démontrent le correctif QA de `267a9f9` ; la livraison construite après le changement Python `4c5de91` et sa campagne sont une étape distincte, encore conduite par l'exécutant lors de cette revue.

La garde Windows de `4c5de91` refuse maintenant tout `WerewolfVoicePermission.bundle` ou `VoiceMicrophonePermission.mm` dans l'arborescence du paquet (`build.py:88–92`). Elle répond directement à la fixture RED de `dd49896` : l'absence de garde signalée au snapshot précédent est résolue. La vérification Mac contrôle signature et validateur du pont natif (`78–87`). La provenance utilise une empreinte déterministe des chemins et contenus suivis sous `Unity` et `tools/unity` (`36–46`), vérifiée à nouveau après compilation (`156–157`), écrite dans les manifestes et comparée entre Mac et Windows pendant la vérification de livraison (`187–203`). La provenance porte sur ces fichiers suivis ; elle n'est pas une affirmation de reproductibilité complète de l'environnement Unity. Aucun paquet Windows ni test de packaging exécuté par ce relecteur.

Limites maintenues : les contrôles sont synthétiques et ciblés, les pics sont échantillonnés, deux Players émettent réellement. Le mute est maintenant éprouvé du résultat vers le salon et la revanche ; cette sonde n'exerce pas un joueur déjà muet avant l'entrée en résultat. Le dernier HostClosed survient après cette coupure volontaire ; la sonde précédente `233044Z-ce3baaf4` conserve le témoin d'arrêt lors de fermeture avec capture précédemment active. Aucune écoute humaine, permission OS réelle, microphone physique, exécution Windows, Internet ou approbation esthétique n'est attestée. Les nouvelles captures morts/résultat ont été produites mais leurs pixels ne sont pas inspectés par ce relecteur ; l'inspection visuelle communiquée par l'orchestrateur appartient à sa revue distincte. Aucun test, build, Unity, microphone, modification de source, index ou commit lancé pendant cette clôture.

---

_Reviewer : Codex — gsd-code-reviewer ; revue indépendante standard._
