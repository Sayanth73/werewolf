# Source de cadrage — LoupGarou

## Demande utilisateur conservée

Le créateur veut un jeu Unity de Loup-Garou 3D sur Windows et macOS, destiné à Steam. Les joueurs se voient autour d'une place ou d'un feu selon la phase. Il demande d'étudier toute la logique de `leomelki/LoupGarou`, cas particuliers compris, plutôt que de lui faire réexpliquer le plugin.

Il ajoute un chat vocal principal et des chats textuels avec des canaux dépendant des rôles. Les règles vocales principales, y compris après élimination, sont confirmées ci-dessous.

## Décisions confirmées pour la première version

- Parties privées entre amis, avec invitations et codes de salon (confirmé le 25 septembre 2026).
- Parties de **6 à 12 joueurs** pour la première version jouable (confirmé le 25 septembre 2026).
- Les salons publics ne sont pas nécessaires pour cette première version ; leur ajout ultérieur reste à décider.
- Le mécanisme technique des invitations reste à définir.
- Cinq types de rôles pour le premier jalon : Villageois, Loup-Garou, Voyante, Sorcière et Petite Fille, sélection approuvée le 25 septembre 2026 ; compositions exactes à préciser.
- Direction artistique confirmée le 25 septembre 2026 : médiéval stylisé, personnages expressifs, feu chaleureux et village mystérieux. Les références et détails sont à définir au début de la première phase, avant production des décors/personnages.
- Assets visuels originaux créés dans Blender à partir de zéro, sources modifiables conservées pour corrections avec le créateur ; pas de modèles de pack ni textures de banque dans le parcours retenu. Voir `../../docs/art/ASSET-WORKFLOW.md`.

### Caméra et placement (confirmé le 25 septembre 2026)

- Vue à la première personne, à la place de son personnage assis autour du feu.
- Le joueur peut regarder autour de lui, mais ne se déplace pas pendant la partie.
- La visibilité des autres personnages continue de dépendre de la phase et des droits du rôle, selon la référence du plugin.
- Cette décision concerne les joueurs en partie ; la caméra des spectateurs reste à préciser.

### Vocal et échanges secrets (confirmé le 25 septembre 2026)

- Le vocal principal reste ouvert aux joueurs vivants le jour **et la nuit**, y compris lorsque leur personnage dort.
- Cette continuité sert l'ambiance conviviale recherchée : plaisanteries et réactions pendant les actions nocturnes, sans isoler les joueurs.
- Les échanges secrets liés aux rôles passent par les canaux textuels autorisés, notamment pour préserver l'espionnage anonyme de la Petite Fille. Aucun vocal privé de meute n'est retenu dans ce fonctionnement.
- Le jeu ne révèle pas aux autres joueurs l'identité de celui qui effectue une action secrète par des sons, animations ou indicateurs non autorisés. Les révélations volontaires ou réactions dans le vocal commun restent possibles.
- Une option de salon « Couper le vocal pendant la nuit » permet aux groupes de choisir le silence nocturne. Elle est **désactivée par défaut**.

### Vocal après élimination et fin de partie (confirmé le 25 septembre 2026)

- Les joueurs éliminés continuent à entendre les vivants et à suivre la partie.
- Ils peuvent discuter entre eux dans un vocal réservé aux morts.
- Les vivants n'entendent pas le vocal des morts.
- À la fin de la partie, tous les joueurs se retrouvent dans le vocal commun.

## Référence durable

Lire [le point d'entrée fonctionnel](../../docs/REFERENCE-LOUPGAROU.md) puis ses chapitres ciblés.

Source épinglée : `8af24d1be5ae912a33c4508a68acf2b10d46928d`. Analyse statique, sans exécution Minecraft. Les anomalies doivent rester distinguées des règles souhaitées.

## État du processus

- GSD new-project, mode interactif : cadrage validé et document officiel créé le 25 septembre 2026 dans [PROJECT.md](../PROJECT.md).
- Le dépôt Git est initialisé.
- Cette étude est une recherche demandée explicitement pendant le cadrage ; les autres étapes de GSD ne sont pas automatiquement validées.
- Aucun jeu Unity, réseau ou service vocal n'est encore implémenté.
- L'utilisateur tient à avancer étape par étape et a signalé son inquiétude devant la durée de l'analyse : présenter les résultats concrets et limiter les nouvelles recherches aux questions nécessaires.
- `PROJECT-DRAFT.md` conserve le brouillon approuvé ; `../PROJECT.md` est désormais la référence à faire évoluer.
- Le réglage GSD équilibré est validé et enregistré dans `../config.json` : progression interactive, découpage standard, un plan à la fois, recherches ciblées, vérification des plans et livrables. La répartition Astra/Sol est conservée ; les profils globaux automatiques ne s'appliquent pas à ce projet.
- La recherche générale supplémentaire est différée au profit de recherches ciblées lors des décisions techniques. Le premier jalon est approuvé ; `../REQUIREMENTS.md` et `../ROADMAP.md` proposent 39 exigences réparties en six phases, à relire avant développement.
- Le créateur a choisi la DA médiévale stylisée pendant cette préparation. Prochaine étape : revue de la proposition de feuille de route, puis discussion de la phase 1 avec références visuelles et décisions techniques ciblées. Ne pas recommencer l'interrogatoire sur les règles déjà documentées.
