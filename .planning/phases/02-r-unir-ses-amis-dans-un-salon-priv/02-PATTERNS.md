> **Mise à jour prioritaire du 28 septembre 2026 :** ce document ne prescrit plus aucun skill de design. Les maquettes validées remplacent les anciens choix esthétiques de l’agent. Les références à des paragraphes de l’ancien skill sont caduques ; voir `.planning/DECISION-REFERENCE-VISUELLE-2026-09-28.md`.

# Intégration phase2

| Nouveau besoin | Analogue / contrainte |
|---|---|
| Tests | Unity/Assets/Tests/EditMode/SeatLayoutTests.cs et PlayMode/SeatRingTests.cs ; outils tools/unity/run_tests.py |
| UI | PreviewControls construit UGUI avec InputSystemUIInputModule ; référence visuelle validée impose la nouvelle qualité sans ajouter framework web |
| Avatar distant | Camera/ExternalGaze : ajouter source angles distante, garder os Neck/Head et base stable |
| Siège local | Seating/SeatRing : actuellement0, adapter association ID→index et corps local |
| Build | Editor/Phase01Build : conserver chemin et outils existants, ajouter noms/nouveau setup seulement si nécessaire |
| Bootstrap | Scène Campfire sérialisée ; composant runtime réseau/UI explicite, pas de dépendance aux objets supprimés |

Nommer le code nouveau Werewolf.Multiplayer ; pas de changement de namespaces Phase01 sans besoin. Aucun autre agent ne lance Unity en concurrence avec l’exécutant du plan courant.
