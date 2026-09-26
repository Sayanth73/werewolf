# Contrôle ciblé de cadence — 26 septembre 2026

**Verdict : PASS du contrat et du plan révisé.** Aucun blocage documentaire relevé. Ce contrôle ne valide pas l'implémentation de 03-03, encore en cours, ni les futurs plans de phase 4.

## Traçabilité et périmètre

- `03-CONTEXT.md` D-02, `03-TIMING-ADDENDUM.md` et `03-03-PLAN.md` décrivent désormais la même chaîne : clôture du tour Loups → transition finale de 3 s → résolution unique à l'aube → préjour de 2 s. La précision correspond à la reprise différée de 60 ticks avant `endNight` dans `LGGame.java` à la révision épinglée, déjà relevée dans `docs/reference-plugin/01-cycle-votes-et-victoire.md` §2.
- La correction reste dans la tranche 03-03 : elle répare l'omission de 03-02 sans introduire de rôle, de pouvoir, de transport ou d'étape artistique. Les droits du tour Loups ferment à son échéance ; la cible retenue peut être annoncée aux seuls loups autorisés sans prolonger le scrutin. Les victimes et leurs rôles restent cachés jusqu'à la mort effective. Le réveil diurne commence à `PreDay`.
- `04-CONTEXT.md` D-02/D-05/D-06 et `04-PERMISSION-MATRIX.md` portent explicitement les futurs tours Voyante et Sorcière : succès de Voyante, potion validée ou « Passer » de Sorcière ferment aussitôt le tour ; un refus ou une annulation locale garde l'échéance et le tour ouverts. La Sorcière conserve tour et information de victime même sans potion. Ces comportements sont conformes aux fiches `docs/reference-plugin/02-roles-village-et-liens.md` et à la source épinglée. La conservation du seul dernier résultat privé de Voyante et la reprise de succession sans recharge sont identifiées comme conventions d'agent, sans les attribuer au plugin. Aucun historique croissant ni nouveau destinataire n'est demandé.

## Points vérifiables à la livraison

| Tranche | Preuve attendue |
|---|---|
| 03-03, fin de nuit | Horloge injectée juste avant et à l'échéance des 3 s : vivant avant l'aube, commande tardive refusée avant `Tick`, aucun scrutin/regard de tour clos, rôle révélé seulement à l'aube, une résolution et un résultat éventuel. Contrôler aussi un `Tick` retardé qui traverse plusieurs échéances. |
| 03-03, projection et interface | Comparer les DTO/octets loup, villageois et mort pendant la transition : cible retenue visible uniquement du loup autorisé, sans bulletin ni droit d'action ; aucun secret ni regard révoqué chez les autres. `GamePresenter`/`LobbyMenu` doivent afficher une transition nocturne cohérente avec le voile maintenu, puis le réveil à `PreDay`, sans libellé anticipé « Résultat ». |
| Phase 4, pouvoirs | Tester fermeture immédiate après action réussie/passer, non-fermeture après refus/annulation, Sorcière sans ressource, résultat Voyante lisible uniquement dans sa vue après transition puis purgé au reset. Sous succession, préserver nuit, échéance absolue, consommations, effets et résultat ; ne jamais rouvrir un tour déjà clos ni autoriser une action fantôme à expiration/disparition. |

Le paragraphe de précision ajouté au plan 03-03 couvre la transition, les régressions `GameNightTests`/`GameNightNetworkTests` et le raccord de présentation ; ses tâches 2 et 3 ont les fichiers de moteur, projection et interface concernés. Les cas de phase 4 sont spécifiés dans le contexte et la matrice, à reprendre dans ses plans après mapping du code livré. Aucun test ni recette humaine n'a été exécuté pour ce contrôle statique.

## Alignement fonctionnel de 04-UI-SPEC — PASS

Les lignes Voyante, Chronologie et Sorcière de `04-UI-SPEC.md` reflètent `04-CONTEXT.md` et la matrice : durées maximales, fermeture immédiate sur action validée/passer, résultat Voyante personnel étiqueté « Dernière consultation — Nuit {n} », remplacé par la prochaine consultation et purgé au retour salon, sans faire passer un ancien résultat pour celui d'une nuit expirée. La Sorcière garde son tour et la connaissance de la victime malgré l'épuisement des potions ; refus et annulation ne consomment rien. Aucune contradiction fonctionnelle relevée. Vérification documentaire uniquement, sans audit visuel ni code.

## Reprise après succession — PASS

La précision de `03-CONTEXT.md` D-04, `03-04-PLAN.md`, `04-CONTEXT.md` D-02 et `04-PERMISSION-MATRIX.md` est cohérente : l'ancien tour non expiré garde son échéance absolue et ses ressources ; s'il expire pendant la succession, il se résout une fois à la reprise, sans nouvelle action. Une phase encore non ouverte démarre à cette reprise avec sa durée entière, dont les 3 s finaux avant l'aube ou le prochain pouvoir de 15/30 s. Les documents identifient ce choix comme convention d'agent et le distinguent du rattrapage ordinaire d'un `Tick` retardé. Le test prévu pour Wolves expiré pendant succession → transition complète de 3 s → aube rend ce contrat vérifiable. Aucune contradiction relevée ; implémentation non jugée ici.
