> **Décision prioritaire du 28 septembre 2026 :** obligation Apple Design retirée pour tous les agents. Les mentions de ce skill ci-dessous sont historiques et ne doivent plus être exécutées. Les maquettes validées priment sur les anciens choix de style ; voir `.planning/DECISION-REFERENCE-VISUELLE-2026-09-28.md`.

# Village — la vie interrompue

Retour du créateur du 27 septembre : façades trop répétitives, ciel vide et artificiel, feuillages traversant les maisons. Il demande un petit village habité par ses traces, avec des étals, sans PNJ, comme si les habitants venaient d'abandonner leurs occupations pour résoudre le mystère. Ce retour remplace la première implantation radiale ; aucune approbation artistique n'est supposée.

## Traduction de cette demande

- Auberge longue avec aile haute, galerie, terrasse et vaisselle laissée sur les tables.
- Forge basse en pierre, baie ouverte, cheminée massive, enclume et outils.
- Boulangerie sous toiture à croupes, four accolé, pains et bois de chauffe.
- Maison étroite du drapier, étage en saillie, volets peints et étoffes.
- Grange en bois, grandes portes, sacs et charrette à bras.
- Deux étals couverts, caisses, légumes, fruits et quelques produits tombés.
- Puits et cour de tonnelier ; petites maisons en retrait et rues décalées.
- Nuages procéduraux éclairés, horizon vallonné boisé ; étoiles et lune discrètes la nuit.

Les bâtiments forment des lieux et des rues, avec des différences de hauteur, de largeur, de toiture et d'usage. L'asymétrie est liée à ces usages. Les arbres ne sont placés qu'après contrôle d'une enveloppe couvrant tout leur feuillage contre les empreintes augmentées des toits et auvents. Le cercle central de six mètres reste libre.

## Règles préservées et contrôle

Référence permanente : `docs/REFERENCE-LOUPGAROU.md` puis `docs/reference-plugin/04-visibilite-chats-et-interactions.md` §§1–2,5. Le décor et le ciel sont publics. Ils ne révèlent aucun rôle, ne modifient aucune permission, ne déplacent pas les sièges et n'ajoutent pas de cible aux votes/pouvoirs. Contrôle : inspection de l'intégration, tests existants du cercle et du raccord des lumières/permissions, rendus de jour/nuit à six et douze places.

Apple Design lu par root et par l'agent du ciel : §16 pour des repères visuels reconnaissables, regroupement des objets par usage et retenue autour des interactions ; §§3,14 pour conserver les transitions publiques interruptibles et le réglage de mouvement réduit. Le panneau existant conserve sa typographie système (§15), sa navigation et ses tailles 100/150 %. Contrôle sur les rendus Player, pas sur une illustration générée.

Sources originales modifiables dans Blender et générateur local. Aucun achat, pack de décor, texture de banque ni PNJ ajouté. Le personnage fourni reste conservé.

## Précision du créateur — tissu médiéval serré

Après amélioration des commerces, le créateur précise que les maisons doivent être très collées, mitoyennes, organisées en îlots denses, avec seulement deux ou trois passages étroits vers la place centrale. Les photos fournies `references/village-st-guilhem.jpg` et `references/densite-village.jpg` servent uniquement à comprendre cette organisation et la superposition des toitures. Elles ne sont pas des textures/assets du jeu ; il ne demande ni copie de leurs bâtiments ni réalisme photographique. Le style doit rester cartoon.

Cette précision remplace l'implantation de commerces isolés : murs réellement jointifs, profils de toits variés, seconde rangée plus haute, place enfermée dans le tissu bâti. Trois ruelles (nord, marché à l'est, passage diagonal des artisans) restent libres ; leurs largeurs prévues sont respectivement 2,4 / 2,4 / 2 m. Les végétaux se trouvent surtout derrière les îlots. Les métiers et les traces de vie restent des repères distincts.

Contrôles : distances calculées sur les murs sans la marge anti-feuillage ; recouvrement utile aux jonctions ; toitures mitoyennes limitées en bout ; largeur des trois rubans de passage vérifiée contre les murs et les accessoires enregistrés ; arbres exclus de ces rubans. Inspecter aussi les rendus réels, car ces mesures ne détectent pas tous les défauts de modélisation. Même référence plugin04 §§1–2,5 et mêmes principes Apple Design : le décor reste public, lisible autour du cercle, sans modifier les cibles, la visibilité privée, les sièges ou l'interface.

