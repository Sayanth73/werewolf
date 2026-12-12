# Correction visuelle du HUD selon les maquettes

Demande du créateur après v03 : le HUD fonctionne mais son aspect ne ressemble pas assez à la maquette. Autorisation de correction le28septembre (« tu peux réparer le truc ? »).

## Comparaison et corrections

Références regardées : `docs/art/concepts/hud-v01/vote-du-village.png`, `hud-v02/02-sorciere.png` et captures du Player v03. Écarts principaux : pictogrammes sommaires au lieu d'illustrations, texte trop gras, grandes surfaces uniformes, chat entièrement ambre/détouré, absence du détail des potions.

- Cinq illustrations de rôle et deux flacons originaux sur fond transparent, réellement utilisés dans les composants Unity ; elles ne remplacent pas le framebuffer par une maquette.
- Cadre fin brun/doré, surfaces nuancées, rôle personnel sans ligne de camp supplémentaire permanente ; camp maintenu dans l'annonce et le fil.
- Polices du HUD en graisse normale, palette ivoire/ambre et ombre douce ; la police n'est pas remplacée uniquement pour changer son nom.
- Chat avec noms/cibles accentués, fond en dégradé, filet de saisie et canal seulement pendant l'édition. Les fragments usager ne peuvent pas créer de balises de couleur.
- Noms, compteurs et marqueur de choix distinct ; repère privé de la victime pour la Sorcière. Micro discret en bord d'écran.
- Potions toujours visibles pendant le ciblage, sans reprendre la souris ni demander de confirmation. Le choix initial et le clic sur la cible restent deux gestes distincts.

## Référence fonctionnelle

`docs/REFERENCE-LOUPGAROU.md` puis `reference-plugin/04-visibilite-chats-et-interactions.md` §§1–5 : projection par destinataire, canaux et compteurs privés. `02-roles-village-et-liens.md` §Sorcière et décision action directe : une potion par nuit, vie sur victime des loups, premier clic admissible. Aucun changement des règles, du réseau, du village ou du feu.

## Illustrations

Outil intégré imagegen, skill imagegen ; aucune API payante supplémentaire ni pack d'assets. Les images sources sont copiées dans `Unity/Assets/Resources/HudIllustrations/` : witch/life/death/wolf/seer/girl/villager.png. L'importeur Unity limite leur taille runtime à256px et préserve l'alpha. Ce sont des illustrations 2D générées, pas des sources Blender.

Prompts : illustration isolée de jeu médiéval, peinture détaillée en volume, silhouettes lisibles, lumière chaude sur les arêtes, marge transparente10%, sans texte/cadre/sol/ombre. Sujets : chapeau de cuir brun doré à pointe courbée et boucle laiton ; flacon de vie vert avec cœur ; flacon de mort pourpre avec crâne ; tête de loup anthracite aux yeux ambre ; boule de cristal violette avec œil doré et socle laiton ; visage sous capuche bordeaux ; petite maison médiévale à toit roux. Fichiers générés d'origine conservés dans le dossier Codex generated_images.

## Vérification

Première passe ciblée Sorcière :2/2 PlayMode (`20260928T091338Z-45e073bc`). La comparaison Player100/150 et les versions finales seront consignées ci-dessous. Le rendu3D de la scène n'est pas celui réinterprété par le générateur de maquette ; cette passe concerne les superpositions UI.

## Comparaison dans le Player et livraison

V04 : vraie capture avec les illustrations ; repérage d'un titre de phase tronqué à100 % et d'un chevron trop fin. V05 calcule la largeur depuis le texte, emploie un V ambre géométrique et relève le cœur privé pour libérer le visage. Le mode contraste élevé du chat emploie un fond opaque plutôt que le dégradé normal.

Builds v05 Mac/Windows : `artifacts/builds/20260928T092627Z-cd20ba83/`. Mac exécuté pour les parcours Sorcière/Loup/Voyante ; Windows compilé seulement. Captures `artifacts/art/hud-v05/` : comparaison Sorcière100/150, potion choisie, village100/150/960×540. Les glyphes français et le cœur sont visibles. `source-files.json` enregistre tous les fichiers sources Unity, y compris les nouvelles illustrations non indexées dans Git ; le hash standard de build ne couvre que les fichiers suivis, donc ne suffit pas seul pour cette livraison.

Limites : les images des cartes sont des interprétations illustrées de la référence ; le fond3D, la lumière et les modèles restent ceux du vrai jeu. Les maquettes avaient aussi réinterprété ce fond. Cette passe n'est pas une approbation esthétique implicite ni une réfection des menus d'accueil. Le `/couple` reste indisponible dans le jalon cinq rôles.

Contrôle final : les trois scénarios Player Sorcière/Loup/Voyante passent avec six sessions TLS chacun. Suite PlayMode : 143/144 au premier passage (`20260928T092813Z-2400f06d`), seul échec sur l'ancienne taille attendue du texte de rôle (15 px, désormais 16 px dans la composition corrigée). L'attente du test de mise à l'échelle a été actualisée ; les huit tests de `GameStartNetworkTests` passent ensuite (`20260928T093536Z-812aa13a`). Aucun code de production n'a été modifié après le build v05. `git diff --check` passe. La suite complète n'a pas été rejouée après cette seule correction de test.
