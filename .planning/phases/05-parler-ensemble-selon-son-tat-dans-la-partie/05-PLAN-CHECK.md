> **Décision prioritaire du 28 septembre 2026 :** obligation Apple Design retirée pour tous les agents. Les mentions de ce skill ci-dessous sont historiques et ne doivent plus être exécutées. Les maquettes validées priment sur les anciens choix de style ; voir `.planning/DECISION-REFERENCE-VISUELLE-2026-09-28.md`.

# Contrôle contradictoire des plans 05

## ISSUES FOUND

**Phase :** 05 — Parler ensemble selon son état dans la partie  
**Plans contrôlés :** 7  
**Verdict :** 1 BLOCKER, 2 WARNING. Réviser les champs visés avant exécution.

Les exigences VOICE-01…06 de `.planning/ROADMAP.md` et `.planning/REQUIREMENTS.md` figurent toutes dans le frontmatter et sont reliées à des tâches concrètes. Les dépendances 01→02→03→04→05→06→07 sont valides. Les décisions 05-CONTEXT D-01…D-05 ont des chemins planifiés : identité issue du TLS, files audio bornées en entrée et sortie, priorité du writer avec séquences contiguës, permissions publiques et révocation côté hôte/client, capture uniquement après geste, oracle FFmpeg dans les deux sens et vraie AudioSource, inspection Player et livraison honnête. Aucun canal vocal secret de rôle ni capture ambiante de QA n'est planifié. Le vocal reste identifié comme adaptation Unity ; les droits texte/vue de `docs/reference-plugin/04-visibilite-chats-et-interactions.md` §§1–6, l'absence d'indice sonore d'action secrète du §8 et les limites du §10 sont conservés. Les tâches UI prescrivent la lecture personnelle d'Apple Design, l'inspection à 100/150 % et 960×540/150 %, ainsi que la préservation du vote en scène et de la Sorcière à premier clic.

### Constats

1. **BLOCKER — portée du plan 05-04.** Le frontmatter énumère 19 fichiers, dont 11 fichiers substantiels mêlant pont natif AVFoundation, compilation/import Unity, capture et rééchantillonnage, contrôleur de consentement, UI, build et deux suites de tests. Trois tâches ne compensent pas cette combinaison de surfaces distinctes. Le seuil GSD de 15 fichiers par plan est dépassé ; l'exécution risque de perdre les contrôles de bout en bout et la revue du pont natif. Séparer au minimum le consentement/interop/packaging de la capture et du raccord UI, avec dépendance explicite et tests RED/GREEN pour chaque tranche. Les `.meta` et le bundle généré peuvent être exclus du *calcul de coût* si le plan documente pourquoi, mais le travail natif + capture + UI doit rester contrôlable dans chaque plan.
2. **WARNING — vérification Player du plan 05-07 insuffisamment attachée aux tâches.** La tâche 1 affirme que deux Players traversent le callback réel, mais son `<verify><automated>` ne lance que `game_probe.py --self-test`. La tâche 2 demande les scénarios dans `<action>` et la section globale `<verification>`, sans les inscrire dans son `<verify>` ; son `<done>` dépend pourtant de ces rapports et captures. Un exécuteur ou contrôleur task-by-task peut donc marquer les tâches vertes sur le seul self-test, les suites et le build. Ajouter les commandes `--build-dir DIR_DU_BUILD_FINAL --scenario voice-six`, `voice-twelve`, `voice-ui`, `--scenario all` et variantes de présentation au `<verify>` de la tâche 2, avec contrôle des rapports des deux Players et échantillons consommés par la vraie AudioSource dans le `<done>`. La tâche 1 peut conserver le self-test comme vérification du runner seulement.
3. **WARNING — `read_first` lacunaire ou mal formé.** Plusieurs tâches des plans 05-01, 05-02 et 05-04 contiennent littéralement `; . Les fichiers nouveaux...`, qui n'identifie aucun fichier à lire. En particulier 05-03 tâche 1 change le chemin de `PermissionChanging` et de `ScenePeriod` sans lister `GameRules.cs`, `GameProjection.cs` et `GameState.cs` dans son `read_first` ; ces analogues sont critiques pour la révocation et la succession nocturne. Remplacer les segments `; .` par les lectures utiles, et ajouter les trois sources de l'autorité à 05-03 tâche 1. Garder les nouveaux fichiers clairement marqués à créer.

### Structured issues

