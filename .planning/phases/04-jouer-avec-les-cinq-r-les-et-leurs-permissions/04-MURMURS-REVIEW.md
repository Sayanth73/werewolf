---
phase: 04-jouer-avec-les-cinq-r-les-et-leurs-permissions
plan: "04"
status: verified_locally
reviewed: 2026-09-26
---

> **Décision prioritaire du 28 septembre 2026 :** obligation Apple Design retirée pour tous les agents. Les mentions de ce skill ci-dessous sont historiques et ne doivent plus être exécutées. Les maquettes validées priment sur les anciens choix de style ; voir `.planning/DECISION-REFERENCE-VISUELLE-2026-09-28.md`.


# Revue de la Petite Fille

Références : `docs/REFERENCE-LOUPGAROU.md`, chapitre 02 § Petite Fille ; chapitre 04 §§ 2, 3 (Petite Fille) et 4 ; `04-CONTEXT` D-03 à D-06, `04-PERMISSION-MATRIX`, `04-UI-SPEC` et plan 04-04. Skill lu par chaque intervenant UI : `/Users/sayanth/.agents/skills/apple-design/SKILL.md`.

## Contrat de revue

| Périmètre | Comportement conservé ou adaptation déclarée | Vérification |
|---|---|---|
| Écoute | Petite Fille vivante et connectée, pendant le seul tour collectif des loups ; aucun tour individuel, écriture, réveil visuel, bulletin, cible ou compteur de vote. | Admission réelle, texte de loup via TLS, projection et rendu du destinataire. |
| Anonymat | Texte sous pseudonyme ; DTO dédié sans identité d’auteur ni identifiant du message source. Les loups gardent leur vue nominative. | Inspection du format et des octets en mémoire, compteurs propres à la vue autorisée. |
| Adaptation Unity | Aliases secrets stables par partie, indépendants des sièges et de l’arrivée ; borne de 11 pour couvrir 12 joueurs. Corrige les limites du tableau source de 9 noms. | Permutation déterministe en test, unicité, stabilité et remise à zéro. |
| Révocation | Fermeture à fin de tour, succession, mort, résultat et remise à zéro. Purge des murmures déjà reçus, choix de discrétion du plan. Corrige l’abonnement résiduel identifié dans la référence. | Writer réellement retenu, droits recalculés avant écriture, page périmée rejetée, onglet et contenu retirés. |
| Apple Design | Onglet personnel « Murmures », statut « Murmures · Lecture seule », état vide explicite et texte lisible ; aucun composeur. Carte personnelle pédagogique, clavier et retour cohérents, transitions héritées interruptibles. | Rendus réels à 100 % et 150 %, dont petite fenêtre, et parcours clavier. |

Le texte libre peut volontairement nommer quelqu’un : il n’est pas réécrit pour masquer une révélation sociale. Aucun nouvel asset, package ou service n’est ajouté. Les essais locaux ne valent ni essai humain/Internet/Windows ni approbation esthétique.

## Preuves

- RED métier : `artifacts/tests/20260926T172709Z-af95caca/results.xml`, un test exécuté, assertion attendue sur le droit de lecture absent. Compilation réussie ; ce résultat ne prouve pas encore la réception réseau.
- Preuves finales : autorité/codec 9/9 (`173935Z-615f2340`), composition 10/10 (`174000Z-8f29cfe2`), parcours TLS 1/1 (`174123Z-866b0029`), courses de révocation et 12 TLS 4/4 (`174656Z-3c69f233`), régression chat 10/10 (`174205Z-7fc1d455`). XML neufs lus par root. Voir 04-04-SUMMARY pour les périmètres exacts.
- Premier parcours graphique réussi : build Mac `artifacts/builds/20260926T173553Z-297aea5f/macos`, archive SHA-256 `90706b90da7425409b21e46316439cea4cadcb56fb2aa7ac3bc1bb65a1cfc499`. Source de travail non encore commitée ; ce paquet précède la dernière amélioration du message de fermeture.
- `artifacts/game/20260926T173633Z-1cf55c62/murmurs-guest` et `murmurs-guest-960x540` : deux Players Mac et quatre sessions TLS QA, PASS. Root a inspecté les captures des messages à 100 % et 150 %, du mode vide à 150 %, de la petite fenêtre à 150 % et du retour au Commun. Onglets lisibles, auteurs pseudonymes, aucun composeur ni avatar des autres joueurs, pas de chevauchement. Le clavier Tab/Maj+Tab/Espace/Échap passe dans les Players. Les données reçues ne comprennent ni bulletins, ni cible des loups.

## Constats pendant l’implémentation

- M-01 : le premier prédicat du writer lisait les listes métier mutables depuis le thread réseau. Il est remplacé par un accès publié sur le thread principal, comparé aux versions et au contexte au moment d’écrire. Corrigé et éprouvé par les deux classes de tests TLS ; aucune lecture de collection mutable dans le prédicat réseau.
- M-02 : les pages anonymes doivent respecter la borne globale de 100 et l’ordre strict entre pages, pas seulement les six entrées de chaque page. Gardes client relues ; bornes du codec vérifiées par les neuf tests métier et pagination réelle éprouvée avec onze auteurs TLS.
- M-03 : recevoir un GameView de nouvelle époque doit purger aussi Murmures avant les événements UI, sans attendre le ChatAccess suivant. La purge précède les notifications dans le chemin partagé de réception relu ; anciennes pages rejetées dans les tests TLS après changement de phase et reset.
- M-04 : l’explication de fermeture disparaissait au ChatAccess suivant. `GameChatPanel` conserve maintenant le canal retiré jusqu’à un choix explicite ou au retour du droit ; `LobbyMenu` rafraîchit aussi son statut en lecture seule. L’assertion Player exige ce message après le tour. Les Players finaux vérifient et capturent ce message à 100/150 %, également en petite fenêtre.


## Clôture locale

Build final : `artifacts/builds/20260926T175030Z-8cfaa62a/macos`, source `f5df1d6`, SHA-256 `536d70131149fa597b8e7bd6cba7d8a2759cdf2ba03df4809d71a2f6c5b996a6`. Les deux parcours `artifacts/game/20260926T175126Z-dff5ae60/murmurs-guest` et `murmurs-guest-960x540` passent. Root a inspecté les messages à 100/150 %, l’état vide et la fermeture à 150 % en petite fenêtre ; statut et texte restent lisibles sans chevauchement ni saisie.

Le probe intermédiaire `174858Z-f7d52a42` passe en grande fenêtre mais vérifiait trop tôt la petite fenêtre, après purge GameView et avant ChatAccess Commun. `f5df1d6` attend ce nouvel accès avant son assertion UI ; les deux résolutions passent ensuite. Cette correction concerne uniquement le pilote QA.

M01–M04 sont corrigés. Aucun constat matériel ouvert. La mort connectée de la Petite Fille est testée à l’aube ; la déconnexion pendant Wolves est celle du Capitaine déclenchant une succession. Aucun essai humain, Internet, Windows ni avis esthétique n’est présumé.
