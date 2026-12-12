---
phase: 04-jouer-avec-les-cinq-r-les-et-leurs-permissions
plan: "05"
subsystem: ui, presentation
tags: [visibility, transitions, accessibility, unity]
requires:
  - phase: 04-04
    provides: cinq rôles admis et Murmures anonymes
provides:
  - visibilité appliquée avant animation et ciblage retiré immédiatement
  - voile de trois secondes interruptible et mouvement réduit stable
  - verdict reçu conservé après fermeture hôte
  - captures et navigation des pouvoirs à 100/125/150 pour revue locale
affects: [04-06, 04-07]
tech-stack:
  added: []
  patterns: [permissions immédiates, animation depuis valeur affichée]
key-files:
  created: [Unity/Assets/Tests/PlayMode/GameRolePresentationTests.cs]
  modified: [Unity/Assets/Scripts/Multiplayer/GamePresenter.cs, Unity/Assets/Scripts/Multiplayer/LobbyMenu.cs, Unity/Assets/Scripts/Multiplayer/LobbyScenePresenter.cs, Unity/Assets/Scripts/Multiplayer/GameEvidence.cs, tools/unity/game_probe.py]
requirements-completed: [SCENE-02]
requirements-contributed: [SECRET-02, ROLE-03, ROLE-04, ROLE-05]
duration: 19min
completed: 2026-09-26
metrics:
  tasks: 3
  playmode_passed: 21
---

> **Décision prioritaire du 28 septembre 2026 :** obligation Apple Design retirée pour tous les agents. Les mentions de ce skill ci-dessous sont historiques et ne doivent plus être exécutées. Les maquettes validées priment sur les anciens choix de style ; voir `.planning/DECISION-REFERENCE-VISUELLE-2026-09-28.md`.


# Phase 4 Plan 05 : présentation et visibilité

La visibilité change immédiatement avec les permissions du destinataire. Le voile jour/nuit suit désormais une transition de trois secondes depuis son opacité affichée, sans retarder une action ou une révocation. Le résultat déjà reçu reste consultable après fermeture de l’hôte ; une interruption avant verdict n’invente toujours aucun gagnant.

## Référence et adaptations

`docs/REFERENCE-LOUPGAROU.md`, chapitre `04-visibilite-chats-et-interactions.md` §§1–2,4–6 : visibilité, identité et conversation distinctes ; dormeurs sans avatars, Petite Fille sans réveil, mort conservant sa place. Les projections des tours Voyante/Loups/Sorcière montrent les vivants au seul acteur autorisé ; les successions conservent leur contexte jour/nuit. Le voile trois secondes est l’adaptation Unity D-04, pas une reproduction des ticks Minecraft.

Le parcours Sorcière reste celui du créateur : fenêtre Vie/Mort, choix local, premier clic admissible envoyé immédiatement ; Échap avant clic ne consomme rien. Aucun panneau de vote réintroduit. Apple Design est lu et appliqué par root et l’exécutant : mouvements interruptibles, hiérarchie commune, focus, texte agrandi et contrôle du rendu réel.

## Livraison et corrections

| Commit | Contenu |
|---|---|
| `c2f6d6f` | QA opt-in : captures réelles125 %, contraste renforcé et mouvement réduit, validation de présence des images. |
| `4cfe25a` | T1–T3 : voile, réduction de mouvement, résultat hors ligne, garde Joined du ciblage, purge immédiate des personnages sur interruption ; sept tests de présentation et `.meta`. |
| `f156f53` | Navigation clavier réelle125 % : retour/réouverture Voyante, nouveau choix Sorcière, Tab/Maj+Tab/Espace/Échap dans Murmures. |

Deux vrais RED précèdent les corrections : le voile était déjà à0,61 après0,4s ; le menu Discussion remplaçait un verdict reçu par Perte. Une revue complémentaire corrige le retour au mouvement normal après un passage en mouvement réduit, qui aurait repris un ancien fondu. Aucun changement de règle, paquet, asset ou transport.

L’ancienne largeur uniforme560 et hauteur primaire52 du contrat historique sont alignées sur la refonte03-07 déjà livrée : panneau de partie adaptatif jusqu’à720 unités et primaire48 avant échelle, minimum interactif44. Le rendu observé reste lisible ; aucune réduction de police. Ce choix de présentation délégué est identifié dans `04-UI-SPEC` et `04-PRESENTATION-REVIEW`.

## Vérification

- RED voile : `artifacts/tests/20260926T175822Z-488f18a8/results.xml`, 1 assertion métier échouée sur2 tests.
- RED résultat reçu : `20260926T180203Z-cdebf216`, 1 assertion métier échouée sur3 tests. Les erreurs intermédiaires de fixture ne sont pas des RED revendiqués.
- GREEN final présentation : `20260926T180750Z-045305a5`, **7/7**. Cinq rôles, mort, succession jour/nuit, personnages/labels/cible retirés dans le même Pump, interruption sans ancienne action, verdict conservé, fondu retargeté et mouvement réduit réversible.
- Régression caméra : `20260926T180830Z-16136a7e`, **4/4**. Corps personnel, rotation360°, pivot stable et retour depuis visée personnelle.
- Régression menu : `20260926T180840Z-419077aa`, **10/10**. Root lit les XML neufs. Self-test Python et `git diff --check` passent.

## Preuves Player

Build final Mac arm64 source `f156f53` : `artifacts/builds/20260926T181109Z-f66315ac/macos/WerewolfPhase01.app`. Archive SHA-256 `7fe9bed4b3321eb3536caf7d36c5bf527e0e99711be64833ca0edd005218183a`.

| Dossier sous `artifacts/game/` | Parcours final PASS |
|---|---|
| `20260926T181153Z-5b6eb1b6/witch-guest` | Potion invitée, Échap et geste maintenu sans coût, choix/rechoix au clavier puis clic unique ;960×540,23 captures. |
| `20260926T181208Z-4a815d0b/seer-guest` | Consultation et réouverture privées, clavier125 %, chronologie du menu ;18 captures. |
| `20260926T181219Z-2635adf6/murmurs-guest` et suffixe `-960x540` | Lecture seule, aliases, aucun vote privé, fermeture ; clavier150 puis125 %,21/22 captures. |
| `20260926T181300Z-82f53a3f/vote-scene-twelve` | Douze participants TLS, refus du treizième, ciblage/changement/annulation et compteurs, clavier/scroll petite fenêtre ;31 captures. |

Chaque scénario utilise deux Players graphiques et4 ou10 sessions TLS QA. Root inspecte les captures réelles de carte, potions, consultation, Murmures et salon à100/125/150 %, avec petites fenêtres et contraste. Le scroll masque normalement les lignes sorties du viewport ; il ne rend pas les actions inaccessibles. Le ciblage de douze places reste dans la scène. Les images sont expurgées avant écriture ; la confidentialité est aussi vérifiée en mémoire.

## Limites et suite

Revue `04-PRESENTATION-REVIEW` close localement, aucun constat matériel ouvert. SCENE-02 est vérifiée localement ; SECRET-02 attend encore la matrice transverse04-06. La campagne complète se tient en04-07. Décor final, essai humain souris/microphones, Windows exécuté, Internet et avis esthétique restent ouverts. Ces preuves ne sont pas douze humains.

## Self-Check: PASSED

Sources suivies, XML lus, cinq parcours Player du même hash concordants et rendu inspecté. Prochaine étape autorisée :04-06 puis04-07, et ensuite phase05.