## Retour suivant — « ajoute de l'humain »

Le créateur apprécie nettement la densité, mais voit encore une implantation en quadrillage et des pavés posés à neuf. Il demande des différences discrètes d'alignement, des maisons légèrement de travers, des pierres abîmées et des zones plus ou moins plates.

La nouvelle implantation conserve les îlots mais définit les limites de chaque parcelle : les façades suivent des angles différents, les profondeurs varient et les murs mitoyens restent raccordés. L'auberge conserve son implantation comme repère. Les arbres et ruelles sont contrôlés contre les véritables quadrilatères déformés, pas contre les anciens rectangles. La vue d'ensemble reste globalement quadrangulaire ; le changement demandé est traité à l'échelle des propriétés, sans disperser les maisons.

La première passe de pavage v6 a été rejetée par l'agent après examen du Player : palette moins contrastée, mais pierres encore trop rectangulaires et centre trop neuf. Elle est conservée comme preuve intermédiaire dans `artifacts/art/village-preview-v6/`, sans être le résultat artistique retenu. Une seconde passe reprend la taille, les arêtes, les fissures et les réparations jusque dans le cercle, en gardant toutes les surfaces sous le niveau des sièges.

Référence permanente : `docs/REFERENCE-LOUPGAROU.md` → chapitre04 §§1–2,5. La disposition des sièges, la sélection directe des avatars, les compteurs et la visibilité privée ne sont pas modifiés. Apple Design §§14–16 : préserver la lisibilité des visages et des interfaces, limiter le bruit visuel du sol, conserver les styles système et les réglages de texte. Les captures 100/150 % servent à vérifier cette intégration ; elles ne constituent pas une approbation du créateur.

Les paquets, résultats de la dernière passe et limites figurent dans `../DEMO-VILLAGE.md`. Les sources v5 sont conservées dans `artifacts/art/village-sources-v5/`. 01-06 et 05-08 restent ouverts.

## Nouvelle demande : sol aléatoire, beaucoup de variantes et plusieurs passes

Le créateur rejette encore v7 : lignes trop régulières et aspect neuf malgré les dégâts. À sa demande, le générateur utilise maintenant des points à distances variables et des cellules partagées pour supprimer les rangées. La première passe v8 (graine2709202610) a été examinée dans le Player et jugée trop lisse et trop grande par root. La seconde v9 (graine2709202611) mêle petits et grands contours, encoches, pierres scindées, joints variables, abrasion, terre tassée et quelques touches de mousse. Les variations sont regroupées selon les usages ; elles ne changent pas les règles du jeu.

Captures réelles v8/v9 conservées. Revue indépendante sans défaut matériel gênant, mais esthétique toujours à juger par le créateur. Cinq graines et une répétition géométrique contrôlées ; aucune prétention à cinq revues visuelles. Sources Blender et versions des générateurs conservées ; voir docs/DEMO-VILLAGE.md pour les preuves et builds. Référence plugin04 §§1–2,5 et Apple Design §§14–17 appliquées : stabilité des sièges, visée/clic, données privées, lisibilité des silhouettes et UI100/150 préservées.

## Après recherche — relief doux demandé par le créateur

Le créateur trouve le résultat en progrès mais encore trop plat. Il demande seulement un peu plus de variation de niveau et de pente, puis autorise l'application des conseils de la recherche précédente. Priorité de cette passe : des dépressions larges, un pavage suivant ces pentes et des raccords continus avec les joints, tout en conservant les appuis des bancs et du feu. Garder la même graine pour comparer les hauteurs sans redistribuer toute la place.

