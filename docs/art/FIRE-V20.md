> **Décision prioritaire du 28 septembre 2026 :** obligation Apple Design retirée pour tous les agents. Les mentions de ce skill ci-dessous sont historiques et ne doivent plus être exécutées. Les maquettes validées priment sur les anciens choix de style ; voir `.planning/DECISION-REFERENCE-VISUELLE-2026-09-28.md`.

# Foyer v20 — reprise selon jqarlsson

Le créateur rejette v19 et choisit explicitement le feu de jqarlsson comme cible visuelle : https://realtimevfx.com/t/sketch-10-jqarlsson/4235/16 ; explication des déformations https://realtimevfx.com/t/sketch-10-jqarlsson/4235/19 . Aucune texture ou géométrie de l'auteur n'est copiée.

- Foyer original Blender : cinq bûches irrégulières inclinées vers le centre, treize pierres adoucies, 48 morceaux de charbon. Source `art/blender/phase01/fire-v20/hearth.blend`, générateur `tools/blender/build_hearth_v20.py`, export `Unity/Assets/Art/Exports/Circle/hearth-v20.fbx`.
- Matériau original : fissures irrégulières incandescentes, intérieur/bas plus chaud, bois carbonisé et charbon distincts. Le contraste varie doucement ; pas de couleur unie lumineuse sur toutes les bûches.
- Flammes plus étroites, moins nombreuses et plus lumineuses, appuyées sur le foyer. Deux champs de déformation à vitesses/directions différentes sont superposés ; leur force augmente vers les pointes, avec variation par particule. Réutilisation de l'atlas original v19, sans prétendre à une simulation physique.
- Lumière dédiée relevée au niveau des flammes et légèrement mobile ; intensité réduite à 65 % du réglage public, avec fluctuations continues, pour réduire la tache surexposée au sol. Les ombres ponctuelles temps réel restent désactivées dans l'URP actuel : ne pas revendiquer les ombres animées de la référence.

Référence fonctionnement : `docs/REFERENCE-LOUPGAROU.md` → `docs/reference-plugin/04-visibilite-chats-et-interactions.md` §§1–2,5. Effet public uniquement ; ni sièges, ni rôles, ni droits de visibilité, ni ciblage modifiés. Les nouveaux éléments n'ont aucun collider. Apple Design ne concerne pas cet effet 3D.

Contrôler le rendu réel jour/nuit et les silhouettes depuis les bancs avant présentation. Le créateur n'a pas approuvé esthétiquement ce résultat par avance. 01-06 et 05-08 restent ouverts ; Windows compilé ne signifie pas essayé physiquement.

Première capture v20 : silhouette trop fermée ; seconde passe avec cinq bûches plus fines et espacées, fissures moins uniformément lumineuses et flammes plus présentes.


## Foyer v20 — référence jqarlsson

V19 rejeté, reprise du foyer complet après accord du créateur : cinq bûches originales Blender inclinées et espacées, pierres adoucies, charbon, fissures incandescentes, double déformation des flammes et lumière relevée/adoucie. Première passe trop fermée corrigée après capture. Builds Mac/Windows `20260927T153639Z-d3918804`, source `a5e1cac92391738bf1f66b83d8e4c2b19a2128da8f855e305e2eb37ed2900c9c`, captures `village-preview-v20-final`. Référence plugin04 §§1–2,5 : effet public sans collider, siège/permissions/ciblage conservés. Deux tests lumière passent sur la première passe (`20260927T153504Z-101af22d`), puis corrections visuelles uniquement. Apple Design hors périmètre 3D. Voir `docs/art/FIRE-V20.md`. Pas d'équivalence artistique à la référence ni d'approbation présumée ; les ombres ponctuelles animées de la référence restent absentes. Windows non exécuté physiquement,01-06/05-08 ouverts.

Contrôle final : seconde prise complète après fermeture prématurée de la première. `fire-Day.mp4` et `fire-Night.mp4`, 201 images à 10 Hz chacune ; horodatages finaux 20,0086 s et 20,0008 s. Images jour/nuit depuis les bancs et angle latéral inspectés : espaces visibles entre les bûches, cœur incandescent, flammes au-dessus du bois, pas de cônes originaux ni de collider ajouté. Pierres encore très arrondies et flammes stylisées ; jugement artistique ouvert.
