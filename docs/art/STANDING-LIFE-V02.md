# Personnage debout v02 — bras et rotations

## Retour et périmètre autorisé

Le créateur trouve v01 en progrès mais les bras fixes et écartés évoquent un bodybuilder. Les petits pas sont utiles mais restent mécaniques. Après une recherche sans modification, il autorise l'application autonome des conseils : posture relâchée, asymétrie, réactions des bras, transfert de poids puis pas, et véritables animations Blender de rotation.

Référence permanente : `docs/REFERENCE-LOUPGAROU.md`, puis `docs/reference-plugin/04-visibilite-chats-et-interactions.md` §§1–2 et5. Préserver emplacement logique fixe, liberté du regard et informations autorisées par destinataire. Les mouvements sont une adaptation visuelle Unity, jamais une nouvelle mécanique du plugin. Démo hors ligne distincte ; pas de conversion du multijoueur dans cette passe.

## Recherche appliquée

- [Animation Mentor — contraste des poses](https://www.animationmentor.com/blog/why-your-animation-needs-contrast-part-1-posing/) : éviter la symétrie rigide, exprimer l'appui dans la posture. Application : bras proches du corps, mains légèrement différentes et repos asymétrique.
- [Animation Mentor — overlap et follow-through](https://www.animationmentor.com/blog/follow-through-and-overlapping-action-the-12-basic-principles-of-animation/) : masses qui ne démarrent ni ne s'arrêtent ensemble. Application : bras et poignets réagissent à la rotation avec un décalage contrôlé.
- [Wayne Gilbert — poids et équilibre](https://www.animationmentor.com/blog/how-to-create-believable-weight-in-animation/) : poids transféré vers l'appui avant de libérer l'autre pied. Application : préparation du bassin, transfert, pas, réception et retour au repos.
- [SideFX — foot planting](https://www.sidefx.com/docs/houdini/crowds/footplanting) : contacts identifiés dans l'animation et verrouillage pendant l'appui. Application : plages de contact issues des clips ; correction géométrique Unity pour conserver les appuis.

Ces recommandations ne constituent pas une preuve de qualité du résultat. Contrôler la vraie démo et son film, notamment les bras, coudes et pieds au cours des rotations.

## Architecture de cette itération

Source Blender v02 séparée ; source v01 conservée. Idle22s et quatre clips de rotation45°/90°, gauche/droite, avec appuis et équilibre animés dans Blender. La racine logique ne bouge pas ; les clips tournent les os. Chaque dernier état correspond au repos initial tourné de l'angle exact, ce qui permet de réorienter la racine visuelle sans saut. Unity lit les clips et leur chronologie de contacts sur une même horloge, ajoute le regard et corrige les appuis.

La caméra ne reçoit pas la respiration ni les oscillations du bassin. Les autres avatars de la démo ont un regard scénarisé, pas des intentions de joueurs connectés. Le décor, feu, interface et règles restent ceux du prototype précédent.

## Vérifications attendues

- Tests sur vrais prefabs : pose des bras ; fin des quatre clips compatible avec le repos tourné ; petit regard sans pas ; appuis pendant grands regards ; stabilité au bouclage.
- Film Player comparable à v01, même cadrage et mêmes changements de direction.
- Compilation et archive Mac Apple Silicon, pas de prétendue validation Intel/Windows.
- Avis esthétique du créateur distinct des contrôles automatiques.

## Corrections pendant la vérification

La première importation a révélé un nom de prise FBX basé sur l'objet ; l'importeur impose désormais les noms d'états attendus. Les premiers tests Unity ont ensuite trouvé un sens de lacet inversé par l'export et une jambe trop tendue pendant le transfert. Les clips corrigés inversent le lacet Blender pour conserver le sens Unity annoncé, et ajoutent une descente du bassin pendant l'appui. Après correction, les cinq tests passent (`artifacts/tests/20260928T122023Z-5aee7588/results.xml`). Une dernière variation de repos est préparée après ces tests ; cette version intermédiaire ne vaut donc pas validation du livrable final.

## Livraison finale locale

- Cinq tests PlayMode réussis sur les derniers assets : `artifacts/tests/20260928T122551Z-f40d1881/results.xml`. La mesure du repos compare désormais l'excursion complète de chaque main (plus de1cm), plutôt que son seul écart à la pose médiane initiale. Contrôles de pose, boucle et raccord des quatre clips, petit regard sans pas, appuis et stabilité inclus. Ils ne prouvent pas l'approbation esthétique.
- Build Mac Apple Silicon : `artifacts/builds/20260928T122634Z-76926c8f/macos`. Compilation réussie, paquet signé localement vérifié par le script de build. ZIP `artifacts/release/standing-demo-mac-v02/Demo-personnages-debout-v02-Mac.zip`, intégrité testée avec unzip.
- Film Unity réel36s/24fps : `artifacts/art/standing-life-v02/player/personnage-debout.mp4`. Images0,180,250,370,530,760 inspectées : bras plus bas et rapprochés, pose de profil pendant le pas, dos et vue collective. Comparaison synchronisée au même scénario/cadrage avec v01 (avant à gauche, v02 à droite) : `artifacts/art/standing-life-v02/player/comparaison-avant-apres.mp4`.
- Mesure du film :12pas ; erreur maximale cheville/cible0,000002m. Ce contrôle ne mesure pas les semelles contre chaque pierre, ni le naturel perçu. Le prototype utilise encore le niveau de référence pour les pieds.
- Manifeste SHA-256 de609fichiers Unity incluant sources non suivies : `artifacts/art/standing-life-v02/source-files.json`.
- Source modifiable : `art/blender/standing-life-v02/character-standing-life-v02.blend`. Idle22s ; rotations45° en1,4167s et90° en1,6667s. Amplitude du bassin au repos1,2cm, réactions asymétriques des mains et préparation d'appui avec abaissement du bassin pendant le virage.

Le parcours principal multijoueur reste inchangé ; cette démo autonome démarre via le symbole `WEREWOLF_STANDING_DEMO`. Décompresser et ouvrir `WerewolfPhase01.app`, regarder à la souris ; F1 conserve les réglages existants. Les regards des autres avatars sont scénarisés. Pas de nouveaux gestes vocaux/faciaux ni déplacement libre. Référence04§5 : ancre fixe contrôlée ; §§1–2 : aucun nouveau canal privé ou comportement de rôle. Validation esthétique du créateur attendue ; aucune phase supplémentaire clôturée.
