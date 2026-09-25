# Première démo Mac — autour du feu

Cette démo locale permet d’examiner notre personnage assis, la distance entre les places et la vue à la première personne. Elle correspond aux **plans GSD 01-01 à 01-03**, soit 3 des 6 plans de la première phase.

## Ouvrir

Dans le Finder, ouvrir [WerewolfPhase01.app](../artifacts/demo-mac/WerewolfPhase01.app). Unity n’est pas nécessaire pour l’utiliser. Cette version vise le Mac Apple silicon de travail.

| Commande | Effet |
|---|---|
| Souris / pavé tactile | Regarder autour de soi et vers son corps, en restant assis |
| Clic dans la scène | Reprendre le contrôle de la vue après un changement d’application |
| F1, ou Fn + F1 selon le clavier Mac | Ouvrir les réglages et choisir de 6 à 12 places |
| Tab puis Entrée | Parcourir et activer les boutons du menu |
| Échap | Fermer les réglages ou ouvrir le menu Pause |
| Reprendre / Quitter | Revenir à la scène ou fermer l’application |

Le nombre choisi est un réglage de prévisualisation. Les autres personnages sont des avatars locaux ; aucune connexion multijoueur n’est encore proposée.

## Voir sans ouvrir l’application

- [Six places, vue de face](../artifacts/captures/macos-6-jour-face-last.png)
- [Douze places, vue de face](../artifacts/captures/macos-12-jour-face-last.png)
- [Corps visible vers le bas](../artifacts/captures/macos-6-jour-corps-bas-last.png)
- [Vidéo de rotation à 360°](../artifacts/captures/macos-6-sweep-final/camera-360.mp4)
- [Vidéo de la vue verticale](../artifacts/captures/macos-6-sweep-final/camera-vertical.mp4)

Les images et séquences proviennent du Player Unity. La lumière de jour, le sol et le feu sont provisoires. Le village médiéval, l’auberge et les ruelles relèvent du **plan 01-04**, puis les transitions jour/nuit du **01-05**. Ces plans n’ont pas été démarrés dans cette tranche.

## Sources et contrôles

Le personnage conserve la base GLB fournie, retravaillée dans Blender ; les sources originales restent intactes. Les sources de travail du personnage, du banc et du feu sont dans `art/blender/phase01/` ; les fichiers Blender lourds restent locaux et ne sont pas sauvegardés par Git.

La caméra, les sept effectifs, les menus, les clips importés et la scène ont des tests Unity verts. Le Player a été lancé sur Mac pour les captures ; les commandes F1, Tab/Entrée et Échap ont aussi été essayées dans son interface. La souris et le pavé tactile physiques restent à éprouver par le créateur. Le premier paquet Windows a été construit au plan 01-01 ; le test sur un vrai PC Windows et la recette complète relèvent du plan 01-06.

La direction du regard est contrôlée par les tests des os ; la comparaison visuelle externe gauche/centre/droite reste à reprendre, les captures ayant été prises trop tôt.

Le [compte rendu 01-03](../.planning/phases/01-prendre-place-autour-du-feu/01-03-SUMMARY.md) référence les builds et preuves exactes. L’avis artistique du créateur reste attendu : cette livraison n’est pas une approbation du personnage ou du décor final.
