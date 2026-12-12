---
phase: 04-jouer-avec-les-cinq-r-les-et-leurs-permissions
plan: "06"
subsystem: privacy, network
requires:
  - phase: 04-05
    provides: cinq rôles, permissions et présentation contrôlée
provides:
  - matrice six audiences sur projections et octets
  - purge des réponses de commandes retenues après reset
  - couverture TLS composée des cinq rôles
requirements-completed: [SECRET-02]
affects: [04-07, 05]
tech-stack:
  added: []
key-files:
  created: [Unity/Assets/Tests/EditMode/GameFiveRolePrivacyTests.cs, Unity/Assets/Tests/PlayMode/GameFiveRolePrivacyNetworkTests.cs]
  modified: [Unity/Assets/Scripts/Multiplayer/LobbySession.cs]
duration: 13min
completed: 2026-09-26
metrics:
  tasks: 3
  editmode_passed: 3
  playmode_passed: 17
---

> **Décision prioritaire du 28 septembre 2026 :** obligation Apple Design retirée pour tous les agents. Les mentions de ce skill ci-dessous sont historiques et ne doivent plus être exécutées. Les maquettes validées priment sur les anciens choix de style ; voir `.planning/DECISION-REFERENCE-VISUELLE-2026-09-28.md`.


# Phase 4 Plan 06 : confidentialité transverse

Les cinq rôles conservent leurs informations propres dans les projections et sur les connexions TLS. Une réponse ancienne retenue au réseau ne peut plus réapparaître après retour au salon ou nouvelle partie. Les succès normaux de la Voyante et de la Sorcière continuent d’arriver même lorsqu’ils ferment leur tour.

## Référence et comportements conservés

`docs/REFERENCE-LOUPGAROU.md`, `docs/reference-plugin/04-visibilite-chats-et-interactions.md` §§1–6 : visibilité, identité et communication distinctes ; permissions par destinataire ; vote privé réservé aux loups, Petite Fille sans avatars ni bulletins ; morts et déconnexions révoquant l’action. Chapitre02, fiches Voyante, Sorcière et Petite Fille, puis chapitre01 succession et victoire. La matrice et les adaptations sont précisées dans04-PERMISSION-MATRIX et04-CONTEXT D-02 à D-06.

## Changements

- `53b4af2` : trois tests EditMode composent les six audiences, les pouvoirs, la mort, la succession issue d’une vraie élection et le reset ; vérification des DTO et des octets, refus d’enums/flags/comptes/suffixes invalides.
- `e25f79e` : deux parcours TLS et correction de `LobbySession`. Le writer capture le cycle de partie avant envoi de l’ACK ; le client accepte seulement une réponse à un CommandId réellement envoyé dans son cycle et GameId locaux actuels. Cache borné à256, purgé au reset et à la fermeture. Aucun changement de protocole10 ni filtre TurnId qui bloquerait le succès fermant son propre tour.

Le test réseau utilise sept participants pour avoir en même temps les six audiences et deux loups vivants après la mort d’un Villageois. Il n’affirme pas avoir testé exactement six ou douze connexions dans ce plan. Horloge et aléatoire injectés uniquement côté hôte de test ; commandes normales pour les actions, aucune mutation des rôles/vivants pour prétendre parcourir une partie.

## Vérification et revue

| Suite | Run sous artifacts/tests | Résultat |
|---|---|---|
| Matrice EditMode | `20260926T182338Z-5449baf6` | 3/3 |
| TLS RED métier | `20260926T182435Z-fbc039b7` | 1/2 ; ACK ancien envoyé après reset |
| TLS final | `20260926T182910Z-9432adaf` | 2/2 |
| Voyante TLS | `20260926T182733Z-11093210` | 3/3 |
| Sorcière TLS | `20260926T182748Z-dee10271` | 2/2 |
| Chat TLS | `20260926T182807Z-5b02fd64` | 10/10 |

Root lit les XML : **20 tests ciblés verts** après correction. Payloads et secrets inspectés uniquement en mémoire. La matrice vérifie aussi l’absence de nouvelle séquence/trame chez les tiers lors du vote privé. Revue détaillée dans04-PRIVACY-REVIEW : C01 reproduit puis corrigé, aucun constat matériel ouvert. Les tests Murmures/révocation, délais/potions, résultat et présentation des plans antérieurs restent cités comme preuves antérieures ; la campagne complète sera exécutée en04-07.

Aucun changement d’interface dans ce plan ; présentation Apple Design et Sorcière choix Vie/Mort puis premier clic sans confirmation conservées. Les captures04-05 restent les preuves du rendu. SECRET-02 est vérifiée localement pour les actions actuelles ; l’ajout vocal05 devra préserver cette frontière.

## Limites et suite

Le paquet04-05 ne contient pas encore le correctif réseau04-06. Construire les paquets finaux et éprouver les parties complètes en04-07, puis poursuivre le vocal05 autorisé. Internet, Windows exécuté, microphones et avis esthétique/humain restent ouverts.

## Self-Check: PASSED

Sources et métadonnées suivies, XML neufs lus et correctif relu. Leases Unity et index Git restitués à root.