```yaml
issues:
  - dimension: scope_sanity
    severity: blocker
    finding: "05-04 couvre 19 entrées files_modified et 11 surfaces substantielles (interop natif, capture, UI, build, tests), au-dessus du seuil de 15 fichiers."
    affected_field: "05-04-PLAN.md: files_modified, tasks"
    suggested_fix: "Scinder consentement/interop/packaging et capture/raccord UI en tranches dépendantes avec RED/GREEN et revues bornées."
  - dimension: task_completeness
    severity: warning
    finding: "05-07 T1/T2 peuvent être déclarées terminées avec self-test/build seuls ; les commandes des vrais scénarios Player sont hors des blocs verify des tâches."
    affected_field: "05-07-PLAN.md: Task 1 and Task 2 <verify>, <done>"
    suggested_fix: "Inscrire les commandes voice-six, voice-twelve, voice-ui, all et présentation sur le build final dans Task 2 <verify> ; exiger rapports de deux Players et samples du callback dans <done>."
  - dimension: pattern_compliance
    severity: warning
    finding: "Des read_first comportent un chemin isolé '.' ; 05-03 T1 omet les sources GameRules/GameProjection/GameState nécessaires à la révocation publique et à CaptainSuccession."
    affected_field: "05-01/02/04-PLAN.md: selected <read_first>; 05-03-PLAN.md: Task 1 <read_first>"
    suggested_fix: "Corriger les segments '; .' et lister les trois sources d'autorité comme lectures obligatoires de 05-03 T1."
```

**Dimensions conditionnelles :** pas de RESEARCH.md avec carte de responsabilités ni architecture de validation ; contrôle Nyquist spécifique sauté conformément au gate. `05-TECHNICAL-NOTES.md`, `05-CODEC-ORACLE.md` et `05-PATTERNS.md` ont été comparés aux plans. Les essais physiques Mac/Windows/microphones, Internet et l'avis esthétique du créateur restent correctement distingués des preuves synthétiques prévues. Ce contrôle est statique : aucun plan, test, Player ou microphone n'a été exécuté.

---

## Révision 1 — VERIFICATION PASSED

**Plans recontrôlés :** 8 (05-01 à 05-08)  
**Constats ouverts :** 0 BLOCKER, 0 WARNING  
**Verdict :** les plans révisés peuvent passer à l'exécution séquentielle.

Les trois constats historiques ci-dessus sont fermés :

| Constat initial | Correction vérifiée |
|---|---|
| Portée de l'ancien 05-04 | 05-04 traite le consentement, le pont AVFoundation et son paquet (11 entrées, 6 surfaces substantielles, 2 tâches) ; 05-05 traite capture, rééchantillonnage, contrôleur et geste UI (10 entrées, 6 surfaces substantielles, 2 tâches). Chaque tranche a ses propres RED/GREEN, vérifications et revue bornée. |
| Preuve Player hors `<verify>` | 05-08 T1 limite explicitement son succès au self-test du runner. T2 énumère dans `<verify>` les builds, suites, `voice-six`, `voice-twelve`, `voice-ui`, `all` et leurs variantes de présentation sur le même build final ; son `<done>` exige deux PID Player distincts et des échantillons effectivement consommés par chaque callback AudioSource. |
| `read_first` lacunaire | Aucun segment `; .` résiduel dans les huit plans ; 05-03 T1 exige maintenant `GameRules.cs`, `GameProjection.cs` et `GameState.cs`. Les nouvelles tranches 04/05 lisent leur contrat source ou l'analogue utile. |

Le graphe reste acyclique, une vague par plan avec dépendance sur le précédent. Les six exigences VOICE-01…06 figurent dans les frontmatters et leurs tâches couvrent les droits jour/nuit/sommeil, mute/réactivation, option hôte, écoute et discussion des morts et commun final. Les contrats à la frontière 04→05 restent cohérents : `IVoicePermission` et son backend injectable sont livrés en04 ; capture et UI les consomment en05 sans réintroduire une autre ABI. Les raccords 05→06→07→08 préservent contrôle au geste, files et générations bornées, tests de charge, builds et preuves réelles. Les tranches synthétiques 01/02 ne sont pas présentées comme vocal humain jouable.

Les tâches maintiennent la distinction du plugin entre vision, texte et voix (`docs/reference-plugin/04-visibilite-chats-et-interactions.md` §§1–6,10), et la confidentialité sonore du §8. Les décisions 05-CONTEXT D-01…D-05 demeurent entières : pas de canal vocal de rôle, silence nocturne de l'hôte, hôte mort soumis à la matrice, succession nocturne, identité TLS, priorité commandes, révocation côté writer et lecteur, génération publique indépendante des secrets, consentement et UI lisible. Les tâches UI imposent la lecture personnelle d'Apple Design et l'inspection des vrais rendus, avec vote en scène et Sorcière au premier clic préservés. Les essais matériels et humains restent correctement ouverts.

```yaml
issues: []
```

Contrôle statique seulement : aucun plan, test, Player, micro ou index Git utilisé. Le gate de révision a été lu dans `/Users/sayanth/.claude/get-shit-done/references/gates.md` ; l'ancien chemin `.Codex` noté au premier passage était périmé.
