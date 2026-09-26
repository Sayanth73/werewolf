---
status: partial
phase: 02-r-unir-ses-amis-dans-un-salon-priv
source: [02-VERIFICATION.md]
started: 2026-09-26T06:19:21.038062+00:00
updated: 2026-09-26T06:19:21.038062+00:00
---

## Current Test

[awaiting human testing]

L’implémentation locale est vérifiée. Ces essais restent ouverts, sans approbation présumée. Le créateur a autorisé la poursuite autonome des phases 3–5 sur cette base ; la phase 2 reste `human_needed`.

## Tests

### 1. Parcours entre Mac et Windows
expected: Créer, partager le code complet, rejoindre, corriger une erreur, quitter ; présences identiques sur les deux plateformes.
result: [pending]

### 2. Invitation à distance
expected: Un ami rejoint depuis un autre réseau lorsque l’adresse et le port de l’hôte sont joignables ; l’échec de connexion est explicite. Le transport direct n’apporte pas de traversée NAT/CGNAT automatique.
result: [pending]

### 3. Six puis douze personnes et deux cibles de regard
expected: Places et présences cohérentes, tête/cou permettant à un observateur de distinguer vers lequel de deux voisins un joueur regarde ; refus du treizième. Les sockets QA ne valent pas cette recette humaine.
result: [pending]

### 4. Accessibilité et appréciation visuelle
expected: Essayer clavier/souris à 100 % et 150 %, focus et bouton destructif lisibles, aucune orientation caméra pendant la saisie ; recueillir séparément l’avis esthétique du créateur.
result: [pending]

## Summary

total: 4
passed: 0
issues: 0
pending: 4
skipped: 0
blocked: 0

## Gaps

Aucun défaut produit identifié par la vérification locale ; résultats humains à recueillir.
