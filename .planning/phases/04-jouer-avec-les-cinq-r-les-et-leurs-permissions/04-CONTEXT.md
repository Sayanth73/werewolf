# Phase 4 — Cinq rôles et permissions

**Gathered:** 2026-09-26
**Status:** Decisions ready; implementation planning after phase 3 delivery
**Mode:** Choix d’agent sous délégation autonome explicite 2–5, sans prétendre à une validation personnelle du créateur.

<domain>
## Phase Boundary
Étendre la partie existante avec Voyante, Sorcière et Petite Fille ; choix de composition, canaux et vue par destinataire. Exigences LOBBY-05, ROLE-03/04/05, TEXT-02, SCENE-02 et SECRET-02. Conserver règles de phase3, réseau de phase2 et assets actuels. Aucun nouveau rôle, transformation artistique ni voix avant phase5.
</domain>
<decisions>
## Implementation Decisions

### D-01 — Compositions autorisées
- Host choisit les effectifs des cinq types avant lancement : total égal aux 6–12 connectés, au moins un Loup, au moins un membre du camp Village ; Villageois et Loups multiplicité libre dans cette borne, Voyante/Sorcière/Petite Fille chacune 0 ou1. Ne pas obliger la présence des cinq types.
- Preset agent « Cinq rôles » : 2 Loups pour6–8, 3 pour9–12 ; une Voyante, une Sorcière, une Petite Fille ; reste Villageois. Preset « Villageois et Loups » conserve phase3. Équilibre à éprouver humainement, pas garanti par l’agent.
- Composition modifiée invalide reste éditable, avec total et motif, mais autorité refuse lancement. Arrivée/départ : preset suit l’effectif ; composition personnalisée reste visible à corriger, jamais altérée silencieusement. Options figées au lancement.

### D-02 — Ordre et pouvoirs
- Conserver machine et échéances de phase3 ; ordre nocturne : Voyante15s → Loups30s → Sorcière30s. Transitions3s entre tours présents. Sauter les rôles absents/morts, Villageois et Petite Fille n’ont jamais de tour individuel.
- Voyante : un autre vivant, résultat privé du rôle porté, même cible possible aux nuits suivantes ; une seule sélection réussie par nuit. Sans choix à expiration, aucun résultat. Validation côté autorité y compris échéance, mort, doublon et cible.
- Sorcière : une potion de vie et une de mort pour toute la partie, au plus une potion par nuit, ou passer. Vie vise l’unique victime loup en attente ; absence de victime rend vie indisponible sans consommation. Mort vise tout vivant, soi compris. Une Sorcière condamnée par les loups conserve son tour avant aube et peut se sauver, tuer ou passer.
- Correction agent explicite des anomalies : la vie ne se consomme pas sur un marqueur sans vraie attaque ; la mort refusée sur une cible déjà condamnée ne consomme rien et permet un autre choix avant échéance. Aucun effet double sur commandes répétées. L’autorité valide et consomme atomiquement ; les choix concurrents n’utilisent jamais deux potions la même nuit.
- Une victime ne meurt qu’une fois à l’aube après les pouvoirs. Sauver retire seulement l’attaque loup de cette cible. Résolution atomique avant calcul de victoire, dont égalité si les derniers représentants disparaissent ensemble. Pas de nouvelle protection inventée.

### D-03 — Petite Fille et texte
- Petite Fille vivante lit uniquement les messages textuels des loups pendant leur tour, sans droit d’écriture, sans identité réelle, sans votes/compteurs/cibles/annonces privés. Elle ne se réveille pas visuellement.
- Construire le message anonymisé côté hôte : champs livrés limités au canal autorisé, texte, pseudonyme opaque et ordre d’affichage. Aucun PlayerId, siège, vrai pseudo, rôle d’auteur ou métadonnée cachée qui permet de reconstruire l’identité. Les loups reçoivent leur projection normale.
- Pseudonymes agent stables par partie (par exemple « Murmure1 »…« Murmure11 »), associés à un ordre secret tiré, sans relation avec siège/ordre d’arrivée. Tous les effectifs autorisés supportés, pas tableau limité à9. Le texte libre peut volontairement dévoiler un nom : limite sociale conforme au projet, pas réécriture/censure des propos.
- Droits recalculés à chaque envoi et transition ; aucun abonnement durable qui survit au tour ou à la mort. Historique privé déjà reçu peut rester consultable par son destinataire, mais aucune nouvelle information après révocation. Aucun historique loup brut réutilisé comme rattrapage pour Petite Fille.

