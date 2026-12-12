---
status: partial
phase: 03-terminer-une-premi-re-partie-villageois-et-loups-garous
source: [03-VERIFICATION.md, 03-CONTEXT.md, 03-UI-SPEC.md, 03-07-PLAN.md, 03-VOTE-SCENE-PATTERNS.md]
created: 2026-09-26
---

> **Mise à jour prioritaire du 28 septembre 2026 :** ce document ne prescrit plus aucun skill de design. Les maquettes validées remplacent les anciens choix esthétiques de l’agent. Les références à des paragraphes de l’ancien skill sont caduques ; voir `.planning/DECISION-REFERENCE-VISUELLE-2026-09-28.md`.


# Recette humaine restante — première partie

Essais persistés après vérification technique 03, statut human_needed. Aucun résultat humain ni avis esthétique n’est présumé. Les preuves automatisées sont reliées au SUMMARY et à la vérification de phase ; elles ne remplissent pas les essais ci-dessous. L’attente de ces essais n’interrompt pas les phases 4–5 autorisées.

Le parcours de vote a changé avec03-07 : après sa livraison, utiliser le paquet Mac et les empreintes de `docs/DEMO-VOTE-SCENE.md`. Les paquets de `docs/DEMO-PARTIE.md` issus de03-06 sont historiques et ne valident pas la visée/clic actuelle. Pour un essai mixte, prendre les prochains paquets Mac/Windows issus du même état du code, documentés au terme de04-07, en conservant ici une composition Villageois/Loups. Réutiliser les constats de `02-HUMAN-UAT.md` pour connexion distante, invitation et installation ; ne pas refaire une recette déjà satisfaite sans changement pertinent. Les parcours complets en groupe pourront être consolidés en phase 6, qui n’est pas lancée par ce document.

## Essais

### 1. Partie à six sur Mac et Windows

Attendu : six personnes consultent chacune leur carte, suivent nuit, aube, élection et vote, échangent par texte puis atteignent un verdict commun. Les délais sont ceux du jeu normal. Les morts du camp vainqueur figurent parmi les gagnants. L’hôte retourne au salon, puis une nouvelle partie distribue de nouvelles cartes sans historique secret résiduel.

Résultat : [pending]

### 2. Lisibilité à douze

Attendu : douze personnes retrouvent leurs sièges, visent les avatars et distinguent les noms et compteurs au-dessus des bonnes têtes. Un clic choisit, un clic sur une autre personne déplace la voix, un nouveau clic sur la même annule. Les compteurs conservent voix/participants/pourcentage et le repère de son propre choix. Les listes de présence et de résultats restent accessibles au clavier et par défilement ; elles ne remplacent pas le ciblage des personnages. Les interfaces restent lisibles à 100 % et 150 %, y compris résultat, gagnants et survivants. Le texte agrandi ne coupe ni bouton ni consigne.

Résultat : [pending]

### 3. Droits vécus par les joueurs

Attendu : un Villageois endormi ne voit pas les actions privées ; les loups vivants utilisent leur canal pendant leur tour ; un mort lit le Commun sans y écrire pendant la partie et utilise Morts. Les changements de tour et la mort retirent les contrôles interdits. Le résultat rend le Commun accessible aux connectés. Ces observations visuelles complètent les tests d’octets, sans les remplacer.

Résultat : [pending]

### 4. Départ et interruption compréhensibles

Attendu : la confirmation de départ explique son effet. Une succession du Capitaine affiche la bonne attente et permet au seul ancien Capitaine connecté de choisir. De jour, il vise un vivant dans la scène ; de nuit, le sélecteur privé exceptionnel reste utilisable sans réveiller les avatars. La perte d’hôte avant verdict annonce une interruption et permet la sortie ; après réception du verdict, celui-ci reste consultable avec l’envoi désactivé.

Résultat : [pending]

### 5. Utilisation et appréciation de l’interface

Attendu : clavier, souris ou pavé tactile permettent d’ouvrir/fermer la carte, voter, changer de canal, saisir, envoyer et revenir sans déplacer la caméra pendant une saisie. Dans la scène, Tab/Maj+Tab permet de parcourir les cibles admissibles visibles, les flèches orientent et Entrée/Espace valide. Menu ouvert, saisie, perte/reprise du focus ou clic de recapture ne produisent aucune voix. Le focus reste visible après un changement d’état ; contraste renforcé et mouvement réduit restent utilisables, y compris dans une petite fenêtre à150% de texte. Recueillir séparément l’avis du créateur sur la hiérarchie et l’ambiance visuelle, conformément au la référence visuelle validée adapté à Unity.

Résultat : [pending]

## Bilan

- Total : 5
- Réussis : 0
- En attente : 5
- Défauts observés pendant ces essais : aucun essai réalisé

Ces essais ne concernent pas encore le microphone, les trois pouvoirs de phase 4, la finition artistique différée ni une publication Steam.

Référence de ces parcours : `docs/REFERENCE-LOUPGAROU.md`, chapitre01§4 et chapitre04§§1–6. Le ciblage géométrique Unity, les gardes de visibilité et les raccourcis sont les adaptations explicites de03-VOTE-SCENE-PATTERNS ; ils conservent les droits et les effets du vote documenté. Les attentes restent toutes pending.
