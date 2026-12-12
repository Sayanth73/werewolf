---
phase: 05-parler-ensemble-selon-son-tat-dans-la-partie
plan: "06"
subsystem: voice-ui
tags: [unity, ugui, voice, microphone, accessibility, typography]
requires:
  - phase: 05-05
    provides: Capture synthétique injectable, contrôle au geste et lecture vocale autorisée
provides:
  - Réglages de périphérique et volume d'écoute persistés sous préfixe QA isolé
  - États de capture, permission, silence et reprise explicites avec réessai au geste
  - Indicateur de parole fondé sur les échantillons réellement consommés et vidé à chaque epoch
  - Police système et rôles typographiques communs aux interfaces Unity
affects: [05-07, 05-08]
tech-stack:
  added: []
  patterns: [préférence audio séparée de capture active, police OS avec secours, rôle typographique avant mise à l'échelle]
key-files:
  created:
    - .planning/phases/05-parler-ensemble-selon-son-tat-dans-la-partie/05-06-SUMMARY.md
  modified:
    - Unity/Assets/Scripts/Multiplayer/LobbyUiPreferences.cs
    - Unity/Assets/Scripts/Multiplayer/LobbyMenu.cs
    - Unity/Assets/Scripts/Multiplayer/VoiceController.cs
    - Unity/Assets/Scripts/Multiplayer/VoicePlayback.cs
    - Unity/Assets/Scripts/Multiplayer/VoicePermission.cs
    - Unity/Assets/Scripts/Multiplayer/UiStyle.cs
    - Unity/Assets/Scripts/Runtime/PreviewControls.cs
key-decisions:
  - "Le volume 0–100 règle uniquement le gain de lecture ; la préférence de micro et les droits vocaux restent distincts."
  - "macOS exige un statut natif Authorized ; UnknownDesktop ou pont indisponible n'autorise pas la capture."
  - "La police suit les familles système disponibles avec vérification des glyphes français ; LegacyRuntime reste un secours."
patterns-established:
  - "Un badge de parole se calcule seulement après lecture d'échantillons audibles dans la génération courante."
  - "Le rôle titre/section/corps/aide détermine poids et interligne avant l'échelle de texte."
requirements-completed: []
requirements-covered-partially: [VOICE-02, VOICE-03, VOICE-04, VOICE-05, VOICE-06]
duration: 29min
completed: 2026-09-26
---

> **Décision prioritaire du 28 septembre 2026 :** obligation Apple Design retirée pour tous les agents. Les mentions de ce skill ci-dessous sont historiques et ne doivent plus être exécutées. Les maquettes validées priment sur les anciens choix de style ; voir `.planning/DECISION-REFERENCE-VISUELLE-2026-09-28.md`.


# Phase 05 Plan 06: Réglages audio et états vocaux accessibles

**Le joueur choisit un microphone et un volume d'écoute indépendant du mute, voit les causes d'absence ou d'échec et ne voit un indicateur de parole qu'après lecture audio permise.**

## Performance

- **Début :** 2026-09-26T21:55:22Z
- **Fin :** 2026-09-26T22:24Z environ, après correction de revue
- **Tâches :** 2/2, complétées par la correction typographique explicitement demandée pendant l'exécution
- **Aucun build Player ni microphone physique déclenché dans ce plan.**

## Référence, décisions et vérification

`docs/REFERENCE-LOUPGAROU.md` et `docs/reference-plugin/04-visibilite-chats-et-interactions.md` §§1–6, 8, 10 ont été consultés avant les tâches et la revue. Les droits de vue, de lecture/écriture textuelle et de voix restent distincts (§§1–3). Les morts conservent leur canal textuel et leur présence (§6) ; ni vote ni action secrète ne produit d'indice sonore (§8). Le plugin n'implémente pas de VOIP (§10) : la matrice vivants/morts/nuit et les réglages sont l'adaptation Unity approuvée de `05-CONTEXT.md` D-01/D-02/D-04. La visée/clic et le premier clic admissible de la Sorcière, sans confirmation selon `.planning/DECISION-SORCIERE-ACTION-DIRECTE.md`, n'ont pas été modifiés. Les suites `VoiceNetworkTests` 10/10 et `VoicePermissionsTests` 2/2 contrôlent routage et audiences ; le panneau audio ferme `SceneInputAllowed` et bloque ses gestes pour ne pas envoyer de vote ou potion.

| Travail | RED | GREEN et preuve |
|---|---|---|
| Tâche 1 : périphérique, volume, erreurs | `513af9b`, échec d'assertion utile dans `artifacts/tests/20260926T215559Z-728a988d/results.xml` | `facd68f` ; `VoiceUiTests` 6/6, XML `20260926T220003Z-11bbb49c` |
| Tâche 2 : états, indicateur, coexistence | `56bde04`, indicateur faux attendu dans `20260926T220136Z-97ad6f09` | `10a0b8b` ; `VoiceUiTests` 8/8 (`20260926T220651Z-14560767`), `VoiceCaptureLifecycleTests` 7/7 (`20260926T221814Z-6a60b140`), `VoiceNetworkTests` 10/10 (`20260926T220730Z-874ee654`) |
| Correction typographique demandée | `b18c04d`, LegacyRuntime constatée par assertion dans `20260926T221032Z-b3251a7c` | `b6d32a9`, puis permission `e634ccd` ; `VoiceUiTests` 9/9 (`20260926T221737Z-34dd76bd`), `LobbyMenuTests` 10/10 (`20260926T221607Z-eefd2357`), `VoicePermissionTests` 8/8 (`20260926T221725Z-362df754`) |

Le test de typographie choisit **Helvetica Neue** sur le Mac de développement (`20260926T221442Z-492a9bfa/results.xml`). `SF Pro Text` n'était pas exposée comme famille utilisable par Unity ici ; aucun fichier de police n'est redistribué. Le provider essaie les polices système installées dans l'ordre prévu, valide `éèàùçœÉÀ’…` et garde `LegacyRuntime.ttf` seulement en secours. `PreviewControls`, `LobbyMenu`, `GamePresenter` et les repères de scène partagent ce provider. Les rôles titre, section, corps et aide déterminent poids/interligne avant le facteur 100/125/150 %. L'inspection de rendu Player reste due en 05-08.

Le panneau « Réglages audio » expose la liste actualisée, un choix explicite, un curseur et des commandes de volume au clavier, une valeur en pourcentage, les causes d'échec et un réessai au geste. Un périphérique disparu arrête et purge l'émission ; le changement ne relance le nouveau périphérique que si la préférence micro est active et que la permission l'autorise. La préférence de périphérique et le volume persistent ; chaque nouveau salon démarre toujours micro coupé. Le volume zéro coupe uniquement l'écoute locale. `UnknownDesktop` de Windows conserve un diagnostic d'échec indéterminé ; macOS `Denied`/`Restricted` et pont inconnu n'ouvrent pas la capture. Refus, permission non confirmée et erreur du pont exigent un nouveau geste avant reprise. Le jeu et le chat restent accessibles ; aucune promesse d'annulation d'écho n'est affichée.

Le libellé distingue canal commun, vivants, morts et nuit silencieuse. L'indicateur « Parle » lit uniquement les compteurs du callback `VoicePlayback`, après consommation de PCM avec gain positif ; il n'utilise ni la présence d'un paquet ni une activité envoyée par un canal interdit. La génération de lecture est remplacée à chaque epoch. Un vivant ne reçoit pas les trames des morts selon le routage autoritaire existant ; aucun badge de mort ne peut donc apparaître chez lui. Mute et volume ne changent pas ces droits.

## Déviations et corrections

**[Règle 1 — refus et pont natif]** Un statut macOS indéterminé ou une exception d'interop pouvait laisser l'attente native ou permettre un diagnostic ambigu. `VoicePermission` renvoie un état inconnu récupérable et termine une attente si la demande/lecture native échoue ; `VoiceController` refuse la capture sur Mac inconnu et demande un nouveau geste après refus. Tests permission 8/8 et cycle 7/7 ; commits `facd68f`, `e634ccd`.

**[Règle 1 — préférences QA persistées]** Les tests de capture héritaient du dernier périphérique choisi dans le préfixe QA. Les fakes sélectionnent maintenant explicitement `synthetic` et testent le changement depuis un autre choix ; cycle 7/7, commit `10a0b8b`.

**[Règle 1 — focus et défilement]** Le nouvel ensemble de contrôles audio révélait qu'une restauration différée de défilement pouvait contredire la navigation clavier. Le déplacement de focus annule cette restauration ; `LobbyMenuTests` 10/10 à 150 %, commit `b6d32a9`.

**[Demande explicite du créateur — typographie Apple Design]** La base commune utilisait `LegacyRuntime.ttf` et un interligne fixe ; `PreviewControls` la chargeait directement. Le provider système, les rôles typographiques et le contrat `05-UI-SPEC.md` ont été corrigés ; test des glyphes français et du composant initial 9/9, commit `b6d32a9`. Cela applique `/Users/sayanth/.agents/skills/apple-design/SKILL.md` §15 à la base UGUI, sans prétendre valider visuellement un Player.

## Limites et suite

Les tests utilisent permission et capture synthétiques ; ils ne prouvent ni microphone réel, dialogue OS, deux personnes au casque, acoustique, exécution Windows ni réseau Internet. Les tests de focus et mise à l'échelle ne remplacent pas l'inspection des PNG du vrai Player à 100 %, 150 % et 960×540/150 % prévue en 05-08. L'avis esthétique et la recette physique du créateur restent ouverts. 05-07 peut reprendre les contrôles audio ; l'orchestrateur seul met à jour `STATE.md`, `ROADMAP.md` et `REQUIREMENTS.md`.

## Addendum de revue avant build intermédiaire

La revue root a identifié deux erreurs réelles, corrigées sans toucher aux routes vocales ni aux mécaniques du plugin (`docs/reference-plugin/04-visibilite-chats-et-interactions.md` §§1–6, 8, 10). RED `09bc5d7` : deux échecs d'assertion métier, `artifacts/tests/20260926T222224Z-dc6fc1d8/results.xml`. GREEN `d8ac298` : `VoiceUiTests` 11/11 (`20260926T222351Z-730dd022`) et `VoiceCaptureLifecycleTests` 7/7 (`20260926T222405Z-e509d687`).

1. Un `VoiceCapture.Start` retournant `null` gardait son drapeau `Failed`. Le premier clic « Réessayer » réinitialisait seulement l'erreur du contrôleur ; le deuxième était nécessaire pour relancer la capture. Le geste unique purge maintenant l'échec de capture avant `Tick`, puis le périphérique synthétique rétabli démarre et progresse dans le même cycle. Aucune demande native ni délai additionnel.
2. Un statut court construit au départ conservait sa hauteur après passage à un refus long. Les libellés vocaux recalculent leur hauteur seulement lorsque leur texte change, avec la largeur et la police courantes ; le contenu UGUI est recalculé sans reconstruire le menu, perdre le focus ou interrompre le curseur. Le test à 150 % couvre refus long, 11 noms de locuteurs synthétiques et absence de chevauchement du contrôle suivant. Cela applique Apple Design §§1, 3, 15 aux tailles réelles et aux transitions réactives ; l'inspection des pixels Player reste en 05-08.

## Self-Check: PASSED

Les fichiers modifiés et les commits `513af9b`, `facd68f`, `56bde04`, `10a0b8b`, `b18c04d`, `b6d32a9`, `e634ccd`, `4b0312d`, `09bc5d7`, `d8ac298` existent. `git diff --check` est propre. Aucun stub nouveau qui empêche l'objectif du plan ni nouvelle surface réseau, auth ou données privées n'a été introduit. Les sources artistiques et `AGENTS.md` modifiés par d'autres intervenants n'ont pas été indexés.

---
*Phase: 05-parler-ensemble-selon-son-tat-dans-la-partie*
*Completed: 2026-09-26 UTC*