### D-04 — Vue et secrets de mouvement
- Garder place/caméra fixes après mort. Le jour : vivants et morts voient les avatars vivants ; aucun avatar mort visible. Début de nuit : tous masquent les autres, morts compris. Pendant son tour, Voyante/Sorcière voient tous les vivants ; loups réveillés voient tous les vivants pendant le collectif. Les autres restent endormis ; Petite Fille n’a pas d’accès visuel spécial.
- Le rendu local traduit la permission reçue : masquer les avatars non autorisés et leurs indicateurs, ne pas simplement assombrir un maillage encore discernable. Serveur ne transmet pas leurs mouvements privés. Au changement de droit, purger les données de regard en attente et reprendre sur un état neutre/actuel autorisé, sans rejouer les mouvements de sélection secrets.
- Aucun effet réseau de sélection, son spatialisé, animation de bras, marqueur de cible ni saisie ne révèle auteur/cible d’un pouvoir à un destinataire non autorisé. Les annonces publiques du rôle appelé restent autorisées, sans nom du joueur actif. Pas de transformation publique des Loups ni visuel différenciant les cartes.
- Transition visuelle provisoire de3s vers nuit/jour, interruptible ; permission appliquée immédiatement à l’entrée du sommeil, avant que le fondu laisse entrevoir une action. Mouvement réduit : fondu court/static, pas déplacement caméra. Les échéances gardent les durées source ; le fondu ne rajoute pas de tour. Ciel/village final de phase1 reste différé.
- LocalBody et carte restent personnels ; la caméra ne suit aucune animation de tête. Aucun regard distant ne modifie la caméra locale. Mort n’ouvre pas une caméra libre.

### D-05 — Interface
- Skill apple-design obligatoire : tokens et composants phase2/3, clavier/focus, contraste/mouvement réduit et taille de texte. Composition : compteurs lisibles et total, presets identifiés ; action indisponible expliquée.
- Voyante : liste des autres vivants, retour privé, action unique. Sorcière : ressources restantes, victime loup connue d’elle seule, sauver/choisir une cible de mort/passer ; confirmation de potion précise, annulation revient au choix tant que rien n’est validé. Pas de consommation optimiste dans le client.
- Petite Fille : canal « Murmures » marqué « Lecture seule », pas de champ actif ; les canaux non autorisés ne montrent aucun extrait. Rôle carte pédagogique avec son pouvoir réel et ses délais, pas de jargon réseau.

### D-06 — Vérification
- Tests de presets6…12, personnalisations valides et invalides, édition arrivée/départ, randomisation respectant effectifs et choix hôte seul.
- Matrice sérialisée au moins Voyante/Loup/Sorcière/Petite Fille/Villageois/mort : propre rôle, connaissance loup, résultat Voyante, victime/potions, pseudonyme sans identité, bulletins, chats et angles. Contrôler snapshots ET événements immédiatement avant/après transitions et mort.
- Pouvoirs : invalides/hors tour/après délai/doublons/concurrence ; potions une fois, une par nuit, auto-cible, sauver soi, cible déjà condamnée, abstention/expiration ; aube sans mort double et victoire simultanée.
- Test d’un flux réseau réel avec les cinq types, résultat partagé ; deux Players Mac capturés avec permissions différentes. Les rôles des clients QA viennent du test et ne sont jamais exposés dans une API de triche au jeu normal. Preuves séparées de toute prétention à12 humains ou à Windows exécuté.
</decisions>
<canonical_refs>
AGENTS.md ; .planning/AUTONOMY.md ; .planning/PROJECT.md ; .planning/REQUIREMENTS.md ; docs/REFERENCE-LOUPGAROU.md ; docs/reference-plugin/02-roles-village-et-liens.md ; docs/reference-plugin/03-roles-loups-et-solitaires.md ; docs/reference-plugin/04-visibilite-chats-et-interactions.md ; .planning/research/FIVE-ROLE-RULES.md ; 03-CONTEXT.md ; 04-PERMISSION-MATRIX.md (matrice dérivée contrôlée, y compris successions). Analyse source épinglée, aucune copie de code ou assets plugin.
</canonical_refs>
<code_context>
Cadrage indépendant pendant phase2. Attendre livrables2/3 avant mapping et plans techniques. Réutiliser autorité, projections ciblées, tour/commandes, UI et tests déterministes existants ; aucun second moteur ni transport.
</code_context>
<deferred>
Vocal5 ; finitions village/ciel/rig et yeux indépendants après5 ; recette humaine6 ; rôles hors cinq, nouvelle transformation 3D, publication Steam plus tard.
</deferred>
