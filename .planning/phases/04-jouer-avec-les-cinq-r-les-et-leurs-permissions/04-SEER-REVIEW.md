---
phase: 04-jouer-avec-les-cinq-r-les-et-leurs-permissions
plan: "02"
status: verified_locally
reviewed: 2026-09-26
---

> **Décision prioritaire du 28 septembre 2026 :** obligation Apple Design retirée pour tous les agents. Les mentions de ce skill ci-dessous sont historiques et ne doivent plus être exécutées. Les maquettes validées priment sur les anciens choix de style ; voir `.planning/DECISION-REFERENCE-VISUELLE-2026-09-28.md`.


# Revue de la Voyante

**Moteur, interface et complément réseau T3 vérifiés localement.** Aucun constat matériel ouvert dans le périmètre 04-02. Aucun essai automatisé ne vaut approbation esthétique, essai physique ou validation Internet/Windows.

Références lues : `docs/REFERENCE-LOUPGAROU.md`, chapitre 02 § Voyante, chapitre 01 §§ 2/4, chapitre 04 §§ 1/4/5 ; `04-CONTEXT`, `04-PERMISSION-MATRIX`, `04-UI-SPEC` et `apple-design`. Comportements conservés : 15 s maximum, autre vivant, résultat du rôle porté réservé à la Voyante, succès clôturant immédiatement le tour, aucun résultat automatique. Les adaptations de conservation du dernier résultat et de reprise après succession restent explicitement celles de Unity.

## Constats et corrections

| Point | Correction vérifiée | Preuve / limite |
|---|---|---|
| S-01 — Cache et échéance | La projection dépend de l’état autoritaire ; Apply refuse `Now >= Deadline`, Tick ferme le tour et révoque les droits. | Revue indépendante de `32ff7da`, test de frontière avant et après Tick dans les 9/9 unitaires. |
| S-02 — Geste réutilisé lors de l’ouverture du résultat | Toute ouverture automatique d’un nouveau résultat retire immédiatement l’interaction et les raycasts du CanvasGroup pour cette frame ; le routeur manuel applique le même garde. L’interaction revient à la frame suivante sans verrouiller l’animation. Cela couvre aussi l’ouverture depuis un menu pendant l’attente invitée. | Code relu ; Player naturel Espace hôte et Entrée invité, résultat stable, Échap puis réouverture clavier sans nouvelle commande. Les autres permutations d’entrée et la collision exacte avec ouverture de Chat ne sont pas prétendues exécutées. |
| S-03 — Symétrie du codec | WriteView et ReadView refusent cible de résultat hors roster et CanConsult avec résultat de la nuit courante. | Revue `32ff7da` et tests malformés des deux sens dans les 9/9. Aucune fuite actuelle n’était démontrée par l’asymétrie initiale. |
| S-04 — Chronologie recouverte dans Discussion | Même réserve de hauteur pour le chrono, le bloc Discussion et son viewport. | Captures Player inspectées à 1280×720 et 960×540/150 %, sans chevauchement. L’assertion de présence du Text n’est pas présentée comme preuve d’absence d’occlusion. |
| S-05 — Refus trop générique | Les refus Voyante distinguent tour clos et cible indisponible ; refus local sans cause autoritaire neutre, votes inchangés. | Relecture du mapping CommandResult.Error ; aucun résultat optimiste ni droit ajouté. |

Les revues indépendantes du moteur et de l’interface n’ont pas démontré d’autre défaut sur le code examiné. Cette conclusion porte sur leur périmètre ; elle ne garantit pas toutes les situations de jeu.

## Tests d’autorité et parcours local

- RED initial `20260926T151142Z-b1149004` : consultation attendue non disponible, assertion métier exécutée ; premier GREEN `151341Z-6cf40fac`.
- EditMode final ciblé `20260926T154122Z-25d930d0` : **9/9 réussis**, XML contrôlé par root. Cibles interdites, échéance exacte, résultat après mort, succession avant choix et après succès, rôle disparu, reprise expirée, doublon stable, nouvelle intention refusée, même cible à la nuit suivante, reset/rematch et codec malformé. Les fixtures internes ne sont ni une admission de production ni une preuve TLS.
- PlayMode `20260926T154412Z-baa76050` : **1/1 réussi** pour admission de production, visée et routeur. Le runner Editor avance explicitement InputSystem et LobbyMenu.Update : il s’agit d’une caractérisation, pas d’une preuve de frames naturelles du Player.

## Player et rendu réel

Build Mac : `artifacts/builds/20260926T154429Z-e328e51d/macos/WerewolfPhase01.app`.
Archive SHA-256 : `a68b6a3756bc894465c0fdee92695af1bc7f1b4401db95a11179b528d4bdca95`.

| Probe | Parcours | Résultat |
|---|---|---|
| `artifacts/game/20260926T154505Z-416cef0f/seer-host` | Hôte Voyante, Espace, deux Players et quatre sessions TLS QA | PASS, PIDs 61742 / 61748 |
| `artifacts/game/20260926T154520Z-1a1c0f02/seer-guest` | Invité Voyante, Entrée, deux Players et quatre sessions TLS QA | PASS, PIDs 61770 / 61773 |
| `artifacts/game/20260926T154713Z-3966c38f/seer-guest` | Même parcours invité à 960×540, texte 100/150 % | PASS, même archive |

Le probe injecte InputSystem et laisse les frames normales traiter les gestes. Avant capture, il compare en mémoire le texte exact du résultat à la cible et au rôle de la projection. Il vérifie le panneau visible, la fermeture puis la réouverture sans nouvelle commande, la conservation du résultat lors du passage aux Loups et son absence dans la vue du dormeur. Ces assertions ne sont pas un audit de tous les octets privés.

Root et relecteur UI ont inspecté `seer-result-100.png`, `seer-result-150.png` et `seer-discussion-150.png` des parcours appropriés : hiérarchie claire, navigation intacte, phase/chrono séparés, résultat lisible, données privées masquées avant écriture. `SetEvidenceRedaction` protège aussi les reconstructions de présentation. L’exécuteur confirme que le build inclut le garde universel d’ouverture et la comparaison exacte ; aucun runtime n’a changé entre ces probes.

## Complément T3 vérifié

`artifacts/tests/20260926T155506Z-ea56443d/results.xml` : **3/3 réussis**, XML et code relus par root, source `ecfc2ec`. Le parcours d’admission/visée initial reste vert. Deux compléments bornés ferment T3 :

- Une vraie connexion invitée retient son writer TLS, programme un regard de Voyante, reçoit la révocation du tour puis libère le writer. Aucun GazeIntent périmé ne parvient à l’hôte ; un Ping traverse ensuite ce même writer, prouvant qu’il ne reste pas bloqué.
- Une fixture interne compare deux résultats privés alternatifs au même calendrier public. La vue et les octets sérialisés du tiers restent identiques, y compris sa séquence ; la vue du propriétaire change. Les assertions comparent les tableaux en mémoire sans écrire les données secrètes. Cette fixture n’est pas présentée comme deux parties de production.

La matrice complète des six audiences et des révocations/reset reste le livrable 04-06. Ces deux tests ajoutés après la compilation du Player n’altèrent pas le runtime ; le build et ses preuves visuelles restent ceux indiqués ci-dessus. Le parcours de Sorcière qui suit applique la décision créateur `DECISION-SORCIERE-ACTION-DIRECTE.md`, sans confirmation supplémentaire.
