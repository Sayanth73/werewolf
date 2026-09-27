# Village médiéval — façades irrégulières et pavés anciens

27 septembre 2026, nouvelle itération après le retour « ajoute de l'humain ». Les maisons restent serrées, mais leurs façades suivent maintenant des angles et des retraits différents ; les parcelles ont des profondeurs variables et partagent toujours leurs murs. Les trois ruelles et les commerces distincts sont conservés. La composition générale demeure quadrangulaire ; les écarts sont volontairement à l'échelle des propriétés.

Le pavage porte des arêtes ébréchées, des facettes, des fissures, des creux localisés et quatre reprises orientées différemment. Une reprise et des lézardes sont visibles jusque près du feu. Les joints restent comblés, sans trou noir ni relief positif sous les sièges. Le style cartoon est conservé.
Auberge, forge, boulangerie, drapier, grange, étals, puits et traces de vie sont conservés. Les arbres sont surtout derrière les maisons. Les personnages et les mécaniques restent identiques. Les références servent à la densité et à l'organisation uniquement ; elles ne sont pas embarquées comme textures ou assets dans le jeu.

Direction et retours du créateur : `docs/art/VILLAGE-ITERATION-2026-09-27.md` et `docs/art/VILLAGE-BRIEF.md`. Le rendu reste une itération artistique à juger par le créateur ; matériaux et feu restent à polir.

## Ouvrir

- Aperçu local : `artifacts/release/village-preview/Ouvrir-le-village.command` (double-clic depuis le Finder). Il ouvre le Player ci-dessous avec `--qa-preview`.
- Jeu Mac avec salons habituels : `artifacts/builds/20260927T092427Z-2667756b/macos/WerewolfPhase01.app`.
- Windows x64 : dossier complet `artifacts/builds/20260927T092523Z-70e57665/windows/`. Build contrôlé ; exécution physique sur Windows non réalisée ici.

Dans l'aperçu : souris pour regarder, F1 pour les réglages, 6–12 places, Jour/Nuit, durée 2/5/10 secondes (5 par défaut), Tab/Shift-Tab pour naviguer, Entrée pour activer, Échap pour fermer/reprendre. Le changement de sens de lumière repart de l'état visible. En partie, la période publique du jeu commande directement l'éclairage ; F1 de prévisualisation est désactivé.

## Voir

Captures réelles du Player, aucune image de concept substituée : `artifacts/art/village-preview-v7/`.

- `macos-6-jour-feu.png`, `macos-6-nuit-feu.png` : même axe jour/nuit.
- `macos-6-jour-auberge.png` : porche, balcon, enseigne et façades.
- `macos-6-jour-ruelle.png` : débouché étroit du marché et maisons mitoyennes.
- `village-overview.png` : vue en hauteur prise par la sonde QA pour montrer les îlots. Cette caméra ne constitue pas une nouvelle vue jouable.
- `macos-12-jour-sol.png` : pavés, chaussures, cercle et corps local.
- 48 vues : 6/12 places × jour/coucher/nuit/aube × feu/opposé/ruelle/auberge/forge/sol.
- `dawn-6.mp4`, `dusk-6.mp4`, `dawn-12.mp4`, `dusk-12.mp4` : séquences de vrais rendus, avance déterministe du contrôleur, environ cinq secondes chacune.
- `settings-100.png`, `settings-150.png` : panneau F1 avec les styles `UiStyle` et la police système, inspectés à ces deux tailles.

## Sources et règles préservées

Sources originales : `art/blender/phase01/village-ground.blend`, `village-buildings.blend`, générateurs `tools/blender/build_village.py` et `tools/blender/village_ground.py`, palette `Unity/Assets/Art/Exports/Village/palette.json`. Aucun pack ni texture téléchargée. Les fichiers Blender lourds restent locaux et ignorés par Git ; leurs chemins et SHA-256 figurent dans `art/blender/phase01/provenance.json`. Les FBX et le générateur sont versionnés. Modèles regroupés par matériau, modifiables en Blender ; le générateur conserve les dimensions et placements.

