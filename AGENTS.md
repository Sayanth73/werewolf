# Consignes du dépôt

## Règles prioritaires communes — obligatoires à chaque étape

**Consigne explicite du créateur, 26 septembre 2026. Ces règles s’appliquent à tout le monde : agent principal, orchestrateur, planificateur, exécutant, relecteur, agent et sous-agent, quels que soient le modèle, la phase et la taille de la tâche. Lire ce fichier au début de toute mission.**

### 1. Le plugin est la référence de fonctionnement permanente

- Avant chaque étape, question de fonctionnement, décision, plan, implémentation, modification, correction, test ou revue, consulter `docs/REFERENCE-LOUPGAROU.md` puis relire le passage pertinent dans `docs/reference-plugin/`. Cette obligation ne se limite pas au cadrage initial d’une phase.
- Partir du comportement documenté du plugin : règles, interactions dans la scène, votes, rôles, délais, visibilité, informations privées, canaux et cas limites. Ne pas le remplacer par une variante générique du Loup-Garou ou une préférence de l’agent. Ne pas demander au créateur de réexpliquer ce que la référence décrit déjà.
- Indiquer dans chaque tâche, plan et compte rendu le **fichier et la section de référence**, le comportement à préserver et la vérification correspondante. Pour une modification purement technique ou visuelle, identifier le comportement du plugin qu’elle doit conserver.
- Si le document ne répond pas, consulter les sources épinglées qu’il référence avant de conclure. Distinguer explicitement un point non documenté, une anomalie du plugin et une adaptation Unity ; ne jamais présenter une invention comme le fonctionnement du plugin. Les choix expressément demandés par le créateur, dont Unity et le vocal intégré, restent identifiés comme tels.
- Les anciens choix de l’agent, plans et implémentations qui contredisent cette consigne doivent être corrigés. Le style de l’interface ne justifie aucune modification silencieuse de la mécanique de jeu.

### 2. Apple Design est obligatoire pour tout travail visuel ou d’interface

- Pour toute discussion, conception, planification, implémentation, modification, correction ou revue de design graphique, de présentation visuelle ou d’interface, **lire et appliquer** `/Users/sayanth/.agents/skills/apple-design/SKILL.md`. Chaque agent ou sous-agent concerné doit le lire lui-même avant ce travail ; la lecture par l’orchestrateur ne suffit pas.
- Cela inclut menus, accueil, salons, invitations, réglages, pause, cartes de rôle, HUD, réticules, ciblage, compteurs au-dessus des personnages, chats, vocal, notifications, résultats, typographie, couleurs, icônes, espacements et transitions. Un prototype, une correction rapide ou une phase dite technique ne constitue pas une exception.
- Traduire réellement les principes du skill dans le résultat : hiérarchie claire, typographie soignée, espaces cohérents, lisibilité, retours immédiats, transitions interruptibles, navigation et accessibilité. Adapter à Unity, au clavier/souris Windows/macOS et à la DA médiévale stylisée du projet.
- **Mentionner le skill dans un document ne vaut pas application.** Inspecter le rendu réel dans le jeu, notamment à 100 % et 150 % de texte, vérifier les interactions et corriger les écarts avant de présenter une interface comme vérifiée. Des tests fonctionnels verts ne constituent ni une revue visuelle ni l’approbation esthétique du créateur.

### 3. Transmission et contrôle à chaque délégation

- Chaque mission déléguée doit imposer la lecture de cet `AGENTS.md`, donner les passages pertinents de la référence du plugin et rappeler l’obligation Apple Design dès qu’elle touche au visuel ou à l’interface. Un sous-agent transmet les mêmes obligations à ses propres sous-agents.
- Chaque étape GSD et chaque revue vérifient ces deux points : **conformité au passage du plugin cité** et, pour le visuel/l’interface, **application observable d’Apple Design**. Une étape ne peut être déclarée terminée sur la seule base de l’existence du code ou d’une citation du skill.
- Ces obligations sont permanentes pour la suite du projet. Les plans existants doivent les respecter même s’ils ont été écrits avant ce rappel.
- Dans ce checkout partagé, une seule personne/agent à la fois utilise l’index Git (`add`, `commit`, `amend`). L’orchestrateur attribue puis récupère explicitement ce créneau ; les autres peuvent préparer leurs fichiers, mais attendent avant de les indexer. Cette règle évite de mêler les changements de plusieurs missions dans un commit.

