# Prototype debout — 28 septembre 2026

## Demande approuvée

Le créateur préfère abandonner l'essai assis. Il approuve trois comportements : tête puis épaules/bassin accompagnent le regard ; pieds replacés avec de petits pas ; respiration et transferts de poids au repos. Produire une démonstration distincte, puis recueillir son avis. Aucun résultat n'est présumé parfait ou artistiquement validé.

## Référence fonctionnelle

`docs/REFERENCE-LOUPGAROU.md`, puis `docs/reference-plugin/04-visibilite-chats-et-interactions.md` §5 : position logique fixe et rotation permise. §§1–2 : respect des informations autorisées par destinataire. La station debout et son animation sont une adaptation Unity. Le prototype est hors ligne ; il n'implémente aucune nouvelle règle ni information de rôle. Les anciennes variantes assises et le parcours multijoueur restent disponibles.

## Réalisation

- Source Blender séparée : `art/blender/standing-life-v01/character-standing-life.blend`, issue du personnage fourni et du squelette v02. UV, textures et poids conservés.
- Animation `IdleStanding` de22s, bouclée : respiration, léger déport du bassin, bras détendus. Genoux légèrement fléchis pour laisser de la marge au maintien des appuis.
- `StandingMotion` conserve l'ancre logique, oriente progressivement le haut du corps et replace un pied à la fois. Petits regards sans déplacement des pieds ; seuil34° et délai160ms avant le début d'une paire de pas. Réorientation maximale52° par paire ; chaque pas dure380ms avec levée de5,5cm. Les angles restants sont répartis sur le haut du corps, limités pendant que les pieds rattrapent la direction.
- La position et la rotation du pied porteur sont gardées dans le repère de la station. Résolution géométrique à deux os pour les jambes après l'animation. Aucun mouvement de caméra ajouté par la respiration.
- Caméra du joueur à hauteur debout ; corps local filtré pour ne pas afficher l'intérieur du visage. Bancs masqués seulement dans cette démo.
- Compilation dédiée `python3 tools/unity/build.py --target macos --standing-demo`. Le symbole ne modifie pas les réglages permanents du projet. La démo ouvre directement le cercle, avec les réglages F1 déjà existants.

## Observation et limites

Les autres avatars de la démo suivent des directions de regard scénarisées, décalées entre personnages, pour rendre leurs pas observables sans six joueurs connectés. Le corps local suit la souris. Ce comportement scénarisé n'est pas une intention sociale réelle ni une intégration au réseau. Le film utilise des changements de regard contrôlés : petit angle, grand angle, inversion, demi-tour, retour au centre.

Les pieds restent sur le niveau de référence de la place ; ce prototype n'est pas un système de marche libre ni un solveur de terrain accidenté. Les animations faciales et les gestes vocaux ne font pas partie de cette passe. La vidéo et la démo servent à choisir la direction artistique avant son intégration aux parties réelles.

## Livraison et vérification locale

- Build Mac Apple Silicon : `artifacts/builds/20260928T120020Z-2001bd73/macos`, compilation réussie. Archive distribuable : `artifacts/release/standing-demo-mac/Demo-personnages-debout-Mac.zip`.
- Film réel Unity, 36 secondes à 24 images/s : `artifacts/art/standing-life-v01/player/personnage-debout.mp4`. Les images 0,180,270,360,530,760 ont été inspectées : petit regard, profil, rotation, dos et plan de groupe. Aucun banc dans ce prototype ; modèle et village préservés.
- Trois tests PlayMode réussis : `artifacts/tests/20260928T115654Z-0a7d6ce3/results.xml`. Vérifient petits regards sans pas, ancre fixe, un seul pied levé, stabilité du pied porteur, réorientation et continuité au bouclage. Une accumulation de rotation sur les courbes constantes du cou/tête a été trouvée puis corrigée avant compilation.
- Mesure pendant le film :18pas, écart maximal cheville/cible0,000001m. Cela valide le solveur géométrique, pas une adhérence parfaite à chaque pierre du décor ni le naturel perçu.
- Empreintes des597fichiers sources Unity (y compris nouveaux fichiers) : `artifacts/art/standing-life-v01/source-files.json`.
- Référence04 §5 : ancre fixe vérifiée par les tests ; rotation et animation sont cosmétiques. §§1–2 : aucun nouveau chemin réseau ni information privée dans cette démo hors ligne. L'intégration aux parties réelles et la recette esthétique restent à faire après retour du créateur.

### Utilisation

Décompresser le ZIP et ouvrir `WerewolfPhase01.app`. La démo démarre directement dans le cercle debout. La souris oriente le regard ; F1 affiche les réglages existants de prévisualisation. Les autres personnages tournent selon un scénario de démonstration ; ce ne sont pas des joueurs connectés. Cette compilation est pour Mac Apple Silicon, sans validation Intel ou Windows de cette variante.
