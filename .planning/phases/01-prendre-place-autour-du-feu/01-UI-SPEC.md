---
phase: 1
slug: prendre-place-autour-du-feu
status: approved
shadcn_initialized: false
preset: not-applicable-unity-3d
created: 2026-09-25
---

# Phase 1 — Contrat visuel et d’interaction

> Source de vérité visuelle pour la première scène Unity 3D. Ce document précise les décisions D-01 à D-17 de `01-CONTEXT.md` et les exigences PLAT-01, PLAT-02, SCENE-01, SCENE-03, ART-01 et ART-02. Les valeurs marquées **proposition de réglage** sont à éprouver dans la scène ; elles ne sont pas de nouvelles préférences validées par le créateur.

## Design System

| Propriété | Contrat |
|---|---|
| Support | Jeu Unity 3D autonome sur Windows et macOS ; moteur, version et pipeline exacts arrêtés à la planification. |
| Outil UI, preset, bibliothèque de composants, registre | Aucun ; shadcn, React, CSS et registres web sans objet. Aucun bloc tiers prévu. |
| Langue | Français pour tout texte visible par le joueur. |
| Référence artistique approuvée | `docs/art/concepts/01-personnage-et-feu-v1.png` : silhouette expressive, personnage assis crédible, matières chaleureuses, feu central. Le rendu final 3D n’a pas à copier chaque détail de la planche. |
| Référence d’ambiance seulement | `docs/art/concepts/03-village-et-place-v1.png` : place intime et profondeur des ruelles ; ce visuel ne fixe ni le plan exact ni le nombre de bancs. |
| Base du personnage | `art/blender/personnage-rig-v02/` : conserver la silhouette, le visage, la coiffure et le costume du personnage fourni et articulé. La vue `regard-centre.png` montre son état actuel, debout ; elle ne valide ni pose assise ni export Unity. |

La scène elle-même est l’interface principale. À l’ouverture, entrer directement dans l’observation depuis la place assise, sans écran d’accueil, salon, sélection de rôle ou tutoriel obligatoire. Si un menu de pause est nécessaire, il ne contient que « Reprendre » et « Quitter ». Les commandes locales de prévisualisation de l’effectif et de la lumière sont accessibles aux testeurs mais absentes de l’image d’observation ordinaire.

## Composition de la scène

| Élément | Contrat observable | Source |
|---|---|---|
| Cercle | Feu clairement identifiable au centre ; exactement N bancs individuels et N places, pour tout N de 6 à 12. Les bancs font face au feu ; pas de rangée de sièges vides. Le cercle peut s’ouvrir progressivement avec N sans perdre la proximité perçue. | D-04, SCENE-03, `VILLAGE-BRIEF.md` |
| Vue depuis le siège | Le feu, les autres places et les issues vers le village se distinguent depuis la hauteur d’yeux assise. À 6 comme à 12, les visages proches et les silhouettes opposées restent reconnaissables ; bancs et avatars ne se traversent pas. | D-10, D-11, SCENE-01, SCENE-03 |
| Village | Place pavée intime au cœur d’un village qui semble se poursuivre. Façades proches à colombages, poutres visibles, enduit clair, soubassements en pierre ; auberge reconnaissable et ruelles offrant des plans successifs. Les pavés sont anciens et irréguliers, avec de l’herbe discrète dans les joints et en bordure. | D-14 à D-17 |
| Détail | Priorité visuelle au personnage, au feu, aux bancs, au sol immédiat et aux façades proches ; les plans lointains peuvent être plus simples. Éviter une place vide bordée de simples murs plats. | Planche approuvée, `VILLAGE-BRIEF.md` |
| Portée | Décor observé depuis une place fixe. Les ruelles donnent de la profondeur sans promettre déplacement libre ni intérieurs visitables. | `01-CONTEXT.md` |

La direction est médiévale stylisée, détaillée et lisible, avec feu chaleureux et village mystérieux. La proposition de village du concept montre moins de bancs que le minimum demandé : l’exigence N = 6 à 12 prime sur ce dessin. Clocher et forêt ne sont pas des livrables requis.

## Caméra, confort et interaction

| Sujet | Contrat |
|---|---|
| Position | Première personne à hauteur des yeux du personnage assis ; place fixe, sans commande de déplacement. |
| Orientation | Tour d’horizon horizontal complet à 360°, sans butée fondée sur la rotation du cou. Le regard vertical permet de voir le village et, vers le bas, les mains, les genoux et les chaussures du corps assis. |
| Stabilité | L’image bouge uniquement en réponse à l’action de regarder ; respiration, idle, pose des bras et feu n’induisent ni balancement, ni secousse, ni translation automatique de caméra. Aucun réticule permanent au centre. |
| Géométrie | À toute orientation autorisée, pas d’intérieur de tête visible, de traversée de torse ou de coupure brutale du corps. La liberté de caméra n’oblige pas le cou de l’avatar à suivre 360° : répartir ou limiter la pose corporelle de façon plausible, sans limiter la vue locale. |
| Réglages à éprouver | **Proposition de réglage** : champ de vision, hauteur d’yeux, sensibilité, inversion éventuelle et amplitude verticale déterminés pendant la planification puis testés sur souris et pavé tactile. Aucun chiffre de FOV, rayon ou sensibilité n’est présenté comme choix approuvé. |
| Contrôles | **Proposition d’interaction** : mouvement de souris ou du pavé tactile pour regarder ; Échap ouvre ou ferme le menu minimal si celui-ci est requis. La scène doit rester utilisable au clavier pour les actions du menu. |

