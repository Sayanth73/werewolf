> **Décision prioritaire du 28 septembre 2026 :** obligation Apple Design retirée pour tous les agents. Les mentions de ce skill ci-dessous sont historiques et ne doivent plus être exécutées. Les maquettes validées priment sur les anciens choix de style ; voir `.planning/DECISION-REFERENCE-VISUELLE-2026-09-28.md`.

# Contrôle des plans — phase 04

**Mise à jour prioritaire du créateur, 26 septembre :** `.planning/DECISION-SORCIERE-ACTION-DIRECTE.md` remplace les mentions historiques de confirmation de potion ci-dessous. Le parcours exigé est Vie/Mort puis premier clic direct, sans dialogue supplémentaire. Les anciens PASS ne vérifient pas ce nouveau parcours ; ses tests et rendus seront contrôlés dans 04-03/05/07.

**Résultat : PASS après correction ciblée.** Sept plans, 21 tâches, sept exigences de la feuille de route couvertes. Les quatre constats du premier contrôle sont clos. Cette revue est documentaire : aucun test Unity, Player ou essai humain n'a été exécuté.

| Constat initial | Vérification de la correction |
|---|---|
| 04-02 tâche 1, Voyante | Le RED porte désormais sur `GameRules`/projection avec fixture interne EditMode. La tâche 2 crée le test PlayMode, active `SupportedRoles` après la boucle complète et vérifie admission de production, UI et TLS. Aucun bouton absent ni refus d'admission ne sert de RED. |
| 04-03 tâche 1, Sorcière | Même séparation : RED autoritaire EditMode en tâche 1, puis confirmation UI et commande TLS avec `SupportedRoles` activé en tâche 2. |
| 04-04 tâche 1, Petite Fille | Le RED vérifie `GameChat`/projection/codec en isolation, sans revendiquer une réception réseau. La tâche 2 crée le test PlayMode, active le rôle après le parcours complet et vérifie la page anonyme reçue sur TLS et l'onglet UGUI. |
| 04-07 tâche 3, preuves finales | Le bloc `automated` inclut désormais le probe réel sur le Player Mac final et `build.py --verify-artifacts`, en plus des suites, du self-test et des builds. Les chemins et options doivent être remplacés par ceux du rapport et des API effectivement livrées par 03-06. |

Les plans 04-02, 04-03, 04-04 et 04-07 passent de nouveau `gsd-sdk query verify.plan-structure` (`valid: true`, zéro erreur, zéro avertissement, trois tâches chacun). Les nouvelles fixtures internes sont distinguées explicitement des parcours de production ; les fichiers de tests réseau sont affectés aux tâches 2. Les dépendances séquentielles et les garde-fous de confidentialité, d'horloge et de ressources restent cohérents avec `04-CONTEXT.md` et `04-PERMISSION-MATRIX.md`. L'obligation `apple-design` reste explicite pour les tâches UI.

**Condition préalable à l'exécution :** terminer et revoir 03-06, puis remapper ses signatures et options réelles avant 04-01 et 04-07. Ce point est déjà inscrit dans les règles d'exécution ; il ne vaut ni validation anticipée de 03-06 ni blocage de la qualité des plans 04. Les recettes humaines Mac/Windows, réseau et esthétique restent ouvertes et ne sont pas présentées comme acquises.
