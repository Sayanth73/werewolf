# Villageois debout — squelette et regard v02

Prototype de rig sur le GLB fourni par le créateur. Le modèle importé conserve son
apparence et ses textures ; ce fichier n'est ni un personnage entièrement modelé
à partir de zéro, ni un asset final validé pour Unity.

## Utilisation

Dans la session Blender préparée par Codex, ouvrir la barre latérale avec `N`, puis
l'onglet **Villageois**.

- **Gauche / Centre / Droite** : essayer l'orientation de la tête.
- **Choisir la cible du regard**, puis `G` : déplacer la cible. `G`, puis `X`
  déplace horizontalement ; `G`, puis `Z` ajuste la hauteur.
- **Suivi de la cible** : doser la rotation (0 = tête centrée, 1 = suivi complet).
- **Bras : IK** / **Jambes : IK** : activer les poignées des mains ou des pieds,
  sélectionner la commande correspondante, puis la déplacer avec `G`.
- Les commandes des coudes et genoux orientent la flexion des membres.
- Les autres os du corps et les phalanges se tournent en mode Pose avec `R`.
- **Revenir debout, au repos** : remettre la pose neutre.

Le panneau est enregistré pour la session courante. Après un redémarrage de Blender,
les os et les contraintes fonctionnent toujours. Pour retrouver ce panneau,
exécuter une fois le texte intégré `Commandes_Villageois.py` depuis l'éditeur de
texte de Blender. Aucun lancement automatique de scripts n'est activé.

## Contenu et vérification

- 65 os : 53 de déformation et 12 de commande/mécanisme.
- 30 os de doigts (3 par doigt), bassin, colonne, épaules, bras, mains, jambes,
  pieds et avant-pieds.
- Mouvement du regard réparti entre la base du cou, le cou et la tête.
- Limites de rotation visées : environ 75° horizontalement et 30° verticalement.
- Maillage original de 867 355 sommets ; version allégée conservée et masquée.
- Poids normalisés, au plus 4 influences par sommet, aucun sommet non pondéré.
- Pose debout préservée ; rotations du regard et atteinte des cibles IK contrôlées
  dans les rapports JSON et par des rendus réels du maillage.

Les yeux sont intégrés au visage : **pas encore de globes oculaires indépendants,
de clignement ou d'animation faciale**. La cible oriente actuellement la tête et le
cou. Les fortes flexions de bras montrent encore des étirements du gilet aux
épaules : les commandes des articulations fonctionnent, mais la pondération des
vêtements reste à affiner avant des animations finales. Le fichier reste une source Blender lourde ; la préparation d'un rig exporté
et animé dans Unity est une étape distincte.

## Fichiers

- `personnage-squelette-complet.blend` : personnage et rig autonomes.
- `personnage-squelette-complet-live.blend` : session préparée dans Blender, avec
  les scènes précédentes conservées.
- `session-avant-rig.blend` : sauvegarde de la session initiale.
- `rig-report.json` : comptage des os, pondération et stabilité de la pose.
- `movement-checks.json` : mesures des mouvements tête/cou et cibles IK.
- `ik-review/` : contrôle séparé des chaînes de bras et de jambes.
- `regard-centre.png`, `regard-gauche.png`, `regard-droite.png` : vues de contrôle.
- `apercu-regard.mp4` : démonstration rendue depuis le modèle articulé.

Sources reproductibles : `tools/blender/build_villager_rig_v2.py`,
`villager_hand_rig.py`, `villager_rig_controls.py`, `check_villager_rig_v2.py`,
`check_villager_ik_v2.py` et `render_villager_gaze_demo.py`.