## Personnage, pose et regard

Le personnage de `personnage-rig-v02` est la base à adapter à l’assise ; ne pas repartir de l’apparence des essais procéduraux v01/v02 rejetés. Une pose assise crédible place bassin sur le banc, pieds près du sol, genoux et mains dans le champ lorsqu’on baisse le regard. Vérifier les intersections avec banc, vêtements et membres, en particulier les épaules et le gilet déjà sensibles aux fortes flexions du rig. La silhouette doit rester expressive de face, de trois quarts et de profil sous le feu et au jour.

Le rig possède une cible tête/cou mais les yeux ne sont pas animés séparément. Pour cette phase, montrer que les orientations locales et les poses d’avatar ne cassent pas le modèle ; la lisibilité du regard synchronisé entre clients est l’exigence SCENE-04 de phase 2. Une apparence publique neutre ne doit annoncer aucun rôle secret. Conserver les sources Blender modifiables, les exports et leur provenance ; identifier le GLB fourni comme base importée autorisée du prototype, sans revendiquer une création intégrale de zéro. Décor, matériaux et textures ajoutés suivent le parcours original de `docs/art/ASSET-WORKFLOW.md`, sans pack ni texture de banque.

## Lumière et couleur

| Moment | Contrat visuel |
|---|---|
| Jour | Le cercle, les costumes, les pavés, les façades claires et les ouvertures des ruelles se lisent sans surexposition. Le feu reste présent sans dominer la lumière du soleil. |
| Coucher vers nuit | Transition continue de quelques secondes : soleil descend, ciel s’assombrit, le feu devient le foyer perceptif. Éviter un saut de luminosité ou de teinte. Durée exacte à régler en scène. |
| Nuit | Vraie nuit sombre : village périphérique très sombre, silhouettes lointaines limitées, feu doux éclairant le cercle et permettant de distinguer les proches. Éviter un remplissage ambiant qui transforme la nuit en crépuscule et un feu qui brûle les visages en orange/blanc. |
| Aube vers jour | Ciel qui s’éclaircit et soleil qui apparaît progressivement en quelques secondes ; les matières retrouvent leur lecture de jour sans changement sec. Durée exacte à régler en scène. |

Le cycle est une **prévisualisation locale** de phase 1. Son pilotage par les règles du jeu appartient à la phase 3 ; la lumière n’implique aucune permission de visibilité liée aux rôles ou au sommeil. Aucun lien avec l’heure réelle de la machine.

La répartition **60/30/10** du gabarit UI est ici un repère de hiérarchie perceptive, pas un quota de pixels ni une palette hexadécimale figée : environ 60 % de surfaces naturelles peu saturées (pierre, enduit, ciel selon le moment), 30 % de structure secondaire (bois, toits, vêtements), 10 % de chaleur accentuée (flamme, halo sur le cercle, rares fenêtres). Réserver la chaleur la plus vive au feu et aux zones qu’il touche. Les couleurs du personnage restent compatibles avec la planche approuvée ; régler les valeurs dans le moteur après comparaison jour/nuit. Pour un éventuel menu, choisir des surfaces sombres et du texte clair avec état de focus distinct ; rouge d’alerte uniquement pour une vraie action destructive, absente de cette phase.

## Interface minimale : inventaire et états

| État | Présentation | Action et retour |
|---|---|---|
| Chargement court | Image de scène ou fond sobre, sans texte technique. | Passage direct à la vue assise dès que la scène est prête. |
| Observation | Scène plein cadre, sans HUD ni réticule permanent. | Le regard répond immédiatement ; pas d’animation d’interface persistante. |
| Pause, si requise | Voile discret qui laisse reconnaître le cercle ; titre « Pause », boutons « Reprendre » et « Quitter ». | « Reprendre » ferme le menu et rend le regard ; « Quitter » ferme la version de test. |
| Échec de chargement, si un état récupérable est prévu | Message clair : « La scène n’a pas pu s’ouvrir. Relancez le jeu. » | Une commande « Quitter » ; aucun code d’erreur exposé au joueur. |
| Contrôles de test | Hors capture ordinaire et hors HUD permanent ; effectif local N et moment lumineux explicitement indiqués au testeur. | Changer de configuration ou d’éclairage permet de vérifier la scène sans faire croire à un menu de partie. Les libellés techniques sont confinés aux outils de test. |

Pas d’état « aucun joueur » en phase 1 : les avatars ou places de prévisualisation sont configurés localement, sans salon réseau. Pas de confirmation destructive pour « Quitter » tant qu’aucune progression sauvegardée n’existe. Les votes, pouvoirs, voix, chats, rôles, salons, identités, sommeil et interface de partie sont hors de cette phase.

