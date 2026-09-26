---
phase: 03-terminer-une-premi-re-partie-villageois-et-loups-garous
status: passed
checked: 2026-09-26
checker: gsd-plan-checker / GPT-6 Sol medium
plans: 6
tasks: 18
requirements_covered: 16
---

# Contrôle des plans de phase 3

Verdict indépendant : **VERIFICATION PASSED**, consigné par l'orchestrateur après retour du contrôleur.

- Les six plans comportent chacun trois tâches structurées et validées par le SDK. Ils s'exécutent dans l'ordre 03-01 à 03-06 après livraison de 02-03.
- Les 16 exigences de la phase apparaissent dans les frontmatters et sont réalisées par les actions prévues ; l'audit final retrace aussi D-01 à D-07, la recherche des règles et le contrat UI.
- Les règles de vote, délais, morts, succession, victoire et déconnexions sont explicites. La convention supplémentaire d'interruption D-04 est attribuée à l'agent et couverte par les tests prévus.
- Les projections par destinataire précèdent la sérialisation. Les tests inspectent aussi les octets effectivement transmis, les commandes répétées, les regards périmés et les révocations d'accès textuel.
- Les preuves distinguent deux Players Mac, les connexions QA 6/12, la compilation Windows et les essais humains/Internet restant à faire.
- Le plan 03-01 touche 14 fichiers ; ses trois tâches restent ordonnées et livrent ensemble le lancement visible avec sa carte privée. Vigilance de portée, sans défaut justifiant une coupure de cette tranche.

Avant 03-01, relire les signatures et le SUMMARY effectivement livrés par 02-03. Les APIs encore prévues lors de la rédaction sont étiquetées comme telles ; cette vérification est une dépendance obligatoire d'exécution.

La phase 2 est encore en cours au moment du contrôle. Ce verdict autorise les plans ; il ne signifie ni exécution ni validation de la phase 3.

## Complément ciblé sur les métadonnées et files

Une seconde relecture ciblée a identifié, avant toute exécution, des ambiguïtés sur les révisions globales, les identifiants de chat et les regards déjà en attente du writer TLS. **VERIFICATION PASSED pour ces trois corrections** : D-05 et 03-01 gardent `GameState.Revision` interne, donnent aux vues et accusés une séquence propre au destinataire et comparent les projections sémantiques hors `ServerNow` avant émission ; 03-05 borne les IDs, révisions et curseurs au canal autorisé ou à la vue ; 03-01 et 03-02 imposent une garde d’epoch après acquisition du writer et avant séquence/écriture, avec abandon sans `Dispose` ni trou TLS et rejet côté client de l’ancien epoch. Les tests prévus couvrent la mutation privée sans vue au tiers, les messages secrets intercalés et un writer retenu pendant la révocation. Les changements d’échéance publique restent observables selon les règles ; aucune défense générale contre l’analyse du trafic n’est revendiquée. Ce verdict porte sur les plans révisés, sans exécution Unity.

**Clôture ciblée succession — VERIFICATION PASSED.** Le contrat 03-04 définit désormais un seul `PendingContinuation` discriminé entre tour clos et tour interrompu, avec `ScenePeriod` jour/nuit commun. Les tests prévus couvrent Wolves suspendu pendant une succession nocturne, les droits diurnes conservés, et le choix du successeur par le Capitaine mort connecté sans réveil. CONTEXT 03 et 05 portent la même règle pour le texte, la vue et le futur vocal nocturne. Ambiguïté documentaire résolue ; aucune implémentation ni preuve Unity n’est déduite de ce contrôle.
