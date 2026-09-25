# Premier essai Blender — personnage autour du feu

25 septembre 2026. Étude originale des volumes et de la pose, issue de la direction visuelle approuvée. **Ce n'est pas encore un personnage prêt pour le jeu.**

- [Ouvrir la scène modifiable](campfire-study-v01.blend)
- [Voir le rendu Blender](campfire-study-v01.png)
- [Référence de conception et provenance](../../../docs/art/concepts/01-personnage-et-feu-prompt.md)

## Contenu et modification

La collection `Character_Villager` contient le personnage assis, ses vêtements et ses détails. La collection `Environment_Campfire` contient le banc, le feu, les pierres, le sol et la maison. Les objets et matériaux sont nommés et restent modifiables dans Blender. Les matériaux utilisent des couleurs et motifs procéduraux créés pour le projet ; aucun modèle, texture photographique ou HDRI externe n'est importé.

La scène contient une caméra et quatre lumières. Le rendu est calculé avec Cycles ; son apparence n'a pas été reproduite ni vérifiée dans Unity. La planche de concept est une image générée de référence, elle n'est utilisée ni comme maillage ni comme texture.

Les trois scripts sources sont conservés dans `tools/blender/` et également intégrés comme blocs de texte `Source_*` dans le fichier Blender. Le [manifeste](manifest.json) enregistre leurs empreintes et la version de Blender utilisée.

## Reconstruction

Depuis la racine du dépôt, sur cette machine :

```sh
/Applications/Blender.app/Contents/MacOS/Blender --background --factory-startup --python tools/blender/build_campfire_study.py --
```

Ajouter `--draft` pour un aperçu rapide ; `--skip-render` pour enregistrer seulement la scène. Utiliser `--output-dir /chemin/vers/un/nouveau/dossier` pour conserver une version modifiée manuellement : **relancer le script dans le dossier par défaut reconstruit et remplace le fichier `.blend` de cet essai.**

## Limites et suite

Le personnage est construit directement en position assise. Il ne possède pas encore de squelette, de poids d'animation, de topologie optimisée ou de textures UV de production. Les matériaux procéduraux Blender devront être adaptés ou cuits en textures pour Unity. Le feu est une forme fixe éclairée, sans simulation ni animation.

La prochaine retouche porte sur le visage, les cheveux, les plis des vêtements et le feu pour se rapprocher du concept. La préparation au jeu viendra après les retours artistiques. Cet essai n'achève aucune phase de développement Unity.

## Vérification réalisée

Scène générée et rendue avec Blender 5.2.2 LTS, puis fichier `.blend` rouvert en mode sans interface. Collections, caméra, sources embarquées et empreintes du manifeste vérifiées ; aucune bibliothèque liée ni texture image externe. Rendu Cycles 1600 × 1300 inspecté visuellement. Aucun test d'import Unity à ce stade.
