> **Décision prioritaire du 28 septembre 2026 :** obligation Apple Design retirée pour tous les agents. Les mentions de ce skill ci-dessous sont historiques et ne doivent plus être exécutées. Les maquettes validées priment sur les anciens choix de style ; voir `.planning/DECISION-REFERENCE-VISUELLE-2026-09-28.md`.

# Contrôle pré-exécution — 03-07 vote dans la scène

**Verdict : ISSUES FOUND — 0 BLOCKER, 1 WARNING.** Le warning de taille ne bloque pas l'exécution séquentielle. Contrôle statique du plan, sans lancement Unity ni attribution de nouvelle preuve au code historique.

## Couverture du but

Le plan ferme le VOTE-01 rouvert par la décision du créateur : T1 exige un RED métier sur visée et clic InputSystem, T2 raccorde caméra assise → avatar/siège → `LobbySession.TryVote` → projection destinataire → compteur au-dessus de la tête, puis T3 exige deux Players Mac distincts à six et douze participants. Changement, annulation, soi autorisé, départage, morts observateurs, loups seuls, révocation et succession nocturne exceptionnelle ont des critères explicites. Les anciens boutons de scrutin et l'ouverture automatique de la fiche sont retirés ; les règles réseau restent la base. Les autres exigences de phase 3 figurent dans les plans 03-01…06 déjà livrés ; 03-07 porte les régressions touchées.

`gsd-sdk query verify.plan-structure` valide les trois tâches (Files, Action, Verify, Done). Les commandes automatisées sont présentes et non triviales. Dépendance 03-06 → 03-07, vague 7 cohérente ; 04-02/03 attendent explicitement 03-07, et 04-05/06/07 reprennent ses contrôles. Le plan évite le faux RED de compilation ou de composant absent et interdit les appels directs `TryVote` dans les parcours censés prouver le clic. Le schéma QA exige deux PID, build/partie communs et labels convergents, sans mutation d'état ni contournement TLS. `03-VOTE-SCENE-PATTERNS.md` décrit les API présentes et les cas délicats (recapture, focus, ACK hôte synchrone, projection, pitch et corps local) ; les tâches les reprennent. L'obligation apple-design figure dans le plan et sa revue graphique. Les contrats 04-CONTEXT/UI-SPEC ont été harmonisés pour la visée Voyante et le poison avec confirmation, sans changer les règles ; l'ancien sign-off UI est signalé comme historique.

Nyquist est **SKIPPED** : la phase 3 n'a pas de RESEARCH.md avec section Validation Architecture. Le contrôle architectural 7c est **SKIPPED** faute de responsabilité map. Aucun contrat de données inter-plan incompatible relevé. `AGENTS.md` est respecté : ordre des phases, scène actuelle, apple-design, preuves humaines distinctes et absence de publication/dépense.

## Structured Issues

```yaml
issues:
  - plan: "03-07"
    dimension: scope_sanity
    severity: WARNING
    description: "Le plan touche 13 fichiers, au-dessus du seuil d'avertissement de 10 ; le risque principal est la perte de contexte entre tests RED, interface et preuve Mac."
    fix_hint: "Conserver les trois tâches séquentielles et leurs checkpoints ; si le contexte approche 70 % après T2, extraire T3 (GameEvidence, game_probe.py, DEMO-VOTE-SCENE.md) en plan dépendant avant 04-02. Ne pas réduire les preuves deux Players."
```

**Décision :** aucune révision de couverture requise avant exécution ; suivre le budget de contexte au checkpoint T2. Les captures et tests de l'ancienne fiche ne valent pas validation du vote en scène.

## Disposition de l’orchestrateur

Avertissement de taille accepté : les 13 chemins couvrent les migrations de tests, quatre composants de production, une métadonnée et les preuves/notice. Aucun blocage identifié. Exécution strictement T1 → T2 → T3, avec contrôle du contexte et revue bornée du code après T2 ; les preuves T3 peuvent être reprises avec un contexte frais si nécessaire. Pas de réduction de critères ni de validation humaine supposée.

**Décision ultérieure du créateur :** la confirmation de potion évoquée dans cet audit historique est retirée. Voir `.planning/DECISION-SORCIERE-ACTION-DIRECTE.md` : Vie/Mort puis clic direct.
