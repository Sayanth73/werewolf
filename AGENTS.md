# Consignes du dépôt

## Projet et progression
- Jeu Unity 3D de Loup-Garou pour Windows et macOS, avec Steam comme cible.
- Lire `.planning/PROJECT.md` pour le cadrage approuvé et `docs/REFERENCE-LOUPGAROU.md` pour la référence du plugin avant de cadrer une phase.
- Suivre GSD de façon interactive, une étape à la fois. L'audit du plugin, le cadrage, les préférences de workflow et les cinq rôles du premier jalon sont validés ; les exigences détaillées et la feuille de route sont proposées dans `.planning/REQUIREMENTS.md` et `.planning/ROADMAP.md`, en attente de revue.
- Aucun code Unity n'est demandé à ce stade. Ne pas lancer l'implémentation ni installer Unity avant une demande liée à la phase correspondante.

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
- Le périmètre dans `.planning/research/FIRST-MILESTONE-PROPOSAL.md` est approuvé avec Villageois, Loup-Garou, Voyante, Sorcière et Petite Fille. Les compositions exactes restent à définir.
- La DA choisie est médiévale stylisée : personnages expressifs, feu chaleureux, village mystérieux. Le créateur a approuvé la direction de la première planche, particulièrement le personnage assis sur le banc autour du feu. Un premier essai Blender est conservé dans `art/blender/campfire-study-v01/` ; il sert à examiner les volumes et la pose, sans valoir validation d'un asset final ni démarrage d'une phase Unity.
- Créer les assets visuels originaux dans Blender et conserver les sources modifiables ; pas de packs ni de textures de banque dans le parcours retenu. Voir `docs/art/ASSET-WORKFLOW.md`. L'apparence publique des avatars ne révèle pas les rôles secrets.
