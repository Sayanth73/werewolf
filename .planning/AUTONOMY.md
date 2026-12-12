> **Mise à jour prioritaire du 28 septembre 2026 :** ce document ne prescrit plus aucun skill de design. Les maquettes validées remplacent les anciens choix esthétiques de l’agent. Les références à des paragraphes de l’ancien skill sont caduques ; voir `.planning/DECISION-REFERENCE-VISUELLE-2026-09-28.md`.

# Tranche autonome 2–5

**État actuel : reprise explicitement autorisée le 26 septembre 2026.** La tranche autonome 2–5 reste autorisée ; sa contrainte de skill a été retirée le 28 septembre. Après finition vérifiée des modifications 04-01 conservées, réaliser le vote direct sur les avatars décrit dans `DECISION-VOTE-DANS-LA-SCENE.md`, puis poursuivre les pouvoirs et le vocal jusqu’à livraison de la tranche 2–5.

Autorisation explicite du créateur, 26 septembre 2026 : « géré les parties phases 2 à phase 5 de manière autonome […] je te laisse vraiment géré tout ».

## Contrat

- Reprise complémentaire du 26 septembre : le créateur autorise de refaire les interfaces existantes selon les maquettes validées, de corriger les omissions, puis de reprendre la suite normale jusqu'au terme2–5. Voir `UI-REFONTE-2026-09-26.md`, correction prioritaire avant la preuve finale03-07 et les pouvoirs04-02. Ne pas attendre son retour du travail pour avancer ; son avis esthétique reste ouvert.

- Règles communes permanentes : appliquer le bloc prioritaire d’`AGENTS.md` à chaque étape et le transmettre à tout agent/sous-agent. Consulter le passage pertinent de la référence du plugin avant chaque décision ou modification ; lire et appliquer la référence visuelle validée pour tout travail visuel ou d’interface. Une mention de la maquette ou un test fonctionnel vert ne remplace pas la revue du rendu réel.
- Portée : salons privés 6–12, regard synchronisé, première partie Villageois/Loups et Capitaine, Voyante/Sorcière/Petite Fille, permissions et vocal intégré.
- Ordre : 2 → 3 → 4 → 5, un plan d’implémentation à la fois, sur les assets actuels. Root Astra architecture/orchestration, exécutants Sol medium ; pas de multiplication de sous-agents sans travail indépendant utile.
- Conservation : sources GLB/Blender, artefacts et modifications préexistantes non suivies, dont docs/art/ASSET-WORKFLOW.md. Aucun nettoyage global, aucun git add global.
- Interfaces : lire et appliquer la référence visuelle validée pour chaque conception/exécution/revue UI ; UI-SPEC par phase, adaptation Unity et DA retenue.
- GSD : discussion autonome à partir des choix acquis, documenter les choix agent comme tels ; plans vérifiés, exécution, tests, revue de code, bilan des preuves. Les demandes de confirmation systématiques des workflows sont remplacées par cette délégation explicite pour les choix courants et les corrections.
- Aucun achat, abonnement, publication Steam, copie du code ou des assets du plugin de référence, publication de service public ni création de compte implicites.
- Dépendances hors accès : réaliser tout le travail indépendant possible, noter la limite et conserver des vérifications automatisées honnêtes. Une simulation/injection audio ne vaut pas essai microphone humain ; un build Windows ne vaut pas lancement Windows ; un test loopback ne vaut pas test Internet/NAT.
- Point d’arrêt : livraison de la tranche2–5 avec applications et notice, état par exigence, preuves et éléments nécessitant accès/recette humaine. Ne pas clôturer le jalon ni exécuter phase6 ou les plans01-04…06.

## Décisions d’architecture

Transport direct TCP/TLS sans compte livré en phase 2 ; voix originale sur ce transport implémentée en phase 5, sans capture micro avant un geste du joueur. Voir research/NETWORK-VOICE-OPTIONS.md, research/FIVE-ROLE-RULES.md et les CONTEXT/UI-SPEC 03–05. Aucun fournisseur cloud n’est requis ou configuré. Les phases 2–4 sont livrées et vérifiées localement, avec recettes humaines ouvertes ; la livraison 05-08 est préparée, avec paquets candidats construits ; les derniers essais graphiques attendent une session Mac déverrouillée. Lire phases/05-parler-ensemble-selon-son-tat-dans-la-partie/05-08-PROGRESS.md avant toute reprise. Référence permanente : docs/REFERENCE-LOUPGAROU.md puis chapitre 04, §§1–6, 8 et 10 ; séparation des droits de voir, lire, écrire et parler, absence d’indices d’actions secrètes. Les tests de permissions, sondes Players et revues visuelles documentent leur conservation. La voix reste une adaptation Unity approuvée, distincte du plugin.
