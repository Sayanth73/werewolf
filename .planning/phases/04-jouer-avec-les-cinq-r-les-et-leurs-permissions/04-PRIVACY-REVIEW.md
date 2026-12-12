---
phase: 04
plan: "06"
status: verified_locally
reviewed_at: 2026-09-26
---

> **Décision prioritaire du 28 septembre 2026 :** obligation Apple Design retirée pour tous les agents. Les mentions de ce skill ci-dessous sont historiques et ne doivent plus être exécutées. Les maquettes validées priment sur les anciens choix de style ; voir `.planning/DECISION-REFERENCE-VISUELLE-2026-09-28.md`.


# Confidentialité des cinq rôles — revue transverse

Référence : `docs/REFERENCE-LOUPGAROU.md` ; chapitre04 §§1–6 (vue, communication et secrets par destinataire, sélection et mort), chapitre02 fiches Voyante/Sorcière/Petite Fille, chapitre01 succession et victoire. `04-PERMISSION-MATRIX` et CONTEXT D-02/D-03/D-04/D-06 identifient les adaptations Unity. Les permissions sont vérifiées avant encodage et lors des transmissions différées ; cacher un panneau ne suffit pas.

## Contrôle indépendant de root

| ID | Observation | Vérification attendue |
|---|---|---|
| C01 | `ApplyMemberCommand` envoyait l’ACK `GameResult` sans prédicat de lifecycle ; la réception appliquait tout ACK de la génération même après reset de partie. | Reproduit : XML `182435Z-fbc039b7`, ancien ACK effectivement reçu après reset. Corrigé au writer par lifecycle et au client par CommandId réellement envoyé dans le contexte local courant ; cache256 purgé au reset. GREEN final `182910Z-9432adaf`, y compris ancien ACK injecté après le nouveau GameId. Aucun filtre TurnId ne supprime le succès fermant légitimement son propre tour. |

Les nouvelles matrices complètent les preuves déjà présentes, sans les remplacer : `GameSeerNetworkTests` (résultat privé et regard retenu), `GameWitchNetworkTests` (deux potions concurrentes et aube), `GameMurmurRevocationNetworkTests` (mort, succession, reset et12 TLS), `GameChatNetworkTests` (activité cachée, buffers et canaux), `GameRolePresentationTests` (purge de scène et résultat hors ligne). Leurs passages sont précisément reliés au SUMMARY final ; aucun résultat nouveau n’est supposé avant lecture des XML.

Deux sous-tâches du même plan ont des fichiers distincts : matrice EditMode/codec/règles et matrice TLS/session. Un seul Editor et un seul propriétaire de l’index à la fois. Aucun travail de phase04-07 ou05 lancé avant clôture de04-06.


## Résultats finaux lus par root

- EditMode `20260926T182338Z-5449baf6` : **3/3**. Six destinataires réels (1 Villageois, 2 Loups, Voyante, Sorcière, Petite Fille), projections puis octets encodés, mort publique, résultat, retour salon et nouvelle partie ; succession issue d’une vraie élection interrompant la Voyante ; décodages invalides refusés.
- TLS `20260926T182910Z-9432adaf` : **2/2**. Sept connexions permettent de conserver les six audiences dont un mort et deux loups vivants pour le vote privé. Ce choix de fixture n’est pas une nouvelle règle. Les octets et séquences d’envoi restent inchangés chez les tiers exclus ; informations personnelles comparées uniquement en mémoire.
- Régressions après correction : Voyante `182733Z-11093210` **3/3**, Sorcière `182748Z-dee10271` **2/2**, chat `182807Z-5b02fd64` **10/10**, dont liaison réutilisée entre trois salons, secrets sans trame tierce et anciens messages retenus après reset.
- **20 tests ciblés réussis**. Le XML RED métier de C01 contient l’assertion « A queued old-game ACK must be discarded before allocating TLS bytes ». Les corrections de compilation/fixture intermédiaires ne sont pas présentées comme des RED métier.

`GameMurmurRevocationNetworkTests` (mort à l’aube, succession, résultats/reset et 12 TLS), `GameWitchEdgeTests` (délais et reprise), `GameEndTests` et `GameRolePresentationTests` restent les preuves des plans précédents, non de nouvelles exécutions dans04-06. Certaines branches isolées WitchEdge sont des fixtures internes ; la nouvelle succession Voyante suit une vraie élection. La campagne complète finale les réunira en04-07.

C01 est corrigé dans `e25f79e`, matrice EditMode dans `53b4af2`. Diff relu et `git diff --check` propre ; aucun constat matériel ouvert. Le correctif conserve le succès reçu après fermeture normale du tour de pouvoir. Aucun changement d’interface dans ce plan : choix Vie/Mort puis clic direct et présentation Apple Design de04-05 conservés. Aucun nouvel effet sonore ou visuel public ne découle d’une commande privée.

Les tests locaux ne prouvent ni Internet, ni Windows exécuté, ni six/douze humains. Le build final intégrant cette correction sera produit en04-07 ; le paquet04-05 ne la contient pas.
