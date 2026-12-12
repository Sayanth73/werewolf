> **Mise à jour prioritaire du 28 septembre 2026 :** ce document ne prescrit plus aucun skill de design. Les maquettes validées remplacent les anciens choix esthétiques de l’agent. Les références à des paragraphes de l’ancien skill sont caduques ; voir `.planning/DECISION-REFERENCE-VISUELLE-2026-09-28.md`.

# Reprise du village et de la lumière — 27 septembre 2026

Le créateur demande explicitement de reprendre maintenant la partie visuelle différée : place pavée, colombages, auberge, ruelles, jour/nuit et transitions progressives, en gardant le personnage. Cette priorité remplace l'attente de clôture 05-08 pour les plans 01-04 et 01-05. Le plan 05-08 demeure ouvert ; la recette humaine 01-06 et la phase 6 ne sont pas déclarées réalisées.

Référence consultée : `docs/REFERENCE-LOUPGAROU.md`, puis `docs/reference-plugin/04-visibilite-chats-et-interactions.md` §§1–2,5. Les sièges restent fixes, les rotations et votes/pouvoirs par visée restent inchangés. Le décor ne reçoit aucun collider de ciblage. La lumière publique ne donne aucun droit de voir un avatar : les permissions restent appliquées par la projection et le présentateur existants.

Adaptation nécessaire des anciens plans 01 : le cycle multijoueur existe désormais. La lumière se raccorde à `GameView.ScenePeriod`, sans redémarrer à chaque message et sans lire les rôles. Le voile public de substitution n'est utilisé que sans contrôleur lumineux ; aucun masquage privé d'avatar n'est supprimé. La prévisualisation locale reste disponible avec `--qa-preview`.

référence visuelle validée lu personnellement par les intervenants : hiérarchie de la place, détails utiles à hauteur d'œil, cohérence des matériaux, transitions interruptibles, UI F1 sur `UiStyle` et polices système. Vérification prévue : vrais rendus Player à 6/12 places, jour/nuit et mi-transitions, quatre axes plus sol ; F1 à 100/150 %, tests de sièges, lumière et projection. La réussite technique ne vaut pas approbation esthétique.

Les sources Blender sont nouvelles et originales. Le personnage GLB fourni, son rig, les bancs et le feu sont conservés. Les matériaux géométriques colorés remplacent dans ce premier décor les fichiers de texture basecolor prévus par l'ancien plan ; aucun pack externe n'est ajouté.