Conseils consultés : [Tim Boulton, détails lisibles depuis la caméra choisie](https://80.lv/articles/stylized-environment-production-with-ue4-toolbag), [Vasilina Sirotina, variation des hauteurs et mélange pierre/terre](https://80.lv/articles/creating-cobblestones-and-clover-in-substance-designer), [Adobe, salissure guidée par l'histoire de l'objet](https://experienceleague.adobe.com/en/docs/substance-3d-painter/using/effects/generators/dirt), [Riot, hiérarchie et limitation du bruit visuel](https://www.leagueoflegends.com/en-au/news/dev/clarity-in-league/). Les amplitudes et emplacements choisis pour le village sont notre adaptation, pas une règle des auteurs ni du plugin.

Référence avant implémentation et revue : `docs/REFERENCE-LOUPGAROU.md`, puis `docs/reference-plugin/04-visibilite-chats-et-interactions.md` §§1–2,5. Préserver les places fixes, la rotation, la visibilité privée et la visée/clic directe. Contrôles prévus : géométrie exportée et hauteur des appuis, absence de nouveau collider ou changement de contrôleur, rendus Player aux sièges 6/12 jour/nuit. Apple Design §16–17 : retenue du décor, priorité aux avatars, comparaison dans le contexte réel. Les sources v9 sont conservées dans `artifacts/art/village-sources-v9/`.

## V11 — appliquer les cinq conseils, au-delà du relief

Demande explicite suivante : appliquer également les autres conseils de la recherche. Le relief v10 reste la base. La nouvelle passe associe les conseils aux modifications concrètes et à leur contrôle :

| Conseil recherché | Application dans le village | Contrôle |
|---|---|---|
| Donner une cause aux traces (Adobe) | Trois parcours reliant auberge, forge, boulangerie et marché ; joints tassés et pierres arrondies concentrés sur ces parcours ; mousse aux bords moins fréquentés | Comparer les directions forge, auberge et ruelle depuis les sièges |
| Relier pierre et terre (Epic/Sirotina) | Terre dans l'empreinte des joints de chaque pierre, à hauteur variable selon le passage ; lit suivant le relief | Vérifier contacts et absence de grands aplats recouvrant les pierres |
| Plusieurs familles de pierres (Boulton) | Anciennes pierres ébréchées, contours arrondis et usés, petites pièces anguleuses dans trois réparations regroupées | Rapport du générateur et détails visibles à la distance normale |
| Hiérarchie visuelle (Riot/Apple Design §16) | Palette resserrée, biseaux plus doux, nuances procédurales de faible amplitude dans le shader ; suppression des anciens petits aplats géométriques de patine | Vérifier que le sol ne concurrence pas les visages, surtout au feu la nuit |
| Juger depuis la caméra du jeu (Boulton/Apple Design §17) | Vraies captures Player depuis les bancs, jour/nuit, six et douze personnes ; contrôle UI100/150 | Ne pas confondre le rapport de géométrie et la qualité perçue |

Le shader est original et local, sans achat ni texture téléchargée. Les sources v10 sont conservées dans `artifacts/art/village-sources-v10/`. Référence fonctionnelle permanente : `docs/REFERENCE-LOUPGAROU.md` puis chapitre04 §§1–2,5 ; décor uniquement, mêmes places et contrôleurs, aucune information de rôle ni cible nouvelle. Les matériaux, reliefs et trajets décoratifs sont une adaptation artistique Unity, pas une mécanique du plugin. Preuves et limites de la livraison dans `docs/DEMO-VILLAGE.md`.

## V12 — rendre les changements perceptibles

Retour explicite du créateur : v11 progresse, mais terre, herbe et usure localisée ne sont pas assez visibles, et le sol paraît encore plat. Le contrôle précédent avait trop valorisé les différences techniques. La terre dans quelques millimètres de joints et une mousse presque plate ne répondent pas à ce retour.

Cette passe ouvre des portions continues du pavage le long des passages, avec terre brune exposée et pierres résiduelles. Cinq poches peu piétinées portent de vraies touffes courbes en volume. Deux larges bosses et deux creux affectent les espaces libres au-delà des bancs ; leur hauteur revient au niveau existant avant les accessoires et bâtiments. Les appuis du cercle sont conservés. La source v11 est archivée dans `artifacts/art/village-sources-v11/`. Ces choix sont artistiques, pas des règles tirées du plugin.

Référence avant modification et revue : `docs/REFERENCE-LOUPGAROU.md` puis `docs/reference-plugin/04-visibilite-chats-et-interactions.md` §§1–2,5 : conserver places fixes, visibilité privée, rotation et clic sur avatar. Contrôle par diff du périmètre, test existant des places et inspection Player. Apple Design lu personnellement par root et l'agent de l'herbe : §§16–17, donner une cause lisible aux variations, garder les avatars prioritaires, juger dans les vues du jeu. Aucun changement d'interface ; les rendus100/150 seront contrôlés dans cette scène.

La première passe v12 a été capturée et conservée. Terre et herbe sont enfin visibles, mais la revue indépendante relève une terre trop uniforme, des pierres semblant posées dessus et un relief encore discret. Une seconde passe v13 accentue les bosses/creux hors appuis, les inclinaisons/enfoncements locaux, élargit et éclaircit les feuilles, et ajoute une matière de terre procédurale plus lisible. Ces corrections suivent les captures, pas seulement les métriques. Sources v12 conservées dans `artifacts/art/village-sources-v12/`.

La matière finale de terre utilise un grain local original en coordonnées monde, des nuances de mottes et de petites variations de normale ; les détails fins s'atténuent avec la taille du pixel pour limiter le scintillement lointain. Pierres et interfaces conservent leurs shaders/styles hors de ce paramètre. Correction réalisée par root ; la revue de la première passe v12 n'est pas présentée comme une revue indépendante de v13.

## V14 — ciel et continuité du village

Le créateur apprécie le progrès du sol puis signale un ciel incompatible avec le style et des fonds peu crédibles entre les maisons. Diagnostic : grandes masses nuageuses floues et presque blanches, collines issues de sphères séparées, arbres isolés en couronne et rues s'arrêtant face au vide.

La nouvelle passe traite l'ensemble : ciel illustré aux nuages composés, palette mesurée ; quatre fronts de maisons après les rubans réservés des trois ruelles ; trois reliefs continus superposés et des massifs boisés. Les derniers plans sont plus clairs et désaturés ; le brouillard public existant assure leur adaptation jour/nuit. Géométrie Blender originale, sources précédentes conservées dans `artifacts/art/village-sources-v13/`, aucun achat ou asset téléchargé.

Référence fonctionnelle : `docs/REFERENCE-LOUPGAROU.md` puis `docs/reference-plugin/04-visibilite-chats-et-interactions.md` §§1–2,5 : ciel/décor publics, visibilité privée indépendante, sièges fixes et sélection d'avatar conservés. Vérification prévue : audit des ruelles, géométrie et captures réelles jour/nuit6/12, tests existants des transitions de lumière. Apple Design lu par root et l'agent du ciel : §§14,16–17, pas d'animation intempestive, silhouettes lisibles et évaluation dans le jeu, UI100/150 conservée. Cette direction est une adaptation artistique Unity, pas une règle du plugin.

Deux premières passes ont été capturées dans `village-preview-v14` et `village-preview-v15`. La revue du vrai Player a montré des nuages trop plats, puis des lobes ressemblant à des disques empilés. La passe v16 unifie leurs volumes et leur ombrage, avec des tailles et silhouettes inégales. Le fond Blender reste celui de v14 ; seul le ciel est repris entre ces trois captures.


## V17 — nuages seuls après recherche

Le créateur rejette encore le ciel v16, demande d'abord une recherche sans modification, puis autorise « réglons les nuages d'abord ». Périmètre : nuages uniquement ; ciel bleu, soleil, lumière du village, arrière-fonds et terrain restent ceux de v16. La recherche privilégie des volumes originaux composés artistiquement et convertis en textures pour un ciel léger. Références : [Math Roodhuizen, nuages sculptés et profondeur](https://www.exp-points.com/math-roodhuizen-the-stylized-wilderness), [Naughty Dog, composition du ciel](https://www.gdcvault.com/play/1021276/Moving-the-Heavens-An-Artistic). Ces références inspirent la méthode, sans reprise de leurs assets.

Plan borné : quatre sculptures Blender originales et différentes, atlas RGBA de normales/masque ; projection dans le shader de ciel avec lumière publique existante. Pas de ray tracing, de migration HDRP ni de nouvel achat. Sources et script conservés. Comparer dans le Player aux mêmes axes que v16, de jour/nuit, et conserver les transitions et les UI100/150.

Référence fonctionnelle : `docs/REFERENCE-LOUPGAROU.md` puis `docs/reference-plugin/04-visibilite-chats-et-interactions.md` §§1–2,5. Les nuages n'accordent aucun droit de voir ou cibler les personnages. Contrôle par diff limité aux assets/shader de ciel et tests de lumière existants. Apple Design §§14,16–17 lu et appliqué par root et l'exécutant Blender : fond statique, hiérarchie discrète et inspection du vrai rendu. L'acceptation esthétique reste au créateur.


## Nuages v17 — 27 septembre

Quatre formes originales Blender exportées en atlas normales/couverture, intégrées au ciel public. Après correction des trous puis des volumes trop détachés, vrais Players jour/nuit/aube et UI100/150 inspectés. Mac/Windows `20260927T140655Z-7acb4b8e`, source `a10de485`, atlas audité ; 4/4 EditMode puis 2/2 PlayMode lumière verts (détails des révisions dans `docs/DEMO-VILLAGE.md`). Référence plugin04 §§1–2,5 : permissions privées, sièges et ciblage conservés, vérification par diff et tests lumineux. Apple Design §§14,16–17 : retenue, hiérarchie, contrôle dans le Player. Formes statiques encore sculpturales ; avis artistique et essais humains ouverts. Aucun changement du village/sol ni migration HDRP/ray tracing. 01-06/05-08 restent ouverts.


## V18 — vent dans les nuages

Le créateur juge les nuages v17 fixes et artificiels. Correction : dérive angulaire continue de 0,093 à 0,180 degré par seconde selon les groupes, dans une même direction ; aucun déplacement du soleil ou des étoiles par ce vent. Le temps du shader continue pendant les changements de lumière, sans recommencer l'animation à chaque phase. Les sculptures restent celles de v17, sans déformation interne ajoutée.

Référence `docs/REFERENCE-LOUPGAROU.md` → `docs/reference-plugin/04-visibilite-chats-et-interactions.md` §§1–2,5 : animation purement publique, sans changement de sièges, visée/clic ou permissions privées. Adaptation artistique Unity demandée par le créateur. Clarification du créateur : Apple Design ne concerne que les interfaces et la typographie, et ne guide pas ce mouvement du ciel. Le vent relève de la DA du jeu, vérifiée en vidéo. Le contrôle QA ajoute une prise jour/nuit de 12 secondes avec horodatages réels.


## Feu v19 — essai animé

Flammes originales en séquence Blender, quatre systèmes de particules, bûches moins brillantes et lumière doucement variable. Deux passes Player ; finale Mac/Windows `20260927T151417Z-1e917e97`, source `dafe607b`. Captures `artifacts/art/village-preview-v19-final/`, vidéos jour/nuit de 20 secondes (201 images à 10 Hz, horodatages réels), trois angles QA exploitables et vue assise contrôlés (la quatrième vue QA est masquée par un banc/avatar). Plus aucun ancien cône visible, quatre systèmes, aucun collider ; 2/2 tests lumière verts sur la première passe. Référence plugin04 §§1–2,5 : visibilité privée et clic préservés, effet public sans dépendance aux rôles. Apple Design ne concerne pas cet effet. Voir `docs/art/FIRE-V19.md`. Pierres et formes des bûches encore simples, base lumineuse forte ; avis esthétique ouvert, Windows non essayé physiquement,01-06/05-08 ouverts.


## Foyer v20 — référence jqarlsson

V19 rejeté, reprise du foyer complet après accord du créateur : cinq bûches originales Blender inclinées et espacées, pierres adoucies, charbon, fissures incandescentes, double déformation des flammes et lumière relevée/adoucie. Première passe trop fermée corrigée après capture. Builds Mac/Windows `20260927T153639Z-d3918804`, source `a5e1cac92391738bf1f66b83d8e4c2b19a2128da8f855e305e2eb37ed2900c9c`, captures `village-preview-v20-final`. Référence plugin04 §§1–2,5 : effet public sans collider, siège/permissions/ciblage conservés. Deux tests lumière passent sur la première passe (`20260927T153504Z-101af22d`), puis corrections visuelles uniquement. Apple Design hors périmètre 3D. Voir `docs/art/FIRE-V20.md`. Pas d'équivalence artistique à la référence ni d'approbation présumée ; les ombres ponctuelles animées de la référence restent absentes. Windows non exécuté physiquement,01-06/05-08 ouverts.