## Projet et progression
- Jeu Unity 3D de Loup-Garou pour Windows et macOS, avec Steam comme cible.
- Lire `.planning/PROJECT.md` pour le cadrage approuvé ; consulter la référence du plugin à chaque étape selon les règles prioritaires ci-dessus.
- Suivre GSD de façon interactive, une étape à la fois. L'audit du plugin, le cadrage, les préférences de workflow, les cinq rôles, les 41 exigences de `.planning/REQUIREMENTS.md` et les six phases de `.planning/ROADMAP.md` sont approuvés le 25 septembre 2026. La phase 1 est planifiée en six plans séquentiels, contrôlés le 25 septembre 2026 : lire `.planning/phases/01-prendre-place-autour-du-feu/01-CONTEXT.md`, `01-01-PLAN.md` et `SKELETON.md` avant son exécution. Unity 6000.3.17f1/URP est retenu ; un PC Windows de test est accessible. Ne pas redemander les choix de lumière, de vue assise et de village déjà consignés.
- Demande du 25 septembre 2026 : avancer en autonomie jusqu’à une première démo Mac avec personnage assis, cercle de 6 à 12 places et vue à 360° (plans 01-01 à 01-03). Réaliser les plans séquentiellement, puis présenter la démo. La revue artistique intermédiaire est préparée et contrôlée par l’agent ; l’avis du créateur reste à recueillir à ce point d’arrêt, sans prétendre à son approbation. Les plans 01-01 à 01-03 sont désormais réalisés : voir leurs SUMMARY et `docs/DEMO-MAC.md`. Les plans 01-04 à 01-06 ne sont pas lancés dans cette tranche ; attendre le retour ou la demande de reprise du créateur.

## Autonomie active — 26 septembre 2026
- **Dernière reprise :** après inscription des règles communes ci-dessus, le créateur demande de refaire les interfaces existantes avec Apple Design puis de reprendre les phases2–5 en autonomie. Appliquer `.planning/UI-REFONTE-2026-09-26.md` avant la clôture03-07 ; inspecter les nouveaux rendus dans le jeu. Cette refonte est autorisée, l'approbation esthétique du créateur ne l'est pas implicitement.
- **Reprise explicite après la pause du 26 septembre :** le créateur demande de continuer jusqu’au bout de la tranche 2–5 et confirme apple-design. Finir de vérifier le travail 04-01 conservé, puis réaliser en priorité le vote directement sur les personnages, avec repère central et compteur au-dessus des têtes, avant de poursuivre les pouvoirs. Lire `.planning/DECISION-VOTE-DANS-LA-SCENE.md` ; cette décision prévaut sur les anciens panneaux/listes de vote. Les preuves historiques ne valident pas encore ce nouveau parcours.
- Le créateur autorise désormais la réalisation autonome des phases **2 à 5**, dans cet ordre, sur la scène actuelle. Cette demande remplace le point d’arrêt après 01-03 pour cette tranche. Consigner les choix courants et avancer sans redemander les préférences déjà décidées.
- Les plans 01-04 à 01-06 sont différés après la phase 5 ; la phase 1 demeure partielle. Conserver les tests techniques caméra, réseau, données secrètes et compatibilité pendant les nouvelles phases. La phase 6, les nouveaux rôles hors des cinq et Steam restent hors de cette tranche.
- Progression du 26 septembre : phase2 livrée, quatre recettes02-HUMAN-UAT ouvertes. Les sept plans de phase3, dont03-07 vote par visée/clic et refonte UI, sont livrés et contrôlés localement ; cinq recettes03-HUMAN-UAT restent ouvertes. Voir03-07-SUMMARY, les deux revues03 et `docs/DEMO-VOTE-SCENE.md` pour la base actuelle, ses builds et ses preuves100/150%/petite fenêtre. 04-01 composition est livré et revu, avec correction du codec de grandes meutesfab5622 ; poursuivre04-02…07 séquentiellement, puis05. Aucun essai automatisé ne vaut approbation esthétique, physique ou humaine.
- Poursuivre plan par plan avec tests, revue et preuves ; distinguer les vérifications automatiques/locales des essais humains Mac/Windows/microphones encore nécessaires. Une absence de compte cloud ne doit pas être masquée par une prétendue validation Internet.
- Ne pas engager de dépense, créer d’abonnement ni publier de service public sans autorisation spécifique. Les choix sont délégués à l’agent ; les validations esthétiques et physiques du créateur ne sont jamais supposées.

