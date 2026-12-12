# Alma dans Unity · banc de contrôle isolé

Ce dossier prépare une vérification dans l’éditeur. Il n’atteste aucune exécution Unity, aucune mesure de performance, aucune intégration au jeu et aucune validation artistique.

## Référence du projet

Sources de Sayanth73/werewolf lues à la révision `acce16d4d8c1dce02bc5a783306f97c78be4bbb3`. Unity 6000.3.17f1, URP 17.3.0. Le manifeste du dépôt ne comporte aucun importeur GLB. Le script utilise le FBX natif de Unity et ne modifie aucun paquet.

Le chapitre 04 de la [référence du plugin](https://github.com/Sayanth73/werewolf/blob/acce16d4d8c1dce02bc5a783306f97c78be4bbb3/docs/reference-plugin/04-visibilite-chats-et-interactions.md), sections 2, 4 et 5, distingue la visibilité par destinataire, l’apparence et la sélection des votes. L’étude charge exclusivement des copies d’Alma dans une scène temporaire de l’éditeur. Il n’existe aucun envoi de geste, de rôle ou d’action de vote depuis ce code. Il ne lit aucun micro, n’active aucun salon et n’ouvre pas Campfire. Le contrôle de ces règles devra être rejoué lors du raccordement réel.

## Procédure après revue du modèle

1. Dans une copie de travail du projet Unity, créer `Assets/Editor/AlmaEssai/`. Y déposer `AlmaControle.cs`, une copie du personnage debout nommée `Debout.fbx` et, si disponible séparément, une copie assise nommée `Assise.fbx`. Utiliser des FBX exportés avec peau et animations, avec leurs textures si elles sont externes. Renommer un GLB ne le convertit pas.
2. Ouvrir le projet dans Unity 6000.3.17f1 sur un poste avec un périphérique graphique. Une fois l’import terminé, hors mode Play, choisir **Tools → Alma → Contrôle hors partie**. Les réglages d’import Generic avec clips et formes faciales sont appliqués exclusivement aux copies. Durant les captures, l’éditeur peut rester occupé plusieurs dizaines de secondes.
3. Lire la ligne `ALMA_RAPPORT` de la console et ouvrir le dossier daté sous `Library/AlmaEssai/`. Chaque modèle génère un rapport commun et six vues en PNG. Les avertissements d’échelle, les noms à adapter et les détails à l’écran restent à interpréter même si la commande ne lève aucune exception.
4. Pour retirer le banc, supprimer uniquement le dossier de copies `Assets/Editor/AlmaEssai/` via Unity. Les rapports sous `Library/AlmaEssai/` restent indépendants. Aucun prefab, contrôleur, réglage réseau ou scène de jeu n’est remplacé.

Exécution automatisée possible sur un poste équipé de l’éditeur et de sa licence. Fermer d’abord toute autre instance ouverte sur cette copie. La commande conserve le périphérique graphique.

```sh
"$UNITY" -batchmode -quit -projectPath "$PROJET_UNITY" \
  -executeMethod AlmaAtelier.AlmaControle.Run -logFile "$PWD/alma-controle.log"
```

## Ce que les contrôles mesurent

- Le script inspecte l’avatar Generic, les os, les déformations faciales et les clips importés. Il examine neuf instants par clip, les sommets des maillages déformés et la course maximale de MouthOpen quand elle existe. Un mouvement du corps peut contribuer au déplacement maximal. Le test ne mesure pas la justesse anatomique du visage.
- L’étendue verticale des rendus debout est comparée au repère de 1,735 m, chignon compris. La mesure utilise les sommets déformés au repos et les boîtes englobantes des accessoires rigides. Les accessoires peuvent fausser cette estimation. Aucun ajustement automatique d’échelle.
- Les vues reprennent les deux positions de `Unity/Assets/Scripts/Runtime/SeatedLifeEvidence.cs`, les rayons de `SeatLayout.cs` et l’emplacement comme origine. Les angles verticaux valent 42° et 60°. Le dispositif instancie 1, 6 puis 12 modèles, dont certains peuvent se trouver hors champ. Il utilise le clip dont le nom contient Vote, ou, à défaut, le premier par ordre alphabétique.
- Le débit mesuré dans la scène d’aperçu inclut l’échantillonnage des animations et la copie des pixels GPU vers CPU. Quatre images de chauffe précèdent vingt-quatre images chronométrées. La compression PNG est exclue. Les chiffres ne représentent pas les FPS d’un exécutable de jeu. Aucun parcours réseau, son, éclairage du village ou autre joueur humain n’est simulé.

## Points de raccordement à réexaminer

`AvatarExpression.cs` cherche une forme terminant par `MouthOpen` et pointe actuellement avec le bras droit. Alma désigne de la main gauche. Vérifier les axes et les noms d’os avant tout raccordement. `CharacterImportTests.cs` vérifie notamment le premier maillage pondéré du personnage historique, plus de 40 os, plus de 10 000 sommets, au moins cinq clips et les regards gauche et droit. L’inventaire du présent script agrège tous les maillages et ne remplace pas ce test. L’animation de pointage et le clic de ciblage sont deux événements distincts.
