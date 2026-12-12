---
phase: 05
plan: "08"
status: awaiting_graphical_session
completed: false
updated: 2026-09-27
source_commit: 2d3d0fd
---

> **Décision prioritaire du 28 septembre 2026 :** obligation Apple Design retirée pour tous les agents. Les mentions de ce skill ci-dessous sont historiques et ne doivent plus être exécutées. Les maquettes validées priment sur les anciens choix de style ; voir `.planning/DECISION-REFERENCE-VISUELLE-2026-09-28.md`.


# 05-08 — Livraison préparée, derniers essais graphiques ouverts

Ce document est un point de reprise, pas un SUMMARY de plan terminé. Les plans 05-01 à 05-07 restent livrés ; 05-08 et les revues finales restent ouverts. Root a récupéré explicitement les créneaux Git et Unity de `execute_voice08`.

## Référence et comportement préservé

Lecture de `docs/REFERENCE-LOUPGAROU.md`, puis `docs/reference-plugin/04-visibilite-chats-et-interactions.md`, §§1–6, 8 et 10 : conserver la séparation vision/texte/voix, les audiences des chats, la sélection dans la scène et l’absence d’indice sonore d’action secrète. La matrice vocale est l’adaptation Unity D-01 de 05-CONTEXT. La décision Sorcière Vie/Mort → premier clic admissible reste inchangée. Vérifications : suites de permissions, réseau, rôles et scénarios Players ci-dessous.

Apple Design lu personnellement par root et les intervenants UI ; contrôles réels 100/150 % et 960×540 déjà inspectés, inventoriés dans 05-UI-REVIEW. Les deux dernières captures des canaux morts/résultat en petite fenêtre restent à produire. Aucune approbation esthétique présumée.

## Preuves acquises

- EditMode : **131/131**, zéro échec ou test ignoré, `artifacts/tests/20260926T233327Z-5a7c7168/results.xml`.
- PlayMode : **141/141**, zéro échec ou test ignoré, `artifacts/tests/20260926T233338Z-a7b17758/results.xml`.
- Revue de production : trois constats corrigés et clos sur 4c5de91, voir 05-REVIEW (rejeu de lancement, canal UI périmé, preuves audio insuffisantes).
- Campagne `artifacts/game/20260926T234241Z-885963ae` : **13 exécutions PASS**, dont Murmures aux deux tailles, sur le paquet 234157Z-2d0a1cc7. Puis échec de cadrage QA `five-roles-six`, après acceptation de la composition. Cette campagne `all` n’est pas complète.
- Vocal durci avec vrais callbacks et contrôle des destinataires : `233044Z-ce3baaf4/voice-ui`, `233137Z-1340b980/voice-twelve`, `233232Z-0ddfe953/voice-ui` (petite fenêtre). Sources et limites dans 05-REVIEW/05-UI-REVIEW.
- Clavier synthétique Tab/Maj+Tab/flèches/Échap et reset/revanche : `artifacts/game/20260926T233855Z-d1d41f13/voice-ui`, deux Players, zéro trame interdite. Le scénario antérieur 233044Z fournit l’arrêt sur perte d’hôte avec capture active ; dans le scénario ultérieur le micro est volontairement coupé avant le résultat.
- Les premiers rapports vocaux 231942Z/232002Z/232027Z ne prouvaient pas toutes les assertions de confidentialité : leur statut PASS historique ne remplace pas les preuves durcies.

Les 272 tests ne sont pas prétendus rejoués sur le dernier delta QA. Aucun changement de mécanique ou de présentation du produit n’a suivi les correctifs de production relus ; le delta 2d3d0fd modifie uniquement le pilote de preuves graphiques.

## Correctif QA et paquets candidats

`FrameFiveComposition` centre la cible après l’ajout du bloc audio dans le salon, conserve les assertions de visibilité et expose un sous-état de diagnostic sans données privées. Seul le fond d’une rangée admet 14 px sous la scrollbar ; textes et boutons gardent une tolérance de 1 px. La compilation passe sur les deux cibles. Son effet graphique reste à vérifier.

Paquets candidats : `artifacts/builds/20260927T034018Z-93c23df3/`.

| Élément | Empreinte SHA-256 |
|---|---|
| Source commune Mac/Windows | `2151629b4a865eb77f88712c36e03129d55c7399a4cc1b957a504dd0caf228fb` |
| Archive Mac arm64 | `34266deec9e75791714001ad8b0d0dbef60ce437845c9eea750bf81210f1323c` |
| Archive Windows x64 | `cb8253697e14d86b4f12532faf55f198a627e8991ac201de9c3340074b7708ae` |

`build.py --verify-artifacts` passe : intégrité, même source, déclaration micro, pont Mac/signature et absence du pont Mac dans Windows. `game_probe.py --self-test`, `build.py --self-test` et `git diff --check` passent. La compilation batch sans interface ne vaut pas lancement graphique du jeu.

## Blocage observé

Les tentatives `artifacts/game/20260927T025042Z-50276351` et `20260927T032133Z-ca600e05` ne produisent aucun rapport Player. La seconde est le replay direct de root sur le build 025003Z : `TimeoutError: Host Player invitation deadline`. Aucun succès, capture ni action de jeu n’en est déduit.

L’outil CUA indique une session Mac verrouillée et demande son déverrouillage manuel. Question envoyée au créateur ; aucune réponse au moment de ce point de reprise. Ne pas contourner le verrou, solliciter un mot de passe, activer le microphone, remplacer une preuve graphique par `-nographics` ou répéter les mêmes lancements avant un changement d’environnement. Les logs temporaires susceptibles de contenir l’invitation restent supprimés par le runner. Aucun Player QA de root ne reste actif.

## Reprise exacte après déverrouillage

1. Vérifier la disponibilité de la session graphique ; ouvrir normalement le nouveau `.app` si nécessaire, sans modifier Gatekeeper ni les permissions micro.
2. Exécuter `python3 tools/unity/game_probe.py --build-dir artifacts/builds/20260927T034018Z-93c23df3/macos --scenario five-roles-six`. Inspecter composition 100/150 %, textes et steppers. Corriger seulement si le nouvel échec l’exige.
3. Exécuter `five-roles-twelve`, `voice-six`, `voice-twelve`, `voice-ui`, puis les trois variantes vocales avec `--presentation-audit` à 1280×720 et à `--width 960 --height 540`. Chaque scénario distinct n’est lancé qu’une fois si PASS. Les 13 exécutions antérieures restent associées à leur paquet ; ne pas les présenter comme rejouées sur le candidat.
4. Ouvrir notamment `voice-channel-dead-150.png` et `voice-channel-result-150.png` à 960×540 ; clore la revue UI seulement après inspection. Faire relire le delta QA final.
5. Finaliser 05-DELIVERY-REVIEW, 05-VERIFICATION et 05-08-SUMMARY avec les preuves réelles, mettre à jour la notice, les exigences et les suivis globaux. Conserver les recettes humaines pending et le statut de phase `human_needed` tant qu’elles restent ouvertes.
6. Livrer la tranche 2–5 ; ne pas lancer phase 6, Steam ni 01-04…06.

Les sources artistiques et changements préexistants du créateur restent intacts. Les essais avec micros humains, Windows exécuté, Internet et avis esthétique sont distincts des vérifications locales.