Référence : `docs/REFERENCE-LOUPGAROU.md` → `docs/reference-plugin/04-visibilite-chats-et-interactions.md` §§1–2,5. La lumière publique et les décors ne modifient pas la visibilité privée, les sièges, le ciblage, les compteurs ou les pouvoirs. Le voile public historique reste seulement un secours lorsqu'aucun contrôleur lumineux n'existe. Les avatars interdits restent désactivés indépendamment de la luminosité.

Apple Design a été lu et appliqué au panneau d'aperçu : hiérarchie, polices système, focus clavier, surfaces communes, texte 100/150 % et transitions interruptibles. Les captures sont un contrôle de lisibilité, pas une approbation artistique.

## Vérifications de cette itération

- Blender final : 416 272 triangles de sol, 437 724 de bâtiments/objets/végétation. Sources et exports SHA-256 dans `art/blender/phase01/provenance.json`. Aucun objectif de performance finale n'est revendiqué.
- Pavage : 204 pierres lézardées, 191 coins abîmés, 194 pierres de reprise ; cinq zones d'affaissement et quatre reprises obliques. Dessus entre −7,5 et −1,01 cm ; maximum du cercle protégé −1,17 cm. Contrôle géométrique des données générées, pas mesure physique sur un appareil Windows.
- Mitoyenneté : 41 raccords contrôlés sur les vraies arêtes des parcelles transformées, écart inférieur à 1,1 cm et profondeur commune supérieure à 2 m. 54 volumes de murs. Couverture de 92,08 % des 720 directions avant 21 m ; cela mesure la densité, pas l'esthétique.
- Trois ruelles réservées : 2,4 / 2,4 / 2 m. 121 points par axe testés contre les quadrilatères des murs et les accessoires enregistrés ; ce n'est pas une collision exhaustive triangle par triangle.
- 35 arbres après exclusion ; distance minimale 1,098 m aux empreintes élargies des bâtiments. Décor enregistré à au moins 8,453 m du centre ; cercle de 6 m dégagé. Rapport `artifacts/art/village-layout-audit-v7.json`.
- Cercle final : SeatRingTests 1/1, `artifacts/tests/20260927T092634Z-145141a8/`. Pas de modification de logique de jeu, caméra, réseau, lumière ou interface. Les tests des rôles et permissions précédents restent des preuves historiques, pas de nouvelles exécutions annoncées ici.
- Captures réelles v7 inspectées par root : sol, forge, auberge, nuit à douze et panneaux 100/150 %. Revue indépendante architecture v6 puis sol/nuit v7 : aucun défaut matériel restant établi ; cela ne vaut pas approbation du créateur.
- Deux défauts repérés en revue ont été corrigés avant le paquet final : faces supérieures des ruelles inversées, puis masque de réparation qui ne suivait pas sa rotation. La passe intermédiaire v6 trop lisse a été rejetée lors de l'examen visuel.
- Réouverture du sol final vérifiée : `artifacts/art/village-v7-ground-reopen.log`. Source bâtiments v6 rouverte et vérifiée ; même géométrie régénérée en v7. Sources antérieures conservées dans `artifacts/art/village-sources-v5/`.
- Builds Mac et Windows réussis ; SHA-256 source commun `9176a0a3f16bfbbe8a7b8cddbbed7d7a679b0c49b24678700bb8e49158b041ea`. Windows compilé et paquet vérifié, sans essai physique revendiqué. Player Mac final ouvert en aperçu local.

Les vidéos utilisent une avance lumineuse déterministe, pas une mesure de performance temps réel. La vue en hauteur reste une sonde QA. Les matériaux, le feu et le jugement artistique restent à affiner avec le créateur. 01-06, 05-08 et la phase 6 restent ouverts. Les captures v2/v4/v5/v6 sont conservées comme historique.
