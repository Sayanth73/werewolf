---
phase: 05-parler-ensemble-selon-son-tat-dans-la-partie
plan: "07"
subsystem: voice-transport-and-audio
tags: [unity, tls, voice, stress, resampling, privacy]
requires:
  - phase: 05-06
    provides: Contrôle vocal, capture autorisée et lecteur AudioSource
provides:
  - Banc de 12 sessions TLS et 11 flux distants pendant 30 secondes avec votes réels
  - Sonde de révocation sous writer retenu et rejet de trame déjà écrite sous ancien Access
  - Limite de fraîcheur de 200 ms à la reprise de capture après pause
affects: [05-08]
tech-stack:
  added: []
  patterns: [mesures monotones production vers callback sans audio persistant, abandon de voix ancienne sous writer]
key-files:
  created:
    - Unity/Assets/Tests/PlayMode/VoiceStressTests.cs
    - Unity/Assets/Tests/PlayMode/VoiceStressTests.cs.meta
  modified:
    - Unity/Assets/Scripts/Multiplayer/TlsTransport.cs
    - Unity/Assets/Scripts/Multiplayer/VoiceCapture.cs
    - Unity/Assets/Scripts/Multiplayer/VoicePlayback.cs
    - Unity/Assets/Tests/EditMode/VoiceCaptureTests.cs
    - Unity/Assets/Tests/PlayMode/VoiceNetworkTests.cs
key-decisions:
  - "Une reprise après 300 ms de pause jette la partie de l'anneau antérieure aux 200 ms les plus récents."
  - "Les métriques de charge sont des métadonnées monotones locales, sans contenu PCM persistant ni protocole QA privilégié."
patterns-established:
  - "La charge enregistre les pics de files et les abandons par raison, avec ACK de commandes et callback audio observés séparément."
requirements-completed: []
requirements-covered-partially: [VOICE-01, VOICE-02, VOICE-03, VOICE-04, VOICE-05, VOICE-06]
duration: 18min
completed: 2026-09-26
---

> **Décision prioritaire du 28 septembre 2026 :** obligation Apple Design retirée pour tous les agents. Les mentions de ce skill ci-dessous sont historiques et ne doivent plus être exécutées. Les maquettes validées priment sur les anciens choix de style ; voir `.planning/DECISION-REFERENCE-VISUELLE-2026-09-28.md`.


# Phase 05 Plan 07 : Révocation vocale et charge de douze participants

**Douze sessions TLS synthétiques ont porté onze voix distantes, trois changements de vote et une transition autoritaire pendant trente secondes ; la capture jette désormais l'audio trop ancien après une pause de 300 ms.**

## Référence et périmètre

`docs/REFERENCE-LOUPGAROU.md` et `docs/reference-plugin/04-visibilite-chats-et-interactions.md` §§1–6, 8, 10 ont été relus avant les tâches et la revue. La visibilité, les canaux textuels et la voix restent des droits distincts (§§1–3) ; la sélection/vote dans la scène conserve ses audiences privées (§5) ; les morts gardent leur statut et leur canal textuel (§6) ; aucune action secrète ne doit créer un indice sonore (§8). Le plugin ne contient pas de VOIP (§10) : la matrice vocale testée est l'adaptation Unity D-01 de `05-CONTEXT.md`. `DECISION-SORCIERE-ACTION-DIRECTE.md` reste prioritaire : Vie/Mort puis premier clic admissible, sans confirmation. Ce plan n'a changé ni ce parcours ni l'interface ; aucun examen visuel Apple Design nouveau n'est revendiqué.

## Résultats vérifiés

| Vérification | Résultat | Preuve |
|---|---:|---|
| `VoiceNetworkTests` sur vrais sockets TLS | 11/11 | `artifacts/tests/20260926T225236Z-dd6ef33c/results.xml` |
| `VoiceCaptureTests`, 48 kHz stéréo et 44,1 kHz mono, segments irréguliers, alias, pause et 80 cycles capture | 11/11 | `artifacts/tests/20260926T225055Z-f05f9fde/results.xml` |
| `VoiceStressTests.TwelveSyntheticCapturesKeepVotesAndCallbacksWithinBudgets` après revue de la corrélation | 1/1, 30,00 s | `artifacts/tests/20260926T225627Z-eab1b74a/results.xml` |
| `VoiceStressTests.PlaybackMixAndEightyRestartsRemainBounded` | 1/1 | `artifacts/tests/20260926T225213Z-2df13a9e/results.xml` |

Le banc utilise 12 sessions TLS réelles sur boucle locale, 12 signaux mathématiques distincts injectés avant `VoiceCapture`, et un vrai callback `AudioSource` hôte. Il a produit 18 690 blocs (capture régulière et rafale) et 3 065 160 octets de blocs encodés ; 16 207 blocs ont atteint l'hôte et 188 440 échantillons non nuls ont été consommés dans le callback. La latence production→premier échantillon joué, sur la même horloge monotone locale et **1 254 paires cohérentes auteur/génération/séquence**, est p50 **20,8 ms**, p95 **146,5 ms**, maximum **236,2 ms**. Le test exige au moins 500 observations et refuse toute latence négative, NaN ou infinie. Ces percentiles concernent les blocs observés joués ; les blocs abandonnés ne sont pas comptés comme une latence artificiellement longue. Les valeurs précédentes de `225110Z-2c9f3f4b` sont remplacées : la rafale incrémentait la séquence réelle sans mettre à jour la table de production, et la lecture de séquence/horodatage pouvait être déchirée entre threads.

