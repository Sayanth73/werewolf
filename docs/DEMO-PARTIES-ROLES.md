# Parties complètes — Loup-Garou et Sorcière

Demande du créateur : voir une partie entière depuis chacun de ces deux rôles. Captures du vrai Player Mac et six participants TLS locaux automatisés, sans changement des règles. L'horloge QA abrège les attentes ; pas de piste audio. La caméra reste celle du participant et vise ses cibles.

## Référence

Lire `docs/REFERENCE-LOUPGAROU.md` et les passages :
- `docs/reference-plugin/01-cycle-votes-et-victoire.md` §§2–5 : cycle, votes, capitaine, résolution et victoire.
- `02-roles-village-et-liens.md`, Sorcière : sauver la victime des loups, une potion par tour, mort sur un vivant.
- `03-roles-loups-et-solitaires.md` §2 : vote collectif nocturne, chat privé, informations entre alliés.
- `04-visibilite-chats-et-interactions.md` §§1–5 : seules les informations projetées pour le participant filmé sont affichées.
- `.planning/DECISION-SORCIERE-ACTION-DIRECTE.md` : potion puis ciblage direct, pas de confirmation.

## Scénario

Six participants : Villageois, deux Loups, Voyante, Sorcière, Petite Fille. Première nuit : consultation de la Voyante, vote des loups, vie utilisée. Premier jour : élection du capitaine, élimination d'un loup. Deuxième nuit : potion de mort sur le dernier loup, victoire du Village. Le Loup filmé survit au vote diurne puis perd avec son camp ; la Sorcière filmée utilise elle-même les deux potions dans ses tours respectifs. Les actions des autres joueurs sont scénarisées et ne constituent pas une IA stratégique.

## Sources et contrôles

`tools/unity/film_match.py --role wolf|witch` et `GameEvidenceMovie.cs`. Build final `20260928T213354Z-5079619e`. Correction de hauteur limitée à la caméra QA : ne pas additionner les 1,48 m du pivot historique et les 1,63 m de la caméra debout.

Sorcière : `artifacts/art/role-movies-v01/witch-retry/partie-complete.mp4`, 117,895 secondes, 1651 images. `result.json` Passed ; consultation, soin première nuit, élection, vote, poison deuxième nuit et convergence du résultat vérifiés. Images potions et résultat inspectées. Écart maximal entre images 0,088 seconde.

Loup : capture finale dans `artifacts/art/role-movies-v01/wolf-final/` ; consulter son `result.json` et `video.json` pour validation et durée.

Les premières tentatives `witch`, `wolf`, `witch-final` sont invalides et non livrées : gel graphique, coupures TLS et absence de rendu. Le créateur a confirmé puis levé le verrouillage du Mac ; les reprises utilisent des dossiers neufs. Ne pas confondre ces échecs d'environnement avec une validation des premières captures.

Aucune nouvelle interface créée ; rendu existant conservé. Ces vidéos présentent l'état du jeu, sans prétendre à une approbation artistique ni à une recette multijoueur humaine.

Validation finale Loup : `result.json` Passed, échange privé Loup, vote par visée, deux nuits et résultat convergent sur les six sessions. Vidéo 117,046 secondes, 1639 images, écart maximal 0,093 seconde. Images du vote nocturne et du résultat inspectées. Les deux MP4 sont encodés en H.264 1280×720, 15 images/s, sans piste audio.
