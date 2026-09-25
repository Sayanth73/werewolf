# Création des assets visuels — Blender vers Unity

**Choix du créateur, 25 septembre 2026 :** créer les personnages, décors, objets et textures du projet à partir de zéro, avec Blender comme outil principal, et conserver les sources modifiables pour itérer ensemble.

## Direction retenue

Médiéval stylisé : personnages expressifs, feu chaleureux et village mystérieux. Le créateur a approuvé la direction de la première planche, particulièrement le personnage assis sur un banc autour du feu. Les proportions et détails restent ajustables. L'apparence publique d'un avatar ne doit pas révéler le rôle secret distribué au joueur.

## Origine des éléments

- Modèles, textures et matériaux visuels créés pour le projet. Pas de personnages, décors ou textures récupérés dans un pack ou sur une banque d'assets dans le parcours retenu.
- Des formes simples, modules, matériaux, squelettes et variantes créés pour le projet peuvent être réutilisés entre nos propres assets.
- Les éventuelles références visuelles servent à discuter une intention ; elles ne deviennent pas automatiquement des textures, modèles ou autres fichiers distribués avec le jeu.
- Conserver la provenance, les sources et les exports de chaque asset. Cette règle porte sur les assets visuels ; elle ne tranche pas le choix des bibliothèques logicielles ni la production sonore.

## Parcours de production proposé

1. **Référence visuelle** : définir ensemble la silhouette, les proportions, les couleurs et l'ambiance d'un élément représentatif.
2. **Modèle Blender** : construire une première version simple et modifiable, puis la détailler selon les retours.
3. **Textures et matériaux originaux** : peindre les textures ou produire les motifs dans Blender, notamment bois, pierre et tissu. Conserver les sources ; préparer des textures exportables lorsque le matériau l'exige.
4. **Préparation au jeu** : préparer le modèle pour ses usages, avec dépliage des textures, squelette et animations lorsque nécessaires. Tous les accessoires n'ont pas besoin d'un squelette.
5. **Import Unity** : exporter les modèles, par exemple en FBX, et les textures comme fichiers séparés ; régler les matériaux et l'éclairage dans Unity et vérifier le rendu réel dans le jeu.
6. **Retours et révision** : présenter les vues utiles et modifier la source concernée selon les observations du créateur. Conserver des versions avant les changements importants.

Les fichiers `.blend`, les sources des textures et les scripts de génération éventuellement utilisés restent dans le projet. Le détail du stockage des fichiers lourds et des réglages d'export sera fixé avant la production.

## Premier essai réalisé

Le créateur a autorisé de commencer par un personnage villageois visuel neutre et un petit morceau de la scène autour du feu. La [première planche de concept](concepts/01-personnage-et-feu-prompt.md) sert de référence approuvée pour la direction générale. Le [premier essai Blender](../../art/blender/campfire-study-v01/README.md) contient désormais un personnage posé, un banc, un feu et un morceau de village, avec ses scripts de construction et matériaux originaux.

Le rendu Blender est une étude des volumes, moins aboutie que l'image de concept. Le visage, les vêtements et le feu restent à affiner ; retopologie, dépliage des textures, rigging, animations et import Unity ne sont pas réalisés. Cet essai artistique autorisé ne valide pas la feuille de route GSD ni un asset définitif.

La création originale de tous les assets implique un travail artistique supplémentaire ; la progression par éléments et la réutilisation de nos propres modules doivent garder le projet réalisable. Le choix de Blender ne garantit pas à lui seul la qualité du résultat : les rendus et corrections font partie du travail.

## Sources techniques

- [Licence Blender](https://www.blender.org/about/license/) : la licence de Blender permet l'usage commercial des créations ; elle n'impose pas la GPL aux œuvres produites avec l'outil.
- [Import des modèles dans Unity](https://docs.unity.com/en-us/engine/6000.5/manual/assets-and-media/asset-types/models/importing/importing-model-files) : Unity prend en charge les modèles FBX, leurs animations et l'import des matériaux/textures ; l'export direct évite de dépendre de l'installation du logiciel de création sur la machine d'import.

Ces sources documentent les outils, pas une validation juridique individuelle des contenus. La version de Unity et les réglages exacts restent à choisir.