## Menus et interfaces — application des règles prioritaires
- Consigne du créateur du 26 septembre 2026 : utiliser obligatoirement le skill `apple-design` pour toute conception, implémentation, modification ou revue de menus et d’interfaces. Cela couvre notamment accueil, salons, invitations, réglages, pause, rôles, votes, chats, contrôles vocaux, notifications et écrans de résultat.
- Lire `/Users/sayanth/.agents/skills/apple-design/SKILL.md` avant ces travaux et appliquer ses principes de hiérarchie, typographie, retour immédiat, transitions fluides et interruptibles, navigation cohérente et accessibilité. Adapter les exemples web aux composants Unity et aux usages clavier/souris sur Windows et macOS, en conservant la DA médiévale stylisée du jeu.
- Inclure explicitement cette obligation dans les plans GSD et les tâches déléguées qui touchent l’interface, afin qu’elle s’applique aussi aux sous-agents.

## Répartition des modèles
- L'agent principal utilise GPT-6 Astra pour la réflexion, l'architecture et l'orchestration. Utiliser Astra avec un effort `high` pour les plans et les revues de décisions complexes.
- Déléguer les tâches bornées de code, de correction et de tests à GPT-6 Sol avec un effort `medium` lorsque la délégation apporte un gain réel.
- GPT-6 Luna avec un effort `medium` convient aux tâches triviales et précisément spécifiées, si cela simplifie le travail.
- Respecter les rôles GSD qui prescrivent Astra pour la planification.
- Ne pas créer de sous-agent pour une simple question et ne pas multiplier les agents sans bénéfice concret.
- Donner à chaque agent le contexte minimal suffisant et un périmètre clair, sans transmettre tout l'historique.
- Ces noms et niveaux d'effort ne changent pas le modèle automatiquement : sélectionner explicitement le modèle lors d'une délégation avec contexte limité.

## Réglage GSD équilibré
- `.planning/config.json` définit un découpage standard, un plan à la fois, avec vérification des plans et des livrables, et suivi Git des documents.
- Les recherches automatiques systématiques et l'enchaînement automatique des phases sont désactivés. Faire des recherches ciblées lorsqu'une décision technique l'exige ; ce réglage ne dispense pas de vérifier les informations actuelles.
- Les modèles définis dans la configuration GSD correspondent à Astra `high` pour la planification et Sol `medium` pour l'exécution, les recherches ciblées et les vérifications courantes. Astra reste adapté aux décisions complexes.
- Le périmètre dans `.planning/research/FIRST-MILESTONE-PROPOSAL.md` est approuvé avec Villageois, Loup-Garou, Voyante, Sorcière et Petite Fille. Les compositions et cas limites sont maintenant consignés dans les CONTEXT 03–04 : presets Villageois/Loups en phase 3, puis composition parmi les cinq types en phase 4. Les choix d’implémentation de l’agent y sont identifiés séparément des décisions du créateur.
- La DA choisie est médiévale stylisée : personnages expressifs, feu chaleureux, village mystérieux. Le créateur a approuvé la direction de la première planche, particulièrement le personnage assis sur le banc autour du feu. Un premier essai Blender est conservé dans `art/blender/campfire-study-v01/` ; il sert à examiner les volumes et la pose, sans valoir validation d'un asset final ni démarrage d'une phase Unity.
- Créer les assets visuels originaux dans Blender et conserver les sources modifiables ; pas de packs ni de textures de banque dans le parcours retenu. Voir `docs/art/ASSET-WORKFLOW.md`. L'apparence publique des avatars ne révèle pas les rôles secrets.
- Mise à jour artistique : les essais procéduraux Blender v01 et v02 ont été rejetés. Le créateur a ensuite fourni `fe0de09cab0d9897136d2a88286e35b6.glb` et autorisé un prototype allégé et animé dans `art/blender/personnage-anime-v01/`. Cette autorisation permet de retravailler ce GLB dans Blender ; ne pas le présenter comme une création intégralement modelée à partir de zéro, ni comme un asset final approuvé.
- Priorité d'animation : autour du feu, les autres joueurs doivent distinguer vers qui un personnage regarde. Le prototype debout dans `art/blender/personnage-rig-v02/` ajoute un squelette et une cible pour la tête et le cou. Les yeux intégrés au maillage ne sont pas encore articulés séparément. Conserver les versions sources et avancer depuis ce personnage sans recommencer sa direction artistique sans demande.
