---
phase: 05
status: pending
updated: 2026-09-27
prerequisite: final_graphical_delivery_checks
---

> **Mise à jour prioritaire du 28 septembre 2026 :** ce document ne prescrit plus aucun skill de design. Les maquettes validées remplacent les anciens choix esthétiques de l’agent. Les références à des paragraphes de l’ancien skill sont caduques ; voir `.planning/DECISION-REFERENCE-VISUELLE-2026-09-28.md`.


# Recette humaine du vocal — à réaliser

Aucun essai ci-dessous n’est déclaré effectué. Terminer d’abord les vérifications graphiques restantes de 05-08-PROGRESS. Les tests automatiques injectent du son synthétique et ne remplacent pas des micros, casques et personnes.

Référence : `docs/REFERENCE-LOUPGAROU.md`, puis chapitre 04 §§1–6, 8 et 10. Préserver les droits textuels, le secret des actions et les cibles dans la scène ; voix adaptée selon 05-CONTEXT D-01. Lire référence visuelle validée pour toute revue des interfaces et de leur typographie.

| ID | Essai | Résultat attendu | État |
|---|---|---|---|
| 05-H01 | Lancer les paquets sur Mac Apple silicon et PC Windows, casque branché. | Application autonome, menus utilisables, aucun microphone activé au démarrage. | pending |
| 05-H02 | Activer, refuser puis autoriser réellement l’accès au micro ; couper/réactiver et changer de périphérique. | Consentement au geste, causes lisibles, réessai fonctionnel, écoute possible sans micro, aucun périphérique substitué silencieusement. | pending |
| 05-H03 | Parler le jour et la nuit avec l’option par défaut, puis rejouer avec silence nocturne. | Vivants audibles par défaut ; silence choisi la nuit et reprise le jour, état UI exact. | pending |
| 05-H04 | Après élimination, échanger entre morts tandis que des vivants parlent, puis atteindre le verdict. | Morts entendent les vivants autorisés ; voix des morts inaudibles aux vivants ; canal commun au résultat sans réactiver un micro coupé. | pending |
| 05-H05 | Tester une conversation avec deux matériels, puis déconnexion/perte d’hôte et revanche. | Intelligibilité acceptable, absence de son ancien après changement de droits, capture arrêtée au départ ; noter latence, écho et coupures observés. | pending |
| 05-H06 | Créer/rejoindre depuis des réseaux distincts avec un hôte joignable. | Invitation valide, connexion TLS et conversation réelles ; documenter les contraintes réseau sans confondre loopback et Internet. | pending |
| 05-H07 | Revoir menus, HUD, chat, choix de potions et audio à 100/150 %, clavier/souris physiques sur les deux plateformes. | Police et glyphes français lisibles, focus/navigation cohérents, contrôle du volume fluide, absence de gêne pour la visée ; recueillir l’avis esthétique du créateur. | pending |

Pour chaque essai, noter date, plateforme, version du paquet, matériel, résultat et anomalie. Ne pas enregistrer de conversation ni conserver d’invitation privée dans les preuves. Les parties avec six puis douze personnes relèvent de PLAY-01/phase 6 et restent hors de la tranche autonome autorisée.
