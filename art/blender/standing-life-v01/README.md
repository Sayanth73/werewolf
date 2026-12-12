# Villageois debout v01

Source : `../personnage-rig-v02/personnage-squelette-complet.blend`. La source n'a pas été écrasée. Maillage, UV, poids de peau et textures du prototype fourni sont conservés ; seul le rig est posé et animé.

`tools/blender/build_standing_life.py` crée `character-standing-life.blend`, le FBX `Unity/Assets/Art/Exports/StandingCharacter/character-standing.fbx` et les vues `front.png`, `side.png`, `quarter.png`. Exécuter Blender en tâche de fond avec `--disable-autoexec`.

L'unique action `IdleStanding` dure 22 s à 24 images/s. Les images 1 et 529 coïncident. Le bassin est abaissé de 1,8 cm pour laisser les genoux fléchis ; les chevilles restent à (±0,14, 0, 0,115) m, avec semelles près de z=0. Les relevés sont dans `pose-samples.json`. La respiration bouge la poitrine d'environ 0,4° et le bassin verticalement de ±3 mm ; aucun déplacement de racine n'est animé. L'avant est -Y dans Blender ; export FBX `axis_forward=-Z`, `axis_up=Y`, comme le personnage assis.

L'importeur `StandingLifeImport.Integrate()` produit les deux prefabs `Resources/StandingVillager` et `Resources/StandingBody`, le contrôleur et le maillage local filtré. Il réutilise `Villageois fourni - URP.mat` et coupe le root motion. Le runtime reste responsable de l'orientation, des petits pas, du contact au sol et des droits de visibilité.

Référence de comportement : `docs/REFERENCE-LOUPGAROU.md`, chapitre 04 ; `docs/reference-plugin/04-visibilite-chats-et-interactions.md` §§1–2 (visibilité par destinataire, sans indice de rôle) et §5 (place fixe, rotations permises). Vérification : vues Blender avant/profil/trois-quarts et échantillons de contact ; intégration visuelle Unity et confidentialité à contrôler par l'équipe runtime.
