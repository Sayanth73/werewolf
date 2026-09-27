# Village médiéval — îlots mitoyens et trois ruelles

27 septembre 2026, itération après les deux photos fournies par le créateur. La place est désormais encadrée par des fronts bâtis jointifs, avec un second rang de toits à des hauteurs différentes. Les maisons isolées de la version précédente sont remplacées par trois îlots compacts séparés par trois passages : nord, marché à l'est et artisans au sud-ouest. Les volumes, volets, colombages, couleurs et commerces restent cartoon ; aucune architecture photographique n'est copiée.

Auberge, forge, boulangerie, drapier, grange, étals, puits et traces de vie sont conservés. Les arbres sont surtout derrière les maisons. Les personnages et les mécaniques restent identiques. Les références servent à la densité et à l'organisation uniquement ; elles ne sont pas embarquées comme textures ou assets dans le jeu.

Direction et retours du créateur : `docs/art/VILLAGE-ITERATION-2026-09-27.md` et `docs/art/VILLAGE-BRIEF.md`. Le rendu reste une itération artistique à juger par le créateur ; matériaux et feu restent à polir.

## Ouvrir

- Aperçu local : `artifacts/release/village-preview/Ouvrir-le-village.command` (double-clic depuis le Finder). Il ouvre le Player ci-dessous avec `--qa-preview`.
- Jeu Mac avec salons habituels : `artifacts/builds/20260927T085537Z-1e78d6e5/macos/WerewolfPhase01.app`.
- Windows x64 : dossier complet `artifacts/builds/20260927T085801Z-89b03afa/windows/`. Build contrôlé ; exécution physique sur Windows non réalisée ici.

Dans l'aperçu : souris pour regarder, F1 pour les réglages, 6–12 places, Jour/Nuit, durée 2/5/10 secondes (5 par défaut), Tab/Shift-Tab pour naviguer, Entrée pour activer, Échap pour fermer/reprendre. Le changement de sens de lumière repart de l'état visible. En partie, la période publique du jeu commande directement l'éclairage ; F1 de prévisualisation est désactivé.

## Voir

Captures réelles du Player, aucune image de concept substituée : `artifacts/art/village-preview-v5/`.

- `macos-6-jour-feu.png`, `macos-6-nuit-feu.png` : même axe jour/nuit.
- `macos-6-jour-auberge.png` : porche, balcon, enseigne et façades.
- `macos-6-jour-ruelle.png` : débouché étroit du marché et maisons mitoyennes.
- `village-overview.png` : vue en hauteur prise par la sonde QA pour montrer les îlots. Cette caméra ne constitue pas une nouvelle vue jouable.
- `macos-12-jour-sol.png` : pavés, chaussures, cercle et corps local.
- 48 vues : 6/12 places × jour/coucher/nuit/aube × feu/opposé/ruelle/auberge/forge/sol.
- `dawn-6.mp4`, `dusk-6.mp4`, `dawn-12.mp4`, `dusk-12.mp4` : séquences de vrais rendus, avance déterministe du contrôleur, environ cinq secondes chacune.
- `settings-100.png`, `settings-150.png` : panneau F1 avec les styles `UiStyle` et la police système, inspectés à ces deux tailles.

## Sources et règles préservées

Sources originales : `art/blender/phase01/village-ground.blend`, `village-buildings.blend`, générateur `tools/blender/build_village.py`, palette `Unity/Assets/Art/Exports/Village/palette.json`. Aucun pack ni texture téléchargée. Les fichiers Blender lourds restent locaux et ignorés par Git ; leurs chemins et SHA-256 figurent dans `art/blender/phase01/provenance.json`. Les FBX et le générateur sont versionnés. Modèles regroupés par matériau, modifiables en Blender ; le générateur conserve les dimensions et placements.

Référence : `docs/REFERENCE-LOUPGAROU.md` → `docs/reference-plugin/04-visibilite-chats-et-interactions.md` §§1–2,5. La lumière publique et les décors ne modifient pas la visibilité privée, les sièges, le ciblage, les compteurs ou les pouvoirs. Le voile public historique reste seulement un secours lorsqu'aucun contrôleur lumineux n'existe. Les avatars interdits restent désactivés indépendamment de la luminosité.

Apple Design a été lu et appliqué au panneau d'aperçu : hiérarchie, polices système, focus clavier, surfaces communes, texte 100/150 % et transitions interruptibles. Les captures sont un contrôle de lisibilité, pas une approbation artistique.

## Vérifications de cette itération

- Génération originale Blender : 461 640 triangles de sol et 437 724 de bâtiments, objets et végétation. Le nombre accru de maisons augmente la géométrie ; le budget GPU global reste à mesurer. Sources et FBX hashés dans `art/blender/phase01/provenance.json`.
- Mitoyenneté : 41 raccords de murs vérifiés sans la marge des enveloppes anti-arbre ; écart inférieur à 1,1 cm et profondeur commune supérieure à 2 m. Les extrémités de toits mitoyens sont limitées pour ne pas traverser les façades voisines. 54 volumes de murs sont enregistrés, dont l'aile de l'auberge ; ce nombre est un choix d'implantation de l'agent, pas une exigence du créateur.
- Les fronts bâtis interceptent 91,94 % des 720 rayons de contrôle issus du centre avant 21 m. Ce contrôle de densité complète la revue visuelle ; il ne garantit pas à lui seul une esthétique médiévale.
- Trois rubans de ruelles : largeur réservée 2,4 / 2,4 / 2 m, contrôlée par 121 échantillons sur chaque axe contre murs et accessoires enregistrés (poteaux, tables, caisses, chaises, tonneaux, charrette). La première vérification a détecté une caisse trop proche du passage du marché ; l'étal a été déplacé, puis tous les contrôles sont passés. Ce contrôle n'est pas une simulation de navigation ou une collision de tous les triangles.
- Plantation : 35 arbres retenus après exclusion des bâtiments, du cercle et des ruelles ; enveloppe englobant les feuilles. Distance minimale de 0,675 m aux empreintes élargies des bâtiments. Empreinte bâtie la plus proche à 8,611 m du centre ; cercle de 6 m libre. Rapport `artifacts/art/village-layout-audit-v5.json`.
- Cercle dans la scène finale : SeatRingTests 1/1, `artifacts/tests/20260927T085658Z-63153367/`. Les mécaniques, contrôleurs et interface n'ont pas changé ; les 8 tests de présentation des rôles et 2 de lumière de la révision précédente restent des preuves historiques, non de nouvelles exécutions.
- Root et relecteur indépendant ont inspecté les captures v5 feu, auberge, forge, vue d'ensemble et nuit à douze : densité accrue visible, cercle dégagé, pas de trou de toiture ni traversée flagrante de façade. Root a également inspecté la ruelle et les panneaux 100/150 %. Aucun avis esthétique du créateur n'est supposé.
- Sources bâtiments rouvertes et empreinte vérifiée : `artifacts/art/village-v5-reopen-verify.log`. Version précédente conservée localement dans `artifacts/art/village-sources-v4/`.
- Builds Mac et Windows réussis ; SHA-256 source commun `cc48e9d80eb5717677d5be185e0c4134fb1812365ef66d7299de30843b204e0c`. Windows est compilé et vérifié comme paquet, sans essai physique revendiqué.

Les vidéos sont des rendus à avance lumineuse déterministe, pas une mesure de performance en temps réel. La vue en hauteur est une sonde QA, pas un changement de caméra en partie. 01-06, 05-08 et la phase 6 restent ouverts. Les preuves des implantations précédentes sont conservées dans `village-preview-v2` et `village-preview-v4`.