Les pics de files étaient **19/48** intentions hôte et **4/44** blocs par writer. Trois commandes `TryVote` (début, changement, annulation via `null`) ont reçu un ACK accepté, maximum **69,4 ms**. La transition publique a été appliquée en **2 Pump**. Le writer retenu **301,4 ms** avec rafales dix fois plus rapides a abandonné **449** blocs par débordement, **38** par âge et **1** par révocation ; la première voix fraîche a été livrée **1,6 ms** après sa libération. Le plateau mémoire observé après échauffement était 610 734 080 octets, pic 723 263 488 et fin 657 051 648 octets ; les plafonds des files et du nombre de sources établissent la borne structurelle, sans inventer un seuil GC portable.

Le mix à onze sources a produit uniquement des valeurs finies dans `[-1,1]` ; son appel manuel a terminé en moins de 20 ms. Quatre-vingts initialisations/arrêts du lecteur n'ont laissé ni `AudioSource` ni clip vocal supplémentaire après destruction. La capture conserve sa phase fractionnaire sur une seconde de segments irréguliers 48 kHz stéréo et 44,1 kHz mono avec dérive mesurée au plus un échantillon. Le test d'alias à 12 kHz et les vecteurs codec antérieurs restent verts. Le callback réel, le compteur d'échantillons lus et l'absence d'écho local sont aussi exercés par `VoiceNetworkTests` et le banc de charge.

Le nouveau canari réseau distingue les octets déjà écrits des octets encore purgeables : sous writer retenu, le mute retire la voix avant écriture ; une vieille trame volontairement écrite après un nouvel `VoiceAccess` est visible par l'observateur de payload TLS mais absente des événements et de la file audio client. Les tests réseau existants couvrent mort, nuit silencieuse, retour salon/nouvelle partie, nouvel arrivant, vote privé sans nouvel epoch, séquences rejouées, tailles invalides et voix des morts absente des vivants. Les tests `VoiceCaptureLifecycleTests` des plans précédents couvrent reprise de périphérique et fermeture hôte ; ils n'ont pas été relancés dans ce plan. Consultation Voyante, potion Sorcière, mute en attente de permission et fermeture hôte après Result restent des parcours à corréler avec les canaris de confidentialité de la campagne 05-08, sans revendiquer ici un test dédié pour chacun.

## TDD, corrections et commits

- `3adb88d` — tâche 1 : canari writer/ancien Access. Nouveau test 1/1 passé immédiatement : les garanties étaient déjà implémentées.
- `77245dd` — tâche 2 : banc douze TLS, observations callback et compteurs d'abandon. Une première mesure de latence était erronée : le test associait les numéros de séquence réinitialisés après Access à l'ancienne génération. La corrélation par epoch a été corrigée avant la mesure valide. Une troisième intention de vote envoyait initialement la même cible au lieu de `null` ; ce doublon a été rejeté à juste titre par l'autorité, puis la fixture a été corrigée. Aucun de ces échecs de fixture n'était un défaut produit.
- `e0e2b57` — tâche 3 RED sémantique : pause 300 ms, **15** blocs encodés alors que le budget de fraîcheur en admet au plus **10**. `artifacts/tests/20260926T225021Z-d15543de/results.xml` contient l'échec d'assertion pertinent, sans compilation manquante ni timeout.
- `d4ec1d7` — tâche 3 GREEN : conserver seulement les 200 ms les plus récents et réinitialiser le filtre au point de saut. Tests EditMode 11/11 et charge PlayMode après correction passent.
- `be7385d` — correction de revue : les émissions de la rafale utilisent le même suivi de séquence que la capture, et le callback publie la paire séquence/horodatage par version impaire/paire sans verrou ni attente. Le lecteur refuse une paire instable ou appartenant à une génération remplacée. Nouveau banc 30 s vert avec toutes les latences positives.

## Déviations et limites

**[Rule 1 - Bug] Vieille capture transmise après un poll différé.** Découverte à la tâche 3 ; correction dans `VoiceCapture.cs`, vérifiée par le RED puis le GREEN ci-dessus. Le cas dépassement complet de l'anneau conserve son abandon existant. Aucun package ni changement de protocole ajouté.

Les sources sont synthétiques, les sockets sont locaux et le lecteur tourne dans le runner Unity. Aucun microphone physique, permission OS réelle, réseau Internet, qualité acoustique humaine ni Player Windows/macOS n'a été testé ici. Ces recettes et les builds relèvent de 05-08. Les compteurs ajoutés dans `TlsPeer` et `VoicePlayback` exposent seulement des métadonnées en mémoire ; aucun payload audio n'est persisté. Aucun nouvel endpoint, chemin d'authentification ou schéma n'a été introduit. La correction de revue ne modifie que la mesure ; la paire de métadonnées est lue avec trois tentatives bornées et le callback n'attend jamais le lecteur.

## Self-Check: PASSED

Les sept fichiers créés/modifiés du plan existent ; les cinq commits de code ci-dessus sont présents. `git diff --check` passe. Les quatre résultats XML finaux cités ont été inspectés et attestent les filtres ciblés. Aucun stub `TODO`/`FIXME`/placeholder introduit dans les fichiers touchés.
