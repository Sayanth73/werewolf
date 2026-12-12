> **Décision prioritaire du 28 septembre 2026 :** obligation Apple Design retirée pour tous les agents. Les mentions de ce skill ci-dessous sont historiques et ne doivent plus être exécutées. Les maquettes validées priment sur les anciens choix de style ; voir `.planning/DECISION-REFERENCE-VISUELLE-2026-09-28.md`.

# Partie complète filmée — démonstration automatisée

Demande du 28 septembre 2026 : regarder une partie du début à la fin sans aucune intervention du créateur.

Une fenêtre du vrai Player Mac, six participants locaux : un joueur graphique piloté et cinq sessions TLS automatisées. Composition parmi les cinq rôles intégrés. Vue du joueur Voyante, avec les permissions ordinaires : les tours privés des autres rôles ne deviennent pas visibles pour la caméra. Les choix sont scénarisés pour présenter un cycle complet et une victoire ; ce n'est pas une intelligence artificielle stratégique ni une partie humaine.

Référence permanente : `docs/REFERENCE-LOUPGAROU.md`, `docs/reference-plugin/01-cycle-votes-et-victoire.md` §§1–5 (attribution, nuit, aube, capitaine, vote, victoire) et `docs/reference-plugin/04-visibilite-chats-et-interactions.md` §§1–2,5 (vue privée, choix dans la scène). Les commandes passent par le moteur et les sessions du jeu ; seule l'horloge QA est avancée pour raccourcir les attentes. Aucun changement des délais d'une partie normale.

Apple Design lu pour l'examen de l'interface existante, notamment hiérarchie, retours immédiats et typographie §15. Aucun nouvel écran ajouté. Contrôle visuel des étapes filmées ; cette vidéo ne remplace pas une recette complète 100/150 % ni une validation humaine du multijoueur.

La vidéo est encodée à partir des images réellement rendues, avec leurs intervalles de temps mesurés. Pas de capture du bureau ni du microphone, pas de discussion humaine simulée. Enregistrement sans audio.

Reproduction : `python3 tools/unity/film_match.py --build-dir <build>/macos --output-dir artifacts/movies/<nouvelle-prise>` ; le Player reçoit `--qa-game --qa-match-movie --qa-movie-dir`. Le mode est opt-in et absent du parcours normal.

## Livraison vérifiée

- Player Mac `artifacts/builds/20260928T063615Z-a8a5ca6e/macos/`, compilation réussie.
- Film `artifacts/movies/20260928-partie-complete-v2/partie-complete.mp4` : 1 min 55 s, H.264 1280×720, 15 images/s, environ 15,8 Mo. 1607 images sources horodatées ; intervalle maximal 78 ms, temps réel conservé à l'encodage.
- `result.json` : Passed, Village, six participants, cinq pairs TLS ; consultation, soin de première nuit, élection, vote éliminatoire, poison de seconde nuit, permissions privées et verdict convergent vérifiés.
- Images effectivement examinées : accueil, carte Voyante, résultat privé, vote avec compteur 6/6 au-dessus de la cible, victoire lisible pendant neuf secondes. Aucun changement de police, de disposition ou de règle pour le film.
- Première prise incomplète conservée à part : attente QA corrigée pour les transitions de phase sans changement de numéro de tour. Elle n'est pas présentée comme la vidéo complète.
- Horloge de démonstration raccourcie, choix prédéterminés, absence de conversations et d'audio. Le timer visible peut atteindre zéro pendant une pause de présentation avant l'avancement QA. Les autres rôles agissent par commandes autorisées ; leur UI privée n'est pas filmée depuis la place de la Voyante. Pas de prétention à une partie humaine, un test Internet, Windows ou une revue de toutes les interfaces à 150 %.

Référence plugin01 §§1–5 et plugin04 §§1–2,5 : parcours jusqu'au verdict, droits de vue inchangés, compteurs dans la scène. Le feu v22 validé par le créateur est conservé. Aucun autre jalon GSD clos par cette capture.