### Typographie, espacement et accessibilité des seuls overlays éventuels

La scène 3D n’utilise pas de grille de page. Pour les rares éléments de menu, **proposition de réglage** à valider sur les deux plateformes : échelle de 4, 8, 16, 24, 32, 48 et 64 px ; espacements de 16 px entre commandes et 24 px autour du groupe ; zone activable minimale de 44 × 44 px. Trois tailles de texte : 16 px pour libellés, 20 px pour commandes, 28 px pour titre. Deux graisses seulement : 400 et 600. Interligne 1,5 pour texte et 1,2 pour titre. Police sans empattement disponible légalement dans le projet, choisie pendant l’implémentation ; pas de police web imposée.

Le menu doit offrir un contraste lisible sur le fond de jour **et** de nuit ; viser au moins 4,5:1 pour le texte courant, 3:1 pour les grandes lettres et les contours essentiels. Le focus clavier doit être visible sans dépendre de la seule couleur, et Échap doit permettre de reprendre si le menu est ouvert. Éviter que le voile de pause réduise le contraste du texte ou que le pointeur reste capturé lorsque le menu attend un clic. Ces prescriptions concernent uniquement l’overlay effectivement livré.

## Protocole de captures et vérification

1. Depuis les versions autonomes Windows et macOS, vérifier le lancement réel depuis le paquet distribué, éditeur Unity fermé et sans dépendance à une installation Unity ; conserver une preuve de lancement par plateforme. Une compilation seule ne suffit pas.
2. À **N = 6** puis **N = 12**, relever le nombre exact de bancs et de places ; capturer depuis le siège au moins le feu, le côté opposé du cercle, une ruelle et l’auberge. Conserver pour chaque configuration une vue horizontale et une vue vers les genoux/mains/chaussures.
3. Pour N = 6 et 12, capturer les mêmes axes au jour, au milieu de la transition vers la nuit, de nuit, et au milieu de l’aube ; comparer l’exposition, les visages, le feu et la profondeur des ruelles. Enregistrer une courte vidéo de chaque transition pour détecter sauts et scintillement.
4. Faire un tour de 360° depuis la place et un balayage vertical : vérifier stabilité, absence de réticule, corps visible, absence d’intersections caméra/personnage et lisibilité du décor. Répéter avec souris et pavé tactile si disponibles.
5. Comparer la pose assise et les vues de trois quarts du personnage avec la première planche et la source `personnage-rig-v02` ; noter les déformations à corriger sans qualifier le prototype d’asset final approuvé.
6. Si un menu existe, capturer état normal, survol et focus clavier de jour et de nuit ; vérifier « Reprendre », « Quitter » et l’erreur de chargement lorsqu’elle est reproductible.

Nommer les preuves avec plateforme, effectif, moment et orientation, par exemple `windows-12-nuit-face-feu.png`. Les captures permettent au créateur d’évaluer la direction et les réglages ; elles ne constituent pas à elles seules une validation artistique finale. Les mesures de coût des 6 à 12 avatars et les paramètres exacts de caméra/éclairage restent des tâches de planification et d’essai.

## Traçabilité et limites

| Décision / exigence | Preuve visuelle ou interaction attendue |
|---|---|
| PLAT-01, PLAT-02 | Lancement réel des versions autonomes sur Windows et macOS. |
| SCENE-01 ; D-10 à D-13 | Vue assise fixe, corps visible, regard 360°, caméra stable, absence de réticule permanent. |
| SCENE-03 ; D-04 | N bancs et N places pour N de 6 à 12 ; vues lisibles aux deux extrêmes. |
| D-06 à D-09 | Jour, nuit sombre, feu doux, aube et coucher progressifs en prévisualisation locale. |
| D-14 à D-17 | Place centrale pavée, village profond, auberge, ruelles, colombages, enduit et pierre. |
| ART-01, ART-02 ; D-02, D-03, D-05 | Sources Blender modifiables, provenance de chaque asset, base GLB importée identifiée, personnage actuel conservé. |

## Registry Safety

| Registre | Blocs utilisés | Vérification |
|---|---|---|
| Sans objet | Aucun | Projet Unity 3D sans shadcn ni registre de composants web ; constat du dépôt le 2026-09-25. |

## Checker Sign-Off

- [x] Dimension 1 — Copywriting
- [x] Dimension 2 — Visuels
- [x] Dimension 3 — Couleur
- [x] Dimension 4 — Typographie
- [x] Dimension 5 — Espacement
- [x] Dimension 6 — Sécurité des registres (sans objet vérifié)

**Approval:** approved 2026-09-25 — contrôle indépendant `gsd-ui-checker` : aucun blocage. Protocole de lancement corrigé pour ne pas exiger la désinstallation d’Unity. Les libellés standard « Reprendre » et « Quitter » sont conservés pour ce menu de jeu minimal ; le signalement rédactionnel mineur est accepté. Cette approbation vérifie le contrat, pas un rendu Unity encore inexistant.
